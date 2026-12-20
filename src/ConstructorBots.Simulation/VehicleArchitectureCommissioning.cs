using System.Security.Cryptography;
using System.Text;

namespace ConstructorBots.Simulation;

/// <summary>
/// Stable identity for a complete chassis-owned architecture resultant. This is distinct from
/// VehicleBuildFingerprint because the two build abstractions carry different domain data.
/// </summary>
public static class VehicleArchitectureFingerprint
{
    public static string Compute(VehicleArchitectureResultant build)
    {
        ArgumentNullException.ThrowIfNull(build);
        var modules = build.Modules.OrderBy(item => item.MountPointId, StringComparer.Ordinal)
            .Select(item => string.Join(":", item.MountPointId, item.Module.Id, item.Module.Kind,
                item.Module.MountKind, item.Module.Mass, item.Module.PayloadContribution,
                item.Module.PropulsionContribution, item.Module.BulkVolumeContributionCubicMetres,
                item.Module.Transactor, item.Module.InterfaceId));
        var canonical = string.Join("|", build.ChassisId, build.Locomotion.Mode,
            build.Locomotion.ContactOrSupportCount, (int)build.Locomotion.Environments,
            string.Join(";", modules), build.DryMass, build.PayloadCapacity,
            build.MaximumGrossMass, build.Propulsion, build.BulkVolumeCapacityCubicMetres,
            string.Join(",", build.Transactors.OrderBy(x => x)),
            build.CombinationStandard, build.CombinationRole, build.DockingInterfaceId);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    internal static VehicleDomain DomainOf(VehicleArchitectureResultant build) => build.Locomotion.Mode switch
    {
        LocomotionMode.Flight => VehicleDomain.Air,
        LocomotionMode.Buoyancy or LocomotionMode.WaterPropulsion => VehicleDomain.Water,
        _ => VehicleDomain.Ground
    };
}


/// <summary>
/// Simulation-owned identity for the exact ordered route and endpoint sequence proven by a
/// commissioning traversal. It is re-resolved at receipt consumption; it is not a route
/// suggestion and cannot be substituted with a newly discovered path.
/// </summary>
internal sealed class VehicleCommissioningRouteEvidence
{
    public VehicleDomain Domain { get; }
    public string StartNodeId { get; }
    public string EndNodeId { get; }
    public IReadOnlyList<string> OrderedSegmentIds { get; }
    public IReadOnlyList<string> ExpectedNodeIds { get; }
    public string Fingerprint { get; }

