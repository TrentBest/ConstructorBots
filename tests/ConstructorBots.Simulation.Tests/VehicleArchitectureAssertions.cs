using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class VehicleArchitectureAssertions
{
    public static void Run()
    {
        var chassis = new VehicleChassisArchitecture("pipedal-constructor-frame", 100, 80, 420,
            new VehicleLocomotionProfile(LocomotionMode.Bipedal, 2, TravelEnvironment.Road | TravelEnvironment.OffRoad),
        [
            new VehicleMountPoint("drive", VehicleMountKind.Locomotion, 100, [VehicleModuleKind.WalkingLegSet]),
            new VehicleMountPoint("power", VehicleMountKind.Powertrain, 100, [VehicleModuleKind.Engine, VehicleModuleKind.Battery]),
            new VehicleMountPoint("tool", VehicleMountKind.Transactor, 120,
                [VehicleModuleKind.Drill, VehicleModuleKind.Backhoe, VehicleModuleKind.TractorBlade, VehicleModuleKind.MechanicalHand]),
            new VehicleMountPoint("storage", VehicleMountKind.Storage, 100, [VehicleModuleKind.StorageBay]),
            new VehicleMountPoint("control", VehicleMountKind.Control, 50, [VehicleModuleKind.Controller]),
            new VehicleMountPoint("relic-dock", VehicleMountKind.Combination, 50, [VehicleModuleKind.CombinationCoupler], required: false)
        ]);
        var build = VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("drive", new VehicleModuleDefinition("two-leg-walker", VehicleModuleKind.WalkingLegSet, VehicleMountKind.Locomotion, 60)),
            new VehicleMountedModule("power", new VehicleModuleDefinition("compact-reactor", VehicleModuleKind.Engine, VehicleMountKind.Powertrain, 45, propulsionContribution: 50)),
            new VehicleMountedModule("tool", new VehicleModuleDefinition("rotary-drill", VehicleModuleKind.Drill, VehicleMountKind.Transactor, 70, transactor: VehicleTransactorKind.Drill)),
            new VehicleMountedModule("storage", new VehicleModuleDefinition("ore-bin", VehicleModuleKind.StorageBay, VehicleMountKind.Storage, 25,
                payloadContribution: 120, bulkVolumeContributionCubicMetres: 4.5)),
            new VehicleMountedModule("control", new VehicleModuleDefinition("pilot-core", VehicleModuleKind.Controller, VehicleMountKind.Control, 10))
        ]);
        Check(build.Locomotion.Mode == LocomotionMode.Bipedal
            && build.Locomotion.ContactOrSupportCount == 2
            && (build.Locomotion.Environments & TravelEnvironment.Road) != 0,
            "a chassis owns its bipedal locomotion and can declare road-compatible travel");
        Check(build.DryMass == 310 && build.PayloadCapacity == 200 && build.Propulsion == 50
            && build.BulkVolumeCapacityCubicMetres == 4.5
            && build.Transactors.SequenceEqual([VehicleTransactorKind.Drill]),
            "mounting a drill, storage, power, control, and locomotion computes independent mass, payload, and cubic-metre envelopes");
        Check(VehicleArchitectureFingerprint.Compute(build)
                != VehicleArchitectureFingerprint.Compute(build with { BulkVolumeCapacityCubicMetres = 5.0 }),
            "changing the manufactured bulk-volume envelope changes the commissioning build fingerprint");
        ThrowsArgument(() => new VehicleModuleDefinition("invalid-volume-bin", VehicleModuleKind.StorageBay,
            VehicleMountKind.Storage, 10, bulkVolumeContributionCubicMetres: double.NaN),
            "a manufactured storage module rejects non-finite bulk-volume capacity");

        var invalidArchitectureCourseGround = new Simulation();
        invalidArchitectureCourseGround.Tracks.AddNode(new TrackNode("architecture-course-start", 0, 0));
        invalidArchitectureCourseGround.Tracks.AddNode(new TrackNode("architecture-course-finish", 1, 0));
        invalidArchitectureCourseGround.Tracks.Add(new TrackSegment("architecture-course-leg",
            "architecture-course-start", "architecture-course-finish", 1));
        var invalidArchitectureCourseVehicle = new Vehicle("architecture-course-kart", VehicleRole.General,
            "architecture-course-start", 10, 10);
        invalidArchitectureCourseGround.AddVehicle(invalidArchitectureCourseVehicle);
        Throws(() => new VehicleArchitectureCommissioningTraversal(invalidArchitectureCourseGround,
            invalidArchitectureCourseVehicle.Id, build,
            new VehicleTestDriveCourse("architecture-wrong-domain", VehicleDomain.Air, 1, 1, 0),
            ["architecture-course-leg"]),
            "an architecture course with the wrong domain is rejected before lifecycle promotion");
        invalidArchitectureCourseGround.Move(invalidArchitectureCourseVehicle.Id, ["architecture-course-leg"]);
        Check(invalidArchitectureCourseVehicle.NodeId == "architecture-course-finish",
            "rejecting an architecture proving setup must not strand a scenario vehicle in commissioning-required state");

        var underpoweredArchitectureGround = new Simulation();
        underpoweredArchitectureGround.Tracks.AddNode(new TrackNode("underpowered-architecture-start", 0, 0));
        underpoweredArchitectureGround.Tracks.AddNode(new TrackNode("underpowered-architecture-finish", 1, 0));
        underpoweredArchitectureGround.Tracks.Add(new TrackSegment("underpowered-architecture-leg",
            "underpowered-architecture-start", "underpowered-architecture-finish", 1));
        var underpoweredArchitectureVehicle = new Vehicle("underpowered-architecture-vehicle", VehicleRole.General,
            "underpowered-architecture-start", 10, 10);
        underpoweredArchitectureGround.AddVehicle(underpoweredArchitectureVehicle);
        Throws(() => new VehicleArchitectureCommissioningTraversal(underpoweredArchitectureGround,
            underpoweredArchitectureVehicle.Id, build,
            new VehicleTestDriveCourse("underpowered-architecture-course", VehicleDomain.Ground, 1, 51, 1),
            ["underpowered-architecture-leg"]),
            "an underpowered architecture is rejected before the vehicle is enrolled");
        Check(!underpoweredArchitectureGround.RequiresCommissioning(underpoweredArchitectureVehicle.Id),
            "rejecting an underpowered architecture leaves the vehicle eligible for a valid proving setup");
        var architectureRetry = new VehicleArchitectureCommissioningTraversal(underpoweredArchitectureGround,
            underpoweredArchitectureVehicle.Id, build,
            new VehicleTestDriveCourse("architecture-retry-course", VehicleDomain.Ground, 1, 50, 1),
            ["underpowered-architecture-leg"]);
        Check(architectureRetry.AdvanceNextCheckpoint(),
            "the same architecture can retry after static incompatibility is rejected before enrollment");
        Throws(() => new VehicleArchitectureCommissioningTraversal(underpoweredArchitectureGround,
            underpoweredArchitectureVehicle.Id, build with { Propulsion = build.Propulsion + 1 },
            new VehicleTestDriveCourse("architecture-substitution-course", VehicleDomain.Ground, 1, 50, 1),
            ["underpowered-architecture-leg"]),
            "an enrolled architecture vehicle cannot substitute a different build fingerprint");

        VerifyArchitectureAirWaterCommissioning();
        VerifyArchitectureGroundInterruptedRecovery(build);
        VerifyArchitectureGroundStaleRouteRejection(build);
        VerifyArchitectureLiveLoadFailure(build);
        VerifyArchitectureLiveLoadSuccess(build);
        VerifyArchitectureBulkVolumeFailures(build);
        VerifyArchitectureIndependentEnvelopeFailures(build);

        var multiLeg = new VehicleLocomotionProfile(LocomotionMode.Quadrupedal, 4,
            TravelEnvironment.Road | TravelEnvironment.OffRoad);
        var flying = new VehicleLocomotionProfile(LocomotionMode.Flight, 2, TravelEnvironment.Air);
        var floating = new VehicleLocomotionProfile(LocomotionMode.Buoyancy, 1, TravelEnvironment.Water);
        var rail = new VehicleLocomotionProfile(LocomotionMode.RailBound, 4, TravelEnvironment.Rail);
        Check(multiLeg.ContactOrSupportCount == 4 && flying.Mode == LocomotionMode.Flight
            && floating.Mode == LocomotionMode.Buoyancy && rail.Environments == TravelEnvironment.Rail,
            "the locomotion vocabulary covers multi-legged, flying, floating, and rail-bound platforms");

        Throws(() => VehicleArchitecture.Assemble(chassis,
            [new VehicleMountedModule("drive", new VehicleModuleDefinition("wheels", VehicleModuleKind.WheelSet, VehicleMountKind.Locomotion, 20))]),
            "incomplete assemblies and modules that violate the chassis mount contract are rejected");
        Throws(() => VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("drive", new VehicleModuleDefinition("walker-a", VehicleModuleKind.WalkingLegSet, VehicleMountKind.Locomotion, 20)),
            new VehicleMountedModule("drive", new VehicleModuleDefinition("walker-b", VehicleModuleKind.WalkingLegSet, VehicleMountKind.Locomotion, 20))
        ]), "a chassis mount cannot accept duplicate modules");
        Throws(() => VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("drive", new VehicleModuleDefinition("walker", VehicleModuleKind.WalkingLegSet, VehicleMountKind.Locomotion, 20)),
            new VehicleMountedModule("power", new VehicleModuleDefinition("engine", VehicleModuleKind.Engine, VehicleMountKind.Powertrain, 20, propulsionContribution: 1)),
            new VehicleMountedModule("tool", new VehicleModuleDefinition("heavy-backhoe", VehicleModuleKind.Backhoe, VehicleMountKind.Transactor, 121, transactor: VehicleTransactorKind.Backhoe)),
            new VehicleMountedModule("storage", new VehicleModuleDefinition("bin", VehicleModuleKind.StorageBay, VehicleMountKind.Storage, 10, payloadContribution: 10)),
            new VehicleMountedModule("control", new VehicleModuleDefinition("controller", VehicleModuleKind.Controller, VehicleMountKind.Control, 5))
        ]), "mount point mass limits reject oversized attachments");

        var relicSimulation = new Simulation();
        var participants = new[]
        {
            Relic(relicSimulation, AncientCombinationRole.Core, "player-1", false),
            Relic(relicSimulation, AncientCombinationRole.LeftArm, "player-2", false),
            Relic(relicSimulation, AncientCombinationRole.RightArm, "ai-1", true),
            Relic(relicSimulation, AncientCombinationRole.LeftLeg, "ai-2", true),
            Relic(relicSimulation, AncientCombinationRole.RightLeg, "ai-3", true)
        };
        var warform = AncientWarformAssembly.Combine(participants);
        Check(warform.Participants.Count == 5 && warform.PlayerCount == 2 && warform.AiPlayerCount == 3
            && warform.Participants.Select(x => x.VehicleId).Distinct(StringComparer.Ordinal).Count() == 5
            && warform.Participants.All(x => !string.IsNullOrWhiteSpace(x.BuildFingerprint)),
            "five independently commissioned and fingerprint-bound relic vehicles combine, with AI counted as players");
        Throws(() => AncientWarformAssembly.Combine(participants.Take(4).Append(participants[0])),
            "one commissioned vehicle cannot occupy two relic stations");

        Throws(() => AncientWarformAssembly.Combine(participants.Take(4)),
            "four participants cannot complete the five-part relic form");
        var duplicateRole = participants.Take(4).Append(Relic(relicSimulation, AncientCombinationRole.LeftLeg, "pilot-5", false));
        Throws(() => AncientWarformAssembly.Combine(duplicateRole),
            "duplicate relic roles cannot substitute for a missing role");
        var duplicatePilot = participants.Take(4).Append(Relic(relicSimulation, AncientCombinationRole.RightLeg, "player-1", false));
        Throws(() => AncientWarformAssembly.Combine(duplicatePilot),
            "one pilot cannot occupy multiple relic stations");
        var incompatibleDock = participants.Take(4).Append(Relic(relicSimulation, AncientCombinationRole.RightLeg, "pilot-5", false, "incompatible-dock"));
        Throws(() => AncientWarformAssembly.Combine(incompatibleDock),
            "incompatible docking interfaces cannot be combined");
        var crossWorld = participants.Take(4).Append(Relic(new Simulation(),
            AncientCombinationRole.RightLeg, "cross-world-pilot", false));
        Throws(() => AncientWarformAssembly.Combine(crossWorld),
            "commissioned vehicles from different simulation worlds cannot form one warform");
        VerifyMineRoadRequiresExactArchitectureCommissioning(build);

        var validRelicBuild = RelicBuild(AncientCombinationRole.Core, "fivefold-docking-ring");
        var uncommissionedSimulation = new Simulation();
        uncommissionedSimulation.Tracks.AddNode(new TrackNode("uncommissioned-relic-node", 0, 0));
        uncommissionedSimulation.AddVehicle(new Vehicle("uncommissioned-relic", VehicleRole.Miner,
            "uncommissioned-relic-node", 10, 10));
        Throws(() => new AncientRelicParticipant(uncommissionedSimulation, "uncommissioned-relic",
            "pilot-uncommissioned", false, validRelicBuild),
            "a relic design cannot participate until its exact registered vehicle is commissioned");
        Throws(() => new AncientRelicParticipant(new Simulation(),
            "missing-relic", "pilot-missing", false, validRelicBuild),
            "a relic participant cannot be attached to an unknown vehicle");
    }

    private static void VerifyMineRoadRequiresExactArchitectureCommissioning(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-road-mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-road-transfer", 1, 0));
        simulation.AddFacility(new Facility("architecture-road-facility", "architecture-road-transfer",
            FacilityKind.Pallet, new Inventory()));
        var vehicle = new Vehicle("architecture-road-hauler", VehicleRole.General,
            "architecture-road-mine", 10, 10);
        simulation.AddVehicle(vehicle);
        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 1000, 500, 1),
            new RoadClassSpecification(RoadSurface.Pavement, 1500, 1000, 1));
        var mine = roads.RegisterMine("architecture-road-mine-id", "architecture-road-mine",
            ResourceKind.RawOre, stock: 10, extractionPerCycle: 1);
        roads.Destinations.RegisterPallet("architecture-road-pallet", "architecture-road-facility", 20);
        roads.ConnectDestinationRoad("architecture-road-lane", mine.Id,
            "architecture-road-pallet", receiverThroughputPerCycle: 1);
        roads.RegisterVehicleProfile(vehicle.Id,
            new RoadVehicleProfile(build.DryMass, 1,
                new VehicleMobilityProfile(MobilityInterfaceKind.Walking, MobilityInterfaceSize.Medium)),
            build);

        // Model a vehicle that has a generic commissioned flag but no receipt for the
        // architecture build registered with this mine-road adapter.
        vehicle.IsCommissioned = true;
        try
        {
            roads.AssignVehicle("architecture-road-lane", vehicle.Id);
            throw new InvalidOperationException("FAIL: a generic commissioned flag must not substitute for the exact registered architecture receipt.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("exact registered architecture build", StringComparison.Ordinal))
        {
        }
        if (roads.Lanes["architecture-road-lane"].AssignedVehicleId is not null)
            throw new InvalidOperationException("FAIL: architecture receipt mismatch must leave the mine-road lane unassigned.");
    }

    private static AncientRelicParticipant Relic(Simulation simulation, AncientCombinationRole role,
        string player, bool isAi, string dockingInterface = "fivefold-docking-ring")
    {
        var build = RelicBuild(role, dockingInterface);
        var chassis = new VehicleChassisArchitecture($"relic-{role}", 100, 50, 250,
            new VehicleLocomotionProfile(LocomotionMode.Quadrupedal, 4, TravelEnvironment.OffRoad),
        [
            new VehicleMountPoint("power", VehicleMountKind.Powertrain, 40, [VehicleModuleKind.Engine]),
            new VehicleMountPoint("dock", VehicleMountKind.Combination, 40, [VehicleModuleKind.CombinationCoupler])
        ], "ancient-fivefold-v1", role);
        var fixtureId = $"relic-{role}-{simulation.Vehicles.Count}";
        var start = $"{fixtureId}-start";
        var finish = $"{fixtureId}-finish";
        var laneOffset = (simulation.Vehicles.Count + 1) * 10;
        simulation.Tracks.AddNode(new TrackNode(start, laneOffset, 0));
        simulation.Tracks.AddNode(new TrackNode(finish, laneOffset + 1, 0));
        simulation.Tracks.Add(new TrackSegment($"{fixtureId}-out", start, finish, energyCost: 1));
        simulation.Tracks.Add(new TrackSegment($"{fixtureId}-return", finish, start, energyCost: 1));
        var vehicleId = $"{fixtureId}-vehicle";
        simulation.AddVehicle(new Vehicle(vehicleId, VehicleRole.Miner, start, 10, 10));
        var course = new VehicleTestDriveCourse($"relic-course-{role}", VehicleDomain.Ground, 2, 1, 0);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicleId, build, course,
            [$"{fixtureId}-out", $"{fixtureId}-return"]);
        Check(traversal.AdvanceNextCheckpoint() && traversal.AdvanceNextCheckpoint(),
            "each relic vehicle completes its ordered proving route");
        var receipt = traversal.IssueReceipt();
        var forgedRouteEvidence = receipt.RouteEvidence;
        var forgedReceiptId = VehicleArchitectureCommissioningReceipt.ComputeId(
            string.Empty, traversal.BuildFingerprint, course.Id, course.RequiredCheckpoints, 1, null, 0, false,
            forgedRouteEvidence.Fingerprint);
        var forgedReceipt = new VehicleArchitectureCommissioningReceipt(simulation, forgedReceiptId,
            vehicleId, traversal.BuildFingerprint, build.ChassisId, course.Id, course.Domain,
            course.RequiredCheckpoints, 1, null, 0, false, forgedRouteEvidence);
        Throws(() => simulation.CommissionExistingArchitectureVehicle(vehicleId, build, forgedReceipt),
            "a constructed architecture receipt cannot substitute for traversal-issued receipt registration");
        var crossVehicleId = $"{fixtureId}-cross-vehicle";
        simulation.AddVehicle(new Vehicle(crossVehicleId, VehicleRole.Miner, start, 10, 10));
        Throws(() => simulation.CommissionExistingArchitectureVehicle(crossVehicleId, build, receipt),
            "an architecture receipt cannot be consumed by another vehicle in the same Simulation world");
        var foreignWorld = new Simulation();
        foreignWorld.Tracks.AddNode(new TrackNode(start, laneOffset, 0));
        foreignWorld.AddVehicle(new Vehicle(vehicleId, VehicleRole.Miner, start, 10, 10));
        Throws(() => foreignWorld.CommissionExistingArchitectureVehicle(vehicleId, build, receipt),
            "an architecture commissioning receipt cannot be replayed in another Simulation world");
        simulation.CommissionExistingArchitectureVehicle(vehicleId, build, receipt);
        Check(simulation.IsArchitectureBuildCommissioned(vehicleId, build)
            && !simulation.IsArchitectureBulkVolumeCapacityProven(vehicleId, build),
            "legacy commissioning remains valid but cannot claim bulk-volume capability without checkpoint measurements");
        var alteredBuild = VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("power", new VehicleModuleDefinition("relic-engine", VehicleModuleKind.Engine,
                VehicleMountKind.Powertrain, 20, propulsionContribution: 26)),
            new VehicleMountedModule("dock", new VehicleModuleDefinition("relic-coupler", VehicleModuleKind.CombinationCoupler,
                VehicleMountKind.Combination, 15, interfaceId: dockingInterface))
        ]);
        Check(!simulation.IsArchitectureBuildCommissioned(vehicleId, alteredBuild),
            "a modified relic resultant cannot reuse the commissioned vehicle's original fingerprint");
        return new AncientRelicParticipant(simulation, vehicleId, player, isAi, build);
    }

    private static VehicleArchitectureResultant RelicBuild(AncientCombinationRole role, string dockingInterface)
    {
        var chassis = new VehicleChassisArchitecture($"relic-{role}", 100, 50, 250,
            new VehicleLocomotionProfile(LocomotionMode.Quadrupedal, 4, TravelEnvironment.OffRoad),
        [
            new VehicleMountPoint("power", VehicleMountKind.Powertrain, 40, [VehicleModuleKind.Engine]),
            new VehicleMountPoint("dock", VehicleMountKind.Combination, 40, [VehicleModuleKind.CombinationCoupler])
        ], "ancient-fivefold-v1", role);
        return VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("power", new VehicleModuleDefinition("relic-engine", VehicleModuleKind.Engine,
                VehicleMountKind.Powertrain, 20, propulsionContribution: 25)),
            new VehicleMountedModule("dock", new VehicleModuleDefinition("relic-coupler", VehicleModuleKind.CombinationCoupler,
                VehicleMountKind.Combination, 15, interfaceId: dockingInterface))
        ]);
    }


    private static void VerifyArchitectureLiveLoadFailure(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-live-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-live-middle", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-live-finish", 2, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-live-leg-1",
            "architecture-live-start", "architecture-live-middle", 1));
        simulation.Tracks.Add(new TrackSegment("architecture-live-leg-2",
            "architecture-live-middle", "architecture-live-finish", 1));
        var vehicle = new Vehicle("architecture-live-load", VehicleRole.General,
            "architecture-live-start", 10, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        simulation.AddVehicle(vehicle);
        var course = new VehicleTestDriveCourse("architecture-live-load-course",
            VehicleDomain.Ground, 2, build.Propulsion, 5);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id,
            build, course, ["architecture-live-leg-1", "architecture-live-leg-2"]);

        Check(traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Active,
            "architecture proving records the initial live cargo at its first checkpoint");
        var energyBeforeViolation = vehicle.Energy;
        var eventsBeforeViolation = simulation.Events.Count;
        vehicle.Cargo.Add(ResourceKind.RawOre, 4);
        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 2
            && vehicle.CargoCount == 6
            && vehicle.NodeId == "architecture-live-finish"
            && vehicle.Energy == energyBeforeViolation - 1
            && simulation.Events.Count == eventsBeforeViolation + 1,
            "architecture proving observes changed cargo, records the maximum load, and fails closed beyond the course envelope");
        Throws(() => traversal.IssueReceipt(),
            "a failed architecture traversal cannot issue a commissioning receipt");
        Check(!simulation.IsArchitectureBuildCommissioned(vehicle.Id, build),
            "a failed architecture proving traversal cannot mark its exact build commissioned");
        Throws(() => simulation.Move(vehicle.Id, ["architecture-live-leg-2"]),
            "a failed architecture proving traversal cannot promote the vehicle into operational movement");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            "a failed architecture traversal cannot be retried in place");

        // The failed run stays terminal. A new session may recover only the same registered
        // architecture build after the live load has been reduced and a fresh route is supplied.
        vehicle.Cargo.Remove(ResourceKind.RawOre, 4);
        simulation.Tracks.AddNode(new TrackNode("architecture-live-recovery", 3, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-live-recovery-leg",
            "architecture-live-finish", "architecture-live-recovery", 1));
        var recoveredTraversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id,
            build, new VehicleTestDriveCourse("architecture-live-recovery-course",
                VehicleDomain.Ground, 1, build.Propulsion, 5),
            ["architecture-live-recovery-leg"]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            "a fresh architecture traversal can recover the same build after the failed session is terminal");
        var recoveredReceipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, recoveredReceipt);
        Check(simulation.IsArchitectureBuildCommissioned(vehicle.Id, build),
            "only the fresh passing architecture traversal can commission the recovered exact build");
    }

    private static void VerifyArchitectureDomainInterruptedRecovery(
        VehicleDomain domain, VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        var prefix = $"architecture-{domain.ToString().ToLowerInvariant()}-interrupted";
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

        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-course", domain, 2, build.Propulsion, 100),
            [firstLeg, failingLeg]);
        Check(traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Active
            && vehicle.NodeId == middle
            && vehicle.Energy == 1,
            $"{domain} architecture proving completes the first checkpoint and spends its declared energy");
        var eventsBeforeFailure = simulation.Events.Count;
        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 2
            && vehicle.NodeId == middle
            && vehicle.Energy == 1
            && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeFailure,
            $"{domain} architecture proving fails atomically when the next route leg exceeds remaining energy");
        Throws(() => traversal.IssueReceipt(),
            $"interrupted {domain} architecture proving cannot issue a receipt");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            $"interrupted {domain} architecture traversal cannot be retried in place");
        var substitutedBuild = build with { Propulsion = build.Propulsion + 1 };
        Throws(() => new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, substitutedBuild,
            new VehicleTestDriveCourse($"{prefix}-substitution-course", domain, 1,
                substitutedBuild.Propulsion, 100), [recoveryLeg]),
            $"interrupted {domain} architecture enrollment remains bound to its original build fingerprint");
        Throws(() =>
        {
            if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [recoveryLeg]);
            else simulation.MoveWater(vehicle.Id, [recoveryLeg]);
        }, $"interrupted {domain} architecture proving cannot authorize operational movement");

        vehicle.Recharge();
        var recoveredTraversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-recovery-course", domain, 1, build.Propulsion, 100),
            [recoveryLeg]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"fresh {domain} architecture proving can recover after energy is restored and a new route is supplied");
        var receipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt);
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(simulation.IsArchitectureBuildCommissioned(vehicle.Id, build) && vehicle.NodeId == start,
            $"fresh {domain} architecture evidence is consumed before recovered operational movement");
    }

    private static void VerifyArchitectureDomainSetupRejection(
        VehicleDomain domain, VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        var prefix = $"architecture-{domain.ToString().ToLowerInvariant()}-setup";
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

        Throws(() => new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-underpowered", domain, 1,
                build.Propulsion + 1, 100), [validLeg]),
            $"{domain} architecture rejects an underpowered proving course before build enrollment");
        Check(vehicle.NodeId == start && vehicle.Energy == 10 && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeSetup && !vehicle.IsCommissioned,
            $"{domain} architecture underpowered preflight preserves vehicle and event state");

        Throws(() => new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-discontinuous", domain, 2,
                build.Propulsion, 100), [discontinuousFirst, discontinuousSecond]),
            $"{domain} architecture rejects a discontinuous route before build enrollment");
        Check(vehicle.NodeId == start && vehicle.Energy == 10 && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeSetup && !vehicle.IsCommissioned,
            $"{domain} architecture route preflight preserves vehicle and event state");

        var alternateBuild = build with { Propulsion = build.Propulsion + 1 };
        var validTraversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, alternateBuild,
            new VehicleTestDriveCourse($"{prefix}-valid-course", domain, 1,
                alternateBuild.Propulsion, 100), [validLeg]);
        Check(validTraversal.AdvanceNextCheckpoint()
            && validTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"a different {domain} architecture build can enroll after rejected setup, proving no stale enrollment was created");
        var receipt = validTraversal.IssueReceipt();
        Throws(() => validTraversal.IssueReceipt(),
            $"a completed {domain} architecture traversal cannot register a second receipt");
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, alternateBuild, receipt);
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(simulation.IsArchitectureBuildCommissioned(vehicle.Id, alternateBuild)
            && vehicle.NodeId == start,
            $"only the valid {domain} architecture traversal authorizes operational movement");
    }

    private static void VerifyArchitectureGroundInterruptedRecovery(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-ground-interrupted-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-ground-interrupted-blocked", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-ground-interrupted-escape", 0, 1));
        simulation.Tracks.AddNode(new TrackNode("architecture-ground-interrupted-recovery", 2, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-ground-interrupted-bridge",
            "architecture-ground-interrupted-start", "architecture-ground-interrupted-blocked", 1,
            requiresBridge: true, bridgeWorkRequired: 2));
        simulation.Tracks.Add(new TrackSegment("architecture-ground-interrupted-operational",
            "architecture-ground-interrupted-start", "architecture-ground-interrupted-escape", 1));
        simulation.Tracks.Add(new TrackSegment("architecture-ground-interrupted-recovery-leg",
            "architecture-ground-interrupted-start", "architecture-ground-interrupted-recovery", 1));
        simulation.Tracks.Add(new TrackSegment("architecture-ground-interrupted-return",
            "architecture-ground-interrupted-recovery", "architecture-ground-interrupted-start", 1));
        var vehicle = new Vehicle("architecture-ground-interrupted-vehicle", VehicleRole.General,
            "architecture-ground-interrupted-start", 20, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        simulation.AddVehicle(vehicle);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse("architecture-ground-interrupted-course",
                VehicleDomain.Ground, 1, build.Propulsion, 100),
            ["architecture-ground-interrupted-bridge"]);
        var eventsBeforeFailure = simulation.Events.Count;
        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 1
            && vehicle.NodeId == "architecture-ground-interrupted-start"
            && vehicle.Energy == 20
            && vehicle.CargoCount == 2
            && simulation.Events.Count == eventsBeforeFailure,
            "ground architecture proving fails atomically when its next bridge segment is not operational");
        Throws(() => traversal.IssueReceipt(),
            "interrupted ground architecture proving cannot issue a receipt");
        var failedCourseId = "architecture-ground-interrupted-course";
        var failedFingerprint = VehicleArchitectureFingerprint.Compute(build);
        var failedRouteEvidence = new VehicleCommissioningRouteEvidence(VehicleDomain.Ground,
            "architecture-ground-interrupted-start", "architecture-ground-interrupted-blocked",
            ["architecture-ground-interrupted-bridge"],
            ["architecture-ground-interrupted-start", "architecture-ground-interrupted-blocked"]);
        var forgedReceiptId = VehicleArchitectureCommissioningReceipt.ComputeId(
            vehicle.Id, failedFingerprint, failedCourseId, 1, 2, null, 0, false, failedRouteEvidence.Fingerprint);
        var forgedReceipt = new VehicleArchitectureCommissioningReceipt(simulation,
            forgedReceiptId, vehicle.Id, failedFingerprint, build.ChassisId, failedCourseId,
            VehicleArchitectureFingerprint.DomainOf(build), 1, 2, null, 0, false, failedRouteEvidence);
        Throws(() => simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, forgedReceipt),
            "the architecture receipt registry rejects a matching-looking receipt not issued by a completed traversal");
        Check(!vehicle.IsCommissioned
            && !simulation.IsArchitectureBuildCommissioned(vehicle.Id, build)
            && simulation.Events.Count == eventsBeforeFailure,
            "rejected forged architecture evidence leaves commissioning and event state unchanged");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            "interrupted ground architecture traversal cannot be retried in place");
        Throws(() => simulation.Move(vehicle.Id, ["architecture-ground-interrupted-operational"]),
            "interrupted ground architecture proving cannot authorize an alternate operational route");

        var recoveredTraversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse("architecture-ground-interrupted-recovery-course",
                VehicleDomain.Ground, 1, build.Propulsion, 100),
            ["architecture-ground-interrupted-recovery-leg"]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            "fresh ground architecture proving can recover after a blocked route is replaced");
        var receipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt);
        simulation.Move(vehicle.Id, ["architecture-ground-interrupted-return"]);
        Check(simulation.IsArchitectureBuildCommissioned(vehicle.Id, build)
            && vehicle.NodeId == "architecture-ground-interrupted-start",
            "fresh ground architecture evidence is consumed before recovered operational movement");
    }

    private static void VerifyArchitectureIndependentEnvelopeFailures(VehicleArchitectureResultant build)
    {
        VerifyArchitectureEnvelopeFailure(build with { PayloadCapacity = 5 },
            "payload capacity");
        VerifyArchitectureEnvelopeFailure(build with
        {
            PayloadCapacity = 100,
            MaximumGrossMass = checked(build.DryMass + 5)
        }, "gross-mass ceiling");
    }

    private static void VerifyArchitectureEnvelopeFailure(
        VehicleArchitectureResultant limitedBuild, string limitName)
    {
        var simulation = new Simulation();
        var prefix = $"architecture-{limitName.Replace(' ', '-')}";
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
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id,
            limitedBuild, new VehicleTestDriveCourse($"{prefix}-course", VehicleDomain.Ground,
                1, limitedBuild.Propulsion, 100), [$"{prefix}-proving-leg"]);

        Check(!traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && traversal.CompletedCheckpoints == 1
            && vehicle.NodeId == $"{prefix}-finish",
            $"architecture proving independently rejects a live load beyond its {limitName}");
        Throws(() => traversal.IssueReceipt(),
            $"architecture {limitName} failure cannot issue a commissioning receipt");
        Throws(() => simulation.Move(vehicle.Id, [$"{prefix}-operational-leg"]),
            $"architecture {limitName} failure cannot authorize operational movement");
        Check(!simulation.IsArchitectureBuildCommissioned(vehicle.Id, limitedBuild),
            $"architecture {limitName} failure leaves the exact build uncommissioned");
    }

    private static void VerifyArchitectureGroundStaleRouteRejection(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-stale-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-stale-middle", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-stale-finish", 2, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-stale-leg-1",
            "architecture-stale-start", "architecture-stale-middle", 1));
        simulation.Tracks.Add(new TrackSegment("architecture-stale-leg-2",
            "architecture-stale-middle", "architecture-stale-finish", 1));
        var vehicle = new Vehicle("architecture-stale-route-vehicle", VehicleRole.General,
            "architecture-stale-start", 10, 10);
        simulation.AddVehicle(vehicle);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse("architecture-stale-route-course", VehicleDomain.Ground, 2,
                build.Propulsion, 0),
            ["architecture-stale-leg-1", "architecture-stale-leg-2"]);
        Check(traversal.AdvanceNextCheckpoint() && traversal.AdvanceNextCheckpoint(),
            "architecture route evidence is issued only after the exact Ground route is traversed");
        var receipt = traversal.IssueReceipt();
        Check(receipt.RouteEvidence.Domain == VehicleDomain.Ground
            && receipt.RouteEvidence.StartNodeId == "architecture-stale-start"
            && receipt.RouteEvidence.EndNodeId == "architecture-stale-finish"
            && receipt.RouteEvidence.OrderedSegmentIds.SequenceEqual(
                ["architecture-stale-leg-1", "architecture-stale-leg-2"])
            && receipt.RouteEvidence.ExpectedNodeIds.SequenceEqual(
                ["architecture-stale-start", "architecture-stale-middle", "architecture-stale-finish"]),
            "architecture receipt binds the exact ordered Ground segments and node sequence");

        // Adding a third approach after the proof turns the middle node into an unregistered
        // multi-approach junction. The exact old route must no longer be commissionable.
        simulation.Tracks.AddNode(new TrackNode("architecture-stale-branch", 1, 1));
        simulation.Tracks.Add(new TrackSegment("architecture-stale-branch-leg",
            "architecture-stale-middle", "architecture-stale-branch", 1));
        var eventsBefore = simulation.Events.Count;
        Throws(() => simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt),
            "architecture receipt consumption rejects Ground topology that became ineligible after traversal");
        Check(vehicle.NodeId == "architecture-stale-finish"
            && !vehicle.IsCommissioned
            && !simulation.IsArchitectureBuildCommissioned(vehicle.Id, build)
            && simulation.Events.Count == eventsBefore
            && !receipt.RouteEvidence.IsCurrentFor(simulation, vehicle),
            "stale Ground route rejection preserves endpoint, commissioning state, fingerprint, and event history");
    }

    private static void VerifyArchitectureLiveLoadSuccess(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-live-pass-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-live-pass-middle", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-live-pass-finish", 2, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-live-pass-leg-1",
            "architecture-live-pass-start", "architecture-live-pass-middle", 1));
        simulation.Tracks.Add(new TrackSegment("architecture-live-pass-leg-2",
            "architecture-live-pass-middle", "architecture-live-pass-finish", 1));
        var vehicle = new Vehicle("architecture-live-pass", VehicleRole.General,
            "architecture-live-pass-start", 10, 10);
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        simulation.AddVehicle(vehicle);
        var course = new VehicleTestDriveCourse("architecture-live-pass-course",
            VehicleDomain.Ground, 2, build.Propulsion, 5);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id,
            build, course, ["architecture-live-pass-leg-1", "architecture-live-pass-leg-2"]);
        Check(traversal.AdvanceNextCheckpoint(2.5),
            "architecture proving accepts an in-envelope initial live load and records 2.5 m³");
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        Check(traversal.AdvanceNextCheckpoint(4.0)
            && traversal.Status == VehicleTestDriveSessionStatus.Completed,
            "architecture proving accepts a changed live load and records 4.0 m³ within the course envelope");
        var receipt = traversal.IssueReceipt();
        Check(receipt.MaximumObservedLoad == 4
            && receipt.MaximumObservedBulkVolumeCubicMetres == 4.0
            && receipt.BulkVolumeObservationCount == 2
            && receipt.BulkVolumeCapacityProven
            && receipt.BuildFingerprint == VehicleArchitectureFingerprint.Compute(build),
            "architecture receipt captures maximum live load, measured bulk volume, complete checkpoint coverage, and exact build fingerprint");
        vehicle.Cargo.Add(ResourceKind.RawOre, 2);
        var eventsBeforeLiveLoadRejection = simulation.Events.Count;
        Throws(() => simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt),
            "architecture commissioning rejects cargo added after the successful proving traversal");
        Check(!vehicle.IsCommissioned
            && !simulation.IsArchitectureBuildCommissioned(vehicle.Id, build)
            && simulation.Events.Count == eventsBeforeLiveLoadRejection,
            "rejected architecture live-load commissioning leaves receipt state, vehicle state, and events unchanged");
        vehicle.Cargo.Remove(ResourceKind.RawOre, 2);
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt);
        Check(simulation.IsArchitectureBulkVolumeCapacityProven(vehicle.Id, build),
            "only a commissioned architecture receipt with complete positive bulk-volume observations enables bulk-material capability");
        simulation.Move(vehicle.Id, ["architecture-live-pass-leg-2"]);
        Check(vehicle.NodeId == "architecture-live-pass-middle"
            && simulation.IsArchitectureBuildCommissioned(vehicle.Id, build),
            "a passing live-load architecture receipt admits only its exact build to operational movement");
    }

    private static void VerifyArchitectureBulkVolumeFailures(VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("architecture-volume-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("architecture-volume-finish", 1, 0));
        simulation.Tracks.Add(new TrackSegment("architecture-volume-leg",
            "architecture-volume-start", "architecture-volume-finish", 1));
        var vehicle = new Vehicle("architecture-volume-hauler", VehicleRole.General,
            "architecture-volume-start", 10, 10);
        simulation.AddVehicle(vehicle);
        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse("architecture-volume-course", VehicleDomain.Ground, 1,
                build.Propulsion, 5), ["architecture-volume-leg"]);
        ThrowsArgument(() => traversal.AdvanceNextCheckpoint(double.NaN),
            "bulk-volume proving rejects NaN before moving the vehicle");
        ThrowsArgument(() => traversal.AdvanceNextCheckpoint(-0.01),
            "bulk-volume proving rejects negative measurements before moving the vehicle");
        Check(vehicle.NodeId == "architecture-volume-start"
            && traversal.Status == VehicleTestDriveSessionStatus.Active,
            "invalid bulk-volume measurements leave the proving traversal unchanged");
        Check(!traversal.AdvanceNextCheckpoint(build.BulkVolumeCapacityCubicMetres + 0.01)
            && traversal.Status == VehicleTestDriveSessionStatus.Failed
            && vehicle.NodeId == "architecture-volume-finish",
            "bulk-volume proving fails when a measured checkpoint exceeds the manufactured capacity");
        Throws(() => traversal.IssueReceipt(),
            "an over-capacity bulk-volume traversal cannot issue a commissioning receipt");
    }

    private static void VerifyArchitectureAirWaterCommissioning()
    {
        var air = new Simulation();
        air.AirRoutes.AddWaypoint(new AirWaypoint("architecture-air-start", 0, 0, 20));
        air.AirRoutes.AddWaypoint(new AirWaypoint("architecture-air-middle", 4, 0, 22));
        air.AirRoutes.AddWaypoint(new AirWaypoint("architecture-air-finish", 8, 0, 25));
        air.AirRoutes.Add(new AirCorridor("architecture-air-leg-1", "architecture-air-start", "architecture-air-middle", 5, 15, 30));
        air.AirRoutes.Add(new AirCorridor("architecture-air-leg-2", "architecture-air-middle", "architecture-air-finish", 5, 15, 30));
        air.AirRoutes.Add(new AirCorridor("architecture-air-return", "architecture-air-finish", "architecture-air-start", 5, 15, 30));
        var aircraft = new Vehicle("architecture-aircraft", VehicleRole.General, "architecture-air-start", 40, 10);
        aircraft.Cargo.Add(ResourceKind.RawOre, 2);
        air.AddAirVehicle(aircraft);
        var flightBuild = new VehicleArchitectureResultant("flight-architecture",
            new VehicleLocomotionProfile(LocomotionMode.Flight, 2, TravelEnvironment.Air),
            Array.Empty<VehicleMountedModule>(), 20, 8, 35, 12,
            Array.Empty<VehicleTransactorKind>(), null, null, null);
        Throws(() => air.MoveAir(aircraft.Id, ["architecture-air-leg-1"]),
            "an uncommissioned architecture aircraft cannot dispatch");
        var flight = new VehicleArchitectureCommissioningTraversal(air, aircraft.Id, flightBuild,
            new VehicleTestDriveCourse("architecture-flight-course", VehicleDomain.Air, 2, 10, 8),
            ["architecture-air-leg-1", "architecture-air-leg-2"]);
        Check(flight.AdvanceNextCheckpoint() && flight.Status == VehicleTestDriveSessionStatus.Active,
            "flight architecture records initial live cargo after traversing the first air corridor");
        aircraft.Cargo.Add(ResourceKind.RawOre, 3);
        Check(flight.AdvanceNextCheckpoint() && flight.Status == VehicleTestDriveSessionStatus.Completed,
            "flight architecture accepts cargo changed between air checkpoints while remaining inside its load envelope");
        var flightReceipt = flight.IssueReceipt();
        Check(flightReceipt.MaximumObservedLoad == 5,
            "flight architecture receipt records the maximum live cargo observed across air checkpoints");
        Check(flightReceipt.RouteEvidence.Domain == VehicleDomain.Air
            && flightReceipt.RouteEvidence.OrderedSegmentIds.SequenceEqual(
                ["architecture-air-leg-1", "architecture-air-leg-2"])
            && flightReceipt.RouteEvidence.ExpectedNodeIds.SequenceEqual(
                ["architecture-air-start", "architecture-air-middle", "architecture-air-finish"]),
            "flight architecture receipt binds the exact ordered directed corridor and waypoint chain");
        air.CommissionExistingArchitectureVehicle(aircraft.Id, flightBuild, flightReceipt);
        air.MoveAir(aircraft.Id, ["architecture-air-return"]);
        Check(aircraft.NodeId == "architecture-air-start" && air.IsArchitectureBuildCommissioned(aircraft.Id, flightBuild),
            "air architecture receipt consumption admits only the exact commissioned build to operational air movement");

        var water = new Simulation();
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("architecture-water-start", 0, 0, 9));
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("architecture-water-middle", 4, 0, 8));
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("architecture-water-finish", 8, 0, 7));
        water.WaterRoutes.Add(new WaterwaySegment("architecture-water-leg-1", "architecture-water-start", "architecture-water-middle", 4, 6));
        water.WaterRoutes.Add(new WaterwaySegment("architecture-water-leg-2", "architecture-water-middle", "architecture-water-finish", 4, 6));
        water.WaterRoutes.Add(new WaterwaySegment("architecture-water-return", "architecture-water-finish", "architecture-water-start", 4, 6));
        var vessel = new Vehicle("architecture-vessel", VehicleRole.General, "architecture-water-start", 40, 10);
        vessel.Cargo.Add(ResourceKind.RawOre, 2);
        water.AddWaterVehicle(vessel);
        var waterBuild = new VehicleArchitectureResultant("water-architecture",
            new VehicleLocomotionProfile(LocomotionMode.WaterPropulsion, 1, TravelEnvironment.Water),
            Array.Empty<VehicleMountedModule>(), 24, 8, 40, 9,
            Array.Empty<VehicleTransactorKind>(), null, null, null);
        Throws(() => water.MoveWater(vessel.Id, ["architecture-water-leg-1"]),
            "an uncommissioned architecture vessel cannot dispatch");
        var voyage = new VehicleArchitectureCommissioningTraversal(water, vessel.Id, waterBuild,
            new VehicleTestDriveCourse("architecture-water-course", VehicleDomain.Water, 2, 8, 8),
            ["architecture-water-leg-1", "architecture-water-leg-2"]);
        Check(voyage.AdvanceNextCheckpoint() && voyage.Status == VehicleTestDriveSessionStatus.Active,
            "water-propulsion architecture records initial live cargo after traversing the first waterway");
        vessel.Cargo.Add(ResourceKind.RawOre, 3);
        Check(voyage.AdvanceNextCheckpoint() && voyage.Status == VehicleTestDriveSessionStatus.Completed,
            "water architecture accepts cargo changed between voyage checkpoints while remaining inside its load envelope");
        var voyageReceipt = voyage.IssueReceipt();
        Check(voyageReceipt.MaximumObservedLoad == 5,
            "water architecture receipt records the maximum live cargo observed across voyage checkpoints");
        Check(voyageReceipt.RouteEvidence.Domain == VehicleDomain.Water
            && voyageReceipt.RouteEvidence.OrderedSegmentIds.SequenceEqual(
                ["architecture-water-leg-1", "architecture-water-leg-2"])
            && voyageReceipt.RouteEvidence.ExpectedNodeIds.SequenceEqual(
                ["architecture-water-start", "architecture-water-middle", "architecture-water-finish"]),
            "water architecture receipt binds the exact ordered directed waterway and waypoint chain");
        water.CommissionExistingArchitectureVehicle(vessel.Id, waterBuild, voyageReceipt);
        water.MoveWater(vessel.Id, ["architecture-water-return"]);
        Check(vessel.NodeId == "architecture-water-start" && water.IsArchitectureBuildCommissioned(vessel.Id, waterBuild),
            "water architecture receipt consumption admits only the exact commissioned build to operational water movement");

        VerifyArchitectureDomainLiveLoadFailure(VehicleDomain.Air, flightBuild);
        VerifyArchitectureDomainLiveLoadFailure(VehicleDomain.Water, waterBuild);
        VerifyArchitectureDomainInterruptedRecovery(VehicleDomain.Air, flightBuild);
        VerifyArchitectureDomainInterruptedRecovery(VehicleDomain.Water, waterBuild);
        VerifyArchitectureDomainSetupRejection(VehicleDomain.Air, flightBuild);
        VerifyArchitectureDomainSetupRejection(VehicleDomain.Water, waterBuild);
    }

    private static void VerifyArchitectureDomainLiveLoadFailure(
        VehicleDomain domain, VehicleArchitectureResultant build)
    {
        var simulation = new Simulation();
        var prefix = $"architecture-{domain.ToString().ToLowerInvariant()}-failure";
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

        var traversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-course", domain, 2, build.Propulsion, 5),
            [firstLeg, secondLeg]);
        Check(traversal.AdvanceNextCheckpoint()
            && traversal.Status == VehicleTestDriveSessionStatus.Active,
            $"{domain} architecture accepts its initial in-envelope live load");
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
            $"{domain} architecture live-load failure accounting: advanced={advanced}, status={traversal.Status}, checkpoints={traversal.CompletedCheckpoints}, cargo={vehicle.CargoCount}, node={vehicle.NodeId}, energy={vehicle.Energy}/{energyBeforeViolation - failedLegEnergyCost}, events={simulation.Events.Count}/{eventsBeforeViolation + 1}");
        Throws(() => traversal.IssueReceipt(),
            $"failed {domain} architecture proving cannot issue a receipt");
        Throws(() =>
        {
            if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [recoveryLeg]);
            else simulation.MoveWater(vehicle.Id, [recoveryLeg]);
        }, $"failed {domain} architecture proving cannot authorize operational movement");
        Throws(() => traversal.AdvanceNextCheckpoint(),
            $"failed {domain} architecture proving remains terminal");
        var failedFingerprint = VehicleArchitectureFingerprint.Compute(build);
        var failedCourseId = $"{prefix}-course";
        var failedRouteEvidence = new VehicleCommissioningRouteEvidence(domain, start, finish,
            [firstLeg, secondLeg], [start, middle, finish]);
        var forgedReceiptId = VehicleArchitectureCommissioningReceipt.ComputeId(
            vehicle.Id, failedFingerprint, failedCourseId, 2, 6, null, 0, false, failedRouteEvidence.Fingerprint);
        var forgedReceipt = new VehicleArchitectureCommissioningReceipt(simulation,
            forgedReceiptId, vehicle.Id, failedFingerprint, build.ChassisId, failedCourseId,
            domain, 2, 6, null, 0, false, failedRouteEvidence);
        var eventsAfterFailure = simulation.Events.Count;
        Throws(() => simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, forgedReceipt),
            $"failed {domain} architecture receipt registry rejects matching-looking unissued evidence");
        Check(!vehicle.IsCommissioned && !simulation.IsArchitectureBuildCommissioned(vehicle.Id, build)
            && simulation.Events.Count == eventsAfterFailure,
            $"rejected forged {domain} architecture evidence preserves commissioning and event state");
        var substitutedBuild = build with { Propulsion = build.Propulsion + 1 };
        Throws(() => new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, substitutedBuild,
            new VehicleTestDriveCourse($"{prefix}-substitution-course", domain, 1,
                substitutedBuild.Propulsion, 100), [recoveryLeg]),
            $"failed {domain} architecture enrollment remains bound to its original build fingerprint");

        vehicle.Cargo.Remove(ResourceKind.RawOre, 4);
        var recoveredTraversal = new VehicleArchitectureCommissioningTraversal(simulation, vehicle.Id, build,
            new VehicleTestDriveCourse($"{prefix}-recovery-course", domain, 1, build.Propulsion, 5),
            [recoveryLeg]);
        Check(recoveredTraversal.AdvanceNextCheckpoint()
            && recoveredTraversal.Status == VehicleTestDriveSessionStatus.Completed,
            $"a fresh {domain} architecture traversal can pass after the load is restored");
        var receipt = recoveredTraversal.IssueReceipt();
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, receipt);
        Check(simulation.IsArchitectureBuildCommissioned(vehicle.Id, build),
            $"only fresh passing {domain} evidence commissions the exact architecture build");
        if (domain == VehicleDomain.Air) simulation.MoveAir(vehicle.Id, [returnLeg]);
        else simulation.MoveWater(vehicle.Id, [returnLeg]);
        Check(vehicle.NodeId == start,
            $"the recovered {domain} vehicle can move operationally only after consuming its fresh receipt");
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

    private static void ThrowsArgument(Action action, string message)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException($"FAIL: {message}");
    }
}
