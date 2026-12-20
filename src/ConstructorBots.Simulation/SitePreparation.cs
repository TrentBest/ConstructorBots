namespace ConstructorBots.Simulation;

/// <summary>
/// Project-owned, evidence-led site preparation record. This records construction
/// method progress and provenance; it does not calculate earthwork geometry or certify
/// geotechnical/structural suitability. Those facts must come from the terrain/Physics
/// and inspection systems before evidence is accepted.
/// </summary>
public enum SitePreparationStage
{
    Natural,
    Surveyed,
    Cleared,
    TopsoilStripped,
    EarthworksComplete,
    FormationAccepted
}

public sealed record SitePreparationEvidence(
    string EvidenceId,
    string TerrainRevision,
    string Source,
    double? SurveyCoveragePercent = null,
    double? Quantity = null,
    string? QuantityUnit = null,
    IReadOnlyList<string>? SupportingEvidenceIds = null);

public sealed class SitePreparationPlan
{
    private readonly List<SitePreparationEvidence> _evidence = new();

    public SitePreparationPlan(string projectId, string designElementId, long designPlanRevision)
    {
        if (string.IsNullOrWhiteSpace(projectId)) throw new ArgumentException("A project ID is required.", nameof(projectId));
        if (string.IsNullOrWhiteSpace(designElementId)) throw new ArgumentException("A design element ID is required.", nameof(designElementId));
        if (designPlanRevision < 0) throw new ArgumentOutOfRangeException(nameof(designPlanRevision));
        ProjectId = projectId;
        DesignElementId = designElementId;
        DesignPlanRevision = designPlanRevision;
    }

    public string ProjectId { get; }
    public string DesignElementId { get; }
    public long DesignPlanRevision { get; }
    public SitePreparationStage Stage { get; private set; } = SitePreparationStage.Natural;
    public IReadOnlyList<SitePreparationEvidence> Evidence => _evidence.AsReadOnly();

    public void RecordSurvey(SitePreparationEvidence evidence)
    {
        RequireStage(SitePreparationStage.Natural);
        Validate(evidence);
        if (evidence.SurveyCoveragePercent is not double coverage || coverage <= 0 || coverage > 100)
            throw new ArgumentException("Survey evidence must declare coverage greater than zero and no more than 100 percent.", nameof(evidence));
        Record(SitePreparationStage.Surveyed, evidence);
    }

    public void RecordClearing(SitePreparationEvidence evidence)
    {
        RequireStage(SitePreparationStage.Surveyed);
        ValidateQuantity(evidence, "Clearing");
        Record(SitePreparationStage.Cleared, evidence);
    }

    public void RecordTopsoilStrip(SitePreparationEvidence evidence)
    {
        RequireStage(SitePreparationStage.Cleared);
        ValidateQuantity(evidence, "Topsoil stripping");
        Record(SitePreparationStage.TopsoilStripped, evidence);
    }

    public void RecordEarthworks(SitePreparationEvidence evidence)
    {
        if (Stage is not (SitePreparationStage.Cleared or SitePreparationStage.TopsoilStripped))
            throw new InvalidOperationException("Earthworks require surveyed and cleared ground; topsoil stripping may be omitted only when the selected method does not require it.");
        ValidateQuantity(evidence, "Earthworks");
        Record(SitePreparationStage.EarthworksComplete, evidence);
    }

    public void AcceptFormation(SitePreparationEvidence evidence)
    {
        RequireStage(SitePreparationStage.EarthworksComplete);
        Validate(evidence);
        if (evidence.SupportingEvidenceIds is not { Count: > 0 }
            || evidence.SupportingEvidenceIds.Any(string.IsNullOrWhiteSpace)
            || evidence.SupportingEvidenceIds.Distinct(StringComparer.Ordinal).Count() != evidence.SupportingEvidenceIds.Count)
            throw new ArgumentException("Formation acceptance requires distinct, non-empty supporting inspection or test evidence IDs.", nameof(evidence));
        Record(SitePreparationStage.FormationAccepted, evidence);
    }

    private void Record(SitePreparationStage next, SitePreparationEvidence evidence)
    {
        if (_evidence.Any(item => StringComparer.Ordinal.Equals(item.EvidenceId, evidence.EvidenceId)))
            throw new InvalidOperationException($"Site preparation evidence {evidence.EvidenceId} was already recorded.");
        _evidence.Add(evidence with
        {
            SupportingEvidenceIds = evidence.SupportingEvidenceIds is null
                ? Array.Empty<string>()
                : Array.AsReadOnly(evidence.SupportingEvidenceIds.ToArray())
        });
        Stage = next;
    }

    private void RequireStage(SitePreparationStage expected)
    {
        if (Stage != expected) throw new InvalidOperationException($"Site preparation for {ProjectId} is {Stage}; expected {expected}.");
    }

    private static void Validate(SitePreparationEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        if (string.IsNullOrWhiteSpace(evidence.EvidenceId)
            || string.IsNullOrWhiteSpace(evidence.TerrainRevision)
            || string.IsNullOrWhiteSpace(evidence.Source))
            throw new ArgumentException("Site preparation evidence needs an ID, terrain revision, and source.");
        if (evidence.SurveyCoveragePercent is double coverage && (!double.IsFinite(coverage) || coverage < 0 || coverage > 100))
            throw new ArgumentOutOfRangeException(nameof(evidence), "Survey coverage must be between zero and 100 percent.");
    }

    private static void ValidateQuantity(SitePreparationEvidence evidence, string operation)
    {
        Validate(evidence);
        if (evidence.Quantity is not double quantity || !double.IsFinite(quantity) || quantity <= 0
            || string.IsNullOrWhiteSpace(evidence.QuantityUnit))
            throw new ArgumentException($"{operation} evidence must declare a positive measured quantity and its unit.", nameof(evidence));
    }
}
