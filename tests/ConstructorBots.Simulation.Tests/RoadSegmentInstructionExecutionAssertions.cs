using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class RoadSegmentInstructionExecutionAssertions
{
    public static void Run()
    {
        var world = new WorldSnapshotReference("execution-world", "yard", "snapshot-1",
            "yard-frame", "tile", "datum-0", 1, 1);
        var corridor = new CorridorAlignment("execution-road", CorridorMode.Road,
            "yard-gate", "mine-gate", world,
            [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(2, 0, 0),
             new CorridorWaypoint(2, 2, 0)]);
        var instructions = new RoadSegmentInstructionSet(corridor,
        [
            RoadSegmentInstruction.For(corridor.Segments[0], RoadSegmentFunction.Straight, 0m),
            RoadSegmentInstruction.For(corridor.Segments[1], RoadSegmentFunction.Curve, 3m)
        ]);
        var execution = new RoadSegmentInstructionExecution(instructions);

        if (execution.IsComplete || execution.CompletedCount != 0 || execution.CurrentInstruction is not null)
            throw new InvalidOperationException("FAIL: new instruction execution must begin ready with no active segment.");

        var first = execution.BeginNext(corridor.Revision);
        if (first.SegmentId != corridor.Segments[0].Id
            || execution.BeginNext(corridor.Revision) != first)
            throw new InvalidOperationException("FAIL: beginning a segment and retrying must preserve the same ordered active instruction.");

        Throws<InvalidOperationException>(
            () => execution.CompleteCurrent(corridor.Segments[1].Id, corridor.Revision),
            "out-of-order segment completion must be rejected");
        if (execution.CompletedCount != 0 || execution.CurrentInstruction != first)
            throw new InvalidOperationException("FAIL: rejected completion must not mutate execution state.");

        execution.CompleteCurrent(first.SegmentId, corridor.Revision);
        execution.CompleteCurrent(first.SegmentId, corridor.Revision);
        if (execution.CompletedCount != 1 || execution.CurrentInstruction is not null)
            throw new InvalidOperationException("FAIL: completion acknowledgement and retry must advance exactly once.");

        var second = execution.BeginNext(corridor.Revision);
        if (second.SegmentId != corridor.Segments[1].Id || second.Function != RoadSegmentFunction.Curve
            || second.GradePercent != 3m)
            throw new InvalidOperationException("FAIL: execution must expose the next authored instruction without rewriting its design data.");

        Throws<InvalidOperationException>(
            () => execution.BeginNext(corridor.Revision + 1),
            "a stale corridor revision must not begin execution");
        Throws<InvalidOperationException>(
            () => execution.CompleteCurrent(second.SegmentId, corridor.Revision + 1),
            "a stale corridor revision must not acknowledge completion");
        if (execution.CompletedCount != 1 || execution.CurrentInstruction != second)
            throw new InvalidOperationException("FAIL: stale revision rejection must preserve the active segment.");

        execution.CompleteCurrent(second.SegmentId, corridor.Revision);
        if (!execution.IsComplete || execution.CompletedCount != 2)
            throw new InvalidOperationException("FAIL: all segments must complete in order before the sequence is complete.");

        Throws<InvalidOperationException>(
            () => execution.BeginNext(corridor.Revision),
            "a completed sequence cannot begin another segment");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}.");
    }
}
