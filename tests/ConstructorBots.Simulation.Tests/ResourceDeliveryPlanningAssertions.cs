using ConstructorBots.Simulation;

internal static class ResourceDeliveryPlanningAssertions
{
    public static void Run()
    {
        var world = new Simulation();
        world.Tracks.AddNode(new TrackNode("yard", 0, 0));
        world.Tracks.AddNode(new TrackNode("quarry", 2, 0));
        world.Tracks.AddNode(new TrackNode("depot", 4, 0));
        world.Tracks.Add(new TrackSegment("yard-quarry", "yard", "quarry", 2));
        world.Tracks.Add(new TrackSegment("quarry-depot", "quarry", "depot", 3));

        var profile = new ResourceAcquisitionProfile(
            "circuit-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(2, 1));
        var source = new ResourceSource(profile, initialStock: 8);
        world.RegisterResourceSource(source, "quarry");
        var receiver = new Facility("ore-depot", "depot", FacilityKind.ResourceDump, new Inventory(capacity: 3));
        world.AddFacility(receiver);
        var vehicle = new Vehicle("circuit-hauler", VehicleRole.Miner, "yard", 12, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        world.AddVehicle(vehicle);

        var plan = world.PlanResourceDeliveryTrip(vehicle.Id, profile.SourceId, receiver.Id);
        if (!plan.IsFeasible
            || !plan.OutboundSegmentIds.SequenceEqual(["yard-quarry"])
            || !plan.DeliverySegmentIds.SequenceEqual(["quarry-depot"])
            || !plan.ReturnSegmentIds.SequenceEqual(["quarry-depot", "yard-quarry"])
            || plan.OutboundEnergyRequired != 2
            || plan.DeliveryEnergyRequired != 3
            || plan.ReturnEnergyRequired != 5
            || plan.TotalEnergyRequired != 10
            || plan.EnergyAvailable != 12
            || plan.PlannedDeliveryQuantity != 3
            || plan.DestinationFreeCapacity != 3
            || plan.RequiresIntersectionPassage
            || plan.RouteActions.Count != 3
            || plan.RouteActions[0].Kind != ResourceDeliveryRouteActionKind.Move
            || !plan.RouteActions[0].SegmentIds.SequenceEqual(["yard-quarry"])
            || plan.RouteActions[0].EnergyRequired != 2
            || plan.RouteActions[1].Kind != ResourceDeliveryRouteActionKind.Move
            || !plan.RouteActions[1].SegmentIds.SequenceEqual(["quarry-depot"])
            || plan.RouteActions[2].Kind != ResourceDeliveryRouteActionKind.Move
            || !plan.RouteActions[2].SegmentIds.SequenceEqual(["quarry-depot", "yard-quarry"]))
            throw new InvalidOperationException("A complete delivery plan must expose deterministic movement chunks alongside all three legs, energy, and quantity limits.");

        if (vehicle.NodeId != "yard" || vehicle.Energy != 12 || vehicle.CargoCount != 0
            || source.RemainingStock != 8 || receiver.Stock.TotalQuantity != 0 || world.Events.Count != 3)
            throw new InvalidOperationException("Planning a delivery circuit must not move, spend energy, capture stock, transfer inventory, or emit world events.");

        var lowBattery = new Vehicle("low-battery-circuit", VehicleRole.Miner, "yard", 9, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        world.AddVehicle(lowBattery);
        if (world.PlanResourceDeliveryTrip(lowBattery.Id, profile.SourceId, receiver.Id).HasCircuitEnergy)
            throw new InvalidOperationException("Circuit energy feasibility must include the return leg, not only outbound delivery.");

        receiver.Stock.Add(ResourceKind.BridgeKit, 3);
        var blocked = world.PlanResourceDeliveryTrip(vehicle.Id, profile.SourceId, receiver.Id);
        if (blocked.HasDestinationCapacity || blocked.PlannedDeliveryQuantity != 0 || blocked.IsFeasible)
            throw new InvalidOperationException("A receiver with no remaining aggregate inventory capacity must block delivery planning.");

        var emptyReceiver = new Facility("empty-depot", "depot", FacilityKind.Warehouse, new Inventory());
        world.AddFacility(emptyReceiver);
        var depletedProfile = new ResourceAcquisitionProfile(
            "depleted-circuit-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(2, 1));
        var depleted = new ResourceSource(depletedProfile, initialStock: 0);
        world.RegisterResourceSource(depleted, "quarry");
        if (world.PlanResourceDeliveryTrip(vehicle.Id, depleted.Profile.SourceId, emptyReceiver.Id).HasSourceStock)
            throw new InvalidOperationException("A depleted source must remain infeasible in a complete delivery plan.");

        var controlled = new Simulation();
        controlled.Tracks.AddNode(new TrackNode("home", 0, 1));
        controlled.Tracks.AddNode(new TrackNode("junction", 1, 1));
        controlled.Tracks.AddNode(new TrackNode("source", 2, 1));
        controlled.Tracks.AddNode(new TrackNode("receiver", 1, 2));
        controlled.Tracks.Add(new TrackSegment("home-in", "home", "junction", 1));
        controlled.Tracks.Add(new TrackSegment("source-in", "source", "junction", 2));
        controlled.Tracks.Add(new TrackSegment("receiver-out", "junction", "receiver", 2));
        controlled.RegisterAtGradeIntersection("circuit-junction", "junction",
            ["home-in"], ["source-in", "receiver-out"], traversalTicks: 2);
        var controlledProfile = new ResourceAcquisitionProfile(
            "junction-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.HandCollection, new ResourceCaptureRate(1, 1));
        controlled.RegisterResourceSource(new ResourceSource(controlledProfile, 4), "source");
        controlled.AddFacility(new Facility("junction-receiver", "receiver", FacilityKind.Warehouse, new Inventory()));
        var controlledVehicle = new Vehicle("junction-hauler", VehicleRole.General, "home", 20, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling);
        controlled.AddVehicle(controlledVehicle);
        var controlledPlan = controlled.PlanResourceDeliveryTrip(
            controlledVehicle.Id, controlledProfile.SourceId, "junction-receiver");
        if (!controlledPlan.IsFeasible || !controlledPlan.RequiresIntersectionPassage
            || !controlledPlan.HasCompleteIntersectionPassagePlan
            || controlledPlan.IntersectionPassages.Count != 3
            || controlledPlan.IntersectionPassages[0] != new ResourceDeliveryIntersectionPassage(
                ResourceDeliveryLeg.Outbound, "circuit-junction", "junction", "home-in", "source-in", 2)
            || controlledPlan.IntersectionPassages[1] != new ResourceDeliveryIntersectionPassage(
                ResourceDeliveryLeg.Delivery, "circuit-junction", "junction", "source-in", "receiver-out", 2)
            || controlledPlan.IntersectionPassages[2] != new ResourceDeliveryIntersectionPassage(
                ResourceDeliveryLeg.Return, "circuit-junction", "junction", "receiver-out", "home-in", 2)
            || controlledPlan.RouteActions.Count != 3
            || controlledPlan.RouteActions.Any(action => action.Kind != ResourceDeliveryRouteActionKind.IntersectionPassage
                || action.TraversalTicks != 2 || action.EnergyRequired <= 0)
            || !controlledPlan.RouteActions[0].SegmentIds.SequenceEqual(["home-in", "source-in"])
            || !controlledPlan.RouteActions[1].SegmentIds.SequenceEqual(["source-in", "receiver-out"])
            || !controlledPlan.RouteActions[2].SegmentIds.SequenceEqual(["receiver-out", "home-in"])
            || controlledPlan.RouteActions[0].EnergyRequired != 3
            || controlledPlan.RouteActions[1].EnergyRequired != 4
            || controlledPlan.RouteActions[2].EnergyRequired != 3)
            throw new InvalidOperationException("A complete circuit must expose command-shaped movement and reservation-gated passage actions for all three legs.");
        if (controlledVehicle.NodeId != "home" || controlledVehicle.Energy != 20
            || controlled.Intersections["circuit-junction"].Reservations.Count != 0)
            throw new InvalidOperationException("Controlled-junction-aware planning must remain read-only and must not reserve traffic.");

        var terminal = new Simulation();
        terminal.Tracks.AddNode(new TrackNode("approach", 0, 1));
        terminal.Tracks.AddNode(new TrackNode("terminal-junction", 1, 1));
        terminal.Tracks.AddNode(new TrackNode("branch-a", 2, 1));
        terminal.Tracks.AddNode(new TrackNode("branch-b", 1, 2));
        terminal.Tracks.AddNode(new TrackNode("branch-c", 1, 0));
        terminal.Tracks.Add(new TrackSegment("approach-in", "approach", "terminal-junction", 1));
        terminal.Tracks.Add(new TrackSegment("branch-a-out", "terminal-junction", "branch-a", 1));
        terminal.Tracks.Add(new TrackSegment("branch-b-out", "terminal-junction", "branch-b", 1));
        terminal.Tracks.Add(new TrackSegment("branch-c-out", "terminal-junction", "branch-c", 1));
        terminal.RegisterAtGradeIntersection("terminal-gate", "terminal-junction",
            ["approach-in"], ["branch-a-out", "branch-b-out", "branch-c-out"]);
        var terminalProfile = new ResourceAcquisitionProfile(
            "terminal-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.HandCollection, new ResourceCaptureRate(1, 1));
        terminal.RegisterResourceSource(new ResourceSource(terminalProfile, 2), "terminal-junction");
        terminal.AddFacility(new Facility("terminal-receiver", "approach", FacilityKind.Warehouse, new Inventory()));
        terminal.AddVehicle(new Vehicle("terminal-hauler", VehicleRole.General, "approach", 10, 2,
            VehicleTool.HandCollection | VehicleTool.CargoHandling));
        var terminalPlan = terminal.PlanResourceDeliveryTrip("terminal-hauler", "terminal-ore", "terminal-receiver");
        if (terminalPlan.HasCompleteIntersectionPassagePlan || terminalPlan.IsFeasible
            || terminalPlan.RouteActions.Count != 0
            || !terminalPlan.UnstagedIntersectionNodeIds.Contains("terminal-junction", StringComparer.Ordinal))
            throw new InvalidOperationException("A circuit beginning or ending inside a controlled junction must be marked unstaged, have no executable route actions, and fail overall feasibility.");
    }

    public static object CreateProjection()
    {
        var world = new Simulation();
        world.Tracks.AddNode(new TrackNode("yard", 0, 0));
        world.Tracks.AddNode(new TrackNode("quarry", 2, 0));
        world.Tracks.AddNode(new TrackNode("depot", 4, 0));
        world.Tracks.Add(new TrackSegment("yard-quarry", "yard", "quarry", 2));
        world.Tracks.Add(new TrackSegment("quarry-depot", "quarry", "depot", 3));
        var profile = new ResourceAcquisitionProfile(
            "frontier-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(2, 1));
        var source = new ResourceSource(profile, 8);
        world.RegisterResourceSource(source, "quarry");
        var receiver = new Facility("frontier-depot", "depot", FacilityKind.ResourceDump, new Inventory(capacity: 3));
        world.AddFacility(receiver);
        world.AddVehicle(new Vehicle("circuit-hauler", VehicleRole.Miner, "yard", 12, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        world.AddVehicle(new Vehicle("return-limited-hauler", VehicleRole.Miner, "yard", 9, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var plans = new[]
        {
            world.PlanResourceDeliveryTrip("circuit-hauler", profile.SourceId, receiver.Id),
            world.PlanResourceDeliveryTrip("return-limited-hauler", profile.SourceId, receiver.Id)
        };

        var junctionWorld = new Simulation();
        junctionWorld.Tracks.AddNode(new TrackNode("home", 0, 1));
        junctionWorld.Tracks.AddNode(new TrackNode("junction", 1, 1));
        junctionWorld.Tracks.AddNode(new TrackNode("source", 2, 1));
        junctionWorld.Tracks.AddNode(new TrackNode("receiver", 1, 2));
        junctionWorld.Tracks.Add(new TrackSegment("home-in", "home", "junction", 1));
        junctionWorld.Tracks.Add(new TrackSegment("source-in", "source", "junction", 2));
        junctionWorld.Tracks.Add(new TrackSegment("receiver-out", "junction", "receiver", 2));
        junctionWorld.RegisterAtGradeIntersection("circuit-junction", "junction",
            ["home-in"], ["source-in", "receiver-out"], traversalTicks: 2);
        var junctionProfile = new ResourceAcquisitionProfile(
            "projection-junction-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.HandCollection, new ResourceCaptureRate(1, 1));
        junctionWorld.RegisterResourceSource(new ResourceSource(junctionProfile, 4), "source");
        junctionWorld.AddFacility(new Facility("projection-junction-receiver", "receiver", FacilityKind.Warehouse, new Inventory()));
        junctionWorld.AddVehicle(new Vehicle("projection-junction-hauler", VehicleRole.General, "home", 20, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling));
        var junctionPlan = junctionWorld.PlanResourceDeliveryTrip(
            "projection-junction-hauler", junctionProfile.SourceId, "projection-junction-receiver");

        return new
        {
            schema = "constructorbots.resource-delivery-circuit.v1",
            fixture = "yard-source-receiver-return-circuit",
            evidenceKind = "deterministic-simulation-fixture",
            sourceId = profile.SourceId,
            destinationFacilityId = receiver.Id,
            startNode = "yard",
            sourceNode = "quarry",
            destinationNode = "depot",
            cases = plans.Select((plan, index) => new
            {
                id = index == 0 ? "complete-circuit" : "return-energy-blocked",
                plan.VehicleId,
                outboundSegmentIds = plan.OutboundSegmentIds,
                deliverySegmentIds = plan.DeliverySegmentIds,
                returnSegmentIds = plan.ReturnSegmentIds,
                plan.OutboundEnergyRequired,
                plan.DeliveryEnergyRequired,
                plan.ReturnEnergyRequired,
                plan.TotalEnergyRequired,
                plan.EnergyAvailable,
                plan.FreeCargoCapacity,
                plan.SourceRemainingStock,
                plan.DestinationFreeCapacity,
                plan.PlannedDeliveryQuantity,
                plan.HasRequiredTools,
                plan.HasCircuitEnergy,
                plan.HasDestinationCapacity,
                plan.RequiresIntersectionPassage,
                intersectionPassages = plan.IntersectionPassages,
                unstagedIntersectionNodeIds = plan.UnstagedIntersectionNodeIds,
                plan.HasCompleteIntersectionPassagePlan,
                routeActions = plan.RouteActions.Select(action => new
                {
                    leg = action.Leg.ToString(),
                    kind = action.Kind.ToString(),
                    action.SegmentIds,
                    action.EnergyRequired,
                    action.IntersectionId,
                    action.JunctionNodeId,
                    action.TraversalTicks
                }).ToArray(),
                plan.IsFeasible
            }).ToArray(),
            junctionHandoffExample = new
            {
                evidenceKind = "deterministic-simulation-fixture",
                passages = junctionPlan.IntersectionPassages.Select(passage => new
                {
                    leg = passage.Leg.ToString(),
                    passage.IntersectionId,
                    passage.NodeId,
                    passage.IncomingSegmentId,
                    passage.OutgoingSegmentId,
                    passage.TraversalTicks
                }).ToArray(),
                junctionPlan.HasCompleteIntersectionPassagePlan,
                routeActions = junctionPlan.RouteActions.Select(action => new
                {
                    leg = action.Leg.ToString(),
                    kind = action.Kind.ToString(),
                    action.SegmentIds,
                    action.EnergyRequired,
                    action.IntersectionId,
                    action.JunctionNodeId,
                    action.TraversalTicks
                }).ToArray(),
                unstagedIntersectionNodeIds = junctionPlan.UnstagedIntersectionNodeIds
            },
            worldUnchanged = world.Vehicles["circuit-hauler"].NodeId == "yard"
                && world.Vehicles["circuit-hauler"].Energy == 12
                && source.RemainingStock == 8
                && receiver.Stock.TotalQuantity == 0
                && world.Intersections.Count == 0,
            boundary = "Read-only three-leg plan: yard to source, source to receiver, and receiver back to yard. Total energy includes the return leg; quantity is bounded by source stock, vehicle cargo, and receiver capacity. The plan compiles legs into ordinary movement chunks and exact reservation-gated incoming/outgoing passage actions with energy and traversal ticks; a route starting or ending inside a junction is marked unstaged. No vehicle moved, energy was spent, source was debited, inventory was transferred, or traffic reservation was requested."
        };
    }
}
