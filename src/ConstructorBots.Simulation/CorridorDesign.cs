namespace ConstructorBots.Simulation;

/// <summary>Transport mode for a player-authored corridor alignment. It does not imply buildability.</summary>
public enum CorridorMode { Road, Rail }

/// <summary>
/// Explicit identity and coordinate conventions for one immutable Physics/world snapshot.
/// Values are identifiers supplied by the world owner; ConstructorBots performs no unit conversion.
/// </summary>
public sealed record WorldSnapshotReference
{
    public WorldSnapshotReference(string worldId, string regionId, string snapshotId,
        string coordinateFrameId, string lengthUnitId, string elevationDatumId,
        int positiveVerticalAxis, long revision)
    {
        if (string.IsNullOrWhiteSpace(worldId) || string.IsNullOrWhiteSpace(regionId)
            || string.IsNullOrWhiteSpace(snapshotId) || string.IsNullOrWhiteSpace(coordinateFrameId)
            || string.IsNullOrWhiteSpace(lengthUnitId) || string.IsNullOrWhiteSpace(elevationDatumId))
            throw new ArgumentException("World, region, snapshot, frame, unit, and elevation datum identities are required.");
        if (positiveVerticalAxis is not 1 and not -1)
            throw new ArgumentOutOfRangeException(nameof(positiveVerticalAxis));
        if (revision < 0) throw new ArgumentOutOfRangeException(nameof(revision));
        WorldId = worldId;
        RegionId = regionId;
        SnapshotId = snapshotId;
        CoordinateFrameId = coordinateFrameId;
        LengthUnitId = lengthUnitId;
        ElevationDatumId = elevationDatumId;
        PositiveVerticalAxis = positiveVerticalAxis;
        Revision = revision;
    }

    public string WorldId { get; }
    public string RegionId { get; }
    public string SnapshotId { get; }
    public string CoordinateFrameId { get; }
    public string LengthUnitId { get; }
    public string ElevationDatumId { get; }
    public int PositiveVerticalAxis { get; }
    public long Revision { get; }
}

/// <summary>
/// Integer gameplay-coordinate waypoint. The coordinate frame and unit are declared by
/// the alignment's WorldSnapshotReference; coordinates are never assumed to be metres.
/// </summary>
public readonly record struct CorridorWaypoint(long X, long Y, long Z);

/// <summary>
/// One ordered design-only span between adjacent corridor waypoints. Identity is scoped
/// to a specific corridor revision so later edits cannot silently inherit old evaluation
/// evidence. Indices are zero-based; no physical length, grade, or buildability is implied.
/// </summary>
public sealed record CorridorDesignSegment(
    string Id,
    string CorridorId,
    long CorridorRevision,
    int Ordinal,
    int StartWaypointIndex,
    int EndWaypointIndex,
    CorridorWaypoint Start,
    CorridorWaypoint End);

/// <summary>
/// Immutable, ordered player intent for a road or rail corridor. Revisions preserve the
/// exact world snapshot identity. This type does not sample terrain, estimate earthworks,
/// validate crossings, or make the alignment traversable.
/// </summary>
public sealed class CorridorAlignment
{
    private readonly CorridorWaypoint[] _waypoints;
    private readonly CorridorDesignSegment[] _segments;

    public CorridorAlignment(string id, CorridorMode mode, string startPortId, string endPortId,
        WorldSnapshotReference world, IEnumerable<CorridorWaypoint> waypoints)
        : this(id, mode, startPortId, endPortId, world, waypoints, 1)
    {
    }

    private CorridorAlignment(string id, CorridorMode mode, string startPortId, string endPortId,
        WorldSnapshotReference world, IEnumerable<CorridorWaypoint> waypoints, long revision)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Corridor mode must be Road or Rail.");
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(startPortId)
            || string.IsNullOrWhiteSpace(endPortId) || startPortId == endPortId)
            throw new ArgumentException("A corridor needs an ID and two distinct endpoint ports.");
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(waypoints);
        var points = waypoints.ToArray();
        if (points.Length < 2)
            throw new ArgumentException("A corridor needs at least two ordered waypoints.", nameof(waypoints));
        for (var i = 1; i < points.Length; i++)
            if (points[i] == points[i - 1])
                throw new ArgumentException("Adjacent corridor waypoints must be distinct.", nameof(waypoints));

        Id = id;
        Mode = mode;
        StartPortId = startPortId;
        EndPortId = endPortId;
        World = world;
        _waypoints = points;
        Revision = revision;
        _segments = Enumerable.Range(0, points.Length - 1)
            .Select(index => new CorridorDesignSegment(
                $"{id}:r{revision}:segment:{index + 1:D4}",
                id, revision, index + 1, index, index + 1, points[index], points[index + 1]))
            .ToArray();
    }

    public string Id { get; }
    public CorridorMode Mode { get; }
    public string StartPortId { get; }
    public string EndPortId { get; }
    public WorldSnapshotReference World { get; }
    public long Revision { get; }
    public IReadOnlyList<CorridorWaypoint> Waypoints => Array.AsReadOnly(_waypoints.ToArray());
    /// <summary>Ordered adjacent-waypoint spans, identified within this immutable design revision.</summary>
    public IReadOnlyList<CorridorDesignSegment> Segments => Array.AsReadOnly(_segments.ToArray());

    /// <summary>Creates a new design revision only when the caller supplies the current revision.</summary>
    public CorridorAlignment Revise(long expectedRevision, IEnumerable<CorridorWaypoint> waypoints,
        WorldSnapshotReference? world = null)
    {
        if (expectedRevision != Revision)
            throw new InvalidOperationException($"Stale corridor revision: expected {Revision}, received {expectedRevision}.");
        return new CorridorAlignment(Id, Mode, StartPortId, EndPortId, world ?? World,
            waypoints, checked(Revision + 1));
    }
}
