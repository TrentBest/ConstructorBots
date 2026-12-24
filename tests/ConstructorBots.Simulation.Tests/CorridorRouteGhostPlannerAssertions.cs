using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class CorridorRouteGhostPlannerAssertions
{
    public static void Run()
    {
        var world = new WorldSnapshotReference(
            "frontier", "starter-region", "snapshot-1",
            "game-grid", "cell", "surface-level", 1, 1);
        var start = new CorridorEndpointSlot(
            "facility-east", "starter-facility", CorridorEndpointKind.HeadquartersEntrance,
            new(0, 0, 0), CorridorEdgeDirection.East, true);
        var target = new CorridorEndpointSlot(
            "ore-south", "nearest-ore", CorridorEndpointKind.ResourceEdge,
            new(8, 3, 0), CorridorEdgeDirection.South, true);

        var ghost = CorridorRouteGhostPlanner.CreateOrthogonal(
            "starter-resource-route", 1, world, start, target);
        var expected = new[]
        {
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(8, 0, 0),
            new CorridorWaypoint(8, 3, 0)
        };
        if (!ghost.Waypoints.SequenceEqual(expected))
            throw new InvalidOperationException("FAIL: east-facing route planning must maximize the straight run before one perpendicular turn.");
        if (ghost.StartSlot.Id != start.Id || ghost.TargetSlot.Id != target.Id
            || ghost.World != world || ghost.Segments.Count != 2
            || ghost.Segments.Any(segment => segment.Revision != ghost.Revision))
            throw new InvalidOperationException("FAIL: route proposals retain exact endpoint and world provenance with revision-scoped segments.");

        var repeated = CorridorRouteGhostPlanner.CreateOrthogonal(
            "starter-resource-route", 1, world, start, target);
        if (!repeated.Waypoints.SequenceEqual(ghost.Waypoints)
            || !repeated.Segments.Select(item => item.Id).SequenceEqual(ghost.Segments.Select(item => item.Id)))
            throw new InvalidOperationException("FAIL: identical endpoint inputs must produce deterministic route geometry and segment identities.");

        var alignedTarget = new CorridorEndpointSlot(
            "ore-west", "aligned-ore", CorridorEndpointKind.ResourceEdge,
            new(8, 0, 0), CorridorEdgeDirection.West, true);
        var straight = CorridorRouteGhostPlanner.CreateOrthogonal(
            "straight-route", 1, world, start, alignedTarget);
        if (!straight.Waypoints.SequenceEqual(new[] { start.Position, alignedTarget.Position })
            || straight.Segments.Count != 1)
            throw new InvalidOperationException("FAIL: aligned endpoints must produce one straight segment without a zero-length bend.");

        var northStart = new CorridorEndpointSlot(
            "facility-north", "starter-facility", CorridorEndpointKind.HeadquartersEntrance,
            new(2, 1, 0), CorridorEdgeDirection.North, true);
        var eastTarget = new CorridorEndpointSlot(
            "ore-east", "north-ore", CorridorEndpointKind.ResourceEdge,
            new(6, 7, 0), CorridorEdgeDirection.East, true);
        var northRoute = CorridorRouteGhostPlanner.CreateOrthogonal(
            "north-route", 1, world, northStart, eastTarget);
        if (!northRoute.Waypoints.SequenceEqual(new[]
            {
                northStart.Position,
                new CorridorWaypoint(2, 7, 0),
                eastTarget.Position
            }))
            throw new InvalidOperationException("FAIL: north-facing starts must extend north before turning east/west.");

        var unavailableStart = new CorridorEndpointSlot(
            "closed-start", "starter-facility", CorridorEndpointKind.HeadquartersEntrance,
            new(0, 0, 0), CorridorEdgeDirection.East, false);
        Throws<ArgumentException>(() => CorridorRouteGhostPlanner.CreateOrthogonal(
            "closed", 1, world, unavailableStart, target),
            "unavailable start slots cannot produce a route");
        var behindTarget = new CorridorEndpointSlot(
            "behind", "ore-behind", CorridorEndpointKind.ResourceEdge,
            new(-2, 3, 0), CorridorEdgeDirection.South, true);
        Throws<ArgumentException>(() => CorridorRouteGhostPlanner.CreateOrthogonal(
            "behind-route", 1, world, start, behindTarget),
            "a target behind the selected outward direction is rejected");
        var wrongFacingTarget = new CorridorEndpointSlot(
            "wrong-facing", "ore-wrong-facing", CorridorEndpointKind.ResourceEdge,
            new(8, 3, 0), CorridorEdgeDirection.North, true);
        Throws<ArgumentException>(() => CorridorRouteGhostPlanner.CreateOrthogonal(
            "wrong-facing-route", 1, world, start, wrongFacingTarget),
            "the target must face the final approach direction");

        static void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }
    }
}
