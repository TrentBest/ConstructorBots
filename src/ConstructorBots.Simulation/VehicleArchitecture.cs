namespace ConstructorBots.Simulation;

/// <summary>How a chassis exchanges forces with its environment. A profile is a capability declaration, not a Physics solver.</summary>
public enum LocomotionMode
{
    Wheels, Treads, Bipedal, Tripedal, Quadrupedal, Hexapedal,
    Flight, Buoyancy, WaterPropulsion, RailBound
}

[Flags]
public enum TravelEnvironment
{
    None = 0, Road = 1, OffRoad = 2, Rail = 4, Air = 8, Water = 16
}

public enum VehicleMountKind { Locomotion, Powertrain, Transactor, Storage, Control, Utility, Combination }
public enum VehicleModuleKind { WheelSet, TrackSet, WalkingLegSet, FlightSystem, FloatSystem, RailBogies, Engine, Battery, Drill, Backhoe, TractorBlade, MechanicalHand, CargoManipulator, StorageBay, Controller, UtilityPack, CombinationCoupler }
public enum VehicleTransactorKind { Drill, Backhoe, TractorBlade, MechanicalHand, CargoManipulator, Harvester }
public enum AncientCombinationRole { Core, LeftArm, RightArm, LeftLeg, RightLeg }

public sealed record VehicleLocomotionProfile
{
    public VehicleLocomotionProfile(LocomotionMode mode, int contactOrSupportCount, TravelEnvironment environments)
    {
        if (contactOrSupportCount <= 0) throw new ArgumentOutOfRangeException(nameof(contactOrSupportCount));
        if (environments == TravelEnvironment.None) throw new ArgumentOutOfRangeException(nameof(environments));
        if (mode == LocomotionMode.RailBound && (environments & TravelEnvironment.Rail) == 0)
            throw new ArgumentException("Rail-bound locomotion must declare rail travel.", nameof(environments));
        if (mode == LocomotionMode.Flight && (environments & TravelEnvironment.Air) == 0)
            throw new ArgumentException("Flight locomotion must declare air travel.", nameof(environments));
        if (mode == LocomotionMode.Buoyancy && (environments & TravelEnvironment.Water) == 0)
            throw new ArgumentException("Buoyancy locomotion must declare water travel.", nameof(environments));
        Mode = mode; ContactOrSupportCount = contactOrSupportCount; Environments = environments;
    }
    public LocomotionMode Mode { get; }
    public int ContactOrSupportCount { get; }
    public TravelEnvironment Environments { get; }
}

public sealed record VehicleMountPoint
{
    public VehicleMountPoint(string id, VehicleMountKind kind, int maximumModuleMass,
        IEnumerable<VehicleModuleKind> acceptedModules, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A mount point ID is required.", nameof(id));
        if (maximumModuleMass <= 0) throw new ArgumentOutOfRangeException(nameof(maximumModuleMass));
        ArgumentNullException.ThrowIfNull(acceptedModules);
        var accepted = acceptedModules.Distinct().OrderBy(x => x).ToArray();
        if (accepted.Length == 0) throw new ArgumentException("A mount point must accept at least one module kind.", nameof(acceptedModules));
        Id = id; Kind = kind; MaximumModuleMass = maximumModuleMass;
        AcceptedModules = Array.AsReadOnly(accepted); Required = required;
    }
    public string Id { get; }
    public VehicleMountKind Kind { get; }
    public int MaximumModuleMass { get; }
    public IReadOnlyList<VehicleModuleKind> AcceptedModules { get; }
    public bool Required { get; }
}

