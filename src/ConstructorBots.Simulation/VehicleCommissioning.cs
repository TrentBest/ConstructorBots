using System.Security.Cryptography;
using System.Text;

namespace ConstructorBots.Simulation;

public enum VehicleTestDriveSessionStatus { Active, Failed, Completed }

public sealed record VehicleTestDriveCheckpointEvidence(
    int CheckpointIndex,
    int ObservedLoad,
    bool CompletedSafely);

/// <summary>
/// A stateful, deterministic acceptance run. Evidence is appended one checkpoint at a time;
/// callers cannot submit a completed-run summary to obtain a passing receipt.
/// This is game-simulation acceptance, not Physics certification.
/// </summary>
public sealed class VehicleTestDriveSession
{
    private readonly VehicleAssemblyResultant _assembly;
    private readonly VehicleTestDriveCourse _course;
    private readonly List<VehicleTestDriveCheckpointEvidence> _evidence = [];
    private bool _receiptIssued;

    public VehicleTestDriveSessionStatus Status { get; private set; } = VehicleTestDriveSessionStatus.Active;
    public int NextCheckpointIndex => _evidence.Count;
    public int RequiredCheckpoints => _course.RequiredCheckpoints;
    public IReadOnlyList<VehicleTestDriveCheckpointEvidence> Evidence => _evidence.AsReadOnly();
    public string BuildFingerprint { get; }

    public VehicleTestDriveSession(VehicleAssemblyResultant assembly, VehicleTestDriveCourse course)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(course);
        if (assembly.Domain != course.Domain)
            throw new InvalidOperationException($"Course domain {course.Domain} cannot test {assembly.Domain} assembly.");
        _assembly = assembly;
        _course = course;
        BuildFingerprint = VehicleBuildFingerprint.Compute(assembly);
        if (assembly.Propulsion < course.MinimumPropulsion)
            Status = VehicleTestDriveSessionStatus.Failed;
    }

    /// <summary>Records exactly the next checkpoint. Unsafe or out-of-envelope evidence fails the session closed.</summary>
    public bool RecordCheckpoint(int checkpointIndex, int observedLoad, bool completedSafely)
    {
        EnsureActive();
        if (checkpointIndex != _evidence.Count)
            throw new InvalidOperationException($"Expected checkpoint {_evidence.Count}, received {checkpointIndex}.");
        if (observedLoad < 0) throw new ArgumentOutOfRangeException(nameof(observedLoad));

        var evidence = new VehicleTestDriveCheckpointEvidence(checkpointIndex, observedLoad, completedSafely);
        _evidence.Add(evidence);
        var withinEnvelope = observedLoad <= _course.MaximumTestLoad
            && observedLoad <= _assembly.PayloadCapacity
            && checked(_assembly.DryMass + observedLoad) <= _assembly.MaximumGrossMass;
        if (!completedSafely || !withinEnvelope)
        {
            Status = VehicleTestDriveSessionStatus.Failed;
            return false;
        }

        if (_evidence.Count == _course.RequiredCheckpoints)
            Status = VehicleTestDriveSessionStatus.Completed;
        return true;
    }

    /// <summary>Issues one immutable deterministic receipt after every required checkpoint has passed.</summary>
    public VehicleCommissioningReceipt IssueReceipt() => IssueReceiptWithRouteEvidence(null);

    internal VehicleCommissioningReceipt IssueReceiptWithRouteEvidence(
        VehicleCommissioningRouteEvidence? routeEvidence)
    {
        if (Status != VehicleTestDriveSessionStatus.Completed)
            throw new InvalidOperationException("A passing commissioning receipt requires every checkpoint to complete safely.");
        if (_receiptIssued)
            throw new InvalidOperationException("This test-drive session has already issued its receipt.");

        _receiptIssued = true;
        var maximumObservedLoad = _evidence.Max(item => item.ObservedLoad);
        var receiptId = VehicleCommissioningReceipt.ComputeId(
            BuildFingerprint, _course.Id, _evidence.Count, maximumObservedLoad,
            routeFingerprint: routeEvidence?.Fingerprint);
        return new VehicleCommissioningReceipt(receiptId, BuildFingerprint, _assembly.ChassisId,
            _assembly.Domain, _assembly.PartIds, _course.Id, _evidence.Count, maximumObservedLoad,
            routeEvidence: routeEvidence);
    }

    private void EnsureActive()
    {
        if (Status != VehicleTestDriveSessionStatus.Active)
            throw new InvalidOperationException($"Test-drive session is {Status} and cannot accept more checkpoints.");
    }
}

