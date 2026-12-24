using System.Text.Json;
using ConstructorBots.Simulation;
using ConstructorBots.Experience;
using TheSingularityWorkshop.Economy;
using ConstructorBots.Persistence;
using ConstructorBots.Simulation.Tests;

if (args.Length == 3 && args[0] == "--ledger-writer")
{
    var childStore = new FileCorridorRouteGhostLedgerStore(args[1]);
    var childLedger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
    var childReplacement = new CorridorRouteGhostCommitLedger(
        childLedger.Current,
        childLedger.CurrentIdentities);
    childStore.CompareAndSave(childReplacement, args[2]);
    Console.WriteLine("LEDGER WRITER COMMITTED");
    return;
}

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
    game.Tracks.AddNode(new TrackNode("mine", 0, 0));
    game.Tracks.AddNode(new TrackNode("dump", 2, 0));
    game.Tracks.AddNode(new TrackNode("freight", 4, 0));
    game.Tracks.AddNode(new TrackNode("refinery", 6, 0));
    game.Tracks.AddNode(new TrackNode("warehouse", 8, 0));
    game.Tracks.AddNode(new TrackNode("yard", 4, 2));
    game.Tracks.AddNode(new TrackNode("upper-west", 7, -2, 1));
    game.Tracks.AddNode(new TrackNode("upper-east", 7, 2, 1));
    game.Tracks.Add(new TrackSegment("mine-dump", "mine", "dump", 2));
    game.Tracks.Add(new TrackSegment("dump-freight", "dump", "freight", 2));
    game.Tracks.Add(new TrackSegment("freight-refinery", "freight", "refinery", 3));
    game.Tracks.Add(new TrackSegment("refinery-warehouse", "refinery", "warehouse", 2));
    game.Tracks.Add(new TrackSegment("upper-crossing", "upper-west", "upper-east", 1, requiresBridge: true, bridgeWorkRequired: 2, layer: 1));

    game.Design.Place(new DesignElement("planned-smelter", "industry.smelter.future", 2, 4, 3, 2, ["ore-in", "alloy-out"]));
    game.Design.Place(new DesignElement("planned-constructor-foundry", "constructors.factory.future", 7, 4, 4, 3, ["alloy-in", "bots-out"]));
    game.Design.Place(new DesignElement("alternate-constructor-foundry", "constructors.factory.future.alternate", 9, 5, 4, 3, ["alloy-in", "bots-out"]));
    game.Design.Connect(new DesignConnection("planned-alloy-feed", "planned-smelter", "alloy-out", "planned-constructor-foundry", "alloy-in"));

    game.AddFacility(new Facility("mine", "mine", FacilityKind.Mine, new Inventory()));
    game.AddFacility(new Facility("dump", "dump", FacilityKind.ResourceDump, new Inventory()));
    game.AddFacility(new Facility("freight", "freight", FacilityKind.FreightInterchange, new Inventory()));
    game.AddFacility(new Facility("refinery", "refinery", FacilityKind.Refinery, new Inventory()));
    game.AddFacility(new Facility("warehouse", "warehouse", FacilityKind.Warehouse, new Inventory()));
    game.AddFacility(new Facility("yard", "yard", FacilityKind.Warehouse, new Inventory()));
    game.AddScenarioVehicle(new Vehicle("miner-01", VehicleRole.Miner, "mine", 8, 4, VehicleTool.MiningDrill | VehicleTool.CargoHandling));
    game.AddScenarioVehicle(new Vehicle("transfer-01", VehicleRole.Transfer, "dump", 12, 4, VehicleTool.CargoHandling));
    game.AddScenarioVehicle(new Vehicle("freight-01", VehicleRole.Freight, "freight", 12, 8, VehicleTool.CargoHandling));
    game.AddScenarioVehicle(new Vehicle("delivery-01", VehicleRole.Transfer, "refinery", 12, 8, VehicleTool.CargoHandling));
    game.AddScenarioVehicle(new Vehicle("bridge-01", VehicleRole.General, "upper-west", 12, 4, VehicleTool.CargoHandling));
    return game;
}

static Simulation RunScenario()
{
    var game = CreateScenario();
    game.Extract("miner-01", "mine", ResourceKind.RawOre, 4);
    game.Load("miner-01", "mine", ResourceKind.RawOre, 4);
    game.Move("miner-01", ["mine-dump"]);
    game.Unload("miner-01", "dump", ResourceKind.RawOre, 4);
    game.Load("transfer-01", "dump", ResourceKind.RawOre, 4);
    game.Move("transfer-01", ["dump-freight"]);
    game.Unload("transfer-01", "freight", ResourceKind.RawOre, 4);
    game.Load("freight-01", "freight", ResourceKind.RawOre, 4);
    game.Move("freight-01", ["freight-refinery"]);
    game.Unload("freight-01", "refinery", ResourceKind.RawOre, 4);
    game.Refine("refinery", new Recipe(ResourceKind.RawOre, 2, ResourceKind.RefinedAlloy, 1), batches: 2);
    game.Load("delivery-01", "refinery", ResourceKind.RefinedAlloy, 2);
    game.Move("delivery-01", ["refinery-warehouse"]);
    game.Unload("delivery-01", "warehouse", ResourceKind.RefinedAlloy, 2);
    return game;
}

static (Simulation Simulation, MineRoadSystem Roads, ResourceMine Mine, Facility Receiver, Vehicle Vehicle)
    CreateMineRoadProbe(string vehicleId, int cargoCapacity, int receiverThroughput, int extractionRate, int emptyWeight)
{
    var game = new Simulation();
    game.Tracks.AddNode(new TrackNode("probe-mine", 0, 0));
    game.Tracks.AddNode(new TrackNode("probe-transfer", 1, 0));
    var receiver = new Facility("probe-receiver", "probe-transfer", FacilityKind.ResourceDump, new Inventory());
    game.AddFacility(receiver);
    var vehicle = new Vehicle(vehicleId, VehicleRole.Miner, "probe-mine", 20, cargoCapacity,
        VehicleTool.MiningDrill | VehicleTool.CargoHandling);
    game.AddScenarioVehicle(vehicle);
    var roads = new MineRoadSystem(game,
        new RoadClassSpecification(RoadSurface.Dirt, 12, 8, 4),
        new RoadClassSpecification(RoadSurface.Pavement, 48, 36, 2));
    var mine = roads.RegisterMine("probe-resource", "probe-mine", ResourceKind.RawOre, stock: 20, extractionPerCycle: extractionRate);
    roads.ConnectDirtRoad("probe-lane", mine.Id, receiver.Id, receiverThroughput);
    roads.RegisterVehicleProfile(vehicleId, new RoadVehicleProfile(emptyWeight, 1));
    roads.AssignScenarioVehicle("probe-lane", vehicleId);
    return (game, roads, mine, receiver, vehicle);
}

static (string[] Events, string[] Reservations, string? Occupant) RunIntersectionReplay()
{
    var game = new Simulation();
    game.Tracks.AddNode(new TrackNode("west", 0, 1));
    game.Tracks.AddNode(new TrackNode("junction", 1, 1));
    game.Tracks.AddNode(new TrackNode("east", 2, 1));
    game.Tracks.AddNode(new TrackNode("north", 1, 0));
    game.Tracks.AddNode(new TrackNode("south", 1, 2));
    game.Tracks.Add(new TrackSegment("west-junction", "west", "junction", 2));
    game.Tracks.Add(new TrackSegment("junction-east", "junction", "east", 3));
    game.Tracks.Add(new TrackSegment("north-junction", "north", "junction", 4));
    game.Tracks.Add(new TrackSegment("junction-south", "junction", "south", 5));
    game.AddScenarioVehicle(new Vehicle("approach-a-1", VehicleRole.General, "west", 20, 2));
    game.AddScenarioVehicle(new Vehicle("approach-a-2", VehicleRole.General, "west", 20, 2));
    game.AddScenarioVehicle(new Vehicle("approach-b-1", VehicleRole.General, "north", 20, 2));
    game.AddScenarioVehicle(new Vehicle("approach-b-2", VehicleRole.General, "north", 20, 2));
    var intersection = game.RegisterAtGradeIntersection("yard-crossing", "junction", ["west-junction"], ["north-junction"], traversalTicks: 2);
    game.RequestIntersectionPassage("yard-crossing", "approach-a-1", "west-junction", "junction-east");
    game.RequestIntersectionPassage("yard-crossing", "approach-a-2", "west-junction", "junction-east");
    game.RequestIntersectionPassage("yard-crossing", "approach-b-1", "north-junction", "junction-south");
    game.RequestIntersectionPassage("yard-crossing", "approach-b-2", "north-junction", "junction-south");
    for (var tick = 0; tick < 10; tick++) game.AdvanceTrafficTick();
    return (game.Events.ToArray(), intersection.Reservations.Select(item => item.ToString()!).ToArray(), intersection.Occupant?.Id);
}

static object CreateAtGradeTrafficProjection()
{
    var game = new Simulation();
    game.Tracks.AddNode(new TrackNode("traffic-west", 0, 1));
    game.Tracks.AddNode(new TrackNode("traffic-junction", 1, 1));
    game.Tracks.AddNode(new TrackNode("traffic-east", 2, 1));
    game.Tracks.AddNode(new TrackNode("traffic-north", 1, 0));
    game.Tracks.AddNode(new TrackNode("traffic-south", 1, 2));
    game.Tracks.Add(new TrackSegment("traffic-west-in", "traffic-west", "traffic-junction", 2));
    game.Tracks.Add(new TrackSegment("traffic-east-out", "traffic-junction", "traffic-east", 3));
    game.Tracks.Add(new TrackSegment("traffic-north-in", "traffic-north", "traffic-junction", 4));
    game.Tracks.Add(new TrackSegment("traffic-south-out", "traffic-junction", "traffic-south", 5));
    game.AddScenarioVehicle(new Vehicle("traffic-a-01", VehicleRole.General, "traffic-west", 20, 2));
    game.AddScenarioVehicle(new Vehicle("traffic-a-02", VehicleRole.General, "traffic-west", 20, 2));
    game.AddScenarioVehicle(new Vehicle("traffic-b-01", VehicleRole.General, "traffic-north", 20, 2));
    game.AddScenarioVehicle(new Vehicle("traffic-b-02", VehicleRole.General, "traffic-north", 20, 2));
    var intersection = game.RegisterAtGradeIntersection("industrial-yard-crossing", "traffic-junction",
        ["traffic-west-in"], ["traffic-north-in"], traversalTicks: 2);
    game.RequestIntersectionPassage(intersection.Id, "traffic-a-01", "traffic-west-in", "traffic-east-out");
    game.RequestIntersectionPassage(intersection.Id, "traffic-a-02", "traffic-west-in", "traffic-east-out");
    game.RequestIntersectionPassage(intersection.Id, "traffic-b-01", "traffic-north-in", "traffic-south-out");
    game.RequestIntersectionPassage(intersection.Id, "traffic-b-02", "traffic-north-in", "traffic-south-out");
    for (var tick = 0; tick < 4; tick++) game.AdvanceTrafficTick();
    return new
    {
        schema = "constructorbots.at-grade-traffic-projection.v1",
        fixture = "deterministic-two-approach-alternation",
        intersectionId = intersection.Id,
        nodeId = intersection.NodeId,
        traversalTicks = intersection.TraversalTicks,
        occupant = intersection.Occupant?.Id,
        queuedA = intersection.Reservations.Count(item => item.Direction == IntersectionDirection.A && item.Status == IntersectionReservationStatus.Requested),
        queuedB = intersection.Reservations.Count(item => item.Direction == IntersectionDirection.B && item.Status == IntersectionReservationStatus.Requested),
        reservations = intersection.Reservations.Select(item => new
        {
            id = item.Id,
            vehicleId = item.VehicleId,
            direction = item.Direction.ToString(),
            incomingSegmentId = item.IncomingSegmentId,
            outgoingSegmentId = item.OutgoingSegmentId,
            status = item.Status.ToString(),
            remainingTicks = item.RemainingTicks
        }),
        events = game.Events.Where(item => item.StartsWith("intersection.", StringComparison.Ordinal))
    };
}

