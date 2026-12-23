namespace ConstructorBots.Simulation;

/// <summary>
/// A prismatic structural-member input derived from an explicitly identified material
/// profile and SI geometry. This is an input/provenance record, not a strength solver.
/// </summary>
public sealed record ConstructionStructuralMember
{
    public const string MaterialProfileVersion = "fictional-game-balance-v1";

    private ConstructionStructuralMember(string id, string materialId, double lengthMetres,
        double crossSectionAreaSquareMetres, double secondMomentOfAreaMetresToFourth,
        double massKilograms, ConstructionMaterialSpecification material)
    {
        Id = id;
        MaterialId = materialId;
        MaterialProfileVersionId = MaterialProfileVersion;
        LengthMetres = lengthMetres;
        CrossSectionAreaSquareMetres = crossSectionAreaSquareMetres;
        SecondMomentOfAreaMetresToFourth = secondMomentOfAreaMetresToFourth;
        MassKilograms = massKilograms;
        Material = material;
    }

    public string Id { get; }
    public string MaterialId { get; }
    public string MaterialProfileVersionId { get; }
    public double LengthMetres { get; }
    public double CrossSectionAreaSquareMetres { get; }
    public double SecondMomentOfAreaMetresToFourth { get; }
    public double MassKilograms { get; }
    public ConstructionMaterialSpecification Material { get; }

    /// <summary>
    /// Creates a prismatic member using a catalog material profile. Area and second
    /// moment are supplied by the authored cross-section geometry; mass is derived.
    /// Fictional catalog properties remain game inputs, not certified allowables.
    /// </summary>
    public static ConstructionStructuralMember Create(string id, string materialId,
        double lengthMetres, double crossSectionAreaSquareMetres,
        double secondMomentOfAreaMetresToFourth)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Structural member ID is required.", nameof(id));
        if (!double.IsFinite(lengthMetres) || lengthMetres <= 0)
            throw new ArgumentOutOfRangeException(nameof(lengthMetres));
        if (!double.IsFinite(crossSectionAreaSquareMetres) || crossSectionAreaSquareMetres <= 0)
            throw new ArgumentOutOfRangeException(nameof(crossSectionAreaSquareMetres));
        if (!double.IsFinite(secondMomentOfAreaMetresToFourth) || secondMomentOfAreaMetresToFourth <= 0)
            throw new ArgumentOutOfRangeException(nameof(secondMomentOfAreaMetresToFourth));

        var material = ConstructionMaterialCatalog.Get(materialId);
        var mass = material.Properties.DensityKgPerCubicMetre
            * crossSectionAreaSquareMetres * lengthMetres;
        if (!double.IsFinite(mass) || mass <= 0)
            throw new ArgumentOutOfRangeException(nameof(lengthMetres), "Derived member mass must be finite and positive.");

        return new ConstructionStructuralMember(id, materialId, lengthMetres,
            crossSectionAreaSquareMetres, secondMomentOfAreaMetresToFourth, mass, material);
    }
}
