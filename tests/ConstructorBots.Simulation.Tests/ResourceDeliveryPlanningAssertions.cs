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
            || plan.RequiresIntersectionPassage)
            throw new InvalidOperationException("A complete delivery plan must expose all three deterministic legs, the total energy budget, and the tightest cargo/source/receiver quantity limit.");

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
        if (!controlledPlan.IsFeasible || !controlledPlan.RequiresIntersectionPassage)
            throw new InvalidOperationException("A complete circuit must identify controlled-junction passage on any leg without reserving or traversing it.");
        if (controlledVehicle.NodeId != "home" || controlledVehicle.Energy != 20
            || controlled.Intersections["circuit-junction"].Reservations.Count != 0)
            throw new InvalidOperationException("Controlled-junction-aware planning must remain read-only and must not reserve traffic.");
    }
}
