namespace ConstructorBots.Simulation;

public enum RoadSurface { Dirt, Pavement }
public enum MobilityInterfaceKind { Wheels, Treads, Walking, Maglev }
public enum MobilityInterfaceSize { Small, Medium, Large, ExtraLarge }

/// <summary>Vehicle mobility hardware; size is a declared interface tier, not a physical measurement.</summary>
public sealed record VehicleMobilityProfile(MobilityInterfaceKind Kind, MobilityInterfaceSize Size);

/// <summary>Scenario-authored compatibility for one road technology. No global size matrix is assumed.</summary>
public sealed record RoadMobilityRequirement
{
    public RoadMobilityRequirement(MobilityInterfaceKind kind, params MobilityInterfaceSize[] allowedSizes)
    {
        ArgumentNullException.ThrowIfNull(allowedSizes);
        if (allowedSizes.Length == 0 || allowedSizes.Distinct().Count() != allowedSizes.Length)
            throw new ArgumentException("At least one unique compatible mobility size is required.", nameof(allowedSizes));
        Kind = kind;
        AllowedSizes = Array.AsReadOnly(allowedSizes.OrderBy(size => size).ToArray());
    }
    public MobilityInterfaceKind Kind { get; }
    public IReadOnlyList<MobilityInterfaceSize> AllowedSizes { get; }
    public bool Accepts(VehicleMobilityProfile? profile) => profile is not null
        && profile.Kind == Kind && AllowedSizes.Contains(profile.Size);
}

public sealed record RoadClassSpecification
{
    public RoadClassSpecification(RoadSurface surface, int maximumGrossWeight, int maximumPayloadWeight, int travelTicksOneWay,
        RoadMobilityRequirement? mobilityRequirement = null)
    {
        if (maximumGrossWeight <= 0 || maximumPayloadWeight <= 0 || maximumPayloadWeight > maximumGrossWeight || travelTicksOneWay <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumGrossWeight));
        Surface = surface;
        MaximumGrossWeight = maximumGrossWeight;
        MaximumPayloadWeight = maximumPayloadWeight;
        TravelTicksOneWay = travelTicksOneWay;
        MobilityRequirement = mobilityRequirement;
    }
    public RoadSurface Surface { get; }
    public int MaximumGrossWeight { get; }
    public int MaximumPayloadWeight { get; }
    public int TravelTicksOneWay { get; }
    public RoadMobilityRequirement? MobilityRequirement { get; }
}

public sealed record RoadVehicleProfile
{
    public RoadVehicleProfile(int emptyWeight, int weightPerCargoUnit, VehicleMobilityProfile? mobility = null)
    {
        if (emptyWeight <= 0 || weightPerCargoUnit <= 0)
            throw new ArgumentOutOfRangeException(nameof(emptyWeight));
        EmptyWeight = emptyWeight;
        WeightPerCargoUnit = weightPerCargoUnit;
        Mobility = mobility;
    }
    public int EmptyWeight { get; }
    public int WeightPerCargoUnit { get; }
    public VehicleMobilityProfile? Mobility { get; }
}

public sealed class MineRoadLane
{
    internal MineRoadLane(string id, string mineId, string mineNodeId, string transferPointId, string transferNodeId, string? destinationId, RoadClassSpecification dirt, RoadClassSpecification paved, int receiverThroughputPerCycle)
    {
        Id = id;
        MineId = mineId;
        TransferPointId = transferPointId;
        MineNodeId = mineNodeId;
        TransferNodeId = transferNodeId;
        DestinationId = destinationId;
        DirtSpecification = dirt;
        PavedSpecification = paved;
        ReceiverThroughputPerCycle = receiverThroughputPerCycle;
        Surface = dirt.Surface;
    }

    public string Id { get; }
    public string MineId { get; }
    public string TransferPointId { get; internal set; }
    public string MineNodeId { get; }
    public string TransferNodeId { get; internal set; }
    public string? DestinationId { get; internal set; }
    public RoadSurface Surface { get; internal set; }
    public RoadClassSpecification DirtSpecification { get; }
    public RoadClassSpecification PavedSpecification { get; }
    public int ReceiverThroughputPerCycle { get; }
    private RoadClassSpecification ActiveSpecification => Surface == RoadSurface.Dirt ? DirtSpecification : PavedSpecification;
    public int MaximumGrossWeight => ActiveSpecification.MaximumGrossWeight;
    public int MaximumPayloadWeight => ActiveSpecification.MaximumPayloadWeight;
    public int TravelTicksOneWay => ActiveSpecification.TravelTicksOneWay;
    public string? AssignedVehicleId { get; internal set; }
    public int UpgradeWorkCompleted { get; internal set; }
    public int UpgradeWorkRequired { get; internal set; }
    public bool IsUpgrading { get; internal set; }
    public bool IsReconfiguring { get; internal set; }
    /// <summary>The construction project currently responsible for this lane's pavement upgrade, when project-backed.</summary>
    public string? ConstructionProjectId { get; internal set; }
    /// <summary>A paved lane with an assigned, eligible service vehicle contributes to mine level.</summary>
    public bool IsOperational => Surface == RoadSurface.Pavement && !IsUpgrading && !IsReconfiguring && AssignedVehicleId is not null;
    public MineDeliveryTrip? ActiveTrip { get; internal set; }
}

public sealed class ResourceMine
{
    internal ResourceMine(string id, string nodeId, ResourceKind resource, int stock, int extractionPerCycle)
    {
        Id = id;
        NodeId = nodeId;
        Resource = resource;
        Stock = stock;
        ExtractionPerCycle = extractionPerCycle;
    }

    public string Id { get; }
    public string NodeId { get; }
    public ResourceKind Resource { get; }
    public int Stock { get; internal set; }
    public int ExtractionPerCycle { get; }
}

public enum MineDeliveryStage { Outbound, Returning, Completed }

