namespace ConstructorBots.Simulation;

/// <summary>
/// Authoritative active-command admission for construction bots under one primary
/// lander. Manufactured inventory remains independent: only explicit assignment
/// consumes a slot, and release returns it.
/// </summary>
public sealed class PrimaryLanderCommandAuthority
{
    private readonly ConstructionSystem _construction;
    private readonly SortedSet<string> _activeVehicleIds = new(StringComparer.Ordinal);

    internal PrimaryLanderCommandAuthority(ConstructionSystem construction)
        => _construction = construction ?? throw new ArgumentNullException(nameof(construction));

    public IReadOnlyList<string> ActiveVehicleIds => Array.AsReadOnly(_activeVehicleIds.ToArray());

    public int ActiveCount => _activeVehicleIds.Count;

    public void Assign(string vehicleId, int activeCapacity)
    {
        if (string.IsNullOrWhiteSpace(vehicleId))
            throw new ArgumentException("A construction bot vehicle ID is required.", nameof(vehicleId));
        if (activeCapacity < 0) throw new ArgumentOutOfRangeException(nameof(activeCapacity));
        if (_activeVehicleIds.Contains(vehicleId)) return;

        if (!_construction.Units.TryGetValue(vehicleId, out var unit)
            || unit.Kind != ConstructionUnitKind.ConstructionBot)
            throw new InvalidOperationException($"Vehicle {vehicleId} is not a registered construction bot.");
        if (!_construction.IsUnitCommissioned(vehicleId))
            throw new InvalidOperationException($"Construction bot {vehicleId} must be commissioned before receiving active command authority.");
        if (_activeVehicleIds.Count >= activeCapacity)
            throw new InvalidOperationException($"Active construction-bot command capacity {activeCapacity} is full.");

        _activeVehicleIds.Add(vehicleId);
    }

    public bool Release(string vehicleId)
    {
        if (string.IsNullOrWhiteSpace(vehicleId))
            throw new ArgumentException("A construction bot vehicle ID is required.", nameof(vehicleId));
        return _activeVehicleIds.Remove(vehicleId);
    }
}
