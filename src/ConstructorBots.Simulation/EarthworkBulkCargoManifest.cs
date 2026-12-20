namespace ConstructorBots.Simulation;

/// <summary>
/// Typed bulk-material cargo. Unlike CargoManifest, this preserves Physics material
/// provenance and a measured volume; it is never represented as ResourceKind inventory.
/// Creation is only a shipment declaration backed by a completed stockpile withdrawal and
/// exact-architecture bulk-volume commissioning. It does not claim that loading or transit
/// has occurred.
/// </summary>
public sealed record EarthworkBulkCargoManifest(
    string ManifestId,
    string StockpileId,
    string WithdrawalOperationId,
    EarthworkMaterialIdentity Material,
    double MeasuredVolumeCubicMetres,
    string SourceTerrainRevision,
    string EvidenceId,
    string VehicleId,
    string VehicleArchitectureFingerprint)
{
    public static EarthworkBulkCargoManifest Create(
        string manifestId,
        string vehicleId,
        VehicleArchitectureResultant vehicleBuild,
        Simulation simulation,
        EarthworkStockpileTransfer completedWithdrawal,
        string sourceTerrainRevision,
        string evidenceId)
    {
        if (string.IsNullOrWhiteSpace(manifestId))
            throw new ArgumentException("A bulk cargo manifest ID is required.", nameof(manifestId));
        if (string.IsNullOrWhiteSpace(vehicleId))
            throw new ArgumentException("A vehicle ID is required.", nameof(vehicleId));
        ArgumentNullException.ThrowIfNull(vehicleBuild);
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(completedWithdrawal);
        if (string.IsNullOrWhiteSpace(sourceTerrainRevision))
            throw new ArgumentException("The source terrain revision is required.", nameof(sourceTerrainRevision));
        if (string.IsNullOrWhiteSpace(evidenceId))
            throw new ArgumentException("The originating earthwork evidence ID is required.", nameof(evidenceId));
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
            sourceTerrainRevision,
            evidenceId,
            vehicleId,
            VehicleArchitectureFingerprint.Compute(vehicleBuild));
    }
}
