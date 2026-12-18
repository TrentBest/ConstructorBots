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
    private readonly IReadOnlyList<string> _expectedNodes;
    private readonly VehicleDomain _domain;
    private readonly VehicleCommissioningRouteEvidence _routeEvidence;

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
        if (assembly.Domain == VehicleDomain.Air && !simulation.IsAirVehicle(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the air domain.");
        if (assembly.Domain == VehicleDomain.Water && !simulation.IsWaterVehicle(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the water domain.");
        var expectedNodes = new List<string> { vehicle.NodeId };
        switch (assembly.Domain)
        {
            case VehicleDomain.Ground:
            {
                _ = simulation.Tracks.ResolveRouteTopology(vehicle.NodeId, segments);
                var cursor = vehicle.NodeId;
                foreach (var id in segments)
                {
                    var segment = simulation.Tracks.Segments.Single(item => item.Id == id);
                    cursor = segment.Other(cursor);
                    expectedNodes.Add(cursor);
                }
                break;
            }
            case VehicleDomain.Air:
            {
                var route = simulation.AirRoutes.ResolveRoute(vehicle.NodeId, segments);
                expectedNodes.AddRange(route.Select(item => item.ToWaypointId));
                break;
            }
            case VehicleDomain.Water:
            {
                var route = simulation.WaterRoutes.ResolveRoute(vehicle.NodeId, segments);
                expectedNodes.AddRange(route.Select(item => item.ToWaypointId));
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(assembly.Domain));
        }
        if (expectedNodes.Count != course.RequiredCheckpoints + 1)
            throw new InvalidOperationException("The resolved domain route does not match the required checkpoint count.");
        if (assembly.Propulsion < course.MinimumPropulsion)
            throw new InvalidOperationException($"Assembly propulsion {assembly.Propulsion} is below course {course.Id} minimum {course.MinimumPropulsion}; the vehicle was not enrolled.");
        simulation.BindVehicleCommissioningBuild(vehicleId, "assembly", VehicleBuildFingerprint.Compute(assembly));
        _simulation = simulation;
        _vehicle = vehicle;
        _assembly = assembly;
        _segments = Array.AsReadOnly(segments);
        _expectedNodes = Array.AsReadOnly(expectedNodes.ToArray());
        _domain = assembly.Domain;
        _routeEvidence = new VehicleCommissioningRouteEvidence(assembly.Domain, expectedNodes[0],
            expectedNodes[^1], segments, expectedNodes);
        _session = new VehicleTestDriveSession(assembly, course);
    }

    public VehicleTestDriveSessionStatus Status => _session.Status;
    public int CompletedCheckpoints => _session.NextCheckpointIndex;
    public int RequiredCheckpoints => _session.RequiredCheckpoints;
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
        if (!StringComparer.Ordinal.Equals(_vehicle.NodeId, _expectedNodes[index]))
            return _session.RecordCheckpoint(index, observedLoad, false);
        try
        {
            switch (_domain)
            {
                case VehicleDomain.Ground:
                    _simulation.MoveForCommissioning(_vehicle.Id, [_segments[index]]);
                    break;
                case VehicleDomain.Air:
                    _simulation.MoveAirForCommissioning(_vehicle.Id, [_segments[index]]);
                    break;
                case VehicleDomain.Water:
                    _simulation.MoveWaterForCommissioning(_vehicle.Id, [_segments[index]]);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        catch (InvalidOperationException)
        {
            _session.RecordCheckpoint(index, observedLoad, false);
            return false;
        }

        var reachedExpectedNode = StringComparer.Ordinal.Equals(_vehicle.NodeId, _expectedNodes[index + 1]);
        var withinAssemblyEnvelope = observedLoad <= _assembly.PayloadCapacity
            && checked(_assembly.DryMass + observedLoad) <= _assembly.MaximumGrossMass;
        return _session.RecordCheckpoint(index, observedLoad, reachedExpectedNode && withinAssemblyEnvelope);
    }

    public VehicleCommissioningReceipt IssueReceipt()
    {
        var receipt = _session.IssueReceiptWithRouteEvidence(_routeEvidence)
            .BindToVehicle(_vehicle.Id).BindToSimulation(_simulation);
        _simulation.RegisterVehicleCommissioningReceipt(receipt);
        return receipt;
    }
}
