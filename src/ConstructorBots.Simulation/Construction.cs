using System.Collections.ObjectModel;

namespace ConstructorBots.Simulation;

public enum ConstructionUnitKind { ConstructionBot, Crane, ConcreteTruck }
public enum ConstructionProjectState { AwaitingApproval, WaitingForEquipment, WaitingForMaterials, InProgress, WorkComplete }

public sealed record ConstructionFactory(string Id, string NodeId, Inventory Stock);
public sealed record ConstructionUnit(string VehicleId, ConstructionUnitKind Kind);

/// <summary>
/// Explicit, owner-authored mapping from a design archetype to a construction manifest
/// and typed operational facility output. Registration never makes an unknown design
/// buildable by inference.
/// </summary>
public sealed record ConstructionArchetypeSpecification(
    string ArchetypeId,
    FacilityKind OutputFacilityKind,
    IReadOnlyDictionary<ConstructionUnitKind, int> RequiredUnits,
    IReadOnlyDictionary<ResourceKind, int> RequiredMaterials,
    int WorkRequired);

public sealed record ConstructionManufactureBatchReceipt(
    string OperationId, string FactoryId, ConstructionUnitKind Kind,
    IReadOnlyList<string> VehicleIds, IReadOnlyDictionary<ResourceKind, int> MaterialCost,
    bool IsReplay = false);


public sealed class ConstructionProject
{
    internal ConstructionProject(string id, string designElementId, string siteFacilityId,
        IReadOnlyDictionary<ConstructionUnitKind, int> requiredUnits,
        IReadOnlyDictionary<ResourceKind, int> requiredMaterials, int workRequired,
        DesignElement designSnapshot, long designPlanRevision, FacilityKind? plannedOutputKind)
    {
        Id = id;
        DesignElementId = designElementId;
        DesignSnapshot = designSnapshot with { Ports = Array.AsReadOnly(designSnapshot.Ports.ToArray()) };
        DesignPlanRevision = designPlanRevision;
        SitePreparation = new SitePreparationPlan(id, designElementId, designPlanRevision);
        SiteFacilityId = siteFacilityId;
        PlannedOutputKind = plannedOutputKind;
        RequiredUnits = new ReadOnlyDictionary<ConstructionUnitKind, int>(new SortedDictionary<ConstructionUnitKind, int>(requiredUnits.ToDictionary(item => item.Key, item => item.Value)));
        RequiredMaterials = new ReadOnlyDictionary<ResourceKind, int>(new SortedDictionary<ResourceKind, int>(requiredMaterials.ToDictionary(item => item.Key, item => item.Value)));
        WorkRequired = workRequired;
    }

    public string Id { get; }
    public string DesignElementId { get; }
    /// <summary>The immutable design element captured when this project was created.</summary>
    public DesignElement DesignSnapshot { get; }
    /// <summary>The plan-wide edit revision observed at project creation; informational, not a per-element version.</summary>
    public long DesignPlanRevision { get; }
    /// <summary>Evidence-led site preparation for this immutable design snapshot.</summary>
    public SitePreparationPlan SitePreparation { get; }
    public string SiteFacilityId { get; }
    /// <summary>The explicitly mapped operational output, captured when this project is created.</summary>
    public FacilityKind? PlannedOutputKind { get; }
    public IReadOnlyDictionary<ConstructionUnitKind, int> RequiredUnits { get; }
    public IReadOnlyDictionary<ResourceKind, int> RequiredMaterials { get; }
    private readonly List<string> _assignedUnitIds = new();
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public bool MaterialsCommitted { get; internal set; }
    public long? ApprovedDesignPlanRevision { get; internal set; }
    public bool IsApproved => ApprovedDesignPlanRevision.HasValue;
    public IReadOnlyList<string> AssignedUnitIds => _assignedUnitIds.AsReadOnly();
    public ConstructionProjectState State { get; internal set; } = ConstructionProjectState.AwaitingApproval;

    internal void AssignUnits(IEnumerable<string> vehicleIds)
    {
        if (_assignedUnitIds.Count != 0) throw new InvalidOperationException($"Project {Id} already has an assigned crew.");
        _assignedUnitIds.AddRange(vehicleIds);
    }
}

