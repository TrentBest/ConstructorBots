using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ConstructorBots.Simulation;

/// <summary>
/// Immutable, deterministic preview of one proposed route-ghost revision.
/// It captures the exact base revision, candidate geometry, segment identities,
/// and caller-declared lineage. It is design intent only: no Physics evaluation,
/// construction approval, cost quote, or live track-network mutation is implied.
/// </summary>
public sealed class CorridorRouteGhostPreview
{
    internal CorridorRouteGhostPreview(
        string previewId,
        long baseRevision,
        CorridorRouteGhost candidate,
        CorridorSegmentIdentitySet identities,
        CorridorSegmentLineage lineage)
    {
        PreviewId = previewId;
        BaseRevision = baseRevision;
        Candidate = candidate;
        Identities = identities;
        Lineage = lineage;
    }

    public string PreviewId { get; }
    public string RouteGhostId => Candidate.Id;
    public long BaseRevision { get; }
    public long CandidateRevision => Candidate.Revision;
    public CorridorRouteGhost Candidate { get; }
    public CorridorSegmentIdentitySet Identities { get; }
    public CorridorSegmentLineage Lineage { get; }
}

/// <summary>
/// Immutable receipt for one accepted design commit. The receipt identifies the exact
/// candidate revision and preview digest; it is not a construction authorization.
/// </summary>
public sealed record CorridorRouteGhostCommitReceipt(
    string CommitId,
    string RouteGhostId,
    long SourceRevision,
    long CommittedRevision,
    string WorldSnapshotId,
    int SegmentCount,
    int LogicalIdentityCount,
    int LineageEdgeCount);

/// <summary>
/// One accepted route-ghost revision transition, retaining both sides of the edit,
/// exact identity assignments, declared lineage, and immutable commit receipt.
/// This is an in-memory audit record, not a durable journal entry.
/// </summary>
public sealed record CorridorRouteGhostRevisionRecord(
    CorridorRouteGhost Source,
    CorridorSegmentIdentitySet SourceIdentities,
    CorridorRouteGhost Candidate,
    CorridorSegmentIdentitySet CandidateIdentities,
    CorridorSegmentLineage Lineage,
    CorridorRouteGhostCommitReceipt Receipt);

/// <summary>
/// In-memory, single-writer commit boundary for route-ghost design revisions.
/// A preview is accepted only against the ledger's current revision, and the
/// candidate's complete segment identity and lineage declarations must match it.
/// This ledger is not durable and does not claim concurrent-caller safety.
/// </summary>
public sealed class CorridorRouteGhostCommitLedger
{
    private CorridorRouteGhost _current;
    private CorridorSegmentIdentitySet _currentIdentities;
    private readonly Dictionary<string, CorridorRouteGhostCommitReceipt> _receipts =
        new(StringComparer.Ordinal);
    private readonly List<CorridorRouteGhostRevisionRecord> _revisionHistory = [];

    public CorridorRouteGhostCommitLedger(
        CorridorRouteGhost initial,
        CorridorSegmentIdentitySet initialIdentities)
    {
        ArgumentNullException.ThrowIfNull(initial);
        ArgumentNullException.ThrowIfNull(initialIdentities);
        ValidateIdentitySet(initial, initialIdentities, nameof(initialIdentities));
        _current = initial;
        _currentIdentities = initialIdentities;
        Initial = initial;
        InitialIdentities = initialIdentities;
    }

    /// <summary>The baseline from which this in-memory ledger began.</summary>
    public CorridorRouteGhost Initial { get; }

    /// <summary>The complete identity assignment for the initial baseline revision.</summary>
    public CorridorSegmentIdentitySet InitialIdentities { get; }

    /// <summary>
    /// Accepted transitions in commit order. Each entry retains its source and candidate
    /// snapshots so callers can inspect the complete revision chain, not just its tip.
    /// The returned collection is a defensive, read-only snapshot.
    /// </summary>
    public IReadOnlyList<CorridorRouteGhostRevisionRecord> RevisionHistory =>
        Array.AsReadOnly(_revisionHistory.ToArray());

