using System.Text.Json;
using ConstructorBots.Simulation;

internal static class CorridorRouteGhostLedgerCodecAssertions
{
    public static void Run()
    {
        var ledger = CreateTwoRevisionLedger();
        var json = CorridorRouteGhostLedgerCodec.Serialize(ledger);
        var restored = CorridorRouteGhostLedgerCodec.Deserialize(json);

        if (restored.RevisionHistory.Count != 2
            || restored.Initial.Revision != 1
            || restored.Current.Revision != 3
            || restored.Current.Waypoints.Count != ledger.Current.Waypoints.Count
            || restored.CurrentIdentities.Identities.Count != ledger.CurrentIdentities.Identities.Count
            || restored.RevisionHistory[0].Receipt != ledger.RevisionHistory[0].Receipt
            || restored.RevisionHistory[1].Receipt != ledger.RevisionHistory[1].Receipt
            || !StringComparer.Ordinal.Equals(
                CorridorRouteGhostLedgerCodec.Serialize(restored),
                json)
            || !restored.RevisionHistory[0].Candidate.Waypoints
                .Select(point => $"{point.X},{point.Y},{point.Z}")
                .SequenceEqual(restored.RevisionHistory[1].Source.Waypoints
                    .Select(point => $"{point.X},{point.Y},{point.Z}"))
            || !restored.RevisionHistory[0].CandidateIdentities.Identities
                .Select(identity => $"{identity.SegmentId}:{identity.LogicalSegmentId}")
                .SequenceEqual(restored.RevisionHistory[1].SourceIdentities.Identities
                    .Select(identity => $"{identity.SegmentId}:{identity.LogicalSegmentId}")))
            throw new InvalidOperationException("FAIL: versioned ledger round-trip must deterministically reconstruct the baseline, current tip, identities, receipts, and contiguous revision chain.");

        Throws<JsonException>(
            () => CorridorRouteGhostLedgerCodec.Deserialize("{"),
            "malformed JSON must be rejected");
        Throws<InvalidDataException>(
            () => CorridorRouteGhostLedgerCodec.Deserialize(
                json.Replace("\"SchemaVersion\": 1", "\"SchemaVersion\": 99", StringComparison.Ordinal)),
            "unknown schema versions must be rejected");

        var commitId = ledger.RevisionHistory[0].Receipt.CommitId;
        var tampered = json.Replace(
            $"\"CommitId\": \"{commitId}\"",
            "\"CommitId\": \"tampered\"",
            StringComparison.Ordinal);
        Throws<InvalidDataException>(
            () => CorridorRouteGhostLedgerCodec.Deserialize(tampered),
            "tampered receipts must be rejected during deterministic reconstruction");
    }

    internal static CorridorRouteGhostCommitLedger CreateTwoRevisionLedger()
    {
        var world = new WorldSnapshotReference(
            "codec-world", "north-basin", "snapshot-4",
            "world-local-z-up", "game-unit", "sea-level", 1, 4);
        var start = new CorridorEndpointSlot(
            "hq-east", "hq", CorridorEndpointKind.HeadquartersEntrance,
            new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.East, true);
        var target = new CorridorEndpointSlot(
            "ore-west", "ore", CorridorEndpointKind.ResourceEdge,
            new CorridorWaypoint(8, 2, 0), CorridorEdgeDirection.West, true);
        var initial = new CorridorRouteGhost("codec-route", 1, world, start, target,
        [
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(4, 0, 0),
            new CorridorWaypoint(4, 2, 0),
            new CorridorWaypoint(8, 2, 0)
        ]);
        var initialIds = new CorridorSegmentIdentitySet(initial,
        [
            new CorridorSegmentIdentity(initial.Segments[0].Id, "west"),
            new CorridorSegmentIdentity(initial.Segments[1].Id, "middle"),
            new CorridorSegmentIdentity(initial.Segments[2].Id, "east")
        ]);
        var ledger = new CorridorRouteGhostCommitLedger(initial, initialIds);

        var first = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            initial, 1, initial.Segments[1].Id, CorridorCoordinateAxis.Z, 2);
        var firstIds = new CorridorSegmentIdentitySet(first,
        [
            new CorridorSegmentIdentity(first.Segments[0].Id, "west"),
            new CorridorSegmentIdentity(first.Segments[1].Id, "middle-in"),
            new CorridorSegmentIdentity(first.Segments[2].Id, "middle-raised"),
            new CorridorSegmentIdentity(first.Segments[3].Id, "middle-out"),
            new CorridorSegmentIdentity(first.Segments[4].Id, "east")
        ]);
        var firstLineage = new CorridorSegmentLineage(initialIds, firstIds,
        [
            new CorridorSegmentLineageLink("west", "west"),
            new CorridorSegmentLineageLink("middle", "middle-in"),
            new CorridorSegmentLineageLink("middle", "middle-raised"),
            new CorridorSegmentLineageLink("middle", "middle-out"),
            new CorridorSegmentLineageLink("east", "east")
        ]);
        ledger.Commit(ledger.Preview(first, firstIds, firstLineage));

        var second = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            first, 2, first.Segments[2].Id, CorridorCoordinateAxis.X, 2);
        var secondIds = new CorridorSegmentIdentitySet(second,
        [
            new CorridorSegmentIdentity(second.Segments[0].Id, "west"),
            new CorridorSegmentIdentity(second.Segments[1].Id, "middle-in"),
            new CorridorSegmentIdentity(second.Segments[2].Id, "raised-in"),
            new CorridorSegmentIdentity(second.Segments[3].Id, "raised-run"),
            new CorridorSegmentIdentity(second.Segments[4].Id, "raised-out"),
            new CorridorSegmentIdentity(second.Segments[5].Id, "middle-out"),
            new CorridorSegmentIdentity(second.Segments[6].Id, "east")
        ]);
        var secondLineage = new CorridorSegmentLineage(firstIds, secondIds,
        [
            new CorridorSegmentLineageLink("west", "west"),
            new CorridorSegmentLineageLink("middle-in", "middle-in"),
            new CorridorSegmentLineageLink("middle-raised", "raised-in"),
            new CorridorSegmentLineageLink("middle-raised", "raised-run"),
            new CorridorSegmentLineageLink("middle-raised", "raised-out"),
            new CorridorSegmentLineageLink("middle-out", "middle-out"),
            new CorridorSegmentLineageLink("east", "east")
        ]);
        ledger.Commit(ledger.Preview(second, secondIds, secondLineage));
        return ledger;
    }

    private static void Throws<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"FAIL: {message}.");
    }
}
