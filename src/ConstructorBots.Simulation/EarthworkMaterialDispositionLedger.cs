using System.Collections.ObjectModel;
using ConstructorBots.PhysicsIntegration;

namespace ConstructorBots.Simulation;

/// <summary>
/// Explicit disposition for a measured removed terrain-material stream. This ledger
/// allocates Physics evidence; it is not an inventory, shipment, or mass ledger.
/// </summary>
public enum EarthworkMaterialDisposition
{
    RetainedForReuse,
    Stockpiled,
    Exported,
    Disposed
}

/// <summary>Stable Physics identity; no guessed mapping to a game resource enum.</summary>
public sealed record EarthworkMaterialIdentity(int MaterialId, string LayerId, string FormationEventId);

public sealed record EarthworkMaterialAllocation(
    string OperationId,
    EarthworkMaterialIdentity Material,
    EarthworkMaterialDisposition Disposition,
    string DestinationId,
    double Quantity,
    string Unit,
    bool IsReplay = false);

public sealed record EarthworkMaterialBalance(
    EarthworkMaterialIdentity Material,
    double MeasuredRemoved,
    double Allocated,
    double Unallocated,
    string Unit);

/// <summary>
/// Append-only, operation-ID guarded allocation of measured Physics cut quantities.
/// It prevents over-allocation and preserves provenance without asserting that a
/// geological material is reusable, suitable, or equivalent to an inventory resource.
/// </summary>
public sealed class EarthworkMaterialDispositionLedger
{
    private readonly SortedDictionary<EarthworkMaterialIdentity, double> _measured;
    private readonly List<EarthworkMaterialAllocation> _allocations = new();
    private readonly Dictionary<string, (string Fingerprint, EarthworkMaterialAllocation Receipt)> _operations =
        new(StringComparer.Ordinal);

    public EarthworkMaterialDispositionLedger(TerrainEarthworkRevisionEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        if (string.IsNullOrWhiteSpace(evidence.EvidenceId)
            || string.IsNullOrWhiteSpace(evidence.ResultTerrainRevision)
            || string.IsNullOrWhiteSpace(evidence.VolumeUnit))
            throw new ArgumentException("Earthwork evidence needs an ID, result revision, and volume unit.", nameof(evidence));
        if (evidence.RemovedMaterials is null || evidence.RemovedMaterials.Count == 0)
            throw new ArgumentException("A disposition ledger requires measured removed-material provenance.", nameof(evidence));

        EvidenceId = evidence.EvidenceId;
        TerrainRevision = evidence.ResultTerrainRevision;
        Unit = evidence.VolumeUnit;
        _measured = new SortedDictionary<EarthworkMaterialIdentity, double>(MaterialIdentityComparer.Instance);
        foreach (var line in evidence.RemovedMaterials)
        {
            if (line.MaterialId < 0 || string.IsNullOrWhiteSpace(line.LayerId)
                || string.IsNullOrWhiteSpace(line.FormationEventId)
                || line.VoxelCount <= 0 || !double.IsFinite(line.Volume) || line.Volume <= 0)
                throw new ArgumentException("Removed material lines must have valid Physics provenance and positive finite measured volume.", nameof(evidence));
            var key = new EarthworkMaterialIdentity(line.MaterialId, line.LayerId, line.FormationEventId);
            if (!_measured.TryAdd(key, line.Volume))
                throw new ArgumentException("Removed material evidence contains duplicate provenance lines.", nameof(evidence));
        }
    }

    public string EvidenceId { get; }
    public string TerrainRevision { get; }
    public string Unit { get; }
    public IReadOnlyList<EarthworkMaterialAllocation> Allocations => _allocations.AsReadOnly();

    public EarthworkMaterialAllocation Allocate(
        string operationId,
        EarthworkMaterialIdentity material,
        EarthworkMaterialDisposition disposition,
        string destinationId,
        double quantity,
        string unit)
    {
        if (string.IsNullOrWhiteSpace(operationId)) throw new ArgumentException("An allocation operation ID is required.", nameof(operationId));
        ArgumentNullException.ThrowIfNull(material);
        if (!Enum.IsDefined(disposition)) throw new ArgumentOutOfRangeException(nameof(disposition));
        if (string.IsNullOrWhiteSpace(destinationId)) throw new ArgumentException("A disposition destination ID is required.", nameof(destinationId));
        if (!double.IsFinite(quantity) || quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (!StringComparer.Ordinal.Equals(Unit, unit))
            throw new InvalidOperationException($"Allocation unit {unit} does not match measured unit {Unit}.");
        if (!_measured.TryGetValue(material, out var measured))
            throw new InvalidOperationException("The material provenance is not present in the measured removed-material evidence.");

        var fingerprint = $"{material.MaterialId}|{material.LayerId}|{material.FormationEventId}|{disposition}|{destinationId}|{quantity:R}|{unit}";
        if (_operations.TryGetValue(operationId, out var prior))
        {
            if (!StringComparer.Ordinal.Equals(prior.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Allocation operation {operationId} was replayed with a different request.");
            return prior.Receipt with { IsReplay = true };
        }

        var allocated = _allocations.Where(item => item.Material == material).Sum(item => item.Quantity);
        if (quantity > measured - allocated + Math.Max(1d, measured) * 1e-12)
            throw new InvalidOperationException("Allocation exceeds the measured removed quantity for this material provenance stream.");

        var receipt = new EarthworkMaterialAllocation(operationId, material, disposition, destinationId, quantity, unit);
        _allocations.Add(receipt);
        _operations.Add(operationId, (fingerprint, receipt));
        return receipt;
    }

    public IReadOnlyList<EarthworkMaterialBalance> GetBalances() =>
        _measured.Select(item =>
        {
            var allocated = _allocations.Where(line => line.Material == item.Key).Sum(line => line.Quantity);
            return new EarthworkMaterialBalance(item.Key, item.Value, allocated, Math.Max(0d, item.Value - allocated), Unit);
        }).ToArray();

    private sealed class MaterialIdentityComparer : IComparer<EarthworkMaterialIdentity>
    {
        public static MaterialIdentityComparer Instance { get; } = new();
        public int Compare(EarthworkMaterialIdentity? x, EarthworkMaterialIdentity? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;
            var result = x.MaterialId.CompareTo(y.MaterialId);
            if (result != 0) return result;
            result = StringComparer.Ordinal.Compare(x.LayerId, y.LayerId);
            return result != 0 ? result : StringComparer.Ordinal.Compare(x.FormationEventId, y.FormationEventId);
        }
    }
}
