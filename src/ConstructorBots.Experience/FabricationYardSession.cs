using System.Text.Json;
using ConstructorBots.Simulation;
using TheSingularityWorkshop.FSM_UserIO;
using SimulationWorld = ConstructorBots.Simulation.Simulation;

namespace ConstructorBots.Experience;

public sealed record FabricationYardVehicleSnapshot(
    string Id,
    string NodeId,
    int Energy,
    int BatteryCapacity,
    int CargoCount,
    IReadOnlyDictionary<ResourceKind, int> Cargo);

public sealed record ConstructionBotDispatchRequest(string WorkcellId, string VehicleId, string ProjectId);

public sealed record FabricationYardInteractionFeedback(
    bool Accepted,
    string Message,
    ConstructionBotWorkSnapshot? ConstructionBotWork);

public sealed record FabricationYardCorridorSnapshot(
    string CorridorId,
    long Revision,
    string Mode,
    string WorldSnapshotId,
    string CoordinateFrameId,
    string LengthUnitId,
    string Technology,
    int LaneCount,
    IReadOnlyList<CorridorWaypoint> Waypoints,
    IReadOnlyList<string> SegmentIds,
    string ConstructionState,
    string PhysicalFeasibility,
    long? InstructionRevision,
    int InstructionCount,
    IReadOnlyList<string> InstructionFunctions,
    IReadOnlyList<decimal> InstructionGradesPercent);

public sealed record FabricationYardSnapshot(
    string ProjectId,
    string ProjectState,
    int WorkCompleted,
    int WorkRequired,
    bool MaterialsCommitted,
    string LaneSurface,
    bool LaneIsUpgrading,
    bool LaneIsOperational,
    int MineLevel,
    int MineStock,
    int BridgeKitAtSite,
    int RawOreAtSite,
    int BridgeKitSourceRemaining,
    int RawOreSourceRemaining,
    int YardRawOre,
    ResourceDeliveryOrderSnapshot? BridgeKitOrder,
    ResourceDeliveryOrderSnapshot? RawOreOrder,
    IReadOnlyList<FabricationYardVehicleSnapshot> Vehicles,
    IReadOnlyList<string> RecentEvents,
    int LiveTrackNodeCount,
    int LiveTrackSegmentCount,
    FabricationYardCorridorSnapshot? CorridorDesign,
    bool SecondLaneProjectCreated,
    string? SecondLaneProjectState,
    int SecondLaneWorkCompleted,
    int SecondLaneWorkRequired,
    bool SecondLaneMaterialsCommitted,
    string? SecondLaneSurface,
    bool SecondLaneIsUpgrading,
    bool SecondLaneIsOperational,
    ResourceDeliveryOrderSnapshot? SecondLaneBridgeKitOrder,
    ResourceDeliveryOrderSnapshot? SecondLaneRawOreOrder,
    bool SecondLaneServiceHaulerAssigned,
    bool DualLaneDeliveryActive,
    int DualLaneDeliveredQuantity,
    IReadOnlyList<MineDeliveryResult> LastDualLaneDeliveries)
{
    public ConstructionBotWorkSnapshot? ConstructionBotWork { get; init; }
    public int BotWorkcellRawOre { get; init; }
    public ResourceDeliveryOrderSnapshot? BotWorkcellRawOreOrder { get; init; }
    public string? BotOutputFacilityKind { get; init; }

    public bool CanAdvanceBridgeKitOrder =>
        BridgeKitOrder is not null && BridgeKitOrder.Status != ResourceDeliveryOrderStatus.Completed;

    public bool CanAdvanceRawOreOrder =>
        RawOreOrder is not null && RawOreOrder.Status != ResourceDeliveryOrderStatus.Completed;

    public bool CanDispatchBotWorkcellRawOre =>
        BotWorkcellRawOre == 0 && BotWorkcellRawOreOrder is null
        && ConstructionBotWork?.AgentState == "Staged";

    public bool CanAdvanceBotWorkcellRawOreOrder =>
        BotWorkcellRawOreOrder is not null
        && BotWorkcellRawOreOrder.Status != ResourceDeliveryOrderStatus.Completed;

    public bool CanAdvanceConstruction =>
        ProjectState != ConstructionProjectState.WorkComplete.ToString();

    public bool CanAssignServiceHauler =>
        LaneSurface == RoadSurface.Pavement.ToString() && !LaneIsUpgrading && !LaneIsOperational;

    public bool CanDeliverMineOre => LaneIsOperational && MineStock > 0;

    public bool CanCreateSecondLaneProject => LaneIsOperational && !SecondLaneProjectCreated;

    public bool CanDispatchSecondLaneBridgeKit => SecondLaneProjectCreated && SecondLaneBridgeKitOrder is null;

    public bool CanDispatchSecondLaneRawOre => SecondLaneProjectCreated && SecondLaneRawOreOrder is null;

    public bool CanAdvanceSecondLaneBridgeKitOrder =>
        SecondLaneBridgeKitOrder is not null && SecondLaneBridgeKitOrder.Status != ResourceDeliveryOrderStatus.Completed;

    public bool CanAdvanceSecondLaneRawOreOrder =>
        SecondLaneRawOreOrder is not null && SecondLaneRawOreOrder.Status != ResourceDeliveryOrderStatus.Completed;

    public bool CanAdvanceSecondLaneConstruction =>
        SecondLaneProjectCreated && SecondLaneProjectState != ConstructionProjectState.WorkComplete.ToString();

    public bool CanAssignSecondServiceHauler =>
        SecondLaneSurface == RoadSurface.Pavement.ToString()
        && !SecondLaneIsUpgrading && !SecondLaneServiceHaulerAssigned;

    public bool CanStartDualLaneDelivery =>
        LaneIsOperational && SecondLaneIsOperational && !DualLaneDeliveryActive && MineStock >= 2;

    public bool CanAdvanceAllLanes => DualLaneDeliveryActive;
}