public sealed class VehicleCommissioningReceipt
{
    internal VehicleCommissioningReceipt(string receiptId, string buildFingerprint, string chassisId,
        VehicleDomain domain, IReadOnlyList<string> partIds, string courseId,
        int completedCheckpoints, int maximumObservedLoad, string vehicleId = "", Simulation? simulation = null,
        VehicleCommissioningRouteEvidence? routeEvidence = null)
    {
        Simulation = simulation;
        ReceiptId = receiptId;
        BuildFingerprint = buildFingerprint;
        ChassisId = chassisId;
        Domain = domain;
        PartIds = Array.AsReadOnly(partIds.ToArray());
        CourseId = courseId;
        CompletedCheckpoints = completedCheckpoints;
        MaximumObservedLoad = maximumObservedLoad;
        VehicleId = vehicleId;
        RouteEvidence = routeEvidence;
    }

    public string ReceiptId { get; }
    public string BuildFingerprint { get; }
    public string ChassisId { get; }
    public VehicleDomain Domain { get; }
    public IReadOnlyList<string> PartIds { get; }
    public string CourseId { get; }
    public int CompletedCheckpoints { get; }
    public int MaximumObservedLoad { get; }
    public string VehicleId { get; }
    internal Simulation? Simulation { get; }
    internal VehicleCommissioningRouteEvidence? RouteEvidence { get; }

    internal VehicleCommissioningReceipt BindToVehicle(string vehicleId)
    {
        if (string.IsNullOrWhiteSpace(vehicleId)) throw new ArgumentException("A vehicle identity is required.", nameof(vehicleId));
        if (!string.IsNullOrEmpty(VehicleId) && VehicleId != vehicleId)
            throw new InvalidOperationException("This commissioning receipt is already bound to another vehicle.");
        var id = ComputeId(BuildFingerprint, CourseId, CompletedCheckpoints, MaximumObservedLoad,
            vehicleId, RouteEvidence?.Fingerprint);
        return new VehicleCommissioningReceipt(id, BuildFingerprint, ChassisId, Domain, PartIds,
            CourseId, CompletedCheckpoints, MaximumObservedLoad, vehicleId, Simulation, RouteEvidence);
    }

