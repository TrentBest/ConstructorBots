namespace ConstructorBots.Simulation;

/// <summary>
/// Deterministic acknowledgement-driven cursor over one immutable road instruction set.
/// This coordinates segment progression only; it does not move a vehicle or evaluate Physics.
/// </summary>
public sealed class RoadSegmentInstructionExecution
{
    private readonly RoadSegmentInstructionSet _instructionSet;
    private int _completedCount;
    private RoadSegmentInstruction? _current;
    private string? _lastCompletedSegmentId;

    public RoadSegmentInstructionExecution(RoadSegmentInstructionSet instructionSet)
    {
        ArgumentNullException.ThrowIfNull(instructionSet);
        _instructionSet = instructionSet;
    }

    public string CorridorId => _instructionSet.CorridorId;
    public long CorridorRevision => _instructionSet.CorridorRevision;
    public int CompletedCount => _completedCount;
    public int SegmentCount => _instructionSet.Instructions.Count;
    public bool IsComplete => _completedCount == SegmentCount;
    public RoadSegmentInstruction? CurrentInstruction => _current;

    /// <summary>
    /// Begins the next ordered segment. Repeated calls while it is active return the same
    /// instruction, making retries idempotent. The caller must supply the live design revision.
    /// </summary>
    public RoadSegmentInstruction BeginNext(long activeCorridorRevision)
    {
        EnsureCurrentRevision(activeCorridorRevision);
        if (_current is not null) return _current;
        if (IsComplete)
            throw new InvalidOperationException("All road instruction segments have already been completed.");

        _current = _instructionSet.Instructions[_completedCount];
        return _current;
    }

    /// <summary>
    /// Acknowledges completion of the active segment. Duplicate acknowledgement of the
    /// immediately preceding segment is idempotent; out-of-order acknowledgements are rejected.
    /// </summary>
    public void CompleteCurrent(string segmentId, long activeCorridorRevision)
    {
        if (string.IsNullOrWhiteSpace(segmentId))
            throw new ArgumentException("A segment identity is required.", nameof(segmentId));
        EnsureCurrentRevision(activeCorridorRevision);

        if (_lastCompletedSegmentId is not null
            && StringComparer.Ordinal.Equals(segmentId, _lastCompletedSegmentId))
            return;

        if (_current is null)
            throw new InvalidOperationException("No road instruction segment is active.");
        if (!StringComparer.Ordinal.Equals(segmentId, _current.SegmentId))
            throw new InvalidOperationException(
                $"Cannot complete segment {segmentId}; active segment is {_current.SegmentId}.");

        _lastCompletedSegmentId = _current.SegmentId;
        _completedCount++;
        _current = null;
    }

    private void EnsureCurrentRevision(long activeCorridorRevision)
    {
        if (activeCorridorRevision != CorridorRevision)
            throw new InvalidOperationException(
                $"Road instruction execution is bound to corridor revision {CorridorRevision}; active revision is {activeCorridorRevision}.");
    }
}
