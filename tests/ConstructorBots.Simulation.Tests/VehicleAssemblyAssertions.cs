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

        var payloadLimitedAssembly = VehicleAssembly.Assemble(
            new VehicleChassisSpecification("payload-limited-kart", VehicleChassisKind.Kart,
                VehicleDomain.Ground, 40, 5, 100,
                [VehiclePartSlot.Mobility, VehiclePartSlot.Powertrain, VehiclePartSlot.Control, VehiclePartSlot.CargoSystem]),
            [wheels, motor, controls,
                new VehiclePartDefinition("small-payload-rack", VehicleDomain.Ground, VehiclePartSlot.CargoSystem, 1)]);
        var grossLimitedAssembly = VehicleAssembly.Assemble(
            new VehicleChassisSpecification("gross-limited-kart", VehicleChassisKind.Kart,
                VehicleDomain.Ground, 40, 5, 69,
                [VehiclePartSlot.Mobility, VehiclePartSlot.Powertrain, VehiclePartSlot.Control, VehiclePartSlot.CargoSystem]),
            [wheels, motor, controls,
                new VehiclePartDefinition("expanded-payload-rack", VehicleDomain.Ground,
                    VehiclePartSlot.CargoSystem, 1, payloadCapacity: 5)]);
        VerifyAssemblyIndependentEnvelopeFailure(payloadLimitedAssembly, "payload capacity");
        VerifyAssemblyIndependentEnvelopeFailure(grossLimitedAssembly, "gross-mass ceiling");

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

        var session = new VehicleTestDriveSession(assembly, course);
        Throws(() => session.IssueReceipt(), "an incomplete stateful session cannot issue a commissioning receipt");
        Throws(() => session.RecordCheckpoint(1, 2, true), "checkpoints must be recorded in deterministic course order");
        Check(session.RecordCheckpoint(0, 4, true) && session.Status == VehicleTestDriveSessionStatus.Active,
            "a valid checkpoint advances the active session without prematurely completing it");
        Check(session.RecordCheckpoint(1, 5, true) && session.Status == VehicleTestDriveSessionStatus.Active,
            "intermediate checkpoints retain the active session");
        Check(session.RecordCheckpoint(2, 8, true) && session.Status == VehicleTestDriveSessionStatus.Completed,
            "the final safe checkpoint completes the stateful session");
        var commissioningReceipt = session.IssueReceipt();
        Check(commissioningReceipt.BuildFingerprint == VehicleBuildFingerprint.Compute(assembly)
            && commissioningReceipt.CompletedCheckpoints == course.RequiredCheckpoints
            && commissioningReceipt.MaximumObservedLoad == 8,
            "the immutable commissioning receipt binds the exact resultant and observed course evidence");
        Throws(() => session.IssueReceipt(), "a test-drive session cannot issue a second receipt");

        var changedPart = new VehiclePartDefinition("reinforced-wheel-set", VehicleDomain.Ground,
            VehiclePartSlot.Mobility, 13, mobilityKind: MobilityInterfaceKind.Wheels,
            mobilitySize: MobilityInterfaceSize.Large);
        var changedAssembly = VehicleAssembly.Assemble(chassis, [changedPart, motor, controls]);
        Check(VehicleBuildFingerprint.Compute(changedAssembly) != commissioningReceipt.BuildFingerprint,
            "changing a selected part changes the build fingerprint and invalidates prior evidence");

        var failedSession = new VehicleTestDriveSession(assembly, course);
        Check(!failedSession.RecordCheckpoint(0, 4, false)
            && failedSession.Status == VehicleTestDriveSessionStatus.Failed,
            "unsafe checkpoint evidence fails the session immediately");
        Throws(() => failedSession.RecordCheckpoint(1, 4, true),
            "a failed session cannot be advanced or rehabilitated");

        var restoredCommissionedVehicle = Vehicle.RestoreState(new VehicleState(
            SchemaVersion: 1,
            Id: "forged-restored-scenario-kart",
            Role: VehicleRole.General,
            Tools: VehicleTool.None,
            NodeId: "restored-scenario-yard",
            BatteryCapacity: 10,
            Energy: 10,
            CargoCapacity: 5,
            Cargo: new InventoryState(1, 5, Array.Empty<InventoryLineState>()),
            IsCommissioned: true));
        var restoredScenarioWorld = new Simulation();
        restoredScenarioWorld.Tracks.AddNode(new TrackNode("restored-scenario-yard", 0, 0));
        var restoredScenarioEventsBefore = restoredScenarioWorld.Events.Count;
        Throws(() => restoredScenarioWorld.AddVehicle(restoredCommissionedVehicle),
            "a component-restored commissioning flag cannot bypass the receipt-backed lifecycle through scenario registration");
        Check(!restoredScenarioWorld.Vehicles.ContainsKey(restoredCommissionedVehicle.Id)
            && restoredScenarioWorld.Events.Count == restoredScenarioEventsBefore,
            "rejected restored commissioning state leaves scenario registration and event history unchanged");

        var provingGround = new Simulation();
        provingGround.Tracks.AddNode(new TrackNode("course-start", 0, 0));
        provingGround.Tracks.AddNode(new TrackNode("course-east", 1, 0));
        provingGround.Tracks.AddNode(new TrackNode("course-north", 1, 1));
        provingGround.Tracks.AddNode(new TrackNode("course-finish", 2, 1));
        provingGround.Tracks.Add(new TrackSegment("course-leg-1", "course-start", "course-east", 1));
        provingGround.Tracks.Add(new TrackSegment("course-leg-2", "course-east", "course-north", 1));
        provingGround.Tracks.Add(new TrackSegment("course-leg-3", "course-north", "course-finish", 1));
        var provingVehicle = new Vehicle("proving-kart", VehicleRole.General, "course-start", 10, 10);
        provingGround.AddVehicle(provingVehicle);
        var fabricatedReceipt = commissioningReceipt.BindToVehicle(provingVehicle.Id).BindToSimulation(provingGround);
        Throws(() => provingGround.CommissionExistingVehicle(provingVehicle.Id, assembly, fabricatedReceipt),
            "a caller-created session receipt cannot commission a vehicle without traversal-issued receipt registration");
        Check(!provingVehicle.IsCommissioned,
            "rejected caller-created receipt leaves the enrolled vehicle uncommissioned");

        Throws(() => new VehicleTestDriveTraversal(provingGround, provingVehicle.Id, assembly,
            new VehicleTestDriveCourse("underpowered-kart-course", VehicleDomain.Ground, 3, 21, 15),
            ["course-leg-1", "course-leg-2", "course-leg-3"]),
            "an underpowered assembly is rejected before the vehicle is enrolled");
        Check(!provingGround.RequiresCommissioning(provingVehicle.Id),
            "rejecting an underpowered assembly leaves the vehicle eligible for a valid proving setup");

        var traversal = new VehicleTestDriveTraversal(provingGround, provingVehicle.Id, assembly, course,
            ["course-leg-1", "course-leg-2", "course-leg-3"]);
        Throws(() => new VehicleTestDriveTraversal(provingGround, provingVehicle.Id, changedAssembly, course,
            ["course-leg-1", "course-leg-2", "course-leg-3"]),
            "an enrolled assembly vehicle cannot substitute a different build fingerprint");
        Check(traversal.AdvanceNextCheckpoint() && traversal.AdvanceNextCheckpoint()
            && traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Completed
            && provingVehicle.NodeId == "course-finish",
            "a proving-course session advances only by traversing each ordered open track segment");
        var traversalReceipt = traversal.IssueReceipt();
        Check(traversalReceipt.BuildFingerprint == VehicleBuildFingerprint.Compute(assembly)
            && traversalReceipt.CompletedCheckpoints == 3
            && traversalReceipt.VehicleId == provingVehicle.Id,
            "a simulation-traversed course issues a receipt bound to the exact assembly and vehicle");
        provingVehicle.Cargo.Add(ResourceKind.RawOre, 1);
        var eventsBeforeLiveLoadRejection = provingGround.Events.Count;
        Throws(() => provingGround.CommissionExistingVehicle(provingVehicle.Id, assembly, traversalReceipt),
            "assembly commissioning rejects cargo added after the successful proving traversal");
        Check(!provingVehicle.IsCommissioned && provingGround.Events.Count == eventsBeforeLiveLoadRejection,
            "rejected assembly live-load commissioning leaves the vehicle and event history unchanged");
        provingVehicle.Cargo.Remove(ResourceKind.RawOre, 1);
        provingGround.AddCommissionedVehicle(provingVehicle, assembly, traversalReceipt);
        Check(provingVehicle.IsCommissioned
            && provingGround.Events.Any(item => item.StartsWith("vehicle.commissioned:proving-kart:", StringComparison.Ordinal)),
            "the exact vehicle that traversed the course enters commissioned state in place");
        Throws(() => provingGround.CommissionExistingVehicle(provingVehicle.Id, assembly, traversalReceipt),
            "a consumed vehicle-bound receipt cannot be replayed");

        var staleAssemblyGround = new Simulation();
        staleAssemblyGround.Tracks.AddNode(new TrackNode("assembly-stale-start", 0, 0));
        staleAssemblyGround.Tracks.AddNode(new TrackNode("assembly-stale-middle", 1, 0));
        staleAssemblyGround.Tracks.AddNode(new TrackNode("assembly-stale-finish", 2, 0));
        staleAssemblyGround.Tracks.Add(new TrackSegment("assembly-stale-leg-1",
            "assembly-stale-start", "assembly-stale-middle", 1));
        staleAssemblyGround.Tracks.Add(new TrackSegment("assembly-stale-leg-2",
            "assembly-stale-middle", "assembly-stale-finish", 1));
        var staleAssemblyVehicle = new Vehicle("assembly-stale-kart", VehicleRole.General,
            "assembly-stale-start", 10, 10);
        staleAssemblyGround.AddVehicle(staleAssemblyVehicle);
        var staleAssemblyTraversal = new VehicleTestDriveTraversal(staleAssemblyGround,
            staleAssemblyVehicle.Id, assembly,
            new VehicleTestDriveCourse("assembly-stale-course", VehicleDomain.Ground, 2, 1, 0),
            ["assembly-stale-leg-1", "assembly-stale-leg-2"]);
        Check(staleAssemblyTraversal.AdvanceNextCheckpoint()
            && staleAssemblyTraversal.AdvanceNextCheckpoint(),
            "assembly proving traversal completes its exact two-leg Ground route");
        var staleAssemblyReceipt = staleAssemblyTraversal.IssueReceipt();
        Check(staleAssemblyReceipt.RouteEvidence is not null
            && staleAssemblyReceipt.RouteEvidence.OrderedSegmentIds.SequenceEqual(
                ["assembly-stale-leg-1", "assembly-stale-leg-2"])
            && staleAssemblyReceipt.RouteEvidence.ExpectedNodeIds.SequenceEqual(
                ["assembly-stale-start", "assembly-stale-middle", "assembly-stale-finish"]),
            "assembly receipt binds exact ordered Ground segments and node sequence");
        staleAssemblyGround.Tracks.AddNode(new TrackNode("assembly-stale-branch", 1, 1));
        staleAssemblyGround.Tracks.Add(new TrackSegment("assembly-stale-branch-leg",
            "assembly-stale-middle", "assembly-stale-branch", 1));
        var staleAssemblyEvents = staleAssemblyGround.Events.Count;
        Throws(() => staleAssemblyGround.CommissionExistingVehicle(staleAssemblyVehicle.Id,
            assembly, staleAssemblyReceipt),
            "assembly receipt consumption rejects Ground topology that became ineligible after traversal");
        Check(staleAssemblyVehicle.NodeId == "assembly-stale-finish"
            && !staleAssemblyVehicle.IsCommissioned
            && staleAssemblyGround.Events.Count == staleAssemblyEvents
            && staleAssemblyReceipt.RouteEvidence?.IsCurrentFor(staleAssemblyGround, staleAssemblyVehicle) == false,
            "stale assembly route rejection preserves terminal position, commissioned state, build fingerprint, and events");

        var foreignProvingGround = new Simulation();
        foreignProvingGround.Tracks.AddNode(new TrackNode("course-start", 0, 0));
        foreignProvingGround.Tracks.AddNode(new TrackNode("course-east", 1, 0));
        foreignProvingGround.Tracks.AddNode(new TrackNode("course-north", 1, 1));
        foreignProvingGround.Tracks.AddNode(new TrackNode("course-finish", 2, 1));
        foreignProvingGround.Tracks.Add(new TrackSegment("course-leg-1", "course-start", "course-east", 1));
        foreignProvingGround.Tracks.Add(new TrackSegment("course-leg-2", "course-east", "course-north", 1));
        foreignProvingGround.Tracks.Add(new TrackSegment("course-leg-3", "course-north", "course-finish", 1));
        var foreignProvingVehicle = new Vehicle("proving-kart", VehicleRole.General, "course-finish", 10, 10);
        foreignProvingGround.AddVehicle(foreignProvingVehicle);
        Throws(() => foreignProvingGround.CommissionExistingVehicle(foreignProvingVehicle.Id, assembly, traversalReceipt),
            "a route-backed commissioning receipt cannot be replayed into an identically named vehicle in another world");
        Check(!foreignProvingVehicle.IsCommissioned,
            "cross-world receipt rejection leaves the foreign vehicle uncommissioned");

        var callerAssertedGround = new Simulation();
        callerAssertedGround.Tracks.AddNode(new TrackNode("caller-asserted-yard", 0, 0));
        var callerAssertedBuildReceipt = commissioningReceipt.BindToVehicle("caller-asserted-kart");
        Throws(() => callerAssertedGround.AddCommissionedVehicle(
            new Vehicle("caller-asserted-kart", VehicleRole.General, "caller-asserted-yard", 20, 5),
            assembly, callerAssertedBuildReceipt),
            "a caller-recorded checkpoint summary cannot substitute for a simulation-traversed commissioning receipt");
        Check(!callerAssertedGround.Vehicles.ContainsKey("caller-asserted-kart"),
            "rejected caller-asserted commissioning evidence does not register a vehicle");

        Throws(() => new Simulation().AddCommissionedVehicle(
            new Vehicle("stale-kart", VehicleRole.General, "commissioning-yard", 20, 5),
            changedAssembly, traversalReceipt),
            "a vehicle-bound receipt cannot commission a different assembly or vehicle");

        var blockedGround = new Simulation();
        blockedGround.Tracks.AddNode(new TrackNode("blocked-start", 0, 0));
        blockedGround.Tracks.AddNode(new TrackNode("blocked-finish", 1, 0));
        blockedGround.Tracks.Add(new TrackSegment("unfinished-bridge", "blocked-start", "blocked-finish", 1,
            requiresBridge: true, bridgeWorkRequired: 2));
        var blockedVehicle = new Vehicle("blocked-kart", VehicleRole.General, "blocked-start", 10, 10);
        blockedGround.AddVehicle(blockedVehicle);
        var blockedTraversal = new VehicleTestDriveTraversal(blockedGround, blockedVehicle.Id, assembly,
            new VehicleTestDriveCourse("bridge-course", VehicleDomain.Ground, 1, 15, 8),
            ["unfinished-bridge"]);
        Check(!blockedTraversal.AdvanceNextCheckpoint()
            && blockedTraversal.Status == VehicleTestDriveSessionStatus.Failed
            && blockedVehicle.NodeId == "blocked-start",
            "a proving-course traversal fails closed when its next segment is not operational");

        var liveLoadGround = new Simulation();
        liveLoadGround.Tracks.AddNode(new TrackNode("live-load-start", 0, 0));
        liveLoadGround.Tracks.AddNode(new TrackNode("live-load-middle", 1, 0));
        liveLoadGround.Tracks.AddNode(new TrackNode("live-load-finish", 2, 0));
        liveLoadGround.Tracks.Add(new TrackSegment("live-load-leg-1", "live-load-start", "live-load-middle", 1));
        liveLoadGround.Tracks.Add(new TrackSegment("live-load-leg-2", "live-load-middle", "live-load-finish", 1));
        var liveLoadVehicle = new Vehicle("live-load-kart", VehicleRole.General, "live-load-start", 10, 10);
        liveLoadVehicle.Cargo.Add(ResourceKind.RawOre, 4);
        liveLoadGround.AddVehicle(liveLoadVehicle);
        var liveLoadCourse = new VehicleTestDriveCourse("live-load-course", VehicleDomain.Ground, 2, 15, 8);
        var liveLoadTraversal = new VehicleTestDriveTraversal(liveLoadGround, liveLoadVehicle.Id, assembly,
            liveLoadCourse, ["live-load-leg-1", "live-load-leg-2"]);
        Check(liveLoadTraversal.AdvanceNextCheckpoint()
            && liveLoadTraversal.Status == VehicleTestDriveSessionStatus.Active,
            "assembly proving records the vehicle's initial live cargo at the first checkpoint");
        var energyBeforeViolation = liveLoadVehicle.Energy;
        var eventsBeforeViolation = liveLoadGround.Events.Count;
        liveLoadVehicle.Cargo.Add(ResourceKind.RawOre, 5);
        Check(!liveLoadTraversal.AdvanceNextCheckpoint()
            && liveLoadTraversal.Status == VehicleTestDriveSessionStatus.Failed
            && liveLoadTraversal.CompletedCheckpoints == 2
            && liveLoadVehicle.CargoCount == 9
            && liveLoadVehicle.NodeId == "live-load-finish"
            && liveLoadVehicle.Energy == energyBeforeViolation - 1
            && liveLoadGround.Events.Count == eventsBeforeViolation + 1,
            "assembly proving observes cargo added between checkpoints and fails the course load envelope");
        Throws(() => liveLoadTraversal.IssueReceipt(),
            "an assembly traversal that exceeds the live course load cannot issue a receipt");
        Throws(() => liveLoadGround.Move(liveLoadVehicle.Id, ["live-load-leg-2"]),
            "a failed assembly proving traversal cannot promote the vehicle into operational movement");
        Throws(() => liveLoadTraversal.AdvanceNextCheckpoint(),
            "a failed assembly traversal cannot be retried in place");

        // Recovery is explicit: the failed traversal remains terminal, but a fresh traversal
        // may enroll the same unchanged build after the load is brought back inside its envelope.
        liveLoadVehicle.Cargo.Remove(ResourceKind.RawOre, 5);
        liveLoadGround.Tracks.AddNode(new TrackNode("live-load-recovery", 3, 0));
        liveLoadGround.Tracks.Add(new TrackSegment("live-load-recovery-leg",
            "live-load-finish", "live-load-recovery", 1));
        var recoveredAssemblyTraversal = new VehicleTestDriveTraversal(liveLoadGround,
            liveLoadVehicle.Id, assembly,
            new VehicleTestDriveCourse("live-load-recovery-course", VehicleDomain.Ground, 1, 15, 8),
            ["live-load-recovery-leg"]);
        Check(recoveredAssemblyTraversal.AdvanceNextCheckpoint()
            && recoveredAssemblyTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            "a fresh assembly traversal can recover the same build after the failed session is terminal");
        var recoveredAssemblyReceipt = recoveredAssemblyTraversal.IssueReceipt();
        liveLoadGround.CommissionExistingVehicle(liveLoadVehicle.Id, assembly, recoveredAssemblyReceipt);
        Check(liveLoadVehicle.IsCommissioned,
            "only the fresh passing assembly traversal can commission the recovered vehicle");

        var liveLoadPassGround = new Simulation();
        liveLoadPassGround.Tracks.AddNode(new TrackNode("live-pass-start", 0, 0));
        liveLoadPassGround.Tracks.AddNode(new TrackNode("live-pass-middle", 1, 0));
        liveLoadPassGround.Tracks.AddNode(new TrackNode("live-pass-finish", 2, 0));
        liveLoadPassGround.Tracks.Add(new TrackSegment("live-pass-leg-1", "live-pass-start", "live-pass-middle", 1));
        liveLoadPassGround.Tracks.Add(new TrackSegment("live-pass-leg-2", "live-pass-middle", "live-pass-finish", 1));
        var liveLoadPassVehicle = new Vehicle("live-pass-kart", VehicleRole.General, "live-pass-start", 10, 10);
        liveLoadPassVehicle.Cargo.Add(ResourceKind.RawOre, 4);
        liveLoadPassGround.AddVehicle(liveLoadPassVehicle);
        var liveLoadPassTraversal = new VehicleTestDriveTraversal(liveLoadPassGround,
            liveLoadPassVehicle.Id, assembly, new VehicleTestDriveCourse(
                "live-pass-course", VehicleDomain.Ground, 2, 15, 8),
            ["live-pass-leg-1", "live-pass-leg-2"]);
        Check(liveLoadPassTraversal.AdvanceNextCheckpoint(),
            "assembly proving accepts an in-envelope initial live load");
        liveLoadPassVehicle.Cargo.Add(ResourceKind.RawOre, 3);
        Check(liveLoadPassTraversal.AdvanceNextCheckpoint()
            && liveLoadPassTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            "assembly proving accepts a changed live load that remains inside the course envelope");
        var liveLoadPassReceipt = liveLoadPassTraversal.IssueReceipt();
        Check(liveLoadPassReceipt.MaximumObservedLoad == 7
            && liveLoadPassReceipt.BuildFingerprint == VehicleBuildFingerprint.Compute(assembly),
            "assembly receipt records the maximum live load observed across checkpoints and the exact build");
        liveLoadPassGround.CommissionExistingVehicle(liveLoadPassVehicle.Id, assembly, liveLoadPassReceipt);
        liveLoadPassGround.Move(liveLoadPassVehicle.Id, ["live-pass-leg-2"]);
        Check(liveLoadPassVehicle.NodeId == "live-pass-middle",
            "a passing live-load assembly receipt admits the exact build to operational movement");

        var invalidCourseGround = new Simulation();
        invalidCourseGround.Tracks.AddNode(new TrackNode("invalid-course-start", 0, 0));
        invalidCourseGround.Tracks.AddNode(new TrackNode("invalid-course-finish", 1, 0));
        invalidCourseGround.Tracks.Add(new TrackSegment("invalid-course-leg", "invalid-course-start", "invalid-course-finish", 1));
        var invalidCourseVehicle = new Vehicle("invalid-course-kart", VehicleRole.General, "invalid-course-start", 10, 10);
        invalidCourseGround.AddVehicle(invalidCourseVehicle);
        Throws(() => new VehicleTestDriveTraversal(invalidCourseGround, invalidCourseVehicle.Id, assembly,
            new VehicleTestDriveCourse("wrong-domain-course", VehicleDomain.Air, 1, 1, 0),
            ["invalid-course-leg"]),
            "a domain-mismatched course is rejected before changing vehicle lifecycle state");
        invalidCourseGround.Move(invalidCourseVehicle.Id, ["invalid-course-leg"]);
        Check(invalidCourseVehicle.NodeId == "invalid-course-finish",
            "rejecting an invalid proving setup must not strand a scenario vehicle in commissioning-required state");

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

        VerifyAssemblyDomainLiveLoadFailure(aircraft, VehicleDomain.Air);
        VerifyAssemblyDomainLiveLoadFailure(boat, VehicleDomain.Water);
        VerifyAssemblyDomainInterruptedRecovery(aircraft, VehicleDomain.Air);
        VerifyAssemblyDomainInterruptedRecovery(boat, VehicleDomain.Water);
        VerifyAssemblyDomainSetupRejection(aircraft, VehicleDomain.Air);
        VerifyAssemblyDomainSetupRejection(boat, VehicleDomain.Water);
        VerifyAssemblyGroundInterruptedRecovery(assembly);

        var groundTraversalAircraft = VehicleAssembly.Assemble(
            new VehicleChassisSpecification("fixed-wing-airframe", VehicleChassisKind.FixedWingAirframe,
                VehicleDomain.Air, 180, 80, 320,
                [VehiclePartSlot.Structure, VehiclePartSlot.Powertrain, VehiclePartSlot.Control]),
            [
                new VehiclePartDefinition("airframe", VehicleDomain.Air, VehiclePartSlot.Structure, 40),
                new VehiclePartDefinition("propeller-engine", VehicleDomain.Air, VehiclePartSlot.Powertrain, 35, propulsion: 40),
                new VehiclePartDefinition("flight-controls", VehicleDomain.Air, VehiclePartSlot.Control, 10)
            ]);
        AssertGroundTraversalRejectsDomain(groundTraversalAircraft, VehicleDomain.Air, "aircraft");
        AssertGroundTraversalRejectsDomain(boat, VehicleDomain.Water, "workboat");

        static void AssertGroundTraversalRejectsDomain(
            VehicleAssemblyResultant build, VehicleDomain domain, string label)
        {
            var simulation = new Simulation();
            simulation.Tracks.AddNode(new TrackNode($"{label}-start", 0, 0));
            simulation.Tracks.AddNode(new TrackNode($"{label}-finish", 1, 0));
            simulation.Tracks.Add(new TrackSegment($"{label}-ground-track", $"{label}-start", $"{label}-finish", 1));
            var vehicle = new Vehicle($"{label}-vehicle", VehicleRole.General, $"{label}-start", 10, 10);
            simulation.AddVehicle(vehicle);
            Throws(() => new VehicleTestDriveTraversal(simulation, vehicle.Id, build,
                new VehicleTestDriveCourse($"{label}-course", domain, 1, 1, 0),
                [$"{label}-ground-track"]),
                $"ground-track traversal must reject {label} until its domain-specific movement simulation exists");
            simulation.Move(vehicle.Id, [$"{label}-ground-track"]);
            Check(vehicle.NodeId == $"{label}-finish",
                $"rejecting {label} ground-track proving must leave its scenario vehicle lifecycle untouched");
        }
    }

    private static void VerifyAssemblyDomainLiveLoadFailure(
        VehicleAssemblyResultant assembly, VehicleDomain domain)
    {
        var simulation = new Simulation();
        var prefix = $"assembly-{domain.ToString().ToLowerInvariant()}-failure";
        var start = $"{prefix}-start";
        var middle = $"{prefix}-middle";
        var finish = $"{prefix}-finish";
        var recovery = $"{prefix}-recovery";
        var firstLeg = $"{prefix}-leg-1";
        var secondLeg = $"{prefix}-leg-2";
        var recoveryLeg = $"{prefix}-recovery-leg";
        var returnLeg = $"{prefix}-return";

        if (domain == VehicleDomain.Air)
        {
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(start, 0, 0, 20));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(middle, 4, 0, 22));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(finish, 8, 0, 25));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(recovery, 12, 0, 24));
            simulation.AirRoutes.Add(new AirCorridor(firstLeg, start, middle, 5, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(secondLeg, middle, finish, 5, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(recoveryLeg, finish, recovery, 5, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(returnLeg, recovery, start, 5, 15, 30));
        }
        else if (domain == VehicleDomain.Water)
        {
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(start, 0, 0, 9));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(middle, 4, 0, 8));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(finish, 8, 0, 7));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(recovery, 12, 0, 8));
            simulation.WaterRoutes.Add(new WaterwaySegment(firstLeg, start, middle, 4, 6));
            simulation.WaterRoutes.Add(new WaterwaySegment(secondLeg, middle, finish, 4, 6));
            simulation.WaterRoutes.Add(new WaterwaySegment(recoveryLeg, finish, recovery, 4, 6));
            simulation.WaterRoutes.Add(new WaterwaySegment(returnLeg, recovery, start, 4, 6));
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(domain), domain, "This assertion covers only Air and Water.");
        }

        var vehicle = new Vehicle($"{prefix}-vehicle", VehicleRole.General, start, 40, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        if (domain == VehicleDomain.Air) simulation.AddAirVehicle(vehicle);
        else simulation.AddWaterVehicle(vehicle);

        var traversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-course", domain, 2, assembly.Propulsion, 5),
            [firstLeg, secondLeg]);
        Check(traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Active,
            $"{domain} assembly accepts its initial in-envelope live load");
        var energyBeforeViolation = vehicle.Energy;
        var eventsBeforeViolation = simulation.Events.Count;
        vehicle.Cargo.Add(ResourceKind.RawOre, 4);
        var failedLegEnergyCost = domain == VehicleDomain.Air ? 5 : 4;
        var advanced = traversal.AdvanceNextCheckpoint();
        Check(!advanced
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 2
            && vehicle.CargoCount == 6
            && vehicle.NodeId == finish
            && vehicle.Energy == energyBeforeViolation - failedLegEnergyCost
            && simulation.Events.Count == eventsBeforeViolation + 1,
            $"{domain} assembly live-load failure accounting: advanced={advanced}, status={traversal.Status}, checkpoints={traversal.CompletedCheckpoints}, cargo={vehicle.CargoCount}, node={vehicle.NodeId}, energy={vehicle.Energy}/{energyBeforeViolation - failedLegEnergyCost}, events={simulation.Events.Count}/{eventsBeforeViolation + 1}");
        Throws(() => traversal.IssueReceipt(),
            $"failed {domain} assembly proving cannot issue a receipt");
        Throws(() =>
        {
            if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [recoveryLeg]);
            else simulation.MoveWater(vehicle.Id, [recoveryLeg]);
        }, $"failed {domain} assembly proving cannot authorize operational movement");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            $"failed {domain} assembly proving remains terminal");
        var failedFingerprint = VehicleBuildFingerprint.Compute(assembly);
        var failedCourseId = $"{prefix}-course";
        var forgedReceiptId = VehicleCommissioningReceipt.ComputeId(
            failedFingerprint, failedCourseId, 2, 6, vehicle.Id);
        var forgedReceipt = new VehicleCommissioningReceipt(forgedReceiptId,
            failedFingerprint, assembly.ChassisId, assembly.Domain, assembly.PartIds,
            failedCourseId, 2, 6, vehicle.Id, simulation);
        var eventsAfterFailure = simulation.Events.Count;
        Throws(() => simulation.CommissionExistingVehicle(vehicle.Id, assembly, forgedReceipt),
            $"failed {domain} assembly receipt registry rejects matching-looking unissued evidence");
        Check(!vehicle.IsCommissioned && simulation.Events.Count == eventsAfterFailure,
            $"rejected forged {domain} assembly evidence preserves commissioning and event state");
        var substitutedBuild = assembly with { Propulsion = assembly.Propulsion + 1 };
        Throws(() => new VehicleTestDriveTraversal(simulation, vehicle.Id, substitutedBuild,
            new VehicleTestDriveCourse($"{prefix}-substitution-course", domain, 1,
                substitutedBuild.Propulsion, 100), [recoveryLeg]),
            $"failed {domain} assembly enrollment remains bound to its original build fingerprint");

        vehicle.Cargo.Remove(ResourceKind.RawOre, 4);
        var recoveredTraversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-recovery-course", domain, 1, assembly.Propulsion, 5),
            [recoveryLeg]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"a fresh {domain} assembly traversal can pass after the load is restored");
        var receipt = recoveredTraversal.IssueReceipt();
        Check(receipt.RouteEvidence is not null
            && receipt.RouteEvidence.Domain == domain
            && receipt.RouteEvidence.StartNodeId == finish
            && receipt.RouteEvidence.EndNodeId == recovery
            && receipt.RouteEvidence.OrderedSegmentIds.SequenceEqual([recoveryLeg])
            && receipt.RouteEvidence.ExpectedNodeIds.SequenceEqual([finish, recovery]),
            $"{domain} assembly receipt binds its exact ordered directed route and endpoints");
        simulation.CommissionExistingVehicle(vehicle.Id, assembly, receipt);
        Check(vehicle.IsCommissioned,
            $"only fresh passing {domain} evidence commissions the exact assembly build");
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(vehicle.NodeId == start,
            $"the recovered {domain} vehicle can move operationally only after consuming its fresh receipt");
    }

    private static void VerifyAssemblyDomainInterruptedRecovery(
        VehicleAssemblyResultant assembly, VehicleDomain domain)
    {
        var simulation = new Simulation();
        var prefix = $"assembly-{domain.ToString().ToLowerInvariant()}-interrupted";
        var start = $"{prefix}-start";
        var middle = $"{prefix}-middle";
        var finish = $"{prefix}-finish";
        var recovery = $"{prefix}-recovery";
        var firstLeg = $"{prefix}-leg-1";
        var failingLeg = $"{prefix}-leg-2";
        var recoveryLeg = $"{prefix}-recovery-leg";
        var returnLeg = $"{prefix}-return";

        if (domain == VehicleDomain.Air)
        {
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(start, 0, 0, 20));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(middle, 4, 0, 22));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(finish, 8, 0, 25));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(recovery, 6, 2, 23));
            simulation.AirRoutes.Add(new AirCorridor(firstLeg, start, middle, 2, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(failingLeg, middle, finish, 5, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(recoveryLeg, middle, recovery, 1, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(returnLeg, recovery, start, 1, 15, 30));
        }
        else if (domain == VehicleDomain.Water)
        {
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(start, 0, 0, 9));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(middle, 4, 0, 8));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(finish, 8, 0, 7));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(recovery, 6, 2, 8));
            simulation.WaterRoutes.Add(new WaterwaySegment(firstLeg, start, middle, 2, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(failingLeg, middle, finish, 5, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(recoveryLeg, middle, recovery, 1, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(returnLeg, recovery, start, 1, 4));
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(domain), domain, "This assertion covers only Air and Water.");
        }

        var vehicle = new Vehicle($"{prefix}-vehicle", VehicleRole.General, start, 3, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        if (domain == VehicleDomain.Air) simulation.AddAirVehicle(vehicle);
        else simulation.AddWaterVehicle(vehicle);

        var traversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-course", domain, 2, assembly.Propulsion, 100),
            [firstLeg, failingLeg]);
        Check(traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Active
            && vehicle.NodeId == middle
            && vehicle.Energy == 1,
            $"{domain} assembly proving completes the first checkpoint and spends its declared energy");
        var eventsBeforeFailure = simulation.Events.Count;
        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 2
            && vehicle.NodeId == middle
            && vehicle.Energy == 1
            && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeFailure,
            $"{domain} assembly proving fails atomically when the next route leg exceeds remaining energy");
        Throws(() => traversal.IssueReceipt(),
            $"interrupted {domain} assembly proving cannot issue a receipt");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            $"interrupted {domain} assembly traversal cannot be retried in place");
        var substitutedBuild = assembly with { Propulsion = assembly.Propulsion + 1 };
        Throws(() => new VehicleTestDriveTraversal(simulation, vehicle.Id, substitutedBuild,
            new VehicleTestDriveCourse($"{prefix}-substitution-course", domain, 1,
                substitutedBuild.Propulsion, 100), [recoveryLeg]),
            $"interrupted {domain} assembly enrollment remains bound to its original build fingerprint");
        Throws(() =>
        {
            if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [recoveryLeg]);
            else simulation.MoveWater(vehicle.Id, [recoveryLeg]);
        }, $"interrupted {domain} assembly proving cannot authorize operational movement");

        vehicle.Recharge();
        var recoveredTraversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-recovery-course", domain, 1, assembly.Propulsion, 100),
            [recoveryLeg]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"fresh {domain} assembly proving can recover after energy is restored and a new route is supplied");
        var receipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingVehicle(vehicle.Id, assembly, receipt);
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(vehicle.IsCommissioned && vehicle.NodeId == start,
            $"fresh {domain} assembly evidence is consumed before recovered operational movement");
    }

    private static void VerifyAssemblyDomainSetupRejection(
        VehicleAssemblyResultant assembly, VehicleDomain domain)
    {
        var simulation = new Simulation();
        var prefix = $"assembly-{domain.ToString().ToLowerInvariant()}-setup";
        var start = $"{prefix}-start";
        var middle = $"{prefix}-middle";
        var finish = $"{prefix}-finish";
        var validLeg = $"{prefix}-valid-leg";
        var discontinuousFirst = $"{prefix}-discontinuous-first";
        var discontinuousSecond = $"{prefix}-discontinuous-second";
        var returnLeg = $"{prefix}-return";

        if (domain == VehicleDomain.Air)
        {
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(start, 0, 0, 20));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(middle, 4, 0, 22));
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(finish, 8, 0, 25));
            simulation.AirRoutes.Add(new AirCorridor(validLeg, start, finish, 1, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(discontinuousFirst, start, middle, 1, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(discontinuousSecond, finish, middle, 1, 15, 30));
            simulation.AirRoutes.Add(new AirCorridor(returnLeg, finish, start, 1, 15, 30));
        }
        else if (domain == VehicleDomain.Water)
        {
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(start, 0, 0, 9));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(middle, 4, 0, 8));
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(finish, 8, 0, 7));
            simulation.WaterRoutes.Add(new WaterwaySegment(validLeg, start, finish, 1, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(discontinuousFirst, start, middle, 1, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(discontinuousSecond, finish, middle, 1, 4));
            simulation.WaterRoutes.Add(new WaterwaySegment(returnLeg, finish, start, 1, 4));
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(domain), domain, "This assertion covers only Air and Water.");
        }

        var vehicle = new Vehicle($"{prefix}-vehicle", VehicleRole.General, start, 10, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        if (domain == VehicleDomain.Air) simulation.AddAirVehicle(vehicle);
        else simulation.AddWaterVehicle(vehicle);
        var eventsBeforeSetup = simulation.Events.Count;

        Throws(() => new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-underpowered", domain, 1,
                assembly.Propulsion + 1, 100), [validLeg]),
            $"{domain} assembly rejects an underpowered proving course before build enrollment");
        Check(vehicle.NodeId == start && vehicle.Energy == 10 && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeSetup && !vehicle.IsCommissioned,
            $"{domain} assembly underpowered preflight preserves vehicle and event state");

        Throws(() => new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse($"{prefix}-discontinuous", domain, 2,
                assembly.Propulsion, 100), [discontinuousFirst, discontinuousSecond]),
            $"{domain} assembly rejects a discontinuous route before build enrollment");
        Check(vehicle.NodeId == start && vehicle.Energy == 10 && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeSetup && !vehicle.IsCommissioned,
            $"{domain} assembly route preflight preserves vehicle and event state");

        var alternateBuild = assembly with { Propulsion = assembly.Propulsion + 1 };
        var validTraversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, alternateBuild,
            new VehicleTestDriveCourse($"{prefix}-valid-course", domain, 1,
                alternateBuild.Propulsion, 100), [validLeg]);
        Check(validTraversal.AdvanceNextCheckpoint()
            && validTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"a different {domain} assembly build can enroll after rejected setup, proving no stale enrollment was created");
        var receipt = validTraversal.IssueReceipt();
        Throws(() => validTraversal.IssueReceipt(),
            $"a completed {domain} assembly traversal cannot register a second receipt");
        simulation.CommissionExistingVehicle(vehicle.Id, alternateBuild, receipt);
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(vehicle.IsCommissioned && vehicle.NodeId == start,
            $"only the valid {domain} assembly traversal authorizes operational movement");
    }

    private static void VerifyAssemblyGroundInterruptedRecovery(VehicleAssemblyResultant assembly)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("assembly-ground-interrupted-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("assembly-ground-interrupted-blocked", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("assembly-ground-interrupted-escape", 0, 1));
        simulation.Tracks.AddNode(new TrackNode("assembly-ground-interrupted-recovery", 2, 0));
        simulation.Tracks.Add(new TrackSegment("assembly-ground-interrupted-bridge",
            "assembly-ground-interrupted-start", "assembly-ground-interrupted-blocked", 1,
            requiresBridge: true, bridgeWorkRequired: 2));
        simulation.Tracks.Add(new TrackSegment("assembly-ground-interrupted-operational",
            "assembly-ground-interrupted-start", "assembly-ground-interrupted-escape", 1));
        simulation.Tracks.Add(new TrackSegment("assembly-ground-interrupted-recovery-leg",
            "assembly-ground-interrupted-start", "assembly-ground-interrupted-recovery", 1));
        simulation.Tracks.Add(new TrackSegment("assembly-ground-interrupted-return",
            "assembly-ground-interrupted-recovery", "assembly-ground-interrupted-start", 1));
        var vehicle = new Vehicle("assembly-ground-interrupted-vehicle", VehicleRole.General,
            "assembly-ground-interrupted-start", 20, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        simulation.AddVehicle(vehicle);
        var traversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse("assembly-ground-interrupted-course",
                VehicleDomain.Ground, 1, assembly.Propulsion, 100),
            ["assembly-ground-interrupted-bridge"]);
        var eventsBeforeFailure = simulation.Events.Count;
        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 1
            && vehicle.NodeId == "assembly-ground-interrupted-start"
            && vehicle.Energy == 20
            && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeFailure,
            "ground assembly proving fails atomically when its next bridge segment is not operational");
        Throws(() => traversal.IssueReceipt(),
            "interrupted ground assembly proving cannot issue a receipt");
        var failedCourseId = "assembly-ground-interrupted-course";
        var failedFingerprint = VehicleBuildFingerprint.Compute(assembly);
        var forgedReceiptId = VehicleCommissioningReceipt.ComputeId(
            failedFingerprint, failedCourseId, 1, 2, vehicle.Id);
        var forgedReceipt = new VehicleCommissioningReceipt(forgedReceiptId,
            failedFingerprint, assembly.ChassisId, assembly.Domain, assembly.PartIds,
            failedCourseId, 1, 2, vehicle.Id, simulation);
        Throws(() => simulation.CommissionExistingVehicle(vehicle.Id, assembly, forgedReceipt),
            "the assembly receipt registry rejects a matching-looking receipt not issued by a completed traversal");
        Check(!vehicle.IsCommissioned && simulation.Events.Count == eventsBeforeFailure,
            "rejected forged assembly evidence leaves commissioning and event state unchanged");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            "interrupted ground assembly traversal cannot be retried in place");
        Throws(() => simulation.Move(vehicle.Id, ["assembly-ground-interrupted-operational"]),
            "interrupted ground assembly proving cannot authorize an alternate operational route");

        var recoveredTraversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, assembly,
            new VehicleTestDriveCourse("assembly-ground-interrupted-recovery-course",
                VehicleDomain.Ground, 1, assembly.Propulsion, 100),
            ["assembly-ground-interrupted-recovery-leg"]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            "fresh ground assembly proving can recover after a blocked route is replaced");
        var receipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingVehicle(vehicle.Id, assembly, receipt);
        simulation.Move(vehicle.Id, ["assembly-ground-interrupted-return"]);
        Check(vehicle.IsCommissioned && vehicle.NodeId == "assembly-ground-interrupted-start",
            "fresh ground assembly evidence is consumed before recovered operational movement");
    }

    private static void VerifyAssemblyIndependentEnvelopeFailure(
        VehicleAssemblyResultant limitedAssembly, string limitName)
    {
        var simulation = new Simulation();
        var prefix = $"assembly-{limitName.Replace(' ', '-')}";
        simulation.Tracks.AddNode(new TrackNode($"{prefix}-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode($"{prefix}-finish", 1, 0));
        simulation.Tracks.AddNode(new TrackNode($"{prefix}-return", 2, 0));
        simulation.Tracks.Add(new TrackSegment($"{prefix}-proving-leg",
            $"{prefix}-start", $"{prefix}-finish", 1));
        simulation.Tracks.Add(new TrackSegment($"{prefix}-operational-leg",
            $"{prefix}-finish", $"{prefix}-return", 1));
        var vehicle = new Vehicle($"{prefix}-vehicle", VehicleRole.General,
            $"{prefix}-start", 40, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 6);
        simulation.AddVehicle(vehicle);
        var traversal = new VehicleTestDriveTraversal(simulation, vehicle.Id, limitedAssembly,
            new VehicleTestDriveCourse($"{prefix}-course", VehicleDomain.Ground,
                1, limitedAssembly.Propulsion, 100), [$"{prefix}-proving-leg"]);

        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 1
            && vehicle.NodeId == $"{prefix}-finish",
            $"assembly proving independently rejects a live load beyond its {limitName}");
        Throws(() => traversal.IssueReceipt(),
            $"assembly {limitName} failure cannot issue a commissioning receipt");
        Throws(() => simulation.Move(vehicle.Id, [$"{prefix}-operational-leg"]),
            $"assembly {limitName} failure cannot authorize operational movement");
        Check(!vehicle.IsCommissioned,
            $"assembly {limitName} failure leaves the vehicle uncommissioned");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws(Action action, string message)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException($"FAIL: {message}");
    }
}
