using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class LiftBridgeOperationsAssertions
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

    private static Simulation CreateScenario()
    {
        var game = new Simulation();
        game.Tracks.AddNode(new TrackNode("west", 0, 0));
        game.Tracks.AddNode(new TrackNode("east", 4, 0));
        game.Tracks.Add(new TrackSegment("lift-span", "west", "east", 3, requiresBridge: true, bridgeWorkRequired: 1));
        var materials = new Facility("materials", "west", FacilityKind.ResourceDump, new Inventory());
        materials.Stock.Add(ResourceKind.BridgeKit, 1);
        game.AddFacility(materials);
        game.BuildBridge("lift-span", "materials", ResourceKind.BridgeKit, materialCost: 1, workUnits: 1);
        game.AddVehicle(new Vehicle("first", VehicleRole.General, "west", 20, 4, VehicleTool.CargoHandling));
        game.AddVehicle(new Vehicle("second", VehicleRole.General, "west", 20, 4, VehicleTool.CargoHandling));
        game.AddVehicle(new Vehicle("third", VehicleRole.General, "west", 20, 4, VehicleTool.CargoHandling));
        game.Vehicles["first"].Cargo.Add(ResourceKind.RawOre, 2);
        game.Vehicles["second"].Cargo.Add(ResourceKind.RawOre, 1);
        game.Vehicles["third"].Cargo.Add(ResourceKind.RawOre, 3);
        game.RegisterLiftBridge("river-lift", "lift-span", traversalTicks: 2);
        return game;
    }

    private static string[] RunReplay()
    {
        var game = CreateScenario();
        var bridge = game.LiftBridges["river-lift"];
        game.RequestBridgeTransit(bridge.Id, "first");
        game.AdvanceTrafficTick();
        game.RequestLiftBridgeVesselPassage(bridge.Id);
        game.RequestBridgeTransit(bridge.Id, "second");
        game.RequestBridgeTransit(bridge.Id, "third");
        game.AdvanceTrafficTick();
        game.AdvanceTrafficTick();
        game.CompleteLiftBridgeVesselPassage(bridge.Id);
        game.AdvanceTrafficTick();
        for (var tick = 0; tick < 6; tick++) game.AdvanceTrafficTick();
        return game.Events.Where(item => item.StartsWith("lift-bridge.", StringComparison.Ordinal)).ToArray();
    }

    public static object CreateProjection()
    {
        var game = CreateScenario();
        var bridge = game.LiftBridges["river-lift"];
        game.RequestBridgeTransit(bridge.Id, "first");
        game.AdvanceTrafficTick();
        game.RequestLiftBridgeVesselPassage(bridge.Id);
        game.RequestBridgeTransit(bridge.Id, "second");
        game.RequestBridgeTransit(bridge.Id, "third");
        game.AdvanceTrafficTick();
        return new
        {
            schema = "constructorbots.lift-bridge-operations.v1",
            fixture = "synthetic-gameplay-span-drain",
            bridgeId = bridge.Id,
            segmentId = bridge.SegmentId,
            state = bridge.State.ToString(),
            traversalTicks = bridge.TraversalTicks,
            occupant = bridge.Occupant is null ? null : new
            {
                bridge.Occupant.VehicleId,
                bridge.Occupant.Status,
                bridge.Occupant.RemainingTicks
            },
            queued = bridge.Reservations.Where(item => item.Status == BridgeTransitStatus.Queued)
                .Select(item => new { item.Id, item.VehicleId, item.OriginNodeId, item.DestinationNodeId }),
            events = game.Events.Where(item => item.StartsWith("lift-bridge.", StringComparison.Ordinal)),
            evidenceBoundary = new
            {
                waterway = "synthetic gameplay fixture; not Physics waterway evidence",
                vesselNavigability = "not evaluated",
                structuralCapacity = "not evaluated",
                raisedRebuildAlternative = "not implemented",
                scenarioCostComparison = "decision-only named synthetic fixture is implemented; not universal balance or physical evidence"
            }
        };
    }

    public static void Run()
    {
        var game = CreateScenario();
        var bridge = game.LiftBridges["river-lift"];
        var first = game.Vehicles["first"];
        var second = game.Vehicles["second"];
        var firstEnergy = first.Energy;
        var secondEnergy = second.Energy;
        var firstCargo = first.CargoCount;
        var secondCargo = second.CargoCount;

        var firstRequest = game.RequestBridgeTransit(bridge.Id, first.Id);
        game.AdvanceTrafficTick();
        Check(bridge.Occupant?.Id == firstRequest.Id
            && bridge.State == LiftBridgeState.LoweredOpenToTraffic,
            "the first accepted vehicle occupies the lowered bridge span");
        Check(first.NodeId == "west" && first.Energy == firstEnergy,
            "span occupancy does not teleport the vehicle or charge movement energy before clearance");

        game.RequestLiftBridgeVesselPassage(bridge.Id);
        Check(bridge.State == LiftBridgeState.DrainingTraffic,
            "a vessel request closes admission and drains the already-occupied span");
        var secondRequest = game.RequestBridgeTransit(bridge.Id, second.Id);
        var thirdRequest = game.RequestBridgeTransit(bridge.Id, "third");
        Check(secondRequest.Status == BridgeTransitStatus.Queued
            && thirdRequest.Status == BridgeTransitStatus.Queued,
            "new vehicles wait at their safe endpoint while the bridge drains");
        Check(second.NodeId == "west" && second.Energy == secondEnergy && second.CargoCount == secondCargo,
            "a queued vehicle does not move, spend energy, or mutate cargo");
        Throws<InvalidOperationException>(() => game.Move(second.Id, ["lift-span"]),
            "atomic movement cannot bypass a pending bridge reservation");
        Throws<InvalidOperationException>(() => game.Load(second.Id, "materials", ResourceKind.BridgeKit, 1),
            "a queued vehicle cannot perform a cargo operation while held at the bridge");

        game.AdvanceTrafficTick();
        Check(bridge.Occupant?.RemainingTicks == 1 && bridge.State == LiftBridgeState.DrainingTraffic,
            "span drain waits for the full declared traversal duration");
        game.AdvanceTrafficTick();
        Check(bridge.State == LiftBridgeState.RaisedOpenToVessel && bridge.Occupant is null,
            "the bridge raises only after the committed vehicle clears the span");
        Check(first.NodeId == "east" && first.Energy == firstEnergy - 3 && first.CargoCount == firstCargo,
            "the cleared vehicle reaches the opposite safe node, pays the segment energy once, and retains cargo");
        Check(second.NodeId == "west" && second.Energy == secondEnergy && second.CargoCount == secondCargo,
            "the waiting vehicle remains stationary and unchanged while the span is raised");
        Throws<InvalidOperationException>(() => game.RequestLiftBridgeVesselPassage(bridge.Id),
            "a second vessel request cannot corrupt an active raised passage");

        game.CompleteLiftBridgeVesselPassage(bridge.Id);
        Check(bridge.State == LiftBridgeState.LoweringToTraffic,
            "vessel completion begins a distinct lowering transition");
        game.AdvanceTrafficTick();
        Check(bridge.State == LiftBridgeState.LoweredOpenToTraffic,
            "the bridge returns to traffic-open only after the lowering tick");
        game.AdvanceTrafficTick();
        Check(bridge.Occupant?.VehicleId == "second",
            "the first queued vehicle receives the first post-vessel span admission");
        game.AdvanceTrafficTick();
        game.AdvanceTrafficTick();
        Check(game.Vehicles["second"].NodeId == "east",
            "the first queued vehicle clears before the next FIFO request enters");
        game.AdvanceTrafficTick();
        Check(bridge.Occupant?.VehicleId == "third",
            "the second queued vehicle enters only after the first has cleared");
        game.AdvanceTrafficTick();
        game.AdvanceTrafficTick();
        Check(game.Vehicles["third"].NodeId == "east",
            "the second queued vehicle eventually clears the reopened span");

        var cancelGame = CreateScenario();
        var cancelBridge = cancelGame.LiftBridges["river-lift"];
        cancelGame.RequestLiftBridgeVesselPassage(cancelBridge.Id);
        var queued = cancelGame.RequestBridgeTransit(cancelBridge.Id, "first");
        var cancelled = cancelGame.CancelBridgeTransit(cancelBridge.Id, queued.Id);
        Check(cancelled.Status == BridgeTransitStatus.Cancelled && cancelBridge.QueuedCount == 0,
            "a queued request can be cancelled without entering the span");
        Throws<InvalidOperationException>(() => cancelGame.CancelBridgeTransit(cancelBridge.Id, queued.Id),
            "a stale cancellation cannot be applied twice");
        var replacementRequest = cancelGame.RequestBridgeTransit(cancelBridge.Id, "first");
        Check(replacementRequest.Status == BridgeTransitStatus.Queued
            && cancelBridge.QueuedCount == 1,
            "cancelling a queued reservation releases the vehicle to request a fresh transit");
        var afterCancelled = cancelGame.RequestBridgeTransit(cancelBridge.Id, "second");
        cancelGame.CompleteLiftBridgeVesselPassage(cancelBridge.Id);
        cancelGame.AdvanceTrafficTick();
        cancelGame.AdvanceTrafficTick();
        Check(cancelBridge.Occupant?.Id == replacementRequest.Id,
            "a cancelled queue tombstone is skipped and does not block the replacement reservation");
        cancelGame.AdvanceTrafficTick();
        cancelGame.AdvanceTrafficTick();
        cancelGame.AdvanceTrafficTick();
        Check(cancelBridge.Occupant?.Id == afterCancelled.Id,
            "the next live FIFO reservation is admitted after the replacement clears");
        Throws<InvalidOperationException>(() => cancelGame.RegisterLiftBridge("duplicate", "lift-span"),
            "a bridge segment cannot be registered twice under an existing bridge identity");

        var underpowered = new Simulation();
        underpowered.Tracks.AddNode(new TrackNode("a", 0, 0));
        underpowered.Tracks.AddNode(new TrackNode("b", 1, 0));
        underpowered.Tracks.Add(new TrackSegment("unfinished", "a", "b", 5, requiresBridge: true, bridgeWorkRequired: 1));
        underpowered.AddVehicle(new Vehicle("weak", VehicleRole.General, "a", 2, 1));
        Throws<InvalidOperationException>(() => underpowered.RegisterLiftBridge("not-built", "unfinished"),
            "an incomplete bridge cannot enter operational service");

        var built = new Simulation();
        built.Tracks.AddNode(new TrackNode("a", 0, 0));
        built.Tracks.AddNode(new TrackNode("b", 1, 0));
        built.Tracks.Add(new TrackSegment("span", "a", "b", 5, requiresBridge: true, bridgeWorkRequired: 1));
        var stock = new Facility("stock", "a", FacilityKind.ResourceDump, new Inventory());
        stock.Stock.Add(ResourceKind.BridgeKit, 1);
        built.AddFacility(stock);
        built.BuildBridge("span", "stock", ResourceKind.BridgeKit, 1, 1);
        built.AddVehicle(new Vehicle("weak", VehicleRole.General, "a", 2, 1));
        built.RegisterLiftBridge("span-controller", "span");
        Throws<InvalidOperationException>(() => built.RequestBridgeTransit("span-controller", "weak"),
            "insufficient energy rejects transit before a reservation is created");
        Check(built.LiftBridges["span-controller"].Reservations.Count == 0
            && built.Vehicles["weak"].NodeId == "a" && built.Vehicles["weak"].Energy == 2,
            "failed transit preflight leaves bridge, vehicle position, and energy unchanged");

        built.AddVehicle(new Vehicle("uncommissioned", VehicleRole.General, "a", 20, 1));
        built.RegisterBuiltVehicle("uncommissioned");
        var builtEvents = built.Events.Count;
        Throws<InvalidOperationException>(() => built.RequestBridgeTransit("span-controller", "uncommissioned"),
            "lift-bridge dispatch must reject a newly built vehicle before reservation");
        Check(built.LiftBridges["span-controller"].Reservations.Count == 0
            && built.Vehicles["uncommissioned"].NodeId == "a"
            && built.Vehicles["uncommissioned"].Energy == 20
            && built.Events.Count == builtEvents,
            "rejected pre-commissioning lift-bridge dispatch leaves reservation, position, energy, and events unchanged");

        var junctionGame = new Simulation();
        junctionGame.Tracks.AddNode(new TrackNode("west", 0, 0));
        junctionGame.Tracks.AddNode(new TrackNode("junction", 1, 0));
        junctionGame.Tracks.AddNode(new TrackNode("east", 2, 0));
        junctionGame.Tracks.AddNode(new TrackNode("north", 1, -1));
        junctionGame.Tracks.AddNode(new TrackNode("south", 1, 1));
        junctionGame.Tracks.Add(new TrackSegment("west-in", "west", "junction", 1));
        junctionGame.Tracks.Add(new TrackSegment("east-out", "junction", "east", 1));
        junctionGame.Tracks.Add(new TrackSegment("north-in", "north", "junction", 1));
        junctionGame.Tracks.Add(new TrackSegment("south-out", "junction", "south", 1));
        junctionGame.AddVehicle(new Vehicle("uncommissioned-junction", VehicleRole.General, "west", 20, 1));
        junctionGame.RegisterBuiltVehicle("uncommissioned-junction");
        var junction = junctionGame.RegisterAtGradeIntersection("junction-control", "junction",
            ["west-in"], ["north-in"]);
        var junctionEvents = junctionGame.Events.Count;
        Throws<InvalidOperationException>(() => junctionGame.RequestIntersectionPassage(
            junction.Id, "uncommissioned-junction", "west-in", "east-out"),
            "controlled-intersection dispatch must reject a newly built vehicle before reservation");
        Check(junction.Reservations.Count == 0
            && junctionGame.Vehicles["uncommissioned-junction"].NodeId == "west"
            && junctionGame.Vehicles["uncommissioned-junction"].Energy == 20
            && junctionGame.Events.Count == junctionEvents,
            "rejected pre-commissioning intersection dispatch leaves reservation, position, energy, and events unchanged");

        Check(RunReplay().SequenceEqual(RunReplay()),
            "identical vessel/traffic command sequences produce identical bridge events");
    }
}