    public VehicleCommissioningRouteEvidence(VehicleDomain domain, string startNodeId,
        string endNodeId, IEnumerable<string> orderedSegmentIds, IEnumerable<string> expectedNodeIds)
    {
        Domain = domain;
        StartNodeId = startNodeId;
        EndNodeId = endNodeId;
        OrderedSegmentIds = Array.AsReadOnly(orderedSegmentIds.ToArray());
        ExpectedNodeIds = Array.AsReadOnly(expectedNodeIds.ToArray());
        if (string.IsNullOrWhiteSpace(StartNodeId) || string.IsNullOrWhiteSpace(EndNodeId)
            || OrderedSegmentIds.Count == 0 || ExpectedNodeIds.Count != OrderedSegmentIds.Count + 1
            || ExpectedNodeIds[0] != StartNodeId || ExpectedNodeIds[^1] != EndNodeId)
            throw new ArgumentException("Commissioning route evidence must describe one complete ordered route.");
        var canonical = string.Join("|", Domain, StartNodeId, EndNodeId,
            string.Join(",", OrderedSegmentIds), string.Join(",", ExpectedNodeIds));
        Fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    public bool IsCurrentFor(Simulation simulation, Vehicle vehicle)
    {
        if (vehicle.NodeId != EndNodeId) return false;
        try
        {
            IReadOnlyList<string> resolvedNodes;
            switch (Domain)
            {
                case VehicleDomain.Ground:
                {
                    _ = simulation.Tracks.ResolveRouteTopology(StartNodeId, OrderedSegmentIds);
                    var nodes = new List<string> { StartNodeId };
                    var cursor = StartNodeId;
                    foreach (var id in OrderedSegmentIds)
                    {
                        var segment = simulation.Tracks.Segments.Single(item => item.Id == id);
                        cursor = segment.Other(cursor);
                        nodes.Add(cursor);
                    }
                    resolvedNodes = nodes;
                    break;
                }
                case VehicleDomain.Air:
                {
                    var route = simulation.AirRoutes.ResolveRoute(StartNodeId, OrderedSegmentIds);
                    resolvedNodes = new[] { StartNodeId }.Concat(route.Select(item => item.ToWaypointId)).ToArray();
                    break;
                }
                case VehicleDomain.Water:
                {
                    var route = simulation.WaterRoutes.ResolveRoute(StartNodeId, OrderedSegmentIds);
                    resolvedNodes = new[] { StartNodeId }.Concat(route.Select(item => item.ToWaypointId)).ToArray();
                    break;
                }
                default:
                    return false;
            }
            return ExpectedNodeIds.SequenceEqual(resolvedNodes, StringComparer.Ordinal)
                && resolvedNodes.Count == OrderedSegmentIds.Count + 1
                && resolvedNodes[^1] == EndNodeId;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}

/// <summary>Immutable proof that one exact architecture build completed its simulation proving route.</summary>
public sealed class VehicleArchitectureCommissioningReceipt
{
    internal VehicleArchitectureCommissioningReceipt(Simulation simulation, string receiptId, string vehicleId,
        string buildFingerprint, string chassisId, string courseId, VehicleDomain domain,
        int completedCheckpoints, int maximumObservedLoad, double? maximumObservedBulkVolumeCubicMetres,
        int bulkVolumeObservationCount, bool bulkVolumeCapacityProven,
        VehicleCommissioningRouteEvidence routeEvidence)
    {
        Simulation = simulation; ReceiptId = receiptId; VehicleId = vehicleId; BuildFingerprint = buildFingerprint;
        ChassisId = chassisId; CourseId = courseId; Domain = domain;
        CompletedCheckpoints = completedCheckpoints; MaximumObservedLoad = maximumObservedLoad;
        MaximumObservedBulkVolumeCubicMetres = maximumObservedBulkVolumeCubicMetres;
        BulkVolumeObservationCount = bulkVolumeObservationCount;
        BulkVolumeCapacityProven = bulkVolumeCapacityProven;
        RouteEvidence = routeEvidence ?? throw new ArgumentNullException(nameof(routeEvidence));
    }

    internal Simulation Simulation { get; }
    public string ReceiptId { get; }
    public string VehicleId { get; }
    public string BuildFingerprint { get; }
    public string ChassisId { get; }
    public string CourseId { get; }
    public VehicleDomain Domain { get; }
    public int CompletedCheckpoints { get; }
    public int MaximumObservedLoad { get; }
    /// <summary>Maximum explicitly measured bulk volume across every sampled checkpoint, in m³.</summary>
    public double? MaximumObservedBulkVolumeCubicMetres { get; }
    /// <summary>Number of checkpoints with an explicit bulk-volume measurement.</summary>
    public int BulkVolumeObservationCount { get; }
    /// <summary>True only when every checkpoint was measured and a positive bulk load was demonstrated.</summary>
    public bool BulkVolumeCapacityProven { get; }
    internal VehicleCommissioningRouteEvidence RouteEvidence { get; }

    internal static string ComputeId(string vehicleId, string fingerprint, string courseId,
        int checkpoints, int maximumLoad, double? maximumBulkVolume, int bulkObservationCount,
        bool bulkVolumeCapacityProven, string routeFingerprint) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join("|", vehicleId, fingerprint, courseId, checkpoints, maximumLoad,
                maximumBulkVolume?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? "unobserved",
                bulkObservationCount, bulkVolumeCapacityProven, routeFingerprint))));
}

/// <summary>
/// Runs an architecture build over ordered, open Simulation.Move segments. It is deterministic
/// game acceptance, not physical gait, traction, terrain, flight, or seaworthiness certification.
/// </summary>
public sealed class VehicleArchitectureCommissioningTraversal
{
    private readonly Simulation _simulation;
    private readonly Vehicle _vehicle;
    private readonly VehicleArchitectureResultant _build;
    private readonly VehicleTestDriveCourse _course;
    private readonly IReadOnlyList<string> _segments;
    private readonly IReadOnlyList<string> _expectedNodes;
    private readonly VehicleDomain _domain;
    private readonly VehicleCommissioningRouteEvidence _routeEvidence;
    private int _completed;
    private int _maximumLoad;
    private double? _maximumObservedBulkVolumeCubicMetres;
    private int _bulkVolumeObservationCount;
    private bool _receiptIssued;
    private VehicleTestDriveSessionStatus _status;

