using System.Collections.ObjectModel;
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

public sealed record EarthworkMeasuredMaterial(
    EarthworkMaterialIdentity Material,
    int VoxelCount,
    double Volume);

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

public sealed record EarthworkStockpileBalance(string StockpileId, EarthworkMaterialIdentity Material, double Available, string Unit);
public sealed record EarthworkStockpileTransfer(string OperationId, string StockpileId, EarthworkMaterialIdentity Material, string DestinationId, double Quantity, string Unit, bool IsReplay = false);
public sealed record EarthworkPlacementReceipt(string OperationId, string WithdrawalOperationId, EarthworkMaterialIdentity Material, string DesignElementId, string FormationId, string TerrainRevision, double Quantity, string Unit, bool IsReplay = false);

/// <summary>
/// Internal proof emitted only after a typed bulk shipment reaches and is physically
/// handed over at its receiver. It is deliberately not constructible by external callers.
/// </summary>
internal sealed record EarthworkBulkPhysicalHandoff(
    string OperationId,
    string ManifestId,
    string SourceEvidenceId,
    string SourceTerrainRevision,
    EarthworkMaterialIdentity Material,
    string ReceiverId,
    string ReceivingFormationId,
    string ResultTerrainRevision,
    double Quantity,
    string Unit);

public sealed record EarthworkBulkImportReceipt(
    string OperationId,
    string ManifestId,
    string SourceEvidenceId,
    string SourceTerrainRevision,
    EarthworkMaterialIdentity Material,
    string ReceiverId,
    string ReceivingFormationId,
    string ResultTerrainRevision,
    double Quantity,
    string Unit,
    bool IsReplay = false);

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
    private readonly Dictionary<(string StockpileId, EarthworkMaterialIdentity Material), double> _stockpiles = new();
    private readonly Dictionary<string, (string Fingerprint, EarthworkStockpileTransfer Receipt)> _stockpileOperations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Fingerprint, EarthworkPlacementReceipt Receipt)> _placementOperations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _placedByWithdrawal = new(StringComparer.Ordinal);
    private readonly List<EarthworkPlacementReceipt> _placements = new();
    private readonly Dictionary<string, (string Fingerprint, EarthworkBulkImportReceipt Receipt)> _importOperations = new(StringComparer.Ordinal);
    private readonly List<EarthworkBulkImportReceipt> _imports = new();

    public EarthworkMaterialDispositionLedger(
        string evidenceId,
        string terrainRevision,
        string unit,
        IEnumerable<EarthworkMeasuredMaterial> removedMaterials)
    {
        if (string.IsNullOrWhiteSpace(evidenceId)) throw new ArgumentException("Earthwork evidence ID is required.", nameof(evidenceId));
        if (string.IsNullOrWhiteSpace(terrainRevision)) throw new ArgumentException("A result terrain revision is required.", nameof(terrainRevision));
        if (string.IsNullOrWhiteSpace(unit)) throw new ArgumentException("A measured volume unit is required.", nameof(unit));
        ArgumentNullException.ThrowIfNull(removedMaterials);
        var lines = removedMaterials.ToArray();
        if (lines.Length == 0) throw new ArgumentException("A disposition ledger requires measured removed-material provenance.", nameof(removedMaterials));

        EvidenceId = evidenceId;
        TerrainRevision = terrainRevision;
        Unit = unit;
        _measured = new SortedDictionary<EarthworkMaterialIdentity, double>(MaterialIdentityComparer.Instance);
        foreach (var line in lines)
        {
            if (line is null || line.Material is null || line.Material.MaterialId < 0
                || string.IsNullOrWhiteSpace(line.Material.LayerId)
                || string.IsNullOrWhiteSpace(line.Material.FormationEventId)
                || line.VoxelCount <= 0 || !double.IsFinite(line.Volume) || line.Volume <= 0)
                throw new ArgumentException("Removed material lines must have valid Physics provenance and positive finite measured volume.", nameof(removedMaterials));
            if (!_measured.TryAdd(line.Material, line.Volume))
                throw new ArgumentException("Removed material evidence contains duplicate provenance lines.", nameof(removedMaterials));
        }
    }

    public string EvidenceId { get; }
    public string TerrainRevision { get; }
    public string Unit { get; }
    public IReadOnlyList<EarthworkMaterialAllocation> Allocations => _allocations.AsReadOnly();
    public IReadOnlyList<EarthworkPlacementReceipt> Placements => _placements.AsReadOnly();
    public IReadOnlyList<EarthworkBulkImportReceipt> Imports => _imports.AsReadOnly();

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
        if (disposition == EarthworkMaterialDisposition.Stockpiled)
        {
            var key = (destinationId, material);
            _stockpiles[key] = _stockpiles.GetValueOrDefault(key) + quantity;
        }
        return receipt;
    }

    public EarthworkStockpileTransfer WithdrawStockpile(
        string operationId, string stockpileId, EarthworkMaterialIdentity material,
        string destinationId, double quantity, string unit)
    {
        if (string.IsNullOrWhiteSpace(operationId) || string.IsNullOrWhiteSpace(stockpileId)
            || string.IsNullOrWhiteSpace(destinationId))
            throw new ArgumentException("Stockpile operation, stockpile, and destination IDs are required.");
        ArgumentNullException.ThrowIfNull(material);
        if (!double.IsFinite(quantity) || quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (!StringComparer.Ordinal.Equals(Unit, unit)) throw new InvalidOperationException("Stockpile transfer unit does not match the measured volume unit.");
        var key = (stockpileId, material);
        var fingerprint = $"{stockpileId}|{material.MaterialId}|{material.LayerId}|{material.FormationEventId}|{destinationId}|{quantity:R}|{unit}";
        if (_stockpileOperations.TryGetValue(operationId, out var prior))
        {
            if (!StringComparer.Ordinal.Equals(prior.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Stockpile operation {operationId} was replayed with a different request.");
            return prior.Receipt with { IsReplay = true };
        }
        var available = _stockpiles.GetValueOrDefault(key);
        if (quantity > available + Math.Max(1d, available) * 1e-12)
            throw new InvalidOperationException("Stockpile withdrawal exceeds the available material balance.");
        _stockpiles[key] = Math.Max(0d, available - quantity);
        var receipt = new EarthworkStockpileTransfer(operationId, stockpileId, material, destinationId, quantity, unit);
        _stockpileOperations.Add(operationId, (fingerprint, receipt));
        return receipt;
    }

    public EarthworkPlacementReceipt PlaceWithdrawnMaterial(
        string operationId, string withdrawalOperationId, string designElementId,
        string formationId, string terrainRevision, double quantity, string unit)
    {
        if (string.IsNullOrWhiteSpace(operationId)) throw new ArgumentException("A placement operation ID is required.", nameof(operationId));
        if (!_stockpileOperations.TryGetValue(withdrawalOperationId, out var withdrawal))
            throw new InvalidOperationException("Placement requires a known stockpile withdrawal.");
        if (string.IsNullOrWhiteSpace(designElementId) || string.IsNullOrWhiteSpace(formationId)
            || string.IsNullOrWhiteSpace(terrainRevision))
            throw new ArgumentException("Placement must identify its design element, formation, and resulting terrain revision.");
        if (!double.IsFinite(quantity) || quantity <= 0 || !StringComparer.Ordinal.Equals(Unit, unit))
            throw new InvalidOperationException("Placement quantity must be positive, finite, and use the measured volume unit.");
        var transfer = withdrawal.Receipt;
        if (!StringComparer.Ordinal.Equals(transfer.DestinationId, formationId))
            throw new InvalidOperationException("Placement formation must match the withdrawal destination.");
        var fingerprint = $"{withdrawalOperationId}|{designElementId}|{formationId}|{terrainRevision}|{quantity:R}|{unit}";
        if (_placementOperations.TryGetValue(operationId, out var prior))
        {
            if (!StringComparer.Ordinal.Equals(prior.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Placement operation {operationId} was replayed with a different request.");
            return prior.Receipt with { IsReplay = true };
        }
        var alreadyPlaced = _placedByWithdrawal.GetValueOrDefault(withdrawalOperationId);
        if (quantity > transfer.Quantity - alreadyPlaced + Math.Max(1d, transfer.Quantity) * 1e-12)
            throw new InvalidOperationException("Placement exceeds the unplaced quantity in its withdrawal.");
        var receipt = new EarthworkPlacementReceipt(operationId, withdrawalOperationId, transfer.Material,
            designElementId, formationId, terrainRevision, quantity, unit);
        _placements.Add(receipt);
        _placementOperations.Add(operationId, (fingerprint, receipt));
        _placedByWithdrawal[withdrawalOperationId] = alreadyPlaced + quantity;
        return receipt;
    }

    /// <summary>
    /// Records receiver-side imported material only from the simulation's physical
    /// handoff boundary. A terrain diff or manifest declaration alone cannot call this.
    /// </summary>
    internal EarthworkBulkImportReceipt RecordPhysicalImport(EarthworkBulkPhysicalHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        if (string.IsNullOrWhiteSpace(handoff.OperationId) || string.IsNullOrWhiteSpace(handoff.ManifestId)
            || string.IsNullOrWhiteSpace(handoff.SourceEvidenceId) || string.IsNullOrWhiteSpace(handoff.SourceTerrainRevision)
            || handoff.Material is null || handoff.Material.MaterialId < 0
            || string.IsNullOrWhiteSpace(handoff.Material.LayerId) || string.IsNullOrWhiteSpace(handoff.Material.FormationEventId)
            || string.IsNullOrWhiteSpace(handoff.ReceiverId) || string.IsNullOrWhiteSpace(handoff.ReceivingFormationId)
            || string.IsNullOrWhiteSpace(handoff.ResultTerrainRevision))
            throw new ArgumentException("A physical bulk handoff must preserve manifest, source, material, receiver, formation, and terrain provenance.", nameof(handoff));
        if (!double.IsFinite(handoff.Quantity) || handoff.Quantity <= 0
            || !StringComparer.Ordinal.Equals(handoff.Unit, "m^3"))
            throw new InvalidOperationException("Imported bulk quantity must be positive, finite, and measured in m^3.");
        var fingerprint = string.Join("|", handoff.ManifestId, handoff.SourceEvidenceId,
            handoff.SourceTerrainRevision, handoff.Material.MaterialId, handoff.Material.LayerId,
            handoff.Material.FormationEventId, handoff.ReceiverId, handoff.ReceivingFormationId,
            handoff.ResultTerrainRevision, handoff.Quantity.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            handoff.Unit);
        if (_importOperations.TryGetValue(handoff.OperationId, out var prior))
        {
            if (!StringComparer.Ordinal.Equals(prior.Fingerprint, fingerprint))
                throw new InvalidOperationException($"Bulk import operation {handoff.OperationId} was replayed with a different handoff.");
            return prior.Receipt with { IsReplay = true };
        }
        var receipt = new EarthworkBulkImportReceipt(handoff.OperationId, handoff.ManifestId,
            handoff.SourceEvidenceId, handoff.SourceTerrainRevision, handoff.Material,
            handoff.ReceiverId, handoff.ReceivingFormationId, handoff.ResultTerrainRevision,
            handoff.Quantity, handoff.Unit);
        _imports.Add(receipt);
        _importOperations.Add(handoff.OperationId, (fingerprint, receipt));
        return receipt;
    }

    internal bool OwnsStockpileWithdrawalOperation(
        string operationId, string stockpileId, EarthworkMaterialIdentity material,
        double quantity, string unit)
    {
        return _stockpileOperations.TryGetValue(operationId, out var stored)
            && StringComparer.Ordinal.Equals(stored.Receipt.StockpileId, stockpileId)
            && stored.Receipt.Material == material
            && stored.Receipt.Quantity.Equals(quantity)
            && StringComparer.Ordinal.Equals(stored.Receipt.Unit, unit);
    }

    internal bool OwnsStockpileWithdrawal(EarthworkStockpileTransfer transfer)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        return _stockpileOperations.TryGetValue(transfer.OperationId, out var stored)
            && StringComparer.Ordinal.Equals(stored.Receipt.StockpileId, transfer.StockpileId)
            && stored.Receipt.Material == transfer.Material
            && StringComparer.Ordinal.Equals(stored.Receipt.DestinationId, transfer.DestinationId)
            && stored.Receipt.Quantity.Equals(transfer.Quantity)
            && StringComparer.Ordinal.Equals(stored.Receipt.Unit, transfer.Unit);
    }

    public IReadOnlyList<EarthworkStockpileBalance> GetStockpileBalances() =>
        _stockpiles.OrderBy(item => item.Key.StockpileId, StringComparer.Ordinal)
            .ThenBy(item => item.Key.Material.MaterialId)
            .Select(item => new EarthworkStockpileBalance(item.Key.StockpileId, item.Key.Material, item.Value, Unit))
            .ToArray();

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
