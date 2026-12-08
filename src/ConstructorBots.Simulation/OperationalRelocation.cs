namespace ConstructorBots.Simulation;

public enum OperationalRelocationAssetKind { Facility, ConstructionFactory }

/// <summary>
/// A time-only relocation of an operational facility or construction factory.
/// Inventory and factory stock remain attached to the asset; vehicles are never moved.
/// </summary>
public sealed class OperationalRelocationProject
{
    internal OperationalRelocationProject(string id, OperationalRelocationAssetKind assetKind,
        string assetId, string sourceNodeId, string targetNodeId, int workRequired,
        IReadOnlyList<string> affectedRoadLaneIds)
    {
        Id = id;
        AssetKind = assetKind;
        AssetId = assetId;
        SourceNodeId = sourceNodeId;
        TargetNodeId = targetNodeId;
        WorkRequired = workRequired;
        AffectedRoadLaneIds = Array.AsReadOnly(affectedRoadLaneIds.ToArray());
    }

    public string Id { get; }
    public OperationalRelocationAssetKind AssetKind { get; }
    public string AssetId { get; }
    public string SourceNodeId { get; }
    public string TargetNodeId { get; }
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public LayoutReconfigurationState State { get; internal set; } = LayoutReconfigurationState.Planned;
    public IReadOnlyList<string> AffectedRoadLaneIds { get; }
}

/// <summary>
/// Coordinates work-only movement of operational facilities and construction factories.
/// Connected mine-road lanes are closed during a receiver-facility move and rebound only
/// when the facility reaches its new node. No inventory, stock, materials, or crew teleport.
/// </summary>
public sealed class OperationalRelocationSystem
{
    private readonly Simulation _simulation;
    private readonly ConstructionSystem _construction;
    private readonly MineRoadSystem _mineRoads;
    private readonly SortedDictionary<string, OperationalRelocationProject> _projects =
        new(StringComparer.Ordinal);

    public OperationalRelocationSystem(Simulation simulation, ConstructionSystem construction, MineRoadSystem mineRoads)
    {
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        _construction = construction ?? throw new ArgumentNullException(nameof(construction));
        _mineRoads = mineRoads ?? throw new ArgumentNullException(nameof(mineRoads));
    }

    public IReadOnlyDictionary<string, OperationalRelocationProject> Projects => _projects;

    public OperationalRelocationProject BeginFacilityRelocation(string projectId, string facilityId,
        string targetNodeId, int workRequired)
    {
        ValidateNewProject(projectId, workRequired);
        if (!_simulation.Facilities.TryGetValue(facilityId, out var facility))
            throw new InvalidOperationException($"Unknown facility {facilityId}.");
        ValidateTarget(facility.NodeId, targetNodeId);
        EnsureAssetAvailable(OperationalRelocationAssetKind.Facility, facilityId);

        _simulation.BeginFacilityRelocation(facilityId);
        IReadOnlyList<string> affectedLanes;
        try
        {
            affectedLanes = _mineRoads.PrepareFacilityRelocation(facilityId);
        }
        catch
        {
            _simulation.CancelFacilityRelocation(facilityId);
            throw;
        }

        var project = new OperationalRelocationProject(projectId, OperationalRelocationAssetKind.Facility,
            facilityId, facility.NodeId, targetNodeId, workRequired, affectedLanes);
        _projects.Add(project.Id, project);
        _simulation.RecordConstructionEvent(
            $"layout.operational-relocation.planned:{project.Id}:Facility:{facilityId}:{facility.NodeId}->{targetNodeId}:work={workRequired}:materials=none");
        return project;
    }

    public OperationalRelocationProject BeginFactoryRelocation(string projectId, string factoryId,
        string targetNodeId, int workRequired)
    {
        ValidateNewProject(projectId, workRequired);
        var factory = _construction.FactoryById(factoryId);
        ValidateTarget(factory.NodeId, targetNodeId);
        EnsureAssetAvailable(OperationalRelocationAssetKind.ConstructionFactory, factoryId);
        _construction.BeginFactoryRelocation(factoryId);

        var project = new OperationalRelocationProject(projectId, OperationalRelocationAssetKind.ConstructionFactory,
            factoryId, factory.NodeId, targetNodeId, workRequired, Array.Empty<string>());
        _projects.Add(project.Id, project);
        _simulation.RecordConstructionEvent(
            $"layout.operational-relocation.planned:{project.Id}:ConstructionFactory:{factoryId}:{factory.NodeId}->{targetNodeId}:work={workRequired}:materials=none");
        return project;
    }