public sealed class MineDeliveryTrip
{
    internal MineDeliveryTrip(string laneId, string vehicleId, string mineId, string transferPointId,
        ResourceKind resource, int delivered, int travelTicksOneWay, int remainingMineStock)
    {
        LaneId = laneId;
        VehicleId = vehicleId;
        MineId = mineId;
        TransferPointId = transferPointId;
        Resource = resource;
        Delivered = delivered;
        TravelTicksOneWay = travelTicksOneWay;
        RemainingMineStock = remainingMineStock;
        RemainingTicks = travelTicksOneWay;
    }

    public string LaneId { get; }
    public string VehicleId { get; }
    public string MineId { get; }
    public string TransferPointId { get; }
    public ResourceKind Resource { get; }
    public int Delivered { get; }
    public int TravelTicksOneWay { get; }
    public int TravelTicks => checked(TravelTicksOneWay * 2);
    public int RemainingMineStock { get; }
    public int RemainingTicks { get; internal set; }
    public MineDeliveryStage Stage { get; internal set; } = MineDeliveryStage.Outbound;
}

public sealed record MineDeliveryResult(string LaneId, string VehicleId, int Delivered,
    int TravelTicks, int RemainingMineStock, string TransferPointId);

public enum MineRoadReconfigurationState { Planned, InProgress, Complete, Stale }

/// <summary>A work-only endpoint rebuild for an idle mine-road service lane.</summary>
public sealed class MineRoadReconfigurationProject
{
    internal MineRoadReconfigurationProject(string id, MineRoadLane lane,
        string targetTransferPointId, string targetTransferNodeId, string? targetDestinationId, int workRequired)
    {
        Id = id;
        LaneId = lane.Id;
        SourceTransferPointId = lane.TransferPointId;
        SourceTransferNodeId = lane.TransferNodeId;
        SourceDestinationId = lane.DestinationId;
        TargetTransferPointId = targetTransferPointId;
        TargetTransferNodeId = targetTransferNodeId;
        TargetDestinationId = targetDestinationId;
        WorkRequired = workRequired;
    }

    public string Id { get; }
    public string LaneId { get; }
    public string SourceTransferPointId { get; }
    public string SourceTransferNodeId { get; }
    public string? SourceDestinationId { get; }
    public string TargetTransferPointId { get; }
    public string TargetTransferNodeId { get; }
    public string? TargetDestinationId { get; }
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public MineRoadReconfigurationState State { get; internal set; } = MineRoadReconfigurationState.Planned;
}

/// <summary>In-place pallet-to-warehouse construction lifecycle for one typed destination.</summary>
public sealed class PalletWarehouseUpgrade
{
    internal PalletWarehouseUpgrade(string destinationId, string materialFacilityId, ResourceKind material,
        int materialCost, int workRequired, int warehouseStorageCapacity)
    {
        DestinationId = destinationId;
        MaterialFacilityId = materialFacilityId;
        Material = material;
        MaterialCost = materialCost;
        WorkRequired = workRequired;
        WarehouseStorageCapacity = warehouseStorageCapacity;
    }
    public string DestinationId { get; }
    public string MaterialFacilityId { get; }
    public ResourceKind Material { get; }
    public int MaterialCost { get; }
    public int WorkRequired { get; }
    public int WorkCompleted { get; internal set; }
    public int WarehouseStorageCapacity { get; }
    public bool IsComplete { get; internal set; }
}

/// <summary>
/// Starter mine logistics: zero-cost dirt access, exclusive vehicle service lanes,
/// finite/rate-limited extraction, physical round trips, and paid paved upgrades.
/// Rates and load envelopes are explicit scenario parameters, not universal balance.
/// </summary>
public sealed class MineRoadSystem
{
    private readonly Simulation _simulation;
    private readonly LogisticsDestinationRegistry _destinations;
    private readonly SortedDictionary<string, ResourceMine> _mines = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, MineRoadLane> _lanes = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, PalletWarehouseUpgrade> _warehouseUpgrades = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, MineRoadReconfigurationProject> _reconfigurations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RoadVehicleProfile> _profiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, VehicleArchitectureResultant> _architectures = new(StringComparer.Ordinal);
    private readonly HashSet<string> _scenarioVehicleAssignments = new(StringComparer.Ordinal);

    private readonly RoadClassSpecification _dirt;
    private readonly RoadClassSpecification _paved;

    public MineRoadSystem(Simulation simulation, RoadClassSpecification dirt, RoadClassSpecification paved)
    {
        if (dirt.Surface != RoadSurface.Dirt || paved.Surface != RoadSurface.Pavement)
            throw new ArgumentException("Road specifications must define dirt first and pavement second.");
        _simulation = simulation;
        _destinations = new LogisticsDestinationRegistry(simulation);
        _dirt = dirt;
        _paved = paved;
    }
    public IReadOnlyDictionary<string, ResourceMine> Mines => _mines;
    public IReadOnlyDictionary<string, MineRoadLane> Lanes => _lanes;
    public IReadOnlyDictionary<string, PalletWarehouseUpgrade> WarehouseUpgrades => _warehouseUpgrades;
    public IReadOnlyDictionary<string, MineRoadReconfigurationProject> Reconfigurations => _reconfigurations;
    public LogisticsDestinationRegistry Destinations => _destinations;

    /// <summary>Counts completed paved lanes; a mine level is derived, never assigned.</summary>
    public int GetMineLevel(string mineId)
    {
        _ = MineById(mineId);
        return _lanes.Values.Count(lane => StringComparer.Ordinal.Equals(lane.MineId, mineId)
            && lane.IsOperational);
    }

    /// <summary>Returns the stable IDs of the completed paved lanes contributing to a mine's level.</summary>
    public IReadOnlyList<string> GetQualifyingLaneIds(string mineId)
    {
        _ = MineById(mineId);
        return _lanes.Values
            .Where(lane => StringComparer.Ordinal.Equals(lane.MineId, mineId)
                && lane.IsOperational)
            .Select(lane => lane.Id)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
    }

