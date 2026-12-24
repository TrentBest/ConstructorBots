using ConstructorBots.Simulation;

namespace ConstructorBots.Experience;

/// <summary>
/// Browser/host-neutral named route-plan metadata. Route geometry and revision history
/// remain exclusively in CorridorRouteGhostLedgerCodec's document.
/// </summary>
public sealed record CorridorRoutePlanStorageIdentity(
    string PlanId,
    string DisplayName,
    int IdentitySchemaVersion,
    int LedgerSchemaVersion);

/// <summary>
/// A validated route-plan snapshot plus the digest used for optimistic compare-and-save.
/// The digest covers the exact serialized ledger bytes, not a re-created geometry model.
/// </summary>
public sealed record CorridorRoutePlanStorageDocument(
    string PlanId,
    string DisplayName,
    CorridorRouteGhostCommitLedger Ledger,
    string DocumentDigest,
    int IdentitySchemaVersion,
    int LedgerSchemaVersion);

/// <summary>
/// Storage port for named route plans. Implementations belong to the host: the Browser
/// adapter uses origin-local IndexedDB; desktop/server hosts may use their own durable
/// provider. This contract grants no world, inventory, or construction authority.
/// </summary>
public interface ICorridorRoutePlanStorage
{
    Task<IReadOnlyList<CorridorRoutePlanStorageIdentity>> ListAsync(
        CancellationToken cancellationToken = default);

    Task<CorridorRoutePlanStorageDocument?> LoadAsync(
        string planId,
        CancellationToken cancellationToken = default);

    Task<CorridorRoutePlanStorageDocument> CreateAsync(
        string planId,
        string displayName,
        CorridorRouteGhostCommitLedger ledger,
        CancellationToken cancellationToken = default);

    Task<CorridorRoutePlanStorageDocument> CompareAndSaveAsync(
        CorridorRoutePlanStorageDocument expected,
        CorridorRouteGhostCommitLedger candidate,
        CancellationToken cancellationToken = default);
}
