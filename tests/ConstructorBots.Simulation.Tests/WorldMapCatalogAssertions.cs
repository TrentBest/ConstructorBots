using ConstructorBots.Simulation;

public static class WorldMapCatalogAssertions
{
    public static object CreateProjection()
    {
        static Simulation CreateWorld(string nodeId, int initialOre, int initialAlloy, int initialBridgeKits)
        {
            var simulation = new Simulation();
            simulation.Tracks.AddNode(new TrackNode(nodeId, 0, 0));
            var inventory = new Inventory();
            if (initialOre > 0) inventory.Add(ResourceKind.RawOre, initialOre);
            if (initialAlloy > 0) inventory.Add(ResourceKind.RefinedAlloy, initialAlloy);
            if (initialBridgeKits > 0) inventory.Add(ResourceKind.BridgeKit, initialBridgeKits);
            simulation.AddFacility(new Facility($"store-{nodeId}", nodeId, FacilityKind.Warehouse, inventory));
            return simulation;
        }

        var catalog = new WorldMapCatalog();
        catalog.Register(new WorldMapDefinition("map:ashen-basin", "Ashen Basin", WorldMapAccessMode.Starting),
            () => CreateWorld("projection-ashen", 12, 0, 0));
        catalog.Register(new WorldMapDefinition("map:glass-reach", "Glass Reach",
            WorldMapAccessMode.Progression, "progression:survey-the-rift"),
            () => CreateWorld("projection-glass", 0, 4, 0));
        catalog.Register(new WorldMapDefinition("map:starfall-archive", "Starfall Archive",
            WorldMapAccessMode.OptionalPurchase, "offer:starfall-map"),
            () => CreateWorld("projection-starfall", 0, 0, 7));

        catalog.RunActive(simulation => simulation.Facilities["store-projection-ashen"].Stock.Add(ResourceKind.RawOre, 3));
        catalog.UnlockByProgression("map:glass-reach", "progression:survey-the-rift");
        catalog.SwitchTo("map:glass-reach");
        catalog.RunActive(simulation => simulation.Facilities["store-projection-glass"].Stock.Add(ResourceKind.RefinedAlloy, 2));
        catalog.GrantPurchaseEntitlement("map:starfall-archive", "offer:starfall-map", "fixture-entitlement-001");
        catalog.SwitchTo("map:starfall-archive");
        catalog.SwitchTo("map:ashen-basin");
        var ashenOre = catalog.RunActive(simulation => simulation.Facilities["store-projection-ashen"].Stock[ResourceKind.RawOre]);
        catalog.SwitchTo("map:glass-reach");
        var glassAlloy = catalog.RunActive(simulation => simulation.Facilities["store-projection-glass"].Stock[ResourceKind.RefinedAlloy]);
        catalog.SwitchTo("map:starfall-archive");
        var starfallKits = catalog.RunActive(simulation => simulation.Facilities["store-projection-starfall"].Stock[ResourceKind.BridgeKit]);
        catalog.SwitchTo("map:glass-reach");

        return new
        {
            schema = "constructorbots.world-map-projection.v1",
            fixture = "deterministic-map-session-test",
            activeMapId = catalog.ActiveMapId,
            maps = catalog.Maps.Select(map => new
            {
                id = map.Id,
                displayName = map.DisplayName,
                accessMode = map.AccessMode.ToString(),
                availability = map.Availability.ToString(),
                isActive = map.IsActive,
                accessEvidence = map.AccessEvidence,
                retainedInventory = map.Id switch
                {
                    "map:ashen-basin" => new Dictionary<string, int> { ["RawOre"] = ashenOre },
                    "map:glass-reach" => new Dictionary<string, int> { ["RefinedAlloy"] = glassAlloy },
                    "map:starfall-archive" => new Dictionary<string, int> { ["BridgeKit"] = starfallKits },
                    _ => new Dictionary<string, int>()
                }
            }).ToArray()
        };
    }