    public ResourceMine RegisterMine(string id, string nodeId, ResourceKind resource, int stock, int extractionPerCycle)
    {
        if (!_simulation.Tracks.ContainsNode(nodeId)) throw new InvalidOperationException($"Mine {id} references unknown node {nodeId}.");
        if (string.IsNullOrWhiteSpace(id) || stock < 0 || extractionPerCycle <= 0)
            throw new ArgumentOutOfRangeException(nameof(stock));
        var mine = new ResourceMine(id, nodeId, resource, stock, extractionPerCycle);
        if (!_mines.TryAdd(id, mine)) throw new InvalidOperationException($"Duplicate mine {id}.");
        _simulation.RecordConstructionEvent($"mine.registered:{id}:{resource}:stock={stock}:rate={extractionPerCycle}");
        return mine;
    }

    public MineRoadLane ConnectDirtRoad(string id, string mineId, string transferPointId, int receiverThroughputPerCycle)
    {
        var mine = MineById(mineId);
        if (!_simulation.Facilities.TryGetValue(transferPointId, out var receiver))
            throw new InvalidOperationException($"Unknown transfer point {transferPointId}.");
        if (!_simulation.Tracks.ContainsNode(receiver.NodeId))
            throw new InvalidOperationException($"Transfer point {transferPointId} has no registered network node.");
        if (mine.NodeId == receiver.NodeId) throw new InvalidOperationException("A mine road must connect distinct endpoints.");
        if (receiverThroughputPerCycle <= 0) throw new ArgumentOutOfRangeException(nameof(receiverThroughputPerCycle));
        var lane = new MineRoadLane(id, mineId, mine.NodeId, transferPointId, receiver.NodeId, null, _dirt, _paved, receiverThroughputPerCycle);
        if (!_lanes.TryAdd(id, lane)) throw new InvalidOperationException($"Duplicate mine road lane {id}.");
        _simulation.RecordConstructionEvent($"road.connected:{id}:Dirt:construction-cost=0:work=0:{mine.NodeId}->{receiver.NodeId}");
        return lane;
    }

    /// <summary>Connects a mine to a typed pallet or warehouse destination.</summary>
    public MineRoadLane ConnectDestinationRoad(string id, string mineId, string destinationId, int receiverThroughputPerCycle)
    {
        var mine = MineById(mineId);
        var destination = _destinations.Get(destinationId);
        if (mine.NodeId == destination.NodeId)
            throw new InvalidOperationException("A mine road must connect distinct endpoints.");
        if (receiverThroughputPerCycle <= 0)
            throw new ArgumentOutOfRangeException(nameof(receiverThroughputPerCycle));
        var lane = new MineRoadLane(id, mineId, mine.NodeId, destination.FacilityId,
            destination.NodeId, destination.Id, _dirt, _paved, receiverThroughputPerCycle);
        if (!_lanes.TryAdd(id, lane))
            throw new InvalidOperationException($"Duplicate mine road lane {id}.");
        _simulation.RecordConstructionEvent(
            $"road.connected:{id}:Dirt:destination={destination.Id}:construction-cost=0:work=0:{mine.NodeId}->{destination.NodeId}");
        return lane;
    }

    /// <summary>
    /// Begins an in-place pallet upgrade. Every lane serving the pallet must already be
    /// paved and idle; the upgrade consumes its declared material before work begins.
    /// </summary>
    public PalletWarehouseUpgrade BeginPalletWarehouseUpgrade(string destinationId, string materialFacilityId,
        ResourceKind material, int materialCost, int workRequired, int warehouseStorageCapacity)
    {
        var destination = _destinations.Get(destinationId);
        _simulation.EnsureFacilityAvailable(destination.FacilityId);
        _simulation.EnsureFacilityAvailable(materialFacilityId);
        if (destination.Kind != LogisticsDestinationKind.Pallet)
            throw new InvalidOperationException($"Destination {destinationId} is not a pallet.");
        if (_warehouseUpgrades.ContainsKey(destinationId))
            throw new InvalidOperationException($"Destination {destinationId} already has a warehouse upgrade record.");
        if (materialCost <= 0 || workRequired <= 0 || warehouseStorageCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(materialCost));
        var servingLanes = _lanes.Values.Where(lane => lane.DestinationId == destinationId).ToArray();
        if (servingLanes.Length == 0)
            throw new InvalidOperationException($"Pallet {destinationId} needs at least one connected service lane before upgrade.");
        if (servingLanes.Any(lane => lane.Surface != RoadSurface.Pavement || lane.IsUpgrading || lane.IsReconfiguring || lane.ActiveTrip is not null))
            throw new InvalidOperationException($"Every lane serving pallet {destinationId} must be paved and idle before warehouse upgrade.");
        var facility = _simulation.Facilities[destination.FacilityId];
        var currentTotal = facility.Stock.Items.Values.Aggregate(0, (total, value) => checked(total + value));
        if (warehouseStorageCapacity < currentTotal)
            throw new InvalidOperationException($"Warehouse capacity {warehouseStorageCapacity} is below current pallet stock {currentTotal}.");
        if (!_simulation.Facilities.TryGetValue(materialFacilityId, out var materialFacility))
            throw new InvalidOperationException($"Unknown upgrade material facility {materialFacilityId}.");
        materialFacility.Stock.EnsureCanRemove(material, materialCost);
        materialFacility.Stock.Remove(material, materialCost);
        var upgrade = new PalletWarehouseUpgrade(destinationId, materialFacilityId, material,
            materialCost, workRequired, warehouseStorageCapacity);
        _warehouseUpgrades.Add(destinationId, upgrade);
        _simulation.RecordConstructionEvent($"logistics.warehouse-upgrade.started:{destinationId}:material={material}:{materialCost}:work={workRequired}");
        return upgrade;
    }

