using ConstructorBots.Persistence;
using ConstructorBots.Simulation;

internal static class CorridorRoutePlanStoreAssertions
{
    public static void Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "constructorbots-named-plans-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new CorridorRoutePlanStore(root);
            var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
            Check(!store.Load("not-created").Exists, "an unknown plan ID is reported as missing without creating an empty ledger");
            var created = store.Create("north-basin-expansion", "North Basin Expansion", ledger);
            Check(created.PlanId == "north-basin-expansion"
                && created.DisplayName == "North Basin Expansion"
                && created.Ledger.RevisionHistory.Count == 2,
                "Keep as Plan creates stable identity metadata over the existing complete route ledger");

            var resumed = store.Load("north-basin-expansion");
            Check(resumed.Exists && resumed.Snapshot is not null
                && resumed.Snapshot.DisplayName == "North Basin Expansion"
                && resumed.Snapshot.Ledger.Current.Revision == 3
                && resumed.Snapshot.Ledger.RevisionHistory.Count == 2
                && resumed.Snapshot.DocumentDigest == created.DocumentDigest,
                "Resume restores the named plan and the full authoritative route revision chain");

            var saved = store.Save(resumed.Snapshot!);
            var afterSave = store.Load("north-basin-expansion");
            Check(saved.DocumentDigest == afterSave.Snapshot?.DocumentDigest
                && afterSave.Snapshot?.Ledger.RevisionHistory.Count == 2,
                "Save persists the existing ledger through its digest-checked host store without dropping history");

            Throws<IOException>(
                () => store.Create("north-basin-expansion", "Replacement Name", ledger),
                "a stable plan identity cannot be overwritten by another create");

            Throws<ArgumentException>(
                () => store.Create("invalid-name", " ", ledger),
                "blank display names are rejected before persistence");

            Throws<ArgumentException>(
                () => store.Create("../escape", "Invalid", ledger),
                "plan IDs cannot escape the configured plan root");

            var incompleteDirectory = Path.Combine(root, "incomplete-plan");
            Directory.CreateDirectory(incompleteDirectory);
            File.WriteAllText(Path.Combine(incompleteDirectory, "identity.json"),
                System.Text.Json.JsonSerializer.Serialize(new CorridorRoutePlanIdentity(
                    "incomplete-plan", "Incomplete Plan", CorridorRoutePlanStore.CurrentIdentitySchemaVersion)));
            Throws<InvalidDataException>(() => store.Load("incomplete-plan"),
                "an identity without its ledger is an incomplete plan, never an empty plan");

            var corruptDirectory = Path.Combine(root, "corrupt-plan");
            Directory.CreateDirectory(corruptDirectory);
            File.WriteAllText(Path.Combine(corruptDirectory, "identity.json"),
                System.Text.Json.JsonSerializer.Serialize(new CorridorRoutePlanIdentity(
                    "corrupt-plan", "Corrupt Plan", CorridorRoutePlanStore.CurrentIdentitySchemaVersion)));
            File.WriteAllText(Path.Combine(corruptDirectory, "ledger.json"), "{");
            Throws<InvalidDataException>(() => store.Load("corrupt-plan"),
                "a named plan with an invalid ledger fails closed");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<TException>(Action action, string message)
        where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(TException).Name}: {message}");
    }
}