    public CorridorRouteGhost Current => _current;
    public CorridorSegmentIdentitySet CurrentIdentities => _currentIdentities;

    /// <summary>
    /// Creates a read-only preview for exactly the next revision. The supplied lineage
    /// must connect the ledger's current identity set to the candidate identity set.
    /// </summary>
    public CorridorRouteGhostPreview Preview(
        CorridorRouteGhost candidate,
        CorridorSegmentIdentitySet candidateIdentities,
        CorridorSegmentLineage lineage)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(candidateIdentities);
        ArgumentNullException.ThrowIfNull(lineage);

        if (!StringComparer.Ordinal.Equals(candidate.Id, _current.Id))
            throw new ArgumentException("A preview must target the ledger's exact route-ghost identity.", nameof(candidate));
        if (candidate.Revision != checked(_current.Revision + 1))
            throw new InvalidOperationException("A preview must be exactly one revision beyond the current committed route ghost.");
        ValidateIdentitySet(candidate, candidateIdentities, nameof(candidateIdentities));
        if (lineage.CorridorId != _current.Id
            || lineage.FromRevision != _current.Revision
            || lineage.ToRevision != candidate.Revision)
            throw new ArgumentException("Lineage must connect the current committed revision to this exact candidate revision.", nameof(lineage));
        if (!WorldMatches(_current.World, candidate.World))
            throw new ArgumentException("A route-ghost edit cannot silently change its world snapshot or coordinate conventions.", nameof(candidate));

