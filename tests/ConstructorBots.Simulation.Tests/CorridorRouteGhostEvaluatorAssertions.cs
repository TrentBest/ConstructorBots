using System.Numerics;
using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class CorridorRouteGhostEvaluatorAssertions
{
    public static void Run()
    {
        var world = new WorldSnapshotReference(
            "frontier", "starter-region", "snapshot-7",
            "game-grid", "cell", "surface-level", 1, 42);
        var start = new CorridorEndpointSlot(
            "facility-east", "starter-facility", CorridorEndpointKind.HeadquartersEntrance,
            new(0, 0, 0), CorridorEdgeDirection.East, true);
        var target = new CorridorEndpointSlot(
            "ore-south", "nearest-ore", CorridorEndpointKind.ResourceEdge,
            new(8, 3, 0), CorridorEdgeDirection.South, true);
        var route = CorridorRouteGhostPlanner.CreateOrthogonal(
            "starter-resource-route", 3, world, start, target);

        var evaluation = CorridorRouteGhostEvaluator.Evaluate(route);
        if (evaluation.TotalLength != new BigInteger(11)
            || !evaluation.StraightRunLengths.SequenceEqual(new[] { new BigInteger(8), new BigInteger(3) })
            || evaluation.TurnCount != 1)
            throw new InvalidOperationException("FAIL: orthogonal route evaluation reports exact total length, straight runs, and one turn.");

        if (evaluation.RouteGhostId != route.Id || evaluation.RouteRevision != route.Revision
            || evaluation.WorldId != world.WorldId || evaluation.RegionId != world.RegionId
            || evaluation.SnapshotId != world.SnapshotId || evaluation.CoordinateFrameId != world.CoordinateFrameId
            || evaluation.LengthUnitId != world.LengthUnitId || evaluation.WorldRevision != world.Revision)
            throw new InvalidOperationException("FAIL: route measurements retain exact route and world snapshot provenance.");

        var repeated = CorridorRouteGhostEvaluator.Evaluate(route);
        if (repeated.TotalLength != evaluation.TotalLength
            || repeated.TurnCount != evaluation.TurnCount
            || !repeated.StraightRunLengths.SequenceEqual(evaluation.StraightRunLengths))
            throw new InvalidOperationException("FAIL: repeated route evaluation is deterministic.");

        var straightTarget = new CorridorEndpointSlot(
            "ore-west", "aligned-ore", CorridorEndpointKind.ResourceEdge,
            new(8, 0, 0), CorridorEdgeDirection.West, true);
        var straight = CorridorRouteGhostPlanner.CreateOrthogonal(
            "straight-route", 1, world, start, straightTarget);
        var straightEvaluation = CorridorRouteGhostEvaluator.Evaluate(straight);
        if (straightEvaluation.TotalLength != new BigInteger(8)
            || straightEvaluation.TurnCount != 0
            || !straightEvaluation.StraightRunLengths.SequenceEqual(new[] { new BigInteger(8) }))
            throw new InvalidOperationException("FAIL: a straight route has one run and no turns.");

        var extremeWorld = new WorldSnapshotReference(
            "extreme", "region", "snapshot", "integer-frame", "unit", "datum", 1, 0);
        var extremeStart = new CorridorEndpointSlot(
            "extreme-start", "facility", CorridorEndpointKind.HeadquartersEntrance,
            new(long.MinValue, 0, 0), CorridorEdgeDirection.East, true);
        var extremeTarget = new CorridorEndpointSlot(
            "extreme-target", "resource", CorridorEndpointKind.ResourceEdge,
            new(long.MaxValue, 0, 0), CorridorEdgeDirection.West, true);
        var extremeRoute = CorridorRouteGhostPlanner.CreateOrthogonal(
            "extreme-route", 1, extremeWorld, extremeStart, extremeTarget);
        var extreme = CorridorRouteGhostEvaluator.Evaluate(extremeRoute);
        if (extreme.TotalLength != BigInteger.Parse("18446744073709551615"))
            throw new InvalidOperationException("FAIL: route lengths spanning the full Int64 coordinate range do not overflow.");

        if (evaluation.LengthUnitId != "cell")
            throw new InvalidOperationException("FAIL: measurements retain the declared coordinate unit instead of assuming metres.");
    }
}
