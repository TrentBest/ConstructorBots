namespace ConstructorBots.Simulation;

/// <summary>
/// Simulation-owned air and water movement. These networks are intentionally separate from
/// TrackNetwork: costs and waypoint constraints are deterministic game rules, not Physics
/// certification or real-world flight/seaworthiness predictions.
/// </summary>
public sealed partial class Simulation
{
    private readonly HashSet<string> _airVehicleIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _waterVehicleIds = new(StringComparer.Ordinal);

    public AirRouteNetwork AirRoutes { get; } = new();
    public WaterRouteNetwork WaterRoutes { get; } = new();

    internal bool IsAirVehicle(string vehicleId) => _airVehicleIds.Contains(vehicleId);
    internal bool IsWaterVehicle(string vehicleId) => _waterVehicleIds.Contains(vehicleId);

    /// <summary>Component-restored state cannot assert Simulation-issued commissioning trust.</summary>
    private static void EnsureUncommissionedAtRegistration(Vehicle vehicle)
    {
        if (vehicle.IsCommissioned)
            throw new InvalidOperationException("A restored or caller-asserted commissioning flag cannot bypass the Simulation-owned receipt lifecycle.");
    }

    /// <summary>Registers a scenario aircraft at an existing air waypoint.</summary>
    public void AddAirVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        EnsureUncommissionedAtRegistration(vehicle);
        if (!AirRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, vehicle.NodeId)))
            throw new InvalidOperationException($"Aircraft {vehicle.Id} references unknown air waypoint {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle))
            throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _airVehicleIds.Add(vehicle.Id);
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}:domain=Air:commissioning-required");
    }

    /// <summary>Registers a scenario vessel at an existing water waypoint.</summary>
    public void AddWaterVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        EnsureUncommissionedAtRegistration(vehicle);
        if (!WaterRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, vehicle.NodeId)))
            throw new InvalidOperationException($"Vessel {vehicle.Id} references unknown water waypoint {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle))
            throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _waterVehicleIds.Add(vehicle.Id);
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}:domain=Water:commissioning-required");
    }

    /// <summary>Registers factory-manufactured aircraft as requiring receipt-backed commissioning.</summary>
    internal void RegisterManufacturedAirVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        EnsureUncommissionedAtRegistration(vehicle);
        if (!AirRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, vehicle.NodeId)))
            throw new InvalidOperationException($"Aircraft {vehicle.Id} references unknown air waypoint {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle))
            throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _airVehicleIds.Add(vehicle.Id);
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}:domain=Air");
    }

    /// <summary>Registers factory-manufactured vessels as requiring receipt-backed commissioning.</summary>
    internal void RegisterManufacturedWaterVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        EnsureUncommissionedAtRegistration(vehicle);
        if (!WaterRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, vehicle.NodeId)))
            throw new InvalidOperationException($"Vessel {vehicle.Id} references unknown water waypoint {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle))
            throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _waterVehicleIds.Add(vehicle.Id);
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}:domain=Water");
    }

    /// <summary>Executes an operational air route; newly built aircraft must be commissioned first.</summary>
    public void MoveAir(string vehicleId, IReadOnlyList<string> corridorIds) =>
        MoveAirCore(vehicleId, corridorIds, allowCommissioningTraversal: false);

    /// <summary>Restricted air movement used only by simulation-backed commissioning traversals.</summary>
    internal void MoveAirForCommissioning(string vehicleId, IReadOnlyList<string> corridorIds)
    {
        EnsureAwaitingDomainCommissioning(vehicleId, _airVehicleIds, "aircraft");
        MoveAirCore(vehicleId, corridorIds, allowCommissioningTraversal: true);
    }

    private void MoveAirCore(string vehicleId, IReadOnlyList<string> corridorIds, bool allowCommissioningTraversal)
    {
        ArgumentNullException.ThrowIfNull(corridorIds);
        var vehicle = VehicleById(vehicleId);
        if (!_airVehicleIds.Contains(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the air domain.");
        if (allowCommissioningTraversal) EnsureAwaitingDomainCommissioning(vehicleId, _airVehicleIds, "aircraft");
        else EnsureVehicleCommissionedForOperations(vehicle);
        var route = AirRoutes.ResolveRoute(vehicle.NodeId, corridorIds);
        var destination = vehicle.NodeId;
        var cost = 0;
        foreach (var corridor in route)
        {
            if (!StringComparer.Ordinal.Equals(corridor.FromWaypointId, destination))
                throw new InvalidOperationException($"Air corridor {corridor.Id} does not continue from {destination}.");
            destination = corridor.ToWaypointId;
            cost = checked(cost + corridor.EnergyCost);
        }
        if (vehicle.Energy < cost)
            throw new InvalidOperationException($"Aircraft {vehicleId} needs {cost} energy but has {vehicle.Energy}.");
        vehicle.Energy -= cost;
        vehicle.NodeId = destination;
        _events.Add($"vehicle.air-moved:{vehicleId}:{string.Join(",", corridorIds)}:{destination}:energy={vehicle.Energy}");
    }

    /// <summary>Executes an operational water route; newly built vessels must be commissioned first.</summary>
    public void MoveWater(string vehicleId, IReadOnlyList<string> waterwayIds) =>
        MoveWaterCore(vehicleId, waterwayIds, allowCommissioningTraversal: false);

    /// <summary>Restricted water movement used only by simulation-backed commissioning traversals.</summary>
    internal void MoveWaterForCommissioning(string vehicleId, IReadOnlyList<string> waterwayIds)
    {
        EnsureAwaitingDomainCommissioning(vehicleId, _waterVehicleIds, "vessel");
        MoveWaterCore(vehicleId, waterwayIds, allowCommissioningTraversal: true);
    }

    private void MoveWaterCore(string vehicleId, IReadOnlyList<string> waterwayIds, bool allowCommissioningTraversal)
    {
        ArgumentNullException.ThrowIfNull(waterwayIds);
        var vehicle = VehicleById(vehicleId);
        if (!_waterVehicleIds.Contains(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the water domain.");
        if (allowCommissioningTraversal) EnsureAwaitingDomainCommissioning(vehicleId, _waterVehicleIds, "vessel");
        else EnsureVehicleCommissionedForOperations(vehicle);
        var route = WaterRoutes.ResolveRoute(vehicle.NodeId, waterwayIds);
        var destination = vehicle.NodeId;
        var cost = 0;
        foreach (var segment in route)
        {
            if (!StringComparer.Ordinal.Equals(segment.FromWaypointId, destination))
                throw new InvalidOperationException($"Waterway {segment.Id} does not continue from {destination}.");
            destination = segment.ToWaypointId;
            cost = checked(cost + segment.EnergyCost);
        }
        if (vehicle.Energy < cost)
            throw new InvalidOperationException($"Vessel {vehicleId} needs {cost} energy but has {vehicle.Energy}.");
        vehicle.Energy -= cost;
        vehicle.NodeId = destination;
        _events.Add($"vehicle.water-moved:{vehicleId}:{string.Join(",", waterwayIds)}:{destination}:energy={vehicle.Energy}");
    }

    private void EnsureAwaitingDomainCommissioning(
        string vehicleId, HashSet<string> domainVehicles, string label)
    {
        var vehicle = VehicleById(vehicleId);
        if (!domainVehicles.Contains(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered as an {label}.");
        if (!_commissioningRequiredVehicleIds.Contains(vehicleId) || vehicle.IsCommissioned)
            throw new InvalidOperationException($"Vehicle {vehicleId} is not awaiting commissioning traversal.");
    }
}