/// <summary>
/// A disposable, in-memory browser experience adapter over the authoritative simulation.
/// It translates visitor commands into existing Simulation, ConstructionSystem, and
/// MineRoadSystem operations; it does not duplicate logistics or construction rules.
/// </summary>
public sealed class FabricationYardSession : IDisposable
{
    public const string ProjectId = "yard-road-paving";
    public const string ConstructionBotVehicleId = "yard-construction-bot-unit";
    public const string ConstructionBotProjectId = "yard-construction-bot-work";
    public const string ConstructionBotDispatchIntent = "workshop.construction.machine-dispatch";
    public const string ConstructionBotDispatchCapability = "construction.machine-dispatch";
    public const string ConstructionBotDispatchPayloadSchema = "workshop.construction.machine-dispatch.v1";

    /// <summary>
    /// Declares the Experience action capability. This describes an available form of
    /// interaction; the host must still authorize the inspected workcell and the Simulation
    /// validates the requested workcell, vehicle, and project before dispatch.
    /// </summary>
    public static IReadOnlyList<InteractionCapability> DeclaredInteractionCapabilities { get; } =
        Array.AsReadOnly(new[]
        {
            new InteractionCapability(ConstructionBotDispatchCapability, InteractionMode.Act)
        });

    public static bool DeclaresInteractionCapability(string name, InteractionMode mode) =>
        DeclaredInteractionCapabilities.Any(capability =>
            string.Equals(capability.Name, name, StringComparison.Ordinal)
            && capability.Mode == mode);
    public const string BotWorkcellFacilityId = "yard-bot-workcell";
    public const string BotWorkcellRawOreOrderId = "yard-bot-workcell-rawore-order";
    public const string BotOutputFacilityId = "yard-construction-bot-work-output";
    public const string BridgeKitOrderId = "yard-bridge-kit-order";
    public const string RawOreOrderId = "yard-raw-ore-order";
    public const string SecondLaneProjectId = "yard-second-lane-paving";
    public const string SecondLaneId = "yard-mine-lane-2";
    public const string SecondLaneBridgeKitOrderId = "yard-second-lane-bridgekit-order";
    public const string SecondLaneRawOreOrderId = "yard-second-lane-rawore-order";

    private readonly SimulationWorld _simulation;
    private readonly ConstructionSystem _construction;
    private readonly MineRoadSystem _roads;
    private readonly ResourceSource _bridgeKitSource;
    private readonly ResourceSource _rawOreSource;
    private readonly Vehicle _bridgeKitHauler;
    private readonly Vehicle _rawOreHauler;
    private readonly Vehicle _serviceHauler;
    private readonly Vehicle _secondServiceHauler;
    private bool _serviceHaulerAssigned;
    private bool _secondServiceHaulerAssigned;
    private string? _playerMineHaulerId;
    private IReadOnlyList<MineDeliveryResult> _lastDualLaneDeliveries = [];
    private CorridorAlignment? _corridorDesign;
    private RoadTechnology _corridorTechnology;
    private int _corridorLaneCount;
    private RoadSegmentInstructionSet? _corridorInstructions;
    private ConstructionBotWorkAgent? _constructionBotWorkAgent;
    private bool _disposed;

    /// <summary>Shared authoritative world used by scoped experience adapters.</summary>
    internal SimulationWorld World => _simulation;

    /// <summary>Read-only vehicle location query for experience integration and acceptance checks.</summary>
    public string? GetVehicleNode(string vehicleId) =>
        _simulation.Vehicles.TryGetValue(vehicleId, out var vehicle) ? vehicle.NodeId : null;

    public string? PlayerMineHaulerId => _playerMineHaulerId;

    public bool CanAssignPlayerMineHauler
    {
        get
        {
            var lane = _roads.Lanes["yard-mine-lane"];
            return _serviceHaulerAssigned && lane.IsOperational
                && lane.AssignedVehicleId == _serviceHauler.Id && lane.ActiveTrip is null
                && _serviceHauler.NodeId == lane.MineNodeId && _serviceHauler.CargoCount == 0;
        }
    }

    public bool CanDeliverPlayerMineOre
    {
        get
        {
            var lane = _roads.Lanes["yard-mine-lane"];
            return _playerMineHaulerId is not null && lane.AssignedVehicleId == _playerMineHaulerId
                && lane.ActiveTrip is null && _roads.Mines["yard-mine"].Stock > 0;
        }
    }

