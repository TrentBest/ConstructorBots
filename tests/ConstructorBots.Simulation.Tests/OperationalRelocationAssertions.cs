using ConstructorBots.Simulation;

internal static class OperationalRelocationAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("old-yard", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("new-yard", 6, 0));
        var palletStock = new Inventory();
        palletStock.Add(ResourceKind.RawOre, 7);
        simulation.AddFacility(new Facility("pallet", "old-yard", FacilityKind.Pallet, palletStock));
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.RawOre, 5);
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("foundry", "old-yard", factoryStock));

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        var mine = roads.RegisterMine("mine-source", "mine", ResourceKind.RawOre, 20, 4);
        roads.Destinations.RegisterPallet("pallet-destination", "pallet", 30);
        roads.ConnectDestinationRoad("mine-lane", mine.Id, "pallet-destination", 8);
        var hauler = new Vehicle("mine-hauler", VehicleRole.Miner, "mine", 20, 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddVehicle(hauler);
        roads.RegisterVehicleProfile(hauler.Id, new RoadVehicleProfile(4, 1));

        var relocation = new OperationalRelocationSystem(simulation, construction, roads);
        var palletMove = relocation.BeginFacilityRelocation("move-pallet", "pallet", "new-yard", 4);
        var lane = roads.Lanes["mine-lane"];
        if (palletMove.State != LayoutReconfigurationState.Planned || !lane.IsReconfiguring
            || simulation.Facilities["pallet"].NodeId != "old-yard"
            || roads.Destinations.Get("pallet-destination").NodeId != "old-yard"
            || palletStock[ResourceKind.RawOre] != 7)
            throw new InvalidOperationException("A receiver facility must remain at its source while its relocation work is pending.");

        Throws<InvalidOperationException>(() => roads.AssignVehicle("mine-lane", hauler.Id),
            "connected road lanes cannot accept a hauler during facility relocation");
        roads.AdvanceReconfiguration("unused-project", 1);
    }

    public static object CreateProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("old-yard", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("new-yard", 6, 0));
        var palletStock = new Inventory();
        palletStock.Add(ResourceKind.RawOre, 7);
        simulation.AddFacility(new Facility("pallet", "old-yard", FacilityKind.Pallet, palletStock));
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.RawOre, 5);
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("foundry", "old-yard", factoryStock));
        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        roads.Destinations.RegisterPallet("pallet-destination", "pallet", 30);
        var mine = roads.RegisterMine("fixture-mine", "mine", ResourceKind.RawOre, 20, 4);
        roads.ConnectDestinationRoad("fixture-lane", mine.Id, "pallet-destination", 8);

        var system = new OperationalRelocationSystem(simulation, construction, roads);
        var pallet = system.BeginFacilityRelocation("move-pallet", "pallet", "new-yard", 4);
        var palletStages = new List<object>
        {
            new { id = "planned", state = new { nodeId = simulation.Facilities["pallet"].NodeId, destinationNodeId = roads.Destinations.Get("pallet-destination").NodeId, workCompleted = pallet.WorkCompleted, workRequired = pallet.WorkRequired, state = pallet.State.ToString() } }
        };
        system.Advance(pallet.Id, 2);
        palletStages.Add(new { id = "partial-work", state = new { nodeId = simulation.Facilities["pallet"].NodeId, destinationNodeId = roads.Destinations.Get("pallet-destination").NodeId, workCompleted = pallet.WorkCompleted, workRequired = pallet.WorkRequired, state = pallet.State.ToString() } });
        system.Advance(pallet.Id, 2);
        palletStages.Add(new { id = "completed", state = new { nodeId = simulation.Facilities["pallet"].NodeId, destinationNodeId = roads.Destinations.Get("pallet-destination").NodeId, workCompleted = pallet.WorkCompleted, workRequired = pallet.WorkRequired, state = pallet.State.ToString() } });

        var factory = system.BeginFactoryRelocation("move-foundry", "foundry", "new-yard", 3);
        var factoryStages = new List<object>
        {
            new { id = "planned", state = new { nodeId = construction.FactoryById("foundry").NodeId, workCompleted = factory.WorkCompleted, workRequired = factory.WorkRequired, state = factory.State.ToString() } }
        };
        system.Advance(factory.Id, 3);
        factoryStages.Add(new { id = "completed", state = new { nodeId = construction.FactoryById("foundry").NodeId, workCompleted = factory.WorkCompleted, workRequired = factory.WorkRequired, state = factory.State.ToString() } });

        return new
        {
            schema = "constructorbots.operational-relocation-projection.v1",
            fixture = "deterministic-time-only-facility-and-factory-relocation",
            evidenceKind = "deterministic-simulation-fixture",
            costModel = "Work only; no materials, inventory, factory stock, or crew are consumed.",
            facility = new { id = "pallet", kind = "Pallet", initialStock = 7, stages = palletStages },
            factory = new { id = "foundry", initialStock = 5, stages = factoryStages },
            connectedRoadLane = new { id = "fixture-lane", endpointReboundWithFacility = true },
            boundary = "Operational facility/factory node relocation only; vehicles remain at their existing nodes; mines and corridor geometry are not relocated.",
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
