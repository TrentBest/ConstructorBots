using ConstructorBots.PhysicsIntegration;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

internal static class TerrainEarthworkEvidenceAssertions
{
    public static void Run()
    {
        var source = CreateRevision("terrain-r1",
        [
            (new GridCoordinate3i(0, 0, 0), 1, "layer.surface", "formation.surface"),
            (new GridCoordinate3i(1, 0, 0), 2, "layer.fill", "formation.fill"),
            (new GridCoordinate3i(2, 0, 0), 4, "layer.substrate", "formation.substrate")
        ]);
        var result = CreateRevision("terrain-r2",
        [
            (new GridCoordinate3i(0, 0, 0), 1, "layer.surface", "formation.surface"),
            (new GridCoordinate3i(1, 0, 0), 3, "layer.fill", "formation.fill"),
            (new GridCoordinate3i(3, 0, 0), 5, "layer.imported", "formation.imported"),
            (new GridCoordinate3i(4, 0, 0), 5, "layer.imported", "formation.imported")
        ]);

        var evidence = TerrainEarthworkEvidenceAdapter.Create("earthwork-01", "surveyed-cut-fill", source, result);
        Check(evidence.RemovedVoxelCount == 1 && evidence.AddedVoxelCount == 2
            && evidence.ReclassifiedVoxelCount == 1,
            "Physics revision changes distinguish cut, fill, and material reclassification");
        Check(Math.Abs(evidence.VoxelVolume - 0.125d) < 1e-12
            && Math.Abs(evidence.RemovedVolume - 0.125d) < 1e-12
            && Math.Abs(evidence.AddedVolume - 0.25d) < 1e-12
            && Math.Abs(evidence.TotalMovedVolume - 0.375d) < 1e-12
            && evidence.VolumeUnit == "m^3",
            "measured earthwork volume uses the source voxel geometry and declared linear unit");
        Check(evidence.RemovedMaterials.Single().MaterialId == 4
            && evidence.RemovedMaterials.Single().LayerId == "layer.substrate"
            && evidence.AddedMaterials.Single().VoxelCount == 2
            && evidence.AddedMaterials.Single().MaterialId == 5,
            "cut/fill quantities retain material, stratigraphic layer, and formation provenance");

        var siteEvidence = evidence.ToSitePreparationEvidence();
        Check(siteEvidence.EvidenceId == "earthwork-01"
            && siteEvidence.TerrainRevision == "terrain-r2"
            && siteEvidence.Quantity == evidence.TotalMovedVolume
            && siteEvidence.QuantityUnit == "m^3",
            "Physics evidence projects into the existing project-bound site-preparation contract");

        Throws<InvalidOperationException>(() => TerrainEarthworkEvidenceAdapter.Create(
            "no-coverage", "unclassified", CreateRevision("unknown-r1", [(new GridCoordinate3i(0, 0, 0), 1, "layer", "event")], includeCoverage: false),
            CreateRevision("unknown-r2", [(new GridCoordinate3i(1, 0, 0), 1, "layer", "event")], includeCoverage: false)),
            "unknown terrain outside a declared coverage region cannot be counted as cut/fill");

        var expandedCoverage = CreateRevision("expanded-r2",
            [(new GridCoordinate3i(0, 0, 0), 1, "layer.surface", "formation.surface")],
            coverage: new GeologicalVoxelCoverage3d(new GridCoordinate3i(-2, -1, -1), new GridCoordinate3i(5, 1, 1)));
        Throws<InvalidOperationException>(() => TerrainEarthworkEvidenceAdapter.Create(
            "changed-coverage", "coverage-change", source, expandedCoverage),
            "coverage changes cannot be mistaken for earthwork");

        var unchanged = CreateRevision("terrain-r3",
        [
            (new GridCoordinate3i(0, 0, 0), 1, "layer.surface", "formation.surface"),
            (new GridCoordinate3i(1, 0, 0), 2, "layer.fill", "formation.fill"),
            (new GridCoordinate3i(2, 0, 0), 4, "layer.substrate", "formation.substrate")
        ]);
        var noMovement = TerrainEarthworkEvidenceAdapter.Create("earthwork-empty", "no-op", source, unchanged);
        Throws<InvalidOperationException>(() => noMovement.ToSitePreparationEvidence(),
            "a zero-movement diff cannot complete an earthworks operation");

        Console.WriteLine("PASS: Physics-derived terrain earthwork evidence");
    }

    private static GeologicalVoxelVolumeRevision3d CreateRevision(
        string revisionId,
        IReadOnlyList<(GridCoordinate3i Voxel, int MaterialId, string LayerId, string EventId)> samples,
        GeologicalVoxelCoverage3d? coverage = null,
        bool includeCoverage = true)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0d, 0d, 0d), 0.5d);
        foreach (var sample in samples) volume.SetMaterial(sample.Voxel, sample.MaterialId);
        var snapshot = volume.CaptureSnapshot();
        var envelope = new SparseMaterialVoxelVolumeEnvelope3d(
            snapshot, "site.workface", "dataset.industrial-site", revisionId,
            "frame.local.east-north-up", "m", "X=east;Y=north;Z=up",
            "site-datum", "up", "materials.site.v1",
            "TrentBest/TheSingularityWorkshop.Physics", "physics-development",
            "model.site-earthworks", "1.0", "algorithm.fixture", "1.0",
            "{\"fixture\":true}", "run.site-earthworks");
        var provenance = new GeologicalVoxelProvenance3d(envelope,
            samples.Select(sample => new GeologicalVoxelProvenanceSample3d(
                sample.Voxel, sample.LayerId, sample.MaterialId, sample.EventId)).ToArray());
        return new GeologicalVoxelVolumeRevision3d(
            envelope,
            provenance,
            includeCoverage
                ? coverage ?? new GeologicalVoxelCoverage3d(
                    new GridCoordinate3i(-1, -1, -1),
                    new GridCoordinate3i(5, 1, 1))
                : null);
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
