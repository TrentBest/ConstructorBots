using System.Globalization;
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
            "ore-west", "ore", CorridorEndpointKind.ResourceEdge,
            new CorridorWaypoint(8, 2, 0), CorridorEdgeDirection.West, true);
        var original = new CorridorRouteGhost("commit-route", 1, world, start, target,
        [
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(4, 0, 0),
            new CorridorWaypoint(4, 2, 0),
            new CorridorWaypoint(8, 2, 0)
        ]);
        var originalIds = new CorridorSegmentIdentitySet(original,
        [
            new CorridorSegmentIdentity(original.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(original.Segments[1].Id, "main-south"),
            new CorridorSegmentIdentity(original.Segments[2].Id, "east-out")
        ]);
        var ledger = new CorridorRouteGhostCommitLedger(original, originalIds);

        var candidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            original, 1, original.Segments[1].Id, CorridorCoordinateAxis.Z, 2);
        var candidateIds = new CorridorSegmentIdentitySet(candidate,
        [
            new CorridorSegmentIdentity(candidate.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(candidate.Segments[1].Id, "main-south-entry"),
            new CorridorSegmentIdentity(candidate.Segments[2].Id, "main-south-raised"),
            new CorridorSegmentIdentity(candidate.Segments[3].Id, "main-south-exit"),
            new CorridorSegmentIdentity(candidate.Segments[4].Id, "east-out")
        ]);
        var lineage = new CorridorSegmentLineage(originalIds, candidateIds,
        [
            new CorridorSegmentLineageLink("main-west", "main-west"),
            new CorridorSegmentLineageLink("main-south", "main-south-entry"),
            new CorridorSegmentLineageLink("main-south", "main-south-raised"),
            new CorridorSegmentLineageLink("main-south", "main-south-exit"),
            new CorridorSegmentLineageLink("east-out", "east-out")
        ]);
        var preview = ledger.Preview(candidate, candidateIds, lineage);
        var independentlyRecreatedPreview = new CorridorRouteGhostCommitLedger(original, originalIds)
            .Preview(candidate, candidateIds, lineage);
        if (!StringComparer.Ordinal.Equals(preview.PreviewId, independentlyRecreatedPreview.PreviewId))
            throw new InvalidOperationException("FAIL: identical source, candidate, identity, and lineage inputs must produce a deterministic preview digest.");

        var reorderedLineage = new CorridorSegmentLineage(originalIds, candidateIds, lineage.Links.Reverse());
        var reorderedLineagePreview = new CorridorRouteGhostCommitLedger(original, originalIds)
            .Preview(candidate, candidateIds, reorderedLineage);
        if (!StringComparer.Ordinal.Equals(preview.PreviewId, reorderedLineagePreview.PreviewId))
            throw new InvalidOperationException("FAIL: equivalent lineage relations must produce the same preview digest regardless of input enumeration order.");

        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            var cultureIndependentPreview = new CorridorRouteGhostCommitLedger(original, originalIds)
                .Preview(candidate, candidateIds, lineage);
            if (!StringComparer.Ordinal.Equals(preview.PreviewId, cultureIndependentPreview.PreviewId))
                throw new InvalidOperationException("FAIL: route preview digests must be invariant across process cultures.");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        var substitutedStart = new CorridorEndpointSlot(
            "hq-east", "different-owner", CorridorEndpointKind.HeadquartersEntrance,
            new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.East, true);
        var endpointSubstitutedCandidate = new CorridorRouteGhost(
            candidate.Id, candidate.Revision, candidate.World, substitutedStart,
            candidate.TargetSlot, candidate.Waypoints);
        var endpointSubstitutedPreview = new CorridorRouteGhostCommitLedger(original, originalIds)
            .Preview(endpointSubstitutedCandidate, candidateIds, lineage);
        if (StringComparer.Ordinal.Equals(preview.PreviewId, endpointSubstitutedPreview.PreviewId))
            throw new InvalidOperationException("FAIL: changing an endpoint owner while preserving its slot ID and route geometry must change the preview digest.");
        if (preview.BaseRevision != 1 || preview.CandidateRevision != 2
            || preview.Candidate.Waypoints.Count != 6
            || ledger.Current.Revision != 1)
            throw new InvalidOperationException("FAIL: route preview must be read-only and bound to the exact base and candidate revisions.");

        var competingCandidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            original, 1, original.Segments[1].Id, CorridorCoordinateAxis.X, 2);
        var competingIds = new CorridorSegmentIdentitySet(competingCandidate,
        [
            new CorridorSegmentIdentity(competingCandidate.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(competingCandidate.Segments[1].Id, "main-south-entry-alt"),
            new CorridorSegmentIdentity(competingCandidate.Segments[2].Id, "main-south-shifted-alt"),
            new CorridorSegmentIdentity(competingCandidate.Segments[3].Id, "main-south-exit-alt"),
            new CorridorSegmentIdentity(competingCandidate.Segments[4].Id, "east-out")
        ]);
        var competingLineage = new CorridorSegmentLineage(originalIds, competingIds,
        [
            new CorridorSegmentLineageLink("main-west", "main-west"),
            new CorridorSegmentLineageLink("main-south", "main-south-entry-alt"),
            new CorridorSegmentLineageLink("main-south", "main-south-shifted-alt"),
            new CorridorSegmentLineageLink("main-south", "main-south-exit-alt"),
            new CorridorSegmentLineageLink("east-out", "east-out")
        ]);
        var stalePreview = ledger.Preview(competingCandidate, competingIds, competingLineage);

        var receipt = ledger.Commit(preview);
        if (receipt.SourceRevision != 1 || receipt.CommittedRevision != 2
            || receipt.SegmentCount != 5 || receipt.LogicalIdentityCount != 5
            || receipt.LineageEdgeCount != 5 || ledger.Current.Revision != 2
            || ledger.CurrentIdentities.CorridorRevision != 2)
            throw new InvalidOperationException("FAIL: commit must atomically advance the current design and issue a receipt for its exact revision and lineage.");

        var replay = ledger.Commit(preview);
        if (replay != receipt)
            throw new InvalidOperationException("FAIL: replaying the same preview must return its original immutable commit receipt.");

        var history = ledger.RevisionHistory;
        if (history.Count != 1
            || !ReferenceEquals(ledger.Initial, original)
            || !ReferenceEquals(ledger.InitialIdentities, originalIds)
            || !ReferenceEquals(history[0].Source, original)
            || !ReferenceEquals(history[0].SourceIdentities, originalIds)
            || !ReferenceEquals(history[0].Candidate, candidate)
            || !ReferenceEquals(history[0].CandidateIdentities, candidateIds)
            || !ReferenceEquals(history[0].Lineage, lineage)
            || history[0].Receipt != receipt
            || !ReferenceEquals(history[0].Source, ledger.Initial)
            || !ReferenceEquals(history[0].Candidate, ledger.Current))
            throw new InvalidOperationException("FAIL: the ledger must retain the complete committed revision transition, identities, lineage, and receipt.");
        try
        {
            ((IList<CorridorRouteGhostRevisionRecord>)history).Clear();
            throw new InvalidOperationException("FAIL: callers must not mutate the ledger's revision-history collection.");
        }
        catch (NotSupportedException)
        {
        }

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

        // A second accepted revision must extend, not replace, the retained audit chain.
        var secondCandidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            candidate, 2, candidate.Segments[2].Id, CorridorCoordinateAxis.X, 2);
        var secondIds = new CorridorSegmentIdentitySet(secondCandidate,
        [
            new CorridorSegmentIdentity(secondCandidate.Segments[0].Id, "main-west"),
            new CorridorSegmentIdentity(secondCandidate.Segments[1].Id, "main-south-entry"),
            new CorridorSegmentIdentity(secondCandidate.Segments[2].Id, "raised-offset-entry"),
            new CorridorSegmentIdentity(secondCandidate.Segments[3].Id, "raised-offset-run"),
            new CorridorSegmentIdentity(secondCandidate.Segments[4].Id, "raised-offset-return"),
            new CorridorSegmentIdentity(secondCandidate.Segments[5].Id, "main-south-exit"),
            new CorridorSegmentIdentity(secondCandidate.Segments[6].Id, "east-out")
        ]);
        var secondLineage = new CorridorSegmentLineage(candidateIds, secondIds,
        [
            new CorridorSegmentLineageLink("main-west", "main-west"),
            new CorridorSegmentLineageLink("main-south-entry", "main-south-entry"),
            new CorridorSegmentLineageLink("main-south-raised", "raised-offset-entry"),
            new CorridorSegmentLineageLink("main-south-raised", "raised-offset-run"),
            new CorridorSegmentLineageLink("main-south-raised", "raised-offset-return"),
            new CorridorSegmentLineageLink("main-south-exit", "main-south-exit"),
            new CorridorSegmentLineageLink("east-out", "east-out")
        ]);
        var secondPreview = ledger.Preview(secondCandidate, secondIds, secondLineage);
        var secondReceipt = ledger.Commit(secondPreview);
        var completeHistory = ledger.RevisionHistory;
        if (secondReceipt.SourceRevision != 2 || secondReceipt.CommittedRevision != 3
            || completeHistory.Count != 2
            || !ReferenceEquals(completeHistory[0].Candidate, completeHistory[1].Source)
            || !ReferenceEquals(completeHistory[0].CandidateIdentities, completeHistory[1].SourceIdentities)
            || !ReferenceEquals(completeHistory[1].Source, candidate)
            || !ReferenceEquals(completeHistory[1].SourceIdentities, candidateIds)
            || !ReferenceEquals(completeHistory[1].Candidate, secondCandidate)
            || !ReferenceEquals(completeHistory[1].CandidateIdentities, secondIds)
            || !ReferenceEquals(completeHistory[1].Lineage, secondLineage)
            || completeHistory[1].Receipt != secondReceipt
            || !ReferenceEquals(ledger.Initial, original)
            || !ReferenceEquals(ledger.Current, secondCandidate))
            throw new InvalidOperationException("FAIL: consecutive commits must retain a continuous baseline-to-tip revision chain with exact identities, lineage, and receipts.");

        var wrongWorld = new WorldSnapshotReference(
            "commit-world", "north-basin", "snapshot-8",
            "world-local-z-up", "game-unit", "sea-level", 1, 8);
        var wrongWorldCandidate = new CorridorRouteGhost(
            "commit-route", 4, wrongWorld, secondCandidate.StartSlot, secondCandidate.TargetSlot,
            secondCandidate.Waypoints);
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
