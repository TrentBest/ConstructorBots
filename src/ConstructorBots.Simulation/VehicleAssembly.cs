namespace ConstructorBots.Simulation;

public enum VehicleDomain { Ground, Air, Water }
public enum VehiclePartSlot { Mobility, Powertrain, Structure, CargoSystem, Control, Utility }
public enum VehicleChassisKind { Kart, UtilityTruck, Hauler, Excavator, FixedWingAirframe, RotorcraftAirframe, WorkboatHull, FastBoatHull }

public sealed record VehiclePartDefinition
{
    public VehiclePartDefinition(string id, VehicleDomain domain, VehiclePartSlot slot, int mass,
        int payloadCapacity = 0, int propulsion = 0,
        MobilityInterfaceKind? mobilityKind = null, MobilityInterfaceSize? mobilitySize = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A part ID is required.", nameof(id));
        if (mass < 0 || payloadCapacity < 0 || propulsion < 0) throw new ArgumentOutOfRangeException(nameof(mass));
        if ((mobilityKind is null) != (mobilitySize is null))
            throw new ArgumentException("Mobility kind and size must be declared together.");
        if (mobilityKind is not null && domain != VehicleDomain.Ground)
            throw new ArgumentException("Ground mobility interfaces cannot be assigned to air or water parts.");
        Id = id; Domain = domain; Slot = slot; Mass = mass;
        PayloadCapacity = payloadCapacity; Propulsion = propulsion;
        MobilityKind = mobilityKind; MobilitySize = mobilitySize;
    }
    public string Id { get; }
    public VehicleDomain Domain { get; }
    public VehiclePartSlot Slot { get; }
    public int Mass { get; }
    public int PayloadCapacity { get; }
    public int Propulsion { get; }
    public MobilityInterfaceKind? MobilityKind { get; }
    public MobilityInterfaceSize? MobilitySize { get; }
}

public sealed record VehicleChassisSpecification
{
    public VehicleChassisSpecification(string id, VehicleChassisKind kind, VehicleDomain domain,
        int dryMass, int basePayloadCapacity, int maximumGrossMass, IEnumerable<VehiclePartSlot> requiredSlots)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A chassis ID is required.", nameof(id));
        if (dryMass <= 0 || basePayloadCapacity < 0 || maximumGrossMass < dryMass + basePayloadCapacity)
            throw new ArgumentOutOfRangeException(nameof(dryMass));
        ArgumentNullException.ThrowIfNull(requiredSlots);
        var declaredSlots = requiredSlots.ToArray();
        var slots = declaredSlots.Distinct().OrderBy(x => x).ToArray();
        if (slots.Length == 0 || slots.Length != declaredSlots.Length)
            throw new ArgumentException("A chassis requires a non-empty set of unique part slots.", nameof(requiredSlots));
        Id = id; Kind = kind; Domain = domain; DryMass = dryMass;
        BasePayloadCapacity = basePayloadCapacity; MaximumGrossMass = maximumGrossMass;
        RequiredSlots = Array.AsReadOnly(slots);
    }
    public string Id { get; }
    public VehicleChassisKind Kind { get; }
    public VehicleDomain Domain { get; }
    public int DryMass { get; }
    public int BasePayloadCapacity { get; }
    public int MaximumGrossMass { get; }
    public IReadOnlyList<VehiclePartSlot> RequiredSlots { get; }
}

public sealed record VehicleAssemblyResultant(
    string ChassisId, VehicleChassisKind ChassisKind, VehicleDomain Domain,
    IReadOnlyList<string> PartIds, int DryMass, int PayloadCapacity,
    int MaximumGrossMass, int Propulsion, IReadOnlyList<VehicleMobilityProfile> MobilityInterfaces);

