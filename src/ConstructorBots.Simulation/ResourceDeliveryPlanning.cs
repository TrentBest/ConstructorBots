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

        var outbound = Tracks.FindRoute(startNodeId, sourceNodeId);
        var delivery = Tracks.FindRoute(sourceNodeId, destinationNodeId);
        var returning = Tracks.FindRoute(destinationNodeId, startNodeId);

        int EnergyFor(IReadOnlyList<string> segmentIds) =>
            segmentIds.Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);

        var intersectionPassages = new List<ResourceDeliveryIntersectionPassage>();
        var unstagedIntersectionNodes = new SortedSet<string>(StringComparer.Ordinal);

        bool DescribePassages(ResourceDeliveryLeg leg, string fromNodeId, IReadOnlyList<string> segmentIds)
        {
            var cursor = fromNodeId;
            var unstaged = false;
            var startingIntersection = _intersections.Values.SingleOrDefault(item => item.NodeId == cursor);
            if (startingIntersection is not null)
            {
                unstagedIntersectionNodes.Add(cursor);
                unstaged = true;
            }

            for (var index = 0; index < segmentIds.Count; index++)
            {
                var segment = Tracks.Segments.Single(item => item.Id == segmentIds[index]);
                var nextNode = segment.Other(cursor);
                var intersection = _intersections.Values.SingleOrDefault(item => item.NodeId == nextNode);
                if (intersection is not null)
                {
                    if (index + 1 < segmentIds.Count)
                    {
                        intersectionPassages.Add(new ResourceDeliveryIntersectionPassage(
                            leg, intersection.Id, intersection.NodeId, segment.Id,
                            segmentIds[index + 1], intersection.TraversalTicks));
                    }
                    else
                    {
                        // The existing reservation contract is a through-passage. A
                        // route ending at the conflict node cannot be executed safely.
                        unstagedIntersectionNodes.Add(nextNode);
                        unstaged = true;
                    }
                }
                cursor = nextNode;
            }
            return unstaged;
        }

        var outboundUnstaged = DescribePassages(ResourceDeliveryLeg.Outbound, startNodeId, outbound);
        var deliveryUnstaged = DescribePassages(ResourceDeliveryLeg.Delivery, sourceNodeId, delivery);
        var returnUnstaged = DescribePassages(ResourceDeliveryLeg.Return, destinationNodeId, returning);

        var outboundEnergy = EnergyFor(outbound);
        var deliveryEnergy = EnergyFor(delivery);
        var returnEnergy = EnergyFor(returning);
        var totalEnergy = checked(checked(outboundEnergy + deliveryEnergy) + returnEnergy);

        int EnergyForRange(IReadOnlyList<string> segmentIds, int start, int count) =>
            segmentIds.Skip(start).Take(count).Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);

        IReadOnlyList<ResourceDeliveryRouteAction> BuildRouteActions(
            ResourceDeliveryLeg leg, IReadOnlyList<string> segmentIds, bool unstaged)
        {
            if (unstaged || segmentIds.Count == 0) return Array.Empty<ResourceDeliveryRouteAction>();
            var actions = new List<ResourceDeliveryRouteAction>();
            var cursor = 0;
            foreach (var passage in intersectionPassages.Where(item => item.Leg == leg))
            {
                var incomingIndex = -1;
                for (var index = cursor; index < segmentIds.Count - 1; index++)
                    if (segmentIds[index] == passage.IncomingSegmentId
                        && segmentIds[index + 1] == passage.OutgoingSegmentId)
                    {
                        incomingIndex = index;
                        break;
                    }
                if (incomingIndex < 0)
                    throw new InvalidOperationException($"Intersection passage {passage.IntersectionId} is not aligned with its route leg.");
                if (incomingIndex > cursor)
                {
                    var moveSegments = Array.AsReadOnly(segmentIds.Skip(cursor).Take(incomingIndex - cursor).ToArray());
                    actions.Add(new ResourceDeliveryRouteAction(
                        leg, ResourceDeliveryRouteActionKind.Move, moveSegments,
                        EnergyForRange(segmentIds, cursor, incomingIndex - cursor)));
                }
                var passageSegments = Array.AsReadOnly(segmentIds.Skip(incomingIndex).Take(2).ToArray());
                actions.Add(new ResourceDeliveryRouteAction(
                    leg, ResourceDeliveryRouteActionKind.IntersectionPassage, passageSegments,
                    EnergyForRange(segmentIds, incomingIndex, 2),
                    passage.IntersectionId, passage.NodeId, passage.TraversalTicks));
                cursor = incomingIndex + 2;
            }
            if (cursor < segmentIds.Count)
            {
                var moveSegments = Array.AsReadOnly(segmentIds.Skip(cursor).ToArray());
                actions.Add(new ResourceDeliveryRouteAction(
                    leg, ResourceDeliveryRouteActionKind.Move, moveSegments,
                    EnergyForRange(segmentIds, cursor, segmentIds.Count - cursor)));
            }
            return Array.AsReadOnly(actions.ToArray());
        }

        var routeActions = new[]
        {
            BuildRouteActions(ResourceDeliveryLeg.Outbound, outbound, outboundUnstaged),
            BuildRouteActions(ResourceDeliveryLeg.Delivery, delivery, deliveryUnstaged),
            BuildRouteActions(ResourceDeliveryLeg.Return, returning, returnUnstaged)
        }.SelectMany(actions => actions).ToArray();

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
            RouteActions = Array.AsReadOnly(routeActions)
        };
    }
}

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