    public static void Run()
    {
        static Simulation CreateWorld(string nodeId, int initialOre)
        {
            var simulation = new Simulation();
            simulation.Tracks.AddNode(new TrackNode(nodeId, 0, 0));
            var inventory = new Inventory();
            if (initialOre > 0) inventory.Add(ResourceKind.RawOre, initialOre);
            simulation.AddFacility(new Facility($"store-{nodeId}", nodeId, FacilityKind.Warehouse, inventory));
            return simulation;
        }

        var catalog = new WorldMapCatalog();
        catalog.Register(new WorldMapDefinition("map:ashen-basin", "Ashen Basin", WorldMapAccessMode.Starting),
            () => CreateWorld("ashen-node", 12));
        catalog.Register(new WorldMapDefinition("map:glass-reach", "Glass Reach",
            WorldMapAccessMode.Progression, "progression:survey-the-rift"),
            () => CreateWorld("glass-node", 4));
        catalog.Register(new WorldMapDefinition("map:starfall-archive", "Starfall Archive",
            WorldMapAccessMode.OptionalPurchase, "offer:starfall-map"),
            () => CreateWorld("starfall-node", 7));

        Check(catalog.ActiveMapId == "map:ashen-basin", "the first starting map becomes active");
        catalog.RunActive(simulation => simulation.Facilities["store-ashen-node"].Stock.Add(ResourceKind.RawOre, 3));
        Throws<InvalidOperationException>(() => catalog.SwitchTo("map:glass-reach"),
            "a progression-locked map cannot be selected");
        Throws<InvalidOperationException>(() => catalog.UnlockByProgression("map:glass-reach", "progression:other"),
            "unrelated progression cannot unlock a map");
        Check(catalog.UnlockByProgression("map:glass-reach", "progression:survey-the-rift")
            && !catalog.UnlockByProgression("map:glass-reach", "progression:survey-the-rift"),
            "progression unlock is explicit and idempotent");
        Check(catalog.GetStatus("map:glass-reach").AccessEvidence == "progression:survey-the-rift",
            "progression access records the exact evidence identifier without duplicating its namespace");
        catalog.SwitchTo("map:glass-reach");
        catalog.RunActive(simulation => simulation.Facilities["store-glass-node"].Stock.Add(ResourceKind.RefinedAlloy, 2));
        Throws<InvalidOperationException>(() => catalog.RunMap("map:ashen-basin", simulation =>
            simulation.Facilities["store-ashen-node"].Stock.Add(ResourceKind.RawOre, 1)),
            "commands against the active map cannot silently address another map's facilities");
        catalog.SwitchTo("map:ashen-basin");
        Check(catalog.RunActive(simulation => simulation.Facilities["store-ashen-node"].Stock[ResourceKind.RawOre]) == 15,
            "switching away and back preserves the original map's in-memory inventory");
        catalog.SwitchTo("map:glass-reach");
        Check(catalog.RunActive(simulation => simulation.Facilities["store-glass-node"].Stock[ResourceKind.RefinedAlloy]) == 2,
            "each map retains its own independent simulation state while inactive");
        Throws<InvalidOperationException>(() => catalog.GrantPurchaseEntitlement(
            "map:starfall-archive", "offer:wrong-map", "store-receipt-001"),
            "a purchase entitlement must match the declared offer");
        Check(catalog.GrantPurchaseEntitlement("map:starfall-archive", "offer:starfall-map", "store-receipt-001")
            && !catalog.GrantPurchaseEntitlement("map:starfall-archive", "offer:starfall-map", "store-receipt-001"),
            "a verified purchase entitlement is recorded once and exact retries are idempotent");
        Check(catalog.GetStatus("map:starfall-archive").AccessEvidence == "purchase:offer:starfall-map:store-receipt-001",
            "purchase access records the offer and external entitlement receipt provenance");
        catalog.SwitchTo("map:starfall-archive");
        Check(catalog.GetStatus("map:starfall-archive").IsActive
            && catalog.GetStatus("map:ashen-basin").Availability == WorldMapAvailability.Available
            && !catalog.GetStatus("map:ashen-basin").IsActive,
            "map access, active selection, and each map's retained world state are separate concerns");
        Throws<InvalidOperationException>(() => catalog.GrantPurchaseEntitlement(
            "map:starfall-archive", "offer:starfall-map", "store-receipt-002"),
            "a second distinct entitlement cannot silently replace the recorded grant");
    }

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
}
