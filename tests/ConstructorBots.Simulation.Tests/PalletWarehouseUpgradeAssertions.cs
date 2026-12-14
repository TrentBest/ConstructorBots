using ConstructorBots.Simulation;

internal static class PalletWarehouseUpgradeAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("mine-node", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("pallet-node", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("materials-node", 2, 0));

        var palletInventory = new Inventory();
        palletInventory.Add(ResourceKind.RawOre, 5);
        var materials = new Inventory();
        materials.Add(ResourceKind.BridgeKit, 1);
        materials.Add(ResourceKind.RefinedAlloy, 2);
        simulation.AddFacility(new Facility("pallet-facility", "pallet-node", FacilityKind.Pallet, palletInventory));
        simulation.AddFacility(new Facility("upgrade-materials", "materials-node", FacilityKind.Warehouse, materials));
        simulation.AddVehicle(new Vehicle("pallet-hauler", VehicleRole.Miner, "mine-node", 20, 20,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 20, 10, 1),
            new RoadClassSpecification(RoadSurface.Pavement, 40, 30, 1));
        var mine = roads.RegisterMine("ore-mine", "mine-node", ResourceKind.RawOre, stock: 12, extractionPerCycle: 8);
        roads.Destinations.RegisterPallet("pallet-destination", "pallet-facility", storageCapacity: 10);
        roads.ConnectDestinationRoad("pallet-lane", mine.Id, "pallet-destination", receiverThroughputPerCycle: 8);

        var materialsBeforeRejectedUpgrade = materials[ResourceKind.RefinedAlloy];
        try
        {
            roads.BeginPalletWarehouseUpgrade("pallet-destination", "upgrade-materials",
                ResourceKind.RefinedAlloy, materialCost: 2, workRequired: 3, warehouseStorageCapacity: 20);
            throw new InvalidOperationException("FAIL: an unpaved pallet lane must block warehouse upgrade.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("must be paved and idle", StringComparison.Ordinal))
        {
        }
        if (materials[ResourceKind.RefinedAlloy] != materialsBeforeRejectedUpgrade)
            throw new InvalidOperationException("FAIL: rejected upgrade must not consume materials.");

        roads.BeginPavementUpgrade("pallet-lane", "upgrade-materials", ResourceKind.BridgeKit,
            materialCost: 1, workRequired: 2);
        roads.AdvancePavementUpgrade("pallet-lane", 2);
        roads.RegisterVehicleProfile("pallet-hauler", new RoadVehicleProfile(4, 1));
        roads.AssignScenarioVehicle("pallet-lane", "pallet-hauler");

        try
        {
            roads.BeginPalletWarehouseUpgrade("pallet-destination", "upgrade-materials",
                ResourceKind.RefinedAlloy, materialCost: 2, workRequired: 3, warehouseStorageCapacity: 4);
            throw new InvalidOperationException("FAIL: warehouse upgrade must preserve existing pallet stock.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("below current pallet stock", StringComparison.Ordinal))
        {
        }
        if (materials[ResourceKind.RefinedAlloy] != materialsBeforeRejectedUpgrade)
            throw new InvalidOperationException("FAIL: undersized warehouse capacity must be rejected before material consumption.");

        var upgrade = roads.BeginPalletWarehouseUpgrade("pallet-destination", "upgrade-materials",
            ResourceKind.RefinedAlloy, materialCost: 2, workRequired: 3, warehouseStorageCapacity: 20);
        if (upgrade.WorkCompleted != 0 || upgrade.IsComplete
            || simulation.Facilities["pallet-facility"].Kind != FacilityKind.Pallet
            || roads.Destinations.Get("pallet-destination").Kind != LogisticsDestinationKind.Pallet
            || materials[ResourceKind.RefinedAlloy] != 0)
            throw new InvalidOperationException("FAIL: upgrade start must reserve materials but preserve pallet identity and type until work completes.");

        var mineStockDuringUpgrade = mine.Stock;
        try
        {
            roads.BeginDeliveryCycle("pallet-lane");
            throw new InvalidOperationException("FAIL: pallet delivery must be paused while its warehouse upgrade is in progress.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("being upgraded", StringComparison.Ordinal))
        {
        }
        if (mine.Stock != mineStockDuringUpgrade || simulation.Vehicles["pallet-hauler"].CargoCount != 0)
            throw new InvalidOperationException("FAIL: delivery paused by a warehouse upgrade must not extract resources or load cargo.");

        roads.AdvancePalletWarehouseUpgrade("pallet-destination", 2);
        if (upgrade.WorkCompleted != 2 || upgrade.IsComplete
            || simulation.Facilities["pallet-facility"].Kind != FacilityKind.Pallet)
            throw new InvalidOperationException("FAIL: partial upgrade work must not realize a warehouse.");

        roads.AdvancePalletWarehouseUpgrade("pallet-destination", 1);
        var facility = simulation.Facilities["pallet-facility"];
        var destination = roads.Destinations.Get("pallet-destination");
        if (!upgrade.IsComplete || facility.Kind != FacilityKind.Warehouse
            || destination.Kind != LogisticsDestinationKind.Warehouse
            || destination.MinimumRoadSurface != RoadSurface.Pavement
            || destination.StorageCapacity != 20
            || destination.FacilityId != "pallet-facility"
            || facility.Stock[ResourceKind.RawOre] != 5)
            throw new InvalidOperationException("FAIL: completed upgrade must preserve facility/destination identity and inventory while enforcing warehouse access and capacity.");

        if (destination.CanReceiveFrom(RoadSurface.Dirt) || !destination.CanReceiveFrom(RoadSurface.Pavement))
            throw new InvalidOperationException("FAIL: upgraded warehouse must reject dirt and accept paved access.");

        var trip = roads.BeginDeliveryCycle("pallet-lane");
        roads.AdvanceLane("pallet-lane", trip.TravelTicks);
        if (facility.Stock[ResourceKind.RawOre] != 13 || mine.Stock != 4
            || trip.Stage != MineDeliveryStage.Completed)
            throw new InvalidOperationException("FAIL: the existing paved service lane must continue delivering into the upgraded warehouse.");
    }
}
