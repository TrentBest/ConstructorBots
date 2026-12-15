using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class VehicleMobilityAssertions
{
    public static void Run()
    {
        var game = new Simulation();
        game.Tracks.AddNode(new TrackNode("mobility-mine", 0, 0));
        game.Tracks.AddNode(new TrackNode("mobility-receiver", 2, 0));
        game.AddFacility(new Facility("mobility-receiver", "mobility-receiver", FacilityKind.ResourceDump, new Inventory()));
        game.AddVehicle(new Vehicle("medium-wheel-miner", VehicleRole.Miner, "mobility-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        game.AddVehicle(new Vehicle("large-wheel-miner", VehicleRole.Miner, "mobility-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var dirt = new RoadClassSpecification(RoadSurface.Dirt, 20, 12, 5,
            new RoadMobilityRequirement(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large));
        var pavement = new RoadClassSpecification(RoadSurface.Pavement, 40, 24, 2);
        var roads = new MineRoadSystem(game, dirt, pavement);
        var mine = roads.RegisterMine("mobility-mine-resource", "mobility-mine", ResourceKind.RawOre, 10, 2);
        roads.ConnectDirtRoad("mobility-lane", mine.Id, "mobility-receiver", 4);

        roads.RegisterVehicleProfile("medium-wheel-miner", new RoadVehicleProfile(4, 1,
            new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Medium)));
        var eventCount = game.Events.Count;
        try
        {
            roads.AssignScenarioVehicle("mobility-lane", "medium-wheel-miner");
            throw new InvalidOperationException("FAIL: medium wheels must not satisfy the configured large-wheel dirt rule.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("incompatible with Dirt", StringComparison.Ordinal))
        {
        }
        if (roads.Lanes["mobility-lane"].AssignedVehicleId is not null || game.Events.Count != eventCount)
            throw new InvalidOperationException("FAIL: rejected mobility assignment must not mutate lane ownership or emit an assignment event.");

        roads.RegisterVehicleProfile("large-wheel-miner", new RoadVehicleProfile(4, 1,
            new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large)));
        roads.AssignScenarioVehicle("mobility-lane", "large-wheel-miner");
        if (roads.Lanes["mobility-lane"].AssignedVehicleId != "large-wheel-miner")
            throw new InvalidOperationException("FAIL: an explicitly compatible large-wheel vehicle should be assignable.");


        // A chassis-owned bipedal build can enter the existing mine-road assignment and delivery
        // lifecycle only through an explicit Walking interface and mounted work transactors.
        var walkerGame = new Simulation();
        walkerGame.Tracks.AddNode(new TrackNode("walker-mine", 0, 0));
        walkerGame.Tracks.AddNode(new TrackNode("walker-receiver-node", 2, 0));
        walkerGame.AddFacility(new Facility("walker-receiver", "walker-receiver-node",
            FacilityKind.ResourceDump, new Inventory()));
        walkerGame.AddVehicle(new Vehicle("walker-constructor", VehicleRole.Miner, "walker-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        var walkerChassis = new VehicleChassisArchitecture("walker-road-chassis", 10, 4, 30,
            new VehicleLocomotionProfile(LocomotionMode.Bipedal, 2,
                TravelEnvironment.Road | TravelEnvironment.OffRoad),
        [
            new VehicleMountPoint("legs", VehicleMountKind.Locomotion, 10, [VehicleModuleKind.WalkingLegSet]),
            new VehicleMountPoint("drill", VehicleMountKind.Transactor, 10, [VehicleModuleKind.Drill]),
            new VehicleMountPoint("cargo", VehicleMountKind.Transactor, 10, [VehicleModuleKind.CargoManipulator]),
            new VehicleMountPoint("power", VehicleMountKind.Powertrain, 10, [VehicleModuleKind.Engine])
        ]);
        var walkerBuild = VehicleArchitecture.Assemble(walkerChassis,
        [
            new VehicleMountedModule("legs", new VehicleModuleDefinition("walker-legs",
                VehicleModuleKind.WalkingLegSet, VehicleMountKind.Locomotion, 4)),
            new VehicleMountedModule("drill", new VehicleModuleDefinition("walker-drill",
                VehicleModuleKind.Drill, VehicleMountKind.Transactor, 2,
                transactor: VehicleTransactorKind.Drill)),
            new VehicleMountedModule("cargo", new VehicleModuleDefinition("walker-cargo-hand",
                VehicleModuleKind.CargoManipulator, VehicleMountKind.Transactor, 2,
                transactor: VehicleTransactorKind.CargoManipulator)),
            new VehicleMountedModule("power", new VehicleModuleDefinition("walker-engine",
                VehicleModuleKind.Engine, VehicleMountKind.Powertrain, 2, propulsionContribution: 5))
        ]);
        var walkerRoads = new MineRoadSystem(walkerGame,
            new RoadClassSpecification(RoadSurface.Dirt, 30, 20, 2,
                new RoadMobilityRequirement(MobilityInterfaceKind.Walking, MobilityInterfaceSize.Medium)),
            new RoadClassSpecification(RoadSurface.Pavement, 40, 30, 1));
        var walkerMine = walkerRoads.RegisterMine("walker-resource", "walker-mine",
            ResourceKind.RawOre, 6, 3);
        walkerRoads.ConnectDirtRoad("walker-lane", walkerMine.Id, "walker-receiver", 4);
        walkerRoads.RegisterVehicleProfile("walker-constructor",
            new RoadVehicleProfile(walkerBuild.DryMass, 1,
                new VehicleMobilityProfile(MobilityInterfaceKind.Walking, MobilityInterfaceSize.Medium)),
            walkerBuild);
        var walkerEventCount = walkerGame.Events.Count;
        try
        {
            walkerRoads.AssignScenarioVehicle("walker-lane", "walker-constructor");
            throw new InvalidOperationException("FAIL: an architecture-built vehicle must not enter mine service before simulation-backed commissioning.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("must complete simulation-backed test-drive commissioning", StringComparison.Ordinal))
        {
        }
        if (walkerRoads.Lanes["walker-lane"].AssignedVehicleId is not null
            || walkerGame.Events.Count != walkerEventCount)
            throw new InvalidOperationException("FAIL: rejected uncommissioned architecture assignment must leave lane ownership and events unchanged.");

        walkerGame.Tracks.Add(new TrackSegment("walker-proving-segment",
            "walker-mine", "walker-receiver-node", energyCost: 1));
        var provingSegments = walkerGame.Tracks.FindRoute("walker-mine", "walker-receiver-node").ToArray();
        var provingCourse = new VehicleTestDriveCourse("walker-road-proving", VehicleDomain.Ground,
            requiredCheckpoints: provingSegments.Length * 2, minimumPropulsion: 1, maximumTestLoad: 4);
        var provingTraversal = new VehicleArchitectureCommissioningTraversal(walkerGame,
            "walker-constructor", walkerBuild, provingCourse,
            provingSegments.Concat(provingSegments).ToArray());
        while (provingTraversal.Status == VehicleTestDriveSessionStatus.Active)
            provingTraversal.AdvanceNextCheckpoint();
        if (provingTraversal.Status != VehicleTestDriveSessionStatus.Completed)
            throw new InvalidOperationException("FAIL: architecture proving route must complete through live simulation movement.");
        var architectureReceipt = provingTraversal.IssueReceipt();
        var duplicateIssueRejected = false;
        try { provingTraversal.IssueReceipt(); }
        catch (InvalidOperationException) { duplicateIssueRejected = true; }
        if (!duplicateIssueRejected)
            throw new InvalidOperationException("FAIL: one proving traversal must issue at most one architecture receipt.");

        walkerGame.CommissionExistingArchitectureVehicle("walker-constructor", walkerBuild, architectureReceipt);
        if (!walkerGame.Vehicles["walker-constructor"].IsCommissioned)
            throw new InvalidOperationException("FAIL: consuming the architecture-bound receipt must commission the traversing vehicle.");

        walkerGame.AddVehicle(new Vehicle("walker-spare", VehicleRole.Miner, "walker-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        var crossVehicleRejected = false;
        try { walkerGame.CommissionExistingArchitectureVehicle("walker-spare", walkerBuild, architectureReceipt); }
        catch (InvalidOperationException) { crossVehicleRejected = true; }
        if (!crossVehicleRejected || walkerGame.Vehicles["walker-spare"].IsCommissioned)
            throw new InvalidOperationException("FAIL: an architecture receipt must not commission a different vehicle.");

        var replayRejected = false;
        try { walkerGame.CommissionExistingArchitectureVehicle("walker-constructor", walkerBuild, architectureReceipt); }
        catch (InvalidOperationException) { replayRejected = true; }
        if (!replayRejected)
            throw new InvalidOperationException("FAIL: a consumed architecture receipt must not be replayed.");

        var staleBuildRejected = false;
        try
        {
            walkerGame.CommissionExistingArchitectureVehicle("walker-constructor",
                walkerBuild with { Propulsion = walkerBuild.Propulsion + 1 }, architectureReceipt);
        }
        catch (InvalidOperationException) { staleBuildRejected = true; }
        if (!staleBuildRejected || !walkerGame.Vehicles["walker-constructor"].IsCommissioned)
            throw new InvalidOperationException("FAIL: a receipt for an earlier architecture resultant must not validate against a changed build.");

        walkerRoads.AssignScenarioVehicle("walker-lane", "walker-constructor");
        var delivery = walkerRoads.DeliverCycle("walker-lane");
        if (delivery.Delivered <= 0
            || walkerGame.Facilities["walker-receiver"].Stock[ResourceKind.RawOre] != delivery.Delivered
            || walkerGame.Vehicles["walker-constructor"].NodeId != "walker-mine")
            throw new InvalidOperationException("FAIL: a commissioned architecture build must complete a mine delivery and return to its mine endpoint.");

        // A generic commissioned flag from a different build contract must not bypass
        // the exact architecture registered for mine-road service.
        walkerRoads.ReleaseVehicle("walker-lane");
        walkerRoads.RegisterVehicleProfile("walker-spare",
            new RoadVehicleProfile(walkerBuild.DryMass, 1,
                new VehicleMobilityProfile(MobilityInterfaceKind.Walking, MobilityInterfaceSize.Medium)),
            walkerBuild);
        var unrelatedAssembly = new VehicleAssemblyResultant("walker-spare-assembly",
            VehicleChassisKind.UtilityTruck, VehicleDomain.Ground, Array.Empty<string>(),
            walkerBuild.DryMass, walkerBuild.PayloadCapacity, walkerBuild.MaximumGrossMass,
            walkerBuild.Propulsion, Array.Empty<VehicleMobilityProfile>());
        var unrelatedTraversal = new VehicleTestDriveTraversal(walkerGame, "walker-spare",
            unrelatedAssembly,
            new VehicleTestDriveCourse("walker-spare-assembly-course", VehicleDomain.Ground, 2,
                unrelatedAssembly.Propulsion, 4),
            ["walker-proving-segment", "walker-proving-segment"]);
        if (!unrelatedTraversal.AdvanceNextCheckpoint()
            || !unrelatedTraversal.AdvanceNextCheckpoint()
            || unrelatedTraversal.Status != VehicleTestDriveSessionStatus.Completed)
            throw new InvalidOperationException("FAIL: the unrelated assembly proving fixture must complete before the bypass check.");
        walkerGame.CommissionExistingVehicle("walker-spare", unrelatedAssembly,
            unrelatedTraversal.IssueReceipt());
        if (!walkerGame.Vehicles["walker-spare"].IsCommissioned
            || walkerGame.IsArchitectureBuildCommissioned("walker-spare", walkerBuild))
            throw new InvalidOperationException("FAIL: the unrelated assembly receipt must set only generic commissioning, not the registered architecture receipt state.");
        var genericCommissionedEvents = walkerGame.Events.Count;
        try
        {
            walkerRoads.AssignVehicle("walker-lane", "walker-spare");
            throw new InvalidOperationException("FAIL: generic commissioning must not bypass the exact architecture registered for mine-road service.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("exact registered architecture build", StringComparison.Ordinal))
        {
        }
        if (walkerRoads.Lanes["walker-lane"].AssignedVehicleId is not null
            || walkerGame.Events.Count != genericCommissionedEvents)
            throw new InvalidOperationException("FAIL: rejecting generic commissioning as an architecture substitute must preserve lane ownership and events.");

        var nonRoadChassis = new VehicleArchitectureResultant("airframe",
            new VehicleLocomotionProfile(LocomotionMode.Flight, 2, TravelEnvironment.Air),
            Array.Empty<VehicleMountedModule>(), 4, 4, 10, 5,
            Array.Empty<VehicleTransactorKind>(), null, null, null);
        var rejectedAirframe = false;
        try
        {
            walkerRoads.RegisterVehicleProfile("walker-constructor",
                new RoadVehicleProfile(4, 1,
                    new VehicleMobilityProfile(MobilityInterfaceKind.Walking, MobilityInterfaceSize.Medium)),
                nonRoadChassis);
        }
        catch (InvalidOperationException) { rejectedAirframe = true; }
        if (!rejectedAirframe)
            throw new InvalidOperationException("FAIL: air-only chassis cannot be registered as a road vehicle.");

        var maglevRequirement = new RoadMobilityRequirement(MobilityInterfaceKind.Maglev,
            MobilityInterfaceSize.Medium, MobilityInterfaceSize.Large);
        if (!maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Maglev, MobilityInterfaceSize.Large))
            || maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large))
            || maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Maglev, MobilityInterfaceSize.ExtraLarge)))
            throw new InvalidOperationException("FAIL: configured mobility kind and size must both match; unconfigured sizes remain rejected.");

        try
        {
            _ = new RoadMobilityRequirement(MobilityInterfaceKind.Wheels);
            throw new InvalidOperationException("FAIL: a mobility requirement without allowed sizes must be rejected.");
        }
        catch (ArgumentException)
        {
        }
    }

    public static object CreateProjection() => new
    {
        schema = "constructorbots.vehicle-mobility-projection.v1",
        fixture = "owner-defined-dirt-large-wheel-compatibility",
        evidenceKind = "deterministic-simulation-fixture",
        road = new { id = "mobility-lane", technology = "Dirt", requiredInterface = "Wheels", acceptedSizes = new[] { "Large" } },
        cases = new[]
        {
            new { vehicleId = "medium-wheel-miner", interfaceKind = "Wheels", size = "Medium", outcome = "Rejected", laneMutation = false, assignmentEvent = false },
            new { vehicleId = "large-wheel-miner", interfaceKind = "Wheels", size = "Large", outcome = "Accepted", laneMutation = true, assignmentEvent = true },
            new { vehicleId = "maglev-large-probe", interfaceKind = "Maglev", size = "Large", outcome = "AcceptedByConfiguredMaglevRequirement", laneMutation = false, assignmentEvent = false }
        },
        boundary = "Dirt Large Wheels is the owner-defined rule demonstrated here. Asphalt and mag-lev road matrices remain scenario-configured; this fixture does not measure physical clearance or represent a live rendered world."
    };

}
