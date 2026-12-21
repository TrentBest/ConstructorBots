namespace ConstructorBots.Simulation;

public enum ResourceDeliveryOrderStatus
{
    Accepted,
    Outbound,
    Acquiring,
    Delivering,
    Returning,
    Completed,
    Blocked
}

/// <summary>
/// Read-only view of one in-memory delivery order. A completed order means the exact
/// manifest reached its receiver and the carrier returned to its original node.
/// </summary>
public sealed record ResourceDeliveryOrderSnapshot(
    string OrderId,
    ResourceDeliveryOrderStatus Status,
    string VehicleId,
    string SourceId,
    string DestinationFacilityId,
    ResourceKind Resource,
    int PlannedQuantity,
    int AcquiredQuantity,
    string ReturnNodeId,
    string? DeliveryReceiptId,
    string? LastOperationId,
    string? BlockReason,
    string? PendingIntersectionId,
    string? PendingReservationId,
    string? ConstructionProjectId);

/// <summary>
/// Simulation-session order state. This is intentionally in-memory and single-simulation:
/// it is not a durable queue, crash-recovery journal, or concurrent dispatcher.
/// </summary>
public sealed class ResourceDeliveryOrder
{
    internal ResourceDeliveryOrder(
        string orderId, string vehicleId, string sourceId, string destinationFacilityId,
        ResourceKind resource, int quantity, ResourceDeliveryTripPlan plan)
    {
        OrderId = orderId;
        VehicleId = vehicleId;
        SourceId = sourceId;
        DestinationFacilityId = destinationFacilityId;
        Resource = resource;
        PlannedQuantity = quantity;
        Plan = plan;
        ReturnNodeId = plan.StartNodeId;
        Status = ResourceDeliveryOrderStatus.Accepted;
    }

    public string OrderId { get; }
    public string VehicleId { get; }
    public string SourceId { get; }
    public string DestinationFacilityId { get; }
    public ResourceKind Resource { get; }
    public int PlannedQuantity { get; }
    public string ReturnNodeId { get; }
    public ResourceDeliveryOrderStatus Status { get; internal set; }
    public int AcquiredQuantity { get; internal set; }
    public string? DeliveryReceiptId { get; internal set; }
    public string? LastOperationId { get; internal set; }
    public string? BlockReason { get; internal set; }
    internal ResourceDeliveryOrderStatus ResumeStatus { get; set; }
    internal bool DeliveryRouteComplete { get; set; }
    internal ResourceDeliveryRouteExecutionState RouteExecution { get; } = new();
    public string? ConstructionProjectId { get; internal set; }
    internal ResourceDeliveryTripPlan Plan { get; }

    public ResourceDeliveryOrderSnapshot Snapshot() => new(
        OrderId, Status, VehicleId, SourceId, DestinationFacilityId, Resource,
        PlannedQuantity, AcquiredQuantity, ReturnNodeId, DeliveryReceiptId,
        LastOperationId, BlockReason, RouteExecution.PendingIntersectionId,
        RouteExecution.PendingReservationId, ConstructionProjectId);
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, ResourceDeliveryOrder> _resourceDeliveryOrders = new(StringComparer.Ordinal);
    private readonly Dictionary<(string OrderId, string OperationId), (int AcquisitionTicks, ResourceDeliveryOrderSnapshot Result)> _resourceDeliveryOperations = new();

    /// <summary>
    /// Accepts one bounded, single-vehicle source-to-facility delivery order. Fully
    /// staged controlled-junction passages are executed through the existing reservation
    /// and traffic-tick authorities; routes beginning or ending inside a junction fail closed.
    /// </summary>
    public ResourceDeliveryOrderSnapshot CreateResourceDeliveryOrder(
        string orderId, string vehicleId, string sourceId, string destinationFacilityId, int quantity) =>
        CreateResourceDeliveryOrderCore(orderId, vehicleId, sourceId, destinationFacilityId,
            quantity, allowProjectBoundInbound: false);