ConstruxAssemblyDesignAssertions.Run();
ResourceDeliveryPlanningAssertions.Run();
ConstructionArchetypeAssertions.Run();
SitePreparationAssertions.Run();
TerrainEarthworkEvidenceAssertions.Run();
EarthworkMaterialDispositionAssertions.Run();
EarthworkBulkDeliveryAssertions.Run();
InventoryStateAssertions.Run();
FacilityStateAssertions.Run();
VehicleStateAssertions.Run();
TrackNetworkStateAssertions.Run();
ConstructorBots.Simulation.Tests.FacilityProductionPortAssertions.Run();
CorridorVisualFixtureAssertions.Run();
CorridorRouteGhostCommitAssertions.Run();
CorridorRouteGhostLedgerCodecAssertions.Run();
CorridorRouteGhostLedgerFileStoreAssertions.Run();
CorridorRoutePlanStoreAssertions.Run();
ConstructorBots.Simulation.Tests.LiftBridgeOperationsAssertions.Run();
    ConstructorBots.Simulation.Tests.TrafficControllerStateAssertions.Run();
    ConstructorBots.Simulation.Tests.DomainRouteNetworkAssertions.Run();
ConstructorBots.Simulation.Tests.VehicleMobilityAssertions.Run();
RoadSegmentInstructionExecutionAssertions.Run();
ConstructorBots.Simulation.Tests.VehicleAssemblyAssertions.Run();
ConstructorBots.Simulation.Tests.ModularConstructionAssertions.Run();
ConstructorBots.Simulation.Tests.ConstructionMaterialAssertions.Run();
ConstructorBots.Simulation.Tests.ConstructionStructuralMemberAssertions.Run();
ConstructorBots.Simulation.Tests.GrammarAiConstructionAssertions.Run();
ConstructorBots.Simulation.Tests.VehicleArchitectureAssertions.Run();
ConstructorBots.Simulation.Tests.PrimaryLanderProgressionAssertions.Run();

var invalidPlacement = new Simulation();
Throws<InvalidOperationException>(() => invalidPlacement.AddVehicle(new Vehicle("orphan", VehicleRole.General, "missing-node", 4, 1)), "vehicles must start at registered track nodes");
var knownNodeNetwork = new TrackNetwork();
knownNodeNetwork.AddNode(new TrackNode("start", 0, 0));
Throws<InvalidOperationException>(() => knownNodeNetwork.ResolveRoute("start", []), "empty movement routes are rejected");

// Multi-input/output processing recipes preserve all-or-nothing inventory semantics.
var recipeProbe = new Simulation();
recipeProbe.Tracks.AddNode(new TrackNode("recipe-refinery", 0, 0));
var recipeStock = new Inventory(capacity: 6);
recipeStock.Add(ResourceKind.RawOre, 4);
recipeStock.Add(ResourceKind.BridgeKit, 1);
recipeProbe.AddFacility(new Facility("recipe-refinery", "recipe-refinery", FacilityKind.Refinery, recipeStock));
var industrialRecipe = new Recipe(
    new Dictionary<ResourceKind, int>
    {
        [ResourceKind.RawOre] = 2,
        [ResourceKind.BridgeKit] = 1
    },
    new Dictionary<ResourceKind, int>
    {
        [ResourceKind.RefinedAlloy] = 2,
        [ResourceKind.BridgeKit] = 1
    },
    new Dictionary<ResourceKind, int>
    {
        [ResourceKind.RawOre] = 1
    });
recipeProbe.Refine("recipe-refinery", industrialRecipe, batches: 1);
Check(recipeStock[ResourceKind.RawOre] == 3
    && recipeStock[ResourceKind.BridgeKit] == 1
    && recipeStock[ResourceKind.RefinedAlloy] == 2,
    "multi-input recipes consume every input and commit primary outputs plus byproducts together");

var insufficientRecipeStock = new Inventory();
insufficientRecipeStock.Add(ResourceKind.RawOre, 2);
recipeProbe.AddFacility(new Facility("insufficient-refinery", "recipe-refinery", FacilityKind.Refinery, insufficientRecipeStock));
Throws<InvalidOperationException>(
    () => recipeProbe.Refine("insufficient-refinery", industrialRecipe),
    "multi-input recipe rejects missing secondary inputs");
Check(insufficientRecipeStock[ResourceKind.RawOre] == 2
    && insufficientRecipeStock[ResourceKind.BridgeKit] == 0
    && insufficientRecipeStock[ResourceKind.RefinedAlloy] == 0,
    "failed multi-input recipe leaves every inventory line unchanged");

var boundedRecipeStock = new Inventory(capacity: 3);
boundedRecipeStock.Add(ResourceKind.RawOre, 2);
boundedRecipeStock.Add(ResourceKind.BridgeKit, 1);
recipeProbe.AddFacility(new Facility("bounded-refinery", "recipe-refinery", FacilityKind.Refinery, boundedRecipeStock));
Throws<InvalidOperationException>(
    () => recipeProbe.Refine("bounded-refinery", industrialRecipe),
    "multi-output recipe preflights aggregate inventory capacity");
Check(boundedRecipeStock[ResourceKind.RawOre] == 2
    && boundedRecipeStock[ResourceKind.BridgeKit] == 1
    && boundedRecipeStock[ResourceKind.RefinedAlloy] == 0,
    "capacity failure leaves all recipe inputs and outputs unchanged");

var simulation = RunScenario();
Check(simulation.Design.Elements.Count == 3 && simulation.Design.Connections.Count == 1 && simulation.Design.FindFootprintConflicts().Count == 1, "deterministic scenario preserves alternative unbuilt layouts, their planned connection, and the footprint conflict");
var plannedMineToWarehouse = simulation.Tracks.FindRoute("mine", "warehouse");
Check(plannedMineToWarehouse.SequenceEqual(["mine-dump", "dump-freight", "freight-refinery", "refinery-warehouse"]), "route planner resolves the connected mine-to-warehouse path");

var tieNetwork = new TrackNetwork();
tieNetwork.AddNode(new TrackNode("start", 0, 0));
tieNetwork.AddNode(new TrackNode("a", 1, 1));
tieNetwork.AddNode(new TrackNode("b", 1, -1));
tieNetwork.AddNode(new TrackNode("end", 2, 0));
tieNetwork.Add(new TrackSegment("a-start", "start", "a", 1));
tieNetwork.Add(new TrackSegment("b-start", "start", "b", 1));
tieNetwork.Add(new TrackSegment("a-end", "a", "end", 1));
tieNetwork.Add(new TrackSegment("b-end", "b", "end", 1));
tieNetwork.Add(new TrackSegment("direct-expensive", "start", "end", 3));
Check(tieNetwork.FindRoute("start", "end").SequenceEqual(["a-start", "a-end"]), "route planner minimizes energy and resolves equal-cost paths deterministically");

Check(simulation.Tracks.Nodes.Count == 8, "network exposes its explicit spatial nodes");
Check(simulation.Tracks.Segments.Single(segment => segment.Id == "upper-crossing").Layer == 1, "upper crossing retains its declared vertical layer");

var invalidSameLayer = new TrackNetwork();
invalidSameLayer.AddNode(new TrackNode("a", 0, 0));
invalidSameLayer.AddNode(new TrackNode("b", 10, 0));
invalidSameLayer.AddNode(new TrackNode("c", 5, -5));
invalidSameLayer.AddNode(new TrackNode("d", 5, 5));
invalidSameLayer.Add(new TrackSegment("ground", "a", "b", 1));
Throws<InvalidOperationException>(() => invalidSameLayer.Add(new TrackSegment("collision", "c", "d", 1)), "same-layer geometric crossings are rejected");

var invalidTJunction = new TrackNetwork();
invalidTJunction.AddNode(new TrackNode("a", 0, 0));
invalidTJunction.AddNode(new TrackNode("b", 10, 0));
invalidTJunction.AddNode(new TrackNode("c", 5, 0));
invalidTJunction.AddNode(new TrackNode("d", 5, 5));
invalidTJunction.Add(new TrackSegment("ground", "a", "b", 1));
Throws<InvalidOperationException>(() => invalidTJunction.Add(new TrackSegment("unjoined-tee", "c", "d", 1)), "unshared T-junctions are rejected rather than appearing connected");

var invalidCollinear = new TrackNetwork();
invalidCollinear.AddNode(new TrackNode("a", 0, 0));
invalidCollinear.AddNode(new TrackNode("b", 10, 0));
invalidCollinear.AddNode(new TrackNode("c", 5, 0));
invalidCollinear.AddNode(new TrackNode("d", 15, 0));
invalidCollinear.Add(new TrackSegment("ground", "a", "b", 1));
Throws<InvalidOperationException>(() => invalidCollinear.Add(new TrackSegment("overlap", "c", "d", 1)), "collinear same-layer overlaps are rejected");

var invalidUpper = new TrackNetwork();
invalidUpper.AddNode(new TrackNode("a", 0, 0));
invalidUpper.AddNode(new TrackNode("b", 10, 0));
invalidUpper.AddNode(new TrackNode("c", 5, -5, 1));
invalidUpper.AddNode(new TrackNode("d", 5, 5, 1));
invalidUpper.Add(new TrackSegment("ground", "a", "b", 1));
Throws<InvalidOperationException>(() => invalidUpper.Add(new TrackSegment("unbridged-upper", "c", "d", 1, layer: 1)), "upper-layer geometric crossings require bridge construction");

var unregisteredJunction = new TrackNetwork();
unregisteredJunction.AddNode(new TrackNode("west", 0, 1));
unregisteredJunction.AddNode(new TrackNode("junction", 1, 1));
unregisteredJunction.AddNode(new TrackNode("east", 2, 1));
unregisteredJunction.AddNode(new TrackNode("north", 1, 0));
unregisteredJunction.AddNode(new TrackNode("south", 1, 2));
unregisteredJunction.Add(new TrackSegment("west-in", "west", "junction", 1));
unregisteredJunction.Add(new TrackSegment("east-out", "junction", "east", 1));
unregisteredJunction.Add(new TrackSegment("north-in", "north", "junction", 1));
unregisteredJunction.Add(new TrackSegment("south-out", "junction", "south", 1));
Throws<InvalidOperationException>(() => unregisteredJunction.FindRoute("west", "east"),
    "route planning cannot traverse an unregistered multi-approach junction");

Check(simulation.Facilities["warehouse"].Stock[ResourceKind.RefinedAlloy] == 2, "complete mine-to-warehouse chain");
Check(simulation.Facilities["refinery"].Stock[ResourceKind.RawOre] == 0, "refinery consumes recipe input");
Check(simulation.Vehicles["miner-01"].Energy == 6, "movement consumes fixture-defined battery energy");
Check(simulation.Events.Count(e => e.StartsWith("cargo.", StringComparison.Ordinal)) == 8, "every handoff is recorded");
Check(simulation.CargoTransfers.Count == 8
    && simulation.CargoTransfers.All(item => item.Manifest.TotalQuantity > 0),
    "the complete mine-to-warehouse chain records each physical handoff with a typed cargo manifest");

var batchHandoff = new Simulation();
batchHandoff.Tracks.AddNode(new TrackNode("batch-yard", 0, 0));
var batchSourceStock = new Inventory();
batchSourceStock.Add(ResourceKind.RawOre, 1);
batchSourceStock.Add(ResourceKind.RefinedAlloy, 2);
batchHandoff.AddFacility(new Facility("batch-source", "batch-yard", FacilityKind.Warehouse, batchSourceStock));
batchHandoff.AddFacility(new Facility("batch-destination", "batch-yard", FacilityKind.Warehouse, new Inventory()));
batchHandoff.AddScenarioVehicle(new Vehicle("batch-carrier", VehicleRole.General, "batch-yard", 10, 5, VehicleTool.CargoHandling));
var batchManifest = new CargoManifest([
    new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, 1),
    new KeyValuePair<ResourceKind, int>(ResourceKind.RefinedAlloy, 2)
]);
var loadedBatch = batchHandoff.LoadCargo("batch-carrier", "batch-source", batchManifest);
Check(loadedBatch.Source == new CargoEndpoint(CargoEndpointKind.Facility, "batch-source")
    && loadedBatch.Destination == new CargoEndpoint(CargoEndpointKind.Vehicle, "batch-carrier")
    && loadedBatch.Manifest.TotalQuantity == 3
    && batchSourceStock[ResourceKind.RawOre] == 0
    && batchHandoff.Vehicles["batch-carrier"].CargoCount == 3,
    "a multi-resource manifest moves atomically from a facility into a carrier and returns a typed handoff receipt");