    public VehicleArchitectureCommissioningTraversal(Simulation simulation, string vehicleId,
        VehicleArchitectureResultant build, VehicleTestDriveCourse course,
        IEnumerable<string> orderedSegmentIds)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(orderedSegmentIds);
        if (!simulation.Vehicles.TryGetValue(vehicleId, out var vehicle))
            throw new InvalidOperationException($"Unknown proving-ground vehicle {vehicleId}.");
        var buildDomain = VehicleArchitectureFingerprint.DomainOf(build);
        if (buildDomain != course.Domain)
            throw new InvalidOperationException($"Course domain {course.Domain} cannot test {buildDomain} architecture.");
        if (buildDomain == VehicleDomain.Air && !simulation.IsAirVehicle(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the air domain.");
        if (buildDomain == VehicleDomain.Water && !simulation.IsWaterVehicle(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is not registered in the water domain.");
        var segments = orderedSegmentIds.ToArray();
        if (segments.Length != course.RequiredCheckpoints)
            throw new ArgumentException($"Course {course.Id} requires {course.RequiredCheckpoints} traversal checkpoints; received {segments.Length}.", nameof(orderedSegmentIds));
        // Validate the complete domain topology before promoting a scenario vehicle into
        // the commissioning-required lifecycle.
        var expectedNodes = new List<string> { vehicle.NodeId };
        switch (buildDomain)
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
                throw new ArgumentOutOfRangeException(nameof(buildDomain));
        }
        if (expectedNodes.Count != course.RequiredCheckpoints + 1)
            throw new InvalidOperationException("The resolved domain route does not match the required checkpoint count.");
        if (build.Propulsion < course.MinimumPropulsion)
            throw new InvalidOperationException($"Architecture propulsion {build.Propulsion} is below course {course.Id} minimum {course.MinimumPropulsion}; the vehicle was not enrolled.");
        simulation.BindVehicleCommissioningBuild(vehicleId, "architecture", VehicleArchitectureFingerprint.Compute(build));
        _simulation = simulation; _vehicle = vehicle; _build = build; _course = course;
        _segments = Array.AsReadOnly(segments);
        _expectedNodes = Array.AsReadOnly(expectedNodes.ToArray());
        _domain = buildDomain;
        _routeEvidence = new VehicleCommissioningRouteEvidence(buildDomain, expectedNodes[0],
            expectedNodes[^1], segments, expectedNodes);
        _status = build.Propulsion >= course.MinimumPropulsion
            ? VehicleTestDriveSessionStatus.Active : VehicleTestDriveSessionStatus.Failed;
    }

    public VehicleTestDriveSessionStatus Status => _status;
    public int CompletedCheckpoints => _completed;
    public int RequiredCheckpoints => _course.RequiredCheckpoints;
    public string BuildFingerprint => VehicleArchitectureFingerprint.Compute(_build);

    public bool AdvanceNextCheckpoint() => AdvanceNextCheckpointCore(null);

    /// <summary>
    /// Advances one checkpoint while recording an explicit measured bulk load in cubic metres.
    /// This is simulation acceptance evidence supplied by the proving fixture/operator; it is
    /// not a physical sensor or engineering certification.
    /// </summary>
    public bool AdvanceNextCheckpoint(double observedBulkVolumeCubicMetres)
    {
        if (!double.IsFinite(observedBulkVolumeCubicMetres) || observedBulkVolumeCubicMetres < 0)
            throw new ArgumentOutOfRangeException(nameof(observedBulkVolumeCubicMetres),
                "Observed bulk volume must be finite and non-negative cubic metres.");
        return AdvanceNextCheckpointCore(observedBulkVolumeCubicMetres);
    }

    private bool AdvanceNextCheckpointCore(double? observedBulkVolumeCubicMetres)
    {
        if (_status != VehicleTestDriveSessionStatus.Active)
            throw new InvalidOperationException($"Architecture proving traversal is {_status}.");
        var load = _vehicle.CargoCount;
        var index = _completed;
        if (_vehicle.NodeId != _expectedNodes[index])
        {
            _status = VehicleTestDriveSessionStatus.Failed;
            return false;
        }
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
            _completed++;
            _status = VehicleTestDriveSessionStatus.Failed;
            return false;
        }

        if (_vehicle.NodeId != _expectedNodes[index + 1])
        {
            _status = VehicleTestDriveSessionStatus.Failed;
            return false;
        }
        _maximumLoad = Math.Max(_maximumLoad, load);
        if (observedBulkVolumeCubicMetres.HasValue)
        {
            _bulkVolumeObservationCount++;
            _maximumObservedBulkVolumeCubicMetres = Math.Max(
                _maximumObservedBulkVolumeCubicMetres ?? 0, observedBulkVolumeCubicMetres.Value);
        }
        var bulkVolumeSafe = !observedBulkVolumeCubicMetres.HasValue
            || observedBulkVolumeCubicMetres.Value <= _build.BulkVolumeCapacityCubicMetres;
        var safe = load <= _course.MaximumTestLoad && load <= _build.PayloadCapacity
            && checked(_build.DryMass + load) <= _build.MaximumGrossMass && bulkVolumeSafe;
        _completed++;
        if (!safe)
        {
            _status = VehicleTestDriveSessionStatus.Failed;
            return false;
        }
        if (_completed == _course.RequiredCheckpoints)
            _status = VehicleTestDriveSessionStatus.Completed;
        return true;
    }

    public VehicleArchitectureCommissioningReceipt IssueReceipt()
    {
        if (_status != VehicleTestDriveSessionStatus.Completed)
            throw new InvalidOperationException("A passing architecture commissioning receipt requires every proving checkpoint to complete safely.");
        if (_receiptIssued)
            throw new InvalidOperationException("This architecture proving traversal has already issued its receipt.");
        _receiptIssued = true;
        var fingerprint = BuildFingerprint;
        var bulkVolumeProven = _bulkVolumeObservationCount == _completed
            && _maximumObservedBulkVolumeCubicMetres is > 0;
        var id = VehicleArchitectureCommissioningReceipt.ComputeId(
            _vehicle.Id, fingerprint, _course.Id, _completed, _maximumLoad,
            _maximumObservedBulkVolumeCubicMetres, _bulkVolumeObservationCount,
            bulkVolumeProven, _routeEvidence.Fingerprint);
        var receipt = new VehicleArchitectureCommissioningReceipt(_simulation, id, _vehicle.Id, fingerprint,
            _build.ChassisId, _course.Id, _course.Domain, _completed, _maximumLoad,
            _maximumObservedBulkVolumeCubicMetres, _bulkVolumeObservationCount, bulkVolumeProven,
            _routeEvidence);
        _simulation.RegisterArchitectureCommissioningReceipt(receipt);
        return receipt;
    }
}

public sealed partial class Simulation
{
    private readonly HashSet<string> _consumedArchitectureCommissioningReceipts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _issuedArchitectureCommissioningReceipts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _architectureCommissionedBuildFingerprints = new(StringComparer.Ordinal);
    private readonly HashSet<string> _architectureBulkVolumeProvenVehicles = new(StringComparer.Ordinal);