    /// <summary>Explicit non-production dispatch path for deterministic scenario fixtures only.</summary>
    internal ResourceDeliveryOrderSnapshot CreateScenarioResourceDeliveryOrder(
        string orderId, string vehicleId, string sourceId, string destinationFacilityId, int quantity) =>
        CreateResourceDeliveryOrderCore(orderId, vehicleId, sourceId, destinationFacilityId,
            quantity, allowProjectBoundInbound: false, allowScenarioFixture: true);

    internal ResourceDeliveryOrderSnapshot CreateResourceDeliveryOrderCore(
        string orderId, string vehicleId, string sourceId, string destinationFacilityId,
        int quantity, bool allowProjectBoundInbound, bool allowScenarioFixture = false)
    {
        var vehicle = VehicleById(vehicleId);
        if (!vehicle.IsCommissioned && !(allowScenarioFixture && IsScenarioVehicle(vehicleId)
            && !RequiresCommissioning(vehicleId)))
            throw new InvalidOperationException($"Vehicle {vehicleId} must complete simulation-backed test-drive commissioning before resource dispatch.");
        if (string.IsNullOrWhiteSpace(orderId)) throw new ArgumentException("An order ID is required.", nameof(orderId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (_resourceDeliveryOrders.ContainsKey(orderId))
            throw new InvalidOperationException($"Delivery order {orderId} already exists in this simulation.");
        if (_resourceDeliveryOrders.Values.Any(existing =>
            existing.VehicleId == vehicleId && existing.Status != ResourceDeliveryOrderStatus.Completed))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has an active delivery order.");

        if (!_resourceSources.TryGetValue(sourceId, out var sourceRegistration))
            throw new InvalidOperationException($"Unknown resource source {sourceId}.");
        var resource = sourceRegistration.Source.Profile.Resource;
        var receiver = FacilityById(destinationFacilityId);
        if (!allowProjectBoundInbound && _resourceDeliveryOrders.Values.Any(existing =>
            StringComparer.Ordinal.Equals(existing.DestinationFacilityId, destinationFacilityId)
            && existing.Resource == resource
            && existing.ConstructionProjectId is not null
            && existing.Status != ResourceDeliveryOrderStatus.Completed))
            throw new InvalidOperationException(
                $"Facility {destinationFacilityId} has an active project-bound inbound order for {resource}; use a project-bound order or wait for it to complete.");

        if (receiver.Stock.Capacity is int capacity)
        {
            var activeInboundCapacity = _resourceDeliveryOrders.Values
                .Where(existing => StringComparer.Ordinal.Equals(existing.DestinationFacilityId, destinationFacilityId)
                    && existing.Status != ResourceDeliveryOrderStatus.Completed)
                .Aggregate(0, (total, existing) => checked(total + existing.PlannedQuantity));
            var remainingCapacity = Math.Max(0,
                checked(capacity - receiver.Stock.TotalQuantity - activeInboundCapacity));
            if (quantity > remainingCapacity)
                throw new InvalidOperationException(
                    $"Receiver {destinationFacilityId} has room for only {remainingCapacity} additional units after stock and active inbound orders.");
        }

        var plan = PlanResourceDeliveryTrip(vehicleId, sourceId, destinationFacilityId);
        if (!plan.IsFeasible)
            throw new InvalidOperationException("The delivery trip is not feasible with the current vehicle, source, receiver, and route state.");
        if (quantity > plan.PlannedDeliveryQuantity)
            throw new InvalidOperationException($"Requested quantity {quantity} exceeds the currently feasible quantity {plan.PlannedDeliveryQuantity}.");
        if (plan.UnstagedIntersectionNodeIds.Count > 0)
            throw new InvalidOperationException("A delivery order cannot start or end a route leg inside a controlled intersection.");
        if (_intersectionReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has a pending controlled-intersection passage.");

        if (_resourceAcquisitionJobs.TryGetValue(vehicleId, out var priorAcquisition))
        {
            if (!priorAcquisition.IsComplete)
                throw new InvalidOperationException($"Vehicle {vehicleId} already has an active resource acquisition job.");
            _resourceAcquisitionJobs.Remove(vehicleId);
        }

        var order = new ResourceDeliveryOrder(orderId, vehicleId, sourceId,
            destinationFacilityId, resource, quantity, plan);
        _resourceDeliveryOrders.Add(orderId, order);
        _events.Add($"delivery.order.accepted:{orderId}:{vehicleId}:{sourceId}->{destinationFacilityId}:quantity={quantity}");
        return order.Snapshot();
    }

    public ResourceDeliveryOrderSnapshot GetResourceDeliveryOrder(string orderId) =>
        _resourceDeliveryOrders.TryGetValue(orderId, out var order)
            ? order.Snapshot()
            : throw new InvalidOperationException($"Unknown delivery order {orderId}.");

    /// <summary>
    /// Executes one action from a planned route through the shared movement and
    /// controlled-intersection authorities. The state object is deliberately independent
    /// of ResourceDeliveryOrder so typed bulk shipments can reuse this exact executor.
    /// </summary>
    internal bool AdvancePlannedDeliveryRoute(
        string orderId,
        string vehicleId,
        IReadOnlyList<ResourceDeliveryRouteAction> routeActions,
        ResourceDeliveryLeg leg,
        ResourceDeliveryRouteExecutionState execution)
    {
        ArgumentNullException.ThrowIfNull(routeActions);
        ArgumentNullException.ThrowIfNull(execution);
        var actions = routeActions.Where(action => action.Leg == leg).ToArray();
        var index = execution.RouteActionIndices.GetValueOrDefault(leg);
        if (index >= actions.Length) return true;

        var action = actions[index];
        if (action.Kind == ResourceDeliveryRouteActionKind.Move)
        {
            Move(vehicleId, action.SegmentIds);
            execution.RouteActionIndices[leg] = index + 1;
            return index + 1 >= actions.Length;
        }

        if (action.Kind != ResourceDeliveryRouteActionKind.IntersectionPassage
            || action.IntersectionId is null || action.SegmentIds.Count != 2)
            throw new InvalidOperationException($"Order {orderId} has an unsupported route action.");

        if (execution.PendingReservationId is null)
        {
            var reservation = RequestIntersectionPassage(action.IntersectionId, vehicleId,
                action.SegmentIds[0], action.SegmentIds[1]);
            execution.PendingIntersectionId = action.IntersectionId;
            execution.PendingReservationId = reservation.Id;
            return false;
        }

        if (execution.PendingIntersectionId != action.IntersectionId)
            throw new InvalidOperationException($"Order {orderId} has a pending reservation for a different intersection.");

        var pendingIntersectionId = execution.PendingIntersectionId
            ?? throw new InvalidOperationException($"Order {orderId} has a reservation without an intersection ID.");
        var pendingReservationId = execution.PendingReservationId;
        var intersection = Intersections[pendingIntersectionId];
        var current = intersection.Reservations.SingleOrDefault(item => item.Id == pendingReservationId)
            ?? throw new InvalidOperationException($"Order {orderId} lost reservation {pendingReservationId}.");

        if (current.Status == IntersectionReservationStatus.Cancelled)
        {
            execution.PendingIntersectionId = null;
            execution.PendingReservationId = null;
            return false;
        }

        if (current.Status == IntersectionReservationStatus.Cleared)
        {
            execution.PendingIntersectionId = null;
            execution.PendingReservationId = null;
            execution.RouteActionIndices[leg] = index + 1;
            return index + 1 >= actions.Length;
        }

        if (current.Status is not (IntersectionReservationStatus.Requested
            or IntersectionReservationStatus.Granted or IntersectionReservationStatus.Occupied))
            throw new InvalidOperationException($"Order {orderId} cannot continue reservation {current.Id} in state {current.Status}.");

        AdvanceTrafficTick();
        var advanced = intersection.Reservations.Single(item => item.Id == current.Id);
        if (advanced.Status == IntersectionReservationStatus.Cleared)
        {
            execution.PendingIntersectionId = null;
            execution.PendingReservationId = null;
            execution.RouteActionIndices[leg] = index + 1;
            return index + 1 >= actions.Length;
        }
        return false;
    }

    private bool AdvanceResourceDeliveryRoute(ResourceDeliveryOrder order, ResourceDeliveryLeg leg) =>
        AdvancePlannedDeliveryRoute(order.OrderId, order.VehicleId, order.Plan.RouteActions, leg, order.RouteExecution);

    /// <summary>
    /// Performs one deterministic order step. Replaying an operation ID with identical
    /// arguments returns its original snapshot; changing arguments under that ID conflicts.
    /// The journal is in-memory and protects retries within this Simulation instance only.
    /// </summary>
    public ResourceDeliveryOrderSnapshot AdvanceResourceDeliveryOrder(
        string orderId, string operationId, int acquisitionTicks = 1)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("An operation ID is required.", nameof(operationId));
        if (acquisitionTicks <= 0) throw new ArgumentOutOfRangeException(nameof(acquisitionTicks));
        if (!_resourceDeliveryOrders.TryGetValue(orderId, out var order))
            throw new InvalidOperationException($"Unknown delivery order {orderId}.");

        var key = (orderId, operationId);
        if (_resourceDeliveryOperations.TryGetValue(key, out var replay))
        {
            if (replay.AcquisitionTicks != acquisitionTicks)
                throw new InvalidOperationException($"Operation {operationId} was already used with different arguments.");
            return replay.Result;
        }

        if (order.Status == ResourceDeliveryOrderStatus.Completed)
        {
            var completed = order.Snapshot();
            _resourceDeliveryOperations.Add(key, (acquisitionTicks, completed));
            return completed;
        }

        var stepStatus = order.Status == ResourceDeliveryOrderStatus.Blocked
            ? order.ResumeStatus : order.Status;
        order.Status = stepStatus;
        order.BlockReason = null;

        try
        {
            _ = VehicleById(order.VehicleId);
            switch (stepStatus)
            {
                case ResourceDeliveryOrderStatus.Accepted:
                case ResourceDeliveryOrderStatus.Outbound:
                    if (AdvanceResourceDeliveryRoute(order, ResourceDeliveryLeg.Outbound))
                        order.Status = ResourceDeliveryOrderStatus.Acquiring;
                    break;

                case ResourceDeliveryOrderStatus.Acquiring:
                    var captured = AcquireResource(order.VehicleId, order.SourceId,
                        acquisitionTicks, order.PlannedQuantity);
                    order.AcquiredQuantity = checked(order.AcquiredQuantity + captured);
                    if (order.AcquiredQuantity == order.PlannedQuantity)
                        order.Status = ResourceDeliveryOrderStatus.Delivering;
                    else if (_resourceSources[order.SourceId].Source.RemainingStock == 0)
                    {
                        order.ResumeStatus = ResourceDeliveryOrderStatus.Acquiring;
                        order.Status = ResourceDeliveryOrderStatus.Blocked;
                        order.BlockReason = $"Source depleted after {order.AcquiredQuantity} of {order.PlannedQuantity} units.";
                    }
                    break;

                case ResourceDeliveryOrderStatus.Delivering:
                    if (!order.DeliveryRouteComplete)
                    {
                        if (AdvanceResourceDeliveryRoute(order, ResourceDeliveryLeg.Delivery))
                            order.DeliveryRouteComplete = true;
                    }
                    else
                    {
                        var manifest = CargoManifest.Single(order.Resource, order.PlannedQuantity);
                        var receipt = UnloadCargo(order.VehicleId, order.DestinationFacilityId, manifest);
                        order.DeliveryReceiptId = receipt.Id;
                        order.Status = ResourceDeliveryOrderStatus.Returning;
                    }
                    break;

                case ResourceDeliveryOrderStatus.Returning:
                    if (AdvanceResourceDeliveryRoute(order, ResourceDeliveryLeg.Return))
                        order.Status = ResourceDeliveryOrderStatus.Completed;
                    break;

                default:
                    throw new InvalidOperationException($"Order {orderId} cannot advance from {stepStatus}.");
            }
        }
        catch (InvalidOperationException exception)
        {
            order.ResumeStatus = stepStatus;
            order.Status = ResourceDeliveryOrderStatus.Blocked;
            order.BlockReason = exception.Message;
        }

        order.LastOperationId = operationId;
        var result = order.Snapshot();
        _resourceDeliveryOperations.Add(key, (acquisitionTicks, result));
        _events.Add($"delivery.order.advanced:{orderId}:{operationId}:{result.Status}:acquired={result.AcquiredQuantity}");
        return result;
    }
}
