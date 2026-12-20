using ConstructorBots.Simulation;
using TheSingularityWorkshop.Physics.Geology;

namespace ConstructorBots.PhysicsIntegration;

/// <summary>
/// Converts a complete, revision-bound Physics geological voxel diff into measured
/// earthwork quantities. Physics remains authoritative for occupancy and provenance;
/// this adapter does not edit terrain, infer mass, or certify geotechnical suitability.
/// </summary>
public static class TerrainEarthworkEvidenceAdapter
{
    /// <summary>
    /// Produces cut/fill quantities from two compatible immutable Physics revisions.
    /// Both revisions must declare identical complete classification coverage; unknown
    /// or changing coverage is not sufficient evidence for a volume reconciliation.
    /// </summary>
    public static TerrainEarthworkRevisionEvidence Create(
        string evidenceId,
        string source,
        GeologicalVoxelVolumeRevision3d sourceRevision,
        GeologicalVoxelVolumeRevision3d resultRevision)
    {
        if (string.IsNullOrWhiteSpace(evidenceId))
            throw new ArgumentException("An evidence ID is required.", nameof(evidenceId));
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("An evidence source is required.", nameof(source));
        ArgumentNullException.ThrowIfNull(sourceRevision);
        ArgumentNullException.ThrowIfNull(resultRevision);

        var diff = GeologicalVoxelRevisionDiff3d.Compare(sourceRevision, resultRevision);
        var sourceCoverage = sourceRevision.Coverage
            ?? throw new InvalidOperationException("Earthwork volume evidence requires complete source terrain coverage.");
        var resultCoverage = resultRevision.Coverage
            ?? throw new InvalidOperationException("Earthwork volume evidence requires complete result terrain coverage.");
        if (diff.CoverageChanged
            || sourceCoverage.MinimumInclusive != resultCoverage.MinimumInclusive
            || sourceCoverage.MaximumInclusive != resultCoverage.MaximumInclusive)
            throw new InvalidOperationException("Earthwork volume evidence requires identical complete coverage in both terrain revisions.");

        var voxelSize = sourceRevision.Envelope.Snapshot.VoxelSize;
        var voxelVolume = voxelSize * voxelSize * voxelSize;
        if (!double.IsFinite(voxelVolume) || voxelVolume <= 0)
            throw new InvalidOperationException("Physics supplied a voxel size that cannot produce a finite positive volume.");

        var removed = diff.Changes
            .Where(change => change.Kind == GeologicalVoxelRevisionChangeKind3d.Removed)
            .Select(change => (change.PreviousMaterialId, change.PreviousProvenance))
            .ToArray();
        var added = diff.Changes
            .Where(change => change.Kind == GeologicalVoxelRevisionChangeKind3d.Added)
            .Select(change => (change.ResultMaterialId, change.ResultProvenance))
            .ToArray();

        var removedMaterials = Group(removed, voxelVolume);
        var addedMaterials = Group(added, voxelVolume);
        var removedCount = removed.Length;
        var addedCount = added.Length;
        var reclassifiedCount = diff.Changes.Count(change =>
            change.Kind == GeologicalVoxelRevisionChangeKind3d.MaterialChanged);

        return new TerrainEarthworkRevisionEvidence(
            evidenceId,
            source,
            sourceRevision.DatasetId,
            sourceRevision.RevisionId,
            resultRevision.RevisionId,
            sourceRevision.Envelope.CoordinateFrameId,
            sourceRevision.Envelope.LinearUnit,
            sourceRevision.Envelope.VerticalDatum,
            voxelSize,
            voxelVolume,
            removedCount,
            addedCount,
            reclassifiedCount,
            removedCount * voxelVolume,
            addedCount * voxelVolume,
            Array.AsReadOnly(removedMaterials),
            Array.AsReadOnly(addedMaterials));
    }

    private static TerrainEarthworkMaterialQuantity[] Group(
        (int? MaterialId, GeologicalVoxelProvenanceSample3d? Provenance)[] samples,
        double voxelVolume)
    {
        if (samples.Any(sample => sample.MaterialId is null || sample.Provenance is null))
            throw new InvalidOperationException("An occupied terrain change is missing its Physics material or geological provenance.");

        return samples
            .GroupBy(sample => (
                MaterialId: sample.MaterialId!.Value,
                LayerId: sample.Provenance!.Value.LayerId,
                FormationEventId: sample.Provenance.Value.FormationEventId))
            .OrderBy(group => group.Key.MaterialId)
            .ThenBy(group => group.Key.LayerId, StringComparer.Ordinal)
            .ThenBy(group => group.Key.FormationEventId, StringComparer.Ordinal)
            .Select(group => new TerrainEarthworkMaterialQuantity(
                group.Key.MaterialId,
                group.Key.LayerId,
                group.Key.FormationEventId,
                group.Count(),
                group.Count() * voxelVolume))
            .ToArray();
    }
}

/// <summary>Measured volume for one Physics material/layer/formation provenance group.</summary>
public sealed record TerrainEarthworkMaterialQuantity(
    int MaterialId,
    string LayerId,
    string FormationEventId,
    int VoxelCount,
    double Volume);

/// <summary>
/// Immutable source-derived cut/fill evidence. Added and removed occupied voxels are
/// reported separately; material reclassification is not misreported as excavation.
/// </summary>
public sealed record TerrainEarthworkRevisionEvidence(
    string EvidenceId,
    string Source,
    string DatasetId,
    string SourceTerrainRevision,
    string ResultTerrainRevision,
    string CoordinateFrameId,
    string LinearUnit,
    string VerticalDatum,
    double VoxelSize,
    double VoxelVolume,
    int RemovedVoxelCount,
    int AddedVoxelCount,
    int ReclassifiedVoxelCount,
    double RemovedVolume,
    double AddedVolume,
    IReadOnlyList<TerrainEarthworkMaterialQuantity> RemovedMaterials,
    IReadOnlyList<TerrainEarthworkMaterialQuantity> AddedMaterials)
{
    /// <summary>Total cut plus fill handling volume; this is not net volume or mass.</summary>
    public double TotalMovedVolume => RemovedVolume + AddedVolume;

    /// <summary>Volume unit derived from the Physics revision's declared linear unit.</summary>
    public string VolumeUnit => $"{LinearUnit}^3";

    /// <summary>
    /// Projects total measured voxel movement into the existing project-owned site-preparation
    /// evidence contract. The richer cut/fill and material breakdown remains available here.
    /// </summary>
    public SitePreparationEvidence ToSitePreparationEvidence()
    {
        if (TotalMovedVolume <= 0 || !double.IsFinite(TotalMovedVolume))
            throw new InvalidOperationException("A zero-movement terrain diff cannot complete an earthworks operation.");
        return new SitePreparationEvidence(
            EvidenceId,
            ResultTerrainRevision,
            $"physics.geological-voxel-diff:{DatasetId}:{SourceTerrainRevision}->{ResultTerrainRevision}:{Source}",
            Quantity: TotalMovedVolume,
            QuantityUnit: VolumeUnit);
    }
}