batchSourceStock.Add(ResourceKind.RawOre, 1);
var batchStockBeforeRejectedTransfer = batchSourceStock[ResourceKind.RawOre];
var batchCargoBeforeRejectedTransfer = batchHandoff.Vehicles["batch-carrier"].CargoCount;
Throws<InvalidOperationException>(() => batchHandoff.LoadCargo("batch-carrier", "batch-source",
    new CargoManifest([
        new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, 1),
        new KeyValuePair<ResourceKind, int>(ResourceKind.BridgeKit, 1)
    ])), "a missing resource rejects the entire multi-resource load before any mutation");
Check(batchSourceStock[ResourceKind.RawOre] == batchStockBeforeRejectedTransfer
    && batchHandoff.Vehicles["batch-carrier"].CargoCount == batchCargoBeforeRejectedTransfer
    && batchHandoff.CargoTransfers.Count == 1,
    "failed multi-resource load preserves every inventory and emits no transfer receipt");
var batchCargoBeforeRejectedUnload = batchHandoff.Vehicles["batch-carrier"].CargoCount;
Throws<InvalidOperationException>(() => batchHandoff.UnloadCargo("batch-carrier", "batch-destination",
    new CargoManifest([
        new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, 1),
        new KeyValuePair<ResourceKind, int>(ResourceKind.BridgeKit, 1)
    ])), "a missing onboard resource rejects the entire multi-resource unload before any mutation");
Check(batchHandoff.Vehicles["batch-carrier"].CargoCount == batchCargoBeforeRejectedUnload
    && batchHandoff.Facilities["batch-destination"].Stock.Items.Count == 0
    && batchHandoff.CargoTransfers.Count == 1,
    "failed multi-resource unload preserves carrier and destination inventories and emits no transfer receipt");
var unloadedBatch = batchHandoff.UnloadCargo("batch-carrier", "batch-destination", batchManifest);
Check(unloadedBatch.Source == new CargoEndpoint(CargoEndpointKind.Vehicle, "batch-carrier")
    && unloadedBatch.Destination == new CargoEndpoint(CargoEndpointKind.Facility, "batch-destination")
    && batchHandoff.Vehicles["batch-carrier"].CargoCount == 0
    && batchHandoff.Facilities["batch-destination"].Stock[ResourceKind.RawOre] == 1
    && batchHandoff.Facilities["batch-destination"].Stock[ResourceKind.RefinedAlloy] == 2
    && batchHandoff.CargoTransfers.Select(item => item.Id).SequenceEqual(["cargo-transfer-000001", "cargo-transfer-000002"]),
    "multi-resource unload preserves quantities and produces deterministic, inspectable handoff receipts");
Throws<ArgumentException>(() => new CargoManifest([]), "empty cargo manifests are rejected");
var mergedManifest = new CargoManifest([
    new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, 1),
    new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, 2)
]);
Check(mergedManifest.TotalQuantity == 3 && mergedManifest.Items[ResourceKind.RawOre] == 3,
    "duplicate manifest resource lines are normalized into one checked quantity");
Throws<ArgumentOutOfRangeException>(() => new CargoManifest([
    new KeyValuePair<ResourceKind, int>(ResourceKind.RawOre, -1)
]), "non-positive manifest quantities are rejected");
Throws<ArgumentOutOfRangeException>(() => new CargoEndpoint((CargoEndpointKind)99, "invalid-kind"),
    "unknown physical endpoint kinds are rejected");
Throws<ArgumentException>(() => new CargoTransferReceipt("", new CargoEndpoint(CargoEndpointKind.Mine, "mine"),
    new CargoEndpoint(CargoEndpointKind.Vehicle, "hauler"), "hauler", mergedManifest),
    "physical transfer receipts require a stable ID");

var blocked = CreateScenario();
Throws<InvalidOperationException>(() => blocked.Move("bridge-01", ["upper-crossing"]), "unbuilt elevated route is closed");
Throws<InvalidOperationException>(() => blocked.Tracks.FindRoute("upper-west", "upper-east"), "route planner excludes closed bridge segments");
Throws<InvalidOperationException>(() => blocked.Move("miner-01", ["mine-dump", "dump-freight", "freight-refinery", "refinery-warehouse"]), "insufficient battery blocks an overlong route");
Throws<InvalidOperationException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, 5), "cargo capacity rejects oversized loads");
Throws<InvalidOperationException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, 1), "facility inventory rejects unavailable cargo");
Throws<InvalidOperationException>(() => blocked.Extract("transfer-01", "mine", ResourceKind.RawOre, 1), "vehicle without a mining drill cannot extract");
Throws<ArgumentOutOfRangeException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, -1), "negative cargo quantity is rejected");
var mineStockBeforeFailedLoad = blocked.Facilities["mine"].Stock[ResourceKind.RawOre];
var cargoBeforeFailedLoad = blocked.Vehicles["miner-01"].CargoCount;
Throws<InvalidOperationException>(() => blocked.Load("miner-01", "mine", ResourceKind.RawOre, 1), "unavailable stock rejects transfer");
Check(blocked.Facilities["mine"].Stock[ResourceKind.RawOre] == mineStockBeforeFailedLoad && blocked.Vehicles["miner-01"].CargoCount == cargoBeforeFailedLoad, "failed load leaves both inventories unchanged");

blocked.Facilities["yard"].Stock.Add(ResourceKind.BridgeKit, 2);
blocked.BuildBridge("upper-crossing", "yard", ResourceKind.BridgeKit, materialCost: 2, workUnits: 1);
Throws<InvalidOperationException>(() => blocked.Move("bridge-01", ["upper-crossing"]), "partially built bridge remains closed");
blocked.Facilities["yard"].Stock.Add(ResourceKind.BridgeKit, 2);
var bridgeStockBeforeOverflow = blocked.Facilities["yard"].Stock[ResourceKind.BridgeKit];
Throws<OverflowException>(() => blocked.BuildBridge("upper-crossing", "yard", ResourceKind.BridgeKit, materialCost: 2, workUnits: int.MaxValue), "bridge progress overflow is rejected before material consumption");
Check(blocked.Facilities["yard"].Stock[ResourceKind.BridgeKit] == bridgeStockBeforeOverflow, "failed bridge work leaves materials untouched");
blocked.BuildBridge("upper-crossing", "yard", ResourceKind.BridgeKit, materialCost: 2, workUnits: 1);
Check(blocked.Tracks.Segments.Single(s => s.Id == "upper-crossing").IsOpen, "bridge opens only after required work");
blocked.Move("bridge-01", ["upper-crossing"]);
Check(blocked.Vehicles["bridge-01"].NodeId == "upper-east", "vehicle can use completed elevated crossing");
Check(blocked.Tracks.FindRoute("upper-west", "upper-east").SequenceEqual(["upper-crossing"]), "route planner can use the completed bridge");

Check(RunScenario().Events.SequenceEqual(RunScenario().Events), "complete scenario replay produces identical event trace");
Check(RunScenario().Facilities["warehouse"].Stock[ResourceKind.RefinedAlloy] == 2, "replay preserves final warehouse state");


var design = new DesignPlan();
Check(design.Revision == 0, "new design plans begin at revision zero");
design.Place(new DesignElement("future-smelter", "planetary.smelter.experimental", 10, 10, 4, 3, ["ore-in", "alloy-out"]));
design.Place(new DesignElement("future-hauler-foundry", "constructor-bot-foundry.tier-9", 12, 11, 5, 4, ["alloy-in", "bots-out"]));
design.Connect(new DesignConnection("alloy-feed", "future-smelter", "alloy-out", "future-hauler-foundry", "alloy-in"));
Check(design.Revision == 3, "successful placements and connection advance the design revision exactly once each");
Check(design.Elements.Count == 2 && design.Connections.Count == 1, "design accepts future archetypes and preserves planned connectivity without requiring buildability");
Check(design.FindFootprintConflicts().SequenceEqual([new DesignFootprintConflict("future-hauler-foundry", "future-smelter")]), "overlapping design footprints are retained and reported as editable planning conflicts");
var restoredDesign = DesignPlan.FromJson(design.ToJson());
Check(restoredDesign.Revision == design.Revision, "design revision survives JSON persistence round-trip");
Check(restoredDesign.Elements.Count == 2 && restoredDesign.Connections.Single().Id == "alloy-feed", "design plans serialize and restore their elements and connectivity");
Check(restoredDesign.Elements.Single(item => item.Id == "future-smelter").ArchetypeId == "planetary.smelter.experimental", "unknown future archetypes survive a persistence round-trip");
var beforeRejectedConnection = design.Revision;
Throws<InvalidOperationException>(() => design.Connect(new DesignConnection("bad-port", "future-smelter", "missing", "future-hauler-foundry", "alloy-in")), "design connectivity must reference declared ports");
Check(design.Revision == beforeRejectedConnection, "rejected design mutations do not advance the revision");
Throws<InvalidOperationException>(() => DesignPlan.FromJson("""{"schema":"constructorbots.design-plan.v2","elements":[],"connections":[]}"""), "unknown design schemas fail closed");

design.Revise(new DesignElement("future-smelter", "planetary.smelter.experimental.revision-2", 11, 10, 4, 3, ["ore-in", "alloy-out"]));
Check(design.Revision == beforeRejectedConnection + 1, "successful design revision advances the plan revision");
Check(design.Elements.Single(item => item.Id == "future-smelter").ArchetypeId.EndsWith("revision-2", StringComparison.Ordinal), "design elements can be revised without requiring construction");
var beforeRejectedRevision = design.Revision;
Throws<InvalidOperationException>(() => design.Revise(new DesignElement("future-smelter", "invalid-revision", 11, 10, 4, 3, ["ore-in"])), "revision cannot silently remove a connected port");
Check(design.Revision == beforeRejectedRevision, "rejected element revisions do not advance the plan revision");
Check(design.Elements.Single(item => item.Id == "future-smelter").ArchetypeId.EndsWith("revision-2", StringComparison.Ordinal), "rejected design revision leaves the prior plan unchanged");
Check(design.Disconnect("alloy-feed") && design.Connections.Count == 0, "planned connections can be selectively removed");
Check(design.Revision == beforeRejectedRevision + 1, "disconnect advances the plan revision");
var beforeMissingDisconnect = design.Revision;
Check(!design.Disconnect("missing-connection") && design.Revision == beforeMissingDisconnect, "disconnecting a missing connection is a no-op without revision change");
design.Connect(new DesignConnection("alloy-feed", "future-smelter", "alloy-out", "future-hauler-foundry", "alloy-in"));
Check(design.Remove("future-hauler-foundry") && design.Elements.Count == 1 && design.Connections.Count == 0, "removing a planned element also removes its dependent connections");



var constructionSimulation = new Simulation();
constructionSimulation.Tracks.AddNode(new TrackNode("factory", 0, 0));
constructionSimulation.Tracks.AddNode(new TrackNode("site", 1, 0));
constructionSimulation.Tracks.Add(new TrackSegment("factory-site", "factory", "site", 1));
constructionSimulation.AddFacility(new Facility("site-stock", "site", FacilityKind.Warehouse, new Inventory()));
constructionSimulation.Design.Place(new DesignElement("planned-foundry", "industry.foundry.future", 5, 5, 4, 3, ["ore-in", "bots-out"]));
var originalDesignRevision = constructionSimulation.Design.Revision;
var construction = new ConstructionSystem(constructionSimulation);
var factoryStock = new Inventory();
factoryStock.Add(ResourceKind.RawOre, 20);
factoryStock.Add(ResourceKind.RefinedAlloy, 40);
construction.RegisterFactory(new ConstructionFactory("constructor-factory", "factory", factoryStock));
var project = construction.CreateProject(
    "foundry-project", "planned-foundry", "site-stock",
    new Dictionary<ConstructionUnitKind, int>
    {
        [ConstructionUnitKind.ConstructionBot] = 1,
        [ConstructionUnitKind.Crane] = 2,
        [ConstructionUnitKind.ConcreteTruck] = 6
    },
    new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 3 },
    workRequired: 4);
