using ConstructorBots.PhysicsIntegration;
using ConstructorBots.Simulation;

internal static class EarthworkMaterialDispositionAssertions
{
    public static void Run()
    {
        Check(typeof(EarthworkBulkCargoManifest).GetConstructors(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Length == 0,
            "bulk cargo manifests cannot bypass the provenance and commissioning factory");
        var material = new EarthworkMaterialIdentity(7, "layer.substrate", "formation.original");
        var evidence = new TerrainEarthworkRevisionEvidence(
            "cut-01", "survey", "dataset.site", "terrain-r1", "terrain-r2",
            "frame.site", "m", "site-datum", 0.5d, 0.125d,
            8, 0, 0, 1d, 0d,
            [new TerrainEarthworkMaterialQuantity(7, "layer.substrate", "formation.original", 8, 1d)],
            Array.Empty<TerrainEarthworkMaterialQuantity>());
        var ledger = new EarthworkMaterialDispositionLedger(
            evidence.EvidenceId, evidence.ResultTerrainRevision, evidence.VolumeUnit,
            evidence.RemovedMaterials.Select(line => new EarthworkMeasuredMaterial(
                new EarthworkMaterialIdentity(line.MaterialId, line.LayerId, line.FormationEventId),
                line.VoxelCount, line.Volume)));
        var stockpile = ledger.Allocate("allocate-stockpile", material,
            EarthworkMaterialDisposition.Stockpiled, "stockpile.north", 0.6d, "m^3");
        var replay = ledger.Allocate("allocate-stockpile", material,
            EarthworkMaterialDisposition.Stockpiled, "stockpile.north", 0.6d, "m^3");
        Check(!stockpile.IsReplay && replay.IsReplay && ledger.Allocations.Count == 1,
            "identical allocation retry is idempotent and does not double-allocate");
        ledger.Allocate("allocate-export", material,
            EarthworkMaterialDisposition.Exported, "export.destination", 0.4d, "m^3");
        var stockpileBalance = ledger.GetStockpileBalances().Single();
        Check(Math.Abs(stockpileBalance.Available - 0.6d) < 1e-12, "stockpile balance reflects allocated material");
        var withdrawal = ledger.WithdrawStockpile("withdraw-01", "stockpile.north", material, "formation.pad", 0.5d, "m^3");
        var withdrawalReplay = ledger.WithdrawStockpile("withdraw-01", "stockpile.north", material, "formation.pad", 0.5d, "m^3");
        Check(!withdrawal.IsReplay && withdrawalReplay.IsReplay, "stockpile withdrawals are idempotent");
        var placement = ledger.PlaceWithdrawnMaterial("place-01", "withdraw-01", "building.alpha", "formation.pad", "terrain-r3", 0.3d, "m^3");
        var placementReplay = ledger.PlaceWithdrawnMaterial("place-01", "withdraw-01", "building.alpha", "formation.pad", "terrain-r3", 0.3d, "m^3");
        Check(!placement.IsReplay && placementReplay.IsReplay && ledger.Placements.Count == 1, "placement receipts are replay-safe");
        Throws<InvalidOperationException>(() => ledger.PlaceWithdrawnMaterial("place-overdraw", "withdraw-01", "building.alpha", "formation.pad", "terrain-r4", 0.3d, "m^3"), "placement cannot exceed a withdrawal's unplaced balance");
        var handoff = new EarthworkBulkPhysicalHandoff(
            "import-01", "bulk-manifest-01", evidence.EvidenceId, evidence.ResultTerrainRevision,
            material, "receiver.building-alpha", "formation.imported", "terrain-r4", 0.5d, "m^3");
        var imported = ledger.RecordPhysicalImport(handoff);
        var importedReplay = ledger.RecordPhysicalImport(handoff);
        Check(!imported.IsReplay && importedReplay.IsReplay && ledger.Imports.Count == 1,
            "receiver import is recorded only from a physical-handoff proof and identical retries are idempotent");
        Throws<InvalidOperationException>(() => ledger.RecordPhysicalImport(handoff with { Quantity = 0.6d }),
            "a physical import operation ID cannot be replayed with a changed quantity");
        Throws<InvalidOperationException>(() => ledger.RecordPhysicalImport(handoff with { Unit = "m" }),
            "receiver import rejects non-volume units rather than guessing a conversion");

        Throws<InvalidOperationException>(() => ledger.WithdrawStockpile("withdraw-overdraw", "stockpile.north", material, "formation.pad", 0.2d, "m^3"), "stockpile cannot issue more than its available balance");
        var balance = ledger.GetBalances().Single();
        Check(Math.Abs(balance.MeasuredRemoved - 1d) < 1e-12
            && Math.Abs(balance.Allocated - 1d) < 1e-12
            && Math.Abs(balance.Unallocated) < 1e-12,
            "separate stockpile and export dispositions reconcile exactly to measured cut");
        Throws<InvalidOperationException>(() => ledger.Allocate("overdraw",
            material, EarthworkMaterialDisposition.Disposed, "disposal.site", 0.01d, "m^3"),
            "dispositions cannot allocate more than the measured provenance stream");
        Throws<InvalidOperationException>(() => ledger.Allocate("wrong-unit",
            material, EarthworkMaterialDisposition.Stockpiled, "stockpile.north", 0.1d, "m"),
            "linear and volume units cannot be mixed");
        Throws<InvalidOperationException>(() => ledger.Allocate("changed-replay",
            material, EarthworkMaterialDisposition.Stockpiled, "stockpile.south", 0.6d, "m^3"),
            "an operation ID cannot be reused with a changed payload");
        Throws<InvalidOperationException>(() => ledger.Allocate("unknown-material",
            new EarthworkMaterialIdentity(8, "layer.unknown", "formation.unknown"),
            EarthworkMaterialDisposition.Stockpiled, "stockpile.north", 0.1d, "m^3"),
            "unknown geological material identities cannot be invented by the disposition ledger");
        Console.WriteLine("PASS: accountable earthwork material dispositions");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
