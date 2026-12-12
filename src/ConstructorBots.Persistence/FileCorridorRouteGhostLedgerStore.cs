using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ConstructorBots.Simulation;

namespace ConstructorBots.Persistence;

/// <summary>File operations used by the host-side route-ghost ledger adapter.</summary>
/// <remarks>
/// This seam keeps storage policy testable against real files while allowing deterministic
/// failure injection at write/flush and replacement boundaries.
/// </remarks>
public interface ICorridorRouteGhostLedgerFileOperations
{
    bool Exists(string path);
    byte[] ReadAllBytes(string path);
    void CreateDirectory(string path);
    FileStream OpenLock(string path);
    void WriteAndFlushNewFile(string path, byte[] bytes);
    void MoveFile(string sourcePath, string destinationPath, bool overwrite);
    void DeleteFile(string path);
}

/// <summary>Default local-filesystem implementation of the ledger file-operation seam.</summary>
public sealed class PhysicalCorridorRouteGhostLedgerFileOperations : ICorridorRouteGhostLedgerFileOperations
{
    public bool Exists(string path) => File.Exists(path);
    public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public FileStream OpenLock(string path) =>
        new(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    public void WriteAndFlushNewFile(string path, byte[] bytes)
    {
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            options: FileOptions.WriteThrough);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    public void MoveFile(string sourcePath, string destinationPath, bool overwrite) =>
        File.Move(sourcePath, destinationPath, overwrite);

    public void DeleteFile(string path) => File.Delete(path);
}

/// <summary>
/// Result of loading a route-ghost ledger from host storage. A missing document is
/// represented explicitly and is never replaced with an implicit empty ledger.
/// </summary>
public sealed record CorridorRouteGhostLedgerLoadResult(
    bool Exists,
    CorridorRouteGhostLedgerStorageSnapshot? Snapshot);

/// <summary>
/// Validated ledger plus the digest of the exact bytes from which it was reconstructed.
/// RecoveredFromBackup is true when the primary was absent or invalid and the backup
/// supplied the validated document.
/// </summary>
public sealed record CorridorRouteGhostLedgerStorageSnapshot(
    CorridorRouteGhostCommitLedger Ledger,
    string DocumentDigest,
    int SchemaVersion,
    bool RecoveredFromBackup);

/// <summary>
/// Single-host filesystem adapter for the route-ghost ledger codec. Writers coordinate
/// through an exclusive lock file, compare the expected digest while holding that lock,
/// and replace files using same-directory rename. Atomicity and durability remain subject
/// to the guarantees of the host filesystem; this is not distributed storage.
/// </summary>
public sealed class FileCorridorRouteGhostLedgerStore
{
    private readonly string _primaryPath;
    private readonly string _backupPath;
    private readonly string _lockPath;
    private readonly ICorridorRouteGhostLedgerFileOperations _files;

    public FileCorridorRouteGhostLedgerStore(string primaryPath)
        : this(primaryPath, new PhysicalCorridorRouteGhostLedgerFileOperations())
    {
    }

    public FileCorridorRouteGhostLedgerStore(
        string primaryPath,
        ICorridorRouteGhostLedgerFileOperations fileOperations)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(primaryPath);
        ArgumentNullException.ThrowIfNull(fileOperations);
        _primaryPath = Path.GetFullPath(primaryPath);
        _backupPath = _primaryPath + ".bak";
        _lockPath = _primaryPath + ".lock";
        _files = fileOperations;
    }

    /// <summary>Loads the primary, or explicitly reports recovery from the backup.</summary>
    public CorridorRouteGhostLedgerLoadResult Load()
    {
        using var coordination = AcquireCoordinationLock();
        return LoadUnderLock();
    }

    /// <summary>
    /// Creates the first document only when neither primary nor backup exists.
    /// Returns the SHA-256 digest of the committed UTF-8 document.
    /// </summary>
    public string Create(CorridorRouteGhostCommitLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        using var coordination = AcquireCoordinationLock();
        if (_files.Exists(_primaryPath) || _files.Exists(_backupPath))
            throw new InvalidOperationException("A route-ghost ledger document already exists; create-only will not overwrite it.");

        var bytes = new UTF8Encoding(false, true).GetBytes(CorridorRouteGhostLedgerCodec.Serialize(ledger));
        WriteAtomically(_primaryPath, bytes);
        return Digest(bytes);
    }

