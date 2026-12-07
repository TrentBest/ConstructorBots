namespace ConstructorBots.Simulation;

public enum WorldMapAccessMode
{
    Starting,
    Progression,
    OptionalPurchase
}

public enum WorldMapAvailability
{
    Locked,
    Available
}

public sealed record WorldMapDefinition(
    string Id,
    string DisplayName,
    WorldMapAccessMode AccessMode,
    string AccessReference = "");

public sealed record WorldMapStatus(
    string Id,
    string DisplayName,
    WorldMapAccessMode AccessMode,
    WorldMapAvailability Availability,
    bool IsActive,
    string AccessEvidence);

/// <summary>
/// Owns independent in-process map simulations and admits gameplay commands only
/// against the selected map. Switching selection preserves each Simulation object
/// and its assets in memory; inactive maps cannot be addressed through this API.
/// Durable serialization and a simulation clock are deliberately separate work.
/// </summary>
public sealed class WorldMapCatalog
{
    private readonly SortedDictionary<string, MapEntry> _maps = new(StringComparer.Ordinal);

    public string? ActiveMapId { get; private set; }
    public IReadOnlyList<WorldMapStatus> Maps => _maps.Values
        .Select(entry => Status(entry))
        .ToArray();

    public void Register(WorldMapDefinition definition, Func<Simulation> createSimulation)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(createSimulation);
        if (string.IsNullOrWhiteSpace(definition.Id) || string.IsNullOrWhiteSpace(definition.DisplayName))
            throw new ArgumentException("A world map requires stable identity and a display name.");
        if (!Enum.IsDefined(definition.AccessMode))
            throw new ArgumentOutOfRangeException(nameof(definition.AccessMode));
        if (definition.AccessMode != WorldMapAccessMode.Starting && string.IsNullOrWhiteSpace(definition.AccessReference))
            throw new ArgumentException("Locked maps require an explicit progression or purchase reference.");
        if (definition.AccessMode == WorldMapAccessMode.Starting && !string.IsNullOrEmpty(definition.AccessReference))
            throw new ArgumentException("Starting maps do not carry an unlock reference.");
        if (_maps.ContainsKey(definition.Id))
            throw new InvalidOperationException($"Map {definition.Id} is already registered.");

        var simulation = createSimulation()
            ?? throw new InvalidOperationException($"Map factory for {definition.Id} returned no simulation.");
        var available = definition.AccessMode == WorldMapAccessMode.Starting;
        _maps.Add(definition.Id, new MapEntry(definition, simulation, available,
            available ? "starting-access" : string.Empty));
        if (available && ActiveMapId is null)
            ActiveMapId = definition.Id;
    }

    public bool UnlockByProgression(string mapId, string progressionId)
    {
        var map = MapById(mapId);
        if (map.Definition.AccessMode != WorldMapAccessMode.Progression)
            throw new InvalidOperationException($"Map {mapId} is not progression-gated.");
        if (!StringComparer.Ordinal.Equals(map.Definition.AccessReference, progressionId))
            throw new InvalidOperationException($"Progression {progressionId} does not unlock map {mapId}.");
        if (map.Available) return false;
        map.Available = true;
        map.AccessEvidence = $"progression:{progressionId}";
        return true;
    }

    /// <summary>
    /// Records an externally verified purchase entitlement. This method does not
    /// process payments, contact a store, or create a purchase receipt.
    /// </summary>
    public bool GrantPurchaseEntitlement(string mapId, string offerId, string entitlementReceiptId)
    {
        var map = MapById(mapId);
        if (map.Definition.AccessMode != WorldMapAccessMode.OptionalPurchase)
            throw new InvalidOperationException($"Map {mapId} is not purchase-gated.");
        if (!StringComparer.Ordinal.Equals(map.Definition.AccessReference, offerId))
            throw new InvalidOperationException($"Offer {offerId} does not unlock map {mapId}.");
        if (string.IsNullOrWhiteSpace(entitlementReceiptId))
            throw new ArgumentException("A verified entitlement receipt ID is required.", nameof(entitlementReceiptId));
        if (map.Available)
        {
            if (!StringComparer.Ordinal.Equals(map.AccessEvidence, $"purchase:{offerId}:{entitlementReceiptId}"))
                throw new InvalidOperationException($"Map {mapId} already has a different access grant.");
            return false;
        }

        map.Available = true;
        map.AccessEvidence = $"purchase:{offerId}:{entitlementReceiptId}";
        return true;
    }

    public void SwitchTo(string mapId)
    {
        var map = MapById(mapId);
        if (!map.Available)
            throw new InvalidOperationException($"Map {mapId} is locked and cannot become active.");
        ActiveMapId = mapId;
    }

    public T RunActive<T>(Func<Simulation, T> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ActiveMapId is null)
            throw new InvalidOperationException("No world map is currently active.");
        return RunMap(ActiveMapId, command);
    }

    public void RunActive(Action<Simulation> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _ = RunActive(simulation =>
        {
            command(simulation);
            return true;
        });
    }

    public T RunMap<T>(string mapId, Func<Simulation, T> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var map = MapById(mapId);
        if (!map.Available)
            throw new InvalidOperationException($"Map {mapId} is locked and cannot receive gameplay commands.");
        if (!StringComparer.Ordinal.Equals(ActiveMapId, mapId))
            throw new InvalidOperationException($"Map {mapId} is inactive; gameplay commands are accepted only by {ActiveMapId ?? "no active map"}.");
        return command(map.Simulation);
    }

    public void RunMap(string mapId, Action<Simulation> command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _ = RunMap(mapId, simulation =>
        {
            command(simulation);
            return true;
        });
    }

    public WorldMapStatus GetStatus(string mapId) => Status(MapById(mapId));

    private MapEntry MapById(string mapId) => _maps.TryGetValue(mapId, out var map)
        ? map
        : throw new InvalidOperationException($"Unknown world map {mapId}.");

    private WorldMapStatus Status(MapEntry entry) => new(
        entry.Definition.Id,
        entry.Definition.DisplayName,
        entry.Definition.AccessMode,
        entry.Available ? WorldMapAvailability.Available : WorldMapAvailability.Locked,
        StringComparer.Ordinal.Equals(ActiveMapId, entry.Definition.Id),
        entry.AccessEvidence);

    private sealed class MapEntry(
        WorldMapDefinition definition,
        Simulation simulation,
        bool available,
        string accessEvidence)
    {
        public WorldMapDefinition Definition { get; } = definition;
        public Simulation Simulation { get; } = simulation;
        public bool Available { get; set; } = available;
        public string AccessEvidence { get; set; } = accessEvidence;
    }
}
