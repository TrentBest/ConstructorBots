using ConstructorBots.Persistence;
using ConstructorBots.Simulation;

internal static class CorridorRouteGhostLedgerFileStoreAssertions
{
    public static void Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "constructorbots-ledger-store-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            VerifyCreateLoadAndStaleWriter(Path.Combine(root, "primary.json"));
            VerifyBackupRecovery(Path.Combine(root, "recovery.json"));
            VerifyBothCorruptFailClosed(Path.Combine(root, "corrupt.json"));
            VerifyCompetingWriters(Path.Combine(root, "concurrent.json"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void VerifyCreateLoadAndStaleWriter(string path)
    {
        var store = new FileCorridorRouteGhostLedgerStore(path);
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var digest = store.Create(ledger);
        var loaded = store.Load();
        Check(loaded.Exists && loaded.Snapshot is not null
            && loaded.Snapshot.DocumentDigest == digest
            && !loaded.Snapshot.RecoveredFromBackup
            && loaded.Snapshot.Ledger.RevisionHistory.Count == 2
            && CorridorRouteGhostLedgerCodec.Serialize(loaded.Snapshot.Ledger)
                == CorridorRouteGhostLedgerCodec.Serialize(ledger),
            "create/load preserves the complete validated ledger and exact document digest");

        Throws<InvalidOperationException>(() => store.Create(ledger),
            "create-only refuses to overwrite an existing document");
        Throws<InvalidOperationException>(() => store.CompareAndSave(ledger, "stale-digest"),
            "compare-and-save rejects a stale digest");

        var replacement = new CorridorRouteGhostCommitLedger(ledger.Current, ledger.CurrentIdentities);
        var nextDigest = store.CompareAndSave(replacement, digest);
        Check(nextDigest != digest, "compare-and-save commits a replacement document digest");
        var afterSave = store.Load();
        Check(afterSave.Snapshot?.DocumentDigest == nextDigest
            && afterSave.Snapshot.RecoveredFromBackup == false,
            "the replacement becomes the validated primary document");
    }

    private static void VerifyBackupRecovery(string path)
    {
        var store = new FileCorridorRouteGhostLedgerStore(path);
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var originalDigest = store.Create(ledger);
        var replacement = new CorridorRouteGhostCommitLedger(ledger.Current, ledger.CurrentIdentities);
        store.CompareAndSave(replacement, originalDigest);
        File.WriteAllText(path, "{corrupt-primary");

        var recovered = store.Load();
        Check(recovered.Exists && recovered.Snapshot is not null
            && recovered.Snapshot.RecoveredFromBackup
            && recovered.Snapshot.DocumentDigest == originalDigest
            && recovered.Snapshot.Ledger.RevisionHistory.Count == 2,
            "a corrupt primary is explicitly recovered from the validated known-good backup");
        Check(File.ReadAllText(path) == "{corrupt-primary",
            "recovery preserves corrupt primary bytes for diagnosis");
    }

    private static void VerifyBothCorruptFailClosed(string path)
    {
        var store = new FileCorridorRouteGhostLedgerStore(path);
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        store.Create(ledger);
        File.WriteAllText(path, "{corrupt-primary");
        File.WriteAllText(path + ".bak", "{corrupt-backup");
        Throws<InvalidDataException>(() => store.Load(),
            "corrupt primary and backup fail closed without an empty-ledger fallback");
    }

    private static void VerifyCompetingWriters(string path)
    {
        var store = new FileCorridorRouteGhostLedgerStore(path);
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var digest = store.Create(ledger);
        var replacement = new CorridorRouteGhostCommitLedger(ledger.Current, ledger.CurrentIdentities);
        var successes = 0;
        var stale = 0;

        Task RunWriter() => Task.Run(() =>
        {
            try
            {
                store.CompareAndSave(replacement, digest);
                Interlocked.Increment(ref successes);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref stale);
            }
        });

        Task.WaitAll(RunWriter(), RunWriter());
        Check(successes == 1 && stale == 1,
            "two writers using the same expected digest produce exactly one commit and one stale-writer rejection");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FAIL: " + message);
    }

    private static void Throws<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"FAIL: expected {typeof(TException).Name}: {message}");
    }
}
