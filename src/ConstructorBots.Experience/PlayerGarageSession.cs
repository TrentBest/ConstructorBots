using ConstructorBots.Simulation;
using SimulationWorld = ConstructorBots.Simulation.Simulation;

namespace ConstructorBots.Experience;

public sealed record GaragePartOption(string Id, string Label, VehiclePartSlot Slot, string Specification);

public sealed record PlayerGarageSnapshot(
    string Status,
    string Message,
    bool HasBuild,
    string? VehicleId,
    string? ChassisId,
    IReadOnlyList<string> PartIds,
    int DryMass,
    int PayloadCapacity,
    int MaximumGrossMass,
    int Propulsion,
    string Mobility,
    string CurrentNode,
    int Energy,
    int CompletedCheckpoints,
    int RequiredCheckpoints,
    bool IsCommissioned,
    bool CanAdvanceProving,
    bool CanRecallToYard,
    bool IsRecalled);

/// <summary>
/// Browser-facing, ground-only player garage. It delegates assembly, traversal, receipt
/// issuance, commissioning, and operational movement to the Simulation domain.
/// </summary>
public sealed class PlayerGarageSession
{
    public const string CourseId = "fabrication-yard-ground-loop";
    private const int MinimumCoursePropulsion = 15;

    private static readonly VehicleChassisSpecification Chassis = new(
        "yard-utility-hauler", VehicleChassisKind.Hauler, VehicleDomain.Ground,
        dryMass: 40, basePayloadCapacity: 4, maximumGrossMass: 100,
        [VehiclePartSlot.Mobility, VehiclePartSlot.Powertrain, VehiclePartSlot.Control]);

    private static readonly IReadOnlyDictionary<string, VehiclePartDefinition> Parts =
        new Dictionary<string, VehiclePartDefinition>(StringComparer.Ordinal)
        {
            ["standard-wheels"] = new("standard-wheels", VehicleDomain.Ground, VehiclePartSlot.Mobility,
                8, mobilityKind: MobilityInterfaceKind.Wheels, mobilitySize: MobilityInterfaceSize.Small),
            ["heavy-wheels"] = new("heavy-wheels", VehicleDomain.Ground, VehiclePartSlot.Mobility,
                14, mobilityKind: MobilityInterfaceKind.Wheels, mobilitySize: MobilityInterfaceSize.Large),
            ["utility-motor"] = new("utility-motor", VehicleDomain.Ground, VehiclePartSlot.Powertrain,
                10, propulsion: 12),
            ["hauler-motor"] = new("hauler-motor", VehicleDomain.Ground, VehiclePartSlot.Powertrain,
                16, propulsion: 24),
            ["yard-controls"] = new("yard-controls", VehicleDomain.Ground, VehiclePartSlot.Control, 3)
        };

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

    private readonly SimulationWorld _simulation;
    private readonly bool _usesYardWorld;

    public PlayerGarageSession() : this(CreateProvingGround(), usesYardWorld: false) { }

    public PlayerGarageSession(FabricationYardSession yard)
        : this((yard ?? throw new ArgumentNullException(nameof(yard))).World, usesYardWorld: true) { }

    private PlayerGarageSession(SimulationWorld simulation, bool usesYardWorld)
    {
        _simulation = simulation;
        _usesYardWorld = usesYardWorld;
    }
    private Vehicle? _vehicle;
    private VehicleAssemblyResultant? _assembly;
    private VehicleTestDriveTraversal? _traversal;
    private string _status = "GARAGE READY";
    private string _message = "Select a mobility package and powertrain. The resultant is calculated by VehicleAssembly.";
    private bool _recalled;