Check(project.RequiredUnits[ConstructionUnitKind.Crane] == 2 && project.RequiredUnits[ConstructionUnitKind.ConcreteTruck] == 6, "construction project records its exact site-specific heavy-equipment manifest");
Check(project.DesignPlanRevision == originalDesignRevision && project.DesignSnapshot.ArchetypeId == "industry.foundry.future"
    && project.DesignSnapshot.Ports.SequenceEqual(["ore-in", "bots-out"]), "construction project captures the exact design element and plan revision at creation");
constructionSimulation.Design.Revise(new DesignElement("planned-foundry", "industry.foundry.revised", 8, 9, 6, 5, ["ore-in", "bots-out", "power-in"]));
Check(project.DesignSnapshot.ArchetypeId == "industry.foundry.future" && project.DesignSnapshot.X == 5
    && project.DesignSnapshot.Width == 4 && project.DesignSnapshot.Ports.SequenceEqual(["ore-in", "bots-out"]),
    "later blueprint revisions do not mutate an existing project's captured construction design");
var mutablePorts = new List<string> { "input" };
var defensivePlan = new DesignPlan();
defensivePlan.Place(new DesignElement("defensive", "test.archetype", 0, 0, 1, 1, mutablePorts));
mutablePorts.Add("mutated-after-placement");
Check(defensivePlan.Elements.Single().Ports.SequenceEqual(["input"]),
    "design plan owns an immutable copy of caller-supplied port collections");
construction.Advance("foundry-project", 2);
Check(project.State == ConstructionProjectState.AwaitingApproval && !project.IsApproved && project.WorkCompleted == 0
    && constructionSimulation.Facilities["site-stock"].Stock[ResourceKind.BridgeKit] == 0,
    "unapproved project snapshots cannot reserve equipment, consume materials, or advance work");
construction.ApproveProject("foundry-project");
Check(project.IsApproved && project.ApprovedDesignPlanRevision == project.DesignPlanRevision
    && project.State == ConstructionProjectState.WaitingForEquipment,
    "explicit project approval authorizes only the captured design revision and advances to equipment readiness");
var bot = construction.ManufactureUnit("constructor-factory", "site-bot-01", ConstructionUnitKind.ConstructionBot, 10, 2, new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 });
var cranes = Enumerable.Range(1, 2).Select(i => construction.ManufactureUnit("constructor-factory", $"crane-{i:00}", ConstructionUnitKind.Crane, 10, 2, new Dictionary<ResourceKind, int> { [ResourceKind.RefinedAlloy] = 3 })).ToArray();
var concreteTrucks = Enumerable.Range(1, 6).Select(i => construction.ManufactureUnit("constructor-factory", $"crete-{i:00}", ConstructionUnitKind.ConcreteTruck, 10, 2, new Dictionary<ResourceKind, int> { [ResourceKind.RefinedAlloy] = 2 })).ToArray();
Check(construction.Units.Count == 9 && construction.FactoryById("constructor-factory").Stock[ResourceKind.RawOre] == 18, "construction machinery is manufactured at a factory from explicit inventory rather than spawned for free");
construction.Advance("foundry-project", 2);
Check(construction.Units.Values.All(unit => !constructionSimulation.Vehicles[unit.VehicleId].IsCommissioned)
    && !project.MaterialsCommitted && project.AssignedUnitIds.Count == 0 && project.WorkCompleted == 0,
    "factory output cannot be assigned to a project or consume materials before route commissioning");
ConstructionUnitCommissioningReceipt? firstCommissioningReceipt = null;
foreach (var unit in new[] { bot }.Concat(cranes).Concat(concreteTrucks))
{
    var receipt = construction.BeginUnitCommissioning(unit.VehicleId, ["factory-site"]).Complete();
    construction.CommissionUnit(receipt);
    firstCommissioningReceipt ??= receipt;
}
Check(construction.Units.Values.All(unit => constructionSimulation.Vehicles[unit.VehicleId].IsCommissioned
    && constructionSimulation.Vehicles[unit.VehicleId].NodeId == "site"),
    "each manufactured machine must complete its factory-origin route and consume a unit-bound commissioning receipt before site duty");

var foreignConstructionSimulation = new Simulation();
foreignConstructionSimulation.Tracks.AddNode(new TrackNode("factory", 0, 0));
foreignConstructionSimulation.Tracks.AddNode(new TrackNode("site", 1, 0));
foreignConstructionSimulation.Tracks.Add(new TrackSegment("factory-site", "factory", "site", 1));
var foreignConstruction = new ConstructionSystem(foreignConstructionSimulation);
var foreignFactoryStock = new Inventory();
foreignFactoryStock.Add(ResourceKind.RawOre, 2);
foreignConstruction.RegisterFactory(new ConstructionFactory("constructor-factory", "factory", foreignFactoryStock));
foreignConstruction.ManufactureUnit("constructor-factory", "site-bot-01", ConstructionUnitKind.ConstructionBot,
    10, 2, new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 });
Throws<InvalidOperationException>(() => foreignConstruction.CommissionUnit(firstCommissioningReceipt!),
    "a route receipt from an identically named vehicle and factory in another simulation world cannot commission this world");
Check(!foreignConstructionSimulation.Vehicles["site-bot-01"].IsCommissioned
    && foreignConstructionSimulation.Vehicles["site-bot-01"].NodeId == "factory",
    "cross-world commissioning rejection leaves the foreign vehicle and route state untouched");
Throws<InvalidOperationException>(() => construction.CommissionUnit(firstCommissioningReceipt!),
    "construction commissioning receipts are one-shot and cannot be replayed");
construction.Advance("foundry-project", 2);
Check(project.State == ConstructionProjectState.WaitingForMaterials && project.WorkCompleted == 0 && project.AssignedUnitIds.Count == 0,
    "a fully staffed site still waits for its missing construction materials without reserving the crew");
constructionSimulation.Facilities["site-stock"].Stock.Add(ResourceKind.BridgeKit, 3);
construction.Advance("foundry-project", 2);
Check(project.State == ConstructionProjectState.InProgress && project.WorkCompleted == 2
    && project.AssignedUnitIds.Count == 9 && project.AssignedUnitIds.Distinct(StringComparer.Ordinal).Count() == 9,
    "construction starts only after the full crew manifest and site materials are present, then claims nine distinct machines");

var competingProject = construction.CreateProject("z-competing-project", "planned-foundry", "site-stock",
    new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
    new Dictionary<ResourceKind, int>(), workRequired: 1);
construction.ApproveProject("z-competing-project");
construction.Advance("z-competing-project", 1);
Check(competingProject.State == ConstructionProjectState.WaitingForEquipment && competingProject.AssignedUnitIds.Count == 0,
    "a second project cannot double-book cranes already assigned to an unfinished project");

var fleetContention = new
{
    reservedProjectId = project.Id,
    reservedUnitIds = project.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
    waitingProjectId = competingProject.Id,
    waitingProjectState = competingProject.State.ToString(),
    waitingAssignedUnitIds = competingProject.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal).ToArray()
};
var reservedCraneId = project.AssignedUnitIds.First(id => construction.Units[id].Kind == ConstructionUnitKind.Crane);
constructionSimulation.Move(reservedCraneId, ["factory-site"]);
construction.Advance("foundry-project", 1);
Check(project.State == ConstructionProjectState.WaitingForEquipment && project.WorkCompleted == 2,
    "an assigned machine leaving the site stalls its project without losing progress");
constructionSimulation.Move(reservedCraneId, ["factory-site"]);
construction.Advance("foundry-project", 2);
Check(project.State == ConstructionProjectState.WorkComplete && project.WorkCompleted == 4,
    "construction resumes and completes after the assigned machine returns");
var operationalMine = construction.RealizeFacility("foundry-project", "operational-mine", FacilityKind.Mine);
Check(operationalMine.Kind == FacilityKind.Mine && operationalMine.NodeId == "site"
    && constructionSimulation.Facilities.ContainsKey("operational-mine"),
    "completed construction explicitly realizes an operational facility at its constructed site");
Check(ReferenceEquals(operationalMine, construction.RealizeFacility("foundry-project", "operational-mine", FacilityKind.Mine)),
    "replaying the same realization request returns the existing facility without duplicating it");
Throws<InvalidOperationException>(() => construction.RealizeFacility("foundry-project", "different-output", FacilityKind.Mine),
    "a completed project cannot be realized twice under conflicting output identities");
construction.Advance("z-competing-project", 1);
Check(competingProject.State == ConstructionProjectState.WorkComplete && competingProject.AssignedUnitIds.Count == 1,
    "completed projects release their crew for the next waiting construction project");
Check(constructionSimulation.Design.Elements.Any(item => item.Id == "planned-foundry"), "construction work does not erase the independent design plan");


var mineRoadSimulation = new Simulation();
mineRoadSimulation.Tracks.AddNode(new TrackNode("mine-road-head", 0, 0));
mineRoadSimulation.Tracks.AddNode(new TrackNode("transfer-point", 4, 0));
var transferStock = new Inventory();
mineRoadSimulation.AddFacility(new Facility("mine-transfer", "transfer-point", FacilityKind.ResourceDump, transferStock));
mineRoadSimulation.AddFacility(new Facility("road-upgrade-stock", "transfer-point", FacilityKind.Warehouse, new Inventory()));
mineRoadSimulation.Facilities["road-upgrade-stock"].Stock.Add(ResourceKind.BridgeKit, 6);
mineRoadSimulation.AddScenarioVehicle(new Vehicle("mine-hauler", VehicleRole.Miner, "mine-road-head", 20, 40,
    VehicleTool.MiningDrill | VehicleTool.CargoHandling));
mineRoadSimulation.AddScenarioVehicle(new Vehicle("mine-hauler-secondary", VehicleRole.Miner, "mine-road-head", 20, 40,
    VehicleTool.MiningDrill | VehicleTool.CargoHandling));
var mineRoads = new MineRoadSystem(mineRoadSimulation,
    new RoadClassSpecification(RoadSurface.Dirt, maximumGrossWeight: 12, maximumPayloadWeight: 8, travelTicksOneWay: 4),
    new RoadClassSpecification(RoadSurface.Pavement, maximumGrossWeight: 48, maximumPayloadWeight: 36, travelTicksOneWay: 2));
var ironMine = mineRoads.RegisterMine("iron-mine", "mine-road-head", ResourceKind.RawOre, stock: 100, extractionPerCycle: 30);
var dirtLane = mineRoads.ConnectDirtRoad("mine-access", "iron-mine", "mine-transfer", receiverThroughputPerCycle: 50);
Check(mineRoads.GetMineLevel("iron-mine") == 0 && dirtLane.Surface == RoadSurface.Dirt && dirtLane.UpgradeWorkCompleted == 0
    && mineRoadSimulation.Tracks.Segments.Count == 0
    && mineRoadSimulation.Events.Any(item => item.Contains("construction-cost=0:work=0", StringComparison.Ordinal)),
    "a mine connects to its explicit transfer point over a zero-cost dirt road without track construction");
mineRoads.RegisterVehicleProfile("mine-hauler", new RoadVehicleProfile(emptyWeight: 4, weightPerCargoUnit: 1));
mineRoads.RegisterVehicleProfile("mine-hauler-secondary", new RoadVehicleProfile(emptyWeight: 4, weightPerCargoUnit: 1));
mineRoads.AssignScenarioVehicle("mine-access", "mine-hauler");
var secondMineLane = mineRoads.ConnectDirtRoad("mine-access-secondary", "iron-mine", "mine-transfer", receiverThroughputPerCycle: 50);
Throws<InvalidOperationException>(() => mineRoads.AssignScenarioVehicle("mine-access", "mine-hauler"),
    "a mine service lane cannot accept a second assignment while occupied");
