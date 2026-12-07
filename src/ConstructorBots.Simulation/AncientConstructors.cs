namespace ConstructorBots.Simulation;

public enum AncientConstructorState
{
    Dormant,
    Discovered,
    Restoring,
    Restored
}

public sealed record AncientConstructorDefinition(
    string Id,
    string MapId,
    string FactionId,
    string LineageId,
    string SiteFacilityId,
    string NodeId,
    string RestoredCapabilityId,
    IReadOnlyDictionary<ResourceKind, int> RequiredMaterials,
    int WorkRequired);

public sealed class AncientConstructor
{
    internal AncientConstructor(AncientConstructorDefinition definition)
    {
        Id = definition.Id;
        MapId = definition.MapId;
        FactionId = definition.FactionId;
        LineageId = definition.LineageId;
        SiteFacilityId = definition.SiteFacilityId;
        NodeId = definition.NodeId;
        RestoredCapabilityId = definition.RestoredCapabilityId;
        RequiredMaterials = new SortedDictionary<ResourceKind, int>(
            definition.RequiredMaterials.ToDictionary(item => item.Key, item => item.Value));
        WorkRequired = definition.WorkRequired;
    }

    public string Id { get; }
    public string MapId { get; }
    public string FactionId { get; }
    public string LineageId { get; }
    public string SiteFacilityId { get; }
    public string NodeId { get; }
    public string RestoredCapabilityId { get; }
    public IReadOnlyDictionary<ResourceKind, int> RequiredMaterials { get; }
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public bool MaterialsCommitted { get; internal set; }
    public AncientConstructorState State { get; internal set; } = AncientConstructorState.Dormant;
}

/// <summary>
/// A map-scoped roster and restoration lifecycle for ancient constructors.
/// The registry is deliberately bound to one map identity: map-local machines
/// cannot be registered or restored through another map's registry.
/// Restored capabilities are recorded as explicit unlock identifiers; applying
/// their gameplay effects is a separate, typed modifier contract.
/// </summary>
public sealed class AncientConstructorRegistry
{
    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, AncientConstructor> _constructors = new(StringComparer.Ordinal);

    public AncientConstructorRegistry(Simulation simulation, string mapId)
    {
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        if (string.IsNullOrWhiteSpace(mapId)) throw new ArgumentException("A stable map ID is required.", nameof(mapId));
        MapId = mapId;
    }

    public string MapId { get; }
    public IReadOnlyDictionary<string, AncientConstructor> Constructors => _constructors;

    public AncientConstructor Register(AncientConstructorDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Id)
            || string.IsNullOrWhiteSpace(definition.FactionId)
            || string.IsNullOrWhiteSpace(definition.LineageId)
            || string.IsNullOrWhiteSpace(definition.RestoredCapabilityId))
            throw new ArgumentException("Ancient constructors require stable identity, faction, lineage, and capability IDs.");
        if (!StringComparer.Ordinal.Equals(definition.MapId, MapId))
            throw new InvalidOperationException($"Ancient constructor {definition.Id} belongs to map {definition.MapId}, not {MapId}.");
        if (string.IsNullOrWhiteSpace(definition.NodeId) || string.IsNullOrWhiteSpace(definition.SiteFacilityId))
            throw new ArgumentException("Ancient constructors require a map-local site node and facility.");
        if (definition.WorkRequired <= 0) throw new ArgumentOutOfRangeException(nameof(definition.WorkRequired));
        if (definition.RequiredMaterials is null || definition.RequiredMaterials.Count == 0
            || definition.RequiredMaterials.Any(item => item.Value <= 0))
            throw new ArgumentException("Restoration requires positive, explicit material quantities.");
        if (!_simulation.Facilities.TryGetValue(definition.SiteFacilityId, out var site)
            || !StringComparer.Ordinal.Equals(site.NodeId, definition.NodeId))
            throw new InvalidOperationException("The restoration site must be a registered facility at the ancient constructor's map-local node.");
        if (_constructors.ContainsKey(definition.Id))
            throw new InvalidOperationException($"Duplicate ancient constructor {definition.Id} on map {MapId}.");

        var constructor = new AncientConstructor(definition);
        _constructors.Add(constructor.Id, constructor);
        _simulation.RecordConstructionEvent($"ancient.registered:{MapId}:{constructor.Id}:{constructor.FactionId}:{constructor.LineageId}");
        return constructor;
    }

    public bool Discover(string constructorId)
    {
        var constructor = ConstructorById(constructorId);
        if (constructor.State != AncientConstructorState.Dormant) return false;
        constructor.State = AncientConstructorState.Discovered;
        _simulation.RecordConstructionEvent($"ancient.discovered:{MapId}:{constructor.Id}:{constructor.NodeId}");
        return true;
    }

    public string AdvanceRestoration(string constructorId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        var constructor = ConstructorById(constructorId);
        if (constructor.State == AncientConstructorState.Dormant)
            throw new InvalidOperationException($"Ancient constructor {constructor.Id} must be discovered before restoration.");
        if (constructor.State == AncientConstructorState.Restored)
            throw new InvalidOperationException($"Ancient constructor {constructor.Id} is already restored.");

        var completed = Math.Min(constructor.WorkRequired, checked(constructor.WorkCompleted + workUnits));
        var site = _simulation.Facilities[constructor.SiteFacilityId];
        if (!constructor.MaterialsCommitted)
        {
            foreach (var (resource, quantity) in constructor.RequiredMaterials)
                site.Stock.EnsureCanRemove(resource, quantity);
        }

        // All validation, including checked work arithmetic, precedes mutation.
        if (!constructor.MaterialsCommitted)
        {
            foreach (var (resource, quantity) in constructor.RequiredMaterials)
                site.Stock.Remove(resource, quantity);
            constructor.MaterialsCommitted = true;
            _simulation.RecordConstructionEvent($"ancient.materials-committed:{MapId}:{constructor.Id}");
        }

        constructor.WorkCompleted = completed;
        constructor.State = completed == constructor.WorkRequired
            ? AncientConstructorState.Restored
            : AncientConstructorState.Restoring;
        _simulation.RecordConstructionEvent($"ancient.worked:{MapId}:{constructor.Id}:{completed}/{constructor.WorkRequired}");

        if (constructor.State == AncientConstructorState.Restored)
        {
            _simulation.RecordConstructionEvent($"ancient.restored:{MapId}:{constructor.Id}:{constructor.RestoredCapabilityId}");
            return constructor.RestoredCapabilityId;
        }

        return string.Empty;
    }

    private AncientConstructor ConstructorById(string id) => _constructors.TryGetValue(id, out var constructor)
        ? constructor
        : throw new InvalidOperationException($"Unknown ancient constructor {id} on map {MapId}.");
}
