namespace ConstructorBots.Simulation;

/// <summary>
/// Registers a player-assembled vehicle as production equipment awaiting its exact
/// simulation-backed commissioning traversal. This is distinct from scenario-fixture registration.
/// </summary>
public sealed partial class Simulation
{
    public void RegisterPlayerBuiltVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        EnsureUncommissionedAtRegistration(vehicle);
        if (!Tracks.ContainsNode(vehicle.NodeId))
            throw new InvalidOperationException($"Vehicle {vehicle.Id} references unknown track node {vehicle.NodeId}.");
        if (_vehicles.ContainsKey(vehicle.Id))
            throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        if (_intersectionReservationByVehicle.ContainsKey(vehicle.Id)
            || _liftBridgeReservationByVehicle.ContainsKey(vehicle.Id)
            || _intersections.Values.Any(intersection => intersection.NodeId == vehicle.NodeId))
            throw new InvalidOperationException(
                $"Vehicle {vehicle.Id} cannot enter commissioning while a controlled transit is pending or its start node is a controlled intersection.");

        _vehicles.Add(vehicle.Id, vehicle);
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.player-built:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}:commissioning-required");
    }
}