Throws<InvalidOperationException>(() => mineRoads.AssignScenarioVehicle(secondMineLane.Id, "mine-hauler"),
    "a vehicle cannot be assigned to multiple mine-road lanes at the same time");
var dirtTrip = mineRoads.BeginDeliveryCycle("mine-access");
Check(dirtTrip.Stage == MineDeliveryStage.Outbound && dirtTrip.RemainingTicks == 4
    && mineRoadSimulation.Vehicles["mine-hauler"].NodeId == "mine-road-head"
    && mineRoadSimulation.Vehicles["mine-hauler"].CargoCount == 8
    && ironMine.Stock == 92 && transferStock[ResourceKind.RawOre] == 0,
    "mine extraction begins a real outbound trip with cargo onboard and no premature receiver credit");
Throws<InvalidOperationException>(() => mineRoads.BeginDeliveryCycle("mine-access"),
    "a service lane cannot start a second trip while its first trip is active");
mineRoads.AdvanceLane("mine-access", 3);
Check(dirtTrip.Stage == MineDeliveryStage.Outbound && dirtTrip.RemainingTicks == 1
    && mineRoadSimulation.Vehicles["mine-hauler"].NodeId == "mine-road-head",
    "outbound travel advances by discrete ticks before the vehicle reaches the transfer point");
mineRoads.AdvanceLane("mine-access", 1);
Check(dirtTrip.Stage == MineDeliveryStage.Returning && dirtTrip.RemainingTicks == 4
    && mineRoadSimulation.Vehicles["mine-hauler"].NodeId == "transfer-point"
    && mineRoadSimulation.Vehicles["mine-hauler"].CargoCount == 0
    && transferStock[ResourceKind.RawOre] == 8,
    "arrival unloads at the named transfer point and begins a distinct return leg");
mineRoads.AdvanceLane("mine-access", 3);
Check(dirtTrip.Stage == MineDeliveryStage.Returning && dirtTrip.RemainingTicks == 1
    && mineRoadSimulation.Vehicles["mine-hauler"].NodeId == "transfer-point",
    "return travel also advances through discrete ticks");
mineRoads.AdvanceLane("mine-access", 1);
var dirtDelivery = new MineDeliveryResult(dirtTrip.LaneId, dirtTrip.VehicleId, dirtTrip.Delivered,
    dirtTrip.TravelTicks, dirtTrip.RemainingMineStock, dirtTrip.TransferPointId);
Check(dirtTrip.Stage == MineDeliveryStage.Completed && dirtLane.ActiveTrip is null
    && mineRoadSimulation.Vehicles["mine-hauler"].NodeId == "mine-road-head"
    && dirtDelivery.Delivered == 8 && dirtDelivery.TravelTicks == 8,
    "the service lane completes the return leg and becomes available for its next cycle");
mineRoads.ReleaseVehicle("mine-access");
mineRoads.BeginPavementUpgrade("mine-access", "road-upgrade-stock", ResourceKind.BridgeKit, materialCost: 3, workRequired: 2);
Check(dirtLane.IsUpgrading && dirtLane.Surface == RoadSurface.Dirt
    && mineRoadSimulation.Facilities["road-upgrade-stock"].Stock[ResourceKind.BridgeKit] == 3,
    "pavement upgrade reserves its explicit materials and remains unavailable until work completes");
Throws<InvalidOperationException>(() => mineRoads.AssignScenarioVehicle("mine-access", "mine-hauler"),
    "vehicles cannot be assigned while a road is under upgrade");
mineRoads.AdvancePavementUpgrade("mine-access", 1);
Check(dirtLane.IsUpgrading && dirtLane.UpgradeWorkCompleted == 1,
    "pavement upgrade retains partial work without prematurely changing road class");
mineRoads.AdvancePavementUpgrade("mine-access", 1);
Check(dirtLane.Surface == RoadSurface.Pavement && !dirtLane.IsUpgrading
    && dirtLane.MaximumGrossWeight > 12 && dirtLane.TravelTicksOneWay == 2,
    "completed pavement increases supported gross weight and traversal speed");
Check(mineRoads.GetMineLevel("iron-mine") == 0 && mineRoads.GetQualifyingLaneIds("iron-mine").Count == 0,
    "a completed paved lane without an assigned eligible hauler is not yet operational and contributes no mine level");
mineRoads.AssignScenarioVehicle("mine-access", "mine-hauler");
Check(mineRoads.GetMineLevel("iron-mine") == 1
    && mineRoads.GetQualifyingLaneIds("iron-mine").SequenceEqual(["mine-access"]),
    "mine level one is derived only after its first completed paved lane receives an eligible hauler");
mineRoads.BeginPavementUpgrade(secondMineLane.Id, "road-upgrade-stock", ResourceKind.BridgeKit, materialCost: 3, workRequired: 2);
mineRoads.AdvancePavementUpgrade(secondMineLane.Id, 2);
Check(mineRoads.GetMineLevel("iron-mine") == 1,
    "a second paved lane does not increase mine level until it has its own assigned vehicle");
mineRoads.AssignScenarioVehicle(secondMineLane.Id, "mine-hauler-secondary");
Check(mineRoads.GetMineLevel("iron-mine") == 2
    && mineRoads.GetQualifyingLaneIds("iron-mine").SequenceEqual(["mine-access", "mine-access-secondary"]),
    "a mine reaches level two only after two independent paved lanes are operational with distinct haulers");
var pavedDelivery = mineRoads.DeliverCycle("mine-access");
Check(pavedDelivery.Delivered == 30 && pavedDelivery.TravelTicks == 4
    && pavedDelivery.RemainingMineStock == 62
    && transferStock[ResourceKind.RawOre] == 38,
    "paved road delivers a larger rate-limited load in half the round-trip time");
var secondPavedDelivery = mineRoads.DeliverCycle("mine-access");
var thirdPavedDelivery = mineRoads.DeliverCycle("mine-access");
var finalPavedDelivery = mineRoads.DeliverCycle("mine-access");
Check(secondPavedDelivery.Delivered == 30 && thirdPavedDelivery.Delivered == 30 && finalPavedDelivery.Delivered == 2
    && ironMine.Stock == 0 && transferStock[ResourceKind.RawOre] == 100,
    "finite mine stock is depleted exactly and the final delivery is clamped to remaining material");
Check(mineRoadSimulation.CargoTransfers.Count == 10
    && mineRoadSimulation.CargoTransfers.Where((_, index) => index % 2 == 0)
        .All(item => item.Source.Kind == CargoEndpointKind.Mine && item.Destination.Kind == CargoEndpointKind.Vehicle)
    && mineRoadSimulation.CargoTransfers.Where((_, index) => index % 2 == 1)
        .All(item => item.Source.Kind == CargoEndpointKind.Vehicle && item.Destination.Kind == CargoEndpointKind.Facility),
    "each road delivery records distinct mine-to-carrier extraction and carrier-to-receiver physical handoffs");


var overweightProbe = CreateMineRoadProbe("overweight-hauler", cargoCapacity: 20, receiverThroughput: 20, extractionRate: 10, emptyWeight: 13);
Throws<InvalidOperationException>(() => overweightProbe.Roads.DeliverCycle("probe-lane"),
    "a vehicle whose empty mass exceeds the dirt-road gross limit is rejected");
Check(overweightProbe.Mine.Stock == 20 && overweightProbe.Receiver.Stock[ResourceKind.RawOre] == 0
    && overweightProbe.Vehicle.NodeId == "probe-mine",
    "rejected overweight transport leaves mine, receiver, and vehicle state unchanged");
var cargoLimitedProbe = CreateMineRoadProbe("small-hauler", cargoCapacity: 3, receiverThroughput: 20, extractionRate: 10, emptyWeight: 4);
var cargoLimitedDelivery = cargoLimitedProbe.Roads.DeliverCycle("probe-lane");
Check(cargoLimitedDelivery.Delivered == 3 && cargoLimitedProbe.Mine.Stock == 17,
    "vehicle cargo capacity independently limits delivered mine output");
var receiverLimitedProbe = CreateMineRoadProbe("receiver-limited-hauler", cargoCapacity: 20, receiverThroughput: 2, extractionRate: 10, emptyWeight: 4);
var receiverLimitedDelivery = receiverLimitedProbe.Roads.DeliverCycle("probe-lane");
Check(receiverLimitedDelivery.Delivered == 2 && receiverLimitedProbe.Receiver.Stock[ResourceKind.RawOre] == 2,
    "transfer-point throughput independently limits delivered mine output");
var overflowProbe = CreateMineRoadProbe("overflow-hauler", cargoCapacity: 20, receiverThroughput: 20, extractionRate: 10, emptyWeight: 4);
overflowProbe.Receiver.Stock.Add(ResourceKind.RawOre, int.MaxValue);
Throws<OverflowException>(() => overflowProbe.Roads.DeliverCycle("probe-lane"),
    "receiver inventory overflow rejects delivery before extraction");
Check(overflowProbe.Mine.Stock == 20 && overflowProbe.Vehicle.CargoCount == 0
    && overflowProbe.Vehicle.NodeId == "probe-mine",
    "failed receiver credit leaves mine stock, vehicle cargo, and position unchanged");


var inFlightOverflowProbe = CreateMineRoadProbe("in-flight-hauler", cargoCapacity: 20, receiverThroughput: 20, extractionRate: 10, emptyWeight: 4);
var inFlightTrip = inFlightOverflowProbe.Roads.BeginDeliveryCycle("probe-lane");
inFlightOverflowProbe.Roads.AdvanceLane("probe-lane", inFlightTrip.TravelTicksOneWay - 1);
inFlightOverflowProbe.Receiver.Stock.Add(ResourceKind.RawOre, int.MaxValue);
Throws<OverflowException>(() => inFlightOverflowProbe.Roads.AdvanceLane("probe-lane", 1),
    "receiver overflow at the end of outbound travel blocks the unload transition");
Check(inFlightTrip.Stage == MineDeliveryStage.Outbound && inFlightTrip.RemainingTicks == 1
    && inFlightOverflowProbe.Vehicle.NodeId == "probe-mine"
    && inFlightOverflowProbe.Vehicle.Cargo[ResourceKind.RawOre] == 8
    && inFlightOverflowProbe.Mine.Stock == 12,
    "failed in-flight unload preserves the trip, onboard cargo, mine accounting, and vehicle position");
inFlightOverflowProbe.Receiver.Stock.Remove(ResourceKind.RawOre, int.MaxValue);
inFlightOverflowProbe.Roads.AdvanceLane("probe-lane", 1);
inFlightOverflowProbe.Roads.AdvanceLane("probe-lane", inFlightTrip.TravelTicksOneWay);
Check(inFlightTrip.Stage == MineDeliveryStage.Completed
    && inFlightOverflowProbe.Vehicle.NodeId == "probe-mine"
    && inFlightOverflowProbe.Receiver.Stock[ResourceKind.RawOre] == 8,
    "a blocked delivery resumes and completes exactly once when receiver capacity is restored");


var constructionCurrency = new SimulatedCurrency(
    new SimulatedCurrencyId(Guid.Parse("30000000-0000-0000-0000-000000000001")),
    "Construction Credit", "CC", 2);
var constructionTreasury = new ConstructionTreasury(
    constructionCurrency,
    Guid.Parse("30000000-0000-0000-0000-000000000002"),
    new EconomyEntityId(Guid.Parse("30000000-0000-0000-0000-000000000003")));
var physicalProbe = CreateScenario();
var warehouseBeforeFinancialSettlement = physicalProbe.Facilities["warehouse"].Stock[ResourceKind.RefinedAlloy];
var capitalProject = new CapitalProject(
    new CapitalProjectId(Guid.Parse("30000000-0000-0000-0000-000000000005")),
    new EconomyEntityId(Guid.Parse("30000000-0000-0000-0000-000000000004")),
    "North Ridge Foundry", "Fund the first foundry construction package.", DateTimeOffset.UnixEpoch);
