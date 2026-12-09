namespace ConstructorBots.Simulation;

/// <summary>
/// Read-only feasibility for a complete graph-based resource delivery circuit:
/// vehicle start to source, source to receiver, then receiver back to the original
/// start node. This is a planning snapshot, not an order or movement transaction.
/// </summary>
public sealed record ResourceDeliveryTripPlan(
    string VehicleId,
    string SourceId,
    string DestinationFacilityId,
    string StartNodeId,
    string SourceNodeId,
    string DestinationNodeId,
    IReadOnlyList<string> OutboundSegmentIds,
    IReadOnlyList<string> DeliverySegmentIds,
    IReadOnlyList<string> ReturnSegmentIds,
    int OutboundEnergyRequired,
    int DeliveryEnergyRequired,
    int ReturnEnergyRequired,
    int TotalEnergyRequired,
    int EnergyAvailable,
    int FreeCargoCapacity,
    int SourceRemainingStock,
    int? DestinationFreeCapacity,
    int PlannedDeliveryQuantity,
    ResourceCollectionTool RequiredTool,
    VehicleTool EquippedTools,
    bool RequiresIntersectionPassage)
{
    private VehicleTool RequiredVehicleTool => RequiredTool switch
    {
        ResourceCollectionTool.HandCollection => VehicleTool.HandCollection,
        ResourceCollectionTool.HarvestingImplement => VehicleTool.HarvestingImplement,
        ResourceCollectionTool.MiningDrill => VehicleTool.MiningDrill,
        _ => VehicleTool.None
    };

    public bool HasRequiredTools =>
        (EquippedTools & (RequiredVehicleTool | VehicleTool.CargoHandling))
        == (RequiredVehicleTool | VehicleTool.CargoHandling);
    public bool HasCargoSpace => FreeCargoCapacity > 0;
    public bool HasSourceStock => SourceRemainingStock > 0;
    public bool HasDestinationCapacity => PlannedDeliveryQuantity > 0;
    public bool HasCircuitEnergy => EnergyAvailable >= TotalEnergyRequired;
    public bool IsFeasible => HasRequiredTools && HasCargoSpace && HasSourceStock
        && HasDestinationCapacity && HasCircuitEnergy;
}

public sealed partial class Simulation
{
    /// <summary>
    /// Plans a complete source-to-facility delivery circuit and return to the vehicle's
    /// starting node. Every leg uses the existing deterministic lowest-energy route
    /// planner. No movement, capture, reservation, inventory transfer, or energy charge
    /// occurs. Controlled junctions are reported for a future staged executor.
    /// </summary>
    public ResourceDeliveryTripPlan PlanResourceDeliveryTrip(
        string vehicleId, string sourceId, string destinationFacilityId)
    {
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleNotInLiftTransit(vehicleId);
        if (!_resourceSources.TryGetValue(sourceId, out var sourceRegistration))
            throw new InvalidOperationException($"Unknown resource source {sourceId}.");

        EnsureFacilityAvailable(destinationFacilityId);
        var destination = FacilityById(destinationFacilityId);
        if (destination.Kind == FacilityKind.Mine)
            throw new InvalidOperationException("A resource delivery destination cannot be a mine.");

        var startNodeId = vehicle.NodeId;
        var sourceNodeId = sourceRegistration.NodeId;
        var destinationNodeId = destination.NodeId;

        var outbound = Tracks.FindRoute(startNodeId, sourceNodeId);
        var delivery = Tracks.FindRoute(sourceNodeId, destinationNodeId);
        var returning = Tracks.FindRoute(destinationNodeId, startNodeId);

        int EnergyFor(IReadOnlyList<string> segmentIds) =>
            segmentIds.Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);

        bool CrossesControlledJunction(string fromNodeId, IReadOnlyList<string> segmentIds)
        {
            var cursor = fromNodeId;
            if (_intersections.Values.Any(intersection => intersection.NodeId == cursor)) return true;
            foreach (var segmentId in segmentIds)
            {
                var segment = Tracks.Segments.Single(item => item.Id == segmentId);
                cursor = segment.Other(cursor);
                if (_intersections.Values.Any(intersection => intersection.NodeId == cursor)) return true;
            }
            return false;
        }

        var outboundEnergy = EnergyFor(outbound);
        var deliveryEnergy = EnergyFor(delivery);
        var returnEnergy = EnergyFor(returning);
        var totalEnergy = checked(checked(outboundEnergy + deliveryEnergy) + returnEnergy);

        var freeCargo = vehicle.CargoCapacity - vehicle.CargoCount;
        var sourceStock = sourceRegistration.Source.RemainingStock;
        var resource = sourceRegistration.Source.Profile.Resource;
        var resourceHeadroom = int.MaxValue - destination.Stock[resource];
        int? inventoryHeadroom = destination.Stock.Capacity is int capacity
            ? Math.Max(0, capacity - destination.Stock.TotalQuantity)
            : null;
        int? destinationHeadroom = inventoryHeadroom is int bounded
            ? Math.Min(bounded, resourceHeadroom)
            : resourceHeadroom;
        var plannedQuantity = Math.Min(Math.Min(freeCargo, sourceStock), destinationHeadroom.Value);

        return new ResourceDeliveryTripPlan(
            vehicle.Id, sourceId, destinationFacilityId,
            startNodeId, sourceNodeId, destinationNodeId,
            Array.AsReadOnly(outbound.ToArray()),
            Array.AsReadOnly(delivery.ToArray()),
            Array.AsReadOnly(returning.ToArray()),
            outboundEnergy, deliveryEnergy, returnEnergy, totalEnergy, vehicle.Energy,
            freeCargo, sourceStock, destinationHeadroom, plannedQuantity,
            sourceRegistration.Source.Profile.RequiredTool, vehicle.Tools,
            CrossesControlledJunction(startNodeId, outbound)
                || CrossesControlledJunction(sourceNodeId, delivery)
                || CrossesControlledJunction(destinationNodeId, returning));
    }
}
