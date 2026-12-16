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

        var yard = new FabricationYardSession();
        var yardGarage = new PlayerGarageSession(yard);
        var yardBuild = yardGarage.Build("heavy-wheels", "hauler-motor");
        if (!yardBuild.HasBuild || yard.GetVehicleNode("player-yard-hauler") != "yard")
            throw new InvalidOperationException("FAIL: a browser garage built against the Yard must register its player vehicle in the Yard's authoritative Simulation.");
        yardGarage.AdvanceProving();
        var yardCommissioned = yardGarage.AdvanceProving();
        if (!yardCommissioned.IsCommissioned || yard.GetVehicleNode("player-yard-hauler") != "construction-site")
            throw new InvalidOperationException("FAIL: the shared-world proving traversal must move and commission the same Yard-registered player vehicle at the live mine endpoint.");
        var yardRecalled = yardGarage.RecallToYard();
        if (!yardRecalled.IsRecalled || yard.GetVehicleNode("player-yard-hauler") != "yard")
            throw new InvalidOperationException("FAIL: operational recall must use the Yard's live track network and return the same player vehicle to the Yard.");
    }
}
