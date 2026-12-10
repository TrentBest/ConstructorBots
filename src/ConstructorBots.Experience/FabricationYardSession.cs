using ConstructorBots.Simulation;
using SimulationWorld = ConstructorBots.Simulation.Simulation;

namespace ConstructorBots.Experience;

public sealed record FabricationYardVehicleSnapshot(
    string Id,
    string NodeId,
    int Energy,
    int BatteryCapacity,
    int CargoCount,
    IReadOnlyDictionary<ResourceKind, int> Cargo);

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
    string PhysicalFeasibility);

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
    FabricationYardCorridorSnapshot? CorridorDesign)
{
    public bool CanAdvanceBridgeKitOrder =>
        BridgeKitOrder is not null && BridgeKitOrder.Status != ResourceDeliveryOrderStatus.Completed
        && BridgeKitOrder.Status != ResourceDeliveryOrderStatus.Blocked;

    public bool CanAdvanceRawOreOrder =>
        RawOreOrder is not null && RawOreOrder.Status != ResourceDeliveryOrderStatus.Completed
        && RawOreOrder.Status != ResourceDeliveryOrderStatus.Blocked;

    public bool CanAdvanceConstruction =>
        ProjectState != ConstructionProjectState.WorkComplete.ToString();

    public bool CanAssignServiceHauler =>
        LaneSurface == RoadSurface.Pavement.ToString() && !LaneIsOperational;

    public bool CanDeliverMineOre => LaneIsOperational && MineStock > 0;
}

/// <summary>
/// A disposable, in-memory browser experience adapter over the authoritative simulation.
/// It translates visitor commands into existing Simulation, ConstructionSystem, and
/// MineRoadSystem operations; it does not duplicate logistics or construction rules.
/// </summary>
public sealed class FabricationYardSession
{
    public const string ProjectId = "yard-road-paving";
    public const string BridgeKitOrderId = "yard-bridge-kit-order";
    public const string RawOreOrderId = "yard-raw-ore-order";

    private readonly SimulationWorld _simulation;
    private readonly ConstructionSystem _construction;
    private readonly MineRoadSystem _roads;
    private readonly ResourceSource _bridgeKitSource;
    private readonly ResourceSource _rawOreSource;
    private readonly Vehicle _bridgeKitHauler;
    private readonly Vehicle _rawOreHauler;
    private readonly Vehicle _serviceHauler;
    private bool _serviceHaulerAssigned;
    private CorridorAlignment? _corridorDesign;
    private RoadCorridorBuildPlan? _corridorBuildPlan;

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
        factoryStock.Add(ResourceKind.BridgeKit, 1);
        _simulation.AddFacility(site);
        _simulation.AddFacility(warehouse);
        _simulation.AddFacility(new Facility("yard-factory-stock", "construction-site", FacilityKind.Warehouse, factoryStock));

        _simulation.Design.Place(new DesignElement(
            "yard-pavement-plan", "infrastructure.road.pavement", 3, 0, 2, 1, ["road-in", "road-out"]));

        _construction = new ConstructionSystem(_simulation);
        _construction.RegisterFactory(new ConstructionFactory("yard-roadworks", "construction-site", factoryStock));
        _construction.ManufactureUnit("yard-roadworks", "yard-crane-unit", ConstructionUnitKind.Crane,
            batteryCapacity: 20, cargoCapacity: 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });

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
        _simulation.AddVehicle(_bridgeKitHauler);
        _simulation.AddVehicle(_rawOreHauler);
        _simulation.AddVehicle(_serviceHauler);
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
        var specifications = candidate.Segments.Select(segment =>
            new RoadSegmentBuildSpecification(segment.Id, candidate.Revision,
                technology, laneCount, RoadVerticalPlacement.AtGrade, 0, 0m, "scenario-credit"));
        var plan = new RoadCorridorBuildPlan(candidate, specifications);
        var snapshot = CreateCorridorSnapshot(candidate, plan);

        // Publish the new design revision only after every segment specification validates.
        _corridorDesign = candidate;
        _corridorBuildPlan = plan;
        return snapshot;
    }

    private static FabricationYardCorridorSnapshot CreateCorridorSnapshot(
        CorridorAlignment corridor, RoadCorridorBuildPlan plan) => new(
        corridor.Id,
        corridor.Revision,
        corridor.Mode.ToString(),
        corridor.World.SnapshotId,
        corridor.World.CoordinateFrameId,
        corridor.World.LengthUnitId,
        plan.Segments[0].Technology.ToString(),
        plan.Segments[0].LaneCount,
        corridor.Waypoints,
        plan.Segments.Select(segment => segment.SegmentId).ToArray(),
        "DesignIntentOnly",
        "NotEvaluated");

    public ResourceDeliveryOrderSnapshot DispatchBridgeKit()
    {
        if (TryGetOrder(BridgeKitOrderId) is not null)
            throw new InvalidOperationException("The BridgeKit order has already been dispatched in this session.");
        return _simulation.CreateConstructionDeliveryOrder(
            BridgeKitOrderId, _bridgeKitHauler.Id, _bridgeKitSource.Profile.SourceId,
            _construction, ProjectId, quantity: 2);
    }

    public ResourceDeliveryOrderSnapshot DispatchRawOre()
    {
        if (TryGetOrder(RawOreOrderId) is not null)
            throw new InvalidOperationException("The RawOre order has already been dispatched in this session.");
        return _simulation.CreateConstructionDeliveryOrder(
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
        _roads.AssignVehicle(lane.Id, _serviceHauler.Id);
        _serviceHaulerAssigned = true;
    }

    public MineDeliveryResult DeliverMineOre()
    {
        if (!_serviceHaulerAssigned)
            throw new InvalidOperationException("Assign the service hauler after paving before delivering mine ore.");
        return _roads.DeliverCycle("yard-mine-lane");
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
        var vehicles = new[] { _bridgeKitHauler, _rawOreHauler, _serviceHauler }
            .Select(vehicle => new FabricationYardVehicleSnapshot(
                vehicle.Id, vehicle.NodeId, vehicle.Energy, vehicle.BatteryCapacity,
                vehicle.CargoCount, new SortedDictionary<ResourceKind, int>(vehicle.Cargo.Items.ToDictionary(item => item.Key, item => item.Value))))
            .ToArray();

        return new FabricationYardSnapshot(
            project.Id, project.State.ToString(), project.WorkCompleted, project.WorkRequired,
            project.MaterialsCommitted, lane.Surface.ToString(), lane.IsUpgrading, lane.IsOperational,
            _roads.GetMineLevel(mine.Id), mine.Stock,
            site.Stock[ResourceKind.BridgeKit], site.Stock[ResourceKind.RawOre],
            _bridgeKitSource.RemainingStock, _rawOreSource.RemainingStock,
            warehouse.Stock[ResourceKind.RawOre], bridgeOrder, rawOreOrder,
            vehicles, _simulation.Events.TakeLast(12).ToArray(),
            _corridorDesign is not null && _corridorBuildPlan is not null
                ? CreateCorridorSnapshot(_corridorDesign, _corridorBuildPlan)
                : null);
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