    public bool CanReleasePlayerMineHauler
    {
        get
        {
            if (_playerMineHaulerId is null) return false;
            var lane = _roads.Lanes["yard-mine-lane"];
            return lane.AssignedVehicleId == _playerMineHaulerId && lane.ActiveTrip is null
                && _simulation.Vehicles.TryGetValue(_playerMineHaulerId, out var vehicle)
                && vehicle.NodeId == lane.MineNodeId && vehicle.CargoCount == 0;
        }
    }

    public FabricationYardSession()
    {
        _simulation = new SimulationWorld();
        _simulation.Tracks.AddNode(new TrackNode("yard", 0, 0));
        _simulation.Tracks.AddNode(new TrackNode("deposit", 1, 0));
        _simulation.Tracks.AddNode(new TrackNode("construction-site", 2, 0));
        _simulation.Tracks.Add(new TrackSegment("yard-deposit", "yard", "deposit", 1));
        _simulation.Tracks.Add(new TrackSegment("deposit-site", "deposit", "construction-site", 1));

        var site = new Facility("fabrication-site", "construction-site", FacilityKind.Warehouse, new Inventory());
        var warehouse = new Facility("yard-warehouse", "yard", FacilityKind.Warehouse, new Inventory());
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.BridgeKit, 2);
        var botWorkcellStock = new Inventory();
        _simulation.AddFacility(site);
        _simulation.AddFacility(warehouse);
        _simulation.AddFacility(new Facility("yard-factory-stock", "construction-site", FacilityKind.Warehouse, factoryStock));
        _simulation.AddFacility(new Facility(BotWorkcellFacilityId, "construction-site", FacilityKind.Warehouse, botWorkcellStock));

        _simulation.Design.Place(new DesignElement(
            "yard-pavement-plan", "infrastructure.road.pavement", 3, 0, 2, 1, ["road-in", "road-out"]));

