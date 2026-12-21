namespace ConstructorBots.Simulation;

public enum ResourceDeliveryLeg { Outbound, Delivery, Return }

public enum ResourceDeliveryRouteActionKind { Move, IntersectionPassage }

/// <summary>
/// One deterministic command-shaped slice of a delivery route. A passage action
/// consumes its incoming/outgoing segment pair through the existing reservation
/// protocol; a move action contains only ordinary segments outside conflict zones.
/// </summary>
public sealed record ResourceDeliveryRouteAction(
    ResourceDeliveryLeg Leg,
    ResourceDeliveryRouteActionKind Kind,
    IReadOnlyList<string> SegmentIds,
    int EnergyRequired,
    string? IntersectionId = null,
    string? JunctionNodeId = null,
    int TraversalTicks = 0);

/// <summary>One controlled-junction handoff required to traverse a delivery-circuit leg.</summary>
public sealed record ResourceDeliveryIntersectionPassage(
    ResourceDeliveryLeg Leg,
    string IntersectionId,
    string NodeId,
    string IncomingSegmentId,
    string OutgoingSegmentId,
    int TraversalTicks);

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
    bool RequiresIntersectionPassage,
    IReadOnlyList<ResourceDeliveryIntersectionPassage> IntersectionPassages,
    IReadOnlyList<string> UnstagedIntersectionNodeIds)
{
    public IReadOnlyList<ResourceDeliveryRouteAction> RouteActions { get; init; } = Array.Empty<ResourceDeliveryRouteAction>();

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
    public bool HasCompleteIntersectionPassagePlan => UnstagedIntersectionNodeIds.Count == 0;
    /// <summary>True only when every controlled junction can be traversed as a complete reserved passage.</summary>
    public bool HasExecutableIntersectionPassages => HasCompleteIntersectionPassagePlan;
    public bool IsFeasible => HasRequiredTools && HasCargoSpace && HasSourceStock
        && HasDestinationCapacity && HasCircuitEnergy && HasExecutableIntersectionPassages;
}

public sealed partial class Simulation
{
    /// <summary>
    /// Plans a complete source-to-facility delivery circuit and return to the vehicle's
    /// starting node. Every leg uses the existing deterministic lowest-energy route
    /// planner. No movement, capture, reservation, inventory transfer, or energy charge
    /// occurs. Controlled junctions are emitted as ordered incoming/outgoing handoff
    /// instructions; a route that starts or terminates inside a junction is explicitly
    /// marked unstaged because the reservation protocol requires a complete traversal.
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

