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
    string? BlockReason);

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
    internal ResourceDeliveryTripPlan Plan { get; }

    public ResourceDeliveryOrderSnapshot Snapshot() => new(
        OrderId, Status, VehicleId, SourceId, DestinationFacilityId, Resource,
        PlannedQuantity, AcquiredQuantity, ReturnNodeId, DeliveryReceiptId,
        LastOperationId, BlockReason);
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, ResourceDeliveryOrder> _resourceDeliveryOrders = new(StringComparer.Ordinal);
    private readonly Dictionary<(string OrderId, string OperationId), (int AcquisitionTicks, ResourceDeliveryOrderSnapshot Result)> _resourceDeliveryOperations = new();

    /// <summary>
    /// Accepts one bounded, single-vehicle source-to-facility delivery order. The first
    /// executor deliberately rejects controlled-junction circuits until passage request,
    /// grant, occupancy, and clearance are all composed into replayable order steps.
    /// </summary>
    public ResourceDeliveryOrderSnapshot CreateResourceDeliveryOrder(
        string orderId, string vehicleId, string sourceId, string destinationFacilityId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(orderId)) throw new ArgumentException("An order ID is required.", nameof(orderId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (_resourceDeliveryOrders.ContainsKey(orderId))
            throw new InvalidOperationException($"Delivery order {orderId} already exists in this simulation.");

        var plan = PlanResourceDeliveryTrip(vehicleId, sourceId, destinationFacilityId);
        if (!plan.IsFeasible)
            throw new InvalidOperationException("The delivery trip is not feasible with the current vehicle, source, receiver, and route state.");
        if (quantity > plan.PlannedDeliveryQuantity)
            throw new InvalidOperationException($"Requested quantity {quantity} exceeds the currently feasible quantity {plan.PlannedDeliveryQuantity}.");
        if (plan.RequiresIntersectionPassage || plan.UnstagedIntersectionNodeIds.Count > 0)
            throw new InvalidOperationException("This first order executor requires a circuit without controlled-intersection passages.");

        if (_resourceAcquisitionJobs.TryGetValue(vehicleId, out var priorAcquisition))
        {
            if (!priorAcquisition.IsComplete)
                throw new InvalidOperationException($"Vehicle {vehicleId} already has an active resource acquisition job.");
            _resourceAcquisitionJobs.Remove(vehicleId);
        }

        var order = new ResourceDeliveryOrder(orderId, vehicleId, sourceId,
            destinationFacilityId, _resourceSources[sourceId].Source.Profile.Resource, quantity, plan);
        _resourceDeliveryOrders.Add(orderId, order);
        _events.Add($"delivery.order.accepted:{orderId}:{vehicleId}:{sourceId}->{destinationFacilityId}:quantity={quantity}");
        return order.Snapshot();
    }

    public ResourceDeliveryOrderSnapshot GetResourceDeliveryOrder(string orderId) =>
        _resourceDeliveryOrders.TryGetValue(orderId, out var order)
            ? order.Snapshot()
            : throw new InvalidOperationException($"Unknown delivery order {orderId}.");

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
            var vehicle = VehicleById(order.VehicleId);
            switch (stepStatus)
            {
                case ResourceDeliveryOrderStatus.Accepted:
                case ResourceDeliveryOrderStatus.Outbound:
                    if (vehicle.NodeId != order.Plan.SourceNodeId)
                        Move(order.VehicleId, order.Plan.OutboundSegmentIds);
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
                        if (vehicle.NodeId != order.Plan.DestinationNodeId)
                            Move(order.VehicleId, order.Plan.DeliverySegmentIds);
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
                    if (vehicle.NodeId != order.ReturnNodeId)
                        Move(order.VehicleId, order.Plan.ReturnSegmentIds);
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
