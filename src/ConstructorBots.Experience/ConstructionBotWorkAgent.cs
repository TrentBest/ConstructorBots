using ConstructorBots.Simulation;
using TheSingularityWorkshop.FSM_API;

namespace ConstructorBots.Experience;

/// <summary>
/// FSM_API-backed work coordinator for a real ConstructionSystem project whose manifest
/// requires at least one ConstructionBot. ConstructionSystem remains authoritative for
/// equipment selection, crew reservation, material commitment, and work completion.
/// </summary>
public sealed class ConstructionBotWorkAgent : IDisposable
{
    public const string ProcessingGroup = "ConstructorBots.ConstructionCrews";
    public const string StateMachineName = "ConstructorBots.ConstructionBotWork";

    private const string WaitingForWorkState = "WaitingForWork";
    private const string WorkingState = "Working";
    private const string CompletedState = "Completed";
    private const string FailedState = "Failed";

    private readonly WorkContext _context;
    private readonly FSMHandle _handle;
    private bool _disposed;

    public ConstructionBotWorkAgent(
        ConstructionSystem construction,
        string projectId,
        int workUnitsPerTick = 1)
    {
        ArgumentNullException.ThrowIfNull(construction);
        if (string.IsNullOrWhiteSpace(projectId))
            throw new ArgumentException("A construction project ID is required.", nameof(projectId));
        if (workUnitsPerTick is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(workUnitsPerTick), "Work units per simulation tick must be between 1 and 100.");
        if (!construction.Projects.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown construction project {projectId}.");
        if (!project.RequiredUnits.TryGetValue(ConstructionUnitKind.ConstructionBot, out var requiredBots)
            || requiredBots < 1)
        {
            throw new InvalidOperationException(
                $"Construction project {projectId} does not require a ConstructionBot crew member.");
        }

        ProjectId = projectId;
        _context = new WorkContext(construction, projectId, workUnitsPerTick, project.State);
        EnsureStateMachineDefinition();
        _handle = FsmApi.Create.CreateInstance(StateMachineName, _context, ProcessingGroup);
    }

    public string ProjectId { get; }
    public string CurrentState => _handle.CurrentState;
    public bool IsDisposed => _disposed;

    /// <summary>
    /// Captures the current Simulation-owned project state and the exact ConstructionBot
    /// vehicle IDs assigned by ConstructionSystem. No visual or work result is fabricated here.
    /// </summary>
    public ConstructionBotWorkSnapshot Snapshot()
    {
        ThrowIfDisposed();
        var project = _context.Construction.Projects[ProjectId];
        var assigned = project.AssignedUnitIds.ToArray();
        var botIds = assigned
            .Where(id => _context.Construction.Units.TryGetValue(id, out var unit)
                && unit.Kind == ConstructionUnitKind.ConstructionBot)
            .ToArray();

        return new ConstructionBotWorkSnapshot(
            CurrentState,
            project.State,
            project.WorkCompleted,
            project.WorkRequired,
            assigned,
            botIds,
            _context.FailureMessage);
    }

    /// <summary>
    /// Destroys this agent's retained FSM_API handle. The host must serialize this with
    /// updates to the shared processing group on the same host thread.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _context.IsValid = false;
        FsmApi.Interaction.DestroyInstance(_handle);
        _disposed = true;
    }

    private static void EnsureStateMachineDefinition()
    {
        if (FsmApi.Interaction.Exists(StateMachineName, ProcessingGroup))
            return;

        FsmApi.Create.CreateFiniteStateMachine(
                StateMachineName,
                processRate: -1,
                processingGroup: ProcessingGroup)
            .State(WaitingForWorkState, onEnter: null, onUpdate: AdvanceWork, onExit: null)
            .State(WorkingState, onEnter: null, onUpdate: AdvanceWork, onExit: null)
            .State(CompletedState, onEnter: null, onUpdate: null, onExit: null)
            .State(FailedState, onEnter: null, onUpdate: null, onExit: null)
            .WithInitialState(WaitingForWorkState)
            .Transition(WaitingForWorkState, FailedState,
                context => ((WorkContext)context).FailureRequested)
            .Transition(WaitingForWorkState, CompletedState,
                context => ((WorkContext)context).CompletionRequested)
            .Transition(WaitingForWorkState, WorkingState,
                context => ((WorkContext)context).ProjectState == ConstructionProjectState.InProgress)
            .Transition(WorkingState, FailedState,
                context => ((WorkContext)context).FailureRequested)
            .Transition(WorkingState, CompletedState,
                context => ((WorkContext)context).CompletionRequested)
            .Transition(WorkingState, WaitingForWorkState,
                context => ((WorkContext)context).ProjectState is ConstructionProjectState.AwaitingApproval
                    or ConstructionProjectState.WaitingForEquipment
                    or ConstructionProjectState.WaitingForMaterials)
            .BuildDefinition();
    }

    private static void AdvanceWork(IStateContext stateContext)
    {
        var context = (WorkContext)stateContext;
        var project = context.Construction.Projects[context.ProjectId];
        context.ProjectState = project.State;

        if (project.State == ConstructionProjectState.WorkComplete)
        {
            context.CompletionRequested = true;
            return;
        }

        try
        {
            context.Construction.Advance(context.ProjectId, context.WorkUnitsPerTick);
            project = context.Construction.Projects[context.ProjectId];
            context.ProjectState = project.State;
            if (project.State == ConstructionProjectState.WorkComplete)
                context.CompletionRequested = true;
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or ArgumentException
            or OverflowException
            or KeyNotFoundException)
        {
            context.FailureMessage = exception.Message;
            context.FailureRequested = true;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(ConstructionBotWorkAgent));
    }

    private sealed class WorkContext(
        ConstructionSystem construction,
        string projectId,
        int workUnitsPerTick,
        ConstructionProjectState initialProjectState) : IStateContext
    {
        public string Name { get; set; } = $"ConstructorBots.ConstructionBotWork:{projectId}";
        public bool IsValid { get; set; } = true;
        public ConstructionSystem Construction { get; } = construction;
        public string ProjectId { get; } = projectId;
        public int WorkUnitsPerTick { get; } = workUnitsPerTick;
        public ConstructionProjectState ProjectState { get; set; } = initialProjectState;
        public bool CompletionRequested { get; set; }
        public bool FailureRequested { get; set; }
        public string? FailureMessage { get; set; }
    }
}

public sealed record ConstructionBotWorkSnapshot(
    string AgentState,
    ConstructionProjectState ProjectState,
    int WorkCompleted,
    int WorkRequired,
    IReadOnlyList<string> AssignedUnitIds,
    IReadOnlyList<string> ConstructionBotVehicleIds,
    string? FailureMessage);
