namespace ConstructorBots.Simulation;

public enum EarthworkBulkDeliveryOrderStatus
{
    Accepted,
    Outbound,
    Loading,
    Delivering,
    Returning,
    Completed,
    Blocked
}

/// <summary>Read-only state of a typed earthwork shipment circuit.</summary>
public sealed record EarthworkBulkDeliveryOrderSnapshot(
    string OrderId,
    EarthworkBulkDeliveryOrderStatus Status,
    string VehicleId,
    string ManifestId,
    string SourceNodeId,
    string ReceiverNodeId,
    string ReturnNodeId,
    double MeasuredVolumeCubicMetres,
    bool IsLoaded,
    string? ImportReceiptOperationId,
    string? LastOperationId,
    string? BlockReason,
    string? PendingIntersectionId,
    string? PendingReservationId);

/// <summary>
/// In-memory single-simulation bulk shipment. The manifest is not treated as loaded
/// cargo until the vehicle reaches the stockpile node and the loading step succeeds.
/// Receiver import is recorded only after the delivery route reaches the receiver.
/// Completion additionally requires the vehicle to return to its original node.
/// </summary>
public sealed class EarthworkBulkDeliveryOrder
{
    internal EarthworkBulkDeliveryOrder(
        string orderId,
        EarthworkBulkCargoManifest manifest,
        string sourceNodeId,
        string receiverNodeId,
        string receiverId,
        string receivingFormationId,
        string resultTerrainRevision,
        EarthworkMaterialDispositionLedger receiverLedger,
        PlannedRouteCircuit route)
    {
        OrderId = orderId;
        Manifest = manifest;
        SourceNodeId = sourceNodeId;
        ReceiverNodeId = receiverNodeId;
        ReceiverId = receiverId;
        ReceivingFormationId = receivingFormationId;
        ResultTerrainRevision = resultTerrainRevision;
        ReceiverLedger = receiverLedger;
        Route = route;
        ReturnNodeId = route is null ? string.Empty : string.Empty;
        Status = EarthworkBulkDeliveryOrderStatus.Accepted;
    }

    public string OrderId { get; }
    public EarthworkBulkCargoManifest Manifest { get; }
    public string VehicleId => Manifest.VehicleId;
    public string SourceNodeId { get; }
    public string ReceiverNodeId { get; }
    public string ReturnNodeId { get; internal set; } = string.Empty;
    public string ReceiverId { get; }
    public string ReceivingFormationId { get; }
    public string ResultTerrainRevision { get; }
    public EarthworkBulkDeliveryOrderStatus Status { get; internal set; }
    public bool IsLoaded { get; internal set; }
    public string? ImportReceiptOperationId { get; internal set; }
    public string? LastOperationId { get; internal set; }
    public string? BlockReason { get; internal set; }
    internal EarthworkBulkDeliveryOrderStatus ResumeStatus { get; set; }
    internal PlannedRouteCircuit Route { get; }
    internal ResourceDeliveryRouteExecutionState RouteExecution { get; } = new();
    internal EarthworkMaterialDispositionLedger ReceiverLedger { get; }
    internal Dictionary<string, (string Fingerprint, EarthworkBulkDeliveryOrderSnapshot Result)> Operations { get; } =
        new(StringComparer.Ordinal);

    public EarthworkBulkDeliveryOrderSnapshot Snapshot() => new(
        OrderId, Status, VehicleId, Manifest.ManifestId, SourceNodeId, ReceiverNodeId,
        ReturnNodeId, Manifest.MeasuredVolumeCubicMetres, IsLoaded, ImportReceiptOperationId,
        LastOperationId, BlockReason, RouteExecution.PendingIntersectionId,
        RouteExecution.PendingReservationId);
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, EarthworkBulkDeliveryOrder> _earthworkBulkDeliveryOrders =
        new(StringComparer.Ordinal);