    internal VehicleCommissioningReceipt BindToSimulation(Simulation simulation)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        if (Simulation is not null && !ReferenceEquals(Simulation, simulation))
            throw new InvalidOperationException("This commissioning receipt is already bound to another simulation world.");
        return new VehicleCommissioningReceipt(ReceiptId, BuildFingerprint, ChassisId, Domain, PartIds,
            CourseId, CompletedCheckpoints, MaximumObservedLoad, VehicleId, simulation, RouteEvidence);
    }

    internal static string ComputeId(string fingerprint, string courseId, int checkpoints, int maximumLoad,
        string vehicleId = "", string? routeFingerprint = null)
    {
        var canonical = $"{fingerprint}|{courseId}|{checkpoints}|{maximumLoad}|{vehicleId}|{routeFingerprint ?? string.Empty}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}

public static class VehicleBuildFingerprint
{
    /// <summary>Stable SHA-256 identity for the exact deterministic assembly resultant.</summary>
    public static string Compute(VehicleAssemblyResultant assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var canonical = string.Join("|",
            assembly.ChassisId,
            assembly.ChassisKind,
            assembly.Domain,
            string.Join(",", assembly.PartIds.OrderBy(item => item, StringComparer.Ordinal)),
            assembly.DryMass,
            assembly.PayloadCapacity,
            assembly.MaximumGrossMass,
            assembly.Propulsion,
            string.Join(",", assembly.MobilityInterfaces
                .OrderBy(item => item.Kind).ThenBy(item => item.Size)
                .Select(item => $"{item.Kind}:{item.Size}")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }
}

public sealed partial class Simulation
{
    private readonly HashSet<string> _consumedVehicleCommissioningReceipts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _issuedVehicleCommissioningReceipts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _vehicleCommissioningBuildBindings = new(StringComparer.Ordinal);
    private readonly object _vehicleCommissioningSync = new();

    internal void BindVehicleCommissioningBuild(string vehicleId, string buildKind, string fingerprint)
    {
        if (string.IsNullOrWhiteSpace(buildKind) || string.IsNullOrWhiteSpace(fingerprint))
            throw new ArgumentException("A build kind and fingerprint are required.");
        lock (_vehicleCommissioningSync)
        {
            if (!_vehicles.TryGetValue(vehicleId, out var vehicle))
                throw new InvalidOperationException($"Unknown proving-ground vehicle {vehicleId}.");
            if (vehicle.IsCommissioned)
                throw new InvalidOperationException($"Vehicle {vehicleId} is already commissioned.");
            var binding = $"{buildKind}:{fingerprint}";
            if (_vehicleCommissioningBuildBindings.TryGetValue(vehicleId, out var existing))
            {
                if (!StringComparer.Ordinal.Equals(existing, binding))
                    throw new InvalidOperationException($"Vehicle {vehicleId} is already bound to a different commissioning build.");
            }
            else
            {
                RegisterBuiltVehicle(vehicleId);
                _vehicleCommissioningBuildBindings.Add(vehicleId, binding);
            }
        }
    }

    internal void RegisterVehicleCommissioningReceipt(VehicleCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        lock (_vehicleCommissioningSync)
        {
            if (!ReferenceEquals(receipt.Simulation, this)
                || !_vehicleCommissioningBuildBindings.TryGetValue(receipt.VehicleId, out var enrolled)
                || !StringComparer.Ordinal.Equals(enrolled, $"assembly:{receipt.BuildFingerprint}")
                || receipt.RouteEvidence is null
            || !_issuedVehicleCommissioningReceipts.Add(receipt.ReceiptId))
                throw new InvalidOperationException("Commissioning receipt was not issued by this vehicle's enrolled simulation traversal.");
        }
    }

    /// <summary>Completes commissioning for the exact vehicle that traversed its proving course.</summary>
    public void CommissionExistingVehicle(string vehicleId, VehicleAssemblyResultant assembly, VehicleCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(receipt);
        lock (_vehicleCommissioningSync)
        {
            if (!_vehicles.TryGetValue(vehicleId, out var vehicle))
                throw new InvalidOperationException($"Unknown proving-ground vehicle {vehicleId}.");
            ValidateCommissioningReceipt(vehicle, assembly, receipt);
            if (vehicle.IsCommissioned)
                throw new InvalidOperationException($"Vehicle {vehicleId} is already commissioned.");
            if (_consumedVehicleCommissioningReceipts.Contains(receipt.ReceiptId))
                throw new InvalidOperationException("Commissioning receipt has already been consumed.");
            _consumedVehicleCommissioningReceipts.Add(receipt.ReceiptId);
            vehicle.IsCommissioned = true;
            _events.Add($"vehicle.commissioned:{vehicle.Id}:{receipt.ReceiptId}:{receipt.BuildFingerprint}");
        }
    }

    private void ValidateCommissioningReceipt(Vehicle vehicle, VehicleAssemblyResultant assembly, VehicleCommissioningReceipt receipt)
    {
        var fingerprint = VehicleBuildFingerprint.Compute(assembly);
        if (!ReferenceEquals(receipt.Simulation, this)
            || !_vehicleCommissioningBuildBindings.TryGetValue(vehicle.Id, out var enrolledBuild)
            || !StringComparer.Ordinal.Equals(enrolledBuild, $"assembly:{fingerprint}")
            || !_issuedVehicleCommissioningReceipts.Contains(receipt.ReceiptId)
            || receipt.ReceiptId != VehicleCommissioningReceipt.ComputeId(
                fingerprint, receipt.CourseId, receipt.CompletedCheckpoints, receipt.MaximumObservedLoad,
                vehicle.Id, receipt.RouteEvidence?.Fingerprint)
            || receipt.BuildFingerprint != fingerprint || receipt.ChassisId != assembly.ChassisId
            || receipt.Domain != assembly.Domain || !receipt.PartIds.SequenceEqual(assembly.PartIds)
            || receipt.VehicleId != vehicle.Id || receipt.CompletedCheckpoints <= 0
            || string.IsNullOrWhiteSpace(receipt.CourseId) || string.IsNullOrWhiteSpace(receipt.ReceiptId)
            || receipt.RouteEvidence is null
            || receipt.RouteEvidence.Domain != assembly.Domain
            || !receipt.RouteEvidence.IsCurrentFor(this, vehicle))
            throw new InvalidOperationException("Commissioning receipt does not match this exact vehicle assembly and lifecycle.");

        if (receipt.MaximumObservedLoad < 0
            || receipt.MaximumObservedLoad > assembly.PayloadCapacity
            || checked(assembly.DryMass + receipt.MaximumObservedLoad) > assembly.MaximumGrossMass
            || vehicle.CargoCount > receipt.MaximumObservedLoad
            || vehicle.CargoCount > assembly.PayloadCapacity
            || checked(assembly.DryMass + vehicle.CargoCount) > assembly.MaximumGrossMass)
            throw new InvalidOperationException("The vehicle's live cargo no longer matches its proven commissioning load or assembly envelope.");
    }

    /// <summary>
    /// Legacy compatibility entry point for an already registered, enrolled vehicle.
    /// The supplied object must be the exact instance that completed the proving traversal;
    /// this method never inserts or substitutes a vehicle.
    /// </summary>
    public void AddCommissionedVehicle(Vehicle vehicle, VehicleAssemblyResultant assembly, VehicleCommissioningReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(receipt);
        lock (_vehicleCommissioningSync)
        {
            if (!_vehicles.TryGetValue(vehicle.Id, out var enrolled) || !ReferenceEquals(enrolled, vehicle))
                throw new InvalidOperationException("A commissioned vehicle must be the exact registered instance that completed its proving traversal; register it before proving and use CommissionExistingVehicle.");
            CommissionExistingVehicle(vehicle.Id, assembly, receipt);
        }
    }
}
