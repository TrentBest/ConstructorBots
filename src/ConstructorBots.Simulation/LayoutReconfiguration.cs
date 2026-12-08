namespace ConstructorBots.Simulation;

public enum LayoutReconfigurationState { Planned, InProgress, Complete, Stale }

/// <summary>
/// A time-only move of one authored layout element. The immutable source snapshot
/// remains in the plan until all declared dismantle/rebuild work is complete.
/// This does not move an operational Facility, ConstructionFactory, MineRoadLane,
/// or CorridorAlignment.
/// </summary>
public sealed class LayoutReconfigurationProject
{
    internal LayoutReconfigurationProject(string id, DesignElement sourceSnapshot,
        long sourcePlanRevision, int targetX, int targetY, int workRequired)
    {
        Id = id;
        SourceSnapshot = sourceSnapshot with { Ports = Array.AsReadOnly(sourceSnapshot.Ports.ToArray()) };
        SourcePlanRevision = sourcePlanRevision;
        TargetX = targetX;
        TargetY = targetY;
        WorkRequired = workRequired;
    }

    public string Id { get; }
    public string ElementId => SourceSnapshot.Id;
    public DesignElement SourceSnapshot { get; }
    public long SourcePlanRevision { get; }
    public int TargetX { get; }
    public int TargetY { get; }
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public LayoutReconfigurationState State { get; internal set; } = LayoutReconfigurationState.Planned;
}

/// <summary>
/// Applies owner-authored layout moves as deterministic work projects. Reconfiguration
/// consumes work only: it has no material manifest, factory requirement, or crew model.
/// Operational facility/road relocation is a separate integration contract.
/// </summary>
public sealed class LayoutReconfigurationSystem
{
    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, LayoutReconfigurationProject> _projects =
        new(StringComparer.Ordinal);

    public LayoutReconfigurationSystem(Simulation simulation) =>
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));

    public IReadOnlyDictionary<string, LayoutReconfigurationProject> Projects => _projects;

    public LayoutReconfigurationProject BeginRelocation(string projectId, string elementId,
        int targetX, int targetY, int workRequired)
    {
        if (string.IsNullOrWhiteSpace(projectId) || _projects.ContainsKey(projectId))
            throw new InvalidOperationException($"Layout project ID {projectId} is unavailable.");
        if (workRequired <= 0) throw new ArgumentOutOfRangeException(nameof(workRequired));

        var source = _simulation.Design.Elements.SingleOrDefault(item => item.Id == elementId)
            ?? throw new InvalidOperationException($"Unknown design element {elementId}.");
        if (source.X == targetX && source.Y == targetY)
            throw new InvalidOperationException("A layout relocation must change the element position.");
        if (_projects.Values.Any(item => item.ElementId == elementId
            && item.State is not LayoutReconfigurationState.Complete and not LayoutReconfigurationState.Stale))
            throw new InvalidOperationException($"Design element {elementId} already has an active layout project.");

        var project = new LayoutReconfigurationProject(projectId, source,
            _simulation.Design.Revision, targetX, targetY, workRequired);
        _projects.Add(project.Id, project);
        _simulation.RecordConstructionEvent(
            $"layout.reconfiguration.planned:{project.Id}:{elementId}:{source.X},{source.Y}->{targetX},{targetY}:work={workRequired}:materials=none");
        return project;
    }

    public void Advance(string projectId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        if (!_projects.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown layout project {projectId}.");
        if (project.State == LayoutReconfigurationState.Complete)
            throw new InvalidOperationException($"Layout project {projectId} is already complete.");
        if (project.State == LayoutReconfigurationState.Stale)
            throw new InvalidOperationException($"Layout project {projectId} is stale and cannot advance.");

        var current = _simulation.Design.Elements.SingleOrDefault(item => item.Id == project.ElementId);
        if (current is null || !SameElement(current, project.SourceSnapshot))
        {
            project.State = LayoutReconfigurationState.Stale;
            _simulation.RecordConstructionEvent(
                $"layout.reconfiguration.stale:{project.Id}:{project.ElementId}:source-snapshot-changed");
            throw new InvalidOperationException(
                $"Design element {project.ElementId} changed after layout project {project.Id} captured its source snapshot.");
        }

        var completed = Math.Min(project.WorkRequired, checked(project.WorkCompleted + workUnits));
        if (completed < project.WorkRequired)
        {
            project.WorkCompleted = completed;
            project.State = LayoutReconfigurationState.InProgress;
            _simulation.RecordConstructionEvent(
                $"layout.reconfiguration.worked:{project.Id}:{completed}/{project.WorkRequired}:InProgress");
            return;
        }

        // The plan changes only at completion. No stock, factory inventory, or other
        // physical resource is consumed by this layout-only work contract.
        _simulation.Design.Revise(current with { X = project.TargetX, Y = project.TargetY });
        project.WorkCompleted = completed;
        project.State = LayoutReconfigurationState.Complete;
        _simulation.RecordConstructionEvent(
            $"layout.reconfiguration.completed:{project.Id}:{project.ElementId}:{current.X},{current.Y}->{project.TargetX},{project.TargetY}:work={completed}:materials=none");
    }

    private static bool SameElement(DesignElement left, DesignElement right) =>
        StringComparer.Ordinal.Equals(left.Id, right.Id)
        && StringComparer.Ordinal.Equals(left.ArchetypeId, right.ArchetypeId)
        && left.X == right.X && left.Y == right.Y
        && left.Width == right.Width && left.Height == right.Height
        && left.Ports.SequenceEqual(right.Ports, StringComparer.Ordinal);
}