    /// <summary>
    /// Accepts a typed stockpile-to-receiver shipment circuit. Nodes are explicit because
    /// stockpiles and formations are not ResourceKind facilities. No movement or import
    /// occurs at acceptance.
    /// </summary>
    public EarthworkBulkDeliveryOrderSnapshot CreateEarthworkBulkDeliveryOrder(
        string orderId,
        EarthworkBulkCargoManifest manifest,
        VehicleArchitectureResultant vehicleBuild,
        EarthworkMaterialDispositionLedger sourceLedger,
        EarthworkMaterialDispositionLedger receiverLedger,
        string sourceNodeId,
        string receiverNodeId,
        string receiverId,
        string receivingFormationId,
        string resultTerrainRevision)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            throw new ArgumentException("A bulk delivery order ID is required.", nameof(orderId));
        if (_earthworkBulkDeliveryOrders.ContainsKey(orderId))
            throw new InvalidOperationException($"Bulk delivery order {orderId} already exists.");
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(vehicleBuild);
        ArgumentNullException.ThrowIfNull(sourceLedger);
        ArgumentNullException.ThrowIfNull(receiverLedger);
        if (string.IsNullOrWhiteSpace(sourceNodeId) || string.IsNullOrWhiteSpace(receiverNodeId)
            || string.IsNullOrWhiteSpace(receiverId) || string.IsNullOrWhiteSpace(receivingFormationId)
            || string.IsNullOrWhiteSpace(resultTerrainRevision))
            throw new ArgumentException("Bulk shipment source, receiver, formation, and resulting terrain revision are required.");
        if (!StringComparer.Ordinal.Equals(manifest.VehicleId, vehicleBuild.VehicleId))
            throw new InvalidOperationException("The bulk manifest vehicle does not match the supplied architecture.");
        if (!StringComparer.Ordinal.Equals(manifest.VehicleArchitectureFingerprint,
            global::ConstructorBots.Simulation.VehicleArchitectureFingerprint.Compute(vehicleBuild)))
            throw new InvalidOperationException("The bulk manifest architecture fingerprint does not match the supplied vehicle build.");
        if (!IsArchitectureBulkVolumeCapacityProven(manifest.VehicleId, vehicleBuild))
            throw new InvalidOperationException("The exact vehicle architecture has no complete bulk-volume commissioning proof.");
        var vehicle = VehicleById(manifest.VehicleId);
        if (!vehicle.IsCommissioned)
            throw new InvalidOperationException($"Vehicle {vehicle.Id} must be commissioned before bulk dispatch.");
        if ((vehicle.Tools & VehicleTool.CargoHandling) != VehicleTool.CargoHandling)
            throw new InvalidOperationException($"Vehicle {vehicle.Id} requires the CargoHandling tool for bulk loading and unloading.");
        if (!StringComparer.Ordinal.Equals(sourceLedger.EvidenceId, manifest.EvidenceId)
            || !StringComparer.Ordinal.Equals(sourceLedger.TerrainRevision, manifest.SourceTerrainRevision))
            throw new InvalidOperationException("The supplied source ledger does not match the manifest's Physics evidence and terrain revision.");
        if (!sourceLedger.OwnsStockpileWithdrawalOperation(manifest.WithdrawalOperationId,
            manifest.StockpileId, manifest.Material, manifest.MeasuredVolumeCubicMetres, "m^3"))
            throw new InvalidOperationException("The source ledger does not own the manifest's exact stockpile withdrawal.");
        if (_earthworkBulkDeliveryOrders.Values.Any(item =>
            item.VehicleId == manifest.VehicleId && item.Status != EarthworkBulkDeliveryOrderStatus.Completed))
            throw new InvalidOperationException($"Vehicle {manifest.VehicleId} already has an active bulk shipment.");
        if (_resourceDeliveryOrders.Values.Any(item =>
            item.VehicleId == manifest.VehicleId && item.Status != ResourceDeliveryOrderStatus.Completed))
            throw new InvalidOperationException($"Vehicle {manifest.VehicleId} already has an active resource delivery.");
        if (_intersectionReservationByVehicle.ContainsKey(manifest.VehicleId))
            throw new InvalidOperationException($"Vehicle {manifest.VehicleId} already has a pending controlled-intersection passage.");

        var route = PlanRouteCircuit(vehicle.NodeId, sourceNodeId, receiverNodeId);
        if (route.UnstagedIntersectionNodeIds.Count > 0)
            throw new InvalidOperationException("A bulk shipment cannot start or terminate a route leg inside a controlled intersection.");
        if (vehicle.Energy < route.TotalEnergyRequired)
            throw new InvalidOperationException("The vehicle does not have enough energy for the complete bulk shipment circuit.");

