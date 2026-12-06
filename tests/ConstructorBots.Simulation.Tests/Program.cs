using ConstructorBots.Simulation;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException($"FAIL: {message}");
}

static void Throws<T>(Action action, string message) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
}

static Simulation CreateScenario()
{
    var game = new Simulation();
    game.Tracks.Add(new TrackSegment("mine-dump", "mine", "dump", 2));
    game.Tracks.Add(new TrackSegment("dump-freight", "dump", "freight", 2));
    game.Tracks.Add(new TrackSegment("freight-refinery", "freight", "refinery", 3));
    game.Tracks.Add(new TrackSegment("refinery-warehouse", "refinery", "warehouse", 2));
    game.Tracks.Add(new TrackSegment("upper-crossing", "refinery", "warehouse-upper", 1, requiresBridge: true, bridgeWorkRequired: 2));

    game.AddFacility(new Facility("mine", "mine", FacilityKind.Mine, new Inventory()));
    game.AddFacility(new Facility("dump", "dump", FacilityKind.ResourceDump, new Inventory()));
    game.AddFacility(new Facility("freight", "freight", FacilityKind.FreightInterchange, new Inventory()));
    game.AddFacility(new Facility("refinery", "refinery", FacilityKind.Refinery, new Inventory()));
    game.AddFacility(new Facility("warehouse", "warehouse", FacilityKind.Warehouse, new Inventory()));
    game.AddFacility(new Facility("yard", "yard", FacilityKind.Warehouse, new Inventory()));
    game.AddVehicle(new Vehicle("miner-01", VehicleRole.Miner, "mine", 8, 4));
    game.AddVehicle(new Vehicle("transfer-01", VehicleRole.Transfer, "dump", 12, 4));
    game.AddVehicle(new Vehicle("freight-01", VehicleRole.Freight, "freight", 12, 8));
    game.AddVehicle(new Vehicle("delivery-01", VehicleRole.Transfer, "refinery", 12, 8));
    return game;
}

var simulation = CreateScenario();
simulation.Extract("mine", ResourceKind.RawOre, 4);
simulation.Load("miner-01", "mine", ResourceKind.RawOre, 4);
simulation.Move("miner-01", ["mine-dump"]);
simulation.Unload("miner-01", "dump", ResourceKind.RawOre, 4);
simulation.Load("transfer-01", "dump", ResourceKind.RawOre, 4);
simulation.Move("transfer-01", ["dump-freight"]);
simulation.Unload("transfer-01", "freight", ResourceKind.RawOre, 4);
simulation.Load("freight-01", "freight", ResourceKind.RawOre, 4);
simulation.Move("freight-01", ["freight-refinery"]);
simulation.Unload("freight-01", "refinery", ResourceKind.RawOre, 4);
simulation.Refine("refinery", new Recipe(ResourceKind.RawOre, 2, ResourceKind.RefinedAlloy, 1), batches: 2);
simulation.Load("delivery-01", "refinery", ResourceKind.RefinedAlloy, 2);
simulation.Move("delivery-01", ["refinery-warehouse"]);
simulation.Unload("delivery-01", "warehouse", ResourceKind.RefinedAlloy, 2);

Check(simulation.Facilities["warehouse"].Stock[ResourceKind.RefinedAlloy] == 2, "complete mine-to-warehouse chain");
Check(simulation.Facilities["refinery"].Stock[ResourceKind.RawOre] == 0, "refinery consumes recipe input");
Check(simulation.Vehicles["miner-01"].Energy == 6, "movement consumes fixture-defined battery energy");
Check(simulation.Events.Count(e => e.StartsWith("cargo.", StringComparison.Ordinal)) == 8, "every handoff is recorded");

var blocked = CreateScenario();
Throws<InvalidOperationException>(() => blocked.Move("delivery-01", ["upper-crossing"]), "unbuilt elevated route is closed");
Throws<InvalidOperationException>(() => blocked.Move("miner-01", ["mine-dump", "dump-freight", "freight-refinery", "refinery-warehouse"]), "insufficient battery blocks an overlong route");
Throws<InvalidOperationException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, 5), "cargo capacity rejects oversized loads");
Throws<InvalidOperationException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, 1), "facility inventory rejects unavailable cargo");

blocked.Facilities["yard"].Stock.Add(ResourceKind.BridgeKit, 2);
blocked.BuildBridge("upper-crossing", "yard", ResourceKind.BridgeKit, materialCost: 2, workUnits: 1);
Throws<InvalidOperationException>(() => blocked.Move("delivery-01", ["upper-crossing"]), "partially built bridge remains closed");
blocked.Facilities["yard"].Stock.Add(ResourceKind.BridgeKit, 2);
blocked.BuildBridge("upper-crossing", "yard", ResourceKind.BridgeKit, materialCost: 2, workUnits: 1);
Check(blocked.Tracks.Segments.Single(s => s.Id == "upper-crossing").IsOpen, "bridge opens only after required work");
blocked.Move("delivery-01", ["upper-crossing"]);
Check(blocked.Vehicles["delivery-01"].NodeId == "warehouse-upper", "vehicle can use completed elevated crossing");

var replay = CreateScenario();
replay.Extract("mine", ResourceKind.RawOre, 4);
Check(replay.Events.SequenceEqual(CreateScenario().Events.Concat(["resource.extracted:mine:RawOre:4"])), "same ordered commands produce the same event trace");

Console.WriteLine("PASS: 12 logistics, inventory, energy, bridge, and determinism assertions.");