public sealed record VehicleModuleDefinition
{
    public VehicleModuleDefinition(string id, VehicleModuleKind kind, VehicleMountKind mountKind,
        int mass, int payloadContribution = 0, int propulsionContribution = 0,
        VehicleTransactorKind? transactor = null, string? interfaceId = null,
        double bulkVolumeContributionCubicMetres = 0)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A module ID is required.", nameof(id));
        if (mass <= 0 || payloadContribution < 0 || propulsionContribution < 0
            || !double.IsFinite(bulkVolumeContributionCubicMetres) || bulkVolumeContributionCubicMetres < 0)
            throw new ArgumentOutOfRangeException(nameof(mass), "Mass and integer capacities must be non-negative/positive as applicable, and bulk volume must be finite and non-negative.");
        if ((kind is VehicleModuleKind.Drill or VehicleModuleKind.Backhoe or VehicleModuleKind.TractorBlade
            or VehicleModuleKind.MechanicalHand or VehicleModuleKind.CargoManipulator) != (transactor is not null))
            throw new ArgumentException("Work transactor modules must declare exactly one transactor capability.", nameof(transactor));
        if ((kind == VehicleModuleKind.CombinationCoupler) != !string.IsNullOrWhiteSpace(interfaceId))
            throw new ArgumentException("Combination couplers require a nonblank docking interface ID, and other modules cannot declare one.", nameof(interfaceId));
        if (kind == VehicleModuleKind.CombinationCoupler && mountKind != VehicleMountKind.Combination)
            throw new ArgumentException("Combination couplers must use a combination mount.", nameof(mountKind));
        Id = id; Kind = kind; MountKind = mountKind; Mass = mass;
        PayloadContribution = payloadContribution; PropulsionContribution = propulsionContribution;
        BulkVolumeContributionCubicMetres = bulkVolumeContributionCubicMetres;
        Transactor = transactor; InterfaceId = interfaceId;
    }
    public string Id { get; }
    public VehicleModuleKind Kind { get; }
    public VehicleMountKind MountKind { get; }
    public int Mass { get; }
    public int PayloadContribution { get; }
    public int PropulsionContribution { get; }
    /// <summary>Additional manufactured bulk volume capacity, expressed in cubic metres; independent of mass payload.</summary>
    public double BulkVolumeContributionCubicMetres { get; }
    public VehicleTransactorKind? Transactor { get; }
    public string? InterfaceId { get; }
}

public sealed record VehicleChassisArchitecture
{
    public VehicleChassisArchitecture(string id, int dryMass, int basePayloadCapacity,
        int maximumGrossMass, VehicleLocomotionProfile locomotion,
        IEnumerable<VehicleMountPoint> mountPoints, string? combinationStandard = null,
        AncientCombinationRole? combinationRole = null,
        double baseBulkVolumeCapacityCubicMetres = 0)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A chassis ID is required.", nameof(id));
        if (dryMass <= 0 || basePayloadCapacity < 0 || maximumGrossMass < dryMass + basePayloadCapacity
            || !double.IsFinite(baseBulkVolumeCapacityCubicMetres) || baseBulkVolumeCapacityCubicMetres < 0)
            throw new ArgumentOutOfRangeException(nameof(dryMass), "Chassis mass/payload envelope and finite non-negative bulk-volume capacity are required.");
        ArgumentNullException.ThrowIfNull(locomotion);
        ArgumentNullException.ThrowIfNull(mountPoints);
        var mounts = mountPoints.OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
        if (mounts.Length == 0 || mounts.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != mounts.Length)
            throw new ArgumentException("A chassis requires uniquely identified mount points.", nameof(mountPoints));
        if ((combinationStandard is null) != (combinationRole is null))
            throw new ArgumentException("Combination standard and role must be declared together.");
        if (combinationStandard is not null && string.IsNullOrWhiteSpace(combinationStandard))
            throw new ArgumentException("Combination standard cannot be blank.", nameof(combinationStandard));
        if (combinationRole is not null && !mounts.Any(x => x.Required && x.Kind == VehicleMountKind.Combination
            && x.AcceptedModules.Contains(VehicleModuleKind.CombinationCoupler)))
            throw new ArgumentException("A combination-role chassis requires a mandatory mount that accepts a combination coupler.", nameof(mountPoints));
        Id = id; DryMass = dryMass; BasePayloadCapacity = basePayloadCapacity;
        MaximumGrossMass = maximumGrossMass; Locomotion = locomotion;
        BaseBulkVolumeCapacityCubicMetres = baseBulkVolumeCapacityCubicMetres;
        MountPoints = Array.AsReadOnly(mounts); CombinationStandard = combinationStandard; CombinationRole = combinationRole;
    }
    public string Id { get; }
    public int DryMass { get; }
    public int BasePayloadCapacity { get; }
    public int MaximumGrossMass { get; }
    /// <summary>Chassis-provided bulk volume capacity in cubic metres, separate from mass payload.</summary>
    public double BaseBulkVolumeCapacityCubicMetres { get; }
    public VehicleLocomotionProfile Locomotion { get; }
    public IReadOnlyList<VehicleMountPoint> MountPoints { get; }
    public string? CombinationStandard { get; }
    public AncientCombinationRole? CombinationRole { get; }
}

