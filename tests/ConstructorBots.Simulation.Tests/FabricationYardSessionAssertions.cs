using System.Text.Json;
using ConstructorBots.Experience;
using TheSingularityWorkshop.FSM_UserIO;
using ConstructorBots.Simulation;
using TheSingularityWorkshop.FSM_API;

internal static class FabricationYardSessionAssertions
{
    public static object? Projection { get; private set; }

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

    private static SemanticInteraction CreateDispatchInteraction(
        string intent = FabricationYardSession.ConstructionBotDispatchIntent,
        string schema = FabricationYardSession.ConstructionBotDispatchPayloadSchema,
        string workcellId = FabricationYardSession.BotWorkcellFacilityId,
        string vehicleId = FabricationYardSession.ConstructionBotVehicleId,
        string projectId = FabricationYardSession.ConstructionBotProjectId)
    {
        var now = DateTimeOffset.UtcNow;
        var request = new ConstructionBotDispatchRequest(workcellId, vehicleId, projectId);
        return new SemanticInteraction(
            new SemanticIntent(intent),
            new InteractionContext(Guid.NewGuid(), ParticipantId: "simulation-assertion"),
            new SemanticObservation("worksite.bot-workcell", now, "simulation.assertion", Confidence: 1d),
            new SemanticExpression("machine.dispatch", now, "simulation.assertion"),
            new SemanticPayload("application/json", schema, JsonSerializer.SerializeToUtf8Bytes(request)));
    }

