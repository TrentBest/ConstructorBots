using ConstructorBots.Experience;
using ConstructorBots.Simulation;

internal static class PlayerMineDutySessionAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    public static void Run()
    {
        var unpreparedYard = new FabricationYardSession();
        var unpreparedGarage = new PlayerMineDutySession(unpreparedYard);
        var unpreparedBuild = unpreparedGarage.Build("heavy-wheels", "hauler-motor");
        Check(unpreparedBuild.HasBuild && unpreparedBuild.DryMass == 58
            && unpreparedBuild.PayloadCapacity == 4 && unpreparedBuild.MaximumGrossMass == 60
            && unpreparedBuild.RuntimeTools.Contains(nameof(VehicleTool.MiningDrill), StringComparison.Ordinal)
            && unpreparedBuild.RuntimeTools.Contains(nameof(VehicleTool.CargoHandling), StringComparison.Ordinal),
            "the player garage assembles a road-envelope architecture and derives runtime tools from mounted transactors");
        unpreparedGarage.AdvanceProving();
        var commissioned = unpreparedGarage.AdvanceProving();
        Check(commissioned.IsCommissioned && commissioned.CurrentNode == "construction-site",
            "the exact architecture traversal receipt commissions the same player vehicle at the live Yard mine endpoint");
        try
        {
            unpreparedGarage.AssignMineDuty();
            throw new InvalidOperationException("FAIL: an unpaved/unassigned Yard lane must reject player production assignment.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("paved first lane", StringComparison.Ordinal))
        {
        }
        Check(unpreparedYard.PlayerMineHaulerId is null
            && unpreparedYard.GetVehicleNode(PlayerMineDutySession.VehicleId) == "construction-site",
            "failed production admission must not fabricate a lane assignment or move the player vehicle");

        var yard = new FabricationYardSession();
        var bridge = yard.DispatchBridgeKit();
        for (var i = 1; i <= 20 && bridge.Status != ResourceDeliveryOrderStatus.Completed; i++)
            bridge = yard.AdvanceBridgeKitOrder($"player-bridge-{i}");
        var ore = yard.DispatchRawOre();
        for (var i = 1; i <= 20 && ore.Status != ResourceDeliveryOrderStatus.Completed; i++)
            ore = yard.AdvanceRawOreOrder($"player-ore-{i}");
        Check(bridge.Status == ResourceDeliveryOrderStatus.Completed
            && ore.Status == ResourceDeliveryOrderStatus.Completed,
            "the Yard receives its project-bound paving materials before player mine duty is staged");
        yard.AdvanceConstruction(3);
        yard.AssignServiceHauler();
        Check(yard.CanAssignPlayerMineHauler,
            "the Yard fixture handoff requires a paved, operational, idle scenario hauler at the mine endpoint");

        var garage = new PlayerMineDutySession(yard);
        var rejected = garage.Build("heavy-wheels", "utility-motor");
        Check(!rejected.HasBuild && rejected.Status == "BUILD REJECTED"
            && yard.GetVehicleNode(PlayerMineDutySession.VehicleId) is null,
            "underpowered architecture is rejected before player vehicle registration");
        var built = garage.Build("heavy-wheels", "hauler-motor");
        Check(built.HasBuild && built.DryMass == 58 && built.Propulsion == 24
            && built.MaximumGrossMass == 60 && built.PayloadCapacity == 4,
            "the production build retains the paved-road 60 gross limit without falsifying architecture mass");
        garage.AdvanceProving();
        var proved = garage.AdvanceProving();
        Check(proved.IsCommissioned && proved.CurrentNode == "construction-site"
            && yard.GetVehicleNode(PlayerMineDutySession.VehicleId) == "construction-site",
            "the exact architecture-bound receipt is consumed before mine-road registration");

        var assigned = garage.AssignMineDuty();
        Check(assigned.IsAssignedMineDuty
            && yard.PlayerMineHaulerId == PlayerMineDutySession.VehicleId
            && yard.Snapshot().LaneIsOperational
            && yard.GetVehicleNode(PlayerMineDutySession.VehicleId) == "construction-site",
            "Yard releases only its idle scenario fixture and assigns the commissioned player vehicle through production admission");

        var first = garage.DeliverMineOre();
        Check(first.DeliveredOre == 1 && first.MineStock == 9 && first.YardRawOre == 1
            && first.CurrentNode == "construction-site",
            "the player-built hauler completes a real production extraction/delivery/return cycle");
        var second = garage.DeliverMineOre();
        Check(second.DeliveredOre == 2 && second.MineStock == 8 && second.YardRawOre == 2,
            "the same production player vehicle completes a repeatable second mine delivery cycle");

        var recalled = garage.RecallToYard();
        Check(recalled.IsRecalled && recalled.CurrentNode == "yard"
            && yard.GetVehicleNode(PlayerMineDutySession.VehicleId) == "yard"
            && yard.PlayerMineHaulerId is null,
            "the player hauler releases safely at the mine endpoint and returns over the shared Yard route");
    }
}