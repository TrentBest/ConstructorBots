namespace ConstructorBots.Simulation;

/// <summary>
/// The path function requested for one road span. This is design intent only:
/// Curve does not prescribe a radius, and grade does not prove physical feasibility.
/// </summary>
public enum RoadSegmentFunction
{
    Straight = 0,
    Curve = 1
}

/// <summary>
/// A road-authored movement instruction bound to one exact corridor segment revision.
/// GradePercent is signed in the direction of travel: positive is uphill, negative downhill,
/// and zero is level. No coordinate-unit conversion or Physics evaluation is performed.
/// </summary>
public sealed record RoadSegmentInstruction
{
    public RoadSegmentInstruction(
        string corridorId,
        long corridorRevision,
        string segmentId,
        CorridorWaypoint start,
        CorridorWaypoint end,
        RoadSegmentFunction function,
        decimal gradePercent)
    {
        if (string.IsNullOrWhiteSpace(corridorId))
            throw new ArgumentException("A corridor identity is required.", nameof(corridorId));
        if (corridorRevision <= 0) throw new ArgumentOutOfRangeException(nameof(corridorRevision));
        if (string.IsNullOrWhiteSpace(segmentId))
            throw new ArgumentException("A revision-scoped segment identity is required.", nameof(segmentId));
        if (start == end)
            throw new ArgumentException("A road instruction must have distinct endpoints.");
        if (!Enum.IsDefined(function))
            throw new ArgumentOutOfRangeException(nameof(function));
        if (gradePercent is < -100m or > 100m)
            throw new ArgumentOutOfRangeException(nameof(gradePercent),
                "Declared grade percentage must be between -100 and 100.");

        CorridorId = corridorId;
        CorridorRevision = corridorRevision;
        SegmentId = segmentId;
        Start = start;
        End = end;
        Function = function;
        GradePercent = gradePercent;
    }

    public string CorridorId { get; }
    public long CorridorRevision { get; }
    public string SegmentId { get; }
    public CorridorWaypoint Start { get; }
    public CorridorWaypoint End { get; }
    public RoadSegmentFunction Function { get; }
    public decimal GradePercent { get; }

    public static RoadSegmentInstruction For(
        CorridorDesignSegment segment,
        RoadSegmentFunction function,
        decimal gradePercent = 0m)
    {
        ArgumentNullException.ThrowIfNull(segment);
        return new RoadSegmentInstruction(segment.CorridorId, segment.CorridorRevision,
            segment.Id, segment.Start, segment.End, function, gradePercent);
    }
}

/// <summary>
/// Complete ordered road-authored instruction set for one immutable corridor revision.
/// It proves design correspondence only; it does not approve construction, speed, or traversal.
/// </summary>
public sealed class RoadSegmentInstructionSet
{
    private readonly RoadSegmentInstruction[] _instructions;

    public RoadSegmentInstructionSet(
        CorridorAlignment corridor,
        IEnumerable<RoadSegmentInstruction> instructions)
    {
        ArgumentNullException.ThrowIfNull(corridor);
        ArgumentNullException.ThrowIfNull(instructions);
        if (corridor.Mode != CorridorMode.Road)
            throw new ArgumentException("Road instructions require a road corridor.", nameof(corridor));

        var items = instructions.ToArray();
        var expected = corridor.Segments;
        if (items.Length != expected.Count
            || items.Select(item => item.SegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("An instruction set must describe every corridor segment exactly once.",
                nameof(instructions));

        for (var index = 0; index < expected.Count; index++)
        {
            var segment = expected[index];
            var instruction = items[index];
            if (!StringComparer.Ordinal.Equals(instruction.CorridorId, corridor.Id)
                || instruction.CorridorRevision != corridor.Revision
                || !StringComparer.Ordinal.Equals(instruction.SegmentId, segment.Id)
                || instruction.Start != segment.Start
                || instruction.End != segment.End)
                throw new ArgumentException(
                    $"Instruction {index + 1} does not match the ordered geometry of corridor {corridor.Id} revision {corridor.Revision}.",
                    nameof(instructions));
        }

        CorridorId = corridor.Id;
        CorridorRevision = corridor.Revision;
        _instructions = items.ToArray();
    }

    public string CorridorId { get; }
    public long CorridorRevision { get; }
    public IReadOnlyList<RoadSegmentInstruction> Instructions =>
        Array.AsReadOnly(_instructions.ToArray());
}
