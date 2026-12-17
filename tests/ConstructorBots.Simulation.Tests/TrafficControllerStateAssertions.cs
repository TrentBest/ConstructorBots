using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class TrafficControllerStateAssertions
{
    public static void Run()
    {
        var bridgeWorld = new Simulation();
        bridgeWorld.Tracks.AddNode(new TrackNode("bridge-a", 0, 0));
        bridgeWorld.Tracks.AddNode(new TrackNode("bridge-b", 1, 0));
        bridgeWorld.Tracks.Add(new TrackSegment("bridge-span", "bridge-a", "bridge-b", 2,
            requiresBridge: true, bridgeWorkRequired: 1));
        var stock = new Facility("bridge-stock", "bridge-a", FacilityKind.ResourceDump, new Inventory());
        stock.Stock.Add(ResourceKind.BridgeKit, 1);
        bridgeWorld.AddFacility(stock);
        bridgeWorld.BuildBridge("bridge-span", "bridge-stock", ResourceKind.BridgeKit, 1, 1);
        bridgeWorld.AddScenarioVehicle(new Vehicle("bridge-v1", VehicleRole.General, "bridge-a", 20, 2));
        bridgeWorld.AddScenarioVehicle(new Vehicle("bridge-v2", VehicleRole.General, "bridge-a", 20, 2));
        var bridge = bridgeWorld.RegisterLiftBridge("bridge-controller", "bridge-span", traversalTicks: 3);
        var cancelled = bridgeWorld.RequestBridgeTransit(bridge.Id, "bridge-v1");
        bridgeWorld.CancelBridgeTransit(bridge.Id, cancelled.Id);
        bridgeWorld.RequestBridgeTransit(bridge.Id, "bridge-v2");
        var bridgeState = bridge.CaptureState();
        var restoredBridge = LiftBridgeCrossing.RestoreState(bridgeState);
        var restoredBridgeState = restoredBridge.CaptureState();
        Check(restoredBridgeState.Id == bridgeState.Id
            && restoredBridgeState.NextSequence == bridgeState.NextSequence
            && restoredBridgeState.State == bridgeState.State
            && restoredBridgeState.Queue.SequenceEqual(bridgeState.Queue)
            && restoredBridgeState.Reservations.SequenceEqual(bridgeState.Reservations),
            "lift-bridge round trip preserves cancelled FIFO tombstones and next sequence");
        Throws<ArgumentException>(() => LiftBridgeCrossing.RestoreState(bridgeState with { NextSequence = 1 }),
            "lift-bridge restore rejects a reused reservation sequence");
        Throws<ArgumentException>(() => LiftBridgeCrossing.RestoreState(bridgeState with { Queue = Array.Empty<string>() }),
            "lift-bridge restore rejects a queue that drops a pending request");

        var intersectionWorld = new Simulation();
        intersectionWorld.Tracks.AddNode(new TrackNode("west", 0, 0));
        intersectionWorld.Tracks.AddNode(new TrackNode("junction", 1, 0));
        intersectionWorld.Tracks.AddNode(new TrackNode("east", 2, 0));
        intersectionWorld.Tracks.AddNode(new TrackNode("north", 1, -1));
        intersectionWorld.Tracks.AddNode(new TrackNode("south", 1, 1));
        intersectionWorld.Tracks.Add(new TrackSegment("west-in", "west", "junction", 1));
        intersectionWorld.Tracks.Add(new TrackSegment("east-out", "junction", "east", 1));
        intersectionWorld.Tracks.Add(new TrackSegment("north-in", "north", "junction", 1));
        intersectionWorld.Tracks.Add(new TrackSegment("south-out", "junction", "south", 1));
        intersectionWorld.AddScenarioVehicle(new Vehicle("intersection-a1", VehicleRole.General, "west", 20, 2));
        intersectionWorld.AddScenarioVehicle(new Vehicle("intersection-a2", VehicleRole.General, "west", 20, 2));
        intersectionWorld.AddScenarioVehicle(new Vehicle("intersection-b1", VehicleRole.General, "north", 20, 2));
        var intersection = intersectionWorld.RegisterAtGradeIntersection("junction-controller", "junction",
            ["west-in"], ["north-in"], traversalTicks: 3);
        intersectionWorld.RequestIntersectionPassage(intersection.Id, "intersection-a1", "west-in", "east-out");
        intersectionWorld.RequestIntersectionPassage(intersection.Id, "intersection-a2", "west-in", "east-out");
        intersectionWorld.RequestIntersectionPassage(intersection.Id, "intersection-b1", "north-in", "south-out");
        intersectionWorld.AdvanceTrafficTick();
        var intersectionState = intersection.CaptureState();
        var restoredIntersection = AtGradeIntersection.RestoreState(intersectionState);
        var restoredState = restoredIntersection.CaptureState();
        Check(restoredState.Id == intersectionState.Id
            && restoredState.NextSequence == intersectionState.NextSequence
            && restoredState.NextDirection == intersectionState.NextDirection
            && restoredState.OccupantId == intersectionState.OccupantId
            && restoredState.RemainingTicks == intersectionState.RemainingTicks
            && restoredState.QueueA.SequenceEqual(intersectionState.QueueA)
            && restoredState.QueueB.SequenceEqual(intersectionState.QueueB)
            && restoredState.Reservations.SequenceEqual(intersectionState.Reservations),
            "intersection round trip preserves active occupant, fairness turn, and both FIFO queues");
        Throws<ArgumentException>(() => AtGradeIntersection.RestoreState(intersectionState with { QueueA = Array.Empty<string>() }),
            "intersection restore rejects a queue that drops pending requests");
        Throws<ArgumentException>(() => AtGradeIntersection.RestoreState(intersectionState with { NextSequence = 1 }),
            "intersection restore rejects a reused reservation sequence");
    }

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
}
