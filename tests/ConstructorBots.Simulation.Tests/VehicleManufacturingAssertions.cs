using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class VehicleManufacturingAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("vehicle-factory-node", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("vehicle-yard-node", 1, 0));
        simulation.Tracks.Add(new TrackSegment("factory-yard-road", "vehicle-factory-node", "vehicle-yard-node", 1));
        var stock = new Inventory();
        stock.Add(ResourceKind.RawOre, 4);
        stock.Add(ResourceKind.BridgeKit, 2);
        Throws<ArgumentNullException>(() => simulation.VehicleManufacturing.RegisterFactory(
            new VehicleManufacturingFactory("null-stock-factory", "vehicle-factory-node", null!)));
        Throws<InvalidOperationException>(() => simulation.VehicleManufacturing.RegisterFactory(
            new VehicleManufacturingFactory("unbound-factory", "missing-node", new Inventory())));
        simulation.VehicleManufacturing.RegisterFactory(
            new VehicleManufacturingFactory("vehicle-factory", "vehicle-factory-node", stock));
        Throws<NotSupportedException>(() =>
            ((IDictionary<string, VehicleManufacturingFactory>)simulation.VehicleManufacturing.Factories)
            .Add("bypass-factory", new VehicleManufacturingFactory("bypass-factory", "vehicle-factory-node", stock)));

        var chassis = new VehicleChassisArchitecture(
            "manufacturing-hauler-chassis", 15, 4, 60,
            new VehicleLocomotionProfile(LocomotionMode.Wheels, 4, TravelEnvironment.Road),
            [
                new VehicleMountPoint("locomotion", VehicleMountKind.Locomotion, 20, [VehicleModuleKind.WheelSet]),
                new VehicleMountPoint("powertrain", VehicleMountKind.Powertrain, 20, [VehicleModuleKind.Engine]),
                new VehicleMountPoint("drill", VehicleMountKind.Transactor, 8, [VehicleModuleKind.Drill]),
                new VehicleMountPoint("cargo", VehicleMountKind.Transactor, 8, [VehicleModuleKind.CargoManipulator]),
                new VehicleMountPoint("hand", VehicleMountKind.Transactor, 8, [VehicleModuleKind.MechanicalHand])
            ]);
        var modules = new VehicleMountedModule[]
        {
            new("locomotion", new VehicleModuleDefinition("wheel-set", VehicleModuleKind.WheelSet, VehicleMountKind.Locomotion, 8)),
            new("powertrain", new VehicleModuleDefinition("hauler-engine", VehicleModuleKind.Engine, VehicleMountKind.Powertrain, 16, propulsionContribution: 24)),
            new("drill", new VehicleModuleDefinition("mine-drill", VehicleModuleKind.Drill, VehicleMountKind.Transactor, 5, transactor: VehicleTransactorKind.Drill)),
            new("cargo", new VehicleModuleDefinition("cargo-manipulator", VehicleModuleKind.CargoManipulator, VehicleMountKind.Transactor, 5, transactor: VehicleTransactorKind.CargoManipulator)),
            new("hand", new VehicleModuleDefinition("mechanical-hand", VehicleModuleKind.MechanicalHand, VehicleMountKind.Transactor, 5, transactor: VehicleTransactorKind.MechanicalHand))
        };
        var recipe = new VehicleManufacturingRecipe(
            "mine-hauler-v1", chassis, modules,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2, [ResourceKind.BridgeKit] = 1 },
            WorkRequired: 3, BatteryCapacity: 30, Role: VehicleRole.Transfer);
        Throws<ArgumentException>(() => simulation.VehicleManufacturing.RegisterRecipe(
            recipe with { Role = (VehicleRole)999 }));
        simulation.VehicleManufacturing.RegisterRecipe(recipe);
        Throws<NotSupportedException>(() =>
            ((IDictionary<string, VehicleManufacturingRecipe>)simulation.VehicleManufacturing.Recipes)
            .Add("bypass-recipe", recipe with { Id = "bypass-recipe" }));
        var insufficient = new Inventory();
        insufficient.Add(ResourceKind.RawOre, 1);
        var failedSimulation = new Simulation();
        failedSimulation.Tracks.AddNode(new TrackNode("short-node", 0, 0));
        failedSimulation.VehicleManufacturing.RegisterFactory(
            new VehicleManufacturingFactory("short-factory", "short-node", insufficient));
        failedSimulation.VehicleManufacturing.RegisterRecipe(new VehicleManufacturingRecipe(
            "mine-hauler-v1", chassis, modules,
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 2, [ResourceKind.BridgeKit] = 1 },
            WorkRequired: 3, BatteryCapacity: 30, Role: VehicleRole.Transfer));
        modules[0] = modules[1];
        ((Dictionary<ResourceKind, int>)recipe.MaterialCost)[ResourceKind.RawOre] = 99;
        var registeredRecipe = simulation.VehicleManufacturing.Recipes["mine-hauler-v1"];
        Equal("locomotion", registeredRecipe.Modules[0].MountPointId,
            "recipe registration snapshots caller-owned module collections");
        Equal(2, registeredRecipe.MaterialCost[ResourceKind.RawOre],
            "recipe registration snapshots caller-owned material-cost dictionaries");
        Equal(1, registeredRecipe.MaterialCost[ResourceKind.BridgeKit],
            "recipe registration preserves the complete registered material manifest");

        Throws<InvalidOperationException>(() => failedSimulation.VehicleManufacturing.CreateOrder(
            "short-order", "short-factory", "short-hauler", "mine-hauler-v1"));
        Equal(1, insufficient[ResourceKind.RawOre], "shortage leaves all factory stock untouched");

        var order = simulation.VehicleManufacturing.CreateOrder(
            "mine-hauler-order", "vehicle-factory", "factory-built-hauler", "mine-hauler-v1");
        Equal(2, stock[ResourceKind.RawOre], "order atomically commits raw ore");
        Equal(1, stock[ResourceKind.BridgeKit], "order atomically commits bridge kit");
        Equal(VehicleManufacturingOrderState.InProgress, order.State, "new order starts in progress");

        var first = simulation.VehicleManufacturing.Advance(order.Id, "work-1", 1);
        var replay = simulation.VehicleManufacturing.Advance(order.Id, "work-1", 1);
        Equal(1, first.WorkCompleted, "first work operation advances once");
        Equal(1, replay.WorkCompleted, "identical work replay is idempotent");
        Throws<InvalidOperationException>(() => simulation.VehicleManufacturing.Advance(order.Id, "work-1", 2));
        Equal(2, simulation.VehicleManufacturing.Advance(order.Id, "work-2", 1).WorkCompleted, "second work operation advances");
        var completed = simulation.VehicleManufacturing.Advance(order.Id, "work-3", 1);
        Equal(VehicleManufacturingOrderState.Complete, completed.State, "final work completes the order");
        True(ReferenceEquals(order.Architecture, completed.Architecture),
            "order progression retains the exact canonical architecture validated at recipe registration");
        True(simulation.Vehicles.TryGetValue("factory-built-hauler", out var vehicle), "completed order registers exact vehicle identity");
        True(vehicle is not null && !vehicle.IsCommissioned, "manufactured vehicle remains uncommissioned");
        Throws<InvalidOperationException>(() => simulation.Move("factory-built-hauler", Array.Empty<string>()));
        Throws<InvalidOperationException>(() => simulation.Move("factory-built-hauler", ["factory-yard-road"]));
        Equal("vehicle-factory-node", vehicle!.NodeId,
            "uncommissioned vehicle cannot traverse a valid road before commissioning");
        True(vehicle is not null && (vehicle.Tools & (VehicleTool.MiningDrill | VehicleTool.CargoHandling | VehicleTool.HandCollection))
            == (VehicleTool.MiningDrill | VehicleTool.CargoHandling | VehicleTool.HandCollection),
            "drill, cargo, and hand-collection runtime tools derive from typed architecture transactors");
        Equal(3, simulation.VehicleManufacturing.Advance(order.Id, "work-3", 1).WorkCompleted,
            "completion operation replay returns original result");

        var overflowOrder = simulation.VehicleManufacturing.CreateOrder(
            "large-work-order", "vehicle-factory", "large-work-hauler", "mine-hauler-v1");
        Equal(1, simulation.VehicleManufacturing.Advance(overflowOrder.Id, "small-work", 1).WorkCompleted,
            "large-work regression begins from partial progress");
        var largeGrant = simulation.VehicleManufacturing.Advance(overflowOrder.Id, "large-work", int.MaxValue);
        Equal(3, largeGrant.WorkCompleted, "large valid work grant caps at required work without overflow");
        Equal(VehicleManufacturingOrderState.Complete, largeGrant.State,
            "large valid work grant completes the manufacturing order");
        True(simulation.Vehicles.TryGetValue("large-work-hauler", out var largeWorkVehicle)
            && largeWorkVehicle is not null && !largeWorkVehicle.IsCommissioned,
            "overflow-safe manufacturing still requires commissioning");

        AssertDomainManufacturing(
            VehicleDomain.Air,
            new VehicleLocomotionProfile(LocomotionMode.Flight, 1, TravelEnvironment.Air),
            VehicleModuleKind.FlightSystem,
            "air-factory-node");
        AssertDomainManufacturing(
            VehicleDomain.Water,
            new VehicleLocomotionProfile(LocomotionMode.Buoyancy, 1, TravelEnvironment.Water),
            VehicleModuleKind.FloatSystem,
            "water-factory-node");
    }

    private static void AssertDomainManufacturing(
        VehicleDomain domain,
        VehicleLocomotionProfile locomotion,
        VehicleModuleKind mobilityModuleKind,
        string nodeId)
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode(nodeId, 0, 0));
        var stock = new Inventory();
        stock.Add(ResourceKind.RawOre, 1);
        simulation.VehicleManufacturing.RegisterFactory(new VehicleManufacturingFactory(
            $"{domain}-factory", nodeId, stock));

        var chassis = new VehicleChassisArchitecture(
            $"{domain}-chassis", 5, 1, 30, locomotion,
            [
                new VehicleMountPoint("mobility", VehicleMountKind.Locomotion, 10, [mobilityModuleKind]),
                new VehicleMountPoint("powertrain", VehicleMountKind.Powertrain, 10, [VehicleModuleKind.Engine])
            ]);
        var recipe = new VehicleManufacturingRecipe(
            $"{domain}-recipe", chassis,
            [
                new VehicleMountedModule("mobility",
                    new VehicleModuleDefinition($"{domain}-mobility", mobilityModuleKind, VehicleMountKind.Locomotion, 4)),
                new VehicleMountedModule("powertrain",
                    new VehicleModuleDefinition($"{domain}-engine", VehicleModuleKind.Engine, VehicleMountKind.Powertrain, 4, propulsionContribution: 10))
            ],
            new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 },
            WorkRequired: 1, BatteryCapacity: 10);
        simulation.VehicleManufacturing.RegisterRecipe(recipe);
        Throws<InvalidOperationException>(() => simulation.VehicleManufacturing.CreateOrder(
            $"{domain}-unbound-order", $"{domain}-factory", $"{domain}-unbound-vehicle", $"{domain}-recipe"));
        Equal(1, stock[ResourceKind.RawOre],
            $"{domain} factory/domain mismatch is rejected before material commitment");
        if (domain == VehicleDomain.Air)
            simulation.AirRoutes.AddWaypoint(new AirWaypoint(nodeId, 0, 0, 100));
        else
            simulation.WaterRoutes.AddWaypoint(new WaterWaypoint(nodeId, 0, 0, 10));
        var order = simulation.VehicleManufacturing.CreateOrder(
            $"{domain}-order", $"{domain}-factory", $"{domain}-vehicle", $"{domain}-recipe");
        var completed = simulation.VehicleManufacturing.Advance(order.Id, $"{domain}-work");
        Equal(VehicleManufacturingOrderState.Complete, completed.State,
            $"{domain} architecture completes its manufacturing order");
        if (domain == VehicleDomain.Air)
            ThrowsContaining<InvalidOperationException>(() => simulation.MoveAir($"{domain}-vehicle", ["missing-air-corridor"]), "commission");
        else
            ThrowsContaining<InvalidOperationException>(() => simulation.MoveWater($"{domain}-vehicle", ["missing-waterway"]), "commission");
    }

    private static void True(bool value, string message)
    {
        if (!value) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"FAIL: {message}; expected {expected}, received {actual}.");
    }

    private static void ThrowsContaining<T>(Action action, string expectedText) where T : Exception
    {
        try { action(); }
        catch (T exception)
        {
            if (exception.Message.Contains(expectedText, StringComparison.OrdinalIgnoreCase)) return;
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name} containing '{expectedText}', received '{exception.Message}'.");
        }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}.");
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}.");
    }
}
