using System.Text.Json;

namespace ConstructorBots.Simulation;

public enum PrimaryLanderModuleAxis { Output, Acquisition, Overcommand }

/// <summary>A scenario-authored bay that accepts one or more specialization axes.</summary>
public sealed record PrimaryLanderModuleBay
{
    public PrimaryLanderModuleBay(string id, IEnumerable<PrimaryLanderModuleAxis> acceptedAxes)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A module bay ID is required.", nameof(id));
        ArgumentNullException.ThrowIfNull(acceptedAxes);
        var axes = acceptedAxes.Distinct().OrderBy(axis => axis).ToArray();
        if (axes.Length == 0 || axes.Any(axis => !Enum.IsDefined(axis)))
            throw new ArgumentException("A module bay needs at least one valid specialization axis.", nameof(acceptedAxes));
        Id = id;
        AcceptedAxes = Array.AsReadOnly(axes);
    }
    public string Id { get; }
    public IReadOnlyList<PrimaryLanderModuleAxis> AcceptedAxes { get; }
}

/// <summary>
/// Scenario data for one module tier. Values are explicit; the simulation does not
/// infer tier costs, exponential growth, or global balance constants.
/// </summary>
public sealed record PrimaryLanderModuleDefinition
{
    public PrimaryLanderModuleDefinition(string id, PrimaryLanderModuleAxis axis, int tier,
        int outputBatchMultiplier = 1, int acquisitionUnitsPerWorkCycleMultiplier = 1,
        int additionalCommandCapacity = 0)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A module ID is required.", nameof(id));
        if (!Enum.IsDefined(axis)) throw new ArgumentOutOfRangeException(nameof(axis));
        if (tier <= 0 || outputBatchMultiplier <= 0 || acquisitionUnitsPerWorkCycleMultiplier <= 0 || additionalCommandCapacity < 0)
            throw new ArgumentOutOfRangeException(nameof(tier));
        if (axis != PrimaryLanderModuleAxis.Output && outputBatchMultiplier != 1)
            throw new ArgumentException("Only output modules may change the output batch multiplier.", nameof(outputBatchMultiplier));
        if (axis != PrimaryLanderModuleAxis.Acquisition && acquisitionUnitsPerWorkCycleMultiplier != 1)
            throw new ArgumentException("Only acquisition modules may change acquisition throughput.", nameof(acquisitionUnitsPerWorkCycleMultiplier));
        if (axis != PrimaryLanderModuleAxis.Overcommand && additionalCommandCapacity != 0)
            throw new ArgumentException("Only overcommand modules may change command capacity.", nameof(additionalCommandCapacity));
        Id = id; Axis = axis; Tier = tier;
        OutputBatchMultiplier = outputBatchMultiplier;
        AcquisitionUnitsPerWorkCycleMultiplier = acquisitionUnitsPerWorkCycleMultiplier;
        AdditionalCommandCapacity = additionalCommandCapacity;
    }
    public string Id { get; }
    public PrimaryLanderModuleAxis Axis { get; }
    public int Tier { get; }
    public int OutputBatchMultiplier { get; }
    public int AcquisitionUnitsPerWorkCycleMultiplier { get; }
    public int AdditionalCommandCapacity { get; }
}

public sealed record InstalledPrimaryLanderModule(string ModuleId, string BayId,
    PrimaryLanderModuleAxis Axis, int Tier, string ConstructionProjectId);

public sealed record PrimaryLanderCapabilitySnapshot(
    string LanderId, string FacilityId, string NodeId, long Revision,
    int OutputBatchMultiplier, int AcquisitionUnitsPerWorkCycleMultiplier,
    int ActiveConstructionBotCommandCapacity,
    IReadOnlyList<InstalledPrimaryLanderModule> InstalledModules);

public sealed record PrimaryLanderRefineryBatchReceipt(
    string OperationId,
    string LanderId,
    string FacilityId,
    int Batches,
    IReadOnlyDictionary<ResourceKind, int> InputsConsumed,
    IReadOnlyDictionary<ResourceKind, int> OutputsProduced,
    bool IsReplay = false);