    /// <summary>Advances the in-place pallet upgrade and changes its typed facility only at completion.</summary>
    public void AdvancePalletWarehouseUpgrade(string destinationId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        if (!_warehouseUpgrades.TryGetValue(destinationId, out var upgrade))
            throw new InvalidOperationException($"Destination {destinationId} has no warehouse upgrade in progress.");
        if (upgrade.IsComplete)
            throw new InvalidOperationException($"Warehouse upgrade for {destinationId} is already complete.");
        upgrade.WorkCompleted = Math.Min(upgrade.WorkRequired, checked(upgrade.WorkCompleted + workUnits));
        if (upgrade.WorkCompleted == upgrade.WorkRequired)
        {
            _destinations.UpgradePalletToWarehouse(destinationId, upgrade.WarehouseStorageCapacity);
            upgrade.IsComplete = true;
        }
        _simulation.RecordConstructionEvent($"logistics.warehouse-upgrade.worked:{destinationId}:{upgrade.WorkCompleted}/{upgrade.WorkRequired}:complete={upgrade.IsComplete}");
    }

    /// <summary>
    /// Starts a work-only rebuild of an idle lane's transfer endpoint. The new endpoint
    /// is applied only at completion; no materials, factory stock, or crew are consumed.
    /// </summary>
    public MineRoadReconfigurationProject BeginReconfiguration(string projectId, string laneId,
        string targetTransferPointId, int workRequired)
    {
        if (string.IsNullOrWhiteSpace(projectId) || _reconfigurations.ContainsKey(projectId))
            throw new InvalidOperationException($"Road reconfiguration project ID {projectId} is unavailable.");
        if (workRequired <= 0) throw new ArgumentOutOfRangeException(nameof(workRequired));
        var lane = LaneById(laneId);
        if (_reconfigurations.Values.Any(item => item.LaneId == laneId
            && item.State is not MineRoadReconfigurationState.Complete and not MineRoadReconfigurationState.Stale))
            throw new InvalidOperationException($"Lane {laneId} already has an active reconfiguration.");
        if (lane.IsUpgrading || lane.IsReconfiguring || lane.ActiveTrip is not null || lane.AssignedVehicleId is not null)
            throw new InvalidOperationException($"Lane {laneId} must be idle and have no assigned vehicle before reconfiguration.");

        if (!_simulation.Facilities.TryGetValue(targetTransferPointId, out var target))
            throw new InvalidOperationException($"Unknown transfer point {targetTransferPointId}.");
        if (!_simulation.Tracks.ContainsNode(target.NodeId))
            throw new InvalidOperationException($"Transfer point {targetTransferPointId} has no registered network node.");
        if (target.NodeId == lane.MineNodeId)
            throw new InvalidOperationException("A mine road must connect distinct endpoints.");
        if (StringComparer.Ordinal.Equals(targetTransferPointId, lane.TransferPointId))
            throw new InvalidOperationException("A road reconfiguration must change the transfer endpoint.");

        var targetDestination = _destinations.Destinations.Values
            .SingleOrDefault(item => StringComparer.Ordinal.Equals(item.FacilityId, targetTransferPointId));
        if (target.Kind is FacilityKind.Pallet or FacilityKind.Warehouse && targetDestination is null)
            throw new InvalidOperationException($"Logistics facility {targetTransferPointId} must be registered as a pallet or warehouse destination before road connection.");

        var project = new MineRoadReconfigurationProject(projectId, lane, targetTransferPointId,
            target.NodeId, targetDestination?.Id, workRequired);
        _reconfigurations.Add(project.Id, project);
        lane.IsReconfiguring = true;
        _simulation.RecordConstructionEvent(
            $"road.reconfiguration.planned:{project.Id}:{lane.Id}:{lane.TransferPointId}->{targetTransferPointId}:work={workRequired}:materials=none");
        return project;
    }