/// <summary>
/// Coordinates factory manufacture, physical network delivery, explicit design-archetype
/// recipes, site-manifest gating, deterministic project work, and post-completion facility
/// realization. Track/road infrastructure realization remains a separate contract.
/// </summary>
public sealed class ConstructionSystem
{
    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, ConstructionFactory> _factories = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, ConstructionArchetypeSpecification> _archetypes = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, ConstructionUnit> _units = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, ConstructionProject> _projects = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, Facility> _realizedFacilities = new(StringComparer.Ordinal);
    private readonly HashSet<string> _relocatingFactories = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Fingerprint, ConstructionManufactureBatchReceipt Receipt)> _manufactureBatches = new(StringComparer.Ordinal);
    private readonly HashSet<ConstructionUnitCommissioningReceipt> _issuedCommissioningReceipts = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<string> _consumedCommissioningReceipts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _unitFactoryIds = new(StringComparer.Ordinal);

    public ConstructionSystem(Simulation simulation) => _simulation = simulation;
    internal bool IsBoundTo(Simulation simulation) => ReferenceEquals(_simulation, simulation);
    public IReadOnlyDictionary<string, ConstructionFactory> Factories => _factories;
    public IReadOnlyDictionary<string, ConstructionArchetypeSpecification> Archetypes => _archetypes;
    public IReadOnlyDictionary<string, ConstructionUnit> Units => _units;
    public IReadOnlyDictionary<string, ConstructionProject> Projects => _projects;
    public IReadOnlyDictionary<string, Facility> RealizedFacilities => _realizedFacilities;

    /// <summary>
    /// Registers an explicit design-archetype recipe. The mapping is copied into canonical
    /// immutable dictionaries; unsupported archetypes remain valid design intent but cannot
    /// create construction projects until an owner supplies a specification.
    /// </summary>
    public void RegisterArchetype(ConstructionArchetypeSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (string.IsNullOrWhiteSpace(specification.ArchetypeId))
            throw new ArgumentException("A construction archetype needs a stable ID.", nameof(specification));
        if (!Enum.IsDefined(specification.OutputFacilityKind))
            throw new ArgumentOutOfRangeException(nameof(specification), "The output facility kind must be defined.");
        ArgumentNullException.ThrowIfNull(specification.RequiredUnits);
        ArgumentNullException.ThrowIfNull(specification.RequiredMaterials);
        if (specification.WorkRequired <= 0 || specification.RequiredUnits.Count == 0
            || specification.RequiredUnits.Any(item => !Enum.IsDefined(item.Key) || item.Value <= 0)
            || specification.RequiredMaterials.Any(item => !Enum.IsDefined(item.Key) || item.Value <= 0))
            throw new ArgumentException("An archetype recipe needs positive work, at least one valid construction-unit requirement, and only positive material quantities.", nameof(specification));
        var normalized = new ConstructionArchetypeSpecification(
            specification.ArchetypeId,
            specification.OutputFacilityKind,
            new ReadOnlyDictionary<ConstructionUnitKind, int>(
                new SortedDictionary<ConstructionUnitKind, int>(specification.RequiredUnits.ToDictionary(item => item.Key, item => item.Value))),
            new ReadOnlyDictionary<ResourceKind, int>(
                new SortedDictionary<ResourceKind, int>(specification.RequiredMaterials.ToDictionary(item => item.Key, item => item.Value))),
            specification.WorkRequired);
        if (!_archetypes.TryAdd(normalized.ArchetypeId, normalized))
            throw new InvalidOperationException($"Construction archetype {normalized.ArchetypeId} is already registered.");
    }

    /// <summary>Creates a project only when the selected design element has an explicit registered archetype recipe.</summary>
    public ConstructionProject CreateProjectFromDesign(string id, string designElementId, string siteFacilityId)
    {
        var design = _simulation.Design.Elements.FirstOrDefault(item => item.Id == designElementId)
            ?? throw new InvalidOperationException($"Unknown design element {designElementId}.");
        if (!_archetypes.TryGetValue(design.ArchetypeId, out var specification))
            throw new InvalidOperationException($"Design archetype {design.ArchetypeId} has no registered construction specification.");
        return CreateProject(id, designElementId, siteFacilityId, specification.RequiredUnits,
            specification.RequiredMaterials, specification.WorkRequired, specification.OutputFacilityKind);
    }

    public void RegisterFactory(ConstructionFactory factory)
    {
        if (string.IsNullOrWhiteSpace(factory.Id) || !_simulation.Tracks.ContainsNode(factory.NodeId))
            throw new InvalidOperationException("A construction factory needs an ID and a registered network node.");
        if (!_factories.TryAdd(factory.Id, factory))
            throw new InvalidOperationException($"Duplicate construction factory {factory.Id}.");
    }

    public ConstructionUnit ManufactureUnit(string factoryId, string vehicleId, ConstructionUnitKind kind,
        int batteryCapacity, int cargoCapacity, IReadOnlyDictionary<ResourceKind, int> materialCost)
    {
        var factory = FactoryById(factoryId);
        if (_relocatingFactories.Contains(factoryId))
            throw new InvalidOperationException($"Factory {factoryId} is unavailable while being relocated.");
        if (string.IsNullOrWhiteSpace(vehicleId) || _simulation.Vehicles.ContainsKey(vehicleId) || _units.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Construction unit ID {vehicleId} is unavailable.");
        if (materialCost.Count == 0 || materialCost.Any(item => item.Value <= 0))
            throw new ArgumentException("A construction-unit recipe needs positive material quantities.");
        foreach (var item in materialCost)
            if (factory.Stock[item.Key] < item.Value)
                throw new InvalidOperationException($"Factory {factory.Id} lacks {item.Value} {item.Key} to manufacture {vehicleId}.");

        var vehicle = new Vehicle(vehicleId, VehicleRole.General, factory.NodeId, batteryCapacity, cargoCapacity);
        var unit = new ConstructionUnit(vehicleId, kind);
        foreach (var item in materialCost) factory.Stock.Remove(item.Key, item.Value);
        _simulation.RegisterManufacturedVehicle(vehicle);
        _units.Add(vehicleId, unit);
        _unitFactoryIds.Add(vehicleId, factoryId);
        _simulation.RecordConstructionEvent($"construction.unit.manufactured:{vehicleId}:{kind}:{factoryId}");
        return unit;
    }

    /// <summary>
    /// Manufactures a deterministic multi-unit batch after preflighting every identity,
    /// recipe input, and vehicle parameter. A stable operation ID makes an identical
    /// retry return the original receipt without consuming materials or creating units.
    /// </summary>
    public ConstructionManufactureBatchReceipt ManufactureUnits(string operationId, string factoryId,
        IEnumerable<string> vehicleIds, ConstructionUnitKind kind, int batteryCapacity, int cargoCapacity,
        IReadOnlyDictionary<ResourceKind, int> materialCost)
    {
        if (string.IsNullOrWhiteSpace(operationId)) throw new ArgumentException("A manufacture operation ID is required.", nameof(operationId));
        ArgumentNullException.ThrowIfNull(vehicleIds);
        ArgumentNullException.ThrowIfNull(materialCost);
        if (batteryCapacity <= 0 || cargoCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(batteryCapacity));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (materialCost.Count == 0 || materialCost.Any(item => item.Value <= 0))
            throw new ArgumentException("A construction-unit recipe needs positive material quantities.", nameof(materialCost));

        var ids = vehicleIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        if (ids.Length == 0 || ids.Any(string.IsNullOrWhiteSpace)
            || ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
            throw new ArgumentException("A manufacture batch needs distinct, non-empty vehicle IDs.", nameof(vehicleIds));

        var recipe = new SortedDictionary<ResourceKind, int>(materialCost.ToDictionary(item => item.Key, item => item.Value));
        var fingerprint = System.Text.Json.JsonSerializer.Serialize(new
        {
            factoryId,
            kind,
            batteryCapacity,
            cargoCapacity,
            vehicleIds = ids,
            materialCost = recipe.Select(item => new { resource = item.Key, quantity = item.Value }).ToArray()
        });
        if (_manufactureBatches.TryGetValue(operationId, out var prior))
        {
            if (!StringComparer.Ordinal.Equals(prior.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Manufacture operation {operationId} was replayed with a different request.");
            return prior.Receipt with { IsReplay = true };
        }

        var factory = FactoryById(factoryId);
        if (_relocatingFactories.Contains(factoryId))
            throw new InvalidOperationException($"Factory {factoryId} is unavailable while being relocated.");
        foreach (var id in ids)
            if (_simulation.Vehicles.ContainsKey(id) || _units.ContainsKey(id))
                throw new InvalidOperationException($"Construction unit ID {id} is unavailable.");

        foreach (var (resource, quantityPerUnit) in recipe)
            factory.Stock.EnsureCanRemove(resource, checked(quantityPerUnit * ids.Length));

        // All rejecting conditions are checked before the first inventory mutation.
        foreach (var (resource, quantityPerUnit) in recipe)
            factory.Stock.Remove(resource, checked(quantityPerUnit * ids.Length));

        foreach (var id in ids)
        {
            var vehicle = new Vehicle(id, VehicleRole.General, factory.NodeId, batteryCapacity, cargoCapacity);
            _simulation.RegisterManufacturedVehicle(vehicle);
            _units.Add(id, new ConstructionUnit(id, kind));
            _unitFactoryIds.Add(id, factoryId);
            _simulation.RecordConstructionEvent($"construction.unit.manufactured:{id}:{kind}:{factoryId}:batch={operationId}");
        }

        var receipt = new ConstructionManufactureBatchReceipt(operationId, factoryId, kind,
            Array.AsReadOnly(ids), new ReadOnlyDictionary<ResourceKind, int>(recipe));
        _manufactureBatches.Add(operationId, (fingerprint, receipt));
        _simulation.RecordConstructionEvent($"construction.batch.manufactured:{operationId}:{factoryId}:{kind}:units={string.Join(",", ids)}");
        return receipt;
    }

    public ConstructionProject CreateProject(string id, string designElementId, string siteFacilityId,
        IReadOnlyDictionary<ConstructionUnitKind, int> requiredUnits,
        IReadOnlyDictionary<ResourceKind, int> requiredMaterials, int workRequired,
        FacilityKind? plannedOutputKind = null)
    {
        if (string.IsNullOrWhiteSpace(id) || _projects.ContainsKey(id))
            throw new InvalidOperationException($"Construction project ID {id} is unavailable.");
        var designSnapshot = _simulation.Design.Elements.FirstOrDefault(item => item.Id == designElementId)
            ?? throw new InvalidOperationException($"Unknown design element {designElementId}.");
        // Capture a defensive immutable value. Later plan edits must never silently
        // change the design this project was created to construct.
        designSnapshot = designSnapshot with { Ports = Array.AsReadOnly(designSnapshot.Ports.ToArray()) };
        _ = _simulation.Facilities.TryGetValue(siteFacilityId, out var site)
            ? site : throw new InvalidOperationException($"Unknown construction site facility {siteFacilityId}.");
        _simulation.EnsureFacilityAvailable(siteFacilityId);
        if (plannedOutputKind is FacilityKind outputKind && !Enum.IsDefined(outputKind))
            throw new ArgumentOutOfRangeException(nameof(plannedOutputKind));
        if (workRequired <= 0 || requiredUnits.Count == 0 || requiredUnits.Any(item => !Enum.IsDefined(item.Key) || item.Value <= 0)
            || requiredMaterials.Any(item => !Enum.IsDefined(item.Key) || item.Value <= 0))
            throw new ArgumentOutOfRangeException(nameof(workRequired), "Project work and all manifest quantities must be positive.");
        var project = new ConstructionProject(id, designElementId, siteFacilityId, requiredUnits, requiredMaterials, workRequired,
            designSnapshot, _simulation.Design.Revision, plannedOutputKind);
        _projects.Add(id, project);
        _simulation.RecordConstructionEvent($"construction.project.created:{id}:{designElementId}:{siteFacilityId}");
        return project;
    }

    /// <summary>Authorizes the immutable project snapshot for construction. This is a game-level approval only; it does not certify geometry, terrain, or structural safety.</summary>
    public void ApproveProject(string projectId)
    {
        var project = ProjectById(projectId);
        if (project.IsApproved) return;
        if (project.State == ConstructionProjectState.WorkComplete)
            throw new InvalidOperationException($"Completed construction project {projectId} cannot be approved again.");
        project.ApprovedDesignPlanRevision = project.DesignPlanRevision;
        project.State = ConstructionProjectState.WaitingForEquipment;
        _simulation.RecordConstructionEvent($"construction.project.approved:{project.Id}:design-revision={project.ApprovedDesignPlanRevision}");
    }

    internal bool IsUnitCommissioned(string vehicleId) => _simulation.Vehicles.TryGetValue(vehicleId, out var vehicle) && vehicle.IsCommissioned;

    internal string FactoryIdForUnit(string vehicleId) => _unitFactoryIds.TryGetValue(vehicleId, out var id)
        ? id : throw new InvalidOperationException($"Construction unit {vehicleId} has no factory provenance.");

    /// <summary>Begins a route-based commissioning run for a factory-manufactured unit.</summary>
    public ConstructionUnitCommissioningTraversal BeginUnitCommissioning(string vehicleId, IReadOnlyList<string> routeSegmentIds)
    {
        if (!_units.ContainsKey(vehicleId)) throw new InvalidOperationException($"Unknown construction unit {vehicleId}.");
        return new ConstructionUnitCommissioningTraversal(this, _simulation, vehicleId, routeSegmentIds);
    }

    /// <summary>Registers evidence only from a completed in-simulation commissioning traversal.</summary>
    internal void RegisterIssuedCommissioningReceipt(ConstructionUnitCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        if (!ReferenceEquals(receipt.Simulation, _simulation)
            || !_units.TryGetValue(receipt.VehicleId, out var unit)
            || !_unitFactoryIds.TryGetValue(receipt.VehicleId, out var factoryId)
            || !StringComparer.Ordinal.Equals(factoryId, receipt.FactoryId)
            || !_simulation.Vehicles.TryGetValue(receipt.VehicleId, out var vehicle)
            || !StringComparer.Ordinal.Equals(vehicle.NodeId, receipt.DestinationNodeId)
            || !StringComparer.Ordinal.Equals(receipt.Fingerprint,
                ConstructionUnitCommissioningReceipt.ComputeFingerprint(receipt.VehicleId, unit.Kind,
                    receipt.FactoryId, receipt.StartNodeId, receipt.RouteSegmentIds, receipt.DestinationNodeId)))
            throw new InvalidOperationException("Construction commissioning evidence does not match a completed traversal in this simulation.");
        if (!_issuedCommissioningReceipts.Add(receipt))
            throw new InvalidOperationException("Construction commissioning traversal attempted to register the same receipt more than once.");
    }

    /// <summary>Consumes a one-shot route evidence receipt and admits the exact manufactured unit to project duty.</summary>
    public void CommissionUnit(ConstructionUnitCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        if (!ReferenceEquals(receipt.Simulation, _simulation)
            || !_units.TryGetValue(receipt.VehicleId, out var unit)
            || !_factories.TryGetValue(receipt.FactoryId, out var factory)
            || !_simulation.Vehicles.TryGetValue(receipt.VehicleId, out var vehicle))
            throw new InvalidOperationException("Construction commissioning receipt references an unknown unit or factory.");
        var expected = ConstructionUnitCommissioningReceipt.ComputeFingerprint(
            receipt.VehicleId, unit.Kind, factory.Id, receipt.StartNodeId, receipt.RouteSegmentIds, receipt.DestinationNodeId);
        if (!_issuedCommissioningReceipts.Contains(receipt)
            || !StringComparer.Ordinal.Equals(_unitFactoryIds[receipt.VehicleId], receipt.FactoryId)
            || !StringComparer.Ordinal.Equals(receipt.Fingerprint, expected)
            || !StringComparer.Ordinal.Equals(factory.NodeId, receipt.StartNodeId)
            || !StringComparer.Ordinal.Equals(vehicle.NodeId, receipt.DestinationNodeId)
            || receipt.RouteSegmentIds.Count == 0)
            throw new InvalidOperationException("Construction commissioning receipt is stale or does not match the manufactured unit's current identity and route.");
        if (vehicle.IsCommissioned)
            throw new InvalidOperationException($"Construction unit {receipt.VehicleId} is already commissioned.");
        if (!_consumedCommissioningReceipts.Add(receipt.Fingerprint))
            throw new InvalidOperationException("Construction commissioning receipt has already been consumed.");
        vehicle.IsCommissioned = true;
        _simulation.RecordConstructionEvent($"construction.unit.commissioned:{receipt.VehicleId}:{unit.Kind}:{factory.Id}:route={string.Join(",", receipt.RouteSegmentIds)}:destination={receipt.DestinationNodeId}");
    }

    public void Advance(string projectId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        var project = ProjectById(projectId);
        if (!project.IsApproved)
        {
            _simulation.RecordConstructionEvent($"construction.project.awaiting-approval:{project.Id}:design-revision={project.DesignPlanRevision}");
            return;
        }
        if (project.State == ConstructionProjectState.WorkComplete)
            throw new InvalidOperationException($"Construction project {projectId} has completed its work.");
        _simulation.EnsureFacilityAvailable(project.SiteFacilityId);
        var site = _simulation.Facilities[project.SiteFacilityId];
        var selectedUnitIds = new List<string>();

        if (project.AssignedUnitIds.Count > 0)
        {
            selectedUnitIds.AddRange(project.AssignedUnitIds);
            if (selectedUnitIds.Any(vehicleId => !_simulation.Vehicles[vehicleId].IsCommissioned))
                throw new InvalidOperationException($"Project {project.Id} has an assigned construction unit that is not commissioned.");
            foreach (var requirement in project.RequiredUnits)
            {
                var present = project.AssignedUnitIds.Count(vehicleId =>
                    _units[vehicleId].Kind == requirement.Key
                    && _simulation.Vehicles[vehicleId].NodeId == site.NodeId);
                if (present < requirement.Value)
                {
                    project.State = ConstructionProjectState.WaitingForEquipment;
                    _simulation.RecordConstructionEvent($"construction.project.waiting-equipment:{project.Id}:{requirement.Key}:{present}/{requirement.Value}");
                    return;
                }
            }
        }
        else
        {
            // An unfinished project owns its assigned crew. A vehicle cannot satisfy
            // two active project manifests, even when both sites share one node.
            var reservedUnitIds = _projects.Values
                .Where(other => other.Id != project.Id && other.State != ConstructionProjectState.WorkComplete)
                .SelectMany(other => other.AssignedUnitIds)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var requirement in project.RequiredUnits)
            {
                var candidates = _units.Values
                     .Where(unit => unit.Kind == requirement.Key
                        && _simulation.Vehicles[unit.VehicleId].IsCommissioned
                        && !reservedUnitIds.Contains(unit.VehicleId)
                        && _simulation.Vehicles[unit.VehicleId].NodeId == site.NodeId)
                    .OrderBy(unit => unit.VehicleId, StringComparer.Ordinal)
                    .Take(requirement.Value)
                    .Select(unit => unit.VehicleId)
                    .ToArray();
                if (candidates.Length < requirement.Value)
                {
                    project.State = ConstructionProjectState.WaitingForEquipment;
                    _simulation.RecordConstructionEvent($"construction.project.waiting-equipment:{project.Id}:{requirement.Key}:{candidates.Length}/{requirement.Value}");
                    return;
                }
                selectedUnitIds.AddRange(candidates);
                foreach (var candidate in candidates) reservedUnitIds.Add(candidate);
            }
        }

        if (!project.MaterialsCommitted)
        {
            foreach (var requirement in project.RequiredMaterials)
            {
                if (site.Stock[requirement.Key] < requirement.Value)
                {
                    project.State = ConstructionProjectState.WaitingForMaterials;
                    _simulation.RecordConstructionEvent($"construction.project.waiting-materials:{project.Id}:{requirement.Key}:{site.Stock[requirement.Key]}/{requirement.Value}");
                    return;
                }
            }
            foreach (var requirement in project.RequiredMaterials) site.Stock.Remove(requirement.Key, requirement.Value);
            project.MaterialsCommitted = true;
        }

        if (project.AssignedUnitIds.Count == 0)
            project.AssignUnits(selectedUnitIds);

        // Cap the requested work before adding it. A valid large work grant must not
        // overflow after materials have been committed and the crew has been reserved.
        var remainingWork = project.WorkRequired - project.WorkCompleted;
        var appliedWork = Math.Min(workUnits, remainingWork);
        var next = project.WorkCompleted + appliedWork;
        project.WorkCompleted = next;
        project.State = next == project.WorkRequired ? ConstructionProjectState.WorkComplete : ConstructionProjectState.InProgress;
        _simulation.RecordConstructionEvent($"construction.project.worked:{project.Id}:{project.WorkCompleted}/{project.WorkRequired}:{project.State}:crew={string.Join(",", project.AssignedUnitIds)}");
    }

    /// <summary>
    /// Realizes a completed design/project as an operational facility at the project site.
    /// Work completion alone never creates runtime entities; realization is explicit and
    /// idempotent for the same project/output identity.
    /// </summary>
    public Facility RealizeFacility(string projectId, string facilityId, FacilityKind kind, Inventory? initialStock = null)
    {
        if (string.IsNullOrWhiteSpace(facilityId))
            throw new ArgumentException("A realized facility needs a stable ID.", nameof(facilityId));
        var project = ProjectById(projectId);
        if (project.State != ConstructionProjectState.WorkComplete)
            throw new InvalidOperationException($"Construction project {projectId} must complete before facility realization.");
        if (project.PlannedOutputKind is FacilityKind plannedKind && plannedKind != kind)
            throw new InvalidOperationException($"Construction project {projectId} is mapped to {plannedKind}, not {kind}.");
        if (_realizedFacilities.TryGetValue(projectId, out var realized))
        {
            if (!StringComparer.Ordinal.Equals(realized.Id, facilityId) || realized.Kind != kind)
                throw new InvalidOperationException($"Project {projectId} was already realized as {realized.Id}:{realized.Kind}.");
            return realized;
        }
        if (_simulation.Facilities.ContainsKey(facilityId))
            throw new InvalidOperationException($"Facility ID {facilityId} is already in use.");

        _simulation.EnsureFacilityAvailable(project.SiteFacilityId);
        var site = _simulation.Facilities[project.SiteFacilityId];
        var facility = new Facility(facilityId, site.NodeId, kind, initialStock ?? new Inventory());
        _simulation.AddFacility(facility);
        _realizedFacilities.Add(projectId, facility);
        _simulation.RecordConstructionEvent($"construction.project.realized:{projectId}:{project.DesignElementId}:{facility.Id}:{facility.Kind}:{facility.NodeId}");
        return facility;
    }

    /// <summary>Realizes the exact typed output captured by an explicitly mapped design archetype.</summary>
    public Facility RealizeDesignedFacility(string projectId, string facilityId, Inventory? initialStock = null)
    {
        var project = ProjectById(projectId);
        if (project.PlannedOutputKind is not FacilityKind outputKind)
            throw new InvalidOperationException($"Construction project {projectId} has no mapped operational output kind.");
        return RealizeFacility(projectId, facilityId, outputKind, initialStock);
    }

    internal void BeginFactoryRelocation(string factoryId)
    {
        _ = FactoryById(factoryId);
        if (!_relocatingFactories.Add(factoryId))
            throw new InvalidOperationException($"Factory {factoryId} is already being relocated.");
    }

    internal ConstructionFactory CompleteFactoryRelocation(string factoryId, string targetNodeId)
    {
        if (!_relocatingFactories.Contains(factoryId))
            throw new InvalidOperationException($"Factory {factoryId} has no active relocation.");
        if (!_simulation.Tracks.ContainsNode(targetNodeId))
            throw new InvalidOperationException($"Factory relocation target node {targetNodeId} is not registered.");
        var current = FactoryById(factoryId);
        var moved = current with { NodeId = targetNodeId };
        _factories[factoryId] = moved;
        _relocatingFactories.Remove(factoryId);
        _simulation.RecordConstructionEvent($"construction.factory.relocated:{factoryId}:{current.NodeId}->{targetNodeId}:stock-preserved");
        return moved;
    }

    internal void CancelFactoryRelocation(string factoryId)
    {
        if (_relocatingFactories.Remove(factoryId))
            _simulation.RecordConstructionEvent($"construction.factory.relocation.cancelled:{factoryId}");
    }

    public ConstructionFactory FactoryById(string id) => _factories.TryGetValue(id, out var factory)
        ? factory : throw new InvalidOperationException($"Unknown construction factory {id}.");
    private ConstructionProject ProjectById(string id) => _projects.TryGetValue(id, out var project)
        ? project : throw new InvalidOperationException($"Unknown construction project {id}.");
}

/// <summary>
/// Route evidence for a factory-manufactured construction unit. This proves that the
/// registered unit completed the declared in-simulation route; it is not a safety or
/// physical-performance certification.
/// </summary>
public sealed class ConstructionUnitCommissioningReceipt
{
    internal ConstructionUnitCommissioningReceipt(Simulation simulation, string vehicleId, string factoryId, string startNodeId,
        IReadOnlyList<string> routeSegmentIds, string destinationNodeId, string fingerprint)
    {
        Simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        VehicleId = vehicleId;
        FactoryId = factoryId;
        StartNodeId = startNodeId;
        RouteSegmentIds = Array.AsReadOnly(routeSegmentIds.ToArray());
        DestinationNodeId = destinationNodeId;
        Fingerprint = fingerprint;
    }

    internal Simulation Simulation { get; }
    public string VehicleId { get; }
    public string FactoryId { get; }
    public string StartNodeId { get; }
    public IReadOnlyList<string> RouteSegmentIds { get; }
    public string DestinationNodeId { get; }
    internal string Fingerprint { get; }

    internal static string ComputeFingerprint(string vehicleId, ConstructionUnitKind kind, string factoryId,
        string startNodeId, IReadOnlyList<string> routeSegmentIds, string destinationNodeId)
    {
        var payload = System.Text.Json.JsonSerializer.Serialize(new
        {
            vehicleId, kind, factoryId, startNodeId, routeSegmentIds, destinationNodeId,
            evidence = "simulation-route-completed"
        });
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}

/// <summary>Executes a declared route using authoritative Simulation.Move before issuing a receipt.</summary>
public sealed class ConstructionUnitCommissioningTraversal
{
    private readonly ConstructionSystem _construction;
    private readonly Simulation _simulation;
    private readonly string _vehicleId;
    private readonly string _factoryId;
    private readonly string _startNodeId;
    private readonly string[] _routeSegmentIds;
    private bool _completed;

    internal ConstructionUnitCommissioningTraversal(ConstructionSystem construction, Simulation simulation,
        string vehicleId, IReadOnlyList<string> routeSegmentIds)
    {
        ArgumentNullException.ThrowIfNull(routeSegmentIds);
        if (routeSegmentIds.Count == 0 || routeSegmentIds.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Construction commissioning requires a non-empty route.", nameof(routeSegmentIds));
        _construction = construction;
        _simulation = simulation;
        _vehicleId = vehicleId;
        var unit = construction.Units[vehicleId];
        _factoryId = construction.FactoryIdForUnit(vehicleId);
        _startNodeId = simulation.Vehicles[vehicleId].NodeId;
        if (!StringComparer.Ordinal.Equals(_startNodeId, construction.FactoryById(_factoryId).NodeId))
            throw new InvalidOperationException($"Construction unit {vehicleId} must begin commissioning at its manufacturing factory.");
        _routeSegmentIds = routeSegmentIds.ToArray();
    }

    public ConstructionUnitCommissioningReceipt Complete()
    {
        if (_completed) throw new InvalidOperationException("Construction commissioning traversal has already completed.");
        _simulation.MoveForCommissioning(_vehicleId, _routeSegmentIds);
        var destination = _simulation.Vehicles[_vehicleId].NodeId;
        var fingerprint = ConstructionUnitCommissioningReceipt.ComputeFingerprint(
            _vehicleId, _construction.Units[_vehicleId].Kind, _factoryId, _startNodeId, _routeSegmentIds, destination);
        _completed = true;
        var receipt = new ConstructionUnitCommissioningReceipt(_simulation, _vehicleId, _factoryId, _startNodeId,
            _routeSegmentIds, destination, fingerprint);
        _construction.RegisterIssuedCommissioningReceipt(receipt);
        return receipt;
    }
}
