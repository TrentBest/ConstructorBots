using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class DomainRouteNetworkAssertions
{
    public static void Run()
    {
        var air = new AirRouteNetwork();
        air.AddWaypoint(new AirWaypoint("air-origin", 0, 0, 10));
        air.AddWaypoint(new AirWaypoint("air-mid", 5, 0, 12));
        air.AddWaypoint(new AirWaypoint("air-destination", 10, 0, 10));
        air.AddWaypoint(new AirWaypoint("air-island", 50, 50, 10));
        air.Add(new AirCorridor("air-climb", "air-origin", "air-mid", 3, 8, 15));
        air.Add(new AirCorridor("air-cruise", "air-mid", "air-destination", 2, 8, 15));
        var airRoute = air.FindRoute("air-origin", "air-destination");
        if (!airRoute.SequenceEqual(["air-climb", "air-cruise"]))
            throw new InvalidOperationException("FAIL: air route resolution must return the deterministic directed corridor sequence.");
        if (!air.ResolveRoute("air-origin", airRoute).Select(x => x.Id).SequenceEqual(airRoute))
            throw new InvalidOperationException("FAIL: air route resolution must preserve the ordered route.");
        Throws<InvalidOperationException>(() => air.FindRoute("air-island", "air-origin"),
            "disconnected air waypoints cannot produce a route");
        Throws<InvalidOperationException>(() => air.ResolveRoute("air-origin", ["air-cruise"]),
            "reversed/discontinuous air corridors cannot be traversed");
        Throws<InvalidOperationException>(() => air.ResolveRoute("air-origin", ["air-climb", "air-climb"]),
            "duplicate air corridor traversal is rejected");
        Throws<InvalidOperationException>(() => air.Add(new AirCorridor(
            "wrong-domain-air-corridor", "air-origin", "air-mid", 1, 8, 15, VehicleDomain.Water)),
            "water-domain corridors cannot enter the air topology");
        Throws<InvalidOperationException>(() => air.Add(new AirCorridor(
            "air-climb", "air-origin", "air-mid", 1, 8, 15)),
            "duplicate air corridor identifiers are rejected");
        Throws<InvalidOperationException>(() => air.AddWaypoint(new AirWaypoint("air-origin", 1, 1, 10)),
            "duplicate air waypoint identifiers are rejected");

        var water = new WaterRouteNetwork();
        water.AddWaypoint(new WaterWaypoint("water-origin", 0, 0, 8));
        water.AddWaypoint(new WaterWaypoint("water-channel", 5, 0, 6));
        water.AddWaypoint(new WaterWaypoint("water-destination", 10, 0, 8));
        water.AddWaypoint(new WaterWaypoint("water-island", 50, 50, 8));
        water.Add(new WaterwaySegment("water-channel-east", "water-origin", "water-channel", 2, 5));
        water.Add(new WaterwaySegment("water-channel-west", "water-channel", "water-destination", 2, 5));
        var waterRoute = water.FindRoute("water-origin", "water-destination");
        if (!waterRoute.SequenceEqual(["water-channel-east", "water-channel-west"]))
            throw new InvalidOperationException("FAIL: water route resolution must return the deterministic directed waterway sequence.");
        if (!water.ResolveRoute("water-origin", waterRoute).Select(x => x.Id).SequenceEqual(waterRoute))
            throw new InvalidOperationException("FAIL: water route resolution must preserve the ordered route.");
        Throws<InvalidOperationException>(() => water.FindRoute("water-island", "water-origin"),
            "disconnected water waypoints cannot produce a route");
        Throws<InvalidOperationException>(() => water.ResolveRoute("water-origin", ["water-channel-west"]),
            "reversed/discontinuous waterways cannot be traversed");
        Throws<InvalidOperationException>(() => water.ResolveRoute("water-origin", ["water-channel-east", "water-channel-east"]),
            "duplicate waterway traversal is rejected");
        Throws<InvalidOperationException>(() => water.Add(new WaterwaySegment(
            "wrong-domain-waterway", "water-origin", "water-channel", 1, 1, VehicleDomain.Air)),
            "air-domain corridors cannot enter the water topology");
        Throws<InvalidOperationException>(() => water.Add(new WaterwaySegment(
            "shallow-waterway", "water-origin", "water-channel", 1, 7)),
            "waterways cannot exceed an endpoint's available depth");
        Throws<InvalidOperationException>(() => water.Add(new WaterwaySegment(
            "water-channel-east", "water-origin", "water-channel", 1, 5)),
            "duplicate waterway identifiers are rejected");
        Throws<InvalidOperationException>(() => water.AddWaypoint(new WaterWaypoint("water-origin", 1, 1, 8)),
            "duplicate water waypoint identifiers are rejected");

        if (!air.FindRoute("air-origin", "air-origin").SequenceEqual(Array.Empty<string>())
            || !water.FindRoute("water-origin", "water-origin").SequenceEqual(Array.Empty<string>()))
            throw new InvalidOperationException("FAIL: same-waypoint route queries must be deterministic empty routes.");
        VerifyAssemblyAirWaterCommissioning();
        VerifyRestoredCommissioningAdmissionBoundaries();
        VerifyAirWaterMovementFailureAtomicity();
    }


    private static void VerifyAssemblyAirWaterCommissioning()
    {
        var airSimulation = new Simulation();
        airSimulation.AirRoutes.AddWaypoint(new AirWaypoint("assembly-air-start", 0, 0, 10));
        airSimulation.AirRoutes.AddWaypoint(new AirWaypoint("assembly-air-finish", 4, 0, 12));
        airSimulation.AirRoutes.Add(new AirCorridor("assembly-air-out", "assembly-air-start", "assembly-air-finish", 4, 8, 15));
        airSimulation.AirRoutes.Add(new AirCorridor("assembly-air-return", "assembly-air-finish", "assembly-air-start", 4, 8, 15));
        var aircraft = new Vehicle("assembly-aircraft", VehicleRole.General, "assembly-air-start", 30, 12);
        airSimulation.AddAirVehicle(aircraft);
        var airBuild = new VehicleAssemblyResultant("airframe", VehicleChassisKind.FixedWingAirframe,
            VehicleDomain.Air, Array.AsReadOnly(new[] { "wing", "engine" }), 20, 10, 40, 8,
            Array.Empty<VehicleMobilityProfile>());
        Throws<InvalidOperationException>(() => airSimulation.MoveAir(aircraft.Id, ["assembly-air-out"]),
            "an uncommissioned aircraft cannot enter operational air movement");
        if (aircraft.NodeId != "assembly-air-start" || aircraft.Energy != 30)
            throw new InvalidOperationException("FAIL: rejected air dispatch must not mutate position or energy.");
        var airTraversal = new VehicleTestDriveTraversal(airSimulation, aircraft.Id, airBuild,
            new VehicleTestDriveCourse("assembly-air-course", VehicleDomain.Air, 1, 5, 10),
            ["assembly-air-out"]);
        if (!airTraversal.AdvanceNextCheckpoint() || airTraversal.Status != VehicleTestDriveSessionStatus.Completed
            || aircraft.NodeId != "assembly-air-finish")
            throw new InvalidOperationException("FAIL: an assembly aircraft must complete its own directed air proving corridor.");
        var airReceipt = airTraversal.IssueReceipt();
        airSimulation.CommissionExistingVehicle(aircraft.Id, airBuild, airReceipt);
        airSimulation.MoveAir(aircraft.Id, ["assembly-air-return"]);
        if (aircraft.NodeId != "assembly-air-start" || aircraft.Energy != 22
            || !airSimulation.Events.Any(item => item.StartsWith("vehicle.air-moved:", StringComparison.Ordinal)))
            throw new InvalidOperationException("FAIL: commissioned aircraft must use authoritative air movement and its domain energy ledger.");

        var waterSimulation = new Simulation();
        waterSimulation.WaterRoutes.AddWaypoint(new WaterWaypoint("assembly-water-start", 0, 0, 8));
        waterSimulation.WaterRoutes.AddWaypoint(new WaterWaypoint("assembly-water-finish", 4, 0, 7));
        waterSimulation.WaterRoutes.Add(new WaterwaySegment("assembly-water-out", "assembly-water-start", "assembly-water-finish", 3, 5));
        waterSimulation.WaterRoutes.Add(new WaterwaySegment("assembly-water-return", "assembly-water-finish", "assembly-water-start", 3, 5));
        var vessel = new Vehicle("assembly-vessel", VehicleRole.General, "assembly-water-start", 30, 12);
        waterSimulation.AddWaterVehicle(vessel);
        var waterBuild = new VehicleAssemblyResultant("workboat", VehicleChassisKind.WorkboatHull,
            VehicleDomain.Water, Array.AsReadOnly(new[] { "hull", "propeller" }), 24, 12, 45, 7,
            Array.Empty<VehicleMobilityProfile>());
        Throws<InvalidOperationException>(() => waterSimulation.MoveWater(vessel.Id, ["assembly-water-out"]),
            "an uncommissioned vessel cannot enter operational water movement");
        var waterTraversal = new VehicleTestDriveTraversal(waterSimulation, vessel.Id, waterBuild,
            new VehicleTestDriveCourse("assembly-water-course", VehicleDomain.Water, 1, 5, 12),
            ["assembly-water-out"]);
        if (!waterTraversal.AdvanceNextCheckpoint() || waterTraversal.Status != VehicleTestDriveSessionStatus.Completed
            || vessel.NodeId != "assembly-water-finish")
            throw new InvalidOperationException("FAIL: an assembly vessel must complete its own directed water proving route.");
        var waterReceipt = waterTraversal.IssueReceipt();
        waterSimulation.CommissionExistingVehicle(vessel.Id, waterBuild, waterReceipt);
        waterSimulation.MoveWater(vessel.Id, ["assembly-water-return"]);
        if (vessel.NodeId != "assembly-water-start" || vessel.Energy != 24
            || !waterSimulation.Events.Any(item => item.StartsWith("vehicle.water-moved:", StringComparison.Ordinal)))
            throw new InvalidOperationException("FAIL: commissioned vessels must use authoritative water movement and its domain energy ledger.");
    }



    private static void VerifyRestoredCommissioningAdmissionBoundaries()
    {
        static Vehicle Restored(string id, string node) => Vehicle.RestoreState(new VehicleState(
            SchemaVersion: 1, Id: id, Role: VehicleRole.General, Tools: VehicleTool.None,
            NodeId: node, BatteryCapacity: 20, Energy: 20, CargoCapacity: 5,
            Cargo: new InventoryState(1, 5, Array.Empty<InventoryLineState>()), IsCommissioned: true));

        var air = new Simulation();
        air.AirRoutes.AddWaypoint(new AirWaypoint("restore-air", 0, 0, 10));
        var aircraft = Restored("restored-aircraft", "restore-air");
        var airEvents = air.Events.Count;
        Throws<InvalidOperationException>(() => air.AddAirVehicle(aircraft),
            "component-restored commissioning cannot bypass aircraft commissioning");
        if (air.Vehicles.ContainsKey(aircraft.Id) || air.Events.Count != airEvents)
            throw new InvalidOperationException("FAIL: rejected restored aircraft registration must be side-effect free.");
        Throws<InvalidOperationException>(() => air.RegisterManufacturedAirVehicle(aircraft),
            "component-restored commissioning cannot bypass manufactured aircraft registration");
        if (air.Vehicles.ContainsKey(aircraft.Id) || air.Events.Count != airEvents)
            throw new InvalidOperationException("FAIL: rejected manufactured aircraft registration must be side-effect free.");

        var water = new Simulation();
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("restore-water", 0, 0, 8));
        var vessel = Restored("restored-vessel", "restore-water");
        var waterEvents = water.Events.Count;
        Throws<InvalidOperationException>(() => water.AddWaterVehicle(vessel),
            "component-restored commissioning cannot bypass vessel commissioning");
        if (water.Vehicles.ContainsKey(vessel.Id) || water.Events.Count != waterEvents)
            throw new InvalidOperationException("FAIL: rejected restored vessel registration must be side-effect free.");
        Throws<InvalidOperationException>(() => water.RegisterManufacturedWaterVehicle(vessel),
            "component-restored commissioning cannot bypass manufactured vessel registration");
        if (water.Vehicles.ContainsKey(vessel.Id) || water.Events.Count != waterEvents)
            throw new InvalidOperationException("FAIL: rejected manufactured vessel registration must be side-effect free.");

        var player = new Simulation();
        player.Tracks.AddNode(new TrackNode("restore-player", 0, 0));
        var playerVehicle = Restored("restored-player", "restore-player");
        var playerEvents = player.Events.Count;
        Throws<InvalidOperationException>(() => player.RegisterPlayerBuiltVehicle(playerVehicle),
            "component-restored commissioning cannot bypass player-built vehicle commissioning");
        if (player.Vehicles.ContainsKey(playerVehicle.Id) || player.Events.Count != playerEvents)
            throw new InvalidOperationException("FAIL: rejected restored player vehicle registration must be side-effect free.");

        var manufactured = new Simulation();
        manufactured.Tracks.AddNode(new TrackNode("restore-manufactured", 0, 0));
        var manufacturedVehicle = Restored("restored-manufactured", "restore-manufactured");
        var manufacturedEvents = manufactured.Events.Count;
        Throws<InvalidOperationException>(() => manufactured.RegisterManufacturedVehicle(manufacturedVehicle),
            "component-restored commissioning cannot bypass manufactured ground vehicle registration");
        if (manufactured.Vehicles.ContainsKey(manufacturedVehicle.Id) || manufactured.Events.Count != manufacturedEvents)
            throw new InvalidOperationException("FAIL: rejected manufactured ground registration must be side-effect free.");
    }

    private static void VerifyAirWaterMovementFailureAtomicity()
    {
        var air = new Simulation();
        air.AirRoutes.AddWaypoint(new AirWaypoint("atomic-air-start", 0, 0, 10));
        air.AirRoutes.AddWaypoint(new AirWaypoint("atomic-air-finish", 5, 0, 12));
        air.AirRoutes.Add(new AirCorridor("atomic-air-out", "atomic-air-start", "atomic-air-finish", 5, 8, 15));
        air.AirRoutes.Add(new AirCorridor("atomic-air-return", "atomic-air-finish", "atomic-air-start", 5, 8, 15));
        var aircraft = new Vehicle("atomic-aircraft", VehicleRole.General, "atomic-air-start", 3, 10);
        aircraft.Cargo.Add(ResourceKind.RawOre, 2);
        air.AddAirVehicle(aircraft);
        var airEvents = air.Events.Count;
        Throws<InvalidOperationException>(() => air.MoveAir(aircraft.Id, ["atomic-air-out"]),
            "insufficient air propulsion energy rejects the entire route");
        if (aircraft.NodeId != "atomic-air-start" || aircraft.Energy != 3
            || aircraft.CargoCount != 2 || air.Events.Count != airEvents)
            throw new InvalidOperationException("FAIL: rejected air movement must preserve position, energy, cargo, and event history.");
        Throws<InvalidOperationException>(() => air.MoveAir(aircraft.Id, ["atomic-air-return"]),
            "a discontinuous air route rejects before movement");
        if (aircraft.NodeId != "atomic-air-start" || aircraft.Energy != 3
            || aircraft.CargoCount != 2 || air.Events.Count != airEvents)
            throw new InvalidOperationException("FAIL: invalid air topology must preserve position, energy, cargo, and event history.");

        var water = new Simulation();
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("atomic-water-start", 0, 0, 8));
        water.WaterRoutes.AddWaypoint(new WaterWaypoint("atomic-water-finish", 5, 0, 6));
        water.WaterRoutes.Add(new WaterwaySegment("atomic-water-out", "atomic-water-start", "atomic-water-finish", 5, 5));
        water.WaterRoutes.Add(new WaterwaySegment("atomic-water-return", "atomic-water-finish", "atomic-water-start", 5, 5));
        var vessel = new Vehicle("atomic-vessel", VehicleRole.General, "atomic-water-start", 3, 10);
        vessel.Cargo.Add(ResourceKind.RawOre, 2);
        water.AddWaterVehicle(vessel);
        var waterEvents = water.Events.Count;
        Throws<InvalidOperationException>(() => water.MoveWater(vessel.Id, ["atomic-water-out"]),
            "insufficient water propulsion energy rejects the entire route");
        if (vessel.NodeId != "atomic-water-start" || vessel.Energy != 3
            || vessel.CargoCount != 2 || water.Events.Count != waterEvents)
            throw new InvalidOperationException("FAIL: rejected water movement must preserve position, energy, cargo, and event history.");
        Throws<InvalidOperationException>(() => water.MoveWater(vessel.Id, ["atomic-water-return"]),
            "a discontinuous water route rejects before movement");
        if (vessel.NodeId != "atomic-water-start" || vessel.Energy != 3
            || vessel.CargoCount != 2 || water.Events.Count != waterEvents)
            throw new InvalidOperationException("FAIL: invalid water topology must preserve position, energy, cargo, and event history.");
    }

    private static void Throws<TException>(Action action, string description) where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        throw new InvalidOperationException($"FAIL: {description}.");
    }
}
