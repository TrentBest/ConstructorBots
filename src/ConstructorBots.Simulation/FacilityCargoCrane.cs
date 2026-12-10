namespace ConstructorBots.Simulation;

/// <summary>
/// A fixed crane registered to one storage facility. Each advance commits exactly one
/// resource unit through the existing cargo-transfer authority; the returned transfer
/// receipt is the source of truth for any crane animation.
/// </summary>
public sealed record FacilityCargoCrane(string Id, string FacilityId);

public sealed partial class Simulation
{
    private readonly Dictionary<string, FacilityCargoCrane> _facilityCargoCranes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _activeCraneVehicles = new(StringComparer.Ordinal);
    private readonly Dictionary<(string CraneId, string OperationId), (string VehicleId, CargoTransferReceipt Receipt)> _craneUnloadOperations = new();

    /// <summary>Registers a fixed unloading crane at a pallet or warehouse.</summary>
    public FacilityCargoCrane RegisterFacilityCargoCrane(string craneId, string facilityId)
    {
        if (string.IsNullOrWhiteSpace(craneId))
            throw new ArgumentException("A crane ID is required.", nameof(craneId));
        if (_facilityCargoCranes.ContainsKey(craneId))
            throw new InvalidOperationException($"Crane {craneId} is already registered.");

        var facility = FacilityById(facilityId);
        if (facility.Kind is not (FacilityKind.Pallet or FacilityKind.Warehouse))
            throw new InvalidOperationException($"Crane {craneId} requires a pallet or warehouse, not {facility.Kind}.");

        var crane = new FacilityCargoCrane(craneId, facilityId);
        _facilityCargoCranes.Add(craneId, crane);
        _events.Add($"crane.registered:{craneId}:{facilityId}");
        return crane;
    }

    /// <summary>
    /// Performs one crane pick-and-place operation. Exactly one unit of the first
    /// available resource kind is transferred and one physical cargo receipt is emitted.
    /// A crane remains reserved to that vehicle until its cargo is empty or the session
    /// is explicitly cancelled. Identical operation replay returns the original receipt.
    /// </summary>
    public CargoTransferReceipt UnloadOneBlockWithCrane(
        string craneId, string vehicleId, string operationId)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A crane operation ID is required.", nameof(operationId));
        if (!_facilityCargoCranes.TryGetValue(craneId, out var crane))
            throw new InvalidOperationException($"Unknown cargo crane {craneId}.");

        var operationKey = (craneId, operationId);
        if (_craneUnloadOperations.TryGetValue(operationKey, out var replay))
        {
            if (!StringComparer.Ordinal.Equals(replay.VehicleId, vehicleId))
                throw new InvalidOperationException($"Crane operation {operationId} was already used for a different vehicle.");
            return replay.Receipt;
        }

        if (_activeCraneVehicles.TryGetValue(craneId, out var activeVehicleId)
            && !StringComparer.Ordinal.Equals(activeVehicleId, vehicleId))
            throw new InvalidOperationException($"Crane {craneId} is reserved for vehicle {activeVehicleId}.");

        var vehicle = VehicleById(vehicleId);
        EnsureVehicleNotInLiftTransit(vehicleId);
        EnsureFacilityAvailable(crane.FacilityId);
        var facility = FacilityById(crane.FacilityId);
        RequireCoLocated(vehicle, facility);
        if (vehicle.CargoCount == 0)
            throw new InvalidOperationException($"Vehicle {vehicleId} has no cargo for crane {craneId} to unload.");

        var resource = vehicle.Cargo.Items
            .Where(item => item.Value > 0)
            .Select(item => item.Key)
            .OrderBy(item => item)
            .First();
        var receipt = UnloadCargo(vehicleId, crane.FacilityId, CargoManifest.Single(resource, 1));
        _activeCraneVehicles[craneId] = vehicleId;
        _craneUnloadOperations.Add(operationKey, (vehicleId, receipt));
        _events.Add($"crane.block.placed:{craneId}:{vehicleId}:{resource}:{receipt.Id}");

        if (vehicle.CargoCount == 0)
        {
            _activeCraneVehicles.Remove(craneId);
            _events.Add($"crane.unload.completed:{craneId}:{vehicleId}");
        }

        return receipt;
    }

    /// <summary>
    /// Releases a crane after an interrupted unloading session. Already committed
    /// one-unit transfers remain in storage; remaining cargo stays with the vehicle.
    /// </summary>
    public void CancelCraneUnload(string craneId, string vehicleId)
    {
        if (!_facilityCargoCranes.ContainsKey(craneId))
            throw new InvalidOperationException($"Unknown cargo crane {craneId}.");
        if (!_activeCraneVehicles.TryGetValue(craneId, out var activeVehicleId)
            || !StringComparer.Ordinal.Equals(activeVehicleId, vehicleId))
            throw new InvalidOperationException($"Crane {craneId} is not reserved for vehicle {vehicleId}.");
        _activeCraneVehicles.Remove(craneId);
        _events.Add($"crane.unload.cancelled:{craneId}:{vehicleId}:remaining={VehicleById(vehicleId).CargoCount}");
    }
}
