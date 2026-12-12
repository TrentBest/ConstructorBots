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
            new VehicleMountedModule("storage", new VehicleModuleDefinition("ore-bin", VehicleModuleKind.StorageBay, VehicleMountKind.Storage, 25, payloadContribution: 120)),
            new VehicleMountedModule("control", new VehicleModuleDefinition("pilot-core", VehicleModuleKind.Controller, VehicleMountKind.Control, 10))
        ]);
        Check(build.Locomotion.Mode == LocomotionMode.Bipedal
            && build.Locomotion.ContactOrSupportCount == 2
            && (build.Locomotion.Environments & TravelEnvironment.Road) != 0,
            "a chassis owns its bipedal locomotion and can declare road-compatible travel");
        Check(build.DryMass == 310 && build.PayloadCapacity == 200 && build.Propulsion == 50
            && build.Transactors.SequenceEqual([VehicleTransactorKind.Drill]),
            "mounting a drill, storage, power, control, and locomotion computes a deterministic build resultant");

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

        var participants = new[]
        {
            Relic(AncientCombinationRole.Core, "player-1", false),
            Relic(AncientCombinationRole.LeftArm, "player-2", false),
            Relic(AncientCombinationRole.RightArm, "ai-1", true),
            Relic(AncientCombinationRole.LeftLeg, "ai-2", true),
            Relic(AncientCombinationRole.RightLeg, "ai-3", true)
        };
        var warform = AncientWarformAssembly.Combine(participants);
        Check(warform.Participants.Count == 5 && warform.PlayerCount == 2 && warform.AiPlayerCount == 3,
            "five independently piloted relic chassis combine, with AI counted as players");

        Throws(() => AncientWarformAssembly.Combine(participants.Take(4)),
            "four participants cannot complete the five-part relic form");
        var duplicateRole = participants.Take(4).Append(Relic(AncientCombinationRole.LeftLeg, "pilot-5", false));
        Throws(() => AncientWarformAssembly.Combine(duplicateRole),
            "duplicate relic roles cannot substitute for a missing role");
        var duplicatePilot = participants.Take(4).Append(Relic(AncientCombinationRole.RightLeg, "player-1", false));
        Throws(() => AncientWarformAssembly.Combine(duplicatePilot),
            "one pilot cannot occupy multiple relic stations");
        var incompatibleDock = participants.Take(4).Append(Relic(AncientCombinationRole.RightLeg, "pilot-5", false, "incompatible-dock"));
        Throws(() => AncientWarformAssembly.Combine(incompatibleDock),
            "incompatible docking interfaces cannot be combined");
        ThrowsArgument(() => new AncientRelicParticipant("pilot-uncommissioned", false, build),
            "ordinary constructor builds cannot impersonate an ancient relic chassis");
    }

    private static AncientRelicParticipant Relic(AncientCombinationRole role, string player, bool isAi,
        string dockingInterface = "fivefold-docking-ring")
    {
        var chassis = new VehicleChassisArchitecture($"relic-{role}", 100, 50, 250,
            new VehicleLocomotionProfile(LocomotionMode.Quadrupedal, 4, TravelEnvironment.OffRoad),
        [
            new VehicleMountPoint("power", VehicleMountKind.Powertrain, 40, [VehicleModuleKind.Engine]),
            new VehicleMountPoint("dock", VehicleMountKind.Combination, 40, [VehicleModuleKind.CombinationCoupler])
        ], "ancient-fivefold-v1", role);
        var build = VehicleArchitecture.Assemble(chassis,
        [
            new VehicleMountedModule("power", new VehicleModuleDefinition("relic-engine", VehicleModuleKind.Engine,
                VehicleMountKind.Powertrain, 20, propulsionContribution: 25)),
            new VehicleMountedModule("dock", new VehicleModuleDefinition("relic-coupler", VehicleModuleKind.CombinationCoupler,
                VehicleMountKind.Combination, 15, interfaceId: dockingInterface))
        ]);
        return new AncientRelicParticipant(player, isAi, build);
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