    public PlayerGarageSnapshot Build(string mobilityPartId, string powertrainPartId)
    {
        if (_vehicle is not null)
            throw new InvalidOperationException("This volatile garage session already contains a built vehicle. Reset the session to build another.");

        if (!Parts.TryGetValue(mobilityPartId, out var mobility) || mobility.Slot != VehiclePartSlot.Mobility)
            throw new ArgumentException("Select a valid mobility package.", nameof(mobilityPartId));
        if (!Parts.TryGetValue(powertrainPartId, out var powertrain) || powertrain.Slot != VehiclePartSlot.Powertrain)
            throw new ArgumentException("Select a valid powertrain.", nameof(powertrainPartId));

        try
        {
            var controls = Parts["yard-controls"];
            var assembly = VehicleAssembly.Assemble(Chassis, [mobility, powertrain, controls]);
            if (assembly.Propulsion < MinimumCoursePropulsion)
                throw new InvalidOperationException(
                    $"Proving preflight rejected propulsion {assembly.Propulsion}; course minimum is {MinimumCoursePropulsion}. No vehicle was registered or enrolled.");

            var vehicle = new Vehicle(
                "player-yard-hauler", VehicleRole.Transfer, _usesYardWorld ? "yard" : "garage",
                batteryCapacity: 30, cargoCapacity: assembly.PayloadCapacity,
                tools: VehicleTool.CargoHandling);
            _simulation.RegisterPlayerBuiltVehicle(vehicle);
            var course = new VehicleTestDriveCourse(CourseId, VehicleDomain.Ground,
                requiredCheckpoints: 2, minimumPropulsion: MinimumCoursePropulsion, maximumTestLoad: 4);
            var traversal = new VehicleTestDriveTraversal(
                _simulation, vehicle.Id, assembly, course,
                _usesYardWorld ? ["yard-deposit", "deposit-site"] : ["garage-quarry", "quarry-mine"]);

            _assembly = assembly;
            _vehicle = vehicle;
            _traversal = traversal;
            _status = "READY TO PROVE";
            _message = "Build accepted. Advance one proving checkpoint at a time; operational dispatch stays locked until the exact traversal receipt is consumed.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            _status = "BUILD REJECTED";
            _message = exception.Message;
        }

        return Snapshot();
    }

    public PlayerGarageSnapshot AdvanceProving()
    {
        if (_traversal is null || _vehicle is null || _assembly is null)
            throw new InvalidOperationException("Build a valid vehicle before starting its proving run.");

        var advanced = _traversal.AdvanceNextCheckpoint();
        if (!advanced)
        {
            _status = "PROVING FAILED";
            _message = "The simulation rejected this checkpoint. No commissioning receipt was issued.";
            return Snapshot();
        }

        if (_traversal.Status == VehicleTestDriveSessionStatus.Completed)
        {
            var receipt = _traversal.IssueReceipt();
            _simulation.AddCommissionedVehicle(_vehicle, _assembly, receipt);
            _status = "COMMISSIONED";
            _message = "All ordered ground checkpoints passed. The exact vehicle/build receipt was consumed; operational movement is now unlocked.";
        }
        else
        {
            _status = $"PROVING {_traversal.CompletedCheckpoints}/{_traversal.RequiredCheckpoints}";
            _message = "Checkpoint accepted by the live C# Simulation. Continue to the proving-ground finish.";
        }

        return Snapshot();
    }

    public PlayerGarageSnapshot RecallToYard()
    {
        if (_vehicle is null || !_vehicle.IsCommissioned)
            throw new InvalidOperationException("Operational movement is locked until the vehicle is commissioned.");
        if (_recalled)
            throw new InvalidOperationException("The vehicle has already returned to the yard.");

        _simulation.Move(_vehicle.Id, _usesYardWorld
            ? ["deposit-site", "yard-deposit"]
            : ["quarry-mine", "garage-quarry"]);
        _recalled = true;
        _status = "OPERATIONAL / RECALLED";
        _message = "The commissioned vehicle completed an ordinary operational route back to the yard.";
        return Snapshot();
    }

    public PlayerGarageSnapshot Snapshot()
    {
        return new PlayerGarageSnapshot(
            _status, _message, _assembly is not null, _vehicle?.Id, _assembly?.ChassisId,
            _assembly?.PartIds ?? [], _assembly?.DryMass ?? 0, _assembly?.PayloadCapacity ?? 0,
            _assembly?.MaximumGrossMass ?? 0, _assembly?.Propulsion ?? 0,
            _assembly is null ? "—" : string.Join(", ", _assembly.MobilityInterfaces.Select(item => $"{item.Kind} / {item.Size}")),
            _vehicle?.NodeId ?? (_usesYardWorld ? "yard" : "garage"), _vehicle?.Energy ?? 30,
            _traversal?.CompletedCheckpoints ?? 0, 2,
            _vehicle?.IsCommissioned ?? false,
            _traversal is not null && _traversal.Status == VehicleTestDriveSessionStatus.Active,
            _vehicle?.IsCommissioned == true && !_recalled, _recalled);
    }

    private static SimulationWorld CreateProvingGround()
    {
        var simulation = new SimulationWorld();
        simulation.Tracks.AddNode(new TrackNode("garage", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("quarry", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("mine", 2, 0));
        simulation.Tracks.Add(new TrackSegment("garage-quarry", "garage", "quarry", 2));
        simulation.Tracks.Add(new TrackSegment("quarry-mine", "quarry", "mine", 3));
        return simulation;
    }
}
