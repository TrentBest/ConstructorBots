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
        var warehouseStock = new Inventory();
        warehouseStock.Add(ResourceKind.RawOre, 11);
        simulation.AddFacility(new Facility("warehouse", "old-yard", FacilityKind.Warehouse, warehouseStock));
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.RawOre, 5);
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("foundry", "old-yard", factoryStock));

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        var mine = roads.RegisterMine("mine-source", "mine", ResourceKind.RawOre, stock: 20, extractionPerCycle: 4);
        roads.Destinations.RegisterPallet("pallet-destination", "pallet", storageCapacity: 30);
        roads.Destinations.RegisterWarehouse("warehouse-destination", "warehouse", storageCapacity: 40);
        roads.ConnectDestinationRoad("mine-lane", mine.Id, "pallet-destination", receiverThroughputPerCycle: 8);
        roads.ConnectDestinationRoad("warehouse-lane", mine.Id, "warehouse-destination", receiverThroughputPerCycle: 8);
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

        Throws<InvalidOperationException>(() => roads.AssignScenarioVehicle("mine-lane", hauler.Id),
            "connected road lanes cannot accept a hauler during facility relocation");
        Throws<InvalidOperationException>(() => simulation.UnloadCargo(hauler.Id, "pallet",
            CargoManifest.Single(ResourceKind.RawOre, 1)),
            "a facility cannot accept cargo while being relocated");
        relocation.Advance(palletMove.Id, 2);
        if (palletMove.State != LayoutReconfigurationState.InProgress || palletMove.WorkCompleted != 2
            || simulation.Facilities["pallet"].NodeId != "old-yard"
            || roads.Destinations.Get("pallet-destination").NodeId != "old-yard"
            || lane.TransferNodeId != "old-yard")
            throw new InvalidOperationException("Partial facility relocation must preserve the facility and connected road endpoint.");

        relocation.Advance(palletMove.Id, 2);
        if (palletMove.State != LayoutReconfigurationState.Complete
            || simulation.Facilities["pallet"].NodeId != "new-yard"
            || roads.Destinations.Get("pallet-destination").NodeId != "new-yard"
            || lane.TransferNodeId != "new-yard" || lane.IsReconfiguring
            || palletStock[ResourceKind.RawOre] != 7
            || simulation.Vehicles[hauler.Id].NodeId != "mine")
            throw new InvalidOperationException("Completed facility relocation must preserve inventory, keep vehicles in place, and rebind its typed road destination.");

        roads.AssignScenarioVehicle("mine-lane", hauler.Id);
        var trip = roads.BeginDeliveryCycle("mine-lane");
        if (trip.TransferPointId != "pallet")
            throw new InvalidOperationException("The relocated pallet remains the mine-road receiver.");
        Throws<InvalidOperationException>(() => relocation.BeginFacilityRelocation("move-busy-pallet", "pallet", "old-yard", 2),
            "an active mine-road trip prevents relocation of its receiver");
        if (simulation.Facilities["pallet"].NodeId != "new-yard" || !simulation.Events.Any(item => item.StartsWith("facility.relocation.cancelled:pallet", StringComparison.Ordinal)))
            throw new InvalidOperationException("A rejected busy-facility move must release its temporary relocation lock without moving the asset.");

        var warehouseMove = relocation.BeginFacilityRelocation("move-warehouse", "warehouse", "new-yard", 2);
        var warehouseLane = roads.Lanes["warehouse-lane"];
        if (!warehouseLane.IsReconfiguring || simulation.Facilities["warehouse"].NodeId != "old-yard")
            throw new InvalidOperationException("Warehouse relocation must close its own connected road lane during work.");
        relocation.Advance(warehouseMove.Id, 2);
        if (simulation.Facilities["warehouse"].NodeId != "new-yard"
            || roads.Destinations.Get("warehouse-destination").NodeId != "new-yard"
            || warehouseLane.TransferNodeId != "new-yard" || warehouseLane.IsReconfiguring
            || warehouseStock[ResourceKind.RawOre] != 11
            || simulation.Vehicles[hauler.Id].NodeId != "mine")
            throw new InvalidOperationException("Warehouse relocation must preserve inventory, keep vehicles in place, and rebind its paved-access destination and lane endpoint.");

        var factoryMove = relocation.BeginFactoryRelocation("move-foundry", "foundry", "new-yard", 3);
        Throws<InvalidOperationException>(() => construction.ManufactureUnit("foundry", "blocked-bot",
            ConstructionUnitKind.ConstructionBot, 10, 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 }),
            "a factory cannot manufacture while being relocated");
        relocation.Advance(factoryMove.Id, 1);
        if (construction.FactoryById("foundry").NodeId != "old-yard" || factoryStock[ResourceKind.RawOre] != 5)
            throw new InvalidOperationException("Partial factory relocation must preserve its original location and stock.");
        relocation.Advance(factoryMove.Id, 2);
        if (factoryMove.State != LayoutReconfigurationState.Complete
            || construction.FactoryById("foundry").NodeId != "new-yard"
            || factoryStock[ResourceKind.RawOre] != 5)
            throw new InvalidOperationException("Completed factory relocation must preserve factory stock and update its node.");
        var manufactured = construction.ManufactureUnit("foundry", "construction-bot-01",
            ConstructionUnitKind.ConstructionBot, 10, 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 });
        if (manufactured.VehicleId != "construction-bot-01"
            || simulation.Vehicles[manufactured.VehicleId].NodeId != "new-yard"
            || simulation.Vehicles[hauler.Id].NodeId != "mine"
            || !simulation.Events.Any(item => item.Contains("materials=none", StringComparison.Ordinal)))
            throw new InvalidOperationException("Factory manufacture after relocation must occur at the new factory node while existing vehicles remain in place and relocation consumes no materials.");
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
        var warehouseStock = new Inventory();
        warehouseStock.Add(ResourceKind.RawOre, 11);
        simulation.AddFacility(new Facility("warehouse", "old-yard", FacilityKind.Warehouse, warehouseStock));
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.RawOre, 5);
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("foundry", "old-yard", factoryStock));
        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
            new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
        roads.Destinations.RegisterPallet("pallet-destination", "pallet", 30);
        roads.Destinations.RegisterWarehouse("warehouse-destination", "warehouse", 40);
        var mine = roads.RegisterMine("fixture-mine", "mine", ResourceKind.RawOre, 20, 4);
        roads.ConnectDestinationRoad("fixture-lane", mine.Id, "pallet-destination", 8);
        roads.ConnectDestinationRoad("fixture-warehouse-lane", mine.Id, "warehouse-destination", 8);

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

        var warehouse = system.BeginFacilityRelocation("move-warehouse", "warehouse", "new-yard", 2);
        var warehouseStages = new List<object>
        {
            new { id = "planned", state = new { nodeId = simulation.Facilities["warehouse"].NodeId, destinationNodeId = roads.Destinations.Get("warehouse-destination").NodeId, workCompleted = warehouse.WorkCompleted, workRequired = warehouse.WorkRequired, state = warehouse.State.ToString() } }
        };
        system.Advance(warehouse.Id, 1);
        warehouseStages.Add(new { id = "partial-work", state = new { nodeId = simulation.Facilities["warehouse"].NodeId, destinationNodeId = roads.Destinations.Get("warehouse-destination").NodeId, workCompleted = warehouse.WorkCompleted, workRequired = warehouse.WorkRequired, state = warehouse.State.ToString() } });
        system.Advance(warehouse.Id, 1);
        warehouseStages.Add(new { id = "completed", state = new { nodeId = simulation.Facilities["warehouse"].NodeId, destinationNodeId = roads.Destinations.Get("warehouse-destination").NodeId, workCompleted = warehouse.WorkCompleted, workRequired = warehouse.WorkRequired, state = warehouse.State.ToString() } });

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
            warehouse = new { id = "warehouse", kind = "Warehouse", initialStock = 11, stages = warehouseStages },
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
