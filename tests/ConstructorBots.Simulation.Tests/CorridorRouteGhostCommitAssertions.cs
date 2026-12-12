using ConstructorBots.Simulation;

internal static class CorridorRouteGhostCommitAssertions
{
    public static void Run()
    {
        var world = new WorldSnapshotReference(
            "commit-world", "north-basin", "snapshot-7",
            "world-local-z-up", "game-unit", "sea-level", 1, 7);
        var start = new CorridorEndpointSlot(
            "hq-east", "hq", CorridorEndpointKind.HeadquartersEntrance,
            new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.East, true);
        var target = new CorridorEndpointSlot(
            "ore-south", "ore", CorridorEndpointKind.ResourceEdge,
            new CorridorWaypoint(4, 2, 0), CorridorEdgeDirection.South, true);
        var original = new CorridorRouteGhost("commit-route", 1, world, start, target,
        [
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(4, 0, 0),
            new CorridorWaypoint(4, 2, 0)
        ]);
        var originalIds = new CorridorSegmentIdentitySet(original,
        [
            new CorridorSegmentIdentity(original.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(original.Segments[1].Id, "main-south")
        ]);
        var ledger = new CorridorRouteGhostCommitLedger(original, originalIds);

        var candidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            original, 1, original.Segments[1].Id, CorridorCoordinateAxis.Z, 2);
        var candidateIds = new CorridorSegmentIdentitySet(candidate,
        [
            new CorridorSegmentIdentity(candidate.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(candidate.Segments[1].Id, "main-south-entry"),
            new CorridorSegmentIdentity(candidate.Segments[2].Id, "main-south-raised"),
            new CorridorSegmentIdentity(candidate.Segments[3].Id, "main-south-exit")
        ]);
        var lineage = new CorridorSegmentLineage(originalIds, candidateIds,
        [
            new CorridorSegmentLineageLink("main-west", "main-west"),
            new CorridorSegmentLineageLink("main-south", "main-south-entry"),
            new CorridorSegmentLineageLink("main-south", "main-south-raised"),
            new CorridorSegmentLineageLink("main-south", "main-south-exit")
        ]);
        var preview = ledger.Preview(candidate, candidateIds, lineage);
        if (preview.BaseRevision != 1 || preview.CandidateRevision != 2
            || preview.Candidate.Waypoints.Count != 5
            || ledger.Current.Revision != 1)
            throw new InvalidOperationException("FAIL: route preview must be read-only and bound to the exact base and candidate revisions.");

        var competingCandidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            original, 1, original.Segments[0].Id, CorridorCoordinateAxis.Z, 3);
        var competingIds = new CorridorSegmentIdentitySet(competingCandidate,
        [
            new CorridorSegmentIdentity(competingCandidate.Segments[0].Id, "main-west-entry"),
            new CorridorSegmentIdentity(competingCandidate.Segments[1].Id, "main-west-raised"),
            new CorridorSegmentIdentity(competingCandidate.Segments[2].Id, "main-west-exit"),
            new CorridorSegmentIdentity(competingCandidate.Segments[3].Id, "main-south")
        ]);
        var competingLineage = new CorridorSegmentLineage(originalIds, competingIds,
        [
            new CorridorSegmentLineageLink("main-west", "main-west-entry"),
            new CorridorSegmentLineageLink("main-west", "main-west-raised"),
            new CorridorSegmentLineageLink("main-west", "main-west-exit"),
            new CorridorSegmentLineageLink("main-south", "main-south")
        ]);
        var stalePreview = ledger.Preview(competingCandidate, competingIds, competingLineage);

        var receipt = ledger.Commit(preview);
        if (receipt.SourceRevision != 1 || receipt.CommittedRevision != 2
            || receipt.SegmentCount != 4 || receipt.LogicalIdentityCount != 4
            || receipt.LineageEdgeCount != 4 || ledger.Current.Revision != 2
            || ledger.CurrentIdentities.CorridorRevision != 2)
            throw new InvalidOperationException("FAIL: commit must atomically advance the current design and issue a receipt for its exact revision and lineage.");

        var replay = ledger.Commit(preview);
        if (replay != receipt)
            throw new InvalidOperationException("FAIL: replaying the same preview must return its original immutable commit receipt.");

        try
        {
            ledger.Commit(stalePreview);
            throw new InvalidOperationException("FAIL: a preview based on a superseded revision must be rejected.");
        }
        catch (InvalidOperationException exception) when (
            exception.Message.StartsWith("Stale route-ghost preview:", StringComparison.Ordinal))
        {
        }

        if (ledger.Current.Revision != 2 || ledger.Current.Waypoints.Count != candidate.Waypoints.Count)
            throw new InvalidOperationException("FAIL: stale commit rejection must preserve the latest committed route unchanged.");

        var wrongWorld = new WorldSnapshotReference(
            "commit-world", "north-basin", "snapshot-8",
            "world-local-z-up", "game-unit", "sea-level", 1, 8);
        var wrongWorldCandidate = new CorridorRouteGhost(
            "commit-route", 3, wrongWorld, candidate.StartSlot, candidate.TargetSlot,
            candidate.Waypoints);
        var wrongWorldIds = new CorridorSegmentIdentitySet(wrongWorldCandidate,
            wrongWorldCandidate.Segments.Select((segment, index) =>
                new CorridorSegmentIdentity(segment.Id, $"world-change-{index}")));
        var currentIds = ledger.CurrentIdentities;
        var wrongWorldLineage = new CorridorSegmentLineage(currentIds, wrongWorldIds,
            currentIds.Identities.Select((identity, index) =>
                new CorridorSegmentLineageLink(identity.LogicalSegmentId, wrongWorldIds.Identities[index].LogicalSegmentId)));
        try
        {
            ledger.Preview(wrongWorldCandidate, wrongWorldIds, wrongWorldLineage);
            throw new InvalidOperationException("FAIL: preview must reject a silent world-snapshot change.");
        }
        catch (ArgumentException exception) when (
            exception.Message.StartsWith("A route-ghost edit cannot silently change", StringComparison.Ordinal))
        {
        }
    }
}
