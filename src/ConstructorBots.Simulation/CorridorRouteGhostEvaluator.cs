using System.Numerics;

namespace ConstructorBots.Simulation;

/// <summary>
/// Deterministic measurements of a route ghost in its declared world coordinate unit.
/// This is descriptive design evidence only: it does not estimate speed, ETA, terrain,
/// buildability, inventory, or physical traversal.
/// </summary>
public sealed class CorridorRouteGhostEvaluation
{
    internal CorridorRouteGhostEvaluation(
        string routeGhostId,
        long routeRevision,
        string worldId,
        string regionId,
        string snapshotId,
        string coordinateFrameId,
        string lengthUnitId,
        long worldRevision,
        BigInteger totalLength,
        IReadOnlyList<BigInteger> straightRunLengths,
        int turnCount)
    {
        RouteGhostId = routeGhostId;
        RouteRevision = routeRevision;
        WorldId = worldId;
        RegionId = regionId;
        SnapshotId = snapshotId;
        CoordinateFrameId = coordinateFrameId;
        LengthUnitId = lengthUnitId;
        WorldRevision = worldRevision;
        TotalLength = totalLength;
        StraightRunLengths = straightRunLengths;
        TurnCount = turnCount;
    }

    public string RouteGhostId { get; }
    public long RouteRevision { get; }
    public string WorldId { get; }
    public string RegionId { get; }
    public string SnapshotId { get; }
    public string CoordinateFrameId { get; }
    public string LengthUnitId { get; }
    public long WorldRevision { get; }
    public BigInteger TotalLength { get; }
    public IReadOnlyList<BigInteger> StraightRunLengths { get; }
    public int TurnCount { get; }
}

/// <summary>
/// Evaluates only the explicit geometry of an orthogonal route ghost. Coordinates remain
/// in the unit declared by WorldSnapshotReference; no conversion or movement model is assumed.
/// </summary>
public static class CorridorRouteGhostEvaluator
{
    public static CorridorRouteGhostEvaluation Evaluate(CorridorRouteGhost route)
    {
        ArgumentNullException.ThrowIfNull(route);

        var points = route.Waypoints;
        if (points.Count < 2)
            throw new ArgumentException("A route ghost must contain at least one span.", nameof(route));

        var runs = new List<BigInteger>();
        BigInteger total = BigInteger.Zero;
        BigInteger currentRun = BigInteger.Zero;
        (int Axis, int Sign)? previousDirection = null;
        var turns = 0;

        for (var i = 1; i < points.Count; i++)
        {
            var from = points[i - 1];
            var to = points[i];
            var dx = new BigInteger(to.X) - from.X;
            var dy = new BigInteger(to.Y) - from.Y;
            var dz = new BigInteger(to.Z) - from.Z;
            var changedAxes = (dx.IsZero ? 0 : 1) + (dy.IsZero ? 0 : 1) + (dz.IsZero ? 0 : 1);
            if (changedAxes != 1)
                throw new ArgumentException("Route evaluation requires nonzero axis-aligned spans.", nameof(route));

            var direction = !dx.IsZero ? (0, dx.Sign) : !dy.IsZero ? (1, dy.Sign) : (2, dz.Sign);
            var length = BigInteger.Abs(dx) + BigInteger.Abs(dy) + BigInteger.Abs(dz);
            if (previousDirection is not null && previousDirection.Value != direction)
            {
                runs.Add(currentRun);
                currentRun = BigInteger.Zero;
                turns++;
            }

            currentRun += length;
            total += length;
            previousDirection = direction;
        }

        runs.Add(currentRun);
        var world = route.World;
        return new CorridorRouteGhostEvaluation(
            route.Id, route.Revision, world.WorldId, world.RegionId, world.SnapshotId,
            world.CoordinateFrameId, world.LengthUnitId, world.Revision, total,
            Array.AsReadOnly(runs.ToArray()), turns);
    }
}
