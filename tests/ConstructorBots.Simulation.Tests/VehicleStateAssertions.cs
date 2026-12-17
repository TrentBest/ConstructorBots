namespace ConstructorBots.Simulation.Tests;

internal static class VehicleStateAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }

    public static void Run()
    {
        var cargo = new Inventory(capacity: 18);
        cargo.Add(ResourceKind.RawOre, 6);
        cargo.Add(ResourceKind.BridgeKit, 2);
        var state = new VehicleState(
            SchemaVersion: 1,
            Id: "hauler-17",
            Role: VehicleRole.Transfer,
            Tools: VehicleTool.CargoHandling | VehicleTool.MiningDrill,
            NodeId: "node-9",
            BatteryCapacity: 120,
            Energy: 37,
            CargoCapacity: 18,
            Cargo: cargo.CaptureState(),
            IsCommissioned: true);

        var restored = Vehicle.RestoreState(state);
        var roundTrip = restored.CaptureState();
        Check(roundTrip.SchemaVersion == state.SchemaVersion
            && roundTrip.Id == state.Id
            && roundTrip.Role == state.Role
            && roundTrip.Tools == state.Tools
            && roundTrip.NodeId == state.NodeId
            && roundTrip.BatteryCapacity == state.BatteryCapacity
            && roundTrip.Energy == state.Energy
            && roundTrip.CargoCapacity == state.CargoCapacity
            && roundTrip.IsCommissioned == state.IsCommissioned
            && roundTrip.Cargo.Capacity == state.Cargo.Capacity
            && roundTrip.Cargo.Items.SequenceEqual(state.Cargo.Items),
            "vehicle-local identity, role, tools, node, energy, commissioning, and cargo round-trip");

        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { SchemaVersion = 99 }),
            "unknown vehicle schemas fail closed");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { Id = "" }),
            "blank vehicle IDs are rejected");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { Role = (VehicleRole)999 }),
            "unknown vehicle roles are rejected");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { Tools = (VehicleTool)128 }),
            "unknown vehicle tool flags are rejected");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { Energy = -1 }),
            "negative energy is rejected");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { Energy = 121 }),
            "energy above battery capacity is rejected");
        Throws<ArgumentException>(() => Vehicle.RestoreState(state with { CargoCapacity = 19 }),
            "vehicle and inventory cargo capacities must agree");
    }
}
