using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class ConstructionMaterialAssertions
{
    public static void Run()
    {
        var materials = ConstructionMaterialCatalog.All;
        if (materials.Count != 9)
            throw new InvalidOperationException("FAIL: the initial material seed contains exactly three families by three grades.");

        foreach (var family in Enum.GetValues<ConstructionMaterialFamily>())
        foreach (var grade in Enum.GetValues<ConstructionMaterialGrade>())
        {
            var id = $"{family.ToString().ToLowerInvariant()}.{(grade == ConstructionMaterialGrade.HeavyArmour ? "heavy-armour" : grade.ToString().ToLowerInvariant())}";
            var material = ConstructionMaterialCatalog.Get(id);
            if (!material.IsValid || material.Family != family || material.Grade != grade)
                throw new InvalidOperationException($"FAIL: material '{id}' has a valid, explicit family/grade property profile.");
        }

        if (materials.Values.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != 9)
            throw new InvalidOperationException("FAIL: every foundational material identity is unique.");

        if (materials.Values.Any(item => !item.Properties.IsValid))
            throw new InvalidOperationException("FAIL: all material physical and manufacturing properties are finite and within their declared domains.");

        var civilianMetal = ConstructionMaterialCatalog.Get("metal.civilian");
        var militaryMetal = ConstructionMaterialCatalog.Get("metal.military");
        var heavyMetal = ConstructionMaterialCatalog.Get("metal.heavy-armour");
        if (civilianMetal.Properties.DensityKgPerCubicMetre == militaryMetal.Properties.DensityKgPerCubicMetre
            || militaryMetal.Properties.TensileStrengthMegaPascals == heavyMetal.Properties.TensileStrengthMegaPascals)
            throw new InvalidOperationException("FAIL: grades are distinct material profiles, not aliases or a single universal multiplier.");

        try
        {
            ConstructionMaterialCatalog.Get("metal.legendary");
            throw new InvalidOperationException("FAIL: unknown material identities must not silently resolve.");
        }
        catch (KeyNotFoundException)
        {
            // Expected: material identity is explicit and unknown grades are not invented.
        }
    }
}
