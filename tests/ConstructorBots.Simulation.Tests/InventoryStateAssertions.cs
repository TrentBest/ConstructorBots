namespace ConstructorBots.Simulation.Tests;

internal static class InventoryStateAssertions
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
        var inventory = new Inventory(capacity: 9);
        inventory.Add(ResourceKind.RefinedAlloy, 2);
        inventory.Add(ResourceKind.RawOre, 4);
        inventory.Add(ResourceKind.BridgeKit, 1);

        var state = inventory.CaptureState();
        Check(state.SchemaVersion == 1 && state.Capacity == 9,
            "inventory state preserves its explicit schema and bounded capacity");
        Check(state.Items.Select(item => item.Resource).SequenceEqual(
                [ResourceKind.RawOre, ResourceKind.RefinedAlloy, ResourceKind.BridgeKit]),
            "inventory capture uses canonical resource-enum ordering");
        var restored = Inventory.RestoreState(state);
        var roundTrip = restored.CaptureState();
        Check(roundTrip.SchemaVersion == state.SchemaVersion
            && roundTrip.Capacity == state.Capacity
            && roundTrip.Items.SequenceEqual(state.Items),
            "inventory contents and capacity round-trip deterministically");

        var unbounded = new Inventory();
        unbounded.Add(ResourceKind.RawOre, 3);
        var unboundedRestored = Inventory.RestoreState(unbounded.CaptureState());
        Check(unboundedRestored.Capacity is null
            && unboundedRestored[ResourceKind.RawOre] == 3,
            "unbounded inventory remains unbounded after restoration");

        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { SchemaVersion = 99 }),
            "unknown inventory schemas fail closed");
        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { Capacity = 0 }),
            "zero capacity is rejected in persisted state");
        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { Items = [new InventoryLineState(ResourceKind.RawOre, 0)] }),
            "zero-quantity inventory lines are rejected");
        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { Items = [new InventoryLineState(ResourceKind.RawOre, 1), new InventoryLineState(ResourceKind.RawOre, 2)] }),
            "duplicate resource lines are rejected");
        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { Items = [new InventoryLineState((ResourceKind)999, 1)] }),
            "unknown resource kinds are rejected");
        Throws<InvalidOperationException>(() => Inventory.RestoreState(
            state with { Items = [new InventoryLineState(ResourceKind.RawOre, 9), new InventoryLineState(ResourceKind.RefinedAlloy, 1)] }),
            "aggregate contents exceeding bounded capacity are rejected");
        Throws<ArgumentException>(() => Inventory.RestoreState(
            state with { Items = [new InventoryLineState(ResourceKind.RefinedAlloy, 1), new InventoryLineState(ResourceKind.RawOre, 1)] }),
            "noncanonical inventory line order is rejected");
    }
}