        var circuit = PlanRouteCircuit(startNodeId, sourceNodeId, destinationNodeId);
        var outbound = circuit.OutboundSegmentIds;
        var delivery = circuit.DeliverySegmentIds;
        var returning = circuit.ReturnSegmentIds;
        var intersectionPassages = circuit.IntersectionPassages;
        var unstagedIntersectionNodes = circuit.UnstagedIntersectionNodeIds;
        var outboundEnergy = circuit.OutboundEnergyRequired;
        var deliveryEnergy = circuit.DeliveryEnergyRequired;
        var returnEnergy = circuit.ReturnEnergyRequired;
        var totalEnergy = circuit.TotalEnergyRequired;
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
            intersectionPassages.Count > 0 || unstagedIntersectionNodes.Count > 0,
            Array.AsReadOnly(intersectionPassages.ToArray()),
            Array.AsReadOnly(unstagedIntersectionNodes.ToArray()))
        {
            RouteActions = circuit.RouteActions
        };
    }

    /// <summary>Plans a reusable graph-based start/source/receiver/return circuit.</summary>
    internal PlannedRouteCircuit PlanRouteCircuit(string startNodeId, string sourceNodeId, string destinationNodeId)
    {
        if (string.IsNullOrWhiteSpace(startNodeId) || string.IsNullOrWhiteSpace(sourceNodeId)
            || string.IsNullOrWhiteSpace(destinationNodeId))
            throw new ArgumentException("A route circuit requires start, source, and receiver nodes.");
        var outbound = Tracks.FindRoute(startNodeId, sourceNodeId);
        var delivery = Tracks.FindRoute(sourceNodeId, destinationNodeId);
        var returning = Tracks.FindRoute(destinationNodeId, startNodeId);
        int EnergyFor(IReadOnlyList<string> ids) =>
            ids.Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);
        var passages = new List<ResourceDeliveryIntersectionPassage>();
        var unstaged = new SortedSet<string>(StringComparer.Ordinal);
        bool Describe(ResourceDeliveryLeg leg, string from, IReadOnlyList<string> ids)
        {
            var cursor = from;
            var blocked = false;
            if (_intersections.Values.Any(item => item.NodeId == cursor))
            { unstaged.Add(cursor); blocked = true; }
            for (var i = 0; i < ids.Count; i++)
            {
                var segment = Tracks.Segments.Single(item => item.Id == ids[i]);
                var next = segment.Other(cursor);
                var intersection = _intersections.Values.SingleOrDefault(item => item.NodeId == next);
                if (intersection is not null)
                {
                    if (i + 1 < ids.Count)
                        passages.Add(new ResourceDeliveryIntersectionPassage(leg, intersection.Id,
                            intersection.NodeId, segment.Id, ids[i + 1], intersection.TraversalTicks));
                    else { unstaged.Add(next); blocked = true; }
                }
                cursor = next;
            }
            return blocked;
        }
        var outBlocked = Describe(ResourceDeliveryLeg.Outbound, startNodeId, outbound);
        var deliveryBlocked = Describe(ResourceDeliveryLeg.Delivery, sourceNodeId, delivery);
        var returnBlocked = Describe(ResourceDeliveryLeg.Return, destinationNodeId, returning);
        int RangeEnergy(IReadOnlyList<string> ids, int offset, int count) =>
            ids.Skip(offset).Take(count).Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);
        IReadOnlyList<ResourceDeliveryRouteAction> Build(ResourceDeliveryLeg leg, IReadOnlyList<string> ids, bool blocked)
        {
            if (blocked || ids.Count == 0) return Array.Empty<ResourceDeliveryRouteAction>();
            var actions = new List<ResourceDeliveryRouteAction>();
            var cursor = 0;
            foreach (var passage in passages.Where(item => item.Leg == leg))
            {
                var incoming = -1;
                for (var i = cursor; i < ids.Count - 1; i++)
                    if (ids[i] == passage.IncomingSegmentId && ids[i + 1] == passage.OutgoingSegmentId)
                    { incoming = i; break; }
                if (incoming < 0) throw new InvalidOperationException($"Intersection passage {passage.IntersectionId} is not aligned with its route leg.");
                if (incoming > cursor)
                    actions.Add(new ResourceDeliveryRouteAction(leg, ResourceDeliveryRouteActionKind.Move,
                        Array.AsReadOnly(ids.Skip(cursor).Take(incoming - cursor).ToArray()),
                        RangeEnergy(ids, cursor, incoming - cursor)));
                actions.Add(new ResourceDeliveryRouteAction(leg, ResourceDeliveryRouteActionKind.IntersectionPassage,
                    Array.AsReadOnly(ids.Skip(incoming).Take(2).ToArray()),
                    RangeEnergy(ids, incoming, 2), passage.IntersectionId, passage.NodeId, passage.TraversalTicks));
                cursor = incoming + 2;
            }
            if (cursor < ids.Count)
                actions.Add(new ResourceDeliveryRouteAction(leg, ResourceDeliveryRouteActionKind.Move,
                    Array.AsReadOnly(ids.Skip(cursor).ToArray()), RangeEnergy(ids, cursor, ids.Count - cursor)));
            return Array.AsReadOnly(actions.ToArray());
        }
        var actions = new[] { Build(ResourceDeliveryLeg.Outbound, outbound, outBlocked),
            Build(ResourceDeliveryLeg.Delivery, delivery, deliveryBlocked),
            Build(ResourceDeliveryLeg.Return, returning, returnBlocked) }.SelectMany(item => item).ToArray();
        var outEnergy = EnergyFor(outbound);
        var deliveryEnergy = EnergyFor(delivery);
        var returnEnergy = EnergyFor(returning);
        return new PlannedRouteCircuit(Array.AsReadOnly(outbound.ToArray()),
            Array.AsReadOnly(delivery.ToArray()), Array.AsReadOnly(returning.ToArray()),
            outEnergy, deliveryEnergy, returnEnergy, checked(checked(outEnergy + deliveryEnergy) + returnEnergy),
            Array.AsReadOnly(passages.ToArray()), Array.AsReadOnly(unstaged.ToArray()),
            Array.AsReadOnly(actions));
    }


}

internal sealed record PlannedRouteCircuit(
    IReadOnlyList<string> OutboundSegmentIds,
    IReadOnlyList<string> DeliverySegmentIds,
    IReadOnlyList<string> ReturnSegmentIds,
    int OutboundEnergyRequired,
    int DeliveryEnergyRequired,
    int ReturnEnergyRequired,
    int TotalEnergyRequired,
    IReadOnlyList<ResourceDeliveryIntersectionPassage> IntersectionPassages,
    IReadOnlyList<string> UnstagedIntersectionNodeIds,
    IReadOnlyList<ResourceDeliveryRouteAction> RouteActions);

/// <summary>
/// Per-order cursor and pending reservation for the shared planned-route executor.
/// It contains no cargo or delivery policy, so distinct typed shipment workflows can
/// share movement and intersection scheduling without duplicating those authorities.
/// </summary>
internal sealed class ResourceDeliveryRouteExecutionState
{
    internal Dictionary<ResourceDeliveryLeg, int> RouteActionIndices { get; } = new();
    internal string? PendingIntersectionId { get; set; }
    internal string? PendingReservationId { get; set; }
}