    public void Advance(string projectId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        if (!_projects.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown operational relocation project {projectId}.");
        if (project.State == LayoutReconfigurationState.Complete)
            throw new InvalidOperationException($"Operational relocation {projectId} is already complete.");
        if (project.State == LayoutReconfigurationState.Stale)
            throw new InvalidOperationException($"Operational relocation {projectId} is stale and cannot advance.");

        var currentNode = CurrentNode(project);
        if (!StringComparer.Ordinal.Equals(currentNode, project.SourceNodeId))
        {
            project.State = LayoutReconfigurationState.Stale;
            ReleaseRelocation(project);
            _simulation.RecordConstructionEvent($"layout.operational-relocation.stale:{project.Id}:{project.AssetId}:source-node-changed");
            throw new InvalidOperationException($"Asset {project.AssetId} changed node after relocation {project.Id} captured its source.");
        }

        var completed = Math.Min(project.WorkRequired, checked(project.WorkCompleted + workUnits));
        if (completed < project.WorkRequired)
        {
            project.WorkCompleted = completed;
            project.State = LayoutReconfigurationState.InProgress;
            _simulation.RecordConstructionEvent($"layout.operational-relocation.worked:{project.Id}:{completed}/{project.WorkRequired}:InProgress");
            return;
        }

        if (project.AssetKind == OperationalRelocationAssetKind.Facility)
        {
            _simulation.CompleteFacilityRelocation(project.AssetId, project.TargetNodeId);
            _mineRoads.CompleteFacilityRelocation(project.AssetId, project.TargetNodeId);
        }
        else
        {
            _construction.CompleteFactoryRelocation(project.AssetId, project.TargetNodeId);
        }

        project.WorkCompleted = completed;
        project.State = LayoutReconfigurationState.Complete;
        _simulation.RecordConstructionEvent(
            $"layout.operational-relocation.completed:{project.Id}:{project.AssetKind}:{project.AssetId}:{project.SourceNodeId}->{project.TargetNodeId}:work={completed}:materials=none");
    }

    private string CurrentNode(OperationalRelocationProject project) =>
        project.AssetKind == OperationalRelocationAssetKind.Facility
            ? _simulation.Facilities[project.AssetId].NodeId
            : _construction.FactoryById(project.AssetId).NodeId;

    private void ReleaseRelocation(OperationalRelocationProject project)
    {
        if (project.AssetKind == OperationalRelocationAssetKind.Facility)
        {
            _simulation.CancelFacilityRelocation(project.AssetId);
            _mineRoads.CancelFacilityRelocation(project.AssetId);
        }
        else
        {
            _construction.CancelFactoryRelocation(project.AssetId);
        }
    }

    private void ValidateNewProject(string projectId, int workRequired)
    {
        if (string.IsNullOrWhiteSpace(projectId) || _projects.ContainsKey(projectId))
            throw new InvalidOperationException($"Operational relocation project ID {projectId} is unavailable.");
        if (workRequired <= 0) throw new ArgumentOutOfRangeException(nameof(workRequired));
    }

    private void ValidateTarget(string sourceNodeId, string targetNodeId)
    {
        if (!_simulation.Tracks.ContainsNode(targetNodeId))
            throw new InvalidOperationException($"Relocation target node {targetNodeId} is not registered.");
        if (StringComparer.Ordinal.Equals(sourceNodeId, targetNodeId))
            throw new InvalidOperationException("An operational relocation must change nodes.");
    }

    private void EnsureAssetAvailable(OperationalRelocationAssetKind kind, string assetId)
    {
        if (_projects.Values.Any(item => item.AssetKind == kind && item.AssetId == assetId
            && item.State is not LayoutReconfigurationState.Complete and not LayoutReconfigurationState.Stale))
            throw new InvalidOperationException($"Asset {assetId} already has an active relocation.");
    }
}