public sealed class PrimaryLander
{
    private readonly SortedDictionary<string, PrimaryLanderModuleBay> _bays = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, InstalledPrimaryLanderModule> _modulesByBay = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _projectInstallations = new(StringComparer.Ordinal);

    internal PrimaryLander(string id, string facilityId, string nodeId,
        int baseOutputBatchMultiplier, int baseAcquisitionUnitsPerWorkCycleMultiplier,
        int baseCommandCapacity, IEnumerable<PrimaryLanderModuleBay> bays)
    {
        Id = id; FacilityId = facilityId; NodeId = nodeId;
        BaseOutputBatchMultiplier = baseOutputBatchMultiplier;
        BaseAcquisitionUnitsPerWorkCycleMultiplier = baseAcquisitionUnitsPerWorkCycleMultiplier;
        BaseCommandCapacity = baseCommandCapacity;
        ArgumentNullException.ThrowIfNull(bays);
        foreach (var bay in bays)
            if (!_bays.TryAdd(bay.Id, bay)) throw new ArgumentException($"Duplicate primary lander bay {bay.Id}.", nameof(bays));
        if (_bays.Count == 0) throw new ArgumentException("A primary lander needs at least one module bay.", nameof(bays));
    }

    public string Id { get; }
    public string FacilityId { get; }
    public string NodeId { get; }
    public long Revision { get; private set; }
    public int BaseOutputBatchMultiplier { get; }
    public int BaseAcquisitionUnitsPerWorkCycleMultiplier { get; }
    public int BaseCommandCapacity { get; }
    public IReadOnlyCollection<PrimaryLanderModuleBay> Bays => _bays.Values;
    public IReadOnlyCollection<InstalledPrimaryLanderModule> InstalledModules => _modulesByBay.Values;

    internal InstalledPrimaryLanderModule Install(string bayId, PrimaryLanderModuleDefinition module, string projectId)
    {
        if (!_bays.TryGetValue(bayId, out var bay)) throw new InvalidOperationException($"Unknown primary lander bay {bayId}.");
        if (!bay.AcceptedAxes.Contains(module.Axis)) throw new InvalidOperationException($"Bay {bayId} does not accept {module.Axis} modules.");
        if (_projectInstallations.TryGetValue(projectId, out var installedBay))
        {
            if (installedBay == bayId && _modulesByBay.TryGetValue(bayId, out var replayed)
                && replayed.ModuleId == module.Id) return replayed;
            throw new InvalidOperationException($"Construction project {projectId} has already installed a different module.");
        }
        var existingAxis = _modulesByBay.Values.FirstOrDefault(item => item.Axis == module.Axis);
        if (existingAxis is not null)
        {
            if (existingAxis.BayId != bayId)
                throw new InvalidOperationException($"The {module.Axis} specialization is already installed in bay {existingAxis.BayId}; upgrade it in place.");
            if (module.Tier <= existingAxis.Tier)
                throw new InvalidOperationException($"A {module.Axis} upgrade must advance beyond tier {existingAxis.Tier}.");
        }
        if (_modulesByBay.TryGetValue(bayId, out var occupied) && occupied.Axis != module.Axis)
            throw new InvalidOperationException($"Bay {bayId} is occupied by {occupied.Axis}.");
        var installed = new InstalledPrimaryLanderModule(module.Id, bayId, module.Axis, module.Tier, projectId);
        _modulesByBay[bayId] = installed;
        _projectInstallations.Add(projectId, bayId);
        Revision = checked(Revision + 1);
        return installed;
    }

    internal IReadOnlyCollection<InstalledPrimaryLanderModule> Modules => _modulesByBay.Values;
    internal bool HasInstalledProject(string projectId) => _projectInstallations.ContainsKey(projectId);
}

