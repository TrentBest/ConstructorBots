using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class FacilityProductionPortAssertions
{
    private sealed record Fixture(
        Simulation Simulation,
        Facility Processor,
        Recipe Recipe,
        FacilityProductionReadiness Ready,
        FacilityProductionReadiness BlockedInputs,
        FacilityProductionReadiness BlockedOutput,
        Simulation OutputBlockedSimulation,
        Facility OutputBlockedFacility);

    public static void Run()
    {
        var fixture = CreateFixture();
        Assert(fixture.Ready.CanStartBatch, "a fully supplied processor with room on every typed output port can start a batch");
        Assert(fixture.Ready.ConnectedInputPorts.SequenceEqual(["bridgekit-in", "ore-in"]),
            "each required recipe input reports its own connected typed port");
        Assert(fixture.Ready.UnconnectedOutputPorts.Count == 0,
            "every required primary-output and byproduct port reports its transport topology connection");
        Assert(fixture.Ready.ConnectedOutputPorts.SequenceEqual(["alloy-out", "ore-byproduct-out"]),
            "primary outputs and byproducts retain distinct connected output ports");
        Assert(!fixture.BlockedInputs.CanStartBatch
            && fixture.BlockedInputs.Blockers.Any(item => item.StartsWith("InsufficientInput:RawOre:", StringComparison.Ordinal)),
            "input stock shortage is an explicit idle blocker");
        Assert(!fixture.BlockedOutput.CanStartBatch
            && fixture.BlockedOutput.Blockers.Any(item => item.StartsWith("OutputBufferFull:RefinedAlloy:", StringComparison.Ordinal)),
            "a full typed output buffer is an explicit idle blocker");
        Assert(fixture.Processor.Stock[ResourceKind.RawOre] == 2
            && fixture.Processor.Stock[ResourceKind.BridgeKit] == 1
            && fixture.Processor.Stock[ResourceKind.RefinedAlloy] == 0,
            "readiness evaluation is a pure snapshot and never consumes or creates inventory");
        Assert(fixture.Simulation.CargoTransfers.Count == 0,
            "declaring port topology does not teleport cargo or fabricate physical handoff receipts");

        var beforeBatchCargoReceipts = fixture.Simulation.CargoTransfers.Count;
        var batch = fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 1, "refinery-batch-0001");
        Assert(!batch.Replayed
            && batch.ConsumedInputs[ResourceKind.RawOre] == 2
            && batch.ConsumedInputs[ResourceKind.BridgeKit] == 1
            && batch.ProducedPrimaryOutputs[ResourceKind.RefinedAlloy] == 2
            && batch.ProducedByproducts[ResourceKind.RawOre] == 1,
            "an explicit command consumes every recipe input and records primary outputs plus byproducts");
        Assert(batch.ResultingInventory[ResourceKind.RawOre] == 1
            && batch.ResultingInventory[ResourceKind.RefinedAlloy] == 2
            && !batch.ResultingInventory.ContainsKey(ResourceKind.BridgeKit),
            "the batch receipt captures the committed post-operation inventory snapshot");
        var replay = fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 1, "refinery-batch-0001");
        Assert(replay.Replayed && fixture.Simulation.FacilityProductionBatchReceipts.Count == 1,
            "replaying an identical operation ID returns the original batch receipt without processing twice");
        AssertThrows<InvalidOperationException>(
            () => fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 2, "refinery-batch-0001"),
            "reusing an operation ID with different batch arguments is rejected");
        Assert(fixture.Simulation.CargoTransfers.Count == beforeBatchCargoReceipts,
            "production commits inventory locally and never fabricates a physical cargo-transfer receipt");

        var beforeInputFailure = fixture.Processor.Stock.Items.ToDictionary(item => item.Key, item => item.Value);
        AssertThrows<InvalidOperationException>(
            () => fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 2, "blocked-input-batch"),
            "a batch blocked by insufficient input stock fails before mutation");
        Assert(fixture.Processor.Stock.Items.OrderBy(item => item.Key).SequenceEqual(beforeInputFailure.OrderBy(item => item.Key)),
            "a blocked input batch preserves every inventory line");

        var beforeOutputFailure = fixture.OutputBlockedFacility.Stock.Items.ToDictionary(item => item.Key, item => item.Value);
        AssertThrows<InvalidOperationException>(
            () => fixture.OutputBlockedSimulation.ProcessFacilityBatch(fixture.OutputBlockedFacility.Id, fixture.Recipe, 1, "blocked-output-batch"),
            "a batch blocked by a full typed output buffer fails before mutation");
        Assert(fixture.OutputBlockedFacility.Stock.Items.OrderBy(item => item.Key).SequenceEqual(beforeOutputFailure.OrderBy(item => item.Key)),
            "a blocked output-buffer batch preserves every inventory line");
        Assert(fixture.Simulation.FacilityPortConnections.Single(item => item.Id == "ore-feed").RouteSegmentIds.SequenceEqual(["supplier-processor"]),
            "a port edge preserves its deterministic open track route as topology evidence");

        var duplicateInput = new Simulation();
        duplicateInput.Tracks.AddNode(new TrackNode("one", 0, 0));
        duplicateInput.AddFacility(new Facility("one", "one", FacilityKind.Refinery, new Inventory()));
        duplicateInput.AddFacilityPort("one", new FacilityPort("ore-a", ResourceKind.RawOre, FacilityPortDirection.Input, 8, 4));
        AssertThrows<InvalidOperationException>(
            () => duplicateInput.AddFacilityPort("one", new FacilityPort("ore-b", ResourceKind.RawOre, FacilityPortDirection.Input, 8, 4)),
            "duplicate resource/direction ports are rejected at registration");
        Assert(duplicateInput.GetFacilityPorts("one").Count == 1,
            "a rejected duplicate port leaves the facility declaration unchanged");

        var noRoute = new Simulation();
        noRoute.Tracks.AddNode(new TrackNode("left", 0, 0));
        noRoute.Tracks.AddNode(new TrackNode("right", 10, 0));
        noRoute.AddFacility(new Facility("left-facility", "left", FacilityKind.Warehouse, new Inventory()));
        noRoute.AddFacility(new Facility("right-facility", "right", FacilityKind.Refinery, new Inventory()));
        noRoute.AddFacilityPort("left-facility", new FacilityPort("ore-out", ResourceKind.RawOre, FacilityPortDirection.Output, 8, 4));
        noRoute.AddFacilityPort("right-facility", new FacilityPort("ore-in", ResourceKind.RawOre, FacilityPortDirection.Input, 8, 4));
        AssertThrows<InvalidOperationException>(
            () => noRoute.ConnectFacilityPorts("no-route", "left-facility", "ore-out", "right-facility", "ore-in", 4),
            "a typed port connection cannot claim transport topology where no open route exists");
        Assert(noRoute.FacilityPortConnections.Count == 0,
            "a rejected route declaration leaves the port graph unchanged");
    }

    public static object CreateProjection()
    {
        var fixture = CreateFixture();
        var batch = fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 1, "projection-refinery-batch");
        var replay = fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 1, "projection-refinery-batch");
        var inputFailureBefore = fixture.Processor.Stock.Items.ToDictionary(item => item.Key, item => item.Value);
        var inputFailurePreserved = ThrowsFailure(() =>
            fixture.Simulation.ProcessFacilityBatch(fixture.Processor.Id, fixture.Recipe, 2, "projection-blocked-input"))
            && fixture.Processor.Stock.Items.OrderBy(item => item.Key).SequenceEqual(inputFailureBefore.OrderBy(item => item.Key));
        var outputFailureBefore = fixture.OutputBlockedFacility.Stock.Items.ToDictionary(item => item.Key, item => item.Value);
        var outputFailurePreserved = ThrowsFailure(() =>
            fixture.OutputBlockedSimulation.ProcessFacilityBatch(fixture.OutputBlockedFacility.Id, fixture.Recipe, 1, "projection-blocked-output"))
            && fixture.OutputBlockedFacility.Stock.Items.OrderBy(item => item.Key).SequenceEqual(outputFailureBefore.OrderBy(item => item.Key));
        return new
        {
            schema = "constructorbots.facility-production-ports.v1",
            fixture = "two-supplier-refinery-with-primary-output-and-byproduct",
            facilityId = fixture.Processor.Id,
            recipe = new
            {
                inputs = fixture.Recipe.Inputs.ToDictionary(item => item.Key.ToString(), item => item.Value),
                primaryOutputs = fixture.Recipe.Outputs.ToDictionary(item => item.Key.ToString(), item => item.Value),
                byproducts = fixture.Recipe.Byproducts.ToDictionary(item => item.Key.ToString(), item => item.Value)
            },
            connections = fixture.Simulation.FacilityPortConnections
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .Select(item => new
                {
                    id = item.Id,
                    from = $"{item.FromFacilityId}/{item.FromPortId}",
                    to = $"{item.ToFacilityId}/{item.ToPortId}",
                    resource = item.Resource.ToString(),
                    transferLimitPerOperation = item.TransferLimitPerOperation,
                    routeSegmentIds = item.RouteSegmentIds
                }),
            ready = new
            {
                canStartBatch = fixture.Ready.CanStartBatch,
                connectedInputPorts = fixture.Ready.ConnectedInputPorts,
                unconnectedInputPorts = fixture.Ready.UnconnectedInputPorts,
                connectedOutputPorts = fixture.Ready.ConnectedOutputPorts,
                unconnectedOutputPorts = fixture.Ready.UnconnectedOutputPorts,
                blockers = fixture.Ready.Blockers
            },
            blockedByInputs = new
            {
                canStartBatch = fixture.BlockedInputs.CanStartBatch,
                blockers = fixture.BlockedInputs.Blockers
            },
            blockedByOutputBuffer = new
            {
                canStartBatch = fixture.BlockedOutput.CanStartBatch,
                blockers = fixture.BlockedOutput.Blockers
            },
            inventory = fixture.Processor.Stock.Items.ToDictionary(item => item.Key.ToString(), item => item.Value),
            processedBatch = new
            {
                operationId = batch.OperationId,
                batches = batch.Batches,
                replayedOperation = replay.Replayed,
                consumedInputs = batch.ConsumedInputs.ToDictionary(item => item.Key.ToString(), item => item.Value),
                primaryOutputs = batch.ProducedPrimaryOutputs.ToDictionary(item => item.Key.ToString(), item => item.Value),
                byproducts = batch.ProducedByproducts.ToDictionary(item => item.Key.ToString(), item => item.Value),
                resultingInventory = batch.ResultingInventory.ToDictionary(item => item.Key.ToString(), item => item.Value),
                receiptCount = fixture.Simulation.FacilityProductionBatchReceipts.Count
            },
            blockedInputBatchPreservedInventory = inputFailurePreserved,
            blockedOutputBatchPreservedInventory = outputFailurePreserved,
            cargoReceiptsCreated = fixture.Simulation.CargoTransfers.Count,
            boundary = "Explicit synchronous atomic batch command with replay-safe production receipt. Inventory changes locally; no cargo dispatch/transfer, reservation, shared inventory, production clock, queue, No production clock, queue, or autonomous factory behavior."
        };
    }

    private static Fixture CreateFixture()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("supplier-yard", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("processor", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("warehouse", 2, 0));
        simulation.Tracks.Add(new TrackSegment("supplier-processor", "supplier-yard", "processor", 1));
        simulation.Tracks.Add(new TrackSegment("processor-warehouse", "processor", "warehouse", 1));

        var sourceA = new Facility("ore-supplier", "supplier-yard", FacilityKind.Warehouse, new Inventory());
        var sourceB = new Facility("kit-supplier", "supplier-yard", FacilityKind.Warehouse, new Inventory());
        var processorStock = new Inventory(capacity: 12);
        processorStock.Add(ResourceKind.RawOre, 2);
        processorStock.Add(ResourceKind.BridgeKit, 1);
        var processor = new Facility("refinery", "processor", FacilityKind.Refinery, processorStock);
        var warehouse = new Facility("warehouse", "warehouse", FacilityKind.Warehouse, new Inventory());
        simulation.AddFacility(sourceA);
        simulation.AddFacility(sourceB);
        simulation.AddFacility(processor);
        simulation.AddFacility(warehouse);

        simulation.AddFacilityPort(sourceA.Id, new FacilityPort("ore-out", ResourceKind.RawOre, FacilityPortDirection.Output, 8, 4));
        simulation.AddFacilityPort(sourceB.Id, new FacilityPort("kit-out", ResourceKind.BridgeKit, FacilityPortDirection.Output, 8, 4));
        simulation.AddFacilityPort(processor.Id, new FacilityPort("ore-in", ResourceKind.RawOre, FacilityPortDirection.Input, 6, 4));
        simulation.AddFacilityPort(processor.Id, new FacilityPort("bridgekit-in", ResourceKind.BridgeKit, FacilityPortDirection.Input, 4, 2));
        simulation.AddFacilityPort(processor.Id, new FacilityPort("alloy-out", ResourceKind.RefinedAlloy, FacilityPortDirection.Output, 4, 2));
        simulation.AddFacilityPort(processor.Id, new FacilityPort("ore-byproduct-out", ResourceKind.RawOre, FacilityPortDirection.Output, 4, 2));
        simulation.AddFacilityPort(warehouse.Id, new FacilityPort("alloy-in", ResourceKind.RefinedAlloy, FacilityPortDirection.Input, 8, 4));
        simulation.AddFacilityPort(warehouse.Id, new FacilityPort("ore-in", ResourceKind.RawOre, FacilityPortDirection.Input, 8, 4));

        simulation.ConnectFacilityPorts("ore-feed", sourceA.Id, "ore-out", processor.Id, "ore-in", 4);
        simulation.ConnectFacilityPorts("kit-feed", sourceB.Id, "kit-out", processor.Id, "bridgekit-in", 2);
        simulation.ConnectFacilityPorts("alloy-dispatch", processor.Id, "alloy-out", warehouse.Id, "alloy-in", 2);
        simulation.ConnectFacilityPorts("byproduct-dispatch", processor.Id, "ore-byproduct-out", warehouse.Id, "ore-in", 2);

        var recipe = new Recipe(
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.RawOre] = 2,
                [ResourceKind.BridgeKit] = 1
            },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.RefinedAlloy] = 2
            },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.RawOre] = 1
            });
        var ready = simulation.EvaluateProductionReadiness(processor.Id, recipe);
        var blockedInputs = simulation.EvaluateProductionReadiness(processor.Id, recipe, batches: 2);

        var outputBoundedStock = new Inventory(capacity: 12);
        outputBoundedStock.Add(ResourceKind.RawOre, 2);
        outputBoundedStock.Add(ResourceKind.BridgeKit, 1);
        outputBoundedStock.Add(ResourceKind.RefinedAlloy, 3);
        var outputBoundedSimulation = new Simulation();
        outputBoundedSimulation.Tracks.AddNode(new TrackNode("output-bounded", 0, 0));
        outputBoundedSimulation.AddFacility(new Facility("output-bounded", "output-bounded", FacilityKind.Refinery, outputBoundedStock));
        outputBoundedSimulation.AddFacilityPort("output-bounded", new FacilityPort("ore-in", ResourceKind.RawOre, FacilityPortDirection.Input, 4, 2));
        outputBoundedSimulation.AddFacilityPort("output-bounded", new FacilityPort("kit-in", ResourceKind.BridgeKit, FacilityPortDirection.Input, 4, 2));
        outputBoundedSimulation.AddFacilityPort("output-bounded", new FacilityPort("alloy-out", ResourceKind.RefinedAlloy, FacilityPortDirection.Output, 4, 2));
        outputBoundedSimulation.AddFacilityPort("output-bounded", new FacilityPort("ore-out", ResourceKind.RawOre, FacilityPortDirection.Output, 4, 2));
        var blockedOutput = outputBoundedSimulation.EvaluateProductionReadiness("output-bounded", recipe);

        return new Fixture(simulation, processor, recipe, ready, blockedInputs, blockedOutput,
            outputBoundedSimulation, outputBoundedSimulation.Facilities["output-bounded"]);
    }

    private static bool ThrowsFailure(Action action)
    {
        try { action(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void AssertThrows<T>(Action action, string message) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
