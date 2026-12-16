namespace ConstructorBots.Simulation;

/// <summary>Storage and road-access contract for a typed industrial logistics destination.</summary>
public enum LogisticsDestinationKind { Pallet, Warehouse }

/// <summary>
/// A destination's access class is a minimum requirement: paved access also satisfies
/// a dirt-access destination, but dirt never satisfies a paved-only destination.
/// </summary>
public sealed record LogisticsDestination
{
    internal LogisticsDestination(string id, string facilityId, string nodeId,
        LogisticsDestinationKind kind, RoadSurface minimumRoadSurface, int storageCapacity)
    {
        Id = id;
        FacilityId = facilityId;
        NodeId = nodeId;
        Kind = kind;
        MinimumRoadSurface = minimumRoadSurface;
        StorageCapacity = storageCapacity;
    }

    public string Id { get; }
    public string FacilityId { get; }
    public string NodeId { get; }
    public LogisticsDestinationKind Kind { get; }
    public RoadSurface MinimumRoadSurface { get; }
    public int StorageCapacity { get; }

    public bool CanReceiveFrom(RoadSurface surface) =>
        MinimumRoadSurface == RoadSurface.Dirt || surface == RoadSurface.Pavement;

    /// <summary>Checks aggregate storage capacity without mutating inventory.</summary>
    public void EnsureCanReceive(Inventory inventory, ResourceKind resource, int quantity)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        var currentTotal = inventory.Items.Values.Aggregate(0, (total, value) => checked(total + value));
        if (checked(currentTotal + quantity) > StorageCapacity)
            throw new InvalidOperationException(
                $"Destination {Id} capacity exceeded: {currentTotal}+{quantity}>{StorageCapacity}.");
        inventory.EnsureCanAdd(resource, quantity);
    }
}

/// <summary>
/// Registers and upgrades explicit pallet and warehouse contracts against simulation facilities.
/// <see cref="MineRoadSystem"/> consumes these typed contracts when connecting mine lanes,
/// validating road-surface access, and enforcing receiver-capacity constraints during delivery.
/// </summary>
public sealed class LogisticsDestinationRegistry
{
    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, LogisticsDestination> _destinations =
        new(StringComparer.Ordinal);

    public LogisticsDestinationRegistry(Simulation simulation) =>
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));

    public IReadOnlyDictionary<string, LogisticsDestination> Destinations => _destinations;

    public LogisticsDestination Get(string id) => _destinations.TryGetValue(id, out var destination)
        ? destination : throw new InvalidOperationException($"Unknown logistics destination {id}.");

    public LogisticsDestination RegisterPallet(string id, string facilityId, int storageCapacity) =>
        Register(id, facilityId, LogisticsDestinationKind.Pallet, RoadSurface.Dirt, FacilityKind.Pallet, storageCapacity);

    public LogisticsDestination RegisterWarehouse(string id, string facilityId, int storageCapacity) =>
        Register(id, facilityId, LogisticsDestinationKind.Warehouse, RoadSurface.Pavement, FacilityKind.Warehouse, storageCapacity);

    internal LogisticsDestination UpgradePalletToWarehouse(string id, int storageCapacity)
    {
        var existing = Get(id);
        if (existing.Kind != LogisticsDestinationKind.Pallet)
            throw new InvalidOperationException($"Destination {id} is not a pallet and cannot be upgraded.");
        if (storageCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(storageCapacity));
        var facility = _simulation.Facilities[existing.FacilityId];
        var currentTotal = facility.Stock.Items.Values.Aggregate(0, (total, value) => checked(total + value));
        if (storageCapacity < currentTotal)
            throw new InvalidOperationException($"Warehouse capacity {storageCapacity} is below the pallet's current stock {currentTotal}.");
        _simulation.ChangeFacilityKind(existing.FacilityId, FacilityKind.Pallet, FacilityKind.Warehouse);
        var upgraded = new LogisticsDestination(existing.Id, existing.FacilityId, existing.NodeId,
            LogisticsDestinationKind.Warehouse, RoadSurface.Pavement, storageCapacity);
        _destinations[id] = upgraded;
        _simulation.RecordConstructionEvent($"logistics.destination.upgraded:{id}:Pallet->Warehouse:capacity={storageCapacity}");
        return upgraded;
    }

    internal void RelocateFacility(string facilityId, string newNodeId)
    {
        foreach (var existing in _destinations.Values
            .Where(item => StringComparer.Ordinal.Equals(item.FacilityId, facilityId)).ToArray())
        {
            _destinations[existing.Id] = new LogisticsDestination(existing.Id, existing.FacilityId,
                newNodeId, existing.Kind, existing.MinimumRoadSurface, existing.StorageCapacity);
        }
    }

    private LogisticsDestination Register(string id, string facilityId, LogisticsDestinationKind kind,
        RoadSurface minimumRoadSurface, FacilityKind expectedFacilityKind, int storageCapacity)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Destination ID is required.", nameof(id));
        if (storageCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(storageCapacity));
        _simulation.EnsureFacilityAvailable(facilityId);
        if (!_simulation.Facilities.TryGetValue(facilityId, out var facility))
            throw new InvalidOperationException($"Unknown destination facility {facilityId}.");
        if (facility.Kind != expectedFacilityKind)
            throw new InvalidOperationException(
                $"Destination {id} requires a {expectedFacilityKind} facility, not {facility.Kind}.");
        if (!_simulation.Tracks.ContainsNode(facility.NodeId))
            throw new InvalidOperationException($"Destination facility {facilityId} has no registered network node.");

        var destination = new LogisticsDestination(id, facility.Id, facility.NodeId,
            kind, minimumRoadSurface, storageCapacity);
        if (!_destinations.TryAdd(id, destination))
            throw new InvalidOperationException($"Duplicate logistics destination {id}.");
        _simulation.RecordConstructionEvent(
            $"logistics.destination.registered:{id}:{kind}:facility={facility.Id}:access={minimumRoadSurface}:capacity={storageCapacity}");
        return destination;
    }
}