/// <summary>Deterministic assembly validation and resultant calculation; not a Physics performance prediction.</summary>
public static class VehicleAssembly
{
    public static VehicleAssemblyResultant Assemble(VehicleChassisSpecification chassis,
        IEnumerable<VehiclePartDefinition> parts)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        ArgumentNullException.ThrowIfNull(parts);
        var selected = parts.OrderBy(p => p.Slot).ThenBy(p => p.Id, StringComparer.Ordinal).ToArray();
        if (selected.Select(p => p.Slot).Distinct().Count() != selected.Length)
            throw new InvalidOperationException("An assembly may contain only one part per chassis slot.");
        if (selected.Any(p => p.Domain != chassis.Domain))
            throw new InvalidOperationException($"Every part must support chassis domain {chassis.Domain}.");
        var missing = chassis.RequiredSlots.Except(selected.Select(p => p.Slot)).ToArray();
        if (missing.Length != 0)
            throw new InvalidOperationException($"Assembly is missing required slots: {string.Join(", ", missing)}.");
        var mass = checked(chassis.DryMass + selected.Sum(p => p.Mass));
        var payload = checked(chassis.BasePayloadCapacity + selected.Sum(p => p.PayloadCapacity));
        var propulsion = checked(selected.Sum(p => p.Propulsion));
        if (mass > chassis.MaximumGrossMass)
            throw new InvalidOperationException($"Assembly gross mass {mass} exceeds chassis limit {chassis.MaximumGrossMass}.");
        if (propulsion <= 0)
            throw new InvalidOperationException("An operational assembly requires a propulsion part with positive rating.");
        var mobility = selected.Where(p => p.MobilityKind is not null)
            .Select(p => new VehicleMobilityProfile(p.MobilityKind!.Value, p.MobilitySize!.Value))
            .Distinct().OrderBy(p => p.Kind).ThenBy(p => p.Size).ToArray();
        return new VehicleAssemblyResultant(chassis.Id, chassis.Kind, chassis.Domain,
            Array.AsReadOnly(selected.Select(p => p.Id).ToArray()), mass, payload,
            chassis.MaximumGrossMass, propulsion, Array.AsReadOnly(mobility));
    }
}

public enum VehicleTestDriveStatus { Passed, Failed }
public sealed record VehicleTestDriveCourse
{
    public VehicleTestDriveCourse(string id, VehicleDomain domain, int requiredCheckpoints,
        int minimumPropulsion, int maximumTestLoad)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A test-drive course ID is required.", nameof(id));
        if (requiredCheckpoints <= 0 || minimumPropulsion <= 0 || maximumTestLoad < 0)
            throw new ArgumentOutOfRangeException(nameof(requiredCheckpoints));
        Id = id; Domain = domain; RequiredCheckpoints = requiredCheckpoints;
        MinimumPropulsion = minimumPropulsion; MaximumTestLoad = maximumTestLoad;
    }
    public string Id { get; }
    public VehicleDomain Domain { get; }
    public int RequiredCheckpoints { get; }
    public int MinimumPropulsion { get; }
    public int MaximumTestLoad { get; }
}
public sealed record VehicleTestDriveRun(int CompletedCheckpoints, int ObservedLoad, bool CompletedSafely);
public sealed record VehicleTestDriveReceipt(string ChassisId, IReadOnlyList<string> PartIds,
    string CourseId, VehicleTestDriveStatus Status, int CompletedCheckpoints, int ObservedLoad);

/// <summary>Mandatory acceptance gate: a build is not cleared until a matching course run passes.</summary>
public static class VehicleTestDrive
{
    public static VehicleTestDriveReceipt Evaluate(VehicleAssemblyResultant assembly,
        VehicleTestDriveCourse course, VehicleTestDriveRun run)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(run);
        if (assembly.Domain != course.Domain)
            throw new InvalidOperationException($"Course domain {course.Domain} cannot test {assembly.Domain} assembly.");
        if (run.CompletedCheckpoints < 0 || run.ObservedLoad < 0)
            throw new ArgumentOutOfRangeException(nameof(run));
        var passed = run.CompletedSafely
            && run.CompletedCheckpoints >= course.RequiredCheckpoints
            && assembly.Propulsion >= course.MinimumPropulsion
            && run.ObservedLoad <= assembly.PayloadCapacity
            && checked(assembly.DryMass + run.ObservedLoad) <= assembly.MaximumGrossMass
            && run.ObservedLoad <= course.MaximumTestLoad;
        return new VehicleTestDriveReceipt(assembly.ChassisId, assembly.PartIds, course.Id,
            passed ? VehicleTestDriveStatus.Passed : VehicleTestDriveStatus.Failed,
            run.CompletedCheckpoints, run.ObservedLoad);
    }
}
