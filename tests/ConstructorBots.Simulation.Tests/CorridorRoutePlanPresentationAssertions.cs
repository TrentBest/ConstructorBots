using ConstructorBots.Experience;
using ConstructorBots.Simulation;

internal static class CorridorRoutePlanPresentationAssertions
{
    public static void Run()
    {
        var ledger = CorridorRoutePlanPresentation.CreateStarterLedger();
        var initial = ledger.Current;
        Check(initial.Segments.Count == 3
            && initial.StartSlot.Id == "yard-east-entrance"
            && initial.TargetSlot.Id == "resource-south-edge",
            "the starter route must retain explicit Yard and resource-edge endpoints plus an editable interior span");

        var mapped = CorridorRoutePlanPresentation.ToPresentationPosition(
            new CorridorWaypoint(2, 3, 1), initial.World);
        Check(mapped.X == 2f && mapped.Y == 1f && mapped.Z == 3f,
            "the route Z-up metre frame must map explicitly to the worksite Y-up metre frame");

        var selected = initial.Segments[1];
        var receipt = CorridorRoutePlanPresentation.OffsetSegment(
            ledger, selected.Id, CorridorCoordinateAxis.X, 1);
        Check(receipt.SourceRevision == 1 && receipt.CommittedRevision == 2
            && ledger.Current.Revision == 2
            && ledger.Current.Segments.Count == 5
            && ledger.RevisionHistory.Count == 1,
            "an interior span edit must create a five-segment revision and retain its committed history");
        Check(ledger.Current.Waypoints[0] == initial.Waypoints[0]
            && ledger.Current.Waypoints[^1] == initial.Waypoints[^1],
            "editing an interior span must preserve the exact authored endpoints");
        Check(ledger.CurrentIdentities.Identities.Select(item => item.LogicalSegmentId)
                .SequenceEqual(new[]
                {
                    "yard-main",
                    "resource-approach.entry",
                    "resource-approach.offset",
                    "resource-approach.exit",
                    "resource-main"
                }),
            "the split segment must receive explicit logical identities while untouched spans retain lineage");

        var restored = CorridorRouteGhostLedgerCodec.Deserialize(CorridorRouteGhostLedgerCodec.Serialize(ledger));
        Check(restored.Current.Revision == 2
            && restored.Current.Segments.Count == 5
            && restored.RevisionHistory.Count == 1,
            "the route presentation edit must survive the authoritative versioned ledger codec");

        var wrongWorld = new WorldSnapshotReference(
            initial.World.WorldId, initial.World.RegionId, initial.World.SnapshotId,
            "unrecognized-frame", initial.World.LengthUnitId, initial.World.ElevationDatumId,
            initial.World.PositiveVerticalAxis, initial.World.Revision);
        Throws<InvalidOperationException>(
            () => CorridorRoutePlanPresentation.ToPresentationPosition(new CorridorWaypoint(1, 2, 3), wrongWorld),
            "unknown coordinate frames must fail closed instead of being drawn as metres");

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("FAIL: " + message);
        }

        static void Throws<TException>(Action action, string message) where TException : Exception
        {
            try { action(); }
            catch (TException) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(TException).Name}: {message}");
        }
    }
}