        var order = new EarthworkBulkDeliveryOrder(orderId, manifest, sourceNodeId, receiverNodeId,
            receiverId, receivingFormationId, resultTerrainRevision, receiverLedger, route)
        {
            ReturnNodeId = vehicle.NodeId
        };
        _earthworkBulkDeliveryOrders.Add(orderId, order);
        _events.Add($"earthwork.bulk.order.accepted:{orderId}:{manifest.ManifestId}:{manifest.MeasuredVolumeCubicMetres:R}m3:{sourceNodeId}->{receiverNodeId}");
        return order.Snapshot();
    }

    public EarthworkBulkDeliveryOrderSnapshot GetEarthworkBulkDeliveryOrder(string orderId) =>
        _earthworkBulkDeliveryOrders.TryGetValue(orderId, out var order)
            ? order.Snapshot()
            : throw new InvalidOperationException($"Unknown bulk delivery order {orderId}.");

    /// <summary>
    /// Advances one deterministic shipment step. Identical operation retries return
    /// their original snapshot; reusing an operation ID with changed arguments fails.
    /// </summary>
    public EarthworkBulkDeliveryOrderSnapshot AdvanceEarthworkBulkDeliveryOrder(
        string orderId, string operationId)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A bulk shipment operation ID is required.", nameof(operationId));
        if (!_earthworkBulkDeliveryOrders.TryGetValue(orderId, out var order))
            throw new InvalidOperationException($"Unknown bulk delivery order {orderId}.");
        const string fingerprint = "advance";
        if (order.Operations.TryGetValue(operationId, out var replay))
        {
            if (!StringComparer.Ordinal.Equals(replay.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Bulk shipment operation {operationId} was replayed with different arguments.");
            return replay.Result;
        }

        if (order.Status == EarthworkBulkDeliveryOrderStatus.Completed)
        {
            var completed = order.Snapshot();
            order.Operations.Add(operationId, (fingerprint, completed));
            return completed;
        }

        var stepStatus = order.Status == EarthworkBulkDeliveryOrderStatus.Blocked
            ? order.ResumeStatus : order.Status;
        order.Status = stepStatus;
        order.BlockReason = null;
        try
        {
            var vehicle = VehicleById(order.VehicleId);
            switch (stepStatus)
            {
                case EarthworkBulkDeliveryOrderStatus.Accepted:
                case EarthworkBulkDeliveryOrderStatus.Outbound:
                    if (AdvancePlannedDeliveryRoute(order.OrderId, order.VehicleId,
                        order.Route.RouteActions, ResourceDeliveryLeg.Outbound, order.RouteExecution))
                        order.Status = EarthworkBulkDeliveryOrderStatus.Loading;
                    else
                        order.Status = EarthworkBulkDeliveryOrderStatus.Outbound;
                    break;

                case EarthworkBulkDeliveryOrderStatus.Loading:
                    if (!StringComparer.Ordinal.Equals(vehicle.NodeId, order.SourceNodeId))
                        throw new InvalidOperationException("Bulk loading requires the vehicle to be physically at the declared stockpile node.");
                    if (order.IsLoaded)
                        throw new InvalidOperationException("The bulk manifest has already been loaded.");
                    if ((vehicle.Tools & VehicleTool.CargoHandling) != VehicleTool.CargoHandling)
                        throw new InvalidOperationException("CargoHandling capability is required at the loading point.");
                    order.IsLoaded = true;
                    order.Status = EarthworkBulkDeliveryOrderStatus.Delivering;
                    _events.Add($"earthwork.bulk.loaded:{order.OrderId}:{order.Manifest.ManifestId}:{order.Manifest.MeasuredVolumeCubicMetres:R}m3");
                    break;

                case EarthworkBulkDeliveryOrderStatus.Delivering:
                    if (!order.IsLoaded)
                        throw new InvalidOperationException("A bulk shipment cannot depart before its manifest is loaded.");
                    if (AdvancePlannedDeliveryRoute(order.OrderId, order.VehicleId,
                        order.Route.RouteActions, ResourceDeliveryLeg.Delivery, order.RouteExecution))
                    {
                        if (!StringComparer.Ordinal.Equals(vehicle.NodeId, order.ReceiverNodeId))
                            throw new InvalidOperationException("The delivery route completed without placing the vehicle at its declared receiver node.");
                        var handoff = new EarthworkBulkPhysicalHandoff(
                            $"{order.OrderId}:receiver-handoff", order.Manifest.ManifestId,
                            order.Manifest.EvidenceId, order.Manifest.SourceTerrainRevision,
                            order.Manifest.Material, order.ReceiverId, order.ReceivingFormationId,
                            order.ResultTerrainRevision, order.Manifest.MeasuredVolumeCubicMetres, "m^3");
                        var receipt = order.ReceiverLedger.RecordPhysicalImport(handoff);
                        if (receipt.IsReplay)
                            throw new InvalidOperationException("The receiver ledger returned a replay marker for a new physical handoff operation.");
                        order.ImportReceiptOperationId = receipt.OperationId;
                        order.Status = EarthworkBulkDeliveryOrderStatus.Returning;
                        _events.Add($"earthwork.bulk.imported:{order.OrderId}:{receipt.OperationId}:{receipt.Quantity:R}m3");
                    }
                    break;

                case EarthworkBulkDeliveryOrderStatus.Returning:
                    if (AdvancePlannedDeliveryRoute(order.OrderId, order.VehicleId,
                        order.Route.RouteActions, ResourceDeliveryLeg.Return, order.RouteExecution))
                    {
                        if (!StringComparer.Ordinal.Equals(vehicle.NodeId, order.ReturnNodeId))
                            throw new InvalidOperationException("The return route completed away from the vehicle's original node.");
                        order.Status = EarthworkBulkDeliveryOrderStatus.Completed;
                        _events.Add($"earthwork.bulk.completed:{order.OrderId}:{order.Manifest.ManifestId}");
                    }
                    break;

                default:
                    throw new InvalidOperationException($"Bulk shipment {orderId} cannot advance from {stepStatus}.");
            }
        }
        catch (InvalidOperationException exception)
        {
            order.ResumeStatus = stepStatus;
            order.Status = EarthworkBulkDeliveryOrderStatus.Blocked;
            order.BlockReason = exception.Message;
        }

        order.LastOperationId = operationId;
        var result = order.Snapshot();
        order.Operations.Add(operationId, (fingerprint, result));
        _events.Add($"earthwork.bulk.advanced:{orderId}:{operationId}:{result.Status}");
        return result;
    }
}