    /// <summary>Advances the lane endpoint rebuild; the new receiver is bound only at completion.</summary>
    public void AdvanceReconfiguration(string projectId, int workUnits)
    {
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        if (!_reconfigurations.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown road reconfiguration project {projectId}.");
        if (project.State == MineRoadReconfigurationState.Complete)
            throw new InvalidOperationException($"Road reconfiguration {projectId} is already complete.");
        if (project.State == MineRoadReconfigurationState.Stale)
            throw new InvalidOperationException($"Road reconfiguration {projectId} is stale and cannot advance.");

        var lane = LaneById(project.LaneId);
        if (!StringComparer.Ordinal.Equals(lane.TransferPointId, project.SourceTransferPointId)
            || !StringComparer.Ordinal.Equals(lane.TransferNodeId, project.SourceTransferNodeId)
            || !StringComparer.Ordinal.Equals(lane.DestinationId, project.SourceDestinationId))
        {
            project.State = MineRoadReconfigurationState.Stale;
            lane.IsReconfiguring = false;
            _simulation.RecordConstructionEvent($"road.reconfiguration.stale:{project.Id}:{lane.Id}:source-endpoint-changed");
            throw new InvalidOperationException($"Lane {lane.Id} changed after reconfiguration {project.Id} captured its source endpoint.");
        }

        var completed = Math.Min(project.WorkRequired, checked(project.WorkCompleted + workUnits));
        if (completed < project.WorkRequired)
        {
            project.WorkCompleted = completed;
            project.State = MineRoadReconfigurationState.InProgress;
            _simulation.RecordConstructionEvent($"road.reconfiguration.worked:{project.Id}:{completed}/{project.WorkRequired}:InProgress");
            return;
        }

        lane.TransferPointId = project.TargetTransferPointId;
        lane.TransferNodeId = project.TargetTransferNodeId;
        lane.DestinationId = project.TargetDestinationId;
        lane.IsReconfiguring = false;
        project.WorkCompleted = completed;
        project.State = MineRoadReconfigurationState.Complete;
        _simulation.RecordConstructionEvent(
            $"road.reconfiguration.completed:{project.Id}:{lane.Id}:{project.SourceTransferPointId}->{lane.TransferPointId}:work={completed}:materials=none");
    }

    internal IReadOnlyList<string> PrepareFacilityRelocation(string facilityId)
    {
        var affected = _lanes.Values.Where(lane => StringComparer.Ordinal.Equals(lane.TransferPointId, facilityId)).ToArray();
        if (affected.Any(lane => lane.IsUpgrading || lane.IsReconfiguring || lane.ActiveTrip is not null
            || lane.AssignedVehicleId is not null))
            throw new InvalidOperationException($"Facility {facilityId} cannot move while a connected mine-road lane is assigned, active, upgrading, or reconfiguring.");
        var destinationIds = _destinations.Destinations.Values
            .Where(destination => StringComparer.Ordinal.Equals(destination.FacilityId, facilityId))
            .Select(destination => destination.Id).ToHashSet(StringComparer.Ordinal);
        if (_warehouseUpgrades.Values.Any(upgrade => destinationIds.Contains(upgrade.DestinationId) && !upgrade.IsComplete))
            throw new InvalidOperationException($"Facility {facilityId} cannot move during a pallet/warehouse upgrade.");
        foreach (var lane in affected) lane.IsReconfiguring = true;
        return affected.Select(lane => lane.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
    }

    internal void CompleteFacilityRelocation(string facilityId, string newNodeId)
    {
        _destinations.RelocateFacility(facilityId, newNodeId);
        foreach (var lane in _lanes.Values.Where(item => StringComparer.Ordinal.Equals(item.TransferPointId, facilityId)))
        {
            lane.TransferNodeId = newNodeId;
            lane.IsReconfiguring = false;
        }
    }

    internal void CancelFacilityRelocation(string facilityId)
    {
        foreach (var lane in _lanes.Values.Where(item => StringComparer.Ordinal.Equals(item.TransferPointId, facilityId)))
            lane.IsReconfiguring = false;
    }

    public void RegisterVehicleProfile(string vehicleId, RoadVehicleProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!_simulation.Vehicles.ContainsKey(vehicleId)) throw new InvalidOperationException($"Unknown vehicle {vehicleId}.");
        if (!_profiles.TryAdd(vehicleId, profile)) throw new InvalidOperationException($"Vehicle profile already exists for {vehicleId}.");
    }

    /// <summary>
    /// Registers a commissioned chassis build against an explicitly scenario-sized road interface.
    /// Walking/tread declarations are compatibility metadata only; Physics gait and terrain evidence
    /// remain a separate prerequisite and are not inferred by this adapter.
    /// </summary>
    public void RegisterVehicleProfile(string vehicleId, RoadVehicleProfile profile,
        VehicleArchitectureResultant commissionedBuild)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(commissionedBuild);
        if (profile.EmptyWeight != commissionedBuild.DryMass)
            throw new InvalidOperationException("Road vehicle empty weight must match the commissioned chassis dry mass.");

        var expectedInterface = commissionedBuild.Locomotion.Mode switch
        {
            LocomotionMode.Wheels => MobilityInterfaceKind.Wheels,
            LocomotionMode.Treads => MobilityInterfaceKind.Treads,
            LocomotionMode.Bipedal or LocomotionMode.Tripedal or LocomotionMode.Quadrupedal
                or LocomotionMode.Hexapedal => MobilityInterfaceKind.Walking,
            _ => throw new InvalidOperationException(
                $"Locomotion mode {commissionedBuild.Locomotion.Mode} is not supported by the mine-road service adapter.")
        };
        if ((commissionedBuild.Locomotion.Environments & TravelEnvironment.Road) == 0)
            throw new InvalidOperationException("The commissioned chassis does not declare road travel.");
        if (profile.Mobility?.Kind != expectedInterface)
            throw new InvalidOperationException(
                $"Chassis locomotion {commissionedBuild.Locomotion.Mode} requires explicit road interface {expectedInterface}.");
        if (!_simulation.Vehicles.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Unknown vehicle {vehicleId}.");
        if (_profiles.ContainsKey(vehicleId) || _architectures.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle profile already exists for {vehicleId}.");

        _simulation.RegisterBuiltVehicle(vehicleId);
        _profiles.Add(vehicleId, profile);
        _architectures.Add(vehicleId, commissionedBuild);
    }

    private void EnsureRegisteredArchitectureCommissioned(string vehicleId)
    {
        if (_architectures.TryGetValue(vehicleId, out var architecture)
            && !_simulation.IsArchitectureBuildCommissioned(vehicleId, architecture))
            throw new InvalidOperationException(
                $"Vehicle {vehicleId} must be commissioned against its exact registered architecture build before mine-road service.");
    }

    private void EnsureVehicleMobilityCompatible(MineRoadLane lane, RoadVehicleProfile profile, string vehicleId)
    {
        var requirement = (lane.Surface == RoadSurface.Dirt ? lane.DirtSpecification : lane.PavedSpecification).MobilityRequirement;
        if (requirement is not null && !requirement.Accepts(profile.Mobility))
        {
            var actual = profile.Mobility is null ? "no mobility interface" : $"{profile.Mobility.Kind}/{profile.Mobility.Size}";
            var allowed = string.Join(",", requirement.AllowedSizes);
            throw new InvalidOperationException($"Vehicle {vehicleId} mobility {actual} is incompatible with {lane.Surface}; requires {requirement.Kind} with size [{allowed}].");
        }
    }

    /// <summary>Assigns a production vehicle only after its matching test-drive receipt has been consumed.</summary>
    public void AssignVehicle(string laneId, string vehicleId) =>
        AssignVehicleCore(laneId, vehicleId, allowScenarioFixture: false);

    /// <summary>Explicit fixture-only assignment for a registered scenario vehicle; never production dispatch.</summary>
    internal void AssignScenarioVehicle(string laneId, string vehicleId)
    {
        if (!_simulation.IsScenarioVehicle(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered as a scenario fixture.");
        AssignVehicleCore(laneId, vehicleId, allowScenarioFixture: true);
        _scenarioVehicleAssignments.Add(vehicleId);
    }

    private void AssignVehicleCore(string laneId, string vehicleId, bool allowScenarioFixture)
    {
        var lane = LaneById(laneId);
        if (lane.IsUpgrading || lane.IsReconfiguring) throw new InvalidOperationException($"Lane {laneId} is unavailable during upgrade or reconfiguration.");
        if (lane.AssignedVehicleId is not null) throw new InvalidOperationException($"Lane {laneId} already has an assigned vehicle.");
        if (_lanes.Values.Any(existing => existing.AssignedVehicleId == vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is already assigned to a mine-road lane.");
        if (!_profiles.TryGetValue(vehicleId, out var profile)) throw new InvalidOperationException($"Vehicle {vehicleId} has no road transport profile.");
        EnsureVehicleMobilityCompatible(lane, profile, vehicleId);
        if (!_simulation.Vehicles.TryGetValue(vehicleId, out var vehicle))
            throw new InvalidOperationException($"Unknown vehicle {vehicleId}.");
        if (!vehicle.IsCommissioned && !(allowScenarioFixture && _simulation.IsScenarioVehicle(vehicleId)
            && !_simulation.RequiresCommissioning(vehicleId)))
            throw new InvalidOperationException($"Vehicle {vehicleId} must complete simulation-backed test-drive commissioning before mine-road assignment.");
        EnsureRegisteredArchitectureCommissioned(vehicleId);
        if (vehicle.NodeId != lane.MineNodeId) throw new InvalidOperationException($"Vehicle {vehicleId} must be staged at mine endpoint {lane.MineNodeId}.");
        lane.AssignedVehicleId = vehicleId;
        _simulation.RecordConstructionEvent($"road.vehicle.assigned:{laneId}:{vehicleId}");
    }

    public void ReleaseVehicle(string laneId)
    {
        var lane = LaneById(laneId);
        if (lane.AssignedVehicleId is null) return;
        var vehicle = _simulation.Vehicles[lane.AssignedVehicleId];
        if (vehicle.NodeId != lane.MineNodeId || vehicle.CargoCount != 0)
            throw new InvalidOperationException("A lane vehicle can be released only at the mine endpoint with empty cargo.");
        var released = lane.AssignedVehicleId;
        lane.AssignedVehicleId = null;
        _simulation.RecordConstructionEvent($"road.vehicle.released:{lane.Id}:{released}");
    }

    public MineDeliveryTrip BeginDeliveryCycle(string laneId)
    {
        var lane = LaneById(laneId);
        if (lane.AssignedVehicleId is null) throw new InvalidOperationException($"Lane {laneId} has no assigned vehicle.");
        if (lane.IsUpgrading || lane.IsReconfiguring || lane.ActiveTrip is not null) throw new InvalidOperationException($"Lane {laneId} is unavailable.");
        if (lane.DestinationId is { } activeDestinationId
            && _warehouseUpgrades.TryGetValue(activeDestinationId, out var activeUpgrade)
            && !activeUpgrade.IsComplete)
            throw new InvalidOperationException($"Lane {lane.Id} is unavailable while destination {activeDestinationId} is being upgraded.");

        var vehicle = _simulation.Vehicles[lane.AssignedVehicleId];
        if (!vehicle.IsCommissioned && (!_scenarioVehicleAssignments.Contains(vehicle.Id)
            || _simulation.RequiresCommissioning(vehicle.Id)))
            throw new InvalidOperationException($"Vehicle {vehicle.Id} must be commissioned before beginning mine duties.");
        EnsureRegisteredArchitectureCommissioned(vehicle.Id);
        var profile = _profiles[vehicle.Id];
        EnsureVehicleMobilityCompatible(lane, profile, vehicle.Id);
        var mine = MineById(lane.MineId);
        var receiver = _simulation.Facilities[lane.TransferPointId];

        if (vehicle.NodeId != mine.NodeId) throw new InvalidOperationException($"Vehicle {vehicle.Id} is not at mine {mine.Id}.");
        if (vehicle.CargoCount != 0) throw new InvalidOperationException($"Vehicle {vehicle.Id} must begin a mine delivery cycle with empty cargo.");
        if ((vehicle.Tools & (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            != (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            throw new InvalidOperationException($"Vehicle {vehicle.Id} requires mining and cargo-handling tools.");
        if (profile.EmptyWeight > lane.MaximumGrossWeight)
            throw new InvalidOperationException($"Vehicle {vehicle.Id} exceeds road gross-weight limit.");
        var payloadByRoad = lane.MaximumPayloadWeight / profile.WeightPerCargoUnit;
        var payloadByGross = (lane.MaximumGrossWeight - profile.EmptyWeight) / profile.WeightPerCargoUnit;
        var architecturePayload = int.MaxValue;
        var architectureGross = int.MaxValue;
        if (_architectures.TryGetValue(vehicle.Id, out var commissionedBuild))
        {
            if (!commissionedBuild.Transactors.Contains(VehicleTransactorKind.Drill)
                || !commissionedBuild.Transactors.Contains(VehicleTransactorKind.CargoManipulator))
                throw new InvalidOperationException(
                    $"Commissioned build {commissionedBuild.ChassisId} requires Drill and CargoManipulator transactors for mine delivery.");
            architecturePayload = commissionedBuild.PayloadCapacity / profile.WeightPerCargoUnit;
            architectureGross = (commissionedBuild.MaximumGrossMass - commissionedBuild.DryMass)
                / profile.WeightPerCargoUnit;
        }
        var quantity = Math.Min(Math.Min(mine.Stock, mine.ExtractionPerCycle),
            Math.Min(vehicle.CargoCapacity, Math.Min(lane.ReceiverThroughputPerCycle,
                Math.Min(payloadByRoad, Math.Min(payloadByGross, Math.Min(architecturePayload, architectureGross))))));
        if (quantity <= 0) throw new InvalidOperationException($"No deliverable load fits mine {mine.Id} and road {lane.Id}.");
        if (lane.DestinationId is { } destinationId)
        {
            var destination = _destinations.Get(destinationId);
            if (!destination.CanReceiveFrom(lane.Surface))
                throw new InvalidOperationException($"Destination {destination.Id} requires {destination.MinimumRoadSurface} access.");
            destination.EnsureCanReceive(receiver.Stock, mine.Resource, quantity);
        }
        else
        {
            receiver.Stock.EnsureCanAdd(mine.Resource, quantity);
        }
        vehicle.Cargo.EnsureCanAdd(mine.Resource, quantity);

        vehicle.Cargo.Add(mine.Resource, quantity);
        mine.Stock -= quantity;
        _simulation.RecordCargoTransfer(
            new CargoEndpoint(CargoEndpointKind.Mine, mine.Id),
            new CargoEndpoint(CargoEndpointKind.Vehicle, vehicle.Id),
            vehicle.Id, CargoManifest.Single(mine.Resource, quantity));
        var trip = new MineDeliveryTrip(lane.Id, vehicle.Id, mine.Id, receiver.Id,
            mine.Resource, quantity, lane.TravelTicksOneWay, mine.Stock);
        lane.ActiveTrip = trip;
        _simulation.RecordConstructionEvent($"mine.extracted:{mine.Id}:{vehicle.Id}:{mine.Resource}:{quantity}");
        _simulation.RecordConstructionEvent($"road.trip.started:{lane.Id}:{vehicle.Id}:{quantity}:outbound={trip.RemainingTicks}");
        return trip;
    }

    /// <summary>
    /// Advances every active mine-road service lane on one deterministic shared tick stream.
    /// Each logical tick advances each lane that was active at that tick exactly once, in
    /// ordinal lane-ID order. This coordinates independent lane trips; it is not a traffic,
    /// collision, or aggregate receiver-capacity scheduler.
    /// </summary>
    public IReadOnlyList<MineDeliveryResult> AdvanceAllLanes(int ticks)
    {
        if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));

        var started = _lanes.Values
            .Where(lane => lane.ActiveTrip is not null)
            .Select(lane => (LaneId: lane.Id, Trip: lane.ActiveTrip!))
            .ToArray();
        if (started.Length == 0)
            return Array.Empty<MineDeliveryResult>();

        for (var tick = 0; tick < ticks; tick++)
        {
            var activeLaneIds = _lanes.Values
                .Where(lane => lane.ActiveTrip is not null)
                .Select(lane => lane.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();

            foreach (var laneId in activeLaneIds)
                AdvanceLane(laneId, 1);
        }

        return started
            .Where(item => item.Trip.Stage == MineDeliveryStage.Completed)
            .OrderBy(item => item.LaneId, StringComparer.Ordinal)
            .Select(item => new MineDeliveryResult(item.Trip.LaneId, item.Trip.VehicleId,
                item.Trip.Delivered, item.Trip.TravelTicks, item.Trip.RemainingMineStock,
                item.Trip.TransferPointId))
            .ToArray();
    }

    public void AdvanceLane(string laneId, int ticks)
    {
        if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
        var lane = LaneById(laneId);
        var trip = lane.ActiveTrip ?? throw new InvalidOperationException($"Lane {laneId} has no active delivery trip.");
        var vehicle = _simulation.Vehicles[trip.VehicleId];
        var receiver = _simulation.Facilities[trip.TransferPointId];

        for (var tick = 0; tick < ticks && trip.Stage != MineDeliveryStage.Completed; tick++)
        {
            if (trip.RemainingTicks > 1)
            {
                trip.RemainingTicks--;
                continue;
            }

            if (trip.Stage == MineDeliveryStage.Outbound)
            {
                if (lane.DestinationId is { } destinationId)
                {
                    var destination = _destinations.Get(destinationId);
                    if (!destination.CanReceiveFrom(lane.Surface))
                        throw new InvalidOperationException($"Destination {destination.Id} requires {destination.MinimumRoadSurface} access.");
                    destination.EnsureCanReceive(receiver.Stock, trip.Resource, trip.Delivered);
                }
                else
                {
                    receiver.Stock.EnsureCanAdd(trip.Resource, trip.Delivered);
                }
                vehicle.Cargo.Remove(trip.Resource, trip.Delivered);
                receiver.Stock.Add(trip.Resource, trip.Delivered);
                _simulation.RecordCargoTransfer(
                    new CargoEndpoint(CargoEndpointKind.Vehicle, vehicle.Id),
                    new CargoEndpoint(CargoEndpointKind.Facility, receiver.Id),
                    vehicle.Id, CargoManifest.Single(trip.Resource, trip.Delivered));
                vehicle.NodeId = lane.TransferNodeId;
                trip.Stage = MineDeliveryStage.Returning;
                trip.RemainingTicks = trip.TravelTicksOneWay;
                _simulation.RecordConstructionEvent($"road.vehicle.arrived:{lane.Id}:{vehicle.Id}:{lane.TransferNodeId}");
                _simulation.RecordConstructionEvent($"mine.resource.delivered:{trip.MineId}:{receiver.Id}:{trip.Resource}:{trip.Delivered}");
                _simulation.RecordConstructionEvent($"road.trip.returning:{lane.Id}:{vehicle.Id}:ticks={trip.RemainingTicks}");
            }
            else
            {
                vehicle.NodeId = lane.MineNodeId;
                trip.Stage = MineDeliveryStage.Completed;
                lane.ActiveTrip = null;
                _simulation.RecordConstructionEvent($"road.vehicle.returned:{lane.Id}:{vehicle.Id}:{lane.MineNodeId}");
                _simulation.RecordConstructionEvent($"road.trip.completed:{lane.Id}:{vehicle.Id}");
            }
        }
    }

    public MineDeliveryResult DeliverCycle(string laneId)
    {
        var trip = BeginDeliveryCycle(laneId);
        AdvanceLane(laneId, trip.TravelTicks);
        return new MineDeliveryResult(trip.LaneId, trip.VehicleId, trip.Delivered,
            trip.TravelTicks, trip.RemainingMineStock, trip.TransferPointId);
    }

    public void BeginPavementUpgrade(string laneId, string materialFacilityId, ResourceKind material, int materialCost, int workRequired)
    {
        var lane = LaneById(laneId);
        if (lane.Surface == RoadSurface.Pavement || lane.IsUpgrading || lane.IsReconfiguring)
            throw new InvalidOperationException($"Lane {laneId} cannot begin this upgrade.");
        if (materialCost <= 0 || workRequired <= 0) throw new ArgumentOutOfRangeException(nameof(materialCost));
        if (!_simulation.Facilities.TryGetValue(materialFacilityId, out var stock))
            throw new InvalidOperationException($"Unknown upgrade material facility {materialFacilityId}.");
        if (lane.AssignedVehicleId is not null) throw new InvalidOperationException("A lane must be unassigned before it can be upgraded.");
        stock.Stock.Remove(material, materialCost);
        lane.UpgradeWorkCompleted = 0;
        lane.UpgradeWorkRequired = workRequired;
        lane.IsUpgrading = true;
        _simulation.RecordConstructionEvent($"road.upgrade.started:{lane.Id}:{material}:{materialCost}:work={workRequired}");
    }

    public void AdvancePavementUpgrade(string laneId, int workUnits)
    {
        var lane = LaneById(laneId);
        if (!lane.IsUpgrading) throw new InvalidOperationException($"Lane {laneId} has no active upgrade.");
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        var completed = Math.Min(lane.UpgradeWorkRequired, checked(lane.UpgradeWorkCompleted + workUnits));
        lane.UpgradeWorkCompleted = completed;
        if (completed == lane.UpgradeWorkRequired)
        {
            lane.Surface = lane.PavedSpecification.Surface;
            lane.IsUpgrading = false;
        }
        _simulation.RecordConstructionEvent($"road.upgrade.worked:{lane.Id}:{lane.Surface}:{completed}/{lane.UpgradeWorkRequired}");
    }

    /// <summary>
    /// Starts paving through an existing ConstructionSystem project. The project must
    /// target this mine's site, have no prior work, and reserve its own equipment and
    /// material manifest; MineRoadSystem does not duplicate or consume those resources.
    /// </summary>
    public void BeginPavementUpgrade(string laneId, ConstructionSystem construction, string projectId)
    {
        ArgumentNullException.ThrowIfNull(construction);
        if (!construction.IsBoundTo(_simulation))
            throw new InvalidOperationException("ConstructionSystem belongs to a different Simulation instance.");
        var lane = LaneById(laneId);
        if (lane.Surface == RoadSurface.Pavement || lane.IsUpgrading)
            throw new InvalidOperationException($"Lane {laneId} cannot begin this upgrade.");
        if (lane.AssignedVehicleId is not null || lane.ActiveTrip is not null || lane.IsReconfiguring)
            throw new InvalidOperationException("A lane must be unassigned and idle before it can be upgraded.");
        if (lane.ConstructionProjectId is not null
            || _lanes.Values.Any(other => other.ConstructionProjectId == projectId))
            throw new InvalidOperationException($"Construction project {projectId} is already bound to a mine-road lane.");
        if (!construction.Projects.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown construction project {projectId}.");
        if (project.State == ConstructionProjectState.WorkComplete || project.WorkCompleted != 0)
            throw new InvalidOperationException($"Construction project {projectId} must be unused and incomplete.");
        if (!project.IsApproved)
            throw new InvalidOperationException($"Construction project {projectId} must be approved before it can be bound to a mine-road upgrade.");
        var site = _simulation.Facilities[project.SiteFacilityId];
        if (!StringComparer.Ordinal.Equals(site.NodeId, lane.MineNodeId))
            throw new InvalidOperationException($"Construction project {projectId} must be staged at mine endpoint {lane.MineNodeId}.");
        lane.UpgradeWorkCompleted = 0;
        lane.UpgradeWorkRequired = project.WorkRequired;
        lane.ConstructionProjectId = projectId;
        lane.IsUpgrading = true;
        _simulation.RecordConstructionEvent($"road.upgrade.project-bound:{lane.Id}:{projectId}:work={project.WorkRequired}");
    }

    /// <summary>Advances the bound construction project and paves the lane only after its crew/material-gated work completes.</summary>
    public void AdvancePavementUpgrade(string laneId, ConstructionSystem construction, int workUnits)
    {
        ArgumentNullException.ThrowIfNull(construction);
        if (!construction.IsBoundTo(_simulation))
            throw new InvalidOperationException("ConstructionSystem belongs to a different Simulation instance.");
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        var lane = LaneById(laneId);
        if (!lane.IsUpgrading || lane.ConstructionProjectId is not { } projectId)
            throw new InvalidOperationException($"Lane {laneId} has no project-backed pavement upgrade.");
        construction.Advance(projectId, workUnits);
        var project = construction.Projects[projectId];
        lane.UpgradeWorkCompleted = project.WorkCompleted;
        if (project.State == ConstructionProjectState.WorkComplete)
        {
            lane.Surface = lane.PavedSpecification.Surface;
            lane.IsUpgrading = false;
        }
        _simulation.RecordConstructionEvent($"road.upgrade.project-worked:{lane.Id}:{projectId}:{lane.Surface}:{lane.UpgradeWorkCompleted}/{lane.UpgradeWorkRequired}:{project.State}");
    }
    private ResourceMine MineById(string id) => _mines.TryGetValue(id, out var mine)
        ? mine : throw new InvalidOperationException($"Unknown mine {id}.");
    private MineRoadLane LaneById(string id) => _lanes.TryGetValue(id, out var lane)
        ? lane : throw new InvalidOperationException($"Unknown mine road lane {id}.");
}
