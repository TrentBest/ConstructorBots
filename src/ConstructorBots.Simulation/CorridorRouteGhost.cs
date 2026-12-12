namespace ConstructorBots.Simulation;

/// <summary>
/// Immutable, owner-bound candidate path for a future corridor. The path is explicit
/// authoring input: this type validates its endpoints and axis-aligned spans but does not
/// generate bends, reserve slots, mutate a road network, or claim physical feasibility.
/// </summary>
public sealed record CorridorRouteGhostSegment(
    string Id,
    string RouteGhostId,
    long Revision,
    int Ordinal,
    int StartWaypointIndex,
    int EndWaypointIndex,
    CorridorWaypoint Start,
    CorridorWaypoint End);

public sealed class CorridorRouteGhost
{
    private readonly CorridorWaypoint[] _waypoints;
    private readonly CorridorRouteGhostSegment[] _segments;

    public CorridorRouteGhost(string id, long revision, WorldSnapshotReference world,
        CorridorEndpointSlot startSlot, CorridorEndpointSlot targetSlot,
        IEnumerable<CorridorWaypoint> waypoints)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("A route ghost ID is required.", nameof(id));
        if (revision <= 0)
            throw new ArgumentOutOfRangeException(nameof(revision));
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(startSlot);
        ArgumentNullException.ThrowIfNull(targetSlot);
        ArgumentNullException.ThrowIfNull(waypoints);

        if (!startSlot.IsAvailable || startSlot.Kind != CorridorEndpointKind.HeadquartersEntrance)
            throw new ArgumentException("The start must be an available headquarters entrance slot.", nameof(startSlot));
        if (!targetSlot.IsAvailable || targetSlot.Kind != CorridorEndpointKind.ResourceEdge)
            throw new ArgumentException("The target must be an available resource edge slot.", nameof(targetSlot));

        var points = waypoints.ToArray();
        if (points.Length < 2 || points[0] != startSlot.Position || points[^1] != targetSlot.Position)
            throw new ArgumentException("The path must begin and end at the exact selected endpoint positions.", nameof(waypoints));
        if (points.Distinct().Count() != points.Length)
            throw new ArgumentException("A route ghost cannot revisit a waypoint.", nameof(waypoints));

        for (var i = 1; i < points.Length; i++)
        {
            var changedAxes = (points[i].X != points[i - 1].X ? 1 : 0)
                + (points[i].Y != points[i - 1].Y ? 1 : 0)
                + (points[i].Z != points[i - 1].Z ? 1 : 0);
            if (changedAxes != 1)
                throw new ArgumentException("Every route span must be nonzero and axis-aligned.", nameof(waypoints));
        }

        if (GetHorizontalDirection(points[0], points[1]) != startSlot.OutwardDirection)
            throw new ArgumentException("The first route span must leave the headquarters slot in its declared outward direction.", nameof(waypoints));
        if (GetHorizontalDirection(points[^1], points[^2]) != targetSlot.OutwardDirection)
            throw new ArgumentException("The final route span must approach the resource slot opposite its declared outward direction.", nameof(waypoints));

        Id = id;
        Revision = revision;
        World = world;
        StartSlot = startSlot;
        TargetSlot = targetSlot;
        _waypoints = points;
        _segments = Enumerable.Range(0, points.Length - 1)
            .Select(index => new CorridorRouteGhostSegment(
                $"{id}:r{revision}:segment:{index + 1:D4}",
                id,
                revision,
                index + 1,
                index,
                index + 1,
                points[index],
                points[index + 1]))
            .ToArray();
    }

    public string Id { get; }
    public long Revision { get; }
    public WorldSnapshotReference World { get; }
    public CorridorEndpointSlot StartSlot { get; }
    public CorridorEndpointSlot TargetSlot { get; }
    public IReadOnlyList<CorridorWaypoint> Waypoints => Array.AsReadOnly(_waypoints.ToArray());
    /// <summary>Ordered, revision-scoped spans suitable for stable selection within this candidate revision.</summary>
    public IReadOnlyList<CorridorRouteGhostSegment> Segments => Array.AsReadOnly(_segments.ToArray());

    private static CorridorEdgeDirection GetHorizontalDirection(CorridorWaypoint from, CorridorWaypoint to)
    {
        if (from.Y == to.Y && from.Z == to.Z && to.X > from.X) return CorridorEdgeDirection.East;
        if (from.Y == to.Y && from.Z == to.Z && to.X < from.X) return CorridorEdgeDirection.West;
        if (from.X == to.X && from.Z == to.Z && to.Y > from.Y) return CorridorEdgeDirection.North;
        if (from.X == to.X && from.Z == to.Z && to.Y < from.Y) return CorridorEdgeDirection.South;
        throw new ArgumentException("Endpoint spans must have a horizontal cardinal direction.");
    }
}