public sealed record VehicleMountedModule(string MountPointId, VehicleModuleDefinition Module);
public sealed record VehicleArchitectureResultant(string ChassisId, VehicleLocomotionProfile Locomotion,
    IReadOnlyList<VehicleMountedModule> Modules, int DryMass, int PayloadCapacity,
    int MaximumGrossMass, int Propulsion, IReadOnlyList<VehicleTransactorKind> Transactors,
    string? CombinationStandard, AncientCombinationRole? CombinationRole, string? DockingInterfaceId,
    double BulkVolumeCapacityCubicMetres = 0);

/// <summary>Validates chassis-defined mounting mechanics and computes deterministic build accounting.</summary>
public static class VehicleArchitecture
{
    public static VehicleArchitectureResultant Assemble(VehicleChassisArchitecture chassis,
        IEnumerable<VehicleMountedModule> mountedModules)
    {
        ArgumentNullException.ThrowIfNull(chassis);
        ArgumentNullException.ThrowIfNull(mountedModules);
        var modules = mountedModules.OrderBy(x => x.MountPointId, StringComparer.Ordinal).ToArray();
        if (modules.Select(x => x.MountPointId).Distinct(StringComparer.Ordinal).Count() != modules.Length)
            throw new InvalidOperationException("A chassis mount point can hold only one module.");
        var mounts = chassis.MountPoints.ToDictionary(x => x.Id, StringComparer.Ordinal);
        foreach (var mounted in modules)
        {
            if (!mounts.TryGetValue(mounted.MountPointId, out var mount))
                throw new InvalidOperationException($"Unknown chassis mount point {mounted.MountPointId}.");
            if (mounted.Module.MountKind != mount.Kind || !mount.AcceptedModules.Contains(mounted.Module.Kind))
                throw new InvalidOperationException($"Module {mounted.Module.Id} is incompatible with mount {mount.Id}.");
            if (mounted.Module.Mass > mount.MaximumModuleMass)
                throw new InvalidOperationException($"Module {mounted.Module.Id} exceeds mount {mount.Id} mass limit.");
        }
        var missing = chassis.MountPoints.Where(x => x.Required)
            .Where(x => modules.All(m => m.MountPointId != x.Id)).Select(x => x.Id).ToArray();
        if (missing.Length != 0)
            throw new InvalidOperationException($"Required chassis mounts are empty: {string.Join(", ", missing)}.");
        var mass = checked(chassis.DryMass + modules.Sum(x => x.Module.Mass));
        if (mass > chassis.MaximumGrossMass)
            throw new InvalidOperationException($"Build mass {mass} exceeds chassis gross-mass limit {chassis.MaximumGrossMass}.");
        var payload = checked(chassis.BasePayloadCapacity + modules.Sum(x => x.Module.PayloadContribution));
        var propulsion = checked(modules.Sum(x => x.Module.PropulsionContribution));
        if (propulsion <= 0) throw new InvalidOperationException("A mobile build requires positive propulsion contribution.");
        var couplers = modules.Where(x => x.Module.Kind == VehicleModuleKind.CombinationCoupler).ToArray();
        if (chassis.CombinationRole is not null && couplers.Length != 1)
            throw new InvalidOperationException("A combination-role chassis requires exactly one mounted combination coupler.");
        if (chassis.CombinationRole is null && couplers.Length != 0)
            throw new InvalidOperationException("A non-relic chassis cannot mount an ancient combination coupler.");
        return new VehicleArchitectureResultant(chassis.Id, chassis.Locomotion,
            Array.AsReadOnly(modules), mass, payload, chassis.MaximumGrossMass, propulsion,
            Array.AsReadOnly(modules.Where(x => x.Module.Transactor is not null)
                .Select(x => x.Module.Transactor!.Value).Distinct().OrderBy(x => x).ToArray()),
            chassis.CombinationStandard, chassis.CombinationRole, couplers.SingleOrDefault()?.Module.InterfaceId,
            chassis.BaseBulkVolumeCapacityCubicMetres + modules.Sum(x => x.Module.BulkVolumeContributionCubicMetres));
    }
}