    /// <summary>
    /// Saves only when expectedCurrentDigest matches the validated current document.
    /// The digest check, backup preservation, and primary replacement occur under one
    /// exclusive host lock. A stale writer is rejected rather than silently winning.
    /// </summary>
    public string CompareAndSave(
        CorridorRouteGhostCommitLedger ledger,
        string expectedCurrentDigest)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedCurrentDigest);

        using var coordination = AcquireCoordinationLock();
        var current = LoadUnderLock();
        if (!current.Exists || current.Snapshot is null)
            throw new InvalidOperationException("Cannot update a route-ghost ledger that does not exist.");

        if (!StringComparer.Ordinal.Equals(current.Snapshot.DocumentDigest, expectedCurrentDigest))
            throw new InvalidOperationException("Stale route-ghost ledger writer: the stored document digest has changed.");

        var candidateBytes = new UTF8Encoding(false, true).GetBytes(CorridorRouteGhostLedgerCodec.Serialize(ledger));

        // If the primary was valid, rotate its exact validated bytes into the backup.
        // If recovery already selected the backup, leave those known-good bytes intact;
        // never replace them with the corrupt primary.
        if (!current.Snapshot.RecoveredFromBackup)
        {
            var previousBytes = _files.ReadAllBytes(_primaryPath);
            WriteAtomically(_backupPath, previousBytes);
        }

        WriteAtomically(_primaryPath, candidateBytes);
        return Digest(candidateBytes);
    }

    private CorridorRouteGhostLedgerLoadResult LoadUnderLock()
    {
        var primary = TryRead(_primaryPath);
        if (primary.IsValid)
            return Found(primary, recovered: false);

        var backup = TryRead(_backupPath);
        if (backup.IsValid)
            return Found(backup, recovered: true);

        if (!primary.Exists && !backup.Exists)
            return new CorridorRouteGhostLedgerLoadResult(false, null);

        var primaryFailure = primary.Failure?.Message ?? "primary document is absent";
        var backupFailure = backup.Failure?.Message ?? "backup document is absent";
        throw new InvalidDataException(
            $"No valid route-ghost ledger document could be reconstructed. Primary: {primaryFailure}. Backup: {backupFailure}.",
            primary.Failure ?? backup.Failure);
    }

    private CorridorRouteGhostLedgerLoadResult Found(ReadAttempt attempt, bool recovered)
    {
        var bytes = attempt.Bytes!;
        return new CorridorRouteGhostLedgerLoadResult(
            true,
            new CorridorRouteGhostLedgerStorageSnapshot(
                attempt.Ledger!,
                Digest(bytes),
                CorridorRouteGhostLedgerCodec.CurrentSchemaVersion,
                recovered));
    }

    private ReadAttempt TryRead(string path)
    {
        if (!_files.Exists(path))
            return ReadAttempt.Missing;

        var bytes = _files.ReadAllBytes(path);
        try
        {
            var json = new UTF8Encoding(false, true).GetString(bytes);
            var ledger = CorridorRouteGhostLedgerCodec.Deserialize(json);
            return new ReadAttempt(true, bytes, ledger, null);
        }
        catch (Exception exception) when (
            exception is JsonException
            or InvalidDataException
            or ArgumentException
            or InvalidOperationException
            or FormatException
            or OverflowException)
        {
            return new ReadAttempt(true, bytes, null, exception);
        }
    }

    private IDisposable AcquireCoordinationLock()
    {
        var directory = Path.GetDirectoryName(_primaryPath)!;
        _files.CreateDirectory(directory);

        // FileShare.None alone is not a sufficient cross-process exclusion primitive
        // on every supported Unix host. A named OS mutex supplies the process boundary;
        // the sibling lock file remains as an inspectable coordination artifact.
        var mutexIdentity = Convert.ToHexString(
            SHA256.HashData(new UTF8Encoding(false, true).GetBytes(_primaryPath)));
        var mutex = new Mutex(initiallyOwned: false, name: "ConstructorBots.RouteGhostLedger." + mutexIdentity);
        var acquired = false;
        try
        {
            for (var attempt = 0; attempt < 200; attempt++)
            {
                try
                {
                    acquired = mutex.WaitOne(TimeSpan.FromMilliseconds(10));
                }
                catch (AbandonedMutexException)
                {
                    // The previous owner exited without releasing. WaitOne transfers
                    // ownership to this process, so the ledger can be revalidated safely.
                    acquired = true;
                }

                if (acquired)
                    break;
            }

            if (!acquired)
                throw new IOException("Timed out waiting for the route-ghost ledger coordination mutex.");

            var lockFile = _files.OpenLock(_lockPath);
            return new CoordinationLease(mutex, lockFile);
        }
        catch
        {
            if (acquired)
                mutex.ReleaseMutex();
            mutex.Dispose();
            throw;
        }
    }

    private sealed class CoordinationLease(Mutex mutex, FileStream lockFile) : IDisposable
    {
        public void Dispose()
        {
            lockFile.Dispose();
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }

    private void WriteAtomically(string destinationPath, byte[] bytes)
    {
        var directory = Path.GetDirectoryName(destinationPath)!;
        _files.CreateDirectory(directory);
        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(destinationPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            _files.WriteAndFlushNewFile(temporaryPath, bytes);
            // Same-directory rename avoids exposing a partially written destination.
            // Exact atomicity and crash behavior remain filesystem/platform dependent.
            _files.MoveFile(temporaryPath, destinationPath, overwrite: true);
        }
        finally
        {
            if (_files.Exists(temporaryPath))
                _files.DeleteFile(temporaryPath);
        }
    }

    private static string Digest(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes));

    private sealed record ReadAttempt(
        bool Exists,
        byte[]? Bytes,
        CorridorRouteGhostCommitLedger? Ledger,
        Exception? Failure)
    {
        public bool IsValid => Ledger is not null;
        public static ReadAttempt Missing { get; } = new(false, null, null, null);
    }
}
