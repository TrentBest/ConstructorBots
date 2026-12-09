using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class VehicleMobilityAssertions
{
    public static void Run()
    {
        var game = new Simulation();
        game.Tracks.AddNode(new TrackNode("mobility-mine", 0, 0));
        game.Tracks.AddNode(new TrackNode("mobility-receiver", 2, 0));
        game.AddFacility(new Facility("mobility-receiver", "mobility-receiver", FacilityKind.ResourceDump, new Inventory()));
        game.AddVehicle(new Vehicle("medium-wheel-miner", VehicleRole.Miner, "mobility-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        game.AddVehicle(new Vehicle("large-wheel-miner", VehicleRole.Miner, "mobility-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var dirt = new RoadClassSpecification(RoadSurface.Dirt, 20, 12, 5,
            new RoadMobilityRequirement(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large));
        var pavement = new RoadClassSpecification(RoadSurface.Pavement, 40, 24, 2);
        var roads = new MineRoadSystem(game, dirt, pavement);
        var mine = roads.RegisterMine("mobility-mine-resource", "mobility-mine", ResourceKind.RawOre, 10, 2);
        roads.ConnectDirtRoad("mobility-lane", mine.Id, "mobility-receiver", 4);

        roads.RegisterVehicleProfile("medium-wheel-miner", new RoadVehicleProfile(4, 1,
            new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Medium)));
        var eventCount = game.Events.Count;
        try
        {
            roads.AssignVehicle("mobility-lane", "medium-wheel-miner");
            throw new InvalidOperationException("FAIL: medium wheels must not satisfy the configured large-wheel dirt rule.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("incompatible with Dirt", StringComparison.Ordinal))
        {
        }
        if (roads.Lanes["mobility-lane"].AssignedVehicleId is not null || game.Events.Count != eventCount)
            throw new InvalidOperationException("FAIL: rejected mobility assignment must not mutate lane ownership or emit an assignment event.");

        roads.RegisterVehicleProfile("large-wheel-miner", new RoadVehicleProfile(4, 1,
            new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large)));
        roads.AssignVehicle("mobility-lane", "large-wheel-miner");
        if (roads.Lanes["mobility-lane"].AssignedVehicleId != "large-wheel-miner")
            throw new InvalidOperationException("FAIL: an explicitly compatible large-wheel vehicle should be assignable.");

        var maglevRequirement = new RoadMobilityRequirement(MobilityInterfaceKind.Maglev,
            MobilityInterfaceSize.Medium, MobilityInterfaceSize.Large);
        if (!maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Maglev, MobilityInterfaceSize.Large))
            || maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Wheels, MobilityInterfaceSize.Large))
            || maglevRequirement.Accepts(new VehicleMobilityProfile(MobilityInterfaceKind.Maglev, MobilityInterfaceSize.ExtraLarge)))
            throw new InvalidOperationException("FAIL: configured mobility kind and size must both match; unconfigured sizes remain rejected.");

        try
        {
            _ = new RoadMobilityRequirement(MobilityInterfaceKind.Wheels);
            throw new InvalidOperationException("FAIL: a mobility requirement without allowed sizes must be rejected.");
        }
        catch (ArgumentException)
        {
        }
    }
}
