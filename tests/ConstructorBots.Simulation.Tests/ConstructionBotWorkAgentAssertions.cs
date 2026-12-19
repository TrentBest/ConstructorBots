using ConstructorBots.Experience;
using ConstructorBots.Simulation;
using TheSingularityWorkshop.FSM_API;

internal static class ConstructionBotWorkAgentAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"FAIL: construction bot work agent: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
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

    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("bot-factory", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("bot-site", 1, 0));
        simulation.Tracks.Add(new TrackSegment("bot-factory-to-site", "bot-factory", "bot-site", 1));

        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.BridgeKit, 1);
        var siteStock = new Inventory();
        siteStock.Add(ResourceKind.RawOre, 1);
        simulation.AddFacility(new Facility("bot-site", "bot-site", FacilityKind.Warehouse, siteStock));
        simulation.Design.Place(new DesignElement(
            "bot-worksite-plan",
            "constructorbots.worksite.v1",
            0, 0, 3, 2,
            ["material-in", "power-out"]));

        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("bot-factory", "bot-factory", factoryStock));
        construction.RegisterArchetype(new ConstructionArchetypeSpecification(
            "constructorbots.worksite.v1",
            FacilityKind.Refinery,
            new Dictionary<ConstructionUnitKind, int>
            {
                [ConstructionUnitKind.ConstructionBot] = 1
            },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.RawOre] = 3
            },
            WorkRequired: 2));

        var project = construction.CreateProjectFromDesign(
            "bot-worksite-project",
            "bot-worksite-plan",
            "bot-site");

        using var agent = new ConstructionBotWorkAgent(construction, project.Id, workUnitsPerTick: 1);
        Check(agent.CurrentState == "WaitingForWork",
            "the agent starts in a reusable FSM_API waiting state");
        Throws<ArgumentOutOfRangeException>(
            () => new ConstructionBotWorkAgent(construction, project.Id, workUnitsPerTick: 0),
            "invalid work cadence is rejected before a handle is registered");

        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        Check(agent.Snapshot().ProjectState == ConstructionProjectState.AwaitingApproval,
            "the FSM agent waits for explicit owner approval instead of bypassing the project gate");

        construction.ApproveProject(project.Id);
        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        Check(agent.Snapshot().ProjectState == ConstructionProjectState.WaitingForEquipment,
            "the real ConstructionSystem reports missing commissioned equipment");

        var bot = construction.ManufactureUnit(
            "bot-factory",
            "constructor-bot-01",
            ConstructionUnitKind.ConstructionBot,
            batteryCapacity: 10,
            cargoCapacity: 1,
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.BridgeKit] = 1
            });
        var commissioningReceipt = construction
            .BeginUnitCommissioning(bot.VehicleId, ["bot-factory-to-site"])
            .Complete();
        construction.CommissionUnit(commissioningReceipt);

        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        Check(agent.Snapshot().ProjectState == ConstructionProjectState.WaitingForMaterials,
            "the agent waits when the commissioned bot is at site but the material manifest is short");

        siteStock.Add(ResourceKind.RawOre, 2);
        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        var firstWork = agent.Snapshot();
        Check(firstWork.AgentState == "Working"
            && firstWork.ProjectState == ConstructionProjectState.InProgress
            && firstWork.WorkCompleted == 1,
            "the FSM agent advances one real unit of ConstructionSystem work after equipment and materials are available");
        Check(firstWork.AssignedUnitIds.Contains("constructor-bot-01")
            && firstWork.ConstructionBotVehicleIds.SequenceEqual(["constructor-bot-01"]),
            "the visual binding can identify the actual Simulation-commissioned ConstructionBot vehicle");

        FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup);
        var completed = agent.Snapshot();
        Check(completed.AgentState == "Completed"
            && completed.ProjectState == ConstructionProjectState.WorkComplete
            && completed.WorkCompleted == completed.WorkRequired,
            "the FSM agent reaches a terminal completed state only when the Simulation project completes");
        Check(siteStock[ResourceKind.RawOre] == 0,
            "the authoritative Simulation commits the exact required material manifest once");

        var craneOnlyProject = construction.CreateProject(
            "crane-only-project",
            "bot-worksite-plan",
            "bot-site",
            new Dictionary<ConstructionUnitKind, int>
            {
                [ConstructionUnitKind.Crane] = 1
            },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.RawOre] = 1
            },
            workRequired: 1);
        Throws<InvalidOperationException>(
            () => new ConstructionBotWorkAgent(construction, craneOnlyProject.Id),
            "the bot work agent refuses a project that does not declare a ConstructionBot requirement");

        Console.WriteLine("Construction bot work: FSM_API waits for approval/equipment/materials, advances real project work, binds the commissioned bot ID, and completes only on Simulation truth.");
    }
}