public sealed record AncientRelicParticipant
{
    public AncientRelicParticipant(Simulation simulation, string vehicleId, string playerId,
        bool isAiPlayer, VehicleArchitectureResultant commissionedBuild)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        if (string.IsNullOrWhiteSpace(vehicleId)) throw new ArgumentException("A registered vehicle identity is required.", nameof(vehicleId));
        if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("A pilot identity is required.", nameof(playerId));
        ArgumentNullException.ThrowIfNull(commissionedBuild);
        if (commissionedBuild.CombinationRole is null || string.IsNullOrWhiteSpace(commissionedBuild.CombinationStandard)
            || string.IsNullOrWhiteSpace(commissionedBuild.DockingInterfaceId))
            throw new ArgumentException("The selected build is not a fully mounted ancient relic chassis.", nameof(commissionedBuild));
        if (!simulation.IsArchitectureBuildCommissioned(vehicleId, commissionedBuild))
            throw new InvalidOperationException($"Vehicle {vehicleId} has not been commissioned against this exact ancient relic architecture build.");
        Simulation = simulation; VehicleId = vehicleId; PlayerId = playerId; IsAiPlayer = isAiPlayer;
        BuildFingerprint = VehicleArchitectureFingerprint.Compute(commissionedBuild);
        ChassisId = commissionedBuild.ChassisId;
        CombinationStandard = commissionedBuild.CombinationStandard;
        Role = commissionedBuild.CombinationRole.Value;
        DockingInterfaceId = commissionedBuild.DockingInterfaceId;
    }
    internal Simulation Simulation { get; }
    public string VehicleId { get; }
    public string PlayerId { get; }
    public bool IsAiPlayer { get; }
    public string BuildFingerprint { get; }
    public string ChassisId { get; }
    public string CombinationStandard { get; }
    public AncientCombinationRole Role { get; }
    public string DockingInterfaceId { get; }
}

public sealed record AncientWarformResultant(string CombinationStandard,
    IReadOnlyList<AncientRelicParticipant> Participants, int PlayerCount, int AiPlayerCount);

/// <summary>Validates five independently piloted relic chassis; it does not simulate combat or animation.</summary>
public static class AncientWarformAssembly
{
    private static readonly AncientCombinationRole[] RequiredRoles =
    [
        AncientCombinationRole.Core, AncientCombinationRole.LeftArm, AncientCombinationRole.RightArm,
        AncientCombinationRole.LeftLeg, AncientCombinationRole.RightLeg
    ];

    public static AncientWarformResultant Combine(IEnumerable<AncientRelicParticipant> participants)
    {
        ArgumentNullException.ThrowIfNull(participants);
        var members = participants.OrderBy(x => x.Role).ThenBy(x => x.PlayerId, StringComparer.Ordinal).ToArray();
        if (members.Length != 5) throw new InvalidOperationException("An ancient warform requires exactly five participating chassis and pilots.");
        if (members.Any(x => string.IsNullOrWhiteSpace(x.VehicleId) || string.IsNullOrWhiteSpace(x.BuildFingerprint)
            || string.IsNullOrWhiteSpace(x.PlayerId) || string.IsNullOrWhiteSpace(x.ChassisId)
            || string.IsNullOrWhiteSpace(x.CombinationStandard) || string.IsNullOrWhiteSpace(x.DockingInterfaceId)))
            throw new InvalidOperationException("Every relic participant must identify its commissioned vehicle, exact build, pilot, chassis, standard, and docking interface.");
        if (members.Select(x => x.VehicleId).Distinct(StringComparer.Ordinal).Count() != 5)
            throw new InvalidOperationException("Each relic station requires a distinct commissioned vehicle.");
        if (members.Skip(1).Any(x => !ReferenceEquals(x.Simulation, members[0].Simulation)))
            throw new InvalidOperationException("All five relic vehicles must be commissioned in the same Simulation world.");
        if (members.Select(x => x.PlayerId).Distinct(StringComparer.Ordinal).Count() != 5)
            throw new InvalidOperationException("Each relic chassis requires a distinct player identity; AI pilots count as players.");
        if (!members.Select(x => x.Role).OrderBy(x => x).SequenceEqual(RequiredRoles))
            throw new InvalidOperationException("The five unique relic roles must be present exactly once.");
        if (members.Select(x => x.CombinationStandard).Distinct(StringComparer.Ordinal).Count() != 1)
            throw new InvalidOperationException("All relic chassis must share one combination standard.");
        if (members.Select(x => x.DockingInterfaceId).Distinct(StringComparer.Ordinal).Count() != 1)
            throw new InvalidOperationException("All relic chassis must expose the same compatible docking interface.");
        var players = members.Count(x => !x.IsAiPlayer);
        return new AncientWarformResultant(members[0].CombinationStandard,
            Array.AsReadOnly(members), players, members.Length - players);
    }
}
