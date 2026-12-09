namespace ConstructorBots.Simulation;

public enum RoadTechnology { Dirt, Asphalt, MagLev }
public enum RoadVerticalPlacement { AtGrade, Overpass, Underground }

/// <summary>
/// Owner-authored construction intent for one corridor span. Cost is an explicit
/// scenario quote in the declared unit; coordinates are not converted into length
/// or price, and this record does not establish terrain or crossing feasibility.
/// </summary>
public sealed record RoadSegmentBuildSpecification
{
    public RoadSegmentBuildSpecification(
        string segmentId,
        long corridorRevision,
        RoadTechnology technology,
        int laneCount,
        RoadVerticalPlacement placement,
        int verticalLevel,
        decimal quotedCost,
        string costUnitId)
    {
        if (string.IsNullOrWhiteSpace(segmentId))
            throw new ArgumentException("A corridor segment identity is required.", nameof(segmentId));
        if (corridorRevision <= 0) throw new ArgumentOutOfRangeException(nameof(corridorRevision));
        if (!Enum.IsDefined(technology)) throw new ArgumentOutOfRangeException(nameof(technology));
        if (laneCount <= 0) throw new ArgumentOutOfRangeException(nameof(laneCount));
        if (!Enum.IsDefined(placement)) throw new ArgumentOutOfRangeException(nameof(placement));
        if (placement == RoadVerticalPlacement.AtGrade && verticalLevel != 0)
            throw new ArgumentException("At-grade segments use vertical level zero.", nameof(verticalLevel));
        if (placement == RoadVerticalPlacement.Overpass)
        {
            var maximum = technology switch
            {
                RoadTechnology.Asphalt => 1,
                RoadTechnology.MagLev => 2,
                _ => 0
            };
            if (verticalLevel < 1 || verticalLevel > maximum)
                throw new ArgumentOutOfRangeException(nameof(verticalLevel),
                    $"{technology} supports overpass levels 1 through {maximum}.");
        }
        if (placement == RoadVerticalPlacement.Underground && verticalLevel is < 1 or > 4)
            throw new ArgumentOutOfRangeException(nameof(verticalLevel), "Underground road depth must be between one and four.");
        if (quotedCost < 0) throw new ArgumentOutOfRangeException(nameof(quotedCost));
        if (string.IsNullOrWhiteSpace(costUnitId))
            throw new ArgumentException("A quote must declare its cost unit.", nameof(costUnitId));

        SegmentId = segmentId;
        CorridorRevision = corridorRevision;
        Technology = technology;
        LaneCount = laneCount;
        Placement = placement;
        VerticalLevel = verticalLevel;
        QuotedCost = quotedCost;
        CostUnitId = costUnitId;
    }

    public string SegmentId { get; }
    public long CorridorRevision { get; }
    public RoadTechnology Technology { get; }
    public int LaneCount { get; }
    public RoadVerticalPlacement Placement { get; }
    /// <summary>Zero at grade; positive overpass level or underground depth otherwise.</summary>
    public int VerticalLevel { get; }
    public decimal QuotedCost { get; }
    public string CostUnitId { get; }
}

/// <summary>
/// Complete, revision-bound road specification for every segment in one authored
/// corridor. It validates declared design data only; it does not approve construction,
/// calculate cost, infer physical clearance, or reserve traffic space.
/// </summary>
public sealed class RoadCorridorBuildPlan
{
    private readonly RoadSegmentBuildSpecification[] _segments;

    public RoadCorridorBuildPlan(CorridorAlignment corridor,
        IEnumerable<RoadSegmentBuildSpecification> specifications)
    {
        ArgumentNullException.ThrowIfNull(corridor);
        ArgumentNullException.ThrowIfNull(specifications);
        if (corridor.Mode != CorridorMode.Road)
            throw new ArgumentException("Road build plans require a road corridor.", nameof(corridor));

        var items = specifications.ToArray();
        var expected = corridor.Segments.Select(segment => segment.Id).ToHashSet(StringComparer.Ordinal);
        if (items.Length != expected.Count || items.Select(item => item.SegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("A road build plan must specify every corridor segment exactly once.", nameof(specifications));
        foreach (var item in items)
        {
            if (!expected.Contains(item.SegmentId))
                throw new ArgumentException($"Segment {item.SegmentId} does not belong to corridor revision {corridor.Revision}.", nameof(specifications));
            if (item.CorridorRevision != corridor.Revision)
                throw new ArgumentException($"Segment {item.SegmentId} is bound to stale corridor revision {item.CorridorRevision}.", nameof(specifications));
        }

        CorridorId = corridor.Id;
        CorridorRevision = corridor.Revision;
        _segments = items.OrderBy(item => Array.FindIndex(corridor.Segments.ToArray(),
            segment => StringComparer.Ordinal.Equals(segment.Id, item.SegmentId))).ToArray();
    }

    public string CorridorId { get; }
    public long CorridorRevision { get; }
    public IReadOnlyList<RoadSegmentBuildSpecification> Segments =>
        Array.AsReadOnly(_segments.ToArray());
    public decimal TotalQuotedCost => _segments.Sum(item => item.QuotedCost);
    public string CostUnitId
    {
        get
        {
            var units = _segments.Select(item => item.CostUnitId).Distinct(StringComparer.Ordinal).ToArray();
            if (units.Length != 1)
                throw new InvalidOperationException("A total quote is available only when every segment uses the same cost unit.");
            return units[0];
        }
    }
}
