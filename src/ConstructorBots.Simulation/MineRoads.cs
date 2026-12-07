namespace ConstructorBots.Simulation;

public enum RoadSurface { Dirt, Pavement }

public sealed record RoadVehicleProfile(int EmptyWeight, int WeightPerCargoUnit)
{
    public RoadVehicleProfile
    {
        if (EmptyWeight <= 0 || WeightPerCargoUnit <= 0)
            throw new ArgumentOutOfRangeException(nameof(EmptyWeight));
    }
}

public sealed class MineRoadLane
{
    internal MineRoadLane(string id, string mineNodeId, string transferNodeId, RoadSurface surface)
    {
        Id = id;
        MineNodeId = mineNodeId;
        TransferNodeId = transferNodeId;
        Surface = surface;
    }

    public string Id { get; }
    public string MineNodeId { get; }
    public string TransferNodeId { get; }
    public RoadSurface Surface { get; internal set; }
    public int MaximumGrossWeight => Surface == RoadSurface.Dirt ? 12 : 48;
    public int MaximumPayloadWeight => Surface == RoadSurface.Dirt ? 8 : 36;
    public int TravelTicksOneWay => Surface == RoadSurface.Dirt ? 4 : 2;
    public string? AssignedVehicleId { get; internal set; }
    public int UpgradeWorkCompleted { get; internal set; }
    public bool IsUpgrading { get; internal set; }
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

public sealed record MineDeliveryResult(string LaneId, string VehicleId, int Delivered,
    int TravelTicks, int RemainingMineStock, string TransferPointId);

/// <summary>
/// Starter mine logistics: zero-cost dirt access, exclusive vehicle service lanes,
/// finite/rate-limited extraction, physical round trips, and paid paved upgrades.
/// Rates and load envelopes are explicit scenario parameters, not universal balance.
/// </summary>
public sealed class MineRoadSystem
{
    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, ResourceMine> _mines = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, MineRoadLane> _lanes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RoadVehicleProfile> _profiles = new(StringComparer.Ordinal);

    public MineRoadSystem(Simulation simulation) => _simulation = simulation;
    public IReadOnlyDictionary<string, ResourceMine> Mines => _mines;
    public IReadOnlyDictionary<string, MineRoadLane> Lanes => _lanes;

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

    public MineRoadLane ConnectDirtRoad(string id, string mineId, string transferPointId)
    {
        var mine = MineById(mineId);
        if (!_simulation.Facilities.TryGetValue(transferPointId, out var receiver))
            throw new InvalidOperationException($"Unknown transfer point {transferPointId}.");
        if (!_simulation.Tracks.ContainsNode(receiver.NodeId))
            throw new InvalidOperationException($"Transfer point {transferPointId} has no registered network node.");
        if (mine.NodeId == receiver.NodeId) throw new InvalidOperationException("A mine road must connect distinct endpoints.");
        var lane = new MineRoadLane(id, mine.NodeId, receiver.NodeId, RoadSurface.Dirt);
        if (!_lanes.TryAdd(id, lane)) throw new InvalidOperationException($"Duplicate mine road lane {id}.");
        _simulation.RecordConstructionEvent($"road.connected:{id}:Dirt:construction-cost=0:work=0:{mine.NodeId}->{receiver.NodeId}");
        return lane;
    }

    public void RegisterVehicleProfile(string vehicleId, RoadVehicleProfile profile)
    {
        if (!_simulation.Vehicles.ContainsKey(vehicleId)) throw new InvalidOperationException($"Unknown vehicle {vehicleId}.");
        if (!_profiles.TryAdd(vehicleId, profile)) throw new InvalidOperationException($"Vehicle profile already exists for {vehicleId}.");
    }

    public void AssignVehicle(string laneId, string vehicleId)
    {
        var lane = LaneById(laneId);
        if (lane.AssignedVehicleId is not null) throw new InvalidOperationException($"Lane {laneId} already has an assigned vehicle.");
        if (!_profiles.ContainsKey(vehicleId)) throw new InvalidOperationException($"Vehicle {vehicleId} has no road transport profile.");
        var vehicle = _simulation.Vehicles[vehicleId];
        if (vehicle.NodeId != lane.MineNodeId) throw new InvalidOperationException($"Vehicle {vehicleId} must be staged at mine endpoint {lane.MineNodeId}.");
        lane.AssignedVehicleId = vehicleId;
        _simulation.RecordConstructionEvent($"road.vehicle.assigned:{laneId}:{vehicleId}");
    }

