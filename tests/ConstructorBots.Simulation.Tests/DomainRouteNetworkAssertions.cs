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
    }

    private static void Throws<TException>(Action action, string description) where TException : Exception
    {
        try { action(); }
        catch (TException) { return; }
        throw new InvalidOperationException($"FAIL: {description}.");
    }
}
