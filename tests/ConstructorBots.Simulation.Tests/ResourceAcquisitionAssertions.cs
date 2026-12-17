using ConstructorBots.Simulation;

internal static class ResourceAcquisitionAssertions
{
    public static void Run()
    {
        var gather = new ResourceAcquisitionProfile(
            "surface-stone", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.HandCollection, new ResourceCaptureRate(6, 1));
        var harvest = new ResourceAcquisitionProfile(
            "managed-timber", ResourceKind.RawOre, ResourceAcquisitionMethod.Harvest,
            ResourceCollectionTool.HarvestingImplement, new ResourceCaptureRate(3, 2));
        var mine = new ResourceAcquisitionProfile(
            "deep-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(2, 4));

        if (gather.Method == harvest.Method || harvest.Method == mine.Method || gather.Method == mine.Method)
            throw new InvalidOperationException("Gather, harvest, and mine must remain distinct acquisition methods.");
        if (gather.Resource != harvest.Resource || harvest.Resource != mine.Resource)
            throw new InvalidOperationException("Acquisition method must not change material identity.");
        if (gather.CaptureRate.UnitsPerWorkCycle != 6 || gather.CaptureRate.WorkTicksPerCycle != 1
            || harvest.CaptureRate.UnitsPerWorkCycle != 3 || harvest.CaptureRate.WorkTicksPerCycle != 2
            || mine.CaptureRate.UnitsPerWorkCycle != 2 || mine.CaptureRate.WorkTicksPerCycle != 4)
            throw new InvalidOperationException("Each source-operation profile must preserve its configured capture rate.");

        Throws<ArgumentException>(() => new ResourceAcquisitionProfile(
            "invalid-gather", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(1, 1)),
            "gathering cannot be configured with a mining drill");
        Throws<ArgumentOutOfRangeException>(() => new ResourceCaptureRate(0, 1),
            "capture rates must be positive");
        Throws<ArgumentOutOfRangeException>(() => new ResourceCaptureRate(1, 0),
            "work-cycle duration must be positive");

        var finiteSource = new ResourceSource(mine, initialStock: 5);
        var inventory = new Inventory();
        var job = new ResourceAcquisitionJob(finiteSource, inventory, ResourceCollectionTool.MiningDrill);
        if (job.Advance(3) != 0 || job.WorkTicksIntoCycle != 3 || finiteSource.RemainingStock != 5)
            throw new InvalidOperationException("Mining must accumulate work ticks without premature capture.");
        if (job.Advance(1) != 2 || inventory[ResourceKind.RawOre] != 2 || finiteSource.RemainingStock != 3)
            throw new InvalidOperationException("A completed mining cycle must atomically transfer its configured output.");
        if (job.Advance(4) != 2 || job.Advance(4) != 1 || !job.IsComplete
            || job.TotalCaptured != 5 || inventory[ResourceKind.RawOre] != 5)
            throw new InvalidOperationException("Finite deposits must cap the final capture and never overdraw stock.");
        if (job.Advance(1) != 0)
            throw new InvalidOperationException("Completed source jobs must not create additional material.");

        var boundedProfile = new ResourceAcquisitionProfile("bounded-quarry", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(6, 1));
        var boundedSource = new ResourceSource(boundedProfile, 20);
        var boundedInventory = new Inventory();
        var boundedJob = new ResourceAcquisitionJob(
            boundedSource, boundedInventory, ResourceCollectionTool.MiningDrill, maximumTotalQuantity: 8);
        if (boundedJob.Advance(2) != 8 || boundedJob.TotalCaptured != 8
            || boundedJob.RemainingQuantity != 0 || !boundedJob.IsComplete
            || boundedInventory[ResourceKind.RawOre] != 8 || boundedSource.RemainingStock != 12)
            throw new InvalidOperationException("A bounded acquisition job must cap a partial final cycle at its exact remaining order quantity.");
        if (boundedJob.Advance(4) != 0 || boundedJob.TotalCaptured != 8
            || boundedInventory[ResourceKind.RawOre] != 8 || boundedSource.RemainingStock != 12)
            throw new InvalidOperationException("Replaying a completed bounded job must not capture beyond its accepted quantity.");
        Throws<ArgumentOutOfRangeException>(() => new ResourceAcquisitionJob(
            boundedSource, new Inventory(), ResourceCollectionTool.MiningDrill, maximumTotalQuantity: 0),
            "a bounded acquisition job must require a positive quantity limit");

        var blockedBoundedSource = new ResourceSource(boundedProfile, 9);
        var blockedBoundedInventory = new Inventory(capacity: 5);
        blockedBoundedInventory.Add(ResourceKind.BridgeKit, 1);
        var blockedBoundedJob = new ResourceAcquisitionJob(
            blockedBoundedSource, blockedBoundedInventory, ResourceCollectionTool.MiningDrill, maximumTotalQuantity: 5);
        Throws<InvalidOperationException>(() => blockedBoundedJob.Advance(1),
            "a bounded capture must preflight the entire capped quantity before source mutation");
        if (blockedBoundedSource.RemainingStock != 9 || blockedBoundedJob.TotalCaptured != 0
            || blockedBoundedJob.WorkTicksIntoCycle != 1)
            throw new InvalidOperationException("A blocked bounded capture must preserve the finite reserve and completed work-cycle marker.");
        blockedBoundedInventory.Remove(ResourceKind.BridgeKit, 1);
        if (blockedBoundedJob.Advance(1) != 5 || !blockedBoundedJob.IsComplete
            || blockedBoundedJob.TotalCaptured != 5 || blockedBoundedSource.RemainingStock != 4
            || blockedBoundedInventory[ResourceKind.RawOre] != 5)
            throw new InvalidOperationException("A blocked bounded capture must retry atomically and complete at the exact order limit without an extra work tick.");
        if (blockedBoundedJob.Advance(1) != 0 || blockedBoundedSource.RemainingStock != 4)
            throw new InvalidOperationException("A completed bounded capture retry must not debit the source twice.");

        Throws<InvalidOperationException>(() => new ResourceAcquisitionJob(
            new ResourceSource(harvest, 10), new Inventory(), ResourceCollectionTool.MiningDrill),
            "a source job must reject an incompatible equipped tool");
        Throws<ArgumentOutOfRangeException>(() => job.Advance(0),
            "work advancement must require a positive tick count");
        Throws<ArgumentOutOfRangeException>(() => new ResourceSource(mine, -1),
            "source reserves cannot be negative");

        var overflowSource = new ResourceSource(harvest, 10);
        var overflowInventory = new Inventory();
        overflowInventory.Add(ResourceKind.RawOre, int.MaxValue);
        var overflowJob = new ResourceAcquisitionJob(overflowSource, overflowInventory, ResourceCollectionTool.HarvestingImplement);
        Throws<OverflowException>(() => overflowJob.Advance(2),
            "destination overflow must reject capture");
        if (overflowSource.RemainingStock != 10 || overflowJob.TotalCaptured != 0
            || overflowJob.WorkTicksIntoCycle != harvest.CaptureRate.WorkTicksPerCycle)
            throw new InvalidOperationException("A failed destination preflight must preserve source stock, job totals, and completed work.");
        overflowInventory.Remove(ResourceKind.RawOre, int.MaxValue);
        if (overflowJob.Advance(1) != 3 || overflowJob.TotalCaptured != 3
            || overflowSource.RemainingStock != 7 || overflowJob.WorkTicksIntoCycle != 1)
            throw new InvalidOperationException("A blocked completed cycle must retry atomically without charging an extra work tick.");

        // In-flight acquisition state: partial work and a completed-but-blocked
        // capture must resume against explicitly rebound source and destination objects.
        var resumableSource = new ResourceSource(mine, 10);
        var resumableInventory = new Inventory(capacity: 20);
        var resumableJob = new ResourceAcquisitionJob(
            resumableSource, resumableInventory, ResourceCollectionTool.MiningDrill,
            maximumTotalQuantity: 7, unitsPerWorkCycleMultiplier: 2);
        if (resumableJob.Advance(2) != 0)
            throw new InvalidOperationException("A partial acquisition cycle must not capture early.");
        var partialJobState = resumableJob.CaptureState();
        var partialSourceState = resumableSource.CaptureState();
        var restoredPartialSource = ResourceSource.RestoreState(partialSourceState);
        var restoredPartialInventory = new Inventory(capacity: 20);
        var restoredPartialJob = ResourceAcquisitionJob.RestoreState(
            partialJobState, restoredPartialSource, restoredPartialInventory);
        if (restoredPartialJob.WorkTicksIntoCycle != 2
            || restoredPartialJob.TotalCaptured != 0
            || restoredPartialJob.Advance(2) != 4
            || restoredPartialJob.WorkTicksIntoCycle != 0
            || restoredPartialJob.TotalCaptured != 4
            || restoredPartialInventory[ResourceKind.RawOre] != 4)
            throw new InvalidOperationException("A restored partial acquisition must continue at the same work-cycle position and capture the same quantity.");

        var blockedResumeSource = new ResourceSource(mine, 10);
        var blockedResumeInventory = new Inventory(capacity: 1);
        blockedResumeInventory.Add(ResourceKind.BridgeKit, 1);
        var blockedResumeJob = new ResourceAcquisitionJob(
            blockedResumeSource, blockedResumeInventory, ResourceCollectionTool.MiningDrill,
            maximumTotalQuantity: 5, unitsPerWorkCycleMultiplier: 2);
        Throws<InvalidOperationException>(() => blockedResumeJob.Advance(4),
            "a completed work cycle blocked by destination capacity must remain pending");
        var pendingJobState = blockedResumeJob.CaptureState();
        var pendingSourceState = blockedResumeSource.CaptureState();
        var restoredPendingSource = ResourceSource.RestoreState(pendingSourceState);
        var restoredPendingInventory = new Inventory(capacity: 10);
        var restoredPendingJob = ResourceAcquisitionJob.RestoreState(
            pendingJobState, restoredPendingSource, restoredPendingInventory);
        // The already-completed capture retries first; the one newly requested tick
        // then advances the following cycle, leaving its counter at one.
        if (restoredPendingJob.WorkTicksIntoCycle != mine.CaptureRate.WorkTicksPerCycle
            || restoredPendingJob.Advance(1) != 4
            || restoredPendingJob.WorkTicksIntoCycle != 1
            || restoredPendingJob.TotalCaptured != 4
            || restoredPendingSource.RemainingStock != 6
            || restoredPendingInventory[ResourceKind.RawOre] != 4)
            throw new InvalidOperationException("A restored completed-but-blocked capture must retry without charging another work tick or debiting stock twice.");

        Throws<ArgumentException>(() => ResourceAcquisitionJob.RestoreState(
            partialJobState with { SchemaVersion = 99 }, restoredPartialSource, new Inventory()),
            "unknown acquisition-job state schemas must fail closed");
        var incompatibleProfileSource = new ResourceSource(new ResourceAcquisitionProfile(
            "deep-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(3, 4)), 10);
        Throws<ArgumentException>(() => ResourceAcquisitionJob.RestoreState(
            partialJobState, incompatibleProfileSource, new Inventory()),
            "an acquisition job must reject a same-ID source with a different capture profile");
        Throws<ArgumentException>(() => ResourceAcquisitionJob.RestoreState(
            partialJobState with { SourceId = "another-source" }, restoredPartialSource, new Inventory()),
            "an acquisition job must reject a mismatched restored source");
        Throws<ArgumentException>(() => ResourceAcquisitionJob.RestoreState(
            partialJobState with { WorkTicksIntoCycle = mine.CaptureRate.WorkTicksPerCycle + 1 }, restoredPartialSource, new Inventory()),
            "an acquisition job must reject a work-cycle position beyond its pending-capture marker");
        Throws<ArgumentException>(() => ResourceAcquisitionJob.RestoreState(
            partialJobState with { TotalCaptured = partialJobState.MaximumTotalQuantity + 1 }, restoredPartialSource, new Inventory()),
            "an acquisition job must reject captured quantity beyond its accepted limit");

        // Spatial deposit proof: a four-unit starter hold removes four individually
        // inspectable underground blocks in deterministic order, not just a stock counter.
        var spatialProfile = new ResourceAcquisitionProfile("starter-underground-seam", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(1, 1));
        var spatialBlocks = new[]
        {
            new ResourceDepositBlock("ore-04", ResourceKind.RawOre, 1, 0, -1),
            new ResourceDepositBlock("ore-02", ResourceKind.RawOre, 0, 0, -1),
            new ResourceDepositBlock("ore-03", ResourceKind.RawOre, 1, 0, 0),
            new ResourceDepositBlock("ore-01", ResourceKind.RawOre, 0, 0, 0),
            new ResourceDepositBlock("ore-05", ResourceKind.RawOre, 2, 0, -1),
            new ResourceDepositBlock("ore-06", ResourceKind.RawOre, 2, 0, 0)
        };
        var spatialSource = new ResourceSource(spatialProfile, spatialBlocks);
        var spatialWorld = new Simulation();
        spatialWorld.Tracks.AddNode(new TrackNode("starter-mine", 0, 0));
        spatialWorld.RegisterResourceSource(spatialSource, "starter-mine");
        var starterMiner = new Vehicle("starter-miner", VehicleRole.Miner, "starter-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        spatialWorld.AddVehicle(starterMiner);
        if (!spatialSource.IsSpatiallyInspectable || spatialSource.RemainingDepositBlocks.Count != 6)
            throw new InvalidOperationException("A spatially modeled mine must expose every remaining underground block.");
        if (spatialWorld.AcquireResource("starter-miner", "starter-underground-seam", 4) != 4
            || starterMiner.CargoCount != 4 || spatialSource.RemainingStock != 2
            || spatialSource.RemainingDepositBlocks.Count != 2
            || spatialSource.ExtractedDepositBlocks.Count != 4
            || spatialSource.ExtractedDepositBlocks.Select(block => block.Id)
                .SequenceEqual(new[] { "ore-02", "ore-04", "ore-05", "ore-01" }) is false)
            throw new InvalidOperationException("A four-block starter miner must remove four deterministic cells from the visible underground deposit.");
        var remainingSpatialIds = spatialSource.RemainingDepositBlocks.Select(block => block.Id).ToArray();
        Throws<InvalidOperationException>(() => spatialWorld.AcquireResource("starter-miner", "starter-underground-seam", 1),
            "a full four-block starter hold must block another underground extraction");
        if (spatialSource.RemainingStock != 2
            || !spatialSource.RemainingDepositBlocks.Select(block => block.Id).SequenceEqual(remainingSpatialIds)
            || spatialSource.ExtractedDepositBlocks.Count != 4)
            throw new InvalidOperationException("A blocked full-hold capture must leave every underground block in place.");

        // Component-state round trip: spatial stock, extracted cells, profile and capture
        // rates survive reconstruction. This deliberately does not claim whole-world persistence.
        var spatialState = spatialSource.CaptureState();
        var restoredSpatialSource = ResourceSource.RestoreState(spatialState);
        var spatialRoundTrip = restoredSpatialSource.CaptureState();
        if (spatialRoundTrip.SchemaVersion != 1
            || spatialRoundTrip.SourceId != spatialState.SourceId
            || spatialRoundTrip.Resource != spatialState.Resource
            || spatialRoundTrip.Method != spatialState.Method
            || spatialRoundTrip.RequiredTool != spatialState.RequiredTool
            || spatialRoundTrip.UnitsPerWorkCycle != spatialState.UnitsPerWorkCycle
            || spatialRoundTrip.WorkTicksPerCycle != spatialState.WorkTicksPerCycle
            || spatialRoundTrip.InitialStock != spatialState.InitialStock
            || spatialRoundTrip.RemainingStock != spatialState.RemainingStock
            || !spatialRoundTrip.RemainingDepositBlocks.SequenceEqual(spatialState.RemainingDepositBlocks)
            || !spatialRoundTrip.ExtractedDepositBlocks.SequenceEqual(spatialState.ExtractedDepositBlocks))
            throw new InvalidOperationException("A spatial resource-source state must round-trip its profile, finite reserve, and extracted-cell ledger.");
        var nonSpatialState = finiteSource.CaptureState();
        var restoredNonSpatial = ResourceSource.RestoreState(nonSpatialState);
        var nonSpatialRoundTrip = restoredNonSpatial.CaptureState();
        if (nonSpatialRoundTrip.SchemaVersion != 1
            || nonSpatialRoundTrip.SourceId != nonSpatialState.SourceId
            || nonSpatialRoundTrip.InitialStock != nonSpatialState.InitialStock
            || nonSpatialRoundTrip.RemainingStock != nonSpatialState.RemainingStock
            || nonSpatialRoundTrip.UnitsPerWorkCycle != nonSpatialState.UnitsPerWorkCycle
            || nonSpatialRoundTrip.WorkTicksPerCycle != nonSpatialState.WorkTicksPerCycle)
            throw new InvalidOperationException("A non-spatial resource source must round-trip its profile and initial/remaining reserve.");
        Throws<ArgumentException>(() => ResourceSource.RestoreState(spatialState with { SchemaVersion = 999 }),
            "unknown resource-source state schema versions must fail closed");
        Throws<ArgumentException>(() => ResourceSource.RestoreState(spatialState with { RemainingStock = spatialState.RemainingStock + 1 }),
            "a spatial source state must reject reserve/block count disagreement");
        Throws<ArgumentException>(() => ResourceSource.RestoreState(spatialState with { InitialStock = spatialState.InitialStock + 1 }),
            "a spatial source state must reject an initial reserve that disagrees with its complete block ledger");
        Throws<ArgumentException>(() => ResourceSource.RestoreState(spatialState with
        {
            RemainingDepositBlocks = spatialState.RemainingDepositBlocks.Concat(spatialState.ExtractedDepositBlocks.Take(1)).ToArray()
        }), "a spatial source state must reject duplicated or inconsistent deposit blocks");

        var world = new Simulation();
        world.Tracks.AddNode(new TrackNode("resource-node", 0, 0));
        world.Tracks.AddNode(new TrackNode("remote-node", 1, 0));
        world.Tracks.Add(new TrackSegment("resource-link", "resource-node", "remote-node", 1));
        var worldProfile = new ResourceAcquisitionProfile("world-stone", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Gather, ResourceCollectionTool.HandCollection, new ResourceCaptureRate(4, 1));
        var worldSource = new ResourceSource(worldProfile, 8);
        world.RegisterResourceSource(worldSource, "resource-node");
        var collector = new Vehicle("collector-01", VehicleRole.General, "resource-node", 8, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling);
        world.AddVehicle(collector);
        if (world.AcquireResource("collector-01", "world-stone", 1) != 4
            || collector.CargoCount != 4 || collector.Cargo[ResourceKind.RawOre] != 4
            || worldSource.RemainingStock != 4)
            throw new InvalidOperationException("A co-located, correctly equipped vehicle must acquire source material into its bounded cargo.");
        Throws<InvalidOperationException>(() => world.AcquireResource("collector-01", "world-stone", 1),
            "a full vehicle cargo hold must block further acquisition without consuming source stock");
        if (worldSource.RemainingStock != 4)
            throw new InvalidOperationException("A full cargo hold must not debit the world source.");
        collector.Cargo.Remove(ResourceKind.RawOre, 4);
        if (world.AcquireResource("collector-01", "world-stone", 1) != 4
            || collector.CargoCount != 4 || worldSource.RemainingStock != 0)
            throw new InvalidOperationException("A vehicle must resume its completed blocked capture after cargo is unloaded.");
        if (world.AcquireResource("collector-01", "world-stone", 1) != 0
            || collector.CargoCount != 4 || worldSource.RemainingStock != 0)
            throw new InvalidOperationException("A depleted registered world source must return zero without creating additional cargo.");

        var remoteSource = new ResourceSource(new ResourceAcquisitionProfile("remote-herbs", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Gather, ResourceCollectionTool.HandCollection, new ResourceCaptureRate(1, 1)), 2);
        world.RegisterResourceSource(remoteSource, "remote-node");
        var planner = new Vehicle("planner-01", VehicleRole.General, "resource-node", 8, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling);
        world.AddVehicle(planner);
        var tripPlan = world.PlanResourceSourceTrip(planner.Id, "remote-herbs");
        if (!tripPlan.IsFeasible || tripPlan.StartNodeId != "resource-node"
            || tripPlan.SourceNodeId != "remote-node" || !tripPlan.SegmentIds.SequenceEqual(["resource-link"])
            || tripPlan.EnergyRequired != 1 || tripPlan.EnergyAvailable != collector.Energy
            || tripPlan.FreeCargoCapacity != 4 || tripPlan.SourceRemainingStock != 2
            || tripPlan.RequiresIntersectionPassage)
            throw new InvalidOperationException("A feasible source trip must expose its deterministic outbound route and resource/equipment/energy budget without mutation.");
        if (planner.NodeId != "resource-node" || planner.Energy != 8 || planner.CargoCount != 0
            || remoteSource.RemainingStock != 2)
            throw new InvalidOperationException("Planning a source trip must not move, spend energy, load cargo, or debit source stock.");
        Throws<InvalidOperationException>(() => world.AcquireResource("collector-01", "remote-herbs", 1),
            "a vehicle must be physically co-located with its registered source");
        var unequipped = new Vehicle("unequipped-01", VehicleRole.General, "resource-node", 8, 4, VehicleTool.CargoHandling);
        world.AddVehicle(unequipped);
        Throws<InvalidOperationException>(() => world.AcquireResource("unequipped-01", "world-stone", 1),
            "a vehicle without the source's collection tool must be rejected");
        Throws<InvalidOperationException>(() => world.RegisterResourceSource(remoteSource, "missing-node"),
            "world source registration must reject unknown map nodes");

        var tripProjection = (dynamic)CreateTripPlanningProjection();
        if (tripProjection.worldUnchanged != true || tripProjection.cases.Length != 4
            || tripProjection.cases[0].IsFeasible != true
            || tripProjection.cases[1].HasOutboundEnergy != false
            || tripProjection.cases[2].HasRequiredTools != false
            || tripProjection.cases[3].HasCargoSpace != false)
            throw new InvalidOperationException("Source trip planning must distinguish energy, equipment, and cargo blockers without mutating the world.");

        var controlledIntersection = (dynamic)CreateControlledIntersectionProjection();
        if (controlledIntersection.RequiresIntersectionPassage != true
            || controlledIntersection.IsFeasible != true
            || controlledIntersection.EnergyRequired != 3)
            throw new InvalidOperationException("A feasible source trip through a controlled junction must identify the traffic protocol without treating it as an equipment or energy blocker.");

        // A fixed storage crane transfers exactly one physical block per command.
        var craneWorld = new Simulation();
        craneWorld.Tracks.AddNode(new TrackNode("crane-yard", 0, 0));
        var craneStorage = new Facility("crane-storage", "crane-yard", FacilityKind.Pallet, new Inventory(capacity: 5));
        craneWorld.AddFacility(craneStorage);
        var craneVehicle = new Vehicle("crane-hauler", VehicleRole.Transfer, "crane-yard", 10, 5,
            VehicleTool.CargoHandling);
        craneVehicle.Cargo.Add(ResourceKind.RawOre, 3);
        craneVehicle.Cargo.Add(ResourceKind.BridgeKit, 1);
        craneWorld.AddVehicle(craneVehicle);
        craneWorld.RegisterFacilityCargoCrane("yard-crane", "crane-storage");
        var firstCraneReceipt = craneWorld.UnloadOneBlockWithCrane("yard-crane", "crane-hauler", "pick-place-001");
        if (firstCraneReceipt.Manifest.TotalQuantity != 1
            || craneVehicle.CargoCount != 3 || craneStorage.Stock.TotalQuantity != 1
            || craneWorld.CargoTransfers.Count != 1)
            throw new InvalidOperationException("A crane pick-and-place operation must transfer exactly one physical block and emit one receipt.");
        var replayedCraneReceipt = craneWorld.UnloadOneBlockWithCrane("yard-crane", "crane-hauler", "pick-place-001");
        if (replayedCraneReceipt.Id != firstCraneReceipt.Id
            || craneVehicle.CargoCount != 3 || craneStorage.Stock.TotalQuantity != 1
            || craneWorld.CargoTransfers.Count != 1)
            throw new InvalidOperationException("Replaying a crane operation must return its original receipt without moving a second block.");
        Throws<InvalidOperationException>(() =>
            craneWorld.UnloadOneBlockWithCrane("yard-crane", "another-hauler", "pick-place-001"),
            "a crane operation ID cannot be replayed for a different vehicle");
        Throws<InvalidOperationException>(() =>
            craneWorld.UnloadOneBlockWithCrane("yard-crane", "another-hauler", "pick-place-002"),
            "one crane cannot service another vehicle while its current unloading session is active");
        var craneReceipts = new List<CargoTransferReceipt> { firstCraneReceipt };
        for (var index = 2; index <= 4; index++)
            craneReceipts.Add(craneWorld.UnloadOneBlockWithCrane("yard-crane", "crane-hauler", $"pick-place-{index:D3}"));
        if (craneReceipts.Count != 4 || craneReceipts.Any(receipt => receipt.Manifest.TotalQuantity != 1)
            || craneVehicle.CargoCount != 0 || craneStorage.Stock[ResourceKind.RawOre] != 3
            || craneStorage.Stock[ResourceKind.BridgeKit] != 1 || craneWorld.CargoTransfers.Count != 4)
            throw new InvalidOperationException("A four-block mixed manifest must be placed as four separately receipted crane operations.");
        Throws<InvalidOperationException>(() =>
            craneWorld.UnloadOneBlockWithCrane("yard-crane", "crane-hauler", "pick-place-005"),
            "an empty vehicle must not create a phantom crane transfer");

        var cancelledCraneWorld = new Simulation();
        cancelledCraneWorld.Tracks.AddNode(new TrackNode("cancel-crane-yard", 0, 0));
        cancelledCraneWorld.AddFacility(new Facility("cancel-crane-storage", "cancel-crane-yard",
            FacilityKind.Pallet, new Inventory(capacity: 4)));
        var firstQueuedVehicle = new Vehicle("first-queued-hauler", VehicleRole.Transfer,
            "cancel-crane-yard", 10, 2, VehicleTool.CargoHandling);
        firstQueuedVehicle.Cargo.Add(ResourceKind.RawOre, 2);
        var secondQueuedVehicle = new Vehicle("second-queued-hauler", VehicleRole.Transfer,
            "cancel-crane-yard", 10, 2, VehicleTool.CargoHandling);
        secondQueuedVehicle.Cargo.Add(ResourceKind.BridgeKit, 1);
        cancelledCraneWorld.AddVehicle(firstQueuedVehicle);
        cancelledCraneWorld.AddVehicle(secondQueuedVehicle);
        cancelledCraneWorld.RegisterFacilityCargoCrane("cancel-yard-crane", "cancel-crane-storage");
        cancelledCraneWorld.UnloadOneBlockWithCrane("cancel-yard-crane", firstQueuedVehicle.Id, "cancel-first-pick");
        cancelledCraneWorld.CancelCraneUnload("cancel-yard-crane", firstQueuedVehicle.Id);
        var secondVehicleReceipt = cancelledCraneWorld.UnloadOneBlockWithCrane(
            "cancel-yard-crane", secondQueuedVehicle.Id, "cancel-second-pick");
        if (secondVehicleReceipt.Manifest.TotalQuantity != 1
            || firstQueuedVehicle.CargoCount != 1 || secondQueuedVehicle.CargoCount != 0
            || cancelledCraneWorld.CargoTransfers.Count != 2)
            throw new InvalidOperationException("Explicit crane-session cancellation must release the crane without undoing completed transfers.");

        var blockedCraneWorld = new Simulation();
        blockedCraneWorld.Tracks.AddNode(new TrackNode("blocked-crane-yard", 0, 0));
        var blockedCraneStorage = new Facility("blocked-crane-storage", "blocked-crane-yard",
            FacilityKind.Warehouse, new Inventory(capacity: 1));
        blockedCraneStorage.Stock.Add(ResourceKind.BridgeKit, 1);
        blockedCraneWorld.AddFacility(blockedCraneStorage);
        var blockedCraneVehicle = new Vehicle("blocked-crane-hauler", VehicleRole.Transfer,
            "blocked-crane-yard", 10, 2, VehicleTool.CargoHandling);
        blockedCraneVehicle.Cargo.Add(ResourceKind.RawOre, 1);
        blockedCraneWorld.AddVehicle(blockedCraneVehicle);
        blockedCraneWorld.RegisterFacilityCargoCrane("blocked-yard-crane", "blocked-crane-storage");
        Throws<InvalidOperationException>(() =>
            blockedCraneWorld.UnloadOneBlockWithCrane("blocked-yard-crane", "blocked-crane-hauler", "blocked-pick"),
            "a full receiving store must block the crane before it removes a cargo block");
        if (blockedCraneVehicle.CargoCount != 1 || blockedCraneStorage.Stock.TotalQuantity != 1
            || blockedCraneWorld.CargoTransfers.Count != 0)
            throw new InvalidOperationException("A blocked crane placement must preserve both vehicle cargo and storage inventory.");
        blockedCraneStorage.Stock.Remove(ResourceKind.BridgeKit, 1);
        var resumedCraneReceipt = blockedCraneWorld.UnloadOneBlockWithCrane(
            "blocked-yard-crane", "blocked-crane-hauler", "blocked-pick");
        if (resumedCraneReceipt.Manifest.TotalQuantity != 1 || blockedCraneVehicle.CargoCount != 0
            || blockedCraneStorage.Stock[ResourceKind.RawOre] != 1
            || blockedCraneWorld.CargoTransfers.Count != 1)
            throw new InvalidOperationException("A crane must resume a blocked one-block placement without losing or duplicating the cargo unit.");

        // Storage level is a separate progression contract from mine service capacity.
        var storageTraversal = StorageTraversalProgression.Compositions;
        var expectedTraversal = new[]
        {
            (1, 1, 0, 0, 0), (2, 2, 0, 0, 0), (3, 3, 0, 0, 0),
            (4, 2, 1, 0, 0), (5, 1, 2, 0, 0), (6, 0, 3, 0, 0),
            (7, 0, 4, 0, 0), (8, 0, 5, 0, 0), (9, 0, 6, 0, 0),
            (10, 0, 5, 1, 0), (11, 0, 4, 2, 0), (12, 0, 3, 3, 0),
            (13, 0, 2, 4, 0), (14, 0, 1, 5, 0), (15, 0, 0, 6, 0),
            (16, 0, 0, 6, 3)
        };
        var actualTraversal = storageTraversal.Select(step =>
            (step.UpgradeLevel, step.DirtLanes, step.AsphaltLanes, step.MagLevLanes,
                step.EmptyPlayerPlacedLaneSlots));
        if (!actualTraversal.SequenceEqual(expectedTraversal)
            || storageTraversal.Any(step => step.BuiltLaneCount < 1)
            || storageTraversal[^1].BuiltLaneCount != 6
            || storageTraversal[^1].EmptyPlayerPlacedLaneSlots != 3)
            throw new InvalidOperationException("Storage traversal progression must preserve the owner-defined dirt/asphalt/mag-lev lane ladder and three unbuilt player-placeable slots.");
        Throws<ArgumentOutOfRangeException>(() => StorageTraversalProgression.AtLevel(17),
            "unconfigured storage progression levels must fail closed");

        var admissionWorld = new Simulation();
        admissionWorld.Tracks.AddNode(new TrackNode("admission-source", 0, 0));
        admissionWorld.Tracks.AddNode(new TrackNode("admission-destination", 1, 0));
        admissionWorld.Tracks.Add(new TrackSegment("admission-move", "admission-source", "admission-destination", 1));
        var admissionVehicle = new Vehicle("uncommissioned-built-miner", VehicleRole.Miner, "admission-source", 20, 8,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling | VehicleTool.HandCollection);
        admissionWorld.AddVehicle(admissionVehicle);
        admissionWorld.RegisterBuiltVehicle(admissionVehicle.Id);
        var admissionSourceProfile = new ResourceAcquisitionProfile("admission-loose-ore", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Gather, ResourceCollectionTool.HandCollection, new ResourceCaptureRate(1, 1));
        var admissionSource = new ResourceSource(admissionSourceProfile, 5);
        admissionWorld.RegisterResourceSource(admissionSource, "admission-source");
        var admissionWarehouse = new Facility("admission-warehouse", "admission-source", FacilityKind.Warehouse, new Inventory(10));
        admissionWorld.AddFacility(admissionWarehouse);
        admissionWarehouse.Stock.Add(ResourceKind.RawOre, 2);
        var admissionMine = new Facility("admission-mine-facility", "admission-source", FacilityKind.Mine, new Inventory(10));
        admissionWorld.AddFacility(admissionMine);
        admissionVehicle.Cargo.Add(ResourceKind.RawOre, 1);
        var admissionEvents = admissionWorld.Events.Count;
        var admissionEnergy = admissionVehicle.Energy;
        Throws<InvalidOperationException>(() => admissionWorld.Move(admissionVehicle.Id, ["admission-move"]),
            "a newly built but uncommissioned vehicle cannot receive an operational movement/dispatch command");
        if (admissionVehicle.NodeId != "admission-source" || admissionVehicle.Energy != admissionEnergy)
            throw new InvalidOperationException("Rejected pre-commissioning movement must preserve vehicle position and energy.");
        Throws<InvalidOperationException>(() => admissionWorld.AcquireResource(admissionVehicle.Id, admissionSourceProfile.SourceId, 1),
            "a newly built but uncommissioned vehicle cannot acquire production resources");
        Throws<InvalidOperationException>(() => admissionWorld.Extract(admissionVehicle.Id, admissionMine.Id, ResourceKind.RawOre, 1),
            "a newly built but uncommissioned vehicle cannot extract mine resources");
        Throws<InvalidOperationException>(() => admissionWorld.Load(admissionVehicle.Id, admissionWarehouse.Id, ResourceKind.RawOre, 1),
            "a newly built but uncommissioned vehicle cannot load production cargo");
        Throws<InvalidOperationException>(() => admissionWorld.Unload(admissionVehicle.Id, admissionWarehouse.Id, ResourceKind.RawOre, 1),
            "a newly built but uncommissioned vehicle cannot unload production cargo");
        if (admissionWorld.Events.Count != admissionEvents
            || admissionVehicle.CargoCount != 1
            || admissionSource.RemainingStock != 5)
            throw new InvalidOperationException("Rejected pre-commissioning resource and cargo operations must not mutate world state.");

        var projection = CreateProjection();
        var projectedCases = (dynamic[])projection.GetType().GetProperty("cases")!.GetValue(projection)!;
        if (projectedCases.Length != 3)
            throw new InvalidOperationException("The acquisition exhibit must compare Gather, Harvest, and Mine.");

    }


    public static object CreateWorldProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("quarry-face", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("service-track", 1, 0));
        simulation.Tracks.Add(new TrackSegment("quarry-access", "quarry-face", "service-track", 1));
        var profile = new ResourceAcquisitionProfile("north-quarry-loose-stone", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Gather, ResourceCollectionTool.HandCollection, new ResourceCaptureRate(4, 1));
        var source = new ResourceSource(profile, 8);
        simulation.RegisterResourceSource(source, "quarry-face");
        var vehicle = new Vehicle("yard-collector-01", VehicleRole.General, "quarry-face", 8, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling);
        simulation.AddVehicle(vehicle);

        var firstCapture = simulation.AcquireResource(vehicle.Id, profile.SourceId, 1);
        var blocked = false;
        try { simulation.AcquireResource(vehicle.Id, profile.SourceId, 1); }
        catch (InvalidOperationException) { blocked = true; }
        var stockAfterBlockedAttempt = source.RemainingStock;
        var cargoAtCapacity = vehicle.CargoCount;
        vehicle.Cargo.Remove(ResourceKind.RawOre, vehicle.CargoCount);
        var resumedCapture = simulation.AcquireResource(vehicle.Id, profile.SourceId, 1);

        return new
        {
            schema = "constructorbots.world-resource-acquisition-projection.v1",
            fixture = "registered-track-node-vehicle-cargo-retry",
            evidenceKind = "deterministic-simulation-fixture",
            sourceId = profile.SourceId,
            sourceNode = "quarry-face",
            vehicleId = vehicle.Id,
            equippedTools = vehicle.Tools.ToString(),
            cargoCapacity = vehicle.CargoCapacity,
            stages = new object[]
            {
                new { state = "Captured", quantity = firstCapture, cargo = cargoAtCapacity, sourceRemaining = stockAfterBlockedAttempt + firstCapture },
                new { state = "BlockedAtCapacity", rejected = blocked, cargo = cargoAtCapacity, sourceRemaining = stockAfterBlockedAttempt },
                new { state = "UnloadedAndResumed", quantity = resumedCapture, cargo = vehicle.CargoCount, sourceRemaining = source.RemainingStock }
            },
            eventCount = simulation.Events.Count,
            boundary = "A finite source is registered to a track node and a co-located, correctly equipped vehicle acquires into capacity-limited cargo. The fixture proves a full hold blocks capture and the completed work resumes after unloading. It does not represent a generated map, autonomous route planning, persistent world state, or live telemetry."
        };
    }

    public static object CreateCraneProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("crane-storage-node", 0, 0));
        var storage = new Facility("crane-storage", "crane-storage-node", FacilityKind.Warehouse,
            new Inventory(capacity: 8));
        simulation.AddFacility(storage);
        var vehicle = new Vehicle("crane-delivery-vehicle", VehicleRole.Transfer,
            "crane-storage-node", 12, 4, VehicleTool.CargoHandling);
        vehicle.Cargo.Add(ResourceKind.RawOre, 4);
        simulation.AddVehicle(vehicle);
        simulation.RegisterFacilityCargoCrane("storage-crane-01", storage.Id);

        var stages = new List<object>();
        for (var index = 1; index <= 4; index++)
        {
            var receipt = simulation.UnloadOneBlockWithCrane(
                "storage-crane-01", vehicle.Id, $"crane-pick-place-{index:D3}");
            var resource = receipt.Manifest.Items.Single().Key;
            stages.Add(new
            {
                step = index,
                resource = resource.ToString(),
                quantity = receipt.Manifest.TotalQuantity,
                receiptId = receipt.Id,
                vehicleCargoRemaining = vehicle.CargoCount,
                storageQuantity = storage.Stock.TotalQuantity
            });
        }

        return new
        {
            schema = "constructorbots.crane-unloading-projection.v1",
            fixture = "four-block-one-receipt-per-pick-place",
            evidenceKind = "deterministic-simulation-fixture",
            craneId = "storage-crane-01",
            vehicleId = vehicle.Id,
            storageId = storage.Id,
            transferReceiptCount = simulation.CargoTransfers.Count,
            stages,
            finalVehicleCargo = vehicle.CargoCount,
            finalStorageRawOre = storage.Stock[ResourceKind.RawOre],
            boundary = "Each crane step commits exactly one unit through the existing cargo transfer authority and emits its own receipt. This is a deterministic fixture, not a live crane animation, persistent fleet scheduler, or real-time world."
        };
    }

    public static object CreateStorageTraversalProgressionProjection() => new
    {
        schema = "constructorbots.storage-traversal-progression.v1",
        fixture = "owner-authored-storage-upgrade-ladder",
        evidenceKind = "owner-authored-progression-configuration",
        compositions = StorageTraversalProgression.Compositions.Select(step => new
        {
            upgradeLevel = step.UpgradeLevel,
            dirtLanes = step.DirtLanes,
            asphaltLanes = step.AsphaltLanes,
            magLevLanes = step.MagLevLanes,
            builtLaneCount = step.BuiltLaneCount,
            emptyPlayerPlacedLaneSlots = step.EmptyPlayerPlacedLaneSlots
        }).ToArray(),
        boundary = "This is the owner-authored progression configuration only. Storage upgrades do not yet construct or upgrade roads, edit player routes, place the three empty slots, or establish Physics feasibility."
    };

    public static object CreateTripPlanningProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("yard-gate", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("east-switch", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("quarry-face", 5, 0));
        simulation.Tracks.Add(new TrackSegment("yard-to-switch", "yard-gate", "east-switch", 2));
        simulation.Tracks.Add(new TrackSegment("switch-to-quarry", "east-switch", "quarry-face", 3));
        var profile = new ResourceAcquisitionProfile("quarry-timber", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Harvest, ResourceCollectionTool.HarvestingImplement,
            new ResourceCaptureRate(2, 2));
        var source = new ResourceSource(profile, 12);
        simulation.RegisterResourceSource(source, "quarry-face");
        simulation.AddVehicle(new Vehicle("yard-harvester", VehicleRole.General, "yard-gate", 8, 6,
            VehicleTool.HarvestingImplement | VehicleTool.CargoHandling));
        simulation.AddVehicle(new Vehicle("low-battery-hauler", VehicleRole.General, "yard-gate", 3, 6,
            VehicleTool.HarvestingImplement | VehicleTool.CargoHandling));
        simulation.AddVehicle(new Vehicle("unequipped-hauler", VehicleRole.General, "yard-gate", 8, 6,
            VehicleTool.HandCollection | VehicleTool.CargoHandling));
        simulation.AddVehicle(new Vehicle("full-hold-hauler", VehicleRole.General, "yard-gate", 8, 2,
            VehicleTool.HarvestingImplement | VehicleTool.CargoHandling));
        simulation.Vehicles["full-hold-hauler"].Cargo.Add(ResourceKind.BridgeKit, 2);

        var plans = new[]
        {
            simulation.PlanResourceSourceTrip("yard-harvester", profile.SourceId),
            simulation.PlanResourceSourceTrip("low-battery-hauler", profile.SourceId),
            simulation.PlanResourceSourceTrip("unequipped-hauler", profile.SourceId),
            simulation.PlanResourceSourceTrip("full-hold-hauler", profile.SourceId)
        };
        var ids = new[] { "feasible", "insufficient-energy", "missing-tool", "full-cargo" };
        return new
        {
            schema = "constructorbots.resource-source-trip-plan.v1",
            fixture = "two-segment-quarry-outbound-feasibility",
            evidenceKind = "deterministic-simulation-fixture",
            sourceId = profile.SourceId,
            sourceNode = "quarry-face",
            routeEnergy = 5,
            cases = plans.Select((plan, index) => new
            {
                id = ids[index],
                plan.VehicleId,
                plan.StartNodeId,
                plan.SourceNodeId,
                segmentIds = plan.SegmentIds,
                plan.EnergyRequired,
                plan.EnergyAvailable,
                plan.FreeCargoCapacity,
                plan.SourceRemainingStock,
                requiredTool = plan.RequiredTool.ToString(),
                equippedTools = plan.EquippedTools.ToString(),
                plan.HasRequiredTools,
                plan.HasCargoSpace,
                plan.HasSourceStock,
                plan.HasOutboundEnergy,
                plan.RequiresIntersectionPassage,
                plan.IsFeasible
            }).ToArray(),
            controlledIntersection = CreateControlledIntersectionProjection(),
            worldUnchanged = simulation.Vehicles["yard-harvester"].NodeId == "yard-gate"
                && simulation.Vehicles["yard-harvester"].Energy == 8
                && source.RemainingStock == 12,
            boundary = "The plan uses the lowest-energy open route and checks outbound energy, collection plus cargo tools, free cargo capacity, and finite source stock. It is a read-only outbound feasibility snapshot, not autonomous dispatch, traffic reservation, return-route assurance, or live telemetry."
        };
    }

    public static object CreateControlledIntersectionProjection()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("yard-gate", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("crossroads", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("quarry-face", 2, 0));
        simulation.Tracks.AddNode(new TrackNode("service-spur", 1, 1));
        simulation.Tracks.Add(new TrackSegment("yard-approach", "yard-gate", "crossroads", 1));
        simulation.Tracks.Add(new TrackSegment("quarry-approach", "crossroads", "quarry-face", 2));
        simulation.Tracks.Add(new TrackSegment("service-approach", "crossroads", "service-spur", 2));
        simulation.RegisterAtGradeIntersection("yard-crossroads", "crossroads",
            ["yard-approach"], ["quarry-approach", "service-approach"], traversalTicks: 2);

        var profile = new ResourceAcquisitionProfile("crossroads-quarry-stone", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Gather, ResourceCollectionTool.HandCollection,
            new ResourceCaptureRate(2, 1));
        var source = new ResourceSource(profile, 6);
        simulation.RegisterResourceSource(source, "quarry-face");
        var vehicle = new Vehicle("crossroads-planner", VehicleRole.General, "yard-gate", 8, 4,
            VehicleTool.HandCollection | VehicleTool.CargoHandling);
        simulation.AddVehicle(vehicle);

        var plan = simulation.PlanResourceSourceTrip(vehicle.Id, profile.SourceId);
        return new
        {
            schema = "constructorbots.controlled-intersection-trip-planning.v1",
            fixture = "registered-three-approach-quarry-crossing",
            evidenceKind = "deterministic-simulation-fixture",
            plan.VehicleId,
            plan.SourceId,
            plan.StartNodeId,
            plan.SourceNodeId,
            segmentIds = plan.SegmentIds,
            plan.EnergyRequired,
            plan.EnergyAvailable,
            plan.RequiresIntersectionPassage,
            plan.IsFeasible,
            reservationProtocol = "RequestIntersectionPassage + AdvanceTrafficTick",
            worldUnchanged = vehicle.NodeId == "yard-gate" && vehicle.Energy == 8
                && vehicle.CargoCount == 0 && source.RemainingStock == 6,
            boundary = "This fixture proves route planning identifies a registered controlled junction. It does not request a reservation, move the vehicle, or execute a logistics order."
        };
    }

    public static object CreateProjection()
    {
        static object CaptureCase(
            string sourceId,
            ResourceAcquisitionMethod method,
            ResourceCollectionTool tool,
            int unitsPerCycle,
            int ticksPerCycle,
            int initialStock)
        {
            var profile = new ResourceAcquisitionProfile(
                sourceId, ResourceKind.RawOre, method, tool,
                new ResourceCaptureRate(unitsPerCycle, ticksPerCycle));
            var source = new ResourceSource(profile, initialStock);
            var inventory = new Inventory();
            var job = new ResourceAcquisitionJob(source, inventory, tool);
            var captured = job.Advance(ticksPerCycle);
            return new
            {
                sourceId,
                method = method.ToString(),
                tool = tool.ToString(),
                unitsPerWorkCycle = unitsPerCycle,
                workTicksPerCycle = ticksPerCycle,
                elapsedTicks = ticksPerCycle,
                captured,
                remainingSourceStock = source.RemainingStock,
                destinationInventory = inventory[ResourceKind.RawOre]
            };
        }

        var cases = new[]
        {
            CaptureCase("loose-stone", ResourceAcquisitionMethod.Gather,
                ResourceCollectionTool.HandCollection, 6, 1, 10),
            CaptureCase("managed-timber", ResourceAcquisitionMethod.Harvest,
                ResourceCollectionTool.HarvestingImplement, 3, 2, 10),
            CaptureCase("embedded-ore", ResourceAcquisitionMethod.Mine,
                ResourceCollectionTool.MiningDrill, 2, 4, 5)
        };
        return new
        {
            schema = "constructorbots.resource-acquisition-projection.v1",
            fixture = "three-method-finite-source-capture-comparison",
            evidenceKind = "deterministic-simulation-fixture",
            cases,
            boundary = "Finite source reserves and tick-stepped capture are implemented. Rates and source quantities are illustrative scenario data; no regrowth, source-grade model, or live-world telemetry is represented."
        };
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
