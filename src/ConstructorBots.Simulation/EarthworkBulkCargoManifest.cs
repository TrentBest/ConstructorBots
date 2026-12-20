namespace ConstructorBots.Simulation;

/// <summary>
/// Typed bulk-material cargo. Unlike CargoManifest, this preserves Physics material
/// provenance and a measured volume; it is never represented as ResourceKind inventory.
/// Creation is only a shipment declaration backed by a completed stockpile withdrawal and
/// exact-architecture bulk-volume commissioning. It does not claim that loading or transit
/// has occurred. The constructor is private so callers cannot bypass those checks.
/// </summary>
public sealed class EarthworkBulkCargoManifest
{
    private EarthworkBulkCargoManifest(
        string manifestId,
        string stockpileId,
        string withdrawalOperationId,
        EarthworkMaterialIdentity material,
        double measuredVolumeCubicMetres,
        string sourceTerrainRevision,
        string evidenceId,
        string vehicleId,
        string vehicleArchitectureFingerprint)
    {
        ManifestId = manifestId;
        StockpileId = stockpileId;
        WithdrawalOperationId = withdrawalOperationId;
        Material = material;
        MeasuredVolumeCubicMetres = measuredVolumeCubicMetres;
        SourceTerrainRevision = sourceTerrainRevision;
        EvidenceId = evidenceId;
        VehicleId = vehicleId;
        VehicleArchitectureFingerprint = vehicleArchitectureFingerprint;
    }

    public string ManifestId { get; }
    public string StockpileId { get; }
    public string WithdrawalOperationId { get; }
    public EarthworkMaterialIdentity Material { get; }
    public double MeasuredVolumeCubicMetres { get; }
    public string SourceTerrainRevision { get; }
    public string EvidenceId { get; }
    public string VehicleId { get; }
    public string VehicleArchitectureFingerprint { get; }

    public static EarthworkBulkCargoManifest Create(
        string manifestId,
        string vehicleId,
        VehicleArchitectureResultant vehicleBuild,
        Simulation simulation,
        EarthworkMaterialDispositionLedger sourceLedger,
        EarthworkStockpileTransfer completedWithdrawal)
    {
        if (string.IsNullOrWhiteSpace(manifestId))
            throw new ArgumentException("A bulk cargo manifest ID is required.", nameof(manifestId));
        if (string.IsNullOrWhiteSpace(vehicleId))
            throw new ArgumentException("A vehicle ID is required.", nameof(vehicleId));
        ArgumentNullException.ThrowIfNull(vehicleBuild);
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(completedWithdrawal);
        ArgumentNullException.ThrowIfNull(sourceLedger);
        if (!sourceLedger.OwnsStockpileWithdrawal(completedWithdrawal))
            throw new InvalidOperationException("Bulk cargo must originate from a withdrawal receipt issued by the supplied earthwork ledger.");
        if (!StringComparer.Ordinal.Equals(completedWithdrawal.Unit, "m^3"))
            throw new InvalidOperationException(
                $"Bulk vehicle architecture capacity is measured in m^3; withdrawal unit {completedWithdrawal.Unit} requires an explicit conversion before shipment.");
        if (!double.IsFinite(completedWithdrawal.Quantity) || completedWithdrawal.Quantity <= 0)
            throw new InvalidOperationException("Bulk cargo quantity must be positive and finite.");
        if (completedWithdrawal.IsReplay)
            throw new InvalidOperationException("Create a manifest from the original withdrawal receipt, not a replay marker.");
        if (!simulation.IsArchitectureBulkVolumeCapacityProven(vehicleId, vehicleBuild))
            throw new InvalidOperationException(
                $"Vehicle {vehicleId} must be commissioned against this exact architecture with positive bulk-volume observations at every checkpoint.");
        if (completedWithdrawal.Quantity > vehicleBuild.BulkVolumeCapacityCubicMetres)
            throw new InvalidOperationException(
                $"Measured cargo volume {completedWithdrawal.Quantity:R} m^3 exceeds vehicle capacity {vehicleBuild.BulkVolumeCapacityCubicMetres:R} m^3.");

        return new EarthworkBulkCargoManifest(
            manifestId,
            completedWithdrawal.StockpileId,
            completedWithdrawal.OperationId,
            completedWithdrawal.Material,
            completedWithdrawal.Quantity,
            sourceLedger.TerrainRevision,
            sourceLedger.EvidenceId,
            vehicleId,
            global::ConstructorBots.Simulation.VehicleArchitectureFingerprint.Compute(vehicleBuild));
    }
}
