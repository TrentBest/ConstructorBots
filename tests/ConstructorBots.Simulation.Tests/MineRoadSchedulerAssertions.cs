using ConstructorBots.Simulation;

internal static class MineRoadSchedulerAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("scheduler-mine", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("scheduler-pallet-a", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("scheduler-pallet-b", 1, 1));

        var palletAStock = new Inventory();
        var palletBStock = new Inventory();
        simulation.AddFacility(new Facility("scheduler-pallet-a", "scheduler-pallet-a", FacilityKind.Pallet, palletAStock));
        simulation.AddFacility(new Facility("scheduler-pallet-b", "scheduler-pallet-b", FacilityKind.Pallet, palletBStock));
        simulation.AddScenarioVehicle(new Vehicle("scheduler-hauler-a", VehicleRole.Miner, "scheduler-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));
        simulation.AddScenarioVehicle(new Vehicle("scheduler-hauler-b", VehicleRole.Miner, "scheduler-mine", 20, 4,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling));

        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 20, 10, 2),
            new RoadClassSpecification(RoadSurface.Pavement, 40, 30, 1));
        var mine = roads.RegisterMine("scheduler-mine", "scheduler-mine", ResourceKind.RawOre,
            stock: 20, extractionPerCycle: 4);
        roads.Destinations.RegisterPallet("scheduler-destination-a", "scheduler-pallet-a", storageCapacity: 20);
        roads.Destinations.RegisterPallet("scheduler-destination-b", "scheduler-pallet-b", storageCapacity: 20);
        roads.ConnectDestinationRoad("scheduler-lane-a", mine.Id, "scheduler-destination-a", receiverThroughputPerCycle: 4);
        roads.ConnectDestinationRoad("scheduler-lane-b", mine.Id, "scheduler-destination-b", receiverThroughputPerCycle: 4);
        roads.RegisterVehicleProfile("scheduler-hauler-a", new RoadVehicleProfile(4, 1));
        roads.RegisterVehicleProfile("scheduler-hauler-b", new RoadVehicleProfile(4, 1));
        roads.AssignScenarioVehicle("scheduler-lane-a", "scheduler-hauler-a");
        roads.AssignScenarioVehicle("scheduler-lane-b", "scheduler-hauler-b");

        var tripA = roads.BeginDeliveryCycle("scheduler-lane-a");
        var tripB = roads.BeginDeliveryCycle("scheduler-lane-b");
        if (tripA.Stage != MineDeliveryStage.Outbound || tripB.Stage != MineDeliveryStage.Outbound
            || mine.Stock != 12)
            throw new InvalidOperationException("FAIL: independently assigned lanes must begin separate finite extraction trips.");

        var noCompletions = roads.AdvanceAllLanes(1);
        if (noCompletions.Count != 0 || tripA.RemainingTicks != 1 || tripB.RemainingTicks != 1
            || tripA.Stage != MineDeliveryStage.Outbound || tripB.Stage != MineDeliveryStage.Outbound)
            throw new InvalidOperationException("FAIL: one shared tick must advance every active lane exactly once.");

        roads.AdvanceAllLanes(1);
        if (tripA.Stage != MineDeliveryStage.Returning || tripB.Stage != MineDeliveryStage.Returning
            || palletAStock[ResourceKind.RawOre] != 4 || palletBStock[ResourceKind.RawOre] != 4
            || simulation.Vehicles["scheduler-hauler-a"].NodeId != "scheduler-pallet-a"
            || simulation.Vehicles["scheduler-hauler-b"].NodeId != "scheduler-pallet-b")
            throw new InvalidOperationException("FAIL: simultaneous outbound arrivals must deliver to each lane's own receiver.");

        var completed = roads.AdvanceAllLanes(2);
        if (completed.Count != 2
            || completed[0].LaneId != "scheduler-lane-a"
            || completed[1].LaneId != "scheduler-lane-b"
            || tripA.Stage != MineDeliveryStage.Completed || tripB.Stage != MineDeliveryStage.Completed
            || simulation.Vehicles["scheduler-hauler-a"].NodeId != "scheduler-mine"
            || simulation.Vehicles["scheduler-hauler-b"].NodeId != "scheduler-mine"
            || simulation.Vehicles["scheduler-hauler-a"].CargoCount != 0
            || simulation.Vehicles["scheduler-hauler-b"].CargoCount != 0)
            throw new InvalidOperationException("FAIL: the shared tick stream must complete both physical round trips in stable lane order.");

        var extraction = simulation.CargoTransfers
            .Where(item => item.Source.Kind == CargoEndpointKind.Mine)
            .Sum(item => item.Manifest.TotalQuantity);
        var deliveries = simulation.CargoTransfers
            .Where(item => item.Destination.Kind == CargoEndpointKind.Facility)
            .Sum(item => item.Manifest.TotalQuantity);
        if (extraction != 8 || deliveries != 8 || mine.Stock != 12)
            throw new InvalidOperationException("FAIL: concurrent lane scheduling must conserve the exact extracted and delivered cargo quantity.");

        try
        {
            roads.AdvanceAllLanes(0);
            throw new InvalidOperationException("FAIL: the shared scheduler must reject non-positive tick counts.");
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }
}
