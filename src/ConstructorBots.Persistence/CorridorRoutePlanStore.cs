using System.Text.Json;
using ConstructorBots.Simulation;

namespace ConstructorBots.Persistence;

/// <summary>
/// Stable player-facing metadata for a route plan. Geometry and revision history remain
/// exclusively in the existing CorridorRouteGhostCommitLedger document.
/// </summary>
public sealed record CorridorRoutePlanIdentity(
    string PlanId,
    string DisplayName,
    int SchemaVersion);

/// <summary>
/// A named plan handle over the authoritative route ledger and its current storage digest.
/// A handle is a host snapshot; callers must use the returned handle after each save.
/// </summary>
public sealed record CorridorRoutePlanSnapshot(
    string PlanId,
    string DisplayName,
    CorridorRouteGhostCommitLedger Ledger,
    string DocumentDigest,
    int LedgerSchemaVersion,
    bool RecoveredFromBackup);

public sealed record CorridorRoutePlanLoadResult(
    bool Exists,
    CorridorRoutePlanSnapshot? Snapshot);

/// <summary>
/// Host-side named-plan lifecycle. The small identity document contains no route geometry;
/// all route state and revision history are read and written through the existing ledger
/// codec and FileCorridorRouteGhostLedgerStore.
/// </summary>
public sealed class CorridorRoutePlanStore
{
    public const int CurrentIdentitySchemaVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _rootDirectory;

    public CorridorRoutePlanStore(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _rootDirectory = Path.GetFullPath(rootDirectory);
    }

    /// <summary>
    /// Creates a named plan without reserving cells or inventory, consuming materials,
    /// changing the world, or granting construction authority.
    /// </summary>
    public CorridorRoutePlanSnapshot Create(
        string planId,
        string displayName,
        CorridorRouteGhostCommitLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ValidatePlanId(planId);
        ValidateDisplayName(displayName);

        var directory = GetPlanDirectory(planId);
        Directory.CreateDirectory(directory);
        var identityPath = Path.Combine(directory, "identity.json");
        var identity = new CorridorRoutePlanIdentity(planId, displayName.Trim(), CurrentIdentitySchemaVersion);
        WriteIdentityCreateOnly(identityPath, identity);

        // If ledger creation fails, the identity remains as an explicit incomplete plan.
        // Resume fails closed rather than silently treating it as a new/empty plan.
        var store = CreateLedgerStore(planId);
        var digest = store.Create(ledger);
        return new CorridorRoutePlanSnapshot(
            identity.PlanId, identity.DisplayName, ledger, digest,
            CorridorRouteGhostLedgerCodec.CurrentSchemaVersion, false);
    }

    /// <summary>Loads identity and the exact validated ledger; incomplete/corrupt plans fail closed.</summary>
    public CorridorRoutePlanLoadResult Load(string planId)
    {
        ValidatePlanId(planId);
        var identityPath = GetIdentityPath(planId);
        if (!File.Exists(identityPath))
            return new CorridorRoutePlanLoadResult(false, null);

        var identity = ReadIdentity(identityPath, planId);
        var loaded = CreateLedgerStore(planId).Load();
        if (!loaded.Exists || loaded.Snapshot is null)
            throw new InvalidDataException("The named route plan identity exists, but its route ledger is missing.");

        return new CorridorRoutePlanLoadResult(true, new CorridorRoutePlanSnapshot(
            identity.PlanId,
            identity.DisplayName,
            loaded.Snapshot.Ledger,
            loaded.Snapshot.DocumentDigest,
            loaded.Snapshot.SchemaVersion,
            loaded.Snapshot.RecoveredFromBackup));
    }

    /// <summary>
    /// Persists an edited ledger only against the digest captured by this plan handle.
    /// The caller must retain the returned handle for subsequent saves.
    /// </summary>
    public CorridorRoutePlanSnapshot Save(CorridorRoutePlanSnapshot plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ValidatePlanId(plan.PlanId);
        ValidateDisplayName(plan.DisplayName);
        var identity = ReadIdentity(GetIdentityPath(plan.PlanId), plan.PlanId);
        if (!StringComparer.Ordinal.Equals(identity.DisplayName, plan.DisplayName))
            throw new InvalidOperationException("The named route plan identity changed; reload before saving.");

        var digest = CreateLedgerStore(plan.PlanId).CompareAndSave(plan.Ledger, plan.DocumentDigest);
        return plan with { DocumentDigest = digest, RecoveredFromBackup = false };
    }

    private FileCorridorRouteGhostLedgerStore CreateLedgerStore(string planId) =>
        new(Path.Combine(GetPlanDirectory(planId), "ledger.json"));

    private string GetPlanDirectory(string planId) => Path.Combine(_rootDirectory, planId);

    private string GetIdentityPath(string planId) =>
        Path.Combine(GetPlanDirectory(planId), "identity.json");

    private static void WriteIdentityCreateOnly(string path, CorridorRoutePlanIdentity identity)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(identity, JsonOptions);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            4096, FileOptions.WriteThrough);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static CorridorRoutePlanIdentity ReadIdentity(string path, string expectedPlanId)
    {
        var json = File.ReadAllText(path);
        var identity = JsonSerializer.Deserialize<CorridorRoutePlanIdentity>(json)
            ?? throw new InvalidDataException("The named route plan identity document is empty.");
        if (identity.SchemaVersion != CurrentIdentitySchemaVersion
            || !StringComparer.Ordinal.Equals(identity.PlanId, expectedPlanId))
            throw new InvalidDataException("The named route plan identity schema or plan ID is invalid.");
        ValidateDisplayName(identity.DisplayName);
        return identity;
    }

    private static void ValidatePlanId(string planId)
    {
        if (string.IsNullOrWhiteSpace(planId) || planId.Length > 64
            || !((planId[0] >= 'a' && planId[0] <= 'z') || (planId[0] >= '0' && planId[0] <= '9'))
            || planId.Any(character =>
                !((character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '-')))
            throw new ArgumentException("Plan IDs must be 1-64 lowercase ASCII letters/digits/hyphens and start with a letter or digit.", nameof(planId));
    }

    private static void ValidateDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 120
            || displayName.Any(char.IsControl))
            throw new ArgumentException("A plan display name of 1-120 printable characters is required.", nameof(displayName));
    }
}
