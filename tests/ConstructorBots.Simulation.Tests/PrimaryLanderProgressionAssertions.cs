using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class PrimaryLanderProgressionAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("lander-node", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("lander-commissioning-node", 1, 0));
        simulation.Tracks.Add(new TrackSegment("lander-commissioning-out", "lander-node", "lander-commissioning-node", 1));
        simulation.Tracks.Add(new TrackSegment("lander-commissioning-return", "lander-commissioning-node", "lander-node", 1));
        simulation.AddFacility(new Facility("primary-lander-facility", "lander-node", FacilityKind.Warehouse, new Inventory()));
        var starterRefineryStock = new Inventory(capacity: 10);
        starterRefineryStock.Add(ResourceKind.RawOre, 10);
        simulation.AddFacility(new Facility("primary-lander-refinery", "lander-node", FacilityKind.Refinery, starterRefineryStock));
        simulation.Design.Place(new DesignElement("lander-module-plan", "lander.module.installation", 0, 0, 1, 1, ["module-bay"]));

        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("lander-factory", "lander-node", new Inventory()));
        construction.Factories["lander-factory"].Stock.Add(ResourceKind.RawOre, 20);

        var system = new PrimaryLanderSystem(simulation, construction);
        system.RegisterModuleDefinition(new PrimaryLanderModuleDefinition("output-tier-2", PrimaryLanderModuleAxis.Output, 2, outputBatchMultiplier: 2));
        system.RegisterModuleDefinition(new PrimaryLanderModuleDefinition("output-tier-3-regression", PrimaryLanderModuleAxis.Output, 3, outputBatchMultiplier: 1));
        system.RegisterModuleDefinition(new PrimaryLanderModuleDefinition("acquisition-tier-2", PrimaryLanderModuleAxis.Acquisition, 2, acquisitionUnitsPerWorkCycleMultiplier: 2));
        system.RegisterModuleDefinition(new PrimaryLanderModuleDefinition("overcommand-tier-1", PrimaryLanderModuleAxis.Overcommand, 1, additionalCommandCapacity: 3));

        var lander = system.RegisterLander("primary-lander", "primary-lander-facility",
            baseOutputBatchMultiplier: 1, baseAcquisitionUnitsPerWorkCycleMultiplier: 1, baseCommandCapacity: 2,
            [
                new PrimaryLanderModuleBay("output-bay", [PrimaryLanderModuleAxis.Output]),
                new PrimaryLanderModuleBay("acquisition-bay", [PrimaryLanderModuleAxis.Acquisition]),
                new PrimaryLanderModuleBay("command-bay", [PrimaryLanderModuleAxis.Overcommand])
            ]);

        simulation.Tracks.AddNode(new TrackNode("second-lander-node", 10, 0));
        simulation.AddFacility(new Facility("second-lander-facility", "second-lander-node", FacilityKind.Warehouse, new Inventory()));
        var secondLander = system.RegisterLander("second-lander", "second-lander-facility",
            baseOutputBatchMultiplier: 1, baseAcquisitionUnitsPerWorkCycleMultiplier: 1, baseCommandCapacity: 2,
            [new PrimaryLanderModuleBay("second-command-bay", [PrimaryLanderModuleAxis.Overcommand])]);

        system.RegisterStarterRefinery(lander.Id, "primary-lander-refinery",
            new Recipe(
                new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 },
                new Dictionary<ResourceKind, int> { [ResourceKind.RefinedAlloy] = 1 },
                new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 }));

        var initial = system.CaptureCapabilities(lander.Id);
        Assert(initial.Revision == 0 && initial.OutputBatchMultiplier == 1
            && initial.AcquisitionUnitsPerWorkCycleMultiplier == 1
            && initial.ActiveConstructionBotCommandCapacity == 2
            && initial.InstalledModules.Count == 0,
            "a newly registered lander exposes its scenario-authored base capability snapshot");

        var refineryBatch = system.ProcessStarterRefineryBatch(lander.Id, "lander-refinery-batch-1");
        Assert(!refineryBatch.IsReplay && refineryBatch.Batches == 1
            && refineryBatch.InputsConsumed[ResourceKind.RawOre] == 2
            && refineryBatch.OutputsProduced[ResourceKind.RefinedAlloy] == 1
            && refineryBatch.OutputsProduced[ResourceKind.BridgeKit] == 1
            && starterRefineryStock[ResourceKind.RawOre] == 8
            && starterRefineryStock[ResourceKind.RefinedAlloy] == 1
            && starterRefineryStock[ResourceKind.BridgeKit] == 1,
            "the registered starter refinery transforms its explicit recipe and records primary output plus byproduct");
        var refineryReplay = system.ProcessStarterRefineryBatch(lander.Id, "lander-refinery-batch-1");
        Assert(refineryReplay.IsReplay && starterRefineryStock[ResourceKind.RawOre] == 8
            && starterRefineryStock[ResourceKind.RefinedAlloy] == 1
            && starterRefineryStock[ResourceKind.BridgeKit] == 1,
            "an identical starter-refinery operation retry does not consume or produce inventory twice");
        AssertThrows<InvalidOperationException>(
            () => system.ProcessStarterRefineryBatch(lander.Id, "lander-refinery-batch-1", batches: 2),
            "a starter-refinery operation ID cannot be reused with a different batch count");
        AssertThrows<InvalidOperationException>(
            () => system.ProcessStarterRefineryBatch(lander.Id, "lander-refinery-insufficient", batches: 100),
            "starter refinery refuses a batch whose aggregate recipe inputs exceed available stock");
        Assert(starterRefineryStock[ResourceKind.RawOre] == 8
            && starterRefineryStock[ResourceKind.RefinedAlloy] == 1
            && starterRefineryStock[ResourceKind.BridgeKit] == 1,
            "a rejected starter-refinery batch leaves all inventory unchanged");

        var blockedProject = CreateProject("blocked-install", "blocked-bot");
        AssertThrows<InvalidOperationException>(
            () => system.InstallModule(lander.Id, "output-bay", "output-tier-2", blockedProject.Id),
            "an unapproved and unfinished project cannot install a lander module");

        var baseBatch = system.ManufactureConstructionBots(lander.Id, "lander-factory", "lander-output-base-batch",
            ["starter-constructor-base"], batteryCapacity: 12, cargoCapacity: 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 });
        Assert(!baseBatch.IsReplay && baseBatch.VehicleIds.SequenceEqual(["starter-constructor-base"])
            && construction.Units.ContainsKey("starter-constructor-base"),
            "the base lander manufactures exactly one constructor bot per command at its 1x output multiplier");

        var starterOre = new ResourceSource(
            new ResourceAcquisitionProfile("starter-ore", ResourceKind.RawOre,
                ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
                new ResourceCaptureRate(unitsPerWorkCycle: 2, workTicksPerCycle: 1)),
            initialStock: 10);
        system.RegisterAcquisitionSource(lander.Id, starterOre);
        var baseAcquisitionInventory = new Inventory(capacity: 20);
        var baseAcquisitionJob = system.CreateAcquisitionJob(lander.Id, "starter-ore",
            baseAcquisitionInventory, ResourceCollectionTool.MiningDrill);
        Assert(baseAcquisitionJob.UnitsPerWorkCycleMultiplier == 1
            && baseAcquisitionJob.Advance(1) == 2
            && starterOre.RemainingStock == 8
            && baseAcquisitionInventory[ResourceKind.RawOre] == 2,
            "the base lander captures the source profile's declared two units per completed work cycle");

        var outputProject = CompleteProject("output-install", "output-bot");
        var output = system.InstallModule(lander.Id, "output-bay", "output-tier-2", outputProject.Id);
        Assert(output.Axis == PrimaryLanderModuleAxis.Output && output.Tier == 2,
            "a completed project installs its declared output specialization");
        Assert(ReferenceEquals(output, system.InstallModule(lander.Id, "output-bay", "output-tier-2", outputProject.Id)),
            "replaying the same project installation returns the original installed module");
        var regressingOutputProject = CompleteProject("output-regression-install", "output-regression-bot");
        AssertThrows<InvalidOperationException>(
            () => system.InstallModule(lander.Id, "output-bay", "output-tier-3-regression", regressingOutputProject.Id),
            "a higher nominal tier cannot reduce the effective output capability");
        Assert(system.CaptureCapabilities(lander.Id).Revision == 1,
            "a capability-regressing tier leaves the installed module and revision unchanged");

        var afterOutput = system.CaptureCapabilities(lander.Id);
        Assert(afterOutput.Revision == 1 && afterOutput.OutputBatchMultiplier == 2
            && afterOutput.AcquisitionUnitsPerWorkCycleMultiplier == 1
            && afterOutput.ActiveConstructionBotCommandCapacity == 2,
            "output specialization changes only the output capability and advances the lander revision");

        var stockBeforeBatch = construction.Factories["lander-factory"].Stock[ResourceKind.RawOre];
        var outputBatch = system.ManufactureConstructionBots(lander.Id, "lander-factory", "lander-output-batch-1",
            ["starter-constructor-b", "starter-constructor-a"], batteryCapacity: 12, cargoCapacity: 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 });
        Assert(!outputBatch.IsReplay && outputBatch.VehicleIds.SequenceEqual(["starter-constructor-a", "starter-constructor-b"])
            && outputBatch.VehicleIds.All(id => construction.Units.ContainsKey(id)
                && construction.Units[id].Kind == ConstructionUnitKind.ConstructionBot),
            "the installed 2x output module manufactures exactly two constructor bots in stable ID order");
        Assert(construction.Factories["lander-factory"].Stock[ResourceKind.RawOre] == stockBeforeBatch - 4,
            "a two-unit batch consumes the configured per-unit recipe exactly twice");

        Assert(system.ActiveConstructionBotIds(lander.Id).Count == 0,
            "manufacturing constructor bots does not automatically consume active command slots");
        AssertThrows<InvalidOperationException>(() => system.AssignConstructionBot(lander.Id, "starter-constructor-base"),
            "a manufactured but uncommissioned constructor bot cannot receive active command authority");
        CommissionBot("starter-constructor-base");
        system.AssignConstructionBot(lander.Id, "starter-constructor-base");
        CommissionBot("starter-constructor-a");
        system.AssignConstructionBot(lander.Id, "starter-constructor-a");
        Assert(system.ActiveConstructionBotIds(lander.Id).SequenceEqual(["starter-constructor-a", "starter-constructor-base"]),
            "active command assignments are tracked in stable vehicle-ID order");
        AssertThrows<InvalidOperationException>(
            () => system.AssignConstructionBot(secondLander.Id, "starter-constructor-base"),
            "one manufactured construction bot cannot be actively commanded by two different landers");
        Assert(system.ActiveConstructionBotIds(secondLander.Id).Count == 0,
            "a rejected cross-lander assignment leaves the second lander's roster unchanged");
        CommissionBot("starter-constructor-b");
        AssertThrows<InvalidOperationException>(
            () => system.AssignConstructionBot(lander.Id, "starter-constructor-b"),
            "the base command ceiling rejects a third commissioned active bot even when it has been manufactured");
        Assert(system.ReleaseConstructionBot(lander.Id, "starter-constructor-base")
            && !system.ReleaseConstructionBot(lander.Id, "starter-constructor-base"),
            "releasing an active bot returns one slot and repeated release is harmless");
        system.AssignConstructionBot(lander.Id, "starter-constructor-b");
        Assert(system.ActiveConstructionBotIds(lander.Id).SequenceEqual(["starter-constructor-a", "starter-constructor-b"]),
            "a released command slot can be assigned to another already-manufactured bot");
        AssertThrows<InvalidOperationException>(
            () => system.AssignConstructionBot(lander.Id, "not-a-manufactured-bot"),
            "active command authority rejects identities that are not registered construction bots");
        var stockAfterBatch = construction.Factories["lander-factory"].Stock[ResourceKind.RawOre];
        var replayedBatch = system.ManufactureConstructionBots(lander.Id, "lander-factory", "lander-output-batch-1",
            ["starter-constructor-a", "starter-constructor-b"], batteryCapacity: 12, cargoCapacity: 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 });
        Assert(replayedBatch.IsReplay && construction.Factories["lander-factory"].Stock[ResourceKind.RawOre] == stockAfterBatch
            && construction.Units.ContainsKey("starter-constructor-a") && construction.Units.ContainsKey("starter-constructor-b") && construction.Units.Values.Count(unit => unit.VehicleId is "starter-constructor-a" or "starter-constructor-b") == 2,
            "an identical batch retry returns a replay receipt without consuming stock or duplicating units");
        AssertThrows<InvalidOperationException>(() => system.ManufactureConstructionBots(lander.Id, "lander-factory",
            "lander-output-batch-1", ["different-a", "different-b"], 12, 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2 }),
            "a manufacture operation ID cannot be reused with a different payload");
        AssertThrows<InvalidOperationException>(() => system.ManufactureConstructionBots(lander.Id, "lander-factory",
            "lander-output-wrong-count", ["only-one"], 12, 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 }),
            "the output multiplier requires the exact configured number of constructor-bot IDs");
        AssertThrows<InvalidOperationException>(() => system.ManufactureConstructionBots(lander.Id, "lander-factory",
            "lander-output-insufficient-stock", ["unmade-a", "unmade-b"], 12, 3,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 100 }),
            "insufficient aggregate recipe stock rejects the complete batch");
        Assert(construction.Factories["lander-factory"].Stock[ResourceKind.RawOre] == stockAfterBatch
            && !construction.Units.ContainsKey("unmade-a") && !construction.Units.ContainsKey("unmade-b"),
            "a rejected batch leaves all factory stock and unit identities unchanged");

        var acquisitionProject = CompleteProject("acquisition-install", "acquisition-bot");
        system.InstallModule(lander.Id, "acquisition-bay", "acquisition-tier-2", acquisitionProject.Id);
        var afterAcquisition = system.CaptureCapabilities(lander.Id);
        Assert(afterAcquisition.Revision == 2 && afterAcquisition.OutputBatchMultiplier == 2
            && afterAcquisition.AcquisitionUnitsPerWorkCycleMultiplier == 2
            && afterAcquisition.ActiveConstructionBotCommandCapacity == 2,
            "acquisition specialization composes independently without changing output or command capacity");

        var upgradedAcquisitionInventory = new Inventory(capacity: 20);
        var upgradedAcquisitionJob = system.CreateAcquisitionJob(lander.Id, "starter-ore",
            upgradedAcquisitionInventory, ResourceCollectionTool.MiningDrill);
        Assert(upgradedAcquisitionJob.UnitsPerWorkCycleMultiplier == 2
            && upgradedAcquisitionJob.Advance(1) == 4
            && starterOre.RemainingStock == 4
            && upgradedAcquisitionInventory[ResourceKind.RawOre] == 4
            && baseAcquisitionInventory[ResourceKind.RawOre] + upgradedAcquisitionInventory[ResourceKind.RawOre] == 6,
            "the installed acquisition module doubles selected-source capture while conserving finite stock");

        AssertThrows<InvalidOperationException>(
            () => system.CreateAcquisitionJob(lander.Id, "unregistered-source",
                new Inventory(), ResourceCollectionTool.MiningDrill),
            "a lander cannot apply its acquisition multiplier to a source it has not explicitly registered");
        AssertThrows<InvalidOperationException>(
            () => system.CreateAcquisitionJob(lander.Id, "starter-ore",
                new Inventory(), ResourceCollectionTool.HandCollection),
            "the acquisition multiplier cannot bypass the source's required mining drill");

        var constrainedOre = new ResourceSource(
            new ResourceAcquisitionProfile("constrained-ore", ResourceKind.RawOre,
                ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
                new ResourceCaptureRate(unitsPerWorkCycle: 2, workTicksPerCycle: 1)),
            initialStock: 5);
        system.RegisterAcquisitionSource(lander.Id, constrainedOre);
        var constrainedInventory = new Inventory(capacity: 3);
        var constrainedJob = system.CreateAcquisitionJob(lander.Id, "constrained-ore",
            constrainedInventory, ResourceCollectionTool.MiningDrill);
        AssertThrows<InvalidOperationException>(() => constrainedJob.Advance(1),
            "an upgraded capture cycle must still respect destination inventory capacity");
        Assert(constrainedOre.RemainingStock == 5 && constrainedInventory.TotalQuantity == 0
            && constrainedJob.WorkTicksIntoCycle == 1 && constrainedJob.TotalCaptured == 0,
            "a blocked upgraded capture preserves finite source stock and the completed work-cycle for safe retry");

        var commandProject = CompleteProject("command-install", "command-bot");
        system.InstallModule(lander.Id, "command-bay", "overcommand-tier-1", commandProject.Id);
        var final = system.CaptureCapabilities(lander.Id);
        Assert(final.Revision == 3 && final.OutputBatchMultiplier == 2
            && final.AcquisitionUnitsPerWorkCycleMultiplier == 2
            && final.ActiveConstructionBotCommandCapacity == 5
            && final.InstalledModules.Count == 3,
            "overcommand specialization changes only the active command ceiling while preserving the other axes");
        system.AssignConstructionBot(lander.Id, "starter-constructor-base");
        Assert(system.ActiveConstructionBotIds(lander.Id).Count == 3
            && system.ActiveConstructionBotIds(lander.Id).Contains("starter-constructor-base"),
            "installing the overcommand module raises admission capacity without disturbing existing assignments");

        AssertThrows<InvalidOperationException>(
            () => system.InstallModule(lander.Id, "output-bay", "output-tier-2", acquisitionProject.Id),
            "one completed construction project cannot be reused to install another module");
        AssertThrows<InvalidOperationException>(
            () => system.InstallModule(lander.Id, "command-bay", "output-tier-2", CompleteProject("wrong-bay", "wrong-bay-bot").Id),
            "a module cannot be installed into a bay that rejects its specialization axis");
        Assert(lander.Revision == 3 && final.InstalledModules.Count == 3,
            "rejected module installations leave the lander revision and installed module set unchanged");

        void CommissionBot(string botId)
        {
            var receipt = construction.BeginUnitCommissioning(botId,
                ["lander-commissioning-out", "lander-commissioning-return"]).Complete();
            construction.CommissionUnit(receipt);
        }

        ConstructionProject CreateProject(string projectId, string botId)
        {
            _ = construction.ManufactureUnit("lander-factory", botId, ConstructionUnitKind.ConstructionBot,
                batteryCapacity: 10, cargoCapacity: 2,
                new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 });
            CommissionBot(botId);
            var project = construction.CreateProject(projectId, "lander-module-plan", "primary-lander-facility",
                new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.ConstructionBot] = 1 },
                new Dictionary<ResourceKind, int>(), workRequired: 1);
            return project;
        }

        ConstructionProject CompleteProject(string projectId, string botId)
        {
            var project = CreateProject(projectId, botId);
            construction.ApproveProject(project.Id);
            construction.Advance(project.Id, 1);
            Assert(project.State == ConstructionProjectState.WorkComplete,
                $"construction project {projectId} must pass the existing approval, equipment, material, and work gates");
            return project;
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void AssertThrows<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