    public static void Run()
    {
        using var session = new FabricationYardSession();
        var initial = session.Snapshot();
        Check(initial.ProjectState == ConstructionProjectState.WaitingForEquipment.ToString()
            && initial.LaneSurface == RoadSurface.Dirt.ToString()
            && initial.MineLevel == 0
            && initial.BridgeKitOrder is null && initial.RawOreOrder is null
            && initial.CorridorDesign is null
            && initial.LiveTrackNodeCount == 3
            && initial.LiveTrackSegmentCount == 2,
            "a fresh Fabrication Yard session starts with an approved project, dirt lane, and no dispatched orders");
        Check(initial.ConstructionBotWork is
            {
                AgentState: "Staged",
                ProjectState: ConstructionProjectState.WaitingForEquipment,
                WorkCompleted: 0,
                WorkRequired: 3
            }
            && initial.BotWorkcellRawOre == 0
            && initial.BotWorkcellRawOreOrder is null
            && initial.BotOutputFacilityKind is null
            && initial.Vehicles.Any(vehicle => vehicle.Id == FabricationYardSession.ConstructionBotVehicleId),
            "the Yard must expose a commissioned, staged Simulation ConstructionBot and an initially empty, separately supplied workcell");

        Check(FabricationYardSession.DeclaredInteractionCapabilities.Contains(
                new InteractionCapability(FabricationYardSession.ConstructionBotDispatchCapability, InteractionMode.Act))
            && !FabricationYardSession.DeclaresInteractionCapability(
                FabricationYardSession.ConstructionBotDispatchCapability, InteractionMode.Observe),
            "the Experience declares machine dispatch as an Act capability without conflating it with observation");

        Throws<ArgumentException>(
            () => _ = new InteractionContext(Guid.Empty, ParticipantId: "simulation-assertion"),
            "FSM_UserIO rejects an empty correlation ID before a semantic interaction can be constructed");

        var deniedOutOfRange = session.ApplyInteraction(
            CreateDispatchInteraction(),
            stationAuthorizedByHost: false);
        Check(!deniedOutOfRange.Accepted
            && deniedOutOfRange.ConstructionBotWork?.AgentState == "Staged"
            && session.Snapshot().BotWorkcellRawOre == 0,
            "the domain rejects a machine-dispatch semantic request when the host has not authorized the workcell interaction");

        var deniedIntent = session.ApplyInteraction(
            CreateDispatchInteraction(intent: "workshop.construction.unknown"),
            stationAuthorizedByHost: true);
        var deniedSchema = session.ApplyInteraction(
            CreateDispatchInteraction(schema: "workshop.construction.machine-dispatch.invalid"),
            stationAuthorizedByHost: true);
        var deniedTarget = session.ApplyInteraction(
            CreateDispatchInteraction(workcellId: "yard-other-workcell"),
            stationAuthorizedByHost: true);
        Check(!deniedIntent.Accepted
            && !deniedSchema.Accepted
            && !deniedTarget.Accepted
            && session.Snapshot().ConstructionBotWork?.AgentState == "Staged",
            "the domain validates semantic intent, schema, target identity, and correlation before dispatch");

        var missingMaterialDispatch = session.ApplyInteraction(
            CreateDispatchInteraction(),
            stationAuthorizedByHost: true);
        Check(!missingMaterialDispatch.Accepted
            && !session.HasConstructionBotWorkAgent
            && session.Snapshot().BotWorkcellRawOre == 0,
            "the Experience rejects an otherwise valid machine-dispatch until the Simulation delivers the workcell material manifest");

        var botRawOreOrder = session.DispatchBotWorkcellRawOre();
        for (var operation = 1; operation <= 24 && botRawOreOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            botRawOreOrder = session.AdvanceBotWorkcellRawOreOrder($"bot-raw-op-{operation}");
        var stockedWorkcell = session.Snapshot();
        Check(botRawOreOrder.Status == ResourceDeliveryOrderStatus.Completed
            && botRawOreOrder.ConstructionProjectId == FabricationYardSession.ConstructionBotProjectId
            && botRawOreOrder.DestinationFacilityId == FabricationYardSession.BotWorkcellFacilityId
            && stockedWorkcell.BotWorkcellRawOre == 1,
            "the shared Simulation delivery authority must carry the RawOre manifest into the dedicated ConstructorBot workcell");

        var botDispatch = session.ApplyInteraction(
            CreateDispatchInteraction(),
            stationAuthorizedByHost: true);
        var botAgent = botDispatch.ConstructionBotWork!;
        Check(botDispatch.Accepted
            && botAgent.AgentState == "WaitingForWork"
            && botAgent.ProjectState == ConstructionProjectState.WaitingForEquipment,
            "a valid host-authorized semantic machine-dispatch creates a per-agent FSM_API handle without bypassing the equipment gate");

        var duplicateDispatch = session.ApplyInteraction(
            CreateDispatchInteraction(),
            stationAuthorizedByHost: true);
        Check(!duplicateDispatch.Accepted
            && duplicateDispatch.ConstructionBotWork?.AgentState == "WaitingForWork",
            "the domain rejects duplicate machine-dispatch requests rather than creating a second work agent");
        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        var botFirstWork = session.Snapshot();
        var botFirstWorkState = botFirstWork.ConstructionBotWork;
        Check(botFirstWorkState is
            {
                AgentState: "Working",
                ProjectState: ConstructionProjectState.InProgress,
                WorkCompleted: 1,
                WorkRequired: 3
            }
            && botFirstWorkState.ConstructionBotVehicleIds.Contains(
                FabricationYardSession.ConstructionBotVehicleId, StringComparer.Ordinal)
            && botFirstWork.BotWorkcellRawOre == 0,
            "the commissioned bot consumes the workcell RawOre manifest and advances one authoritative work unit");
        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        var botCompleted = session.Snapshot();
        Check(botCompleted.ConstructionBotWork is
            {
                AgentState: "Completed",
                ProjectState: ConstructionProjectState.WorkComplete,
                WorkCompleted: 3,
                WorkRequired: 3
            }
            && botCompleted.BotOutputFacilityKind is null,
            "the FSM agent reaches Completed only when ConstructionSystem reports WorkComplete, without silently realizing output");
        var botOutput = session.RealizeConstructionBotOutput();
        var botRealized = session.Snapshot();
        Check(botOutput.Kind == FacilityKind.Refinery
            && botRealized.BotOutputFacilityKind == FacilityKind.Refinery.ToString(),
            "the completed bot project must explicitly realize its typed Simulation facility output");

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
        Check(firstCorridor.InstructionCount == 0 && firstCorridor.InstructionRevision is null,
            "a new geometry revision starts without inherited road instructions");

        var authoredInstructions = session.AuthorRoadInstructions(
        [
            new RoadSegmentInstruction(firstCorridor.CorridorId, firstCorridor.Revision,
                firstCorridor.SegmentIds[0], firstCorridor.Waypoints[0], firstCorridor.Waypoints[1],
                RoadSegmentFunction.Straight, 0m),
            new RoadSegmentInstruction(firstCorridor.CorridorId, firstCorridor.Revision,
                firstCorridor.SegmentIds[1], firstCorridor.Waypoints[1], firstCorridor.Waypoints[2],
                RoadSegmentFunction.Curve, -2m)
        ]);
        Check(authoredInstructions.InstructionRevision == firstCorridor.Revision
            && authoredInstructions.InstructionCount == 2
            && authoredInstructions.InstructionFunctions.SequenceEqual(
                [RoadSegmentFunction.Straight.ToString(), RoadSegmentFunction.Curve.ToString()])
            && authoredInstructions.InstructionGradesPercent.SequenceEqual([0m, -2m])
            && session.Snapshot().CorridorDesign?.InstructionCount == 2,
            "the visitor's complete ordered instruction set is retained and projected with its exact corridor revision");
        Throws<ArgumentException>(() => session.AuthorRoadInstructions(
        [
            new RoadSegmentInstruction(firstCorridor.CorridorId, firstCorridor.Revision,
                firstCorridor.SegmentIds[1], firstCorridor.Waypoints[1], firstCorridor.Waypoints[2],
                RoadSegmentFunction.Curve, 0m)
        ]), "incomplete instruction sets must not replace the current authored set");

        var revisedCorridor = session.DraftRoadCorridor(
            viaX: 1, viaY: 2, viaZ: 0, endX: 2, endY: 1, endZ: 0,
            RoadTechnology.MagLev, laneCount: 3);
        Check(revisedCorridor.Revision == 2
            && revisedCorridor.Technology == RoadTechnology.MagLev.ToString()
            && revisedCorridor.LaneCount == 3
            && revisedCorridor.SegmentIds.All(id => id.Contains(":r2:", StringComparison.Ordinal))
            && revisedCorridor.InstructionCount == 0
            && revisedCorridor.InstructionRevision is null
            && session.Snapshot().CorridorDesign?.InstructionCount == 0,
            "editing the player corridor must create a new revision, re-identify every span, and invalidate prior instructions");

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
        var secondLane = session.CreateSecondLaneProject();
        Check(secondLane.SecondLaneProjectCreated
            && secondLane.SecondLaneProjectState == ConstructionProjectState.WaitingForEquipment.ToString()
            && secondLane.SecondLaneSurface == RoadSurface.Dirt.ToString()
            && secondLane.SecondLaneIsUpgrading
            && secondLane.MineLevel == 1,
            "the visitor can authorize a second project-backed dirt lane while the first lane remains operational at mine level one");

        session.AdvanceSecondLaneConstruction();
        var secondLaneHeld = session.Snapshot();
        Check(secondLaneHeld.SecondLaneProjectState == ConstructionProjectState.WaitingForMaterials.ToString()
            && secondLaneHeld.SecondLaneWorkCompleted == 0
            && !secondLaneHeld.SecondLaneMaterialsCommitted
            && secondLaneHeld.SecondLaneSurface == RoadSurface.Dirt.ToString(),
            "the second project must remain held until its independent BridgeKit and RawOre manifest is complete");

        var secondBridgeOrder = session.DispatchSecondLaneBridgeKit();
        var secondRawOrder = session.DispatchSecondLaneRawOre();
        for (var operation = 1; operation <= 20 && secondBridgeOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            secondBridgeOrder = session.AdvanceSecondLaneBridgeKitOrder($"second-bridge-op-{operation}");
        Check(secondBridgeOrder.Status == ResourceDeliveryOrderStatus.Completed
            && session.Snapshot().BridgeKitAtSite == 1
            && session.Snapshot().RawOreAtSite == 0,
            "the second project receives its own BridgeKit order without satisfying the missing RawOre line");

        session.AdvanceSecondLaneConstruction();
        var secondLaneStillHeld = session.Snapshot();
        Check(secondLaneStillHeld.SecondLaneProjectState == ConstructionProjectState.WaitingForMaterials.ToString()
            && secondLaneStillHeld.SecondLaneWorkCompleted == 0
            && !secondLaneStillHeld.SecondLaneMaterialsCommitted,
            "a second-project partial manifest cannot start construction");

        for (var operation = 1; operation <= 20 && secondRawOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            secondRawOrder = session.AdvanceSecondLaneRawOreOrder($"second-raw-op-{operation}");
        Check(secondRawOrder.Status == ResourceDeliveryOrderStatus.Completed
            && session.Snapshot().RawOreAtSite == 1,
            "the second project receives its missing RawOre through an independent project-bound order");

        session.AdvanceSecondLaneConstruction();
        var secondLaneWork = session.Snapshot();
        Check(secondLaneWork.SecondLaneProjectState == ConstructionProjectState.InProgress.ToString()
            && secondLaneWork.SecondLaneWorkCompleted == 1
            && secondLaneWork.SecondLaneMaterialsCommitted
            && secondLaneWork.SecondLaneSurface == RoadSurface.Dirt.ToString(),
            "the second project's complete manifest commits and advances the reused crane without premature paving");

        session.AdvanceSecondLaneConstruction();
        var secondLanePaved = session.Snapshot();
        Check(secondLanePaved.SecondLaneProjectState == ConstructionProjectState.WorkComplete.ToString()
            && secondLanePaved.SecondLaneSurface == RoadSurface.Pavement.ToString()
            && secondLanePaved.MineLevel == 1
            && secondLanePaved.CanAssignSecondServiceHauler,
            "the second lane becomes pavement only at its own WorkComplete and does not increase mine level before staffing");

        session.AssignSecondServiceHauler();
        var levelTwo = session.Snapshot();
        Check(levelTwo.SecondLaneIsOperational && levelTwo.MineLevel == 2 && levelTwo.CanStartDualLaneDelivery,
            "a second eligible hauler on the second paved lane raises the mine to level two");

        session.StartDualLaneDelivery();
        var dualStarted = session.Snapshot();
        Check(dualStarted.DualLaneDeliveryActive && dualStarted.MineStock == 7 && dualStarted.YardRawOre == 1,
            "both lanes begin independent extraction cycles against the same finite mine stock");
        var firstSharedTick = session.AdvanceAllLanes(1);
        Check(firstSharedTick.Count == 0 && session.Snapshot().DualLaneDeliveryActive,
            "the first shared tick advances both outbound trips without prematurely recording deliveries");
        var secondSharedTick = session.AdvanceAllLanes(1);
        var dualDelivered = session.Snapshot();
        Check(secondSharedTick.Count == 2
            && dualDelivered.LastDualLaneDeliveries.Count == 2
            && dualDelivered.DualLaneDeliveredQuantity == 2
            && !dualDelivered.DualLaneDeliveryActive
            && dualDelivered.MineLevel == 2
            && dualDelivered.MineStock == 7
            && dualDelivered.YardRawOre == 3,
            "the shared lane tick coordinator completes both trips in stable order and delivers two more ore units");

        Projection = new
        {
            fixture = "fabrication-yard-session-second-lane-expansion",
            constructorBot = new
            {
                vehicleId = FabricationYardSession.ConstructionBotVehicleId,
                workcellOrderStatus = botRealized.BotWorkcellRawOreOrder?.Status.ToString(),
                agentState = botRealized.ConstructionBotWork?.AgentState,
                projectState = botRealized.ConstructionBotWork?.ProjectState.ToString(),
                workCompleted = botRealized.ConstructionBotWork?.WorkCompleted,
                workRequired = botRealized.ConstructionBotWork?.WorkRequired,
                workcellRawOreRemaining = botRealized.BotWorkcellRawOre,
                outputFacilityKind = botRealized.BotOutputFacilityKind
            },
            secondLaneProject = new
            {
                id = FabricationYardSession.SecondLaneProjectId,
                state = dualDelivered.SecondLaneProjectState,
                workCompleted = dualDelivered.SecondLaneWorkCompleted,
                workRequired = dualDelivered.SecondLaneWorkRequired,
                materialsCommitted = dualDelivered.SecondLaneMaterialsCommitted
            },
            lanes = new[]
            {
                new
                {
                    id = "yard-mine-lane",
                    surface = dualDelivered.LaneSurface,
                    operational = dualDelivered.LaneIsOperational,
                    assignedVehicleId = "yard-service-hauler"
                },
                new
                {
                    id = FabricationYardSession.SecondLaneId,
                    surface = dualDelivered.SecondLaneSurface!,
                    operational = dualDelivered.SecondLaneIsOperational,
                    assignedVehicleId = "yard-service-hauler-2"
                }
            },
            mine = new { level = dualDelivered.MineLevel, stock = dualDelivered.MineStock },
            warehouse = new { rawOre = dualDelivered.YardRawOre },
            deliveries = dualDelivered.LastDualLaneDeliveries.Select(item => new
            {
                laneId = item.LaneId,
                vehicleId = item.VehicleId,
                delivered = item.Delivered,
                travelTicks = item.TravelTicks,
                remainingMineStock = item.RemainingMineStock,
                transferPointId = item.TransferPointId
            }).ToArray(),
            deliveredQuantity = dualDelivered.DualLaneDeliveredQuantity,
            semantics = "Fixed authored logical mine-road service lanes and shared lane tick; not surveyed road geometry or a collision/junction scheduler."
        };

        Console.WriteLine("PASS: FabricationYardSession visitor commands use the authoritative delivery, construction, and multi-lane mine-road authorities.");
    }
}
