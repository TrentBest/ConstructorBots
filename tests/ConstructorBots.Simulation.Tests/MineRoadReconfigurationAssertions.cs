using ConstructorBots.Simulation;

internal static class MineRoadReconfigurationAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("old-transfer", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("new-pallet", 4, 0));
        simulation.AddFacility(new Facility("old-dump", "old-transfer", FacilityKind.ResourceDump, new Inventory()));
        simulation.AddFacility(new Facility("new-pallet", "new-pallet", FacilityKind.Pallet, new Inventory()));
        var vehicle = new Vehicle("road-hauler", VehicleRole.Miner, "mine", 20, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddVehicle(vehicle);

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        var mine = roads.RegisterMine("finite-mine", "mine", ResourceKind.RawOre, stock: 10, extractionPerCycle: 4);
        roads.ConnectDirtRoad("mine-lane", mine.Id, "old-dump", receiverThroughputPerCycle: 8);
        roads.Destinations.RegisterPallet("pallet-destination", "new-pallet", storageCapacity: 20);
        roads.RegisterVehicleProfile(vehicle.Id, new RoadVehicleProfile(emptyWeight: 4, weightPerCargoUnit: 1));

        var project = roads.BeginReconfiguration("move-road-endpoint", "mine-lane", "new-pallet", workRequired: 3);
        var lane = roads.Lanes["mine-lane"];
        if (project.State != MineRoadReconfigurationState.Planned || !lane.IsReconfiguring
            || lane.TransferPointId != "old-dump" || lane.TransferNodeId != "old-transfer")
            throw new InvalidOperationException("Road reconfiguration must reserve an idle lane while preserving its original endpoint.");
        Throws<InvalidOperationException>(() => roads.AssignScenarioVehicle("mine-lane", vehicle.Id),
            "a lane cannot accept a vehicle while its endpoint is being rebuilt");

        roads.AdvanceReconfiguration(project.Id, 1);
        if (project.State != MineRoadReconfigurationState.InProgress || project.WorkCompleted != 1
            || lane.TransferPointId != "old-dump" || lane.TransferNodeId != "old-transfer")
            throw new InvalidOperationException("Partial road work must leave the existing endpoint in place.");

        roads.AdvanceReconfiguration(project.Id, 2);
        if (project.State != MineRoadReconfigurationState.Complete || project.WorkCompleted != 3
            || lane.IsReconfiguring || lane.TransferPointId != "new-pallet"
            || lane.TransferNodeId != "new-pallet" || lane.DestinationId != "pallet-destination")
            throw new InvalidOperationException("Completed road work must atomically bind the new facility and typed destination endpoint.");
        if (!simulation.Events.Any(item => item.Contains("materials=none", StringComparison.Ordinal)))
            throw new InvalidOperationException("Road reconfiguration must record its work-only, no-material cost model.");

        roads.AssignScenarioVehicle("mine-lane", vehicle.Id);
        var trip = roads.BeginDeliveryCycle("mine-lane");
        if (trip.TransferPointId != "new-pallet")
            throw new InvalidOperationException("Subsequent mine delivery must use the newly configured transfer endpoint.");
        Throws<InvalidOperationException>(() => roads.BeginReconfiguration("busy-road", "mine-lane", "old-dump", 2),
            "a road with an assigned vehicle or active trip cannot be reconfigured");
        Throws<InvalidOperationException>(() => roads.AdvanceReconfiguration(project.Id, 1),
            "completed road reconfiguration cannot advance again");
    }

    public static object CreateProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("old-transfer", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("new-transfer", 5, 1));
        simulation.AddFacility(new Facility("old-dump", "old-transfer", FacilityKind.ResourceDump, new Inventory()));
        simulation.AddFacility(new Facility("new-pallet", "new-transfer", FacilityKind.Pallet, new Inventory()));
        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        var mine = roads.RegisterMine("fixture-mine", "mine", ResourceKind.RawOre, 10, 4);
        roads.ConnectDirtRoad("fixture-lane", mine.Id, "old-dump", 8);
        roads.Destinations.RegisterPallet("fixture-pallet-destination", "new-pallet", 20);
        var project = roads.BeginReconfiguration("fixture-road-relocation", "fixture-lane", "new-pallet", 4);
        var lane = roads.Lanes[project.LaneId];
        var planned = new { transferPointId = lane.TransferPointId, transferNodeId = lane.TransferNodeId, workCompleted = project.WorkCompleted, workRequired = project.WorkRequired, state = project.State.ToString() };
        roads.AdvanceReconfiguration(project.Id, 2);
        var partial = new { transferPointId = lane.TransferPointId, transferNodeId = lane.TransferNodeId, workCompleted = project.WorkCompleted, workRequired = project.WorkRequired, state = project.State.ToString() };
        roads.AdvanceReconfiguration(project.Id, 2);
        var completed = new { transferPointId = lane.TransferPointId, transferNodeId = lane.TransferNodeId, workCompleted = project.WorkCompleted, workRequired = project.WorkRequired, state = project.State.ToString() };
        return new
        {
            schema = "constructorbots.mine-road-reconfiguration-projection.v1",
            fixture = "deterministic-time-only-mine-road-endpoint-rebuild",
            evidenceKind = "deterministic-simulation-fixture",
            costModel = "Work only; no materials, factory stock, or crew are consumed.",
            projectId = project.Id,
            laneId = lane.Id,
            sourceTransferPointId = project.SourceTransferPointId,
            targetTransferPointId = project.TargetTransferPointId,
            targetDestinationId = project.TargetDestinationId,
            stages = new[]
            {
                new { id = "planned", state = planned },
                new { id = "partial-work", state = partial },
                new { id = "completed", state = completed }
            },
            boundary = "Endpoint rebuild only; no road geometry, terrain grade, traffic scheduling, or vehicle teleportation.",
            events = simulation.Events
        };
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
