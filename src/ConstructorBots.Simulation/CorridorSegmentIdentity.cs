namespace ConstructorBots.Simulation;

/// <summary>
/// Caller-assigned logical identity for one segment in one exact corridor revision.
/// SegmentId remains revision-scoped; LogicalSegmentId is the durable domain identity.
/// </summary>
public sealed record CorridorSegmentIdentity
{
    public CorridorSegmentIdentity(string segmentId, string logicalSegmentId)
    {
        if (string.IsNullOrWhiteSpace(segmentId))
            throw new ArgumentException("A revision-scoped segment ID is required.", nameof(segmentId));
        if (string.IsNullOrWhiteSpace(logicalSegmentId))
            throw new ArgumentException("A caller-assigned logical segment ID is required.", nameof(logicalSegmentId));
        SegmentId = segmentId;
        LogicalSegmentId = logicalSegmentId;
    }
    public string SegmentId { get; }
    public string LogicalSegmentId { get; }
}

/// <summary>
/// Complete explicit identity assignment for every segment in one corridor revision.
/// No ordinal, coordinate, or geometric matching is performed.
/// </summary>
public sealed class CorridorSegmentIdentitySet
{
    private readonly CorridorSegmentIdentity[] _identities;

    public CorridorSegmentIdentitySet(CorridorAlignment corridor,
        IEnumerable<CorridorSegmentIdentity> identities)
    {
        ArgumentNullException.ThrowIfNull(corridor);
        ArgumentNullException.ThrowIfNull(identities);
        var items = identities.ToArray();
        if (items.Any(item => item is null))
            throw new ArgumentException("Identity assignments cannot contain null entries.", nameof(identities));
        var segments = corridor.Segments;
        if (items.Length != segments.Count
            || items.Select(x => x.SegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length
            || items.Select(x => x.LogicalSegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("Every corridor segment must have exactly one unique logical identity.", nameof(identities));
        for (var i = 0; i < segments.Count; i++)
            if (!StringComparer.Ordinal.Equals(items[i].SegmentId, segments[i].Id))
                throw new ArgumentException("Identity assignments must follow the exact corridor segment order and revision.", nameof(identities));
        CorridorId = corridor.Id;
        CorridorRevision = corridor.Revision;
        _identities = items.ToArray();
    }

    /// <summary>
    /// Assigns explicit logical identities to every revision-scoped segment in one route-ghost revision.
    /// Identity continuity across later edits remains caller-declared through CorridorSegmentLineage.
    /// </summary>
    public CorridorSegmentIdentitySet(CorridorRouteGhost routeGhost,
        IEnumerable<CorridorSegmentIdentity> identities)
    {
        ArgumentNullException.ThrowIfNull(routeGhost);
        ArgumentNullException.ThrowIfNull(identities);
        var items = identities.ToArray();
        if (items.Any(item => item is null))
            throw new ArgumentException("Identity assignments cannot contain null entries.", nameof(identities));
        var segments = routeGhost.Segments;
        if (items.Length != segments.Count
            || items.Select(x => x.SegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length
            || items.Select(x => x.LogicalSegmentId).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("Every route-ghost segment must have exactly one unique logical identity.", nameof(identities));
        for (var i = 0; i < segments.Count; i++)
            if (!StringComparer.Ordinal.Equals(items[i].SegmentId, segments[i].Id))
                throw new ArgumentException("Identity assignments must follow the exact route-ghost segment order and revision.", nameof(identities));
        CorridorId = routeGhost.Id;
        CorridorRevision = routeGhost.Revision;
        _identities = items.ToArray();
    }

    public string CorridorId { get; }
    public long CorridorRevision { get; }
    public IReadOnlyList<CorridorSegmentIdentity> Identities => Array.AsReadOnly(_identities.ToArray());
}

/// <summary>
/// Explicit many-to-many identity lineage between two revisions of one corridor.
/// Multiple outgoing links represent a split; multiple incoming links represent a merge.
/// Missing links intentionally mean retired/new identity; no continuity is inferred.
/// </summary>
public sealed record CorridorSegmentLineageLink
{
    public CorridorSegmentLineageLink(string fromLogicalSegmentId, string toLogicalSegmentId)
    {
        if (string.IsNullOrWhiteSpace(fromLogicalSegmentId))
            throw new ArgumentException("A source logical segment ID is required.", nameof(fromLogicalSegmentId));
        if (string.IsNullOrWhiteSpace(toLogicalSegmentId))
            throw new ArgumentException("A destination logical segment ID is required.", nameof(toLogicalSegmentId));
        FromLogicalSegmentId = fromLogicalSegmentId;
        ToLogicalSegmentId = toLogicalSegmentId;
    }
    public string FromLogicalSegmentId { get; }
    public string ToLogicalSegmentId { get; }
}

public sealed class CorridorSegmentLineage
{
    private readonly CorridorSegmentLineageLink[] _links;

    public CorridorSegmentLineage(CorridorSegmentIdentitySet from,
        CorridorSegmentIdentitySet to, IEnumerable<CorridorSegmentLineageLink> links)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(links);
        if (!StringComparer.Ordinal.Equals(from.CorridorId, to.CorridorId)
            || to.CorridorRevision <= from.CorridorRevision)
            throw new ArgumentException("Lineage must connect increasing revisions of the same corridor.");
        var items = links.ToArray();
        if (items.Any(item => item is null))
            throw new ArgumentException("Lineage collections cannot contain null entries.", nameof(links));
        var fromIds = from.Identities.Select(x => x.LogicalSegmentId).ToHashSet(StringComparer.Ordinal);
        var toIds = to.Identities.Select(x => x.LogicalSegmentId).ToHashSet(StringComparer.Ordinal);
        if (items.Any(x => !fromIds.Contains(x.FromLogicalSegmentId) || !toIds.Contains(x.ToLogicalSegmentId)))
            throw new ArgumentException("Every lineage edge must reference identities in its exact source and destination revision.", nameof(links));
        if (items.Select(x => (x.FromLogicalSegmentId, x.ToLogicalSegmentId)).Distinct().Count() != items.Length)
            throw new ArgumentException("Duplicate lineage edges are not permitted.", nameof(links));
        CorridorId = from.CorridorId;
        FromRevision = from.CorridorRevision;
        ToRevision = to.CorridorRevision;
        _links = items.ToArray();
    }

    public string CorridorId { get; }
    public long FromRevision { get; }
    public long ToRevision { get; }
    public IReadOnlyList<CorridorSegmentLineageLink> Links => Array.AsReadOnly(_links.ToArray());
}