    internal void RegisterArchitectureCommissioningReceipt(VehicleArchitectureCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        lock (_vehicleCommissioningSync)
        {
            if (!ReferenceEquals(receipt.Simulation, this)
                || !_vehicleCommissioningBuildBindings.TryGetValue(receipt.VehicleId, out var enrolled)
                || !StringComparer.Ordinal.Equals(enrolled, $"architecture:{receipt.BuildFingerprint}")
                || !_issuedArchitectureCommissioningReceipts.Add(receipt.ReceiptId))
                throw new InvalidOperationException("Architecture receipt was not issued by this vehicle's enrolled simulation traversal.");
        }
    }

    /// <summary>Returns true only when this registered vehicle was commissioned against this exact architecture build.</summary>
    public bool IsArchitectureBuildCommissioned(string vehicleId, VehicleArchitectureResultant build)
    {
        ArgumentNullException.ThrowIfNull(build);
        lock (_vehicleCommissioningSync)
        {
            return _vehicles.TryGetValue(vehicleId, out var vehicle)
                && vehicle.IsCommissioned
                && _architectureCommissionedBuildFingerprints.TryGetValue(vehicleId, out var fingerprint)
                && StringComparer.Ordinal.Equals(fingerprint, VehicleArchitectureFingerprint.Compute(build));
        }
    }

    /// <summary>
    /// Returns true only when the exact commissioned architecture build also completed an
    /// explicit positive bulk-volume observation at every commissioning checkpoint.
    /// A declared capacity without that evidence is not eligible for bulk-material shipment.
    /// </summary>
    public bool IsArchitectureBulkVolumeCapacityProven(string vehicleId, VehicleArchitectureResultant build)
    {
        ArgumentNullException.ThrowIfNull(build);
        lock (_vehicleCommissioningSync)
        {
            return IsArchitectureBuildCommissioned(vehicleId, build)
                && _architectureBulkVolumeProvenVehicles.Contains(vehicleId);
        }
    }