    public MineDeliveryResult DeliverCycle(string laneId)
    {
        var lane = LaneById(laneId);
        if (lane.AssignedVehicleId is null) throw new InvalidOperationException($"Lane {laneId} has no assigned vehicle.");
        if (lane.IsUpgrading) throw new InvalidOperationException($"Lane {laneId} is unavailable during upgrade.");
        var vehicle = _simulation.Vehicles[lane.AssignedVehicleId];
        var profile = _profiles[vehicle.Id];
        var mine = _mines.Values.Single(item => item.NodeId == lane.MineNodeId);
        var receiver = _simulation.Facilities.Values.Single(item => item.NodeId == lane.TransferNodeId
            && item.Kind is FacilityKind.ResourceDump or FacilityKind.FreightInterchange or FacilityKind.Warehouse);

        if (vehicle.NodeId != mine.NodeId) throw new InvalidOperationException($"Vehicle {vehicle.Id} is not at mine {mine.Id}.");
        if ((vehicle.Tools & (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            != (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            throw new InvalidOperationException($"Vehicle {vehicle.Id} requires mining and cargo-handling tools.");
        if (profile.EmptyWeight > lane.MaximumGrossWeight)
            throw new InvalidOperationException($"Vehicle {vehicle.Id} exceeds road gross-weight limit.");
        var payloadByRoad = lane.MaximumPayloadWeight / profile.WeightPerCargoUnit;
        var payloadByGross = (lane.MaximumGrossWeight - profile.EmptyWeight) / profile.WeightPerCargoUnit;
        var quantity = Math.Min(Math.Min(mine.Stock, mine.ExtractionPerCycle),
            Math.Min(vehicle.CargoCapacity, Math.Min(payloadByRoad, payloadByGross)));
        if (quantity <= 0) throw new InvalidOperationException($"No deliverable load fits mine {mine.Id} and road {lane.Id}.");
        receiver.Stock.EnsureCanAdd(mine.Resource, quantity);

        lane.AssignedVehicleId = vehicle.Id;
        mine.Stock -= quantity;
        vehicle.Cargo.Add(mine.Resource, quantity);
        _simulation.RecordConstructionEvent($"mine.extracted:{mine.Id}:{vehicle.Id}:{mine.Resource}:{quantity}");
        vehicle.NodeId = lane.TransferNodeId;
        _simulation.RecordConstructionEvent($"road.vehicle.arrived:{lane.Id}:{vehicle.Id}:{lane.TransferNodeId}");
        vehicle.Cargo.Remove(mine.Resource, quantity);
        receiver.Stock.Add(mine.Resource, quantity);
        _simulation.RecordConstructionEvent($"mine.resource.delivered:{mine.Id}:{receiver.Id}:{mine.Resource}:{quantity}");
        vehicle.NodeId = lane.MineNodeId;
        _simulation.RecordConstructionEvent($"road.vehicle.returned:{lane.Id}:{vehicle.Id}:{lane.MineNodeId}");
        var travelTicks = checked(lane.TravelTicksOneWay * 2);
        return new MineDeliveryResult(lane.Id, vehicle.Id, quantity, travelTicks, mine.Stock, receiver.Id);
    }

    public void UpgradeToPavement(string laneId, string materialFacilityId, ResourceKind material, int materialCost, int workRequired)
    {
        var lane = LaneById(laneId);
        if (lane.Surface == RoadSurface.Pavement) throw new InvalidOperationException($"Lane {laneId} is already paved.");
        if (materialCost <= 0 || workRequired <= 0) throw new ArgumentOutOfRangeException(nameof(materialCost));
        if (!_simulation.Facilities.TryGetValue(materialFacilityId, out var stock))
            throw new InvalidOperationException($"Unknown upgrade material facility {materialFacilityId}.");
        if (lane.AssignedVehicleId is not null) throw new InvalidOperationException("A lane must be unassigned before it can be upgraded.");
        if (lane.UpgradeWorkCompleted == 0) lane.IsUpgrading = true;
        var nextWork = Math.Min(workRequired, checked(lane.UpgradeWorkCompleted + 1));
        stock.Stock.Remove(material, materialCost);
        lane.UpgradeWorkCompleted = nextWork;
        if (nextWork == workRequired)
        {
            lane.Surface = RoadSurface.Pavement;
            lane.IsUpgrading = false;
        }
        _simulation.RecordConstructionEvent($"road.upgraded:{lane.Id}:{lane.Surface}:{lane.UpgradeWorkCompleted}/{workRequired}:{material}:{materialCost}");
    }

    private ResourceMine MineById(string id) => _mines.TryGetValue(id, out var mine)
        ? mine : throw new InvalidOperationException($"Unknown mine {id}.");
    private MineRoadLane LaneById(string id) => _lanes.TryGetValue(id, out var lane)
        ? lane : throw new InvalidOperationException($"Unknown mine road lane {id}.");
}
