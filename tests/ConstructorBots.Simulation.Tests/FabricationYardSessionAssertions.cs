using ConstructorBots.Experience;
using ConstructorBots.Simulation;

internal static class FabricationYardSessionAssertions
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
        var session = new FabricationYardSession();
        var initial = session.Snapshot();
        Check(initial.ProjectState == ConstructionProjectState.WaitingForEquipment.ToString()
            && initial.LaneSurface == RoadSurface.Dirt.ToString()
            && initial.MineLevel == 0
            && initial.BridgeKitOrder is null && initial.RawOreOrder is null
            && initial.CorridorDesign is null
            && initial.LiveTrackNodeCount == 3
            && initial.LiveTrackSegmentCount == 2,
            "a fresh Fabrication Yard session starts with an approved project, dirt lane, and no dispatched orders");

        var blockedBridgeOrder = new ResourceDeliveryOrderSnapshot(
            "blocked-bridgekit", ResourceDeliveryOrderStatus.Blocked, "bridgekit-hauler",
            "bridgekit-source", "construction-site", ResourceKind.BridgeKit, 2, 1, "yard",
            null, "blocked-op-1", "receiver capacity is full", null, null, FabricationYardSession.ProjectId);
        var blockedRawOrder = blockedBridgeOrder with
        {
            OrderId = "blocked-rawore",
            Resource = ResourceKind.RawOre,
            PlannedQuantity = 1,
            AcquiredQuantity = 0
        };
        var blockedOrdersSnapshot = initial with
        {
            BridgeKitOrder = blockedBridgeOrder,
            RawOreOrder = blockedRawOrder
        };
        Check(blockedOrdersSnapshot.CanAdvanceBridgeKitOrder
            && blockedOrdersSnapshot.CanAdvanceRawOreOrder,
            "blocked delivery orders remain retryable because the simulation resumes their prior phase with a new operation ID");
        var upgradingPavedLane = initial with
        {
            LaneSurface = RoadSurface.Pavement.ToString(),
            LaneIsUpgrading = true
        };
        Check(!upgradingPavedLane.CanAssignServiceHauler,
            "the visitor cannot assign a service hauler while a paved lane is still being upgraded");

        var firstCorridor = session.DraftRoadCorridor(
            viaX: 1, viaY: 1, viaZ: 0, endX: 2, endY: 0, endZ: 0,
            RoadTechnology.Asphalt, laneCount: 2);
        Check(firstCorridor.CorridorId == "yard-player-corridor"
            && firstCorridor.Revision == 1
            && firstCorridor.Mode == CorridorMode.Road.ToString()
            && firstCorridor.Technology == RoadTechnology.Asphalt.ToString()
            && firstCorridor.LaneCount == 2
            && firstCorridor.Waypoints.Count == 3
            && firstCorridor.SegmentIds.Count == 2
            && firstCorridor.ConstructionState == "DesignIntentOnly"
            && firstCorridor.PhysicalFeasibility == "NotEvaluated",
            "the visitor can author a revision-bound two-span road design without implying construction or Physics feasibility");

        var revisedCorridor = session.DraftRoadCorridor(
            viaX: 1, viaY: 2, viaZ: 0, endX: 2, endY: 1, endZ: 0,
            RoadTechnology.MagLev, laneCount: 3);
        Check(revisedCorridor.Revision == 2
            && revisedCorridor.Technology == RoadTechnology.MagLev.ToString()
            && revisedCorridor.LaneCount == 3
            && revisedCorridor.SegmentIds.All(id => id.Contains(":r2:", StringComparison.Ordinal)),
            "editing the player corridor must create a new revision and re-identify every span");

        Throws<ArgumentException>(() => session.DraftRoadCorridor(
            viaX: 1, viaY: 2, viaZ: 0, endX: 1, endY: 2, endZ: 0,
            RoadTechnology.Asphalt, laneCount: 2),
            "adjacent duplicate waypoints must be rejected without replacing the last valid design");
        Throws<ArgumentOutOfRangeException>(() => session.DraftRoadCorridor(
            viaX: 1, viaY: 1, viaZ: 0, endX: 2, endY: 0, endZ: 0,
            RoadTechnology.Asphalt, laneCount: 0),
            "the player design bench must reject a zero-lane corridor");
        var afterRejectedEdit = session.Snapshot();
        Check(afterRejectedEdit.CorridorDesign?.Revision == 2,
            "a rejected corridor edit must leave the last valid design revision intact");
        Check(afterRejectedEdit.LiveTrackNodeCount == initial.LiveTrackNodeCount
            && afterRejectedEdit.LiveTrackSegmentCount == initial.LiveTrackSegmentCount,
            "drafting or revising design intent must not mutate the authoritative live track network");

        var bridge = session.DispatchBridgeKit();
        var raw = session.DispatchRawOre();
        Check(bridge.Status == ResourceDeliveryOrderStatus.Accepted
            && raw.Status == ResourceDeliveryOrderStatus.Accepted
            && bridge.ConstructionProjectId == FabricationYardSession.ProjectId
            && raw.ConstructionProjectId == FabricationYardSession.ProjectId,
            "visitor dispatch commands must create separate orders bound to the approved project");
        Throws<InvalidOperationException>(() => session.DispatchBridgeKit(),
            "the same project resource order cannot be dispatched twice in one session");

        var firstAdvance = session.AdvanceBridgeKitOrder("bridge-op-1");
        var replay = session.AdvanceBridgeKitOrder("bridge-op-1");
        Check(firstAdvance == replay,
            "replaying the same visitor operation ID returns the original authoritative order snapshot");

        var bridgeOrder = firstAdvance;
        for (var operation = 2; operation <= 20 && bridgeOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            bridgeOrder = session.AdvanceBridgeKitOrder($"bridge-op-{operation}");
        Check(bridgeOrder.Status == ResourceDeliveryOrderStatus.Completed,
            "the visitor can advance the BridgeKit order through the authoritative route/acquisition/handoff/return lifecycle");

        session.AdvanceConstruction();
        var incomplete = session.Snapshot();
        Check(incomplete.ProjectState == ConstructionProjectState.WaitingForMaterials.ToString()
            && incomplete.WorkCompleted == 0
            && !incomplete.MaterialsCommitted
            && incomplete.LaneSurface == RoadSurface.Dirt.ToString()
            && incomplete.BridgeKitAtSite == 2
            && incomplete.RawOreAtSite == 0,
            "attempting work with a partial manifest must remain blocked by ConstructionSystem");

        var rawOrder = raw;
        for (var operation = 1; operation <= 20 && rawOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            rawOrder = session.AdvanceRawOreOrder($"raw-op-{operation}");
        Check(rawOrder.Status == ResourceDeliveryOrderStatus.Completed
            && session.Snapshot().RawOreAtSite == 1,
            "the second visitor-controlled order must deliver the missing RawOre manifest line");

        session.AdvanceConstruction();
        var started = session.Snapshot();
        Check(started.ProjectState == ConstructionProjectState.InProgress.ToString()
            && started.WorkCompleted == 1
            && started.MaterialsCommitted
            && started.LaneSurface == RoadSurface.Dirt.ToString(),
            "complete material delivery commits the manifest and advances real crane-gated work without prematurely paving");

        session.AdvanceConstruction(2);
        var paved = session.Snapshot();
        Check(paved.ProjectState == ConstructionProjectState.WorkComplete.ToString()
            && paved.LaneSurface == RoadSurface.Pavement.ToString()
            && paved.MineLevel == 0
            && paved.CanAssignServiceHauler,
            "the lane changes to pavement only at WorkComplete and still needs an assigned eligible hauler");

        session.AssignServiceHauler();
        var operational = session.Snapshot();
        Check(operational.LaneIsOperational && operational.MineLevel == 1 && operational.CanDeliverMineOre,
            "the visitor must explicitly staff the completed lane before it contributes mine capacity");

        var delivery = session.DeliverMineOre();
        var complete = session.Snapshot();
        Check(delivery.Delivered == 1
            && complete.MineStock == 9
            && complete.YardRawOre == 1
            && complete.MineLevel == 1,
            "the player-operated scenario must finish with a real mine-to-warehouse delivery through MineRoadSystem");
        Console.WriteLine("PASS: FabricationYardSession visitor commands use the authoritative delivery, construction, and mine-road authorities.");
    }
}
