namespace ConstructorBots.Simulation;

/// <summary>Foundational material families. The catalog is intentionally extensible.</summary>
public enum ConstructionMaterialFamily
{
    Metal,
    Concrete,
    Plastic
}

/// <summary>Initial game-economy grades; these are not real-world certification classes.</summary>
public enum ConstructionMaterialGrade
{
    Civilian,
    Military,
    HeavyArmour
}

/// <summary>
/// Physical and production properties used by downstream Physics and fabrication models.
/// Strength/modulus/density are SI quantities; normalized indices are game-tuning inputs
/// in the inclusive range [0, 1], not certified engineering values.
/// </summary>
public sealed record ConstructionMaterialProperties(
    double DensityKgPerCubicMetre,
    double TensileStrengthMegaPascals,
    double CompressiveStrengthMegaPascals,
    double ElasticModulusGigaPascals,
    double ToughnessIndex,
    double FatigueResistanceIndex,
    double ThermalResistanceIndex,
    double CorrosionResistanceIndex,
    double ManufacturabilityIndex)
{
    public bool IsValid =>
        double.IsFinite(DensityKgPerCubicMetre) && DensityKgPerCubicMetre > 0
        && double.IsFinite(TensileStrengthMegaPascals) && TensileStrengthMegaPascals > 0
        && double.IsFinite(CompressiveStrengthMegaPascals) && CompressiveStrengthMegaPascals > 0
        && double.IsFinite(ElasticModulusGigaPascals) && ElasticModulusGigaPascals > 0
        && IsUnit(ToughnessIndex) && IsUnit(FatigueResistanceIndex)
        && IsUnit(ThermalResistanceIndex) && IsUnit(CorrosionResistanceIndex)
        && IsUnit(ManufacturabilityIndex);

    private static bool IsUnit(double value) => double.IsFinite(value) && value is >= 0 and <= 1;
}

/// <summary>
/// A material identity and its initial property profile. Values are fictional game
/// balance seeds and must not be presented as real-world design allowables.
/// </summary>
public sealed record ConstructionMaterialSpecification(
    string Id,
    ConstructionMaterialFamily Family,
    ConstructionMaterialGrade Grade,
    ConstructionMaterialProperties Properties)
{
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Id)
        && Enum.IsDefined(Family)
        && Enum.IsDefined(Grade)
        && Properties is not null
        && Properties.IsValid;
}

/// <summary>
/// Nine foundational material definitions. New families/grades can be registered through
/// data without changing construction-part or assembly semantics.
/// </summary>
public static class ConstructionMaterialCatalog
{
    private static readonly IReadOnlyDictionary<string, ConstructionMaterialSpecification> Materials =
        new Dictionary<string, ConstructionMaterialSpecification>(StringComparer.Ordinal)
        {
            ["metal.civilian"] = Create("metal.civilian", ConstructionMaterialFamily.Metal, ConstructionMaterialGrade.Civilian,
                7850, 250, 400, 200, .45, .50, .35, .40, .85),
            ["metal.military"] = Create("metal.military", ConstructionMaterialFamily.Metal, ConstructionMaterialGrade.Military,
                8050, 650, 700, 210, .70, .80, .50, .65, .60),
            ["metal.heavy-armour"] = Create("metal.heavy-armour", ConstructionMaterialFamily.Metal, ConstructionMaterialGrade.HeavyArmour,
                8250, 1100, 1250, 215, .90, .90, .75, .80, .35),
            ["concrete.civilian"] = Create("concrete.civilian", ConstructionMaterialFamily.Concrete, ConstructionMaterialGrade.Civilian,
                2250, 3, 30, 28, .30, .35, .40, .45, .90),
            ["concrete.military"] = Create("concrete.military", ConstructionMaterialFamily.Concrete, ConstructionMaterialGrade.Military,
                2450, 8, 65, 38, .55, .65, .65, .65, .60),
            ["concrete.heavy-armour"] = Create("concrete.heavy-armour", ConstructionMaterialFamily.Concrete, ConstructionMaterialGrade.HeavyArmour,
                2850, 12, 100, 45, .75, .80, .85, .80, .35),
            ["plastic.civilian"] = Create("plastic.civilian", ConstructionMaterialFamily.Plastic, ConstructionMaterialGrade.Civilian,
                1100, 35, 55, 2.5, .45, .35, .30, .40, .95),
            ["plastic.military"] = Create("plastic.military", ConstructionMaterialFamily.Plastic, ConstructionMaterialGrade.Military,
                1450, 90, 130, 8, .75, .70, .65, .70, .65),
            ["plastic.heavy-armour"] = Create("plastic.heavy-armour", ConstructionMaterialFamily.Plastic, ConstructionMaterialGrade.HeavyArmour,
                1850, 160, 220, 18, .90, .85, .90, .85, .40)
        };

    public static IReadOnlyDictionary<string, ConstructionMaterialSpecification> All => Materials;

    public static ConstructionMaterialSpecification Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Materials.TryGetValue(id, out var material)
            ? material
            : throw new KeyNotFoundException($"Unknown construction material '{id}'.");
    }

    private static ConstructionMaterialSpecification Create(string id, ConstructionMaterialFamily family,
        ConstructionMaterialGrade grade, double density, double tensile, double compressive, double modulus,
        double toughness, double fatigue, double thermal, double corrosion, double manufacturability) =>
        new(id, family, grade, new ConstructionMaterialProperties(density, tensile, compressive, modulus,
            toughness, fatigue, thermal, corrosion, manufacturability));
}