/// <summary>
/// Owns primary-lander identity, project-gated module installation, explicit finite-source
/// acquisition bindings, and lander-scoped active construction-bot command admission.
/// Manufacturing and resource capture continue to delegate to their existing domain authorities.
/// </summary>
public sealed class PrimaryLanderSystem
{
    public const string ModuleInstallationArchetypeId = "lander.module.installation";

    private readonly Simulation _simulation;
    private readonly ConstructionSystem _construction;
    private readonly SortedDictionary<string, PrimaryLander> _landers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PrimaryLanderModuleDefinition> _definitions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string LanderId, string BayId, string ModuleId)> _projectInstallations = new(StringComparer.Ordinal);
    private readonly Dictionary<(string LanderId, string SourceId), ResourceSource> _acquisitionSources = new();
    private readonly Dictionary<string, PrimaryLanderCommandAuthority> _commandAuthorities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _vehicleCommandOwners = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string FacilityId, Recipe Recipe)> _starterRefineries = new(StringComparer.Ordinal);
    private readonly Dictionary<(string LanderId, string OperationId), (string Fingerprint, PrimaryLanderRefineryBatchReceipt Receipt)> _refineryOperations = new();

    public PrimaryLanderSystem(Simulation simulation, ConstructionSystem construction)
    {
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        _construction = construction ?? throw new ArgumentNullException(nameof(construction));
        if (!construction.IsBoundTo(simulation)) throw new ArgumentException("ConstructionSystem must belong to the same Simulation.", nameof(construction));
    }

    public IReadOnlyDictionary<string, PrimaryLander> Landers => _landers;

    public void RegisterModuleDefinition(PrimaryLanderModuleDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (!_definitions.TryAdd(definition.Id, definition)) throw new InvalidOperationException($"Duplicate primary lander module {definition.Id}.");
    }

    public PrimaryLander RegisterLander(string id, string facilityId,
        int baseOutputBatchMultiplier, int baseAcquisitionUnitsPerWorkCycleMultiplier,
        int baseCommandCapacity, IEnumerable<PrimaryLanderModuleBay> bays)
    {
        if (string.IsNullOrWhiteSpace(id) || _landers.ContainsKey(id)) throw new InvalidOperationException($"Primary lander ID {id} is unavailable.");
        if (baseOutputBatchMultiplier <= 0 || baseAcquisitionUnitsPerWorkCycleMultiplier <= 0 || baseCommandCapacity < 0)
            throw new ArgumentOutOfRangeException(nameof(baseOutputBatchMultiplier));
        if (!_simulation.Facilities.TryGetValue(facilityId, out var facility))
            throw new InvalidOperationException($"Unknown primary lander facility {facilityId}.");
        var lander = new PrimaryLander(id, facilityId, facility.NodeId, baseOutputBatchMultiplier,
            baseAcquisitionUnitsPerWorkCycleMultiplier, baseCommandCapacity, bays);
        _landers.Add(id, lander);
        _commandAuthorities.Add(id, new PrimaryLanderCommandAuthority(_construction));
        return lander;
    }

    public InstalledPrimaryLanderModule InstallModule(string landerId, string bayId, string moduleId, string constructionProjectId)
    {
        var lander = LanderById(landerId);
        if (!_definitions.TryGetValue(moduleId, out var definition)) throw new InvalidOperationException($"Unknown primary lander module {moduleId}.");
        if (!_construction.Projects.TryGetValue(constructionProjectId, out var project))
            throw new InvalidOperationException($"Unknown construction project {constructionProjectId}.");
        if (project.State != ConstructionProjectState.WorkComplete || !project.IsApproved)
            throw new InvalidOperationException($"Construction project {constructionProjectId} must be approved and work-complete before module installation.");
        if (!StringComparer.Ordinal.Equals(project.DesignSnapshot.ArchetypeId, ModuleInstallationArchetypeId))
            throw new InvalidOperationException($"Construction project {constructionProjectId} is not an approved {ModuleInstallationArchetypeId} project.");
        if (!StringComparer.Ordinal.Equals(project.SiteFacilityId, lander.FacilityId))
            throw new InvalidOperationException($"Construction project {constructionProjectId} is not located at primary lander facility {lander.FacilityId}.");
        if (_projectInstallations.TryGetValue(constructionProjectId, out var previous)
            && (previous.LanderId != landerId || previous.BayId != bayId || previous.ModuleId != moduleId))
            throw new InvalidOperationException($"Construction project {constructionProjectId} has already been consumed by another module installation.");
        var existing = lander.Modules.FirstOrDefault(item => item.Axis == definition.Axis);
        if (existing is not null)
        {
            var priorDefinition = _definitions[existing.ModuleId];
            if (definition.OutputBatchMultiplier < priorDefinition.OutputBatchMultiplier
                || definition.AcquisitionUnitsPerWorkCycleMultiplier < priorDefinition.AcquisitionUnitsPerWorkCycleMultiplier
                || definition.AdditionalCommandCapacity < priorDefinition.AdditionalCommandCapacity)
                throw new InvalidOperationException($"A {definition.Axis} tier upgrade cannot reduce an installed capability.");
        }
        if (definition.Axis == PrimaryLanderModuleAxis.Overcommand)
        {
            var proposedCapacity = checked(lander.BaseCommandCapacity + definition.AdditionalCommandCapacity);
            if (proposedCapacity < _commandAuthorities[landerId].ActiveCount)
                throw new InvalidOperationException("An overcommand upgrade cannot reduce capacity below the current active command roster.");
        }
        var installed = lander.Install(bayId, definition, constructionProjectId);
        _projectInstallations[constructionProjectId] = (landerId, bayId, moduleId);
        return installed;
    }

    public PrimaryLanderCapabilitySnapshot CaptureCapabilities(string landerId)
    {
        var lander = LanderById(landerId);
        var modules = lander.Modules;
        var output = modules.FirstOrDefault(item => item.Axis == PrimaryLanderModuleAxis.Output);
        var acquisition = modules.FirstOrDefault(item => item.Axis == PrimaryLanderModuleAxis.Acquisition);
        var command = modules.FirstOrDefault(item => item.Axis == PrimaryLanderModuleAxis.Overcommand);
        var outputDefinition = output is null ? null : _definitions[output.ModuleId];
        var acquisitionDefinition = acquisition is null ? null : _definitions[acquisition.ModuleId];
        var commandDefinition = command is null ? null : _definitions[command.ModuleId];
        return new PrimaryLanderCapabilitySnapshot(lander.Id, lander.FacilityId, lander.NodeId, lander.Revision,
            checked(lander.BaseOutputBatchMultiplier * (outputDefinition?.OutputBatchMultiplier ?? 1)),
            checked(lander.BaseAcquisitionUnitsPerWorkCycleMultiplier * (acquisitionDefinition?.AcquisitionUnitsPerWorkCycleMultiplier ?? 1)),
            checked(lander.BaseCommandCapacity + (commandDefinition?.AdditionalCommandCapacity ?? 0)),
            Array.AsReadOnly(modules.OrderBy(item => item.Axis).ToArray()));
    }

    /// <summary>
    /// Registers the lander's modest starter refinery against an existing co-located
    /// Refinery facility and an explicit scenario recipe. The Simulation remains the
    /// authority for inventory preflight and recipe transformation.
    /// </summary>
    public void RegisterStarterRefinery(string landerId, string refineryFacilityId, Recipe recipe)
    {
        var lander = LanderById(landerId);
        ArgumentNullException.ThrowIfNull(recipe);
        if (!_simulation.Facilities.TryGetValue(refineryFacilityId, out var facility)
            || facility.Kind != FacilityKind.Refinery
            || !StringComparer.Ordinal.Equals(facility.NodeId, lander.NodeId))
            throw new InvalidOperationException($"Starter refinery {refineryFacilityId} must be an existing Refinery facility co-located with primary lander {landerId}.");
        if (!_starterRefineries.TryAdd(landerId, (refineryFacilityId, recipe)))
            throw new InvalidOperationException($"Primary lander {landerId} already has a registered starter refinery.");
    }

    /// <summary>
    /// Processes an explicit number of starter-refinery batches. This is a deterministic
    /// command/batch operation, not a timed production queue. The operation ID makes
    /// successful retries idempotent while Simulation.Refine owns the actual inventory
    /// transaction and capacity/stock validation.
    /// </summary>
    public PrimaryLanderRefineryBatchReceipt ProcessStarterRefineryBatch(
        string landerId, string operationId, int batches = 1)
    {
        var lander = LanderById(landerId);
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A starter-refinery operation ID is required.", nameof(operationId));
        if (batches <= 0) throw new ArgumentOutOfRangeException(nameof(batches));
        if (!_starterRefineries.TryGetValue(landerId, out var binding))
            throw new InvalidOperationException($"Primary lander {landerId} has no registered starter refinery.");
        if (!_simulation.Facilities.TryGetValue(binding.FacilityId, out var facility)
            || facility.Kind != FacilityKind.Refinery
            || !StringComparer.Ordinal.Equals(facility.NodeId, lander.NodeId))
            throw new InvalidOperationException($"Starter refinery {binding.FacilityId} is no longer available at primary lander {landerId}.");

        var inputs = ScaleRecipeLines(binding.Recipe.Inputs, batches);
        var outputs = ScaleRecipeLines(binding.Recipe.Outputs, batches);
        foreach (var (resource, quantity) in ScaleRecipeLines(binding.Recipe.Byproducts, batches))
            outputs.Add(resource, quantity);
        var fingerprint = JsonSerializer.Serialize(new
        {
            binding.FacilityId,
            batches,
            inputs,
            outputs
        });
        var key = (landerId, operationId);
        if (_refineryOperations.TryGetValue(key, out var previous))
        {
            if (!StringComparer.Ordinal.Equals(previous.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Starter-refinery operation {operationId} was already used with a different payload.");
            return previous.Receipt with { IsReplay = true };
        }

        _simulation.Refine(binding.FacilityId, binding.Recipe, batches);
        var receipt = new PrimaryLanderRefineryBatchReceipt(
            operationId, landerId, binding.FacilityId, batches,
            new System.Collections.ObjectModel.ReadOnlyDictionary<ResourceKind, int>(inputs),
            new System.Collections.ObjectModel.ReadOnlyDictionary<ResourceKind, int>(outputs));
        _refineryOperations.Add(key, (fingerprint, receipt));
        return receipt;
    }

    private static SortedDictionary<ResourceKind, int> ScaleRecipeLines(
        IReadOnlyDictionary<ResourceKind, int> lines, int batches)
    {
        var scaled = new SortedDictionary<ResourceKind, int>();
        foreach (var (resource, quantity) in lines)
            scaled.Add(resource, checked(quantity * batches));
        return scaled;
    }

    /// <summary>
    /// Binds one explicitly selected finite world source to a lander's acquisition specialization.
    /// The source retains ownership of stock and capture transactions; duplicate source IDs per
    /// lander are rejected so an existing job cannot silently change its backing reserve.
    /// </summary>
    public void RegisterAcquisitionSource(string landerId, ResourceSource source)
    {
        _ = LanderById(landerId);
        ArgumentNullException.ThrowIfNull(source);
        var key = (landerId, source.Profile.SourceId);
        if (!_acquisitionSources.TryAdd(key, source))
            throw new InvalidOperationException($"Acquisition source {source.Profile.SourceId} is already registered to primary lander {landerId}.");
    }

    /// <summary>
    /// Creates a real finite-source acquisition job using the lander's current capability.
    /// Only a source explicitly registered to this lander can receive its multiplier.
    /// Tool checks, work-cycle timing, finite stock, job quantity limits, and destination
    /// inventory capacity remain enforced by ResourceAcquisitionJob and ResourceSource.
    /// </summary>
    public ResourceAcquisitionJob CreateAcquisitionJob(string landerId, string sourceId,
        Inventory destination, ResourceCollectionTool equippedTool,
        int maximumTotalQuantity = int.MaxValue)
    {
        _ = LanderById(landerId);
        ArgumentNullException.ThrowIfNull(destination);
        if (!_acquisitionSources.TryGetValue((landerId, sourceId), out var source))
            throw new InvalidOperationException($"Acquisition source {sourceId} is not registered to primary lander {landerId}.");
        var multiplier = CaptureCapabilities(landerId).AcquisitionUnitsPerWorkCycleMultiplier;
        return new ResourceAcquisitionJob(source, destination, equippedTool,
            maximumTotalQuantity, multiplier);
    }

    /// <summary>
    /// Assigns a manufactured construction bot to this lander's active command
    /// authority. Admission reads the current module-derived capacity; manufacturing
    /// alone never consumes a command slot.
    /// </summary>
    public IReadOnlyList<string> AssignConstructionBot(string landerId, string vehicleId)
    {
        _ = LanderById(landerId);
        if (_vehicleCommandOwners.TryGetValue(vehicleId, out var owner)
            && !StringComparer.Ordinal.Equals(owner, landerId))
            throw new InvalidOperationException($"Construction bot {vehicleId} is already under active command of primary lander {owner}.");
        var capacity = CaptureCapabilities(landerId).ActiveConstructionBotCommandCapacity;
        var authority = _commandAuthorities[landerId];
        authority.Assign(vehicleId, capacity);
        _vehicleCommandOwners[vehicleId] = landerId;
        return authority.ActiveVehicleIds;
    }

    /// <summary>Releases an active command slot without destroying the manufactured bot.</summary>
    public bool ReleaseConstructionBot(string landerId, string vehicleId)
    {
        _ = LanderById(landerId);
        var released = _commandAuthorities[landerId].Release(vehicleId);
        if (released && _vehicleCommandOwners.TryGetValue(vehicleId, out var owner)
            && StringComparer.Ordinal.Equals(owner, landerId))
            _vehicleCommandOwners.Remove(vehicleId);
        return released;
    }

    /// <summary>Returns the stable active command roster for one lander.</summary>
    public IReadOnlyList<string> ActiveConstructionBotIds(string landerId)
    {
        _ = LanderById(landerId);
        return _commandAuthorities[landerId].ActiveVehicleIds;
    }

    /// <summary>
    /// Applies the lander's effective output multiplier to an actual constructor-bot
    /// manufacture command. The selected factory must be co-located with the lander;
    /// recipe consumption and replay protection remain owned by ConstructionSystem.
    /// </summary>
    public ConstructionManufactureBatchReceipt ManufactureConstructionBots(string landerId,
        string factoryId, string operationId, IEnumerable<string> vehicleIds,
        int batteryCapacity, int cargoCapacity, IReadOnlyDictionary<ResourceKind, int> materialCost)
    {
        var lander = LanderById(landerId);
        var factory = _construction.FactoryById(factoryId);
        if (!StringComparer.Ordinal.Equals(factory.NodeId, lander.NodeId))
            throw new InvalidOperationException($"Factory {factoryId} is not co-located with primary lander {landerId}.");
        ArgumentNullException.ThrowIfNull(vehicleIds);
        var ids = vehicleIds.ToArray();
        var expectedCount = CaptureCapabilities(landerId).OutputBatchMultiplier;
        if (ids.Length != expectedCount)
            throw new InvalidOperationException($"Primary lander {landerId} currently requires exactly {expectedCount} constructor-bot IDs for this manufacture command; received {ids.Length}.");
        return _construction.ManufactureUnits(operationId, factoryId, ids,
            ConstructionUnitKind.ConstructionBot, batteryCapacity, cargoCapacity, materialCost);
    }

    private PrimaryLander LanderById(string id) => _landers.TryGetValue(id, out var lander)
        ? lander : throw new InvalidOperationException($"Unknown primary lander {id}.");
}
