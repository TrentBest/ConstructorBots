using ConstructorBots.Simulation;

internal static class MineRoadDestinationAssertions
{
    public static object? Projection { get; private set; }

    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine-node", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("pallet-node", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("warehouse-node", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("mine-commissioning-node", 3, 0));
        simulation.Tracks.Add(new TrackSegment("mine-commissioning-out", "mine-node", "mine-commissioning-node", 1));
        simulation.Tracks.Add(new TrackSegment("mine-commissioning-return", "mine-commissioning-node", "mine-node", 1));

        var palletStock = new Inventory();
        var warehouseStock = new Inventory();
        var upgradeStock = new Inventory();
        upgradeStock.Add(ResourceKind.BridgeKit, 1);
        simulation.AddFacility(new Facility("pallet-facility", "pallet-node", FacilityKind.Pallet, palletStock));
        simulation.AddFacility(new Facility("warehouse-facility", "warehouse-node", FacilityKind.Warehouse, warehouseStock));
        simulation.AddFacility(new Facility("upgrade-stock", "warehouse-node", FacilityKind.Warehouse, upgradeStock));

        simulation.AddScenarioVehicle(new Vehicle("pallet-hauler", VehicleRole.Miner, "mine-node", 20, 20,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        simulation.AddScenarioVehicle(new Vehicle("warehouse-hauler", VehicleRole.Miner, "mine-node", 20, 20,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 20, 10, 1),
            new RoadClassSpecification(RoadSurface.Pavement, 40, 30, 1));
        var mine = roads.RegisterMine("ore-mine", "mine-node", ResourceKind.RawOre, stock: 30, extractionPerCycle: 8);
        roads.Destinations.RegisterPallet("pallet-destination", "pallet-facility", storageCapacity: 8);
        roads.Destinations.RegisterWarehouse("warehouse-destination", "warehouse-facility", storageCapacity: 30);

        roads.ConnectDestinationRoad("pallet-lane", mine.Id, "pallet-destination", receiverThroughputPerCycle: 8);
        roads.ConnectDestinationRoad("warehouse-lane", mine.Id, "warehouse-destination", receiverThroughputPerCycle: 8);
        try
        {
            roads.RegisterVehicleProfile("pallet-hauler", null!);
            throw new InvalidOperationException("FAIL: a null road vehicle profile must be rejected at registration.");
        }
        catch (ArgumentNullException)
        {
        }
        roads.RegisterVehicleProfile("pallet-hauler", new RoadVehicleProfile(4, 1));
        roads.RegisterVehicleProfile("warehouse-hauler", new RoadVehicleProfile(4, 1));
        try
        {
            roads.AssignVehicle("pallet-lane", "pallet-hauler");
            throw new InvalidOperationException("FAIL: production mine-road assignment must reject an uncommissioned scenario vehicle.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("commissioning", StringComparison.Ordinal))
        {
        }
        if (roads.Lanes["pallet-lane"].AssignedVehicleId is not null)
            throw new InvalidOperationException("FAIL: rejected production assignment must leave the lane unassigned.");

        roads.AssignScenarioVehicle("pallet-lane", "pallet-hauler");
        roads.AssignScenarioVehicle("warehouse-lane", "warehouse-hauler");

        var palletTrip = roads.BeginDeliveryCycle("pallet-lane");
        roads.AdvanceLane("pallet-lane", palletTrip.TravelTicks);
        if (palletStock[ResourceKind.RawOre] != 8 || palletTrip.Stage != MineDeliveryStage.Completed)
            throw new InvalidOperationException("FAIL: a dirt lane must deliver cargo to its typed pallet destination.");

        var stockBeforePalletOverflow = mine.Stock;
        try
        {
            roads.BeginDeliveryCycle("pallet-lane");
            throw new InvalidOperationException("FAIL: a full pallet must reject another delivery before extraction.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("capacity exceeded", StringComparison.Ordinal))
        {
        }
        if (mine.Stock != stockBeforePalletOverflow
            || simulation.Vehicles["pallet-hauler"].CargoCount != 0)
            throw new InvalidOperationException("FAIL: rejected pallet delivery must preserve mine stock and vehicle cargo.");

        var stockBeforeWarehouseAccess = mine.Stock;
        try
        {
            roads.BeginDeliveryCycle("warehouse-lane");
            throw new InvalidOperationException("FAIL: a dirt lane must not serve a warehouse.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("requires Pavement access", StringComparison.Ordinal))
        {
        }
        if (mine.Stock != stockBeforeWarehouseAccess
            || simulation.Vehicles["warehouse-hauler"].CargoCount != 0)
            throw new InvalidOperationException("FAIL: rejected warehouse access must preserve mine stock and vehicle cargo.");

        roads.ReleaseVehicle("warehouse-lane");
        roads.BeginPavementUpgrade("warehouse-lane", "upgrade-stock", ResourceKind.BridgeKit, materialCost: 1, workRequired: 1);
        roads.AdvancePavementUpgrade("warehouse-lane", 1);
        roads.AssignScenarioVehicle("warehouse-lane", "warehouse-hauler");
        var warehouseTrip = roads.BeginDeliveryCycle("warehouse-lane");
        roads.AdvanceLane("warehouse-lane", warehouseTrip.TravelTicks);
        if (warehouseStock[ResourceKind.RawOre] != 8 || warehouseTrip.Stage != MineDeliveryStage.Completed)
            throw new InvalidOperationException("FAIL: a paved lane must deliver cargo to its typed warehouse destination.");

        // A second lane proves paving can be driven by the real construction-project
        // lifecycle instead of the mine-road fixture work counter.
        var projectSiteStock = new Inventory();
        projectSiteStock.Add(ResourceKind.BridgeKit, 1);
        simulation.AddFacility(new Facility("project-mine-site", "mine-node", FacilityKind.Warehouse, projectSiteStock));
        var projectFactoryStock = new Inventory();
        projectFactoryStock.Add(ResourceKind.BridgeKit, 1);
        simulation.AddFacility(new Facility("project-factory-site", "mine-node", FacilityKind.Warehouse, projectFactoryStock));
        simulation.Design.Place(new DesignElement("planned-project-road", "infrastructure.road.pavement", 3, 0, 2, 1, ["road-in", "road-out"]));
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("roadworks-factory", "mine-node", projectFactoryStock));
        construction.ManufactureUnit("roadworks-factory", "roadworks-crane", ConstructionUnitKind.Crane,
            batteryCapacity: 20, cargoCapacity: 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });
        var craneReceipt = construction.BeginUnitCommissioning("roadworks-crane",
            ["mine-commissioning-out", "mine-commissioning-return"]).Complete();
        construction.CommissionUnit(craneReceipt);
        var project = construction.CreateProject("pave-project", "planned-project-road", "project-mine-site",
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 }, workRequired: 3);
        roads.ConnectDirtRoad("project-backed-lane", mine.Id, "warehouse-facility", receiverThroughputPerCycle: 8);
        try
        {
            roads.BeginPavementUpgrade("project-backed-lane", construction, project.Id);
            throw new InvalidOperationException("FAIL: an unapproved construction project must not be bound to a mine-road upgrade.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("must be approved", StringComparison.Ordinal))
        {
        }
        if (roads.Lanes["project-backed-lane"].IsUpgrading)
            throw new InvalidOperationException("FAIL: an unapproved project must leave its lane in the planned state.");
        construction.ApproveProject(project.Id);
        roads.BeginPavementUpgrade("project-backed-lane", construction, project.Id);
        if (!roads.Lanes["project-backed-lane"].IsUpgrading
            || roads.Lanes["project-backed-lane"].ConstructionProjectId != project.Id
            || roads.Lanes["project-backed-lane"].Surface != RoadSurface.Dirt)
            throw new InvalidOperationException("FAIL: project-backed paving must remain dirt while construction is in progress.");
        roads.AdvancePavementUpgrade("project-backed-lane", construction, 1);
        if (project.State != ConstructionProjectState.InProgress
            || project.WorkCompleted != 1
            || roads.Lanes["project-backed-lane"].Surface != RoadSurface.Dirt)
            throw new InvalidOperationException("FAIL: project crew and material gates must govern partial lane work.");
        roads.AdvancePavementUpgrade("project-backed-lane", construction, 2);
        if (project.State != ConstructionProjectState.WorkComplete
            || roads.Lanes["project-backed-lane"].Surface != RoadSurface.Pavement
            || roads.Lanes["project-backed-lane"].IsUpgrading
            || roads.Lanes["project-backed-lane"].UpgradeWorkCompleted != 3)
            throw new InvalidOperationException("FAIL: the lane becomes paved only when its bound construction project completes.");
        if (!project.AssignedUnitIds.Contains("roadworks-crane", StringComparer.Ordinal)
            || simulation.Facilities["project-mine-site"].Stock[ResourceKind.BridgeKit] != 0)
            throw new InvalidOperationException("FAIL: project-backed paving must retain exact crew and committed material evidence.");

        // Two more lane projects compete for the same finite crane. The first
        // project to advance reserves it; the other must wait without paving.
        projectSiteStock.Add(ResourceKind.BridgeKit, 2);
        var queuedProjectA = construction.CreateProject("queued-road-project-a", "planned-project-road",
            "project-mine-site",
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 }, workRequired: 2);
        var queuedProjectB = construction.CreateProject("queued-road-project-b", "planned-project-road",
            "project-mine-site",
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 }, workRequired: 2);
        roads.ConnectDirtRoad("queued-project-lane-a", mine.Id, "warehouse-facility", receiverThroughputPerCycle: 8);
        roads.ConnectDirtRoad("queued-project-lane-b", mine.Id, "warehouse-facility", receiverThroughputPerCycle: 8);
        construction.ApproveProject(queuedProjectA.Id);
        construction.ApproveProject(queuedProjectB.Id);
        roads.BeginPavementUpgrade("queued-project-lane-a", construction, queuedProjectA.Id);
        roads.BeginPavementUpgrade("queued-project-lane-b", construction, queuedProjectB.Id);

        roads.AdvancePavementUpgrade("queued-project-lane-a", construction, 1);
        roads.AdvancePavementUpgrade("queued-project-lane-b", construction, 1);
        if (queuedProjectA.State != ConstructionProjectState.InProgress
            || queuedProjectB.State != ConstructionProjectState.WaitingForEquipment
            || queuedProjectA.AssignedUnitIds.Count != 1
            || queuedProjectB.AssignedUnitIds.Count != 0
            || roads.Lanes["queued-project-lane-a"].Surface != RoadSurface.Dirt
            || roads.Lanes["queued-project-lane-b"].Surface != RoadSurface.Dirt)
            throw new InvalidOperationException("FAIL: concurrent lane projects must reserve one finite crane exclusively and keep both partial lanes dirt.");

        var exclusiveReservation = new
        {
            projectAState = queuedProjectA.State.ToString(),
            projectAAssignedUnitIds = queuedProjectA.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            projectBState = queuedProjectB.State.ToString(),
            projectBAssignedUnitIds = queuedProjectB.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            laneASurface = roads.Lanes["queued-project-lane-a"].Surface.ToString(),
            laneBSurface = roads.Lanes["queued-project-lane-b"].Surface.ToString()
        };

        roads.AdvancePavementUpgrade("queued-project-lane-a", construction, 1);
        roads.AdvancePavementUpgrade("queued-project-lane-b", construction, 1);
        if (queuedProjectA.State != ConstructionProjectState.WorkComplete
            || queuedProjectB.State != ConstructionProjectState.InProgress
            || !queuedProjectB.AssignedUnitIds.Contains("roadworks-crane", StringComparer.Ordinal)
            || roads.Lanes["queued-project-lane-a"].Surface != RoadSurface.Pavement
            || roads.Lanes["queued-project-lane-b"].Surface != RoadSurface.Dirt)
            throw new InvalidOperationException("FAIL: completing one lane project must release the finite crane to the waiting project without prematurely paving it.");

        var craneReleasedAndReassigned = new
        {
            projectAState = queuedProjectA.State.ToString(),
            projectAAssignedUnitIds = queuedProjectA.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            projectBState = queuedProjectB.State.ToString(),
            projectBAssignedUnitIds = queuedProjectB.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            laneASurface = roads.Lanes["queued-project-lane-a"].Surface.ToString(),
            laneBSurface = roads.Lanes["queued-project-lane-b"].Surface.ToString()
        };

        roads.AdvancePavementUpgrade("queued-project-lane-b", construction, 1);
        if (queuedProjectB.State != ConstructionProjectState.WorkComplete
            || roads.Lanes["queued-project-lane-b"].Surface != RoadSurface.Pavement)
            throw new InvalidOperationException("FAIL: the waiting lane must pave only after its own project reaches WorkComplete.");

        Projection = new
        {
            schema = "constructorbots.mine-road-fleet-contention.v1",
            fixture = "deterministic-mine-road-contention-test",
            evidenceKind = "deterministic-simulation-fixture",
            sharedUnitId = "roadworks-crane",
            projectAId = queuedProjectA.Id,
            projectBId = queuedProjectB.Id,
            laneAId = "queued-project-lane-a",
            laneBId = "queued-project-lane-b",
            stages = new[]
            {
                new { id = "exclusive-reservation", state = exclusiveReservation },
                new { id = "release-and-reassign", state = craneReleasedAndReassigned },
                new
                {
                    id = "independent-completion",
                    state = new
                    {
                        projectAState = queuedProjectA.State.ToString(),
                        projectAAssignedUnitIds = queuedProjectA.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                        projectBState = queuedProjectB.State.ToString(),
                        projectBAssignedUnitIds = queuedProjectB.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                        laneASurface = roads.Lanes["queued-project-lane-a"].Surface.ToString(),
                        laneBSurface = roads.Lanes["queued-project-lane-b"].Surface.ToString()
                    }
                }
            }
        };
    }
}
