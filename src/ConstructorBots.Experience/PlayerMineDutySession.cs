using ConstructorBots.Simulation;
using SimulationWorld = ConstructorBots.Simulation.Simulation;

namespace ConstructorBots.Experience;

public sealed record PlayerMineDutySnapshot(
    string Status, string Message, bool HasBuild, string? VehicleId, string? ChassisId,
    IReadOnlyList<string> PartIds, int DryMass, int PayloadCapacity, int MaximumGrossMass,
    int Propulsion, string Mobility, string RuntimeTools, string CurrentNode, int Energy,
    int CompletedCheckpoints, int RequiredCheckpoints, bool IsCommissioned,
    bool CanAdvanceProving, bool CanAssignMineDuty, bool IsAssignedMineDuty,
    bool CanDeliverMineOre, bool CanRecallToYard, bool IsRecalled,
    int DeliveredOre, int MineStock, int YardRawOre, string DutyStatus);

/// <summary>
/// Browser adapter for a player-built production hauler. Domain rules remain in
/// VehicleArchitecture, Simulation commissioning, and MineRoadSystem.
/// </summary>
public sealed class PlayerMineDutySession
{
    public const string VehicleId = "player-mine-duty-hauler";
    public const string CourseId = "fabrication-yard-player-mine-duty";
    private const int MinimumCoursePropulsion = 15;

    private static readonly VehicleChassisArchitecture Chassis = new(
        "yard-architecture-hauler", 15, 4, 60,
        new VehicleLocomotionProfile(LocomotionMode.Wheels, 4, TravelEnvironment.Road),
        [
            new VehicleMountPoint("locomotion", VehicleMountKind.Locomotion, 20, [VehicleModuleKind.WheelSet]),
            new VehicleMountPoint("powertrain", VehicleMountKind.Powertrain, 20, [VehicleModuleKind.Engine]),
            new VehicleMountPoint("control", VehicleMountKind.Control, 5, [VehicleModuleKind.Controller]),
            new VehicleMountPoint("drill", VehicleMountKind.Transactor, 8, [VehicleModuleKind.Drill]),
            new VehicleMountPoint("cargo", VehicleMountKind.Transactor, 8, [VehicleModuleKind.CargoManipulator])
        ]);

    private readonly FabricationYardSession _yard;
    private readonly SimulationWorld _simulation;
    private Vehicle? _vehicle;
    private VehicleArchitectureResultant? _build;
    private VehicleArchitectureCommissioningTraversal? _traversal;
    private MobilityInterfaceSize _mobilitySize;
    private bool _mineDutyAssigned;
    private bool _recalled;
    private int _deliveredOre;
    private string _status = "GARAGE READY";
    private string _message = "Select wheel and powertrain modules. Drill and CargoManipulator are explicit mounted work modules.";

    public static IReadOnlyList<GaragePartOption> MobilityOptions { get; } =
    [
        new("standard-wheels", "Standard wheel set", VehiclePartSlot.Mobility, "Mass 8 · Small wheels"),
        new("heavy-wheels", "Heavy wheel set", VehiclePartSlot.Mobility, "Mass 14 · Large wheels")
    ];

    public static IReadOnlyList<GaragePartOption> PowertrainOptions { get; } =
    [
        new("utility-motor", "Utility motor", VehiclePartSlot.Powertrain, "Mass 10 · Propulsion 12 · Below proving minimum"),
        new("hauler-motor", "Hauler motor", VehiclePartSlot.Powertrain, "Mass 16 · Propulsion 24 · Proving capable")
    ];

    public PlayerMineDutySession(FabricationYardSession yard)
    {
        _yard = yard ?? throw new ArgumentNullException(nameof(yard));
        _simulation = yard.World;
    }