var projectBudget = ProjectBudgetBaseline.Propose(
    capitalProject.Id,
    1,
    [new ProjectBudgetLine(
        new ProjectCostLineId(Guid.Parse("30000000-0000-0000-0000-000000000006")),
        "Foundry package", ProjectCostCategory.Equipment,
        new SimulatedAmount(200m, constructionCurrency.Id),
        "Fixture-defined project funding ceiling.")])
    .Approve(DateTimeOffset.UnixEpoch, Guid.Parse("30000000-0000-0000-0000-000000000007"));
var projectAccount = constructionTreasury.RegisterProject(
    capitalProject, projectBudget, Guid.Parse("30000000-0000-0000-0000-000000000008"));
Check(projectAccount.Currency.Id == constructionCurrency.Id,
    "construction project accounts use the scenario's exact Economy currency identity");
var supplierAccount = constructionTreasury.RegisterPayee(
    Guid.Parse("30000000-0000-0000-0000-000000000009"),
    new EconomyEntityId(Guid.Parse("30000000-0000-0000-0000-000000000010")));
var capitalReceipt = constructionTreasury.Capitalize(
    Guid.Parse("30000000-0000-0000-0000-000000000011"),
    new SimulatedAmount(500m, constructionCurrency.Id), DateTimeOffset.UnixEpoch);
Check(capitalReceipt.Kind == SimulationLedgerOperationKind.Issuance
    && constructionTreasury.TreasuryBalance == 500m,
    "ConstructionBots records finite starting capital through Economy's simulated ledger");
var fundingOperation = Guid.Parse("30000000-0000-0000-0000-000000000012");
var fundingReceipt = constructionTreasury.FundProject(
    fundingOperation, capitalProject.Id,
    new SimulatedAmount(200m, constructionCurrency.Id), DateTimeOffset.UnixEpoch);
var fundingReplay = constructionTreasury.FundProject(
    fundingOperation, capitalProject.Id,
    new SimulatedAmount(200m, constructionCurrency.Id), DateTimeOffset.UnixEpoch.AddMinutes(1));
Check(!fundingReceipt.IsReplay && fundingReplay.IsReplay
    && constructionTreasury.TreasuryBalance == 300m
    && constructionTreasury.ProjectBalance(capitalProject.Id) == 200m,
    "project funding is journaled once and exact retries replay the original Economy receipt");
Throws<InvalidOperationException>(() => constructionTreasury.FundProject(
    fundingOperation, capitalProject.Id,
    new SimulatedAmount(199m, constructionCurrency.Id), DateTimeOffset.UnixEpoch),
    "conflicting reuse of a financial operation ID is rejected by Economy");
Throws<InvalidOperationException>(() => constructionTreasury.FundProject(
    Guid.Parse("30000000-0000-0000-0000-000000000014"), capitalProject.Id,
    new SimulatedAmount(1m, constructionCurrency.Id), DateTimeOffset.UnixEpoch),
    "project funding cannot exceed its approved ConstructionBots budget ceiling");
var paymentOperation = Guid.Parse("30000000-0000-0000-0000-000000000013");
var paymentReceipt = constructionTreasury.PaySupplier(
    paymentOperation, capitalProject.Id, supplierAccount.Id,
    new SimulatedAmount(75m, constructionCurrency.Id), DateTimeOffset.UnixEpoch);
var paymentReplay = constructionTreasury.PaySupplier(
    paymentOperation, capitalProject.Id, supplierAccount.Id,
    new SimulatedAmount(75m, constructionCurrency.Id), DateTimeOffset.UnixEpoch.AddMinutes(1));
Check(paymentReceipt.Kind == SimulationLedgerOperationKind.Transfer
    && !paymentReceipt.IsReplay && paymentReplay.IsReplay
    && constructionTreasury.ProjectBalance(capitalProject.Id) == 125m
    && constructionTreasury.AccountBalance(supplierAccount.Id) == 75m,
    "supplier settlement is journaled once and exact retries replay the original Economy receipt");
Throws<InvalidOperationException>(() => constructionTreasury.PaySupplier(
    paymentOperation, capitalProject.Id, supplierAccount.Id,
    new SimulatedAmount(74m, constructionCurrency.Id), DateTimeOffset.UnixEpoch),
    "conflicting reuse of a supplier-settlement operation ID is rejected by Economy");
Throws<InvalidOperationException>(() => constructionTreasury.PaySupplier(
    Guid.Parse("30000000-0000-0000-0000-000000000015"), capitalProject.Id, supplierAccount.Id,
    new SimulatedAmount(126m, constructionCurrency.Id), DateTimeOffset.UnixEpoch),
    "supplier settlement cannot spend beyond the project's available balance");
Check(constructionTreasury.ProjectBalance(capitalProject.Id) == 125m
    && constructionTreasury.AccountBalance(supplierAccount.Id) == 75m
    && constructionTreasury.TreasuryBalance == 300m,
    "failed financial operations preserve all account balances");
var mismatchedCurrency = new SimulatedCurrency(
    new SimulatedCurrencyId(Guid.Parse("30000000-0000-0000-0000-000000000016")),
    "Foreign Fixture Credit", "FFC", 2);
Throws<InvalidOperationException>(() => constructionTreasury.PaySupplier(
    Guid.Parse("30000000-0000-0000-0000-000000000017"), capitalProject.Id, supplierAccount.Id,
    new SimulatedAmount(1m, mismatchedCurrency.Id), DateTimeOffset.UnixEpoch),
    "the Economy ledger rejects a currency mismatch at the financial boundary");
Check(warehouseBeforeFinancialSettlement == physicalProbe.Facilities["warehouse"].Stock[ResourceKind.RefinedAlloy],
    "financial funding and supplier settlement do not mint or teleport physical inventory");


var ancientMapSimulation = new Simulation();
ancientMapSimulation.Tracks.AddNode(new TrackNode("ancient-site", 0, 0));
var ancientSiteStock = new Inventory();
ancientSiteStock.Add(ResourceKind.RawOre, 2);
ancientMapSimulation.AddFacility(new Facility("ancient-restoration-yard", "ancient-site", FacilityKind.Warehouse, ancientSiteStock));
var ancientRegistry = new AncientConstructorRegistry(ancientMapSimulation, "map:ashen-basin");
var ancient = ancientRegistry.Register(new AncientConstructorDefinition(
    "ancient-crawler-01", "map:ashen-basin", "faction:unresolved", "lineage:basalt-crawlers",
    "ancient-restoration-yard", "ancient-site", "capability:basalt-survey-array",
    new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 4 }, WorkRequired: 3));
Check(ancient.State == AncientConstructorState.Dormant && ancientRegistry.Constructors.Count == 1,
    "ancient constructors register as dormant, map-owned entities with explicit faction, lineage, site, and restoration contract");
Check(ancientRegistry.Discover("ancient-crawler-01")
    && !ancientRegistry.Discover("ancient-crawler-01")
    && ancient.State == AncientConstructorState.Discovered,
    "ancient discovery is map-local and idempotent");
Throws<InvalidOperationException>(() => new AncientConstructorRegistry(ancientMapSimulation, "map:other-world")
    .Register(new AncientConstructorDefinition(
        "foreign-ancient", "map:ashen-basin", "faction:unresolved", "lineage:basalt-crawlers",
        "ancient-restoration-yard", "ancient-site", "capability:foreign",
        new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 }, WorkRequired: 1)),
    "a map-specific ancient constructor cannot be registered in another map's registry");
var ancientStockBeforeRejectedRestore = ancientSiteStock[ResourceKind.RawOre];
Throws<InvalidOperationException>(() => ancientRegistry.AdvanceRestoration("ancient-crawler-01", 1),
    "restoration fails closed when the map-local site lacks its full material manifest");
Check(ancientSiteStock[ResourceKind.RawOre] == ancientStockBeforeRejectedRestore
    && ancient.WorkCompleted == 0 && !ancient.MaterialsCommitted
    && ancient.State == AncientConstructorState.Discovered,
    "failed ancient restoration preserves all materials, work, and discovery state");
ancientSiteStock.Add(ResourceKind.RawOre, 2);
Check(ancientRegistry.AdvanceRestoration("ancient-crawler-01", 1) == string.Empty
    && ancient.WorkCompleted == 1 && ancient.MaterialsCommitted
    && ancientSiteStock[ResourceKind.RawOre] == 0
    && ancient.State == AncientConstructorState.Restoring,
    "restoration commits its explicit material manifest once and retains partial work");
Check(ancientRegistry.AdvanceRestoration("ancient-crawler-01", 2) == "capability:basalt-survey-array"
    && ancient.WorkCompleted == 3 && ancient.State == AncientConstructorState.Restored,
    "ancient constructor restoration completes deterministically and exposes its declared capability identifier");
Check(ancientMapSimulation.Events.Count(item => item.StartsWith("ancient.restored:", StringComparison.Ordinal)) == 1
    && ancientSiteStock[ResourceKind.RawOre] == 0,
    "restoration records one completion event and cannot duplicate its material consumption");
Throws<InvalidOperationException>(() => ancientRegistry.AdvanceRestoration("ancient-crawler-01", 1),
    "a restored ancient constructor cannot be restored a second time");

CorridorDesignAssertions.Run();
RoadCorridorBuildPlanAssertions.Run();
LogisticsDestinationAssertions.Run();
MineRoadDestinationAssertions.Run();
MineRoadSchedulerAssertions.Run();
PalletWarehouseUpgradeAssertions.Run();
LayoutReconfigurationAssertions.Run();
MineRoadReconfigurationAssertions.Run();
OperationalRelocationAssertions.Run();

WorldMapCatalogAssertions.Run();
ConstructorBots.Simulation.Tests.CrossingStrategyDecisionAssertions.Run();

Console.WriteLine("PASS: deterministic logistics/construction/ancient-restoration and world-map assertions plus Economy-backed finite capital, project funding, supplier settlement, idempotency, budget limits, currency safety, and financial/physical separation.");

ResourceDeliveryOrderAssertions.Run();
ConstructionDeliveryOrderAssertions.Run();
FabricationYardSessionAssertions.Run();
PlayerGarageSessionAssertions.Run();
PlayerMineDutySessionAssertions.Run();
VehicleManufacturingAssertions.Run();
LiftBridgeExperienceAssertions.Run();
CorridorRoutePlanPresentationAssertions.Run();
FirstPersonNavigationAssertions.Run();
FirstPersonPhysicsAssertions.Run();
ConstructionBotWorkAgentAssertions.Run();

