namespace ConstructorBots.Simulation;

/// <summary>
/// Drives a commissioning session through real Simulation.Move operations over an ordered
/// proving-course route. Each checkpoint is accepted only after the vehicle reaches the next
/// node through an open track segment and remains inside its assembled load envelope.
/// This is deterministic game acceptance, not Physics certification.
/// </summary>
public sealed class VehicleTestDriveTraversal
{
    private readonly Simulation _simulation;
    private readonly Vehicle _vehicle;
    private readonly VehicleAssemblyResultant _assembly;
    private readonly VehicleTestDriveSession _session;
    private readonly IReadOnlyList<string> _segments;

    public VehicleTestDriveTraversal(
        Simulation simulation,
        string vehicleId,
        VehicleAssemblyResultant assembly,
        VehicleTestDriveCourse course,
        IEnumerable<string> orderedSegmentIds)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(orderedSegmentIds);
        if (!simulation.Vehicles.TryGetValue(vehicleId, out var vehicle))
            throw new InvalidOperationException($"Unknown proving-ground vehicle {vehicleId}.");
        var segments = orderedSegmentIds.ToArray();
        if (segments.Length != course.RequiredCheckpoints)
            throw new ArgumentException(
                $"Course {course.Id} requires {course.RequiredCheckpoints} traversal checkpoints; received {segments.Length}.",
                nameof(orderedSegmentIds));
        if (assembly.Domain != course.Domain)
            throw new InvalidOperationException($"Course domain {course.Domain} cannot test {assembly.Domain} assembly.");
        if (assembly.Domain != VehicleDomain.Ground)
            throw new InvalidOperationException("The current Simulation.Move proving route supports ground assemblies only; air and water commissioning require their domain-specific movement simulations.");
        // Validate the complete static route before changing the vehicle's lifecycle state.
        // Invalid course setup must not strand a scenario vehicle in commissioning-required state.
        _ = simulation.Tracks.ResolveRouteTopology(vehicle.NodeId, segments);
        if (assembly.Propulsion < course.MinimumPropulsion)
            throw new InvalidOperationException($"Assembly propulsion {assembly.Propulsion} is below course {course.Id} minimum {course.MinimumPropulsion}; the vehicle was not enrolled.");
        simulation.BindVehicleCommissioningBuild(vehicleId, "assembly", VehicleBuildFingerprint.Compute(assembly));
        _simulation = simulation;
        _vehicle = vehicle;
        _assembly = assembly;
        _segments = Array.AsReadOnly(segments);
        _session = new VehicleTestDriveSession(assembly, course);
    }

    public VehicleTestDriveSessionStatus Status => _session.Status;
    public int CompletedCheckpoints => _session.NextCheckpointIndex;
    public string BuildFingerprint => _session.BuildFingerprint;

    /// <summary>
    /// Executes exactly one next route segment using the authoritative simulation movement
    /// operation. A blocked, invalid, underpowered, or otherwise rejected move fails the run.
    /// Observed load comes from the vehicle's live cargo inventory, not caller input.
    /// </summary>
    public bool AdvanceNextCheckpoint()
    {
        if (_session.Status != VehicleTestDriveSessionStatus.Active)
            throw new InvalidOperationException($"Test-drive traversal is {_session.Status}.");
        var index = _session.NextCheckpointIndex;
        var observedLoad = _vehicle.CargoCount;
        try
        {
            _simulation.MoveForCommissioning(_vehicle.Id, [_segments[index]]);
        }
        catch (InvalidOperationException)
        {
            _session.RecordCheckpoint(index, observedLoad, false);
            return false;
        }

        var withinAssemblyEnvelope = observedLoad <= _assembly.PayloadCapacity
            && checked(_assembly.DryMass + observedLoad) <= _assembly.MaximumGrossMass;
        return _session.RecordCheckpoint(index, observedLoad, withinAssemblyEnvelope);
    }

    public VehicleCommissioningReceipt IssueReceipt()
    {
        var receipt = _session.IssueReceipt().BindToVehicle(_vehicle.Id).BindToSimulation(_simulation);
        _simulation.RegisterVehicleCommissioningReceipt(receipt);
        return receipt;
    }
}
