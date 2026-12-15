using ConstructorBots.Experience;

namespace ConstructorBots.Simulation.Tests;

internal static class PlayerGarageSessionAssertions
{
    public static void Run()
    {
        var garage = new PlayerGarageSession();
        var rejected = garage.Build("standard-wheels", "utility-motor");
        if (rejected.HasBuild || rejected.Status != "BUILD REJECTED" || !rejected.Message.Contains("No vehicle was registered", StringComparison.Ordinal))
            throw new InvalidOperationException("FAIL: underpowered garage builds must be rejected before vehicle registration or enrollment.");

        var built = garage.Build("heavy-wheels", "hauler-motor");
        if (!built.HasBuild || built.DryMass != 73 || built.PayloadCapacity != 4 || built.Propulsion != 24
            || !built.Mobility.Contains("Wheels / Large", StringComparison.Ordinal)
            || built.IsCommissioned || built.CompletedCheckpoints != 0)
            throw new InvalidOperationException("FAIL: the garage must expose the exact calculated resultant before proving.");

        var first = garage.AdvanceProving();
        if (first.CompletedCheckpoints != 1 || first.IsCommissioned || first.Status != "PROVING 1/2")
            throw new InvalidOperationException("FAIL: one visitor command must advance exactly one proving checkpoint without commissioning early.");

        var second = garage.AdvanceProving();
        if (second.CompletedCheckpoints != 2 || !second.IsCommissioned || second.Status != "COMMISSIONED")
            throw new InvalidOperationException("FAIL: completing the ordered route must consume the exact traversal receipt and commission the built vehicle.");

        var recalled = garage.RecallToYard();
        if (!recalled.IsRecalled || recalled.CurrentNode != "garage" || recalled.Status != "OPERATIONAL / RECALLED")
            throw new InvalidOperationException("FAIL: only a commissioned vehicle may use ordinary operational movement.");
    }
}