if (args.Length > 0)
{
    if (args.Length != 2 || args[0] != "--report")
        throw new ArgumentException("Usage: --report <output-path>");

    var corridorWorld = new WorldSnapshotReference(
        "world:execution-yard-fixture", "region:western-approach", "snapshot:survey-fixture-001",
        "constructorbots-grid-local", "gameplay-unit", "local-zero", positiveVerticalAxis: 1, revision: 12);
    var corridor = new CorridorAlignment(
        "corridor:mine-to-freight-yard", CorridorMode.Road, "mine-road-port", "freight-yard-port",
        corridorWorld,
        [
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(2, 1, 0),
            new CorridorWaypoint(4, 2, 0),
            new CorridorWaypoint(6, 2, 1)
        ]);

    var layoutReconfiguration = LayoutReconfigurationAssertions.CreateProjection();
    var mineRoadReconfiguration = MineRoadReconfigurationAssertions.CreateProjection();
    var operationalRelocation = OperationalRelocationAssertions.CreateProjection();
    var corridorVisualFixture = CorridorVisualFixtureAssertions.CreateProjection();
    var roadCorridorBuildPlan = RoadCorridorBuildPlanAssertions.CreateProjection();


    var report = new
    {
        schema = "constructorbots.scenario-report.v1",
        scenarioId = "mine-to-warehouse",
        atGradeTraffic = CreateAtGradeTrafficProjection(),
        liftBridgeOperations = ConstructorBots.Simulation.Tests.LiftBridgeOperationsAssertions.CreateProjection(),
        crossingStrategy = ConstructorBots.Simulation.Tests.CrossingStrategyDecisionAssertions.CreateProjection(),
        corridorVisualFixture,
        roadCorridorBuildPlan,
        vehicleMobility = ConstructorBots.Simulation.Tests.VehicleMobilityAssertions.CreateProjection(),
        resourceAcquisition = ResourceAcquisitionAssertions.CreateProjection(),
        worldResourceAcquisition = ResourceAcquisitionAssertions.CreateWorldProjection(),
        craneHandling = ResourceAcquisitionAssertions.CreateCraneProjection(),
        storageTraversalProgression = ResourceAcquisitionAssertions.CreateStorageTraversalProgressionProjection(),
        resourceSourceTripPlanning = ResourceAcquisitionAssertions.CreateTripPlanningProjection(),
        resourceDeliveryPlanning = ResourceDeliveryPlanningAssertions.CreateProjection(),
        facilityProductionPorts = ConstructorBots.Simulation.Tests.FacilityProductionPortAssertions.CreateProjection(),
        recipeProcessing = new
        {
            schema = "constructorbots.recipe-processing-projection.v1",
            fixture = "atomic-multi-resource-refinery-batch",
            batches = 1,
            inputs = industrialRecipe.Inputs.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            primaryOutputs = industrialRecipe.Outputs.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            byproducts = industrialRecipe.Byproducts.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            resultingInventory = recipeStock.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            insufficientInputFailurePreservedInventory =
                insufficientRecipeStock[ResourceKind.RawOre] == 2
                && insufficientRecipeStock[ResourceKind.BridgeKit] == 0
                && insufficientRecipeStock[ResourceKind.RefinedAlloy] == 0,
            outputCapacityFailurePreservedInventory =
                boundedRecipeStock[ResourceKind.RawOre] == 2
                && boundedRecipeStock[ResourceKind.BridgeKit] == 1
                && boundedRecipeStock[ResourceKind.RefinedAlloy] == 0
        },
        resourceDeliveryOrder = ResourceDeliveryOrderAssertions.Projection,
        resourceDeliveryOrderJunction = ResourceDeliveryOrderAssertions.JunctionProjection,
        constructionDeliveryOrder = ConstructionDeliveryOrderAssertions.Projection,
        fabricationYardExpansion = FabricationYardSessionAssertions.Projection,
        worldMaps = WorldMapCatalogAssertions.CreateProjection(),
        layoutReconfiguration,
        mineRoadReconfiguration,
        operationalRelocation,
        corridor = new
        {
            schema = "constructorbots.corridor-design-projection.v1",
            fixture = "deterministic-corridor-design-test",
            id = corridor.Id,
            mode = corridor.Mode.ToString(),
            revision = corridor.Revision,
            startPortId = corridor.StartPortId,
            endPortId = corridor.EndPortId,
            world = new
            {
                worldId = corridor.World.WorldId,
                regionId = corridor.World.RegionId,
                snapshotId = corridor.World.SnapshotId,
                coordinateFrameId = corridor.World.CoordinateFrameId,
                lengthUnitId = corridor.World.LengthUnitId,
                elevationDatumId = corridor.World.ElevationDatumId,
                positiveVerticalAxis = corridor.World.PositiveVerticalAxis,
                revision = corridor.World.Revision
            },
            waypoints = corridor.Waypoints.Select(point => new { x = point.X, y = point.Y, z = point.Z }),
            segments = corridor.Segments.Select(segment => new
            {
                id = segment.Id,
                corridorId = segment.CorridorId,
                corridorRevision = segment.CorridorRevision,
                ordinal = segment.Ordinal,
                startWaypointIndex = segment.StartWaypointIndex,
                endWaypointIndex = segment.EndWaypointIndex,
                start = new { x = segment.Start.X, y = segment.Start.Y, z = segment.Start.Z },
                end = new { x = segment.End.X, y = segment.End.Y, z = segment.End.Z }
            }),
            segmentSemantics = "Adjacent waypoint spans in design coordinates only; no physical length, grade, or terrain evaluation.",
            evaluation = "NotEvaluated",
            constructionState = "DesignIntentOnly"
        },
        status = "completed",
        sourceSha = Environment.GetEnvironmentVariable("SOURCE_SHA"),
        nodes = simulation.Tracks.Nodes.OrderBy(item => item.Id).Select(item => new { id = item.Id, x = item.X, y = item.Y, layer = item.Layer }),
        plannedRoute = simulation.Tracks.FindRoute("mine", "warehouse"),
        cargoTransfers = simulation.CargoTransfers.Select(item => new
        {
            id = item.Id,
            source = new { kind = item.Source.Kind.ToString(), id = item.Source.Id },
            destination = new { kind = item.Destination.Kind.ToString(), id = item.Destination.Id },
            carrierId = item.CarrierId,
            totalQuantity = item.Manifest.TotalQuantity,
            manifest = item.Manifest.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
        }),
        designPlan = new
        {
            schema = DesignPlan.CurrentSchema,
            revision = simulation.Design.Revision,
            elements = simulation.Design.Elements.OrderBy(item => item.Id).Select(item => new { id = item.Id, archetypeId = item.ArchetypeId, x = item.X, y = item.Y, width = item.Width, height = item.Height, ports = item.Ports }),
            connections = simulation.Design.Connections.OrderBy(item => item.Id).Select(item => new { id = item.Id, fromElementId = item.FromElementId, fromPortId = item.FromPortId, toElementId = item.ToElementId, toPortId = item.ToPortId }),
            footprintConflicts = simulation.Design.FindFootprintConflicts().Select(item => new { firstElementId = item.FirstElementId, secondElementId = item.SecondElementId })
        },
        financial = new
        {
            classification = "fictional-currency-process-local-ledger",
            currency = new { id = constructionCurrency.Id.Value, name = constructionCurrency.Name, symbol = constructionCurrency.Symbol },
            initialCapital = 500m,
            treasury = new { accountId = constructionTreasury.TreasuryAccount.Id, balance = constructionTreasury.TreasuryBalance },
            project = new
            {
                id = capitalProject.Id.Value,
                name = capitalProject.Name,
                approvedBudget = projectBudget.Total,
                allocated = constructionTreasury.GetEntries(projectAccount.Id)
                    .Where(entry => entry.Kind == SimulationLedgerOperationKind.Transfer && entry.Delta > 0m)
                    .Sum(entry => entry.Delta),
                balance = constructionTreasury.ProjectBalance(capitalProject.Id),
                supplierPaid = constructionTreasury.AccountBalance(supplierAccount.Id)
            },
            operationReceipts = new[]
            {
                new { operationId = capitalReceipt.OperationId, kind = capitalReceipt.Kind.ToString(), amount = capitalReceipt.Amount.Value, replay = capitalReceipt.IsReplay },
                new { operationId = fundingReceipt.OperationId, kind = fundingReceipt.Kind.ToString(), amount = fundingReceipt.Amount.Value, replay = fundingReceipt.IsReplay },
                new { operationId = fundingReplay.OperationId, kind = fundingReplay.Kind.ToString(), amount = fundingReplay.Amount.Value, replay = fundingReplay.IsReplay },
                new { operationId = paymentReceipt.OperationId, kind = paymentReceipt.Kind.ToString(), amount = paymentReceipt.Amount.Value, replay = paymentReceipt.IsReplay },
                new { operationId = paymentReplay.OperationId, kind = paymentReplay.Kind.ToString(), amount = paymentReplay.Amount.Value, replay = paymentReplay.IsReplay }
            },
            ledgerEntryCount = constructionTreasury.GetEntries(constructionTreasury.TreasuryAccount.Id).Count
                + constructionTreasury.GetEntries(projectAccount.Id).Count
                + constructionTreasury.GetEntries(supplierAccount.Id).Count
        },
        construction = new
        {
            factories = construction.Factories.Values.OrderBy(item => item.Id).Select(item => new { id = item.Id, nodeId = item.NodeId }),
            units = construction.Units.Values.OrderBy(item => item.VehicleId).Select(item => new { vehicleId = item.VehicleId, kind = item.Kind.ToString(), nodeId = constructionSimulation.Vehicles[item.VehicleId].NodeId }),
            fleetContention,
            projects = construction.Projects.Values.OrderBy(item => item.Id).Select(item => new
            {
                id = item.Id,
                designElementId = item.DesignElementId,
                designPlanRevision = item.DesignPlanRevision,
                isApproved = item.IsApproved,
                approvedDesignPlanRevision = item.ApprovedDesignPlanRevision,
                designSnapshot = new { id = item.DesignSnapshot.Id, archetypeId = item.DesignSnapshot.ArchetypeId, x = item.DesignSnapshot.X, y = item.DesignSnapshot.Y, width = item.DesignSnapshot.Width, height = item.DesignSnapshot.Height, ports = item.DesignSnapshot.Ports },
                siteFacilityId = item.SiteFacilityId,
                state = item.State.ToString(),
                workRequired = item.WorkRequired,
                workCompleted = item.WorkCompleted,
                requiredUnits = item.RequiredUnits.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
                assignedUnitIds = item.AssignedUnitIds.OrderBy(id => id, StringComparer.Ordinal),
                requiredMaterials = item.RequiredMaterials.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
            }),
            events = constructionSimulation.Events
        },
        mineRoads = new
        {
            mines = mineRoads.Mines.Values.OrderBy(item => item.Id).Select(item => new
            {
                id = item.Id, nodeId = item.NodeId, resource = item.Resource.ToString(),
                level = mineRoads.GetMineLevel(item.Id), qualifyingLaneIds = mineRoads.GetQualifyingLaneIds(item.Id),
                remainingStock = item.Stock, extractionPerCycle = item.ExtractionPerCycle
            }),
            lanes = mineRoads.Lanes.Values.OrderBy(item => item.Id).Select(item => new
            {
                id = item.Id, mineId = item.MineId, transferPointId = item.TransferPointId,
                surface = item.Surface.ToString(), isOperational = item.IsOperational, maximumGrossWeight = item.MaximumGrossWeight,
                maximumPayloadWeight = item.MaximumPayloadWeight, travelTicksOneWay = item.TravelTicksOneWay,
                receiverThroughputPerCycle = item.ReceiverThroughputPerCycle,
                upgradeWorkCompleted = item.UpgradeWorkCompleted, upgradeWorkRequired = item.UpgradeWorkRequired
            }),
            roadClasses = new
            {
                dirt = new { maximumGrossWeight = dirtLane.DirtSpecification.MaximumGrossWeight, maximumPayloadWeight = dirtLane.DirtSpecification.MaximumPayloadWeight, travelTicksOneWay = dirtLane.DirtSpecification.TravelTicksOneWay },
                pavement = new { maximumGrossWeight = dirtLane.PavedSpecification.MaximumGrossWeight, maximumPayloadWeight = dirtLane.PavedSpecification.MaximumPayloadWeight, travelTicksOneWay = dirtLane.PavedSpecification.TravelTicksOneWay }
            },
            deliveries = new[] { dirtDelivery, pavedDelivery, secondPavedDelivery, thirdPavedDelivery, finalPavedDelivery }
                .Select(item => new { laneId = item.LaneId, vehicleId = item.VehicleId, delivered = item.Delivered, travelTicks = item.TravelTicks, remainingMineStock = item.RemainingMineStock, transferPointId = item.TransferPointId }),
            transferInventory = mineRoadSimulation.Facilities["mine-transfer"].Stock.Items
                .ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            cargoTransfers = mineRoadSimulation.CargoTransfers.Select(item => new
            {
                id = item.Id,
                source = new { kind = item.Source.Kind.ToString(), id = item.Source.Id },
                destination = new { kind = item.Destination.Kind.ToString(), id = item.Destination.Id },
                carrierId = item.CarrierId,
                totalQuantity = item.Manifest.TotalQuantity,
                manifest = item.Manifest.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
            }),
            vehicle = new
            {
                id = mineRoadSimulation.Vehicles["mine-hauler"].Id,
                nodeId = mineRoadSimulation.Vehicles["mine-hauler"].NodeId,
                cargo = mineRoadSimulation.Vehicles["mine-hauler"].Cargo.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
            },
            events = mineRoadSimulation.Events
        },
        mineRoadContention = MineRoadDestinationAssertions.Projection,
        tracks = simulation.Tracks.Segments.OrderBy(item => item.Id).Select(item => new { id = item.Id, from = item.A, to = item.B, layer = item.Layer, energyCost = item.EnergyCost, requiresBridge = item.RequiresBridge, bridgeWorkCompleted = item.BridgeWorkCompleted, bridgeWorkRequired = item.BridgeWorkRequired, isOpen = item.IsOpen }),
        facilities = simulation.Facilities.Values.OrderBy(item => item.Id).Select(item => new
        {
            id = item.Id,
            kind = item.Kind.ToString(),
            nodeId = item.NodeId,
            inventory = item.Stock.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
        }),
        vehicles = simulation.Vehicles.Values.OrderBy(item => item.Id).Select(item => new
        {
            id = item.Id,
            role = item.Role.ToString(),
            tools = item.Tools.ToString(),
            nodeId = item.NodeId,
            energy = item.Energy,
            batteryCapacity = item.BatteryCapacity,
            cargoCapacity = item.CargoCapacity,
            cargo = item.Cargo.Items.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
        }),
        eventCount = simulation.Events.Count,
        events = simulation.Events
    };

    var intersectionSimulation = new Simulation();
    intersectionSimulation.Tracks.AddNode(new TrackNode("west", 0, 1));
    intersectionSimulation.Tracks.AddNode(new TrackNode("junction", 1, 1));
    intersectionSimulation.Tracks.AddNode(new TrackNode("east", 2, 1));
    intersectionSimulation.Tracks.AddNode(new TrackNode("north", 1, 0));
    intersectionSimulation.Tracks.AddNode(new TrackNode("south", 1, 2));
    intersectionSimulation.Tracks.Add(new TrackSegment("west-junction", "west", "junction", 2));
    intersectionSimulation.Tracks.Add(new TrackSegment("junction-east", "junction", "east", 3));
    intersectionSimulation.Tracks.Add(new TrackSegment("north-junction", "north", "junction", 4));
    intersectionSimulation.Tracks.Add(new TrackSegment("junction-south", "junction", "south", 5));
    intersectionSimulation.AddScenarioVehicle(new Vehicle("approach-a-1", VehicleRole.General, "west", 20, 2));
    intersectionSimulation.AddScenarioVehicle(new Vehicle("approach-a-2", VehicleRole.General, "west", 20, 2));
    intersectionSimulation.AddScenarioVehicle(new Vehicle("approach-b-1", VehicleRole.General, "north", 20, 2));
    intersectionSimulation.AddScenarioVehicle(new Vehicle("approach-b-2", VehicleRole.General, "north", 20, 2));
    var intersection = intersectionSimulation.RegisterAtGradeIntersection("yard-crossing", "junction",
        ["west-junction"], ["north-junction"], traversalTicks: 2);
    Check(intersectionSimulation.Tracks.FindRoute("west", "east").SequenceEqual(["west-junction", "junction-east"]),
        "an explicitly registered junction remains routable in the graph while movement still requires a reservation");
    var a1 = intersectionSimulation.RequestIntersectionPassage("yard-crossing", "approach-a-1", "west-junction", "junction-east");
    var a2 = intersectionSimulation.RequestIntersectionPassage("yard-crossing", "approach-a-2", "west-junction", "junction-east");
    var b1 = intersectionSimulation.RequestIntersectionPassage("yard-crossing", "approach-b-1", "north-junction", "junction-south");
    var b2 = intersectionSimulation.RequestIntersectionPassage("yard-crossing", "approach-b-2", "north-junction", "junction-south");
    Check(a1.Direction == IntersectionDirection.A && b1.Direction == IntersectionDirection.B,
        "explicit approach groups assign stable A/B direction identities");
    Throws<InvalidOperationException>(() => intersectionSimulation.Move("approach-a-1", ["west-junction", "junction-east"]),
        "atomic movement cannot bypass a registered intersection conflict zone");
    Check(intersectionSimulation.Vehicles["approach-a-1"].NodeId == "west"
        && intersectionSimulation.Vehicles["approach-a-1"].Energy == 20,
        "a blocked atomic route changes neither vehicle position nor energy");
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Occupant?.Id == a1.Id
        && intersectionSimulation.Vehicles["approach-a-1"].NodeId == "junction"
        && intersectionSimulation.Vehicles["approach-b-1"].NodeId == "north"
        && intersectionSimulation.Vehicles["approach-b-1"].Energy == 20,
        "A receives the first grant and B cannot enter the occupied conflict zone");
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Occupant?.Id == a1.Id && intersection.Occupant?.RemainingTicks == 1,
        "multi-tick traversal retains exclusive occupancy until its final tick");
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Reservations.Single(item => item.Id == a1.Id).Status == IntersectionReservationStatus.Cleared
        && intersectionSimulation.Vehicles["approach-a-1"].NodeId == "east",
        "A clears onto its outgoing segment only after the full traversal duration");
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Occupant?.Id == b1.Id,
        "B receives the next grant after A clears, despite A's second vehicle waiting");
    intersectionSimulation.AdvanceTrafficTick();
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Reservations.Single(item => item.Id == b1.Id).Status == IntersectionReservationStatus.Cleared,
        "B's reservation clears after its own full traversal");
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Occupant?.Id == a2.Id,
        "A receives the following grant, preserving alternating right-of-way and FIFO within A");
    intersectionSimulation.AdvanceTrafficTick();
    intersectionSimulation.AdvanceTrafficTick();
    intersectionSimulation.AdvanceTrafficTick();
    Check(intersection.Occupant?.Id == b2.Id,
        "the next B vehicle follows B's FIFO queue after A clears");
    Throws<InvalidOperationException>(() => intersectionSimulation.CancelIntersectionPassage("yard-crossing", b2.Id),
        "an occupied reservation cannot be cancelled");
    var replayedIntersection = RunIntersectionReplay();
    Check(intersectionSimulation.Events.Any(item => item.StartsWith("intersection.cleared:", StringComparison.Ordinal))
        && intersectionSimulation.Events.SequenceEqual(replayedIntersection.Events)
        && intersection.Reservations.Select(item => item.ToString()!).SequenceEqual(replayedIntersection.Reservations)
        && intersection.Occupant?.Id == replayedIntersection.Occupant,
        "replay reproduces identical grants, reservation/queue states, occupancy, and event trace");

    var skipSimulation = new Simulation();
    skipSimulation.Tracks.AddNode(new TrackNode("skip-a", 0, 1));
    skipSimulation.Tracks.AddNode(new TrackNode("skip-junction", 1, 1));
    skipSimulation.Tracks.AddNode(new TrackNode("skip-b", 1, 0));
    skipSimulation.Tracks.AddNode(new TrackNode("skip-out", 2, 1));
    skipSimulation.Tracks.AddNode(new TrackNode("skip-south", 1, 2));
    skipSimulation.Tracks.Add(new TrackSegment("skip-a-in", "skip-a", "skip-junction", 1));
    skipSimulation.Tracks.Add(new TrackSegment("skip-b-in", "skip-b", "skip-junction", 1));
    skipSimulation.Tracks.Add(new TrackSegment("skip-a-out", "skip-junction", "skip-out", 1));
    skipSimulation.Tracks.Add(new TrackSegment("skip-b-out", "skip-junction", "skip-south", 1));
    skipSimulation.AddScenarioVehicle(new Vehicle("skip-b-vehicle", VehicleRole.General, "skip-b", 8, 1));
    skipSimulation.RegisterAtGradeIntersection("skip-junction-control", "skip-junction", ["skip-a-in"], ["skip-b-in"]);
    var skipReservation = skipSimulation.RequestIntersectionPassage("skip-junction-control", "skip-b-vehicle", "skip-b-in", "skip-b-out");
    skipSimulation.AdvanceTrafficTick();
    Check(skipSimulation.Intersections["skip-junction-control"].Occupant?.Id == skipReservation.Id,
        "an empty preferred A queue is skipped so waiting B traffic cannot deadlock");

    var cancelSimulation = new Simulation();
    cancelSimulation.Tracks.AddNode(new TrackNode("cancel-a", 0, 1));
    cancelSimulation.Tracks.AddNode(new TrackNode("cancel-junction", 1, 1));
    cancelSimulation.Tracks.AddNode(new TrackNode("cancel-b", 1, 0));
    cancelSimulation.Tracks.AddNode(new TrackNode("cancel-east", 2, 1));
    cancelSimulation.Tracks.AddNode(new TrackNode("cancel-south", 1, 2));
    cancelSimulation.Tracks.Add(new TrackSegment("cancel-a-in", "cancel-a", "cancel-junction", 1));
    cancelSimulation.Tracks.Add(new TrackSegment("cancel-b-in", "cancel-b", "cancel-junction", 1));
    cancelSimulation.Tracks.Add(new TrackSegment("cancel-a-out", "cancel-junction", "cancel-east", 1));
    cancelSimulation.Tracks.Add(new TrackSegment("cancel-b-out", "cancel-junction", "cancel-south", 1));
    cancelSimulation.AddScenarioVehicle(new Vehicle("cancel-vehicle", VehicleRole.General, "cancel-a", 8, 1));
    cancelSimulation.RegisterAtGradeIntersection("cancel-control", "cancel-junction", ["cancel-a-in"], ["cancel-b-in"]);
    cancelSimulation.AddScenarioVehicle(new Vehicle("underpowered-vehicle", VehicleRole.General, "cancel-a", 1, 1));
    Throws<InvalidOperationException>(() => cancelSimulation.RequestIntersectionPassage("cancel-control", "underpowered-vehicle", "cancel-a-in", "cancel-a-out"),
        "insufficient energy rejects a passage before a reservation is created");
    Check(cancelSimulation.Vehicles["underpowered-vehicle"].NodeId == "cancel-a"
        && cancelSimulation.Vehicles["underpowered-vehicle"].Energy == 1
        && cancelSimulation.Intersections["cancel-control"].Reservations.Count == 0,
        "failed passage preflight leaves vehicle position and energy untouched");
    Throws<InvalidOperationException>(() => cancelSimulation.CancelIntersectionPassage("cancel-control", "unknown-reservation"),
        "unknown reservation tokens fail safely");

    var cancelledReservation = cancelSimulation.RequestIntersectionPassage("cancel-control", "cancel-vehicle", "cancel-a-in", "cancel-a-out");
    var cancelled = cancelSimulation.CancelIntersectionPassage("cancel-control", cancelledReservation.Id);
    Check(cancelled.Status == IntersectionReservationStatus.Cancelled,
        "a queued reservation can be cancelled without entering the conflict zone");
    Throws<InvalidOperationException>(() => cancelSimulation.CancelIntersectionPassage("cancel-control", cancelledReservation.Id),
        "a stale cancelled reservation cannot be cancelled twice");
    var replacementReservation = cancelSimulation.RequestIntersectionPassage("cancel-control", "cancel-vehicle", "cancel-a-in", "cancel-a-out");
    Check(replacementReservation.Id != cancelledReservation.Id,
        "cancelling a queued request releases the vehicle for a fresh deterministic reservation");
    Throws<InvalidOperationException>(() => cancelSimulation.RequestIntersectionPassage("cancel-control", "cancel-vehicle", "cancel-a-in", "cancel-a-out"),
        "duplicate pending requests for one vehicle are rejected");
    cancelSimulation.AdvanceTrafficTick();
    Check(cancelSimulation.Intersections["cancel-control"].Occupant?.Id == replacementReservation.Id,
        "a replacement reservation remains eligible after stale queue entries are skipped");

    CorridorRouteGhostPlannerAssertions.Run();
    CorridorRouteGhostEvaluatorAssertions.Run();

    ResourceAcquisitionAssertions.Run();

    var outputPath = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    File.WriteAllText(outputPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"SCENARIO REPORT: {outputPath}");
}
