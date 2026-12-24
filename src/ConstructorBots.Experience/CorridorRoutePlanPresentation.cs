using System.Numerics;
using ConstructorBots.Simulation;

namespace ConstructorBots.Experience;

/// <summary>
/// Explicit adapter between the route domain's X/Y-horizontal, Z-elevation metre frame
/// and the Fabrication Yard presentation's X/Z-horizontal, Y-up metre frame.
/// This is a named scenario fixture, not surveyed terrain or construction evidence.
/// </summary>
public static class CorridorRoutePlanPresentation
{
    public const string WorldId = "constructorbots.fabrication-yard";
    public const string RegionId = "starter-yard";
    public const string CoordinateFrameId = "constructorbots.fabrication-yard.route-z-up.v1";
    public const string ElevationDatumId = "constructorbots.fabrication-yard.grade.v1";
    public const string PlanId = "yard-to-resource-route";
    public const string DisplayName = "Yard to Resource Edge";

    public static CorridorRouteGhostCommitLedger CreateStarterLedger()
    {
        var world = new WorldSnapshotReference(
            WorldId,
            RegionId,
            WorksiteSceneLayout.WorldSnapshotId,
            CoordinateFrameId,
            WorksiteSceneLayout.LengthUnitId,
            ElevationDatumId,
            positiveVerticalAxis: 1,
            revision: WorksiteSceneLayout.WorldRevision);
        var start = new CorridorEndpointSlot(
            "yard-east-entrance", "yard", CorridorEndpointKind.HeadquartersEntrance,
            new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.East, isAvailable: true);
        var target = new CorridorEndpointSlot(
            "resource-south-edge", "resource-deposit", CorridorEndpointKind.ResourceEdge,
            new CorridorWaypoint(4, 2, 0), CorridorEdgeDirection.West, isAvailable: true);
        var route = new CorridorRouteGhost(
            PlanId, 1, world, start, target,
            [
                new CorridorWaypoint(0, 0, 0),
                new CorridorWaypoint(2, 0, 0),
                new CorridorWaypoint(2, 2, 0),
                new CorridorWaypoint(4, 2, 0)
            ]);
        var identities = new CorridorSegmentIdentitySet(route,
        [
            new CorridorSegmentIdentity(route.Segments[0].Id, "yard-main"),
            new CorridorSegmentIdentity(route.Segments[1].Id, "resource-approach"),
            new CorridorSegmentIdentity(route.Segments[2].Id, "resource-main")
        ]);
        return new CorridorRouteGhostCommitLedger(route, identities);
    }

    /// <summary>
    /// Maps route (X,Y,Z) to presentation (X,Z,Y) after checking the exact declared
    /// world/frame/unit/elevation contract. No scale conversion or datum inference occurs.
    /// </summary>
    public static Vector3 ToPresentationPosition(CorridorWaypoint waypoint, WorldSnapshotReference world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!StringComparer.Ordinal.Equals(world.WorldId, WorldId)
            || !StringComparer.Ordinal.Equals(world.RegionId, RegionId)
            || !StringComparer.Ordinal.Equals(world.SnapshotId, WorksiteSceneLayout.WorldSnapshotId)
            || !StringComparer.Ordinal.Equals(world.CoordinateFrameId, CoordinateFrameId)
            || !StringComparer.Ordinal.Equals(world.LengthUnitId, WorksiteSceneLayout.LengthUnitId)
            || !StringComparer.Ordinal.Equals(world.ElevationDatumId, ElevationDatumId)
            || world.PositiveVerticalAxis != 1
            || world.Revision != WorksiteSceneLayout.WorldRevision)
            throw new InvalidOperationException("The route world provenance does not match the explicit Fabrication Yard presentation adapter.");
        return new Vector3(checked((float)waypoint.X), checked((float)waypoint.Z), checked((float)waypoint.Y));
    }

    /// <summary>
    /// Creates and commits a perpendicular dogleg edit with caller-visible logical identity
    /// assignments and explicit one-to-many lineage for the replaced segment.
    /// </summary>
    public static CorridorRouteGhostCommitReceipt OffsetSegment(
        CorridorRouteGhostCommitLedger ledger,
        string selectedSegmentId,
        CorridorCoordinateAxis perpendicularAxis,
        long offset)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        var source = ledger.Current;
        var sourceIdentities = ledger.CurrentIdentities;
        var selected = source.Segments.SingleOrDefault(segment =>
            StringComparer.Ordinal.Equals(segment.Id, selectedSegmentId))
            ?? throw new ArgumentException("The selected segment does not belong to the current route revision.", nameof(selectedSegmentId));
        var candidate = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            source, source.Revision, selectedSegmentId, perpendicularAxis, offset);

        var selectedIndex = selected.Ordinal - 1;
        var candidateIdentities = new List<CorridorSegmentIdentity>(candidate.Segments.Count);
        var lineageLinks = new List<CorridorSegmentLineageLink>();
        for (var candidateIndex = 0; candidateIndex < candidate.Segments.Count; candidateIndex++)
        {
            string logicalId;
            if (candidateIndex < selectedIndex)
            {
                logicalId = sourceIdentities.Identities[candidateIndex].LogicalSegmentId;
            }
            else if (candidateIndex <= selectedIndex + 2)
            {
                var suffix = (candidateIndex - selectedIndex) switch
                {
                    0 => "entry",
                    1 => "offset",
                    _ => "exit"
                };
                logicalId = sourceIdentities.Identities[selectedIndex].LogicalSegmentId + "." + suffix;
            }
            else
            {
                logicalId = sourceIdentities.Identities[candidateIndex - 2].LogicalSegmentId;
            }

            candidateIdentities.Add(new CorridorSegmentIdentity(
                candidate.Segments[candidateIndex].Id, logicalId));
        }

        var identitySet = new CorridorSegmentIdentitySet(candidate, candidateIdentities);
        for (var sourceIndex = 0; sourceIndex < source.Segments.Count; sourceIndex++)
        {
            var sourceLogicalId = sourceIdentities.Identities[sourceIndex].LogicalSegmentId;
            if (sourceIndex < selectedIndex)
                lineageLinks.Add(new CorridorSegmentLineageLink(sourceLogicalId, candidateIdentities[sourceIndex].LogicalSegmentId));
            else if (sourceIndex == selectedIndex)
            {
                for (var offsetIndex = 0; offsetIndex < 3; offsetIndex++)
                    lineageLinks.Add(new CorridorSegmentLineageLink(
                        sourceLogicalId, candidateIdentities[selectedIndex + offsetIndex].LogicalSegmentId));
            }
            else
                lineageLinks.Add(new CorridorSegmentLineageLink(
                    sourceLogicalId, candidateIdentities[sourceIndex + 2].LogicalSegmentId));
        }

        var lineage = new CorridorSegmentLineage(sourceIdentities, identitySet, lineageLinks);
        return ledger.Commit(ledger.Preview(candidate, identitySet, lineage));
    }
}