    public PlayerMineDutySnapshot Build(string mobilityPartId, string powertrainPartId)
    {
        if (_vehicle is not null)
            throw new InvalidOperationException("This volatile garage session already contains a player-built vehicle.");
        if (mobilityPartId is not ("standard-wheels" or "heavy-wheels"))
            return Reject("Select a valid wheel module.");
        if (powertrainPartId is not ("utility-motor" or "hauler-motor"))
            return Reject("Select a valid powertrain module.");

        var mobilitySize = mobilityPartId == "standard-wheels" ? MobilityInterfaceSize.Small : MobilityInterfaceSize.Large;
        var wheelMass = mobilityPartId == "standard-wheels" ? 8 : 14;
        var engineMass = powertrainPartId == "utility-motor" ? 10 : 16;
        var propulsion = powertrainPartId == "utility-motor" ? 12 : 24;
        var modules = new[]
        {
            new VehicleMountedModule("locomotion", new VehicleModuleDefinition(
                mobilityPartId, VehicleModuleKind.WheelSet, VehicleMountKind.Locomotion, wheelMass)),
            new VehicleMountedModule("powertrain", new VehicleModuleDefinition(
                powertrainPartId, VehicleModuleKind.Engine, VehicleMountKind.Powertrain, engineMass,
                propulsionContribution: propulsion)),
            new VehicleMountedModule("control", new VehicleModuleDefinition(
                "yard-controls", VehicleModuleKind.Controller, VehicleMountKind.Control, 3)),
            new VehicleMountedModule("drill", new VehicleModuleDefinition(
                "mining-drill", VehicleModuleKind.Drill, VehicleMountKind.Transactor, 5,
                transactor: VehicleTransactorKind.Drill)),
            new VehicleMountedModule("cargo", new VehicleModuleDefinition(
                "cargo-manipulator", VehicleModuleKind.CargoManipulator, VehicleMountKind.Transactor, 5,
                transactor: VehicleTransactorKind.CargoManipulator))
        };

        VehicleArchitectureResultant build;
        try
        {
            build = VehicleArchitecture.Assemble(Chassis, modules);
            if (build.Propulsion < MinimumCoursePropulsion)
                return Reject($"Proving preflight rejected propulsion {build.Propulsion}; course minimum is {MinimumCoursePropulsion}. No vehicle was registered or enrolled.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return Reject(exception.Message);
        }

        var tools = DeriveTools(build);
        if ((tools & (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            != (VehicleTool.MiningDrill | VehicleTool.CargoHandling))
            return Reject("The selected architecture does not expose both production mine-duty transactors.");

        var vehicle = new Vehicle(VehicleId, VehicleRole.Transfer, "yard",
            batteryCapacity: 30, cargoCapacity: build.PayloadCapacity, tools: tools);
        _simulation.RegisterPlayerBuiltVehicle(vehicle);
        var course = new VehicleTestDriveCourse(CourseId, VehicleDomain.Ground,
            requiredCheckpoints: 2, minimumPropulsion: MinimumCoursePropulsion, maximumTestLoad: 4);
        _traversal = new VehicleArchitectureCommissioningTraversal(
            _simulation, vehicle.Id, build, course, ["yard-deposit", "deposit-site"]);
        _vehicle = vehicle;
        _build = build;
        _mobilitySize = mobilitySize;
        _status = "READY TO PROVE";
        _message = "Architecture assembled. Runtime tools are derived from mounted transactors. Prove this exact vehicle at the Yard mine endpoint.";
        return Snapshot();
    }

    public PlayerMineDutySnapshot AdvanceProving()
    {
        if (_traversal is null || _vehicle is null || _build is null)
            throw new InvalidOperationException("Build a valid architecture before starting its proving traversal.");
        if (!_traversal.AdvanceNextCheckpoint())
        {
            _status = "PROVING FAILED";
            _message = "The Simulation rejected this checkpoint. No architecture commissioning receipt was issued.";
            return Snapshot();
        }
        if (_traversal.Status == VehicleTestDriveSessionStatus.Completed)
        {
            var receipt = _traversal.IssueReceipt();
            _simulation.CommissionExistingArchitectureVehicle(_vehicle.Id, _build, receipt);
            _status = "COMMISSIONED";
            _message = "The exact architecture-bound receipt was consumed. The same player vehicle is staged at the Yard mine endpoint.";
        }
        else
        {
            _status = $"PROVING {_traversal.CompletedCheckpoints}/{_traversal.RequiredCheckpoints}";
            _message = "Checkpoint accepted by the live Yard Simulation. Continue to the mine endpoint.";
        }
        return Snapshot();
    }

    public PlayerMineDutySnapshot AssignMineDuty()
    {
        if (_vehicle is null || _build is null || !_simulation.IsArchitectureBuildCommissioned(VehicleId, _build))
            throw new InvalidOperationException("The exact player architecture must be commissioned before production assignment.");
        if (_mineDutyAssigned)
            throw new InvalidOperationException("This player vehicle is already assigned to mine duty.");
        var profile = new RoadVehicleProfile(_build.DryMass, 2,
            new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, _mobilitySize));
        _yard.AssignPlayerMineHauler(VehicleId, _build, profile);
        _mineDutyAssigned = true;
        _status = "MINE DUTY / ASSIGNED";
        _message = "The Yard released its idle scenario hauler and assigned this commissioned player architecture through production MineRoadSystem admission.";
        return Snapshot();
    }

    public PlayerMineDutySnapshot DeliverMineOre()
    {
        if (!_mineDutyAssigned)
            throw new InvalidOperationException("Assign the commissioned player hauler to the production mine lane first.");
        var result = _yard.DeliverPlayerMineOre(VehicleId);
        _deliveredOre = checked(_deliveredOre + result.Delivered);
        _status = "MINE DUTY / DELIVERY COMPLETE";
        _message = $"Production trip delivered {result.Delivered} RawOre and returned the player hauler to the mine endpoint.";
        return Snapshot();
    }

    public PlayerMineDutySnapshot RecallToYard()
    {
        if (_vehicle is null || !_vehicle.IsCommissioned)
            throw new InvalidOperationException("Operational movement is locked until the architecture receipt is consumed.");
        if (_recalled)
            throw new InvalidOperationException("The player hauler has already returned to the Yard.");
        if (_mineDutyAssigned)
        {
            _yard.ReleasePlayerMineHauler(VehicleId);
            _mineDutyAssigned = false;
        }
        _simulation.Move(VehicleId, ["deposit-site", "yard-deposit"]);
        _recalled = true;
        _status = "OPERATIONAL / RECALLED";
        _message = "The commissioned player-built hauler completed production duty and returned to the Yard on the live track network.";
        return Snapshot();
    }

    public PlayerMineDutySnapshot Snapshot()
    {
        var yard = _yard.Snapshot();
        return new PlayerMineDutySnapshot(
            _status, _message, _build is not null, _vehicle?.Id, _build?.ChassisId,
            _build?.Modules.Select(item => item.Module.Id).ToArray() ?? [],
            _build?.DryMass ?? 0, _build?.PayloadCapacity ?? 0, _build?.MaximumGrossMass ?? 0,
            _build?.Propulsion ?? 0,
            _build is null ? "—" : $"{_build.Locomotion.Mode} / {_mobilitySize}",
            _build is null ? "—" : DeriveTools(_build).ToString(),
            _vehicle?.NodeId ?? "yard", _vehicle?.Energy ?? 30,
            _traversal?.CompletedCheckpoints ?? 0, _traversal?.RequiredCheckpoints ?? 2,
            _vehicle?.IsCommissioned ?? false,
            _traversal?.Status == VehicleTestDriveSessionStatus.Active,
            _vehicle?.IsCommissioned == true && !_mineDutyAssigned && !_recalled && _yard.CanAssignPlayerMineHauler,
            _mineDutyAssigned,
            _mineDutyAssigned && _yard.CanDeliverPlayerMineOre,
            _vehicle?.IsCommissioned == true && !_recalled && (!_mineDutyAssigned || _yard.CanReleasePlayerMineHauler),
            _recalled, _deliveredOre, yard.MineStock, yard.YardRawOre,
            _mineDutyAssigned ? "PLAYER VEHICLE / PRODUCTION LANE" :
                _yard.PlayerMineHaulerId is not null ? "PLAYER VEHICLE / ASSIGNED" :
                yard.LaneIsOperational ? "SCENARIO HAULER / READY FOR HANDOFF" : "PAVED LANE + SCENARIO STAFFING REQUIRED");
    }

    private PlayerMineDutySnapshot Reject(string message)
    {
        _status = "BUILD REJECTED";
        _message = message;
        return Snapshot();
    }

    private static VehicleTool DeriveTools(VehicleArchitectureResultant build)
    {
        var tools = VehicleTool.None;
        foreach (var transactor in build.Transactors)
            tools |= transactor switch
            {
                VehicleTransactorKind.Drill => VehicleTool.MiningDrill,
                VehicleTransactorKind.CargoManipulator => VehicleTool.CargoHandling,
                _ => VehicleTool.None
            };
        return tools;
    }
}