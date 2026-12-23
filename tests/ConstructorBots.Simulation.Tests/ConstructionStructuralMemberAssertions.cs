using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class ConstructionStructuralMemberAssertions
{
    public static void Run()
    {
        const double length = 8.0;
        const double area = 0.01;
        const double secondMoment = 0.00002;
        var civilian = ConstructionStructuralMember.Create("member-civilian", "metal.civilian",
            length, area, secondMoment);
        var heavy = ConstructionStructuralMember.Create("member-heavy", "metal.heavy-armour",
            length, area, secondMoment);

        var expectedMass = 7850 * area * length;
        if (Math.Abs(civilian.MassKilograms - expectedMass) > 1e-9)
            throw new InvalidOperationException("FAIL: member mass must derive from material density and SI geometry.");
        if (civilian.MaterialId != "metal.civilian"
            || civilian.MaterialProfileVersionId != ConstructionStructuralMember.MaterialProfileVersion
            || civilian.LengthMetres != length
            || civilian.CrossSectionAreaSquareMetres != area
            || civilian.SecondMomentOfAreaMetresToFourth != secondMoment)
            throw new InvalidOperationException("FAIL: structural member retains explicit material provenance and geometry.");
        if (heavy.MassKilograms <= civilian.MassKilograms)
            throw new InvalidOperationException("FAIL: different material densities produce different member mass for identical geometry.");
        if (civilian.Material.Properties.TensileStrengthMegaPascals
            != ConstructionMaterialCatalog.Get("metal.civilian").Properties.TensileStrengthMegaPascals)
            throw new InvalidOperationException("FAIL: member retains its exact catalog property profile.");

        Throws<ArgumentException>(() => ConstructionStructuralMember.Create("", "metal.civilian", length, area, secondMoment),
            "member identity is required");
        Throws<ArgumentOutOfRangeException>(() => ConstructionStructuralMember.Create("bad-length", "metal.civilian", 0, area, secondMoment),
            "length must be positive");
        Throws<ArgumentOutOfRangeException>(() => ConstructionStructuralMember.Create("bad-area", "metal.civilian", length, double.NaN, secondMoment),
            "area must be finite");
        Throws<ArgumentOutOfRangeException>(() => ConstructionStructuralMember.Create("bad-inertia", "metal.civilian", length, area, 0),
            "second moment must be positive");
        Throws<KeyNotFoundException>(() => ConstructionStructuralMember.Create("unknown-material", "metal.legendary", length, area, secondMoment),
            "unknown material profiles fail explicitly");
    }

    private static void Throws<TException>(Action action, string description) where TException : Exception
    {
        try
        {
            action();
            throw new InvalidOperationException($"FAIL: {description}.");
        }
        catch (TException)
        {
            // Expected validation failure.
        }
    }
}