        var digest = ComputePreviewId(_current, candidate, candidateIdentities, lineage);
        return new CorridorRouteGhostPreview(digest, _current.Revision, candidate, candidateIdentities, lineage);
    }

    /// <summary>
    /// Commits a previously created preview if its base revision is still current.
    /// Replaying an already committed preview returns its original immutable receipt.
    /// </summary>
    public CorridorRouteGhostCommitReceipt Commit(CorridorRouteGhostPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);
        if (_receipts.TryGetValue(preview.PreviewId, out var existing))
            return existing;

        if (!StringComparer.Ordinal.Equals(preview.RouteGhostId, _current.Id)
            || preview.BaseRevision != _current.Revision
            || preview.CandidateRevision != checked(_current.Revision + 1))
            throw new InvalidOperationException("Stale route-ghost preview: the committed route revision has changed.");

        ValidateIdentitySet(preview.Candidate, preview.Identities, nameof(preview));
        if (preview.Lineage.CorridorId != _current.Id
            || preview.Lineage.FromRevision != _current.Revision
            || preview.Lineage.ToRevision != preview.CandidateRevision)
            throw new InvalidOperationException("The preview lineage no longer matches the current committed route revision.");
        var expectedId = ComputePreviewId(_current, preview.Candidate, preview.Identities, preview.Lineage);
        if (!StringComparer.Ordinal.Equals(expectedId, preview.PreviewId))
            throw new InvalidOperationException("The preview content digest does not match its immutable candidate data.");

        var receipt = new CorridorRouteGhostCommitReceipt(
            preview.PreviewId,
            preview.RouteGhostId,
            preview.BaseRevision,
            preview.CandidateRevision,
            preview.Candidate.World.SnapshotId,
            preview.Candidate.Segments.Count,
            preview.Identities.Identities.Count,
            preview.Lineage.Links.Count);

        var source = _current;
        var sourceIdentities = _currentIdentities;
        _current = preview.Candidate;
        _currentIdentities = preview.Identities;
        _receipts.Add(preview.PreviewId, receipt);
        _revisionHistory.Add(new CorridorRouteGhostRevisionRecord(
            source, sourceIdentities, preview.Candidate, preview.Identities, preview.Lineage, receipt));
        return receipt;
    }

    private static void ValidateIdentitySet(
        CorridorRouteGhost ghost,
        CorridorSegmentIdentitySet identities,
        string parameterName)
    {
        if (!StringComparer.Ordinal.Equals(ghost.Id, identities.CorridorId)
            || ghost.Revision != identities.CorridorRevision
            || identities.Identities.Count != ghost.Segments.Count)
            throw new ArgumentException("The identity set must cover every segment in the exact candidate route-ghost revision.", parameterName);
        for (var i = 0; i < ghost.Segments.Count; i++)
            if (!StringComparer.Ordinal.Equals(ghost.Segments[i].Id, identities.Identities[i].SegmentId))
                throw new ArgumentException("The identity set must preserve the candidate's exact ordered segment identities.", parameterName);
    }

    private static bool WorldMatches(WorldSnapshotReference left, WorldSnapshotReference right) =>
        left.WorldId == right.WorldId
        && left.RegionId == right.RegionId
        && left.SnapshotId == right.SnapshotId
        && left.CoordinateFrameId == right.CoordinateFrameId
        && left.LengthUnitId == right.LengthUnitId
        && left.ElevationDatumId == right.ElevationDatumId
        && left.PositiveVerticalAxis == right.PositiveVerticalAxis
        && left.Revision == right.Revision;

    private static string ComputePreviewId(
        CorridorRouteGhost source,
        CorridorRouteGhost candidate,
        CorridorSegmentIdentitySet identities,
        CorridorSegmentLineage lineage)
    {
        var builder = new StringBuilder();
        static void Add(StringBuilder target, string value) =>
            target.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value).Append('|');
        static void AddNumber(StringBuilder target, long value) =>
            target.Append(value.ToString(CultureInfo.InvariantCulture)).Append('|');

        static void AddWorld(StringBuilder target, WorldSnapshotReference world)
        {
            Add(target, "world");
            Add(target, world.WorldId);
            Add(target, world.RegionId);
            Add(target, world.SnapshotId);
            Add(target, world.CoordinateFrameId);
            Add(target, world.LengthUnitId);
            Add(target, world.ElevationDatumId);
            AddNumber(target, world.PositiveVerticalAxis);
            AddNumber(target, world.Revision);
        }

        static void AddEndpoint(StringBuilder target, CorridorEndpointSlot slot)
        {
            Add(target, "endpoint");
            Add(target, slot.Id);
            Add(target, slot.OwnerId);
            AddNumber(target, (int)slot.Kind);
            AddNumber(target, slot.Position.X);
            AddNumber(target, slot.Position.Y);
            AddNumber(target, slot.Position.Z);
            AddNumber(target, (int)slot.OutwardDirection);
            AddNumber(target, slot.IsAvailable ? 1 : 0);
        }

        static void AddRouteGhost(StringBuilder target, CorridorRouteGhost ghost)
        {
            Add(target, "route-ghost");
            Add(target, ghost.Id);
            AddNumber(target, ghost.Revision);
            AddWorld(target, ghost.World);
            Add(target, "start-slot");
            AddEndpoint(target, ghost.StartSlot);
            Add(target, "target-slot");
            AddEndpoint(target, ghost.TargetSlot);
            Add(target, "waypoints");
            AddNumber(target, ghost.Waypoints.Count);
            foreach (var point in ghost.Waypoints)
            {
                AddNumber(target, point.X);
                AddNumber(target, point.Y);
                AddNumber(target, point.Z);
            }
        }

        AddRouteGhost(builder, source);
        AddRouteGhost(builder, candidate);
        Add(builder, "segment-identities");
        AddNumber(builder, identities.Identities.Count);
        foreach (var identity in identities.Identities)
        {
            Add(builder, identity.SegmentId);
            Add(builder, identity.LogicalSegmentId);
        }
        Add(builder, "lineage-links");
        AddNumber(builder, lineage.Links.Count);
        // Lineage is a relation, not a traversal sequence. Canonical ordering makes
        // equivalent link sets produce the same preview digest regardless of caller order.
        foreach (var link in lineage.Links
            .OrderBy(item => item.FromLogicalSegmentId, StringComparer.Ordinal)
            .ThenBy(item => item.ToLogicalSegmentId, StringComparer.Ordinal))
        {
            Add(builder, link.FromLogicalSegmentId);
            Add(builder, link.ToLogicalSegmentId);
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
