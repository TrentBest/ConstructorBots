using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class VehicleAssemblyAssertions
{
    public static void Run()
    {
        var chassis = new VehicleChassisSpecification("kart-frame", VehicleChassisKind.Kart,
            VehicleDomain.Ground, 40, 10, 100,
            [VehiclePartSlot.Mobility, VehiclePartSlot.Powertrain, VehiclePartSlot.Control]);
        var wheels = new VehiclePartDefinition("large-wheel-set", VehicleDomain.Ground,
            VehiclePartSlot.Mobility, 12, mobilityKind: MobilityInterfaceKind.Wheels,
            mobilitySize: MobilityInterfaceSize.Large);
        var motor = new VehiclePartDefinition("electric-motor", VehicleDomain.Ground,
            VehiclePartSlot.Powertrain, 8, propulsion: 20);
        var controls = new VehiclePartDefinition("steering-controls", VehicleDomain.Ground,
            VehiclePartSlot.Control, 3);
        var assembly = VehicleAssembly.Assemble(chassis, [wheels, motor, controls]);
        if (assembly.DryMass != 63 || assembly.PayloadCapacity != 10 || assembly.Propulsion != 20
            || assembly.MobilityInterfaces.Single() != new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large))
            throw new InvalidOperationException("FAIL: assembly resultants must aggregate chassis and selected part contributions.");

        var course = new VehicleTestDriveCourse("kart-oval", VehicleDomain.Ground, 3, 15, 8);
        var passed = VehicleTestDrive.Evaluate(assembly, course, new VehicleTestDriveRun(3, 8, true));
        if (passed.Status != VehicleTestDriveStatus.Passed || passed.PartIds.Count != 3)
            throw new InvalidOperationException("FAIL: a completed, compatible test drive should produce a passing receipt bound to the exact build.");

        var overloaded = VehicleTestDrive.Evaluate(assembly, course, new VehicleTestDriveRun(3, 11, true));
        var incomplete = VehicleTestDrive.Evaluate(assembly, course, new VehicleTestDriveRun(2, 4, true));
        var unsafeRun = VehicleTestDrive.Evaluate(assembly, course, new VehicleTestDriveRun(3, 4, false));
        if (overloaded.Status != VehicleTestDriveStatus.Failed || incomplete.Status != VehicleTestDriveStatus.Failed
            || unsafeRun.Status != VehicleTestDriveStatus.Failed)
            throw new InvalidOperationException("FAIL: overload, incomplete course, and unsafe runs must fail the mandatory test-drive gate.");

        var oversizedPayloadPart = new VehiclePartDefinition("oversized-payload-rack", VehicleDomain.Ground,
            VehiclePartSlot.CargoSystem, 1, payloadCapacity: 50);
        var expandedChassis = new VehicleChassisSpecification("expanded-kart-frame", VehicleChassisKind.Kart,
            VehicleDomain.Ground, 40, 10, 100,
            [VehiclePartSlot.Mobility, VehiclePartSlot.Powertrain, VehiclePartSlot.Control, VehiclePartSlot.CargoSystem]);
        var expanded = VehicleAssembly.Assemble(expandedChassis, [wheels, motor, controls, oversizedPayloadPart]);
        var grossMassExceeded = VehicleTestDrive.Evaluate(expanded,
            new VehicleTestDriveCourse("heavy-load-course", VehicleDomain.Ground, 1, 1, 60),
            new VehicleTestDriveRun(1, 50, true));
        if (grossMassExceeded.Status != VehicleTestDriveStatus.Failed)
            throw new InvalidOperationException("FAIL: test drive must enforce chassis gross-mass ceiling as well as payload capacity.");

        Throws(() => VehicleAssembly.Assemble(chassis, [wheels, controls]), "missing required slots are rejected");
        Throws(() => VehicleAssembly.Assemble(chassis, [wheels, motor,
            new VehiclePartDefinition("duplicate-motor", VehicleDomain.Ground, VehiclePartSlot.Powertrain, 1, propulsion: 1), controls]),
            "duplicate slots are rejected");
        Throws(() => VehicleTestDrive.Evaluate(assembly,
            new VehicleTestDriveCourse("flight-check", VehicleDomain.Air, 1, 1, 0),
            new VehicleTestDriveRun(1, 0, true)), "a ground build cannot pass an air course");
    }

    private static void Throws(Action action, string message)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException($"FAIL: {message}");
    }
}
