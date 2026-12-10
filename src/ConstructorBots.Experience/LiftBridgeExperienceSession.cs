using ConstructorBots.Simulation;
using SimulationWorld = ConstructorBots.Simulation.Simulation;

namespace ConstructorBots.Experience;

public sealed record LiftBridgeVehicleSnapshot(
    string Id,
    string NodeId,
    int Energy,
    int CargoCount);

public sealed record LiftBridgeExperienceSnapshot(
    string BridgeId,
    string SegmentId,
    string State,
    int TraversalTicks,
    BridgeTransitReservation? Occupant,
    IReadOnlyList<BridgeTransitReservation> Reservations,
    IReadOnlyList<LiftBridgeVehicleSnapshot> Vehicles,
    IReadOnlyList<string> RecentEvents)
{
    public int QueuedCount => Reservations.Count(item => item.Status == BridgeTransitStatus.Queued);

    public bool CanRequestVesselPassage =>
        State == LiftBridgeState.LoweredOpenToTraffic.ToString();

    public bool CanCompleteVesselPassage =>
        State == LiftBridgeState.RaisedOpenToVessel.ToString();

    public bool CanAdvanceTrafficTick =>
        Occupant is not null
        || QueuedCount > 0
        || State == nameof(LiftBridgeState.DrainingTraffic)
        || State == nameof(LiftBridgeState.LoweringToTraffic);

    public bool CanQueueTransit(string vehicleId)
    {
        var vehicle = Vehicles.SingleOrDefault(item => item.Id == vehicleId);
        return vehicle is not null
            && (vehicle.NodeId == "west" || vehicle.NodeId == "east")
            && !Reservations.Any(item => item.VehicleId == vehicleId
                && item.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.OccupyingSpan);
    }
}

/// <summary>
/// Browser-facing command adapter for the authoritative lift-bridge state machine.
/// It exposes a bounded, synthetic gameplay crossing; it does not model water physics,
/// vessel geometry, structural capacity, or measured clearance.
/// </summary>
public sealed class LiftBridgeExperienceSession
{
    public const string BridgeId = "river-lift";
    public const string SegmentId = "lift-span";

    private readonly SimulationWorld _simulation;
    private readonly LiftBridgeCrossing _bridge;

    public LiftBridgeExperienceSession()
    {
        _simulation = new SimulationWorld();
        _simulation.Tracks.AddNode(new TrackNode("west", 0, 0));
        _simulation.Tracks.AddNode(new TrackNode("east", 4, 0));
        _simulation.Tracks.Add(new TrackSegment(
            SegmentId, "west", "east", energyCost: 3, requiresBridge: true, bridgeWorkRequired: 1));

        var materials = new Facility("bridge-materials", "west", FacilityKind.ResourceDump, new Inventory());
        materials.Stock.Add(ResourceKind.BridgeKit, 1);
        _simulation.AddFacility(materials);
        _simulation.BuildBridge(SegmentId, materials.Id, ResourceKind.BridgeKit, materialCost: 1, workUnits: 1);

        AddVehicle("convoy-01", cargo: 2);
        AddVehicle("convoy-02", cargo: 1);
        AddVehicle("convoy-03", cargo: 3);
        _bridge = _simulation.RegisterLiftBridge(BridgeId, SegmentId, traversalTicks: 2);
    }

    public BridgeTransitReservation QueueTransit(string vehicleId) =>
        _simulation.RequestBridgeTransit(BridgeId, vehicleId);

    public void AdvanceTrafficTick() => _simulation.AdvanceTrafficTick();

    public void RequestVesselPassage() => _simulation.RequestLiftBridgeVesselPassage(BridgeId);

    public void CompleteVesselPassage() => _simulation.CompleteLiftBridgeVesselPassage(BridgeId);

    public LiftBridgeExperienceSnapshot Snapshot()
    {
        var vehicles = _simulation.Vehicles.Values
            .OrderBy(item => item.Id, StringComparer.Ordinal)
            .Select(item => new LiftBridgeVehicleSnapshot(item.Id, item.NodeId, item.Energy, item.CargoCount))
            .ToArray();
        return new LiftBridgeExperienceSnapshot(
            _bridge.Id,
            _bridge.SegmentId,
            _bridge.State.ToString(),
            _bridge.TraversalTicks,
            _bridge.Occupant,
            _bridge.Reservations.ToArray(),
            vehicles,
            _simulation.Events.TakeLast(12).ToArray());
    }

    private void AddVehicle(string id, int cargo)
    {
        var vehicle = new Vehicle(id, VehicleRole.General, "west",
            batteryCapacity: 20, cargoCapacity: 4, VehicleTool.CargoHandling);
        vehicle.Cargo.Add(ResourceKind.RawOre, cargo);
        _simulation.AddVehicle(vehicle);
    }
}