    /// <summary>Commissions the exact registered vehicle after architecture-bound route evidence passes.</summary>
    public void CommissionExistingArchitectureVehicle(string vehicleId,
        VehicleArchitectureResultant build, VehicleArchitectureCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(receipt);
        lock (_vehicleCommissioningSync)
        {
            if (!_vehicles.TryGetValue(vehicleId, out var vehicle))
                throw new InvalidOperationException($"Unknown proving-ground vehicle {vehicleId}.");
            var fingerprint = VehicleArchitectureFingerprint.Compute(build);
            if (!ReferenceEquals(receipt.Simulation, this)
                || !_vehicleCommissioningBuildBindings.TryGetValue(vehicleId, out var enrolledBuild)
                || !StringComparer.Ordinal.Equals(enrolledBuild, $"architecture:{fingerprint}")
                || !_issuedArchitectureCommissioningReceipts.Contains(receipt.ReceiptId)
                || receipt.ReceiptId != VehicleArchitectureCommissioningReceipt.ComputeId(
                    vehicleId, fingerprint, receipt.CourseId, receipt.CompletedCheckpoints, receipt.MaximumObservedLoad,
                    receipt.MaximumObservedBulkVolumeCubicMetres, receipt.BulkVolumeObservationCount,
                    receipt.BulkVolumeCapacityProven, receipt.RouteEvidence.Fingerprint)
                || receipt.BulkVolumeObservationCount < 0
                || receipt.BulkVolumeObservationCount > receipt.CompletedCheckpoints
                || (receipt.BulkVolumeCapacityProven
                    && (receipt.BulkVolumeObservationCount != receipt.CompletedCheckpoints
                        || receipt.MaximumObservedBulkVolumeCubicMetres is not > 0
                        || receipt.MaximumObservedBulkVolumeCubicMetres.GetValueOrDefault() > build.BulkVolumeCapacityCubicMetres))
                || (!receipt.BulkVolumeCapacityProven && receipt.BulkVolumeObservationCount == receipt.CompletedCheckpoints
                    && receipt.MaximumObservedBulkVolumeCubicMetres is > 0)
                || receipt.VehicleId != vehicleId || receipt.BuildFingerprint != fingerprint
                || receipt.ChassisId != build.ChassisId
                || receipt.Domain != VehicleArchitectureFingerprint.DomainOf(build)
                || receipt.CompletedCheckpoints <= 0 || string.IsNullOrWhiteSpace(receipt.CourseId)
                || receipt.MaximumObservedLoad < 0
                || receipt.MaximumObservedLoad > build.PayloadCapacity
                || checked(build.DryMass + receipt.MaximumObservedLoad) > build.MaximumGrossMass)
                throw new InvalidOperationException("Architecture commissioning receipt does not match this exact vehicle build and proving lifecycle.");
            if (vehicle.CargoCount > receipt.MaximumObservedLoad
                || vehicle.CargoCount > build.PayloadCapacity
                || checked(build.DryMass + vehicle.CargoCount) > build.MaximumGrossMass)
                throw new InvalidOperationException("The vehicle's live cargo no longer matches its proven architecture commissioning load or build envelope.");
            if (!receipt.RouteEvidence.IsCurrentFor(this, vehicle))
                throw new InvalidOperationException("The architecture proving route or its terminal vehicle position no longer matches the issued commissioning evidence.");
            if (vehicle.IsCommissioned)
                throw new InvalidOperationException($"Vehicle {vehicleId} is already commissioned.");
            if (_consumedArchitectureCommissioningReceipts.Contains(receipt.ReceiptId))
                throw new InvalidOperationException("Architecture commissioning receipt has already been consumed.");
            _consumedArchitectureCommissioningReceipts.Add(receipt.ReceiptId);
            _architectureCommissionedBuildFingerprints[vehicle.Id] = fingerprint;
            if (receipt.BulkVolumeCapacityProven)
                _architectureBulkVolumeProvenVehicles.Add(vehicle.Id);
            vehicle.IsCommissioned = true;
            _events.Add($"vehicle.architecture-commissioned:{vehicle.Id}:{receipt.ReceiptId}:{receipt.BuildFingerprint}");
        }
    }
}
