using System.Text.Json;

namespace ConstructorBots.Simulation;

/// <summary>
/// Versioned JSON codec for the in-memory route-ghost revision ledger.
/// The codec validates and reconstructs the complete design revision chain; it does not
/// provide file I/O, durable storage, atomic replacement, locking, or backup policy.
/// </summary>
public static class CorridorRouteGhostLedgerCodec
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        WriteIndented = true
    };

    public static string Serialize(CorridorRouteGhostCommitLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);

        var document = new LedgerDocument(
            CurrentSchemaVersion,
            Capture(ledger.Initial),
            Capture(ledger.InitialIdentities),
            ledger.RevisionHistory.Select(record => new RevisionDocument(
                Capture(record.Source),
                Capture(record.SourceIdentities),
                Capture(record.Candidate),
                Capture(record.CandidateIdentities),
                new LineageDocument(
                    record.Lineage.CorridorId,
                    record.Lineage.FromRevision,
                    record.Lineage.ToRevision,
                    record.Lineage.Links.Select(link =>
                        new LineageLinkDocument(link.FromLogicalSegmentId, link.ToLogicalSegmentId)).ToArray()),
                new ReceiptDocument(
                    record.Receipt.CommitId,
                    record.Receipt.RouteGhostId,
                    record.Receipt.SourceRevision,
                    record.Receipt.CommittedRevision,
                    record.Receipt.WorldSnapshotId,
                    record.Receipt.SegmentCount,
                    record.Receipt.LogicalIdentityCount,
                    record.Receipt.LineageEdgeCount))).ToArray());

        return JsonSerializer.Serialize(document, JsonOptions);
    }

    public static CorridorRouteGhostCommitLedger Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("A serialized route-ghost ledger document is required.", nameof(json));

        var document = JsonSerializer.Deserialize<LedgerDocument>(json, JsonOptions)
            ?? throw new InvalidDataException("The route-ghost ledger document is empty.");
        if (document.SchemaVersion != CurrentSchemaVersion)
            throw new InvalidDataException(
                $"Unsupported route-ghost ledger schema version {document.SchemaVersion}.");
        if (document.Initial is null || document.InitialIdentities is null || document.Revisions is null)
            throw new InvalidDataException("The route-ghost ledger document is missing its baseline or revision collection.");

        var initial = Restore(document.Initial);
        var initialIdentities = Restore(document.InitialIdentities, initial);
        var ledger = new CorridorRouteGhostCommitLedger(initial, initialIdentities);

        foreach (var revision in document.Revisions)
        {
            if (revision is null
                || revision.Source is null
                || revision.SourceIdentities is null
                || revision.Candidate is null
                || revision.CandidateIdentities is null
                || revision.Lineage is null
                || revision.Receipt is null)
                throw new InvalidDataException("A route-ghost revision record is incomplete.");

            var source = Restore(revision.Source);
            var sourceIdentities = Restore(revision.SourceIdentities, source);
            if (!Equivalent(source, ledger.Current)
                || !Equivalent(sourceIdentities, ledger.CurrentIdentities))
                throw new InvalidDataException("The persisted route-ghost revision chain is discontinuous.");

            var candidate = Restore(revision.Candidate);
            var candidateIdentities = Restore(revision.CandidateIdentities, candidate);
            var lineage = Restore(revision.Lineage, sourceIdentities, candidateIdentities);
            var preview = ledger.Preview(candidate, candidateIdentities, lineage);
            var expectedReceipt = new CorridorRouteGhostCommitReceipt(
                revision.Receipt.CommitId,
                revision.Receipt.RouteGhostId,
                revision.Receipt.SourceRevision,
                revision.Receipt.CommittedRevision,
                revision.Receipt.WorldSnapshotId,
                revision.Receipt.SegmentCount,
                revision.Receipt.LogicalIdentityCount,
                revision.Receipt.LineageEdgeCount);
            if (!StringComparer.Ordinal.Equals(preview.PreviewId, expectedReceipt.CommitId))
                throw new InvalidDataException("The persisted revision receipt does not match its reconstructed content digest.");

            var actualReceipt = ledger.Commit(preview);
            if (actualReceipt != expectedReceipt)
                throw new InvalidDataException("The persisted revision receipt does not match the reconstructed commit.");
        }

        return ledger;
    }

    private static bool Equivalent(CorridorRouteGhost left, CorridorRouteGhost right) =>
        StringComparer.Ordinal.Equals(
            JsonSerializer.Serialize(Capture(left), JsonOptions),
            JsonSerializer.Serialize(Capture(right), JsonOptions));

    private static bool Equivalent(CorridorSegmentIdentitySet left, CorridorSegmentIdentitySet right) =>
        StringComparer.Ordinal.Equals(
            JsonSerializer.Serialize(Capture(left), JsonOptions),
            JsonSerializer.Serialize(Capture(right), JsonOptions));

    private static GhostDocument Capture(CorridorRouteGhost ghost) => new(
        ghost.Id,
        ghost.Revision,
        new WorldDocument(
            ghost.World.WorldId,
            ghost.World.RegionId,
            ghost.World.SnapshotId,
            ghost.World.CoordinateFrameId,
            ghost.World.LengthUnitId,
            ghost.World.ElevationDatumId,
            ghost.World.PositiveVerticalAxis,
            ghost.World.Revision),
        Capture(ghost.StartSlot),
        Capture(ghost.TargetSlot),
        ghost.Waypoints.Select(point => new WaypointDocument(point.X, point.Y, point.Z)).ToArray());

    private static EndpointDocument Capture(CorridorEndpointSlot slot) => new(
        slot.Id, slot.OwnerId, (int)slot.Kind,
        new WaypointDocument(slot.Position.X, slot.Position.Y, slot.Position.Z),
        (int)slot.OutwardDirection, slot.IsAvailable);

    private static IdentitySetDocument Capture(CorridorSegmentIdentitySet identities) => new(
        identities.CorridorId,
        identities.CorridorRevision,
        identities.Identities.Select(identity =>
            new IdentityDocument(identity.SegmentId, identity.LogicalSegmentId)).ToArray());

    private static CorridorRouteGhost Restore(GhostDocument snapshot)
    {
        if (snapshot.World is null || snapshot.StartSlot is null
            || snapshot.TargetSlot is null || snapshot.Waypoints is null)
            throw new InvalidDataException("A route-ghost snapshot is incomplete.");
        var world = new WorldSnapshotReference(
            snapshot.World.WorldId,
            snapshot.World.RegionId,
            snapshot.World.SnapshotId,
            snapshot.World.CoordinateFrameId,
            snapshot.World.LengthUnitId,
            snapshot.World.ElevationDatumId,
            snapshot.World.PositiveVerticalAxis,
            snapshot.World.Revision);
        return new CorridorRouteGhost(
            snapshot.Id,
            snapshot.Revision,
            world,
            Restore(snapshot.StartSlot),
            Restore(snapshot.TargetSlot),
            snapshot.Waypoints.Select(Restore));
    }

    private static CorridorEndpointSlot Restore(EndpointDocument slot)
    {
        if (slot.Position is null)
            throw new InvalidDataException("A route endpoint is missing its position.");
        return new CorridorEndpointSlot(
            slot.Id,
            slot.OwnerId,
            (CorridorEndpointKind)slot.Kind,
            Restore(slot.Position),
            (CorridorEdgeDirection)slot.OutwardDirection,
            slot.IsAvailable);
    }

    private static CorridorWaypoint Restore(WaypointDocument point) =>
        new(point.X, point.Y, point.Z);

    private static CorridorSegmentIdentitySet Restore(
        IdentitySetDocument snapshot,
        CorridorRouteGhost ghost)
    {
        if (snapshot.Identities is null)
            throw new InvalidDataException("A route-ghost identity set is incomplete.");
        return new CorridorSegmentIdentitySet(
            ghost,
            snapshot.Identities.Select(identity =>
                new CorridorSegmentIdentity(identity.SegmentId, identity.LogicalSegmentId)));
    }

    private static CorridorSegmentLineage Restore(
        LineageDocument snapshot,
        CorridorSegmentIdentitySet source,
        CorridorSegmentIdentitySet candidate)
    {
        if (snapshot.Links is null
            || !StringComparer.Ordinal.Equals(snapshot.CorridorId, source.CorridorId)
            || snapshot.FromRevision != source.CorridorRevision
            || snapshot.ToRevision != candidate.CorridorRevision)
            throw new InvalidDataException("The persisted lineage header does not match its revision identities.");
        return new CorridorSegmentLineage(
            source,
            candidate,
            snapshot.Links.Select(link =>
                new CorridorSegmentLineageLink(link.FromLogicalSegmentId, link.ToLogicalSegmentId)));
    }

    private sealed record LedgerDocument(
        int SchemaVersion,
        GhostDocument Initial,
        IdentitySetDocument InitialIdentities,
        RevisionDocument[] Revisions);

    private sealed record RevisionDocument(
        GhostDocument Source,
        IdentitySetDocument SourceIdentities,
        GhostDocument Candidate,
        IdentitySetDocument CandidateIdentities,
        LineageDocument Lineage,
        ReceiptDocument Receipt);

    private sealed record GhostDocument(
        string Id,
        long Revision,
        WorldDocument World,
        EndpointDocument StartSlot,
        EndpointDocument TargetSlot,
        WaypointDocument[] Waypoints);

    private sealed record WorldDocument(
        string WorldId,
        string RegionId,
        string SnapshotId,
        string CoordinateFrameId,
        string LengthUnitId,
        string ElevationDatumId,
        int PositiveVerticalAxis,
        long Revision);

    private sealed record EndpointDocument(
        string Id,
        string OwnerId,
        int Kind,
        WaypointDocument Position,
        int OutwardDirection,
        bool IsAvailable);

    private sealed record WaypointDocument(long X, long Y, long Z);

    private sealed record IdentitySetDocument(
        string CorridorId,
        long CorridorRevision,
        IdentityDocument[] Identities);

    private sealed record IdentityDocument(string SegmentId, string LogicalSegmentId);

    private sealed record LineageDocument(
        string CorridorId,
        long FromRevision,
        long ToRevision,
        LineageLinkDocument[] Links);

    private sealed record LineageLinkDocument(
        string FromLogicalSegmentId,
        string ToLogicalSegmentId);

    private sealed record ReceiptDocument(
        string CommitId,
        string RouteGhostId,
        long SourceRevision,
        long CommittedRevision,
        string WorldSnapshotId,
        int SegmentCount,
        int LogicalIdentityCount,
        int LineageEdgeCount);
}
