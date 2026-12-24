using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ConstructorBots.Experience;
using ConstructorBots.Simulation;
using Microsoft.JSInterop;

namespace ConstructorBots.Browser;

/// <summary>
/// Origin-local browser persistence for named route plans. IndexedDB transactions provide
/// atomic create and digest compare-and-save within this browser profile/origin; this is
/// not cross-device synchronization or a server-side backup.
/// </summary>
public sealed class BrowserIndexedDbCorridorRoutePlanStorage(
    IJSRuntime javascript) : ICorridorRoutePlanStorage, IAsyncDisposable
{
    public const int CurrentIdentitySchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false
    };

    private readonly IJSRuntime _javascript = javascript
        ?? throw new ArgumentNullException(nameof(javascript));
    private IJSObjectReference? _module;
    private bool _disposed;

    public async Task<IReadOnlyList<CorridorRoutePlanStorageIdentity>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync(cancellationToken);
        var entries = await module.InvokeAsync<StoredPlanIdentity[]>(
            "list", cancellationToken);
        return entries.Select(entry =>
        {
            ValidateIdentity(entry.PlanId, entry.DisplayName, entry.IdentitySchemaVersion);
            if (entry.LedgerSchemaVersion != CorridorRouteGhostLedgerCodec.CurrentSchemaVersion)
                throw new InvalidDataException("A stored route plan uses an unsupported ledger schema.");
            return new CorridorRoutePlanStorageIdentity(
                entry.PlanId, entry.DisplayName,
                entry.IdentitySchemaVersion, entry.LedgerSchemaVersion);
        }).ToArray();
    }

    public async Task<CorridorRoutePlanStorageDocument?> LoadAsync(
        string planId,
        CancellationToken cancellationToken = default)
    {
        ValidatePlanId(planId);
        var module = await GetModuleAsync(cancellationToken);
        var stored = await module.InvokeAsync<StoredPlan?>("load", cancellationToken, planId);
        return stored is null ? null : Restore(stored, planId);
    }

    public async Task<CorridorRoutePlanStorageDocument> CreateAsync(
        string planId,
        string displayName,
        CorridorRouteGhostCommitLedger ledger,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ValidateIdentity(planId, displayName, CurrentIdentitySchemaVersion);
        var ledgerJson = CorridorRouteGhostLedgerCodec.Serialize(ledger);
        var digest = Digest(ledgerJson);
        var stored = new StoredPlan(
            CurrentIdentitySchemaVersion,
            planId,
            displayName.Trim(),
            CorridorRouteGhostLedgerCodec.CurrentSchemaVersion,
            ledgerJson,
            digest);
        var module = await GetModuleAsync(cancellationToken);
        await module.InvokeVoidAsync("create", cancellationToken, stored);
        return new CorridorRoutePlanStorageDocument(
            stored.PlanId, stored.DisplayName, ledger, digest,
            stored.IdentitySchemaVersion, stored.LedgerSchemaVersion);
    }

    public async Task<CorridorRoutePlanStorageDocument> CompareAndSaveAsync(
        CorridorRoutePlanStorageDocument expected,
        CorridorRouteGhostCommitLedger candidate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(candidate);
        ValidateIdentity(expected.PlanId, expected.DisplayName, expected.IdentitySchemaVersion);
        if (expected.LedgerSchemaVersion != CorridorRouteGhostLedgerCodec.CurrentSchemaVersion)
            throw new InvalidDataException("The route plan uses an unsupported ledger schema.");
        if (string.IsNullOrWhiteSpace(expected.DocumentDigest))
            throw new ArgumentException("The expected route-plan digest is required.", nameof(expected));

        var ledgerJson = CorridorRouteGhostLedgerCodec.Serialize(candidate);
        var digest = Digest(ledgerJson);
        var stored = new StoredPlan(
            expected.IdentitySchemaVersion,
            expected.PlanId,
            expected.DisplayName,
            CorridorRouteGhostLedgerCodec.CurrentSchemaVersion,
            ledgerJson,
            digest);
        var module = await GetModuleAsync(cancellationToken);
        await module.InvokeVoidAsync(
            "compareAndSave", cancellationToken,
            expected.PlanId, expected.DocumentDigest, stored);
        return expected with
        {
            Ledger = candidate,
            DocumentDigest = digest,
            LedgerSchemaVersion = stored.LedgerSchemaVersion
        };
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _module ??= await _javascript.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/corridor-route-plans.js");
        return _module;
    }

    private static CorridorRoutePlanStorageDocument Restore(
        StoredPlan stored,
        string expectedPlanId)
    {
        ValidateIdentity(stored.PlanId, stored.DisplayName, stored.IdentitySchemaVersion);
        if (!StringComparer.Ordinal.Equals(stored.PlanId, expectedPlanId))
            throw new InvalidDataException("The stored route-plan ID does not match the requested ID.");
        if (stored.LedgerSchemaVersion != CorridorRouteGhostLedgerCodec.CurrentSchemaVersion)
            throw new InvalidDataException("The stored route plan uses an unsupported ledger schema.");
        var actualDigest = Digest(stored.LedgerJson);
        if (!StringComparer.Ordinal.Equals(actualDigest, stored.Digest))
            throw new InvalidDataException("The stored route-plan digest does not match its ledger bytes.");
        var ledger = CorridorRouteGhostLedgerCodec.Deserialize(stored.LedgerJson);
        return new CorridorRoutePlanStorageDocument(
            stored.PlanId, stored.DisplayName, ledger, actualDigest,
            stored.IdentitySchemaVersion, stored.LedgerSchemaVersion);
    }

    private static void ValidateIdentity(string planId, string displayName, int schemaVersion)
    {
        ValidatePlanId(planId);
        if (schemaVersion != CurrentIdentitySchemaVersion)
            throw new InvalidDataException("The stored route-plan identity schema is unsupported.");
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 120
            || displayName.Any(char.IsControl))
            throw new InvalidDataException("A route-plan display name must contain 1-120 printable characters.");
    }

    private static void ValidatePlanId(string planId)
    {
        if (string.IsNullOrWhiteSpace(planId) || planId.Length > 64
            || !((planId[0] >= 'a' && planId[0] <= 'z') || (planId[0] >= '0' && planId[0] <= '9'))
            || planId.Any(character =>
                !((character >= 'a' && character <= 'z')
                    || (character >= '0' && character <= '9')
                    || character == '-')))
            throw new ArgumentException(
                "Plan IDs must be 1-64 lowercase ASCII letters/digits/hyphens and start with a letter or digit.",
                nameof(planId));
    }

    private static string Digest(string json) =>
        Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false, true).GetBytes(json)));

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }

    private sealed record StoredPlan(
        [property: JsonPropertyName("identitySchemaVersion")] int IdentitySchemaVersion,
        [property: JsonPropertyName("planId")] string PlanId,
        [property: JsonPropertyName("displayName")] string DisplayName,
        [property: JsonPropertyName("ledgerSchemaVersion")] int LedgerSchemaVersion,
        [property: JsonPropertyName("ledgerJson")] string LedgerJson,
        [property: JsonPropertyName("digest")] string Digest);

    private sealed record StoredPlanIdentity(
        [property: JsonPropertyName("planId")] string PlanId,
        [property: JsonPropertyName("displayName")] string DisplayName,
        [property: JsonPropertyName("identitySchemaVersion")] int IdentitySchemaVersion,
        [property: JsonPropertyName("ledgerSchemaVersion")] int LedgerSchemaVersion);
}
