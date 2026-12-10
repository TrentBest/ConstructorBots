using ConstructorBots.Experience;
using ConstructorBots.Simulation;

internal static class LiftBridgeExperienceAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }

    public static void Run()
    {
        var session = new LiftBridgeExperienceSession();
        var initial = session.Snapshot();
        Check(initial.State == LiftBridgeState.LoweredOpenToTraffic.ToString()
            && initial.Occupant is null
            && initial.Reservations.Count == 0
            && initial.CanRequestVesselPassage
            && !initial.CanCompleteVesselPassage
            && !initial.CanAdvanceTrafficTick
            && initial.Vehicles.Count == 3,
            "a new bridge-control session starts with a constructed, traffic-open span and three stationary haulers");

        var first = session.QueueTransit("convoy-01");
        var second = session.QueueTransit("convoy-02");
        var third = session.QueueTransit("convoy-03");
        var queued = session.Snapshot();
        Check(first.Status == BridgeTransitStatus.Queued
            && second.Status == BridgeTransitStatus.Queued
            && third.Status == BridgeTransitStatus.Queued
            && queued.QueuedCount == 3
            && !queued.CanQueueTransit("convoy-01")
            && queued.CanAdvanceTrafficTick,
            "the visitor can queue a FIFO convoy and cannot double-book a vehicle");
        Throws<InvalidOperationException>(() => session.QueueTransit("convoy-01"),
            "a vehicle with a pending bridge reservation cannot be queued twice");

        session.AdvanceTrafficTick();
        var occupied = session.Snapshot();
        Check(occupied.Occupant?.VehicleId == "convoy-01"
            && occupied.Occupant.Status == BridgeTransitStatus.OccupyingSpan
            && occupied.Occupant.RemainingTicks == 2
            && occupied.QueuedCount == 2
            && occupied.Vehicles.Single(item => item.Id == "convoy-01").NodeId == "west"
            && occupied.Vehicles.Single(item => item.Id == "convoy-01").Energy == 20,
            "a granted hauler occupies the bridge before its destination and energy charge are committed");

        session.RequestVesselPassage();
        var draining = session.Snapshot();
        Check(draining.State == LiftBridgeState.DrainingTraffic.ToString()
            && draining.Occupant?.VehicleId == "convoy-01"
            && !draining.CanRequestVesselPassage
            && !draining.CanCompleteVesselPassage,
            "a vessel request closes new admission while the committed hauler drains the span");

        session.AdvanceTrafficTick();
        Check(session.Snapshot().Occupant?.RemainingTicks == 1,
            "the occupied span retains its declared traversal duration");
        session.AdvanceTrafficTick();
        var raised = session.Snapshot();
        Check(raised.State == LiftBridgeState.RaisedOpenToVessel.ToString()
            && raised.Occupant is null
            && raised.Vehicles.Single(item => item.Id == "convoy-01").NodeId == "east"
            && raised.Vehicles.Single(item => item.Id == "convoy-01").Energy == 17
            && raised.Vehicles.Single(item => item.Id == "convoy-01").CargoCount == 2
            && raised.QueuedCount == 2
            && raised.CanCompleteVesselPassage,
            "the bridge raises only after safe clearance and charges the completed transit exactly once");

        session.CompleteVesselPassage();
        Check(session.Snapshot().State == LiftBridgeState.LoweringToTraffic.ToString(),
            "vessel completion starts a separate lowering transition");
        session.AdvanceTrafficTick();
        var lowered = session.Snapshot();
        Check(lowered.State == LiftBridgeState.LoweredOpenToTraffic.ToString()
            && lowered.CanAdvanceTrafficTick,
            "one mechanical tick restores traffic admission without teleporting a queued vehicle");

        session.AdvanceTrafficTick();
        Check(session.Snapshot().Occupant?.VehicleId == "convoy-02",
            "the first queued vehicle receives the first post-vessel admission");
        session.AdvanceTrafficTick();
        session.AdvanceTrafficTick();
        var secondCleared = session.Snapshot();
        Check(secondCleared.Vehicles.Single(item => item.Id == "convoy-02").NodeId == "east"
            && secondCleared.Vehicles.Single(item => item.Id == "convoy-02").Energy == 17
            && secondCleared.QueuedCount == 1
            && secondCleared.CanQueueTransit("convoy-02"),
            "the second hauler clears before the final queued vehicle and can later request another crossing");

        session.AdvanceTrafficTick();
        Check(session.Snapshot().Occupant?.VehicleId == "convoy-03",
            "the final queued vehicle is admitted only after the preceding span clears");
        session.AdvanceTrafficTick();
        session.AdvanceTrafficTick();
        var complete = session.Snapshot();
        Check(complete.State == LiftBridgeState.LoweredOpenToTraffic.ToString()
            && complete.Occupant is null
            && complete.QueuedCount == 0
            && complete.Reservations.All(item => item.Status == BridgeTransitStatus.Cleared)
            && complete.Vehicles.All(item => item.NodeId == "east" && item.Energy == 17)
            && !complete.CanAdvanceTrafficTick,
            "the visitor can finish the FIFO convoy with exact movement energy and no stranded reservations");

        Console.WriteLine("PASS: LiftBridgeExperienceSession exposes the authoritative bridge, vessel, and FIFO traffic lifecycle.");
    }
}
