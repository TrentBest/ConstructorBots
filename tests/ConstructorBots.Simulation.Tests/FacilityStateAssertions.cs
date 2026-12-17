namespace ConstructorBots.Simulation.Tests;

internal static class FacilityStateAssertions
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
        var stock = new Inventory(capacity: 40);
        stock.Add(ResourceKind.RawOre, 12);
        stock.Add(ResourceKind.RefinedAlloy, 5);
        var facility = new Facility("refinery-west", "node-7", FacilityKind.Refinery, stock);

        var state = facility.CaptureState();
        Check(state.SchemaVersion == 1
            && state.Id == facility.Id
            && state.NodeId == facility.NodeId
            && state.Kind == facility.Kind,
            "facility state preserves stable identity, node binding, and facility kind");

        var restored = Facility.RestoreState(state);
        var roundTrip = restored.CaptureState();
        Check(roundTrip.SchemaVersion == state.SchemaVersion
            && roundTrip.Id == state.Id
            && roundTrip.NodeId == state.NodeId
            && roundTrip.Kind == state.Kind
            && roundTrip.Stock.SchemaVersion == state.Stock.SchemaVersion
            && roundTrip.Stock.Capacity == state.Stock.Capacity
            && roundTrip.Stock.Items.SequenceEqual(state.Stock.Items),
            "facility identity and stock round-trip deterministically");

        Throws<ArgumentException>(() => Facility.RestoreState(state with { SchemaVersion = 2 }),
            "unknown facility schemas fail closed");
        Throws<ArgumentException>(() => Facility.RestoreState(state with { Id = " " }),
            "blank facility IDs are rejected");
        Throws<ArgumentException>(() => Facility.RestoreState(state with { NodeId = "" }),
            "blank facility node IDs are rejected");
        Throws<ArgumentException>(() => Facility.RestoreState(state with { Kind = (FacilityKind)999 }),
            "unknown facility kinds are rejected");
        Throws<ArgumentException>(() => Facility.RestoreState(state with { Stock = null! }),
            "missing stock state is rejected");
    }
}