        _construction = new ConstructionSystem(_simulation);
        _construction.RegisterFactory(new ConstructionFactory("yard-roadworks", "construction-site", factoryStock));
        _construction.ManufactureUnit("yard-roadworks", "yard-crane-unit", ConstructionUnitKind.Crane,
            batteryCapacity: 20, cargoCapacity: 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });
        var craneCommissioningReceipt = _construction.BeginUnitCommissioning("yard-crane-unit",
            ["deposit-site", "deposit-site"]).Complete();
        _construction.CommissionUnit(craneCommissioningReceipt);

        _construction.ManufactureUnit("yard-roadworks", ConstructionBotVehicleId, ConstructionUnitKind.ConstructionBot,
            batteryCapacity: 10, cargoCapacity: 1,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });
        var botCommissioningReceipt = _construction.BeginUnitCommissioning(ConstructionBotVehicleId,
            ["deposit-site", "deposit-site"]).Complete();
        _construction.CommissionUnit(botCommissioningReceipt);

        _simulation.Design.Place(new DesignElement(
            "yard-constructor-bot-plan", "constructorbots.worksite.v1", 0, 0, 3, 2, ["material-in", "power-out"]));
        var botProject = _construction.CreateProject(
            ConstructionBotProjectId,
            "yard-constructor-bot-plan",
            BotWorkcellFacilityId,
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.ConstructionBot] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 },
            workRequired: 3,
            plannedOutputKind: FacilityKind.Refinery);
        _construction.ApproveProject(botProject.Id);

        var project = _construction.CreateProject(ProjectId, "yard-pavement-plan", site.Id,
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.BridgeKit] = 2,
                [ResourceKind.RawOre] = 1
            },
            workRequired: 3);
        _construction.ApproveProject(project.Id);

        _roads = new MineRoadSystem(_simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 30, 20, 1),
            new RoadClassSpecification(RoadSurface.Pavement, 60, 40, 1));
        var mine = _roads.RegisterMine("yard-mine", site.NodeId, ResourceKind.RawOre, stock: 10, extractionPerCycle: 1);
        _roads.ConnectDirtRoad("yard-mine-lane", mine.Id, warehouse.Id, receiverThroughputPerCycle: 8);
        _roads.BeginPavementUpgrade("yard-mine-lane", _construction, project.Id);

        _bridgeKitSource = new ResourceSource(
            new ResourceAcquisitionProfile("yard-bridgekit-deposit", ResourceKind.BridgeKit,
                ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
                new ResourceCaptureRate(unitsPerWorkCycle: 2, workTicksPerCycle: 1)),
            initialStock: 5);
        _rawOreSource = new ResourceSource(
            new ResourceAcquisitionProfile("yard-rawore-deposit", ResourceKind.RawOre,
                ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
                new ResourceCaptureRate(unitsPerWorkCycle: 1, workTicksPerCycle: 1)),
            initialStock: 3);
        _simulation.RegisterResourceSource(_bridgeKitSource, "deposit");
        _simulation.RegisterResourceSource(_rawOreSource, "deposit");

        _bridgeKitHauler = new Vehicle("yard-bridgekit-hauler", VehicleRole.Transfer, "yard",
            batteryCapacity: 30, cargoCapacity: 5, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        _rawOreHauler = new Vehicle("yard-rawore-hauler", VehicleRole.Transfer, "yard",
            batteryCapacity: 30, cargoCapacity: 5, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        _serviceHauler = new Vehicle("yard-service-hauler", VehicleRole.Transfer, "construction-site",
            batteryCapacity: 20, cargoCapacity: 8, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        _secondServiceHauler = new Vehicle("yard-service-hauler-2", VehicleRole.Transfer, "construction-site",
            batteryCapacity: 20, cargoCapacity: 8, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        _simulation.AddScenarioVehicle(_bridgeKitHauler);
        _simulation.AddScenarioVehicle(_rawOreHauler);
        _simulation.AddScenarioVehicle(_serviceHauler);
        _simulation.AddScenarioVehicle(_secondServiceHauler);
    }

    /// <summary>
    /// Creates or revises a player-authored road corridor using the existing immutable
    /// design and build-plan contracts. This is design intent only: it does not alter
    /// the live track network, inspect Physics terrain, approve construction, or move vehicles.
    /// </summary>
    public FabricationYardCorridorSnapshot DraftRoadCorridor(
        long viaX, long viaY, long viaZ, long endX, long endY, long endZ,
        RoadTechnology technology, int laneCount)
    {
        if (!Enum.IsDefined(technology))
            throw new ArgumentOutOfRangeException(nameof(technology));
        if (laneCount is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(laneCount), "The design bench supports one through eight declared lanes.");

        var world = _corridorDesign?.World ?? new WorldSnapshotReference(
            "world:fabrication-yard-design-grid",
            "region:fabrication-yard",
            "snapshot:browser-local-design-session",
            "game-local-z-up",
            "gameplay-grid-unit",
            "local-zero",
            positiveVerticalAxis: 1,
            revision: 1);
        var waypoints = new[]
        {
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(viaX, viaY, viaZ),
            new CorridorWaypoint(endX, endY, endZ)
        };
        var candidate = _corridorDesign is null
            ? new CorridorAlignment("yard-player-corridor", CorridorMode.Road,
                "yard-port", "mine-port", world, waypoints)
            : _corridorDesign.Revise(_corridorDesign.Revision, waypoints, world);
        var snapshot = CreateCorridorSnapshot(candidate, technology, laneCount);

        // Publish the new design revision only after alignment and declared attributes validate.
        _corridorDesign = candidate;
        _corridorTechnology = technology;
        _corridorLaneCount = laneCount;
        _corridorInstructions = null;
        return snapshot;
    }

    /// <summary>
    /// Authors a complete, ordered instruction set for the current road revision.
    /// A later geometry edit invalidates this set; declared grade/function remain design
    /// metadata and do not establish terrain, construction, or traversal feasibility.
    /// </summary>
    public FabricationYardCorridorSnapshot AuthorRoadInstructions(
        IEnumerable<RoadSegmentInstruction> instructions)
    {
        ArgumentNullException.ThrowIfNull(instructions);
        var corridor = _corridorDesign
            ?? throw new InvalidOperationException("Draft a road corridor before authoring its segment instructions.");
        var candidate = new RoadSegmentInstructionSet(corridor, instructions);
        _corridorInstructions = candidate;
        return CreateCorridorSnapshot(corridor, _corridorTechnology, _corridorLaneCount, candidate);
    }

    private static FabricationYardCorridorSnapshot CreateCorridorSnapshot(
        CorridorAlignment corridor, RoadTechnology technology, int laneCount,
        RoadSegmentInstructionSet? instructions = null) => new(
        corridor.Id,
        corridor.Revision,
        corridor.Mode.ToString(),
        corridor.World.SnapshotId,
        corridor.World.CoordinateFrameId,
        corridor.World.LengthUnitId,
        technology.ToString(),
        laneCount,
        corridor.Waypoints,
        corridor.Segments.Select(segment => segment.Id).ToArray(),
        "DesignIntentOnly",
        "NotEvaluated",
        instructions?.CorridorRevision,
        instructions?.Instructions.Count ?? 0,
        instructions?.Instructions.Select(item => item.Function.ToString()).ToArray() ?? [],
        instructions?.Instructions.Select(item => item.GradePercent).ToArray() ?? []);

    public ResourceDeliveryOrderSnapshot DispatchBridgeKit()
    {
        if (TryGetOrder(BridgeKitOrderId) is not null)
            throw new InvalidOperationException("The BridgeKit order has already been dispatched in this session.");
        return _simulation.CreateScenarioConstructionDeliveryOrder(
            BridgeKitOrderId, _bridgeKitHauler.Id, _bridgeKitSource.Profile.SourceId,
            _construction, ProjectId, quantity: 2);
    }

    public ResourceDeliveryOrderSnapshot DispatchRawOre()
    {
        if (TryGetOrder(RawOreOrderId) is not null)
            throw new InvalidOperationException("The RawOre order has already been dispatched in this session.");
        return _simulation.CreateScenarioConstructionDeliveryOrder(
            RawOreOrderId, _rawOreHauler.Id, _rawOreSource.Profile.SourceId,
            _construction, ProjectId, quantity: 1);
    }

    public ResourceDeliveryOrderSnapshot AdvanceBridgeKitOrder(string operationId)
    {
        RequireOperationId(operationId);
        return _simulation.AdvanceResourceDeliveryOrder(BridgeKitOrderId, operationId);
    }

    public ResourceDeliveryOrderSnapshot AdvanceRawOreOrder(string operationId)
    {
        RequireOperationId(operationId);
        return _simulation.AdvanceResourceDeliveryOrder(RawOreOrderId, operationId);
    }

    public ResourceDeliveryOrderSnapshot DispatchBotWorkcellRawOre()
    {
        if (TryGetOrder(BotWorkcellRawOreOrderId) is not null)
            throw new InvalidOperationException("The ConstructorBot workcell RawOre order has already been dispatched in this session.");
        if (HasConstructionBotWorkAgent)
            throw new InvalidOperationException("The ConstructorBot work agent has already been dispatched.");
        return _simulation.CreateScenarioConstructionDeliveryOrder(
            BotWorkcellRawOreOrderId, _rawOreHauler.Id, _rawOreSource.Profile.SourceId,
            _construction, ConstructionBotProjectId, quantity: 1);
    }

    public ResourceDeliveryOrderSnapshot AdvanceBotWorkcellRawOreOrder(string operationId)
    {
        RequireOperationId(operationId);
        return _simulation.AdvanceResourceDeliveryOrder(BotWorkcellRawOreOrderId, operationId);
    }

    /// <summary>
    /// Lets the visitor attempt work even when the manifest is incomplete. The
    /// ConstructionSystem remains the authority and returns WaitingForMaterials.
    /// </summary>
    public void AdvanceConstruction(int workUnits = 1)
    {
        _roads.AdvancePavementUpgrade("yard-mine-lane", _construction, workUnits);
    }

    public void AssignServiceHauler()
    {
        var lane = _roads.Lanes["yard-mine-lane"];
        if (lane.Surface != RoadSurface.Pavement || lane.IsUpgrading)
            throw new InvalidOperationException("The service lane must be fully paved before assigning the mine hauler.");
        if (_serviceHaulerAssigned)
            throw new InvalidOperationException("The service hauler is already assigned.");
        _roads.RegisterVehicleProfile(_serviceHauler.Id, new RoadVehicleProfile(emptyWeight: 10, weightPerCargoUnit: 2));
        _roads.AssignScenarioVehicle(lane.Id, _serviceHauler.Id);
        _serviceHaulerAssigned = true;
    }

    /// <summary>
    /// Replaces the Yard's idle scenario service hauler with one exact, commissioned player
    /// architecture. All checks run before the fixture is released; MineRoadSystem remains
    /// the authority for production profile registration and lane assignment.
    /// </summary>
    public void AssignPlayerMineHauler(
        string vehicleId, VehicleArchitectureResultant commissionedBuild, RoadVehicleProfile profile)
    {
        ArgumentNullException.ThrowIfNull(commissionedBuild);
        ArgumentNullException.ThrowIfNull(profile);
        if (!CanAssignPlayerMineHauler)
            throw new InvalidOperationException("The paved first lane must have its idle scenario service hauler staged at the mine endpoint before player handoff.");
        if (_playerMineHaulerId is not null)
            throw new InvalidOperationException("A player mine hauler is already assigned to the Yard lane.");
        if (!_simulation.Vehicles.TryGetValue(vehicleId, out var vehicle))
            throw new InvalidOperationException($"Unknown player vehicle {vehicleId}.");
        var lane = _roads.Lanes["yard-mine-lane"];
        if (vehicle.NodeId != lane.MineNodeId || vehicle.CargoCount != 0)
            throw new InvalidOperationException("The commissioned player vehicle must be staged at the mine endpoint with empty cargo.");
        if (!_simulation.IsArchitectureBuildCommissioned(vehicleId, commissionedBuild))
            throw new InvalidOperationException("The player vehicle must consume its exact architecture-bound commissioning receipt before mine-road admission.");
        if ((vehicle.Tools & (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            != (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            throw new InvalidOperationException("The architecture must declare both Drill and CargoManipulator transactors.");
        if ((commissionedBuild.Locomotion.Environments & TravelEnvironment.Road) == 0
            || commissionedBuild.Locomotion.Mode != LocomotionMode.Wheels
            || profile.Mobility?.Kind != MobilityInterfaceKind.Wheels)
            throw new InvalidOperationException("The player architecture and road profile must declare compatible wheeled road mobility.");
        if (profile.EmptyWeight != commissionedBuild.DryMass
            || profile.EmptyWeight > lane.MaximumGrossWeight
            || profile.WeightPerCargoUnit <= 0
            || Math.Min(commissionedBuild.PayloadCapacity,
                Math.Min(lane.MaximumPayloadWeight / profile.WeightPerCargoUnit,
                    (lane.MaximumGrossWeight - profile.EmptyWeight) / profile.WeightPerCargoUnit)) < 1)
            throw new InvalidOperationException("The player architecture and cargo profile cannot carry even one unit within the live paved-road gross/payload envelope.");

        _roads.RegisterVehicleProfile(vehicleId, profile, commissionedBuild);
        _roads.ReleaseVehicle(lane.Id);
        _serviceHaulerAssigned = false;
        _roads.AssignVehicle(lane.Id, vehicleId);
        _playerMineHaulerId = vehicleId;
    }

    public MineDeliveryResult DeliverPlayerMineOre(string vehicleId)
    {
        if (_playerMineHaulerId != vehicleId || !CanDeliverPlayerMineOre)
            throw new InvalidOperationException("The commissioned player hauler is not assigned and ready for a production mine delivery.");
        return _roads.DeliverCycle("yard-mine-lane");
    }

    public void ReleasePlayerMineHauler(string vehicleId)
    {
        if (_playerMineHaulerId != vehicleId) return;
        if (!CanReleasePlayerMineHauler)
            throw new InvalidOperationException("The player hauler can be released only after its production trip has returned to the mine endpoint with empty cargo.");
        _roads.ReleaseVehicle("yard-mine-lane");
        _playerMineHaulerId = null;
    }

    public MineDeliveryResult DeliverMineOre()
    {
        if (!_serviceHaulerAssigned)
            throw new InvalidOperationException("Assign the service hauler after paving before delivering mine ore.");
        return _roads.DeliverCycle("yard-mine-lane");
    }

    /// <summary>
    /// Starts a second, project-backed mine lane using the existing construction,
    /// delivery, and mine-road authorities. The lane is a separate logical service
    /// route; it does not claim new surveyed road geometry.
    /// </summary>
    public FabricationYardSnapshot CreateSecondLaneProject()
    {
        if (!Snapshot().CanCreateSecondLaneProject)
            throw new InvalidOperationException("The first lane must be operational before authorizing the second-lane project.");
        if (_roads.Lanes.ContainsKey(SecondLaneId) || _construction.Projects.ContainsKey(SecondLaneProjectId))
            throw new InvalidOperationException("The second-lane project already exists.");

        var site = _simulation.Facilities["fabrication-site"];
        var warehouse = _simulation.Facilities["yard-warehouse"];
        var mine = _roads.Mines["yard-mine"];
        _simulation.Design.Place(new DesignElement(
            "yard-pavement-plan-2", "infrastructure.road.pavement", 3, 1, 2, 1, ["road-in-2", "road-out-2"]));
        var project = _construction.CreateProject(SecondLaneProjectId, "yard-pavement-plan-2", site.Id,
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int>
            {
                [ResourceKind.BridgeKit] = 1,
                [ResourceKind.RawOre] = 1
            },
            workRequired: 2);
        _construction.ApproveProject(project.Id);
        _roads.ConnectDirtRoad(SecondLaneId, mine.Id, warehouse.Id, receiverThroughputPerCycle: 8);
        _roads.BeginPavementUpgrade(SecondLaneId, _construction, project.Id);
        return Snapshot();
    }

    public ResourceDeliveryOrderSnapshot DispatchSecondLaneBridgeKit()
    {
        if (!Snapshot().SecondLaneProjectCreated)
            throw new InvalidOperationException("Authorize the second-lane project before dispatching its materials.");
        if (TryGetOrder(SecondLaneBridgeKitOrderId) is not null)
            throw new InvalidOperationException("The second-lane BridgeKit order has already been dispatched.");
        return _simulation.CreateScenarioConstructionDeliveryOrder(
            SecondLaneBridgeKitOrderId, _bridgeKitHauler.Id, _bridgeKitSource.Profile.SourceId,
            _construction, SecondLaneProjectId, quantity: 1);
    }

    public ResourceDeliveryOrderSnapshot DispatchSecondLaneRawOre()
    {
        if (!Snapshot().SecondLaneProjectCreated)
            throw new InvalidOperationException("Authorize the second-lane project before dispatching its materials.");
        if (TryGetOrder(SecondLaneRawOreOrderId) is not null)
            throw new InvalidOperationException("The second-lane RawOre order has already been dispatched.");
        return _simulation.CreateScenarioConstructionDeliveryOrder(
            SecondLaneRawOreOrderId, _rawOreHauler.Id, _rawOreSource.Profile.SourceId,
            _construction, SecondLaneProjectId, quantity: 1);
    }

    public ResourceDeliveryOrderSnapshot AdvanceSecondLaneBridgeKitOrder(string operationId)
    {
        RequireOperationId(operationId);
        return _simulation.AdvanceResourceDeliveryOrder(SecondLaneBridgeKitOrderId, operationId);
    }

    public ResourceDeliveryOrderSnapshot AdvanceSecondLaneRawOreOrder(string operationId)
    {
        RequireOperationId(operationId);
        return _simulation.AdvanceResourceDeliveryOrder(SecondLaneRawOreOrderId, operationId);
    }

    public void AdvanceSecondLaneConstruction(int workUnits = 1)
    {
        _roads.AdvancePavementUpgrade(SecondLaneId, _construction, workUnits);
    }

    public void AssignSecondServiceHauler()
    {
        var lane = _roads.Lanes[SecondLaneId];
        if (lane.Surface != RoadSurface.Pavement || lane.IsUpgrading)
            throw new InvalidOperationException("The second service lane must be fully paved before assigning its hauler.");
        if (_secondServiceHaulerAssigned)
            throw new InvalidOperationException("The second service hauler is already assigned.");
        _roads.RegisterVehicleProfile(_secondServiceHauler.Id, new RoadVehicleProfile(emptyWeight: 10, weightPerCargoUnit: 2));
        _roads.AssignScenarioVehicle(lane.Id, _secondServiceHauler.Id);
        _secondServiceHaulerAssigned = true;
    }

    public void StartDualLaneDelivery()
    {
        if (!Snapshot().CanStartDualLaneDelivery)
            throw new InvalidOperationException("Both paved lanes must be staffed and the mine must have enough stock for both trips.");
        _roads.BeginDeliveryCycle("yard-mine-lane");
        _roads.BeginDeliveryCycle(SecondLaneId);
        _lastDualLaneDeliveries = [];
    }

    public IReadOnlyList<MineDeliveryResult> AdvanceAllLanes(int ticks = 1)
    {
        if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
        if (_roads.Lanes["yard-mine-lane"].ActiveTrip is null
            && _roads.Lanes[SecondLaneId].ActiveTrip is null)
            throw new InvalidOperationException("Start the dual-lane delivery before advancing all lanes.");
        _lastDualLaneDeliveries = _roads.AdvanceAllLanes(ticks);
        return _lastDualLaneDeliveries;
    }

    public bool HasConstructionBotWorkAgent => _constructionBotWorkAgent is not null;

    /// <summary>Starts the shared FSM_API work agent for the approved, bot-required Simulation project.</summary>
    public FabricationYardInteractionFeedback ApplyInteraction(
        SemanticInteraction interaction,
        bool stationAuthorizedByHost)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        ThrowIfDisposed();

        if (interaction.Context.CorrelationId == Guid.Empty)
            return new(false, "ConstructorBot dispatch rejected: a correlation ID is required.", Snapshot().ConstructionBotWork);

        if (!DeclaresInteractionCapability(ConstructionBotDispatchCapability, InteractionMode.Act)
            || !string.Equals(interaction.Intent.Name, ConstructionBotDispatchIntent, StringComparison.Ordinal))
            return new(false, "ConstructorBot dispatch rejected: the Experience does not declare this action capability.", Snapshot().ConstructionBotWork);

        if (!stationAuthorizedByHost)
            return new(false, "ConstructorBot dispatch rejected: the host has not authorized the inspected workcell interaction.", Snapshot().ConstructionBotWork);

        if (!TryReadJson(interaction, ConstructionBotDispatchPayloadSchema, out ConstructionBotDispatchRequest? request)
            || request is null)
            return new(false, "ConstructorBot dispatch rejected: the payload schema or JSON body is invalid.", Snapshot().ConstructionBotWork);

        if (!string.Equals(request.WorkcellId, BotWorkcellFacilityId, StringComparison.Ordinal)
            || !string.Equals(request.VehicleId, ConstructionBotVehicleId, StringComparison.Ordinal)
            || !string.Equals(request.ProjectId, ConstructionBotProjectId, StringComparison.Ordinal))
            return new(false, "ConstructorBot dispatch rejected: the requested workcell, vehicle, or project does not match this Yard session.", Snapshot().ConstructionBotWork);

        if (_constructionBotWorkAgent is not null)
            return new(false, "ConstructorBot dispatch rejected: this work agent has already been started.", _constructionBotWorkAgent.Snapshot());

        var project = _construction.Projects[ConstructionBotProjectId];
        if (project.State == ConstructionProjectState.WorkComplete)
            return new(false, "ConstructorBot dispatch rejected: the work project is already complete.", Snapshot().ConstructionBotWork);

        if (_simulation.Facilities[BotWorkcellFacilityId].Stock[ResourceKind.RawOre] < 1)
            return new(false, "ConstructorBot dispatch rejected: the workcell RawOre delivery is incomplete.", Snapshot().ConstructionBotWork);

        var botWork = StartConstructionBotWorkAgent();
        return new(true, "CONSTRUCTOR BOT / semantic machine-dispatch accepted by the Simulation session.", botWork);
    }

    private ConstructionBotWorkSnapshot StartConstructionBotWorkAgent()
    {
        ThrowIfDisposed();
        _constructionBotWorkAgent = new ConstructionBotWorkAgent(
            _construction,
            ConstructionBotProjectId,
            workUnitsPerTick: 1);
        return _constructionBotWorkAgent.Snapshot();
    }

    /// <summary>Explicitly realizes the designed refinery output, but only after Simulation work completion.</summary>
    public Facility RealizeConstructionBotOutput()
    {
        ThrowIfDisposed();
        return _construction.RealizeDesignedFacility(
            ConstructionBotProjectId,
            BotOutputFacilityId);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _constructionBotWorkAgent?.Dispose();
        _constructionBotWorkAgent = null;
        _disposed = true;
    }

    private static bool TryReadJson<T>(SemanticInteraction interaction, string schema, out T? value)
        where T : class
    {
        value = null;
        var payload = interaction.Payload;
        if (payload is null
            || payload.MediaType != "application/json"
            || payload.Schema != schema
            || payload.Data.Length is 0 or > 256)
        {
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize<T>(payload.Data.Span);
            return value is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(FabricationYardSession));
    }

    public FabricationYardSnapshot Snapshot()
    {
        var project = _construction.Projects[ProjectId];
        var lane = _roads.Lanes["yard-mine-lane"];
        var site = _simulation.Facilities["fabrication-site"];
        var warehouse = _simulation.Facilities["yard-warehouse"];
        var mine = _roads.Mines["yard-mine"];
        var bridgeOrder = TryGetOrder(BridgeKitOrderId);
        var rawOreOrder = TryGetOrder(RawOreOrderId);
        var secondLane = _roads.Lanes.TryGetValue(SecondLaneId, out var lane2) ? lane2 : null;
        var secondProject = _construction.Projects.TryGetValue(SecondLaneProjectId, out var project2) ? project2 : null;
        var secondBridgeKitOrder = TryGetOrder(SecondLaneBridgeKitOrderId);
        var secondRawOreOrder = TryGetOrder(SecondLaneRawOreOrderId);
        var botWorkcellRawOreOrder = TryGetOrder(BotWorkcellRawOreOrderId);
        var vehicles = new List<FabricationYardVehicleSnapshot>(
            new[] { _bridgeKitHauler, _rawOreHauler, _serviceHauler, _secondServiceHauler }
                .Select(vehicle => new FabricationYardVehicleSnapshot(
                    vehicle.Id, vehicle.NodeId, vehicle.Energy, vehicle.BatteryCapacity,
                    vehicle.CargoCount, new SortedDictionary<ResourceKind, int>(vehicle.Cargo.Items.ToDictionary(item => item.Key, item => item.Value)))));
        if (_simulation.Vehicles.TryGetValue(ConstructionBotVehicleId, out var constructionBot))
        {
            vehicles.Add(new FabricationYardVehicleSnapshot(
                constructionBot.Id, constructionBot.NodeId, constructionBot.Energy, constructionBot.BatteryCapacity,
                constructionBot.CargoCount, new SortedDictionary<ResourceKind, int>(
                    constructionBot.Cargo.Items.ToDictionary(item => item.Key, item => item.Value))));
        }

        var botProject = _construction.Projects[ConstructionBotProjectId];
        var botWork = _constructionBotWorkAgent?.Snapshot() ?? new ConstructionBotWorkSnapshot(
            "Staged",
            botProject.State,
            botProject.WorkCompleted,
            botProject.WorkRequired,
            botProject.AssignedUnitIds.ToArray(),
            Array.Empty<string>(),
            null);
        var botOutputKind = _simulation.Facilities.TryGetValue(BotOutputFacilityId, out var botOutput)
            ? botOutput.Kind.ToString()
            : null;

        return new FabricationYardSnapshot(
            project.Id, project.State.ToString(), project.WorkCompleted, project.WorkRequired,
            project.MaterialsCommitted, lane.Surface.ToString(), lane.IsUpgrading, lane.IsOperational,
            _roads.GetMineLevel(mine.Id), mine.Stock,
            site.Stock[ResourceKind.BridgeKit], site.Stock[ResourceKind.RawOre],
            _bridgeKitSource.RemainingStock, _rawOreSource.RemainingStock,
            warehouse.Stock[ResourceKind.RawOre], bridgeOrder, rawOreOrder,
            vehicles, _simulation.Events.TakeLast(12).ToArray(),
            _simulation.Tracks.Nodes.Count,
            _simulation.Tracks.Segments.Count,
            _corridorDesign is not null
                ? CreateCorridorSnapshot(_corridorDesign, _corridorTechnology, _corridorLaneCount, _corridorInstructions)
                : null,
            secondProject is not null,
            secondProject?.State.ToString(),
            secondProject?.WorkCompleted ?? 0,
            secondProject?.WorkRequired ?? 0,
            secondProject?.MaterialsCommitted ?? false,
            secondLane?.Surface.ToString(),
            secondLane?.IsUpgrading ?? false,
            secondLane?.IsOperational ?? false,
            secondBridgeKitOrder,
            secondRawOreOrder,
            _secondServiceHaulerAssigned,
            lane.ActiveTrip is not null || secondLane?.ActiveTrip is not null,
            _lastDualLaneDeliveries.Sum(item => item.Delivered),
            _lastDualLaneDeliveries)
        {
            ConstructionBotWork = botWork,
            BotWorkcellRawOre = _simulation.Facilities[BotWorkcellFacilityId].Stock[ResourceKind.RawOre],
            BotWorkcellRawOreOrder = botWorkcellRawOreOrder,
            BotOutputFacilityKind = botOutputKind
        };
    }

    private ResourceDeliveryOrderSnapshot? TryGetOrder(string orderId)
    {
        try { return _simulation.GetResourceDeliveryOrder(orderId); }
        catch (InvalidOperationException) { return null; }
    }

    private static void RequireOperationId(string operationId)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A stable operation ID is required.", nameof(operationId));
    }
}
