using ConstructorBots.Simulation;

internal static class LogisticsDestinationAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("pallet-node", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("warehouse-node", 2, 0));
        simulation.AddFacility(new Facility("pallet-facility", "pallet-node", FacilityKind.Pallet, new Inventory()));
        simulation.AddFacility(new Facility("warehouse-facility", "warehouse-node", FacilityKind.Warehouse, new Inventory()));

        var registry = new LogisticsDestinationRegistry(simulation);
        var pallet = registry.RegisterPallet("pallet-01", "pallet-facility", storageCapacity: 10);
        var warehouse = registry.RegisterWarehouse("warehouse-01", "warehouse-facility", storageCapacity: 100);

        if (pallet.MinimumRoadSurface != RoadSurface.Dirt
            || !pallet.CanReceiveFrom(RoadSurface.Dirt)
            || !pallet.CanReceiveFrom(RoadSurface.Pavement))
            throw new InvalidOperationException("FAIL: pallet destinations must accept dirt and paved access.");

        if (warehouse.MinimumRoadSurface != RoadSurface.Pavement
            || warehouse.CanReceiveFrom(RoadSurface.Dirt)
            || !warehouse.CanReceiveFrom(RoadSurface.Pavement))
            throw new InvalidOperationException("FAIL: warehouse destinations must require paved access.");

        var stock = new Inventory();
        stock.Add(ResourceKind.RawOre, 6);
        warehouse.EnsureCanReceive(stock, ResourceKind.RawOre, 4);
        try
        {
            warehouse.EnsureCanReceive(stock, ResourceKind.BridgeKit, 1);
            throw new InvalidOperationException("FAIL: aggregate warehouse capacity must reject overflow.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("capacity exceeded", StringComparison.Ordinal))
        {
        }

        if (stock[ResourceKind.RawOre] != 6 || stock[ResourceKind.BridgeKit] != 0)
            throw new InvalidOperationException("FAIL: capacity preflight must not mutate inventory.");

        try
        {
            registry.RegisterWarehouse("wrong-kind", "pallet-facility", 10);
            throw new InvalidOperationException("FAIL: warehouse registration must reject a pallet facility.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("requires a Warehouse", StringComparison.Ordinal))
        {
        }

        try
        {
            registry.RegisterPallet("pallet-01", "pallet-facility", 10);
            throw new InvalidOperationException("FAIL: duplicate destination IDs must be rejected.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("Duplicate logistics destination", StringComparison.Ordinal))
        {
        }
    }
}
