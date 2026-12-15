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

    private static void Throws<TException>(Action action, string description) where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        throw new InvalidOperationException($"FAIL: {description}.");
    }
}
