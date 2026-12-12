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

        var airframe = new VehicleChassisSpecification("trainer-airframe", VehicleChassisKind.FixedWingAirframe,
            VehicleDomain.Air, 500, 100, 900, [VehiclePartSlot.Structure, VehiclePartSlot.Powertrain, VehiclePartSlot.Control]);
        var aircraft = VehicleAssembly.Assemble(airframe,
        [
            new VehiclePartDefinition("wing-set", VehicleDomain.Air, VehiclePartSlot.Structure, 100),
            new VehiclePartDefinition("turboprop", VehicleDomain.Air, VehiclePartSlot.Powertrain, 120, propulsion: 80),
            new VehiclePartDefinition("flight-controls", VehicleDomain.Air, VehiclePartSlot.Control, 20)
        ]);
        var flightTest = VehicleTestDrive.Evaluate(aircraft,
            new VehicleTestDriveCourse("flight-circuit", VehicleDomain.Air, 4, 60, 50),
            new VehicleTestDriveRun(4, 40, true));
        if (flightTest.Status != VehicleTestDriveStatus.Passed)
            throw new InvalidOperationException("FAIL: aircraft builds must use the same mandatory domain-matched test-drive acceptance protocol.");

        var hull = new VehicleChassisSpecification("workboat-hull", VehicleChassisKind.WorkboatHull,
            VehicleDomain.Water, 300, 200, 700, [VehiclePartSlot.Structure, VehiclePartSlot.Powertrain, VehiclePartSlot.Control]);
        var boat = VehicleAssembly.Assemble(hull,
        [
            new VehiclePartDefinition("reinforced-hull", VehicleDomain.Water, VehiclePartSlot.Structure, 80),
            new VehiclePartDefinition("marine-diesel", VehicleDomain.Water, VehiclePartSlot.Powertrain, 70, propulsion: 45),
            new VehiclePartDefinition("helm-and-rudder", VehicleDomain.Water, VehiclePartSlot.Control, 15)
        ]);
        var seaTrial = VehicleTestDrive.Evaluate(boat,
            new VehicleTestDriveCourse("harbor-trial", VehicleDomain.Water, 3, 30, 100),
            new VehicleTestDriveRun(3, 90, true));
        if (seaTrial.Status != VehicleTestDriveStatus.Passed)
            throw new InvalidOperationException("FAIL: boat builds must use the same mandatory domain-matched test-drive acceptance protocol.");
    }

    private static void Throws(Action action, string message)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException($"FAIL: {message}");
    }
}
