using System.Diagnostics;
using System.Reflection;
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
            VerifyCrossProcessCompetingWriters(Path.Combine(root, "cross-process.json"));
            VerifyInjectedFailures(root);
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
        var afterSave = store.Load();
        Check(nextDigest != digest && afterSave.Snapshot?.DocumentDigest == nextDigest
            && afterSave.Snapshot.RecoveredFromBackup == false,
            "compare-and-save commits a replacement document digest");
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
            "two in-process writers using one digest produce one commit and one stale rejection");
    }

    private static void VerifyCrossProcessCompetingWriters(string path)
    {
        var store = new FileCorridorRouteGhostLedgerStore(path);
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var digest = store.Create(ledger);
        var assemblyPath = Assembly.GetEntryAssembly()?.Location;
        if (string.IsNullOrWhiteSpace(assemblyPath))
            throw new InvalidOperationException("The assertion entry assembly path is unavailable for cross-process testing.");

        Process StartWriter()
        {
            var start = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.ArgumentList.Add(assemblyPath);
            start.ArgumentList.Add("--ledger-writer");
            start.ArgumentList.Add(path);
            start.ArgumentList.Add(digest);
            return Process.Start(start)
                ?? throw new InvalidOperationException("Could not start a competing ledger writer process.");
        }

        using var first = StartWriter();
        using var second = StartWriter();
        if (!first.WaitForExit(30000) || !second.WaitForExit(30000))
        {
            if (!first.HasExited) first.Kill(entireProcessTree: true);
            if (!second.HasExited) second.Kill(entireProcessTree: true);
            throw new TimeoutException("Cross-process ledger writers did not finish within 30 seconds.");
        }

        var firstOutput = first.StandardOutput.ReadToEnd();
        var firstError = first.StandardError.ReadToEnd();
        var secondOutput = second.StandardOutput.ReadToEnd();
        var secondError = second.StandardError.ReadToEnd();
        var exitCodes = new[] { first.ExitCode, second.ExitCode };
        var staleRejections = new[] { firstError, secondError }.Count(error =>
            error.Contains("Stale route-ghost ledger writer", StringComparison.Ordinal));
        Check(exitCodes.Count(code => code == 0) == 1
            && exitCodes.Count(code => code != 0) == 1
            && staleRejections == 1,
            $"independent writer processes produce exactly one commit and one stale-digest rejection; exit codes [{first.ExitCode}, {second.ExitCode}], stale rejections [{staleRejections}], stdout [{firstOutput} | {secondOutput}], stderr [{firstError} | {secondError}]");
        var final = new FileCorridorRouteGhostLedgerStore(path).Load();
        Check(final.Snapshot is { RecoveredFromBackup: false },
            "cross-process writer contention leaves a valid primary ledger");
    }

    private static void VerifyInjectedFailures(string root)
    {
        VerifyFailure(root, "before-temp", FailurePoint.BeforeTemporaryFileCreation);
        VerifyFailure(root, "partial-write", FailurePoint.PartialWrite);
        VerifyFailure(root, "after-flush", FailurePoint.AfterFlush);
        VerifyFailure(root, "backup-move", FailurePoint.BackupReplacement);
        VerifyFailure(root, "primary-move", FailurePoint.PrimaryReplacement);
        VerifyRecoveredPrimaryReplacementFailure(root);
    }

    private static void VerifyFailure(string root, string name, FailurePoint failurePoint)
    {
        var path = Path.Combine(root, name + ".json");
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var originalDigest = new FileCorridorRouteGhostLedgerStore(path).Create(ledger);
        var operations = new FaultInjectingFileOperations(path, failurePoint);
        var store = new FileCorridorRouteGhostLedgerStore(path, operations);
        var replacement = new CorridorRouteGhostCommitLedger(ledger.Current, ledger.CurrentIdentities);

        Throws<IOException>(() => store.CompareAndSave(replacement, originalDigest),
            $"{failurePoint} is surfaced as a failed save");
        var loaded = new FileCorridorRouteGhostLedgerStore(path).Load();
        Check(loaded.Snapshot?.DocumentDigest == originalDigest
            && !loaded.Snapshot.RecoveredFromBackup,
            $"{failurePoint} leaves the last committed primary readable");
        Check(!Directory.EnumerateFiles(root, $".{Path.GetFileName(path)}.*.tmp").Any(),
            $"{failurePoint} does not leave an orphan temporary file treated as committed data");
    }

    private static void VerifyRecoveredPrimaryReplacementFailure(string root)
    {
        var path = Path.Combine(root, "recovered-primary-move.json");
        var ledger = CorridorRouteGhostLedgerCodecAssertions.CreateTwoRevisionLedger();
        var initial = new FileCorridorRouteGhostLedgerStore(path);
        var digest = initial.Create(ledger);
        var replacement = new CorridorRouteGhostCommitLedger(ledger.Current, ledger.CurrentIdentities);
        initial.CompareAndSave(replacement, digest);
        File.WriteAllText(path, "{diagnostic-corruption");

        var recovered = new FileCorridorRouteGhostLedgerStore(path).Load();
        Check(recovered.Snapshot is { RecoveredFromBackup: true },
            "precondition: corrupt primary is recovered from its known-good backup");

        var operations = new FaultInjectingFileOperations(path, FailurePoint.PrimaryReplacement);
        var store = new FileCorridorRouteGhostLedgerStore(path, operations);
        Throws<IOException>(() => store.CompareAndSave(replacement, recovered.Snapshot!.DocumentDigest),
            "primary replacement failure after backup recovery is surfaced");
        var afterFailure = new FileCorridorRouteGhostLedgerStore(path).Load();
        Check(afterFailure.Snapshot is { RecoveredFromBackup: true }
            && afterFailure.Snapshot.DocumentDigest == digest
            && File.ReadAllText(path) == "{diagnostic-corruption",
            "failed repair preserves the known-good backup and original corrupt primary bytes");
    }

    private enum FailurePoint
    {
        BeforeTemporaryFileCreation,
        PartialWrite,
        AfterFlush,
        BackupReplacement,
        PrimaryReplacement
    }

    private sealed class FaultInjectingFileOperations(
        string primaryPath,
        FailurePoint failurePoint) : ICorridorRouteGhostLedgerFileOperations
    {
        private readonly PhysicalCorridorRouteGhostLedgerFileOperations _physical = new();
        private bool _failureInjected;

        public bool Exists(string path) => _physical.Exists(path);
        public byte[] ReadAllBytes(string path) => _physical.ReadAllBytes(path);
        public void CreateDirectory(string path) => _physical.CreateDirectory(path);
        public FileStream OpenLock(string path) => _physical.OpenLock(path);

        public void WriteAndFlushNewFile(string path, byte[] bytes)
        {
            var temporaryName = Path.GetFileName(path);
            var primaryPrefix = "." + Path.GetFileName(primaryPath) + ".";
            var backupPrefix = primaryPrefix + "bak.";
            var isPrimaryCandidate = temporaryName.StartsWith(primaryPrefix, StringComparison.Ordinal)
                && !temporaryName.StartsWith(backupPrefix, StringComparison.Ordinal);
            if (!_failureInjected && isPrimaryCandidate
                && failurePoint == FailurePoint.BeforeTemporaryFileCreation)
            {
                _failureInjected = true;
                throw new IOException("Injected failure before temporary-file creation.");
            }

            if (!_failureInjected && isPrimaryCandidate && failurePoint == FailurePoint.PartialWrite)
            {
                _failureInjected = true;
                using var partial = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                partial.Write(bytes, 0, Math.Max(1, bytes.Length / 2));
                partial.Flush(flushToDisk: true);
                throw new IOException("Injected failure during partial write.");
            }

            _physical.WriteAndFlushNewFile(path, bytes);
            if (!_failureInjected && isPrimaryCandidate && failurePoint == FailurePoint.AfterFlush)
            {
                _failureInjected = true;
                throw new IOException("Injected failure after flush and before replacement.");
            }
        }

        public void MoveFile(string sourcePath, string destinationPath, bool overwrite)
        {
            if (!_failureInjected && failurePoint == FailurePoint.BackupReplacement
                && StringComparer.Ordinal.Equals(destinationPath, primaryPath + ".bak"))
            {
                _failureInjected = true;
                throw new IOException("Injected backup replacement failure.");
            }

            if (!_failureInjected && failurePoint == FailurePoint.PrimaryReplacement
                && StringComparer.Ordinal.Equals(destinationPath, primaryPath))
            {
                _failureInjected = true;
                throw new IOException("Injected primary replacement failure.");
            }

            _physical.MoveFile(sourcePath, destinationPath, overwrite);
        }

        public void DeleteFile(string path) => _physical.DeleteFile(path);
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
