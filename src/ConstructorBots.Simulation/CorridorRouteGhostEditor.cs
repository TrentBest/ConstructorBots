namespace ConstructorBots.Simulation;

/// <summary>Coordinate axis used by an explicit perpendicular route-ghost edit.</summary>
public enum CorridorCoordinateAxis
{
    X,
    Y,
    Z
}

/// <summary>
/// Deterministic, immutable route-ghost editing operations. A perpendicular offset replaces
/// one selected span with a three-span dogleg: step onto the offset axis, traverse parallel
/// to the selected span, then return to the original endpoint. This edits design intent only.
/// </summary>
public static class CorridorRouteGhostEditor
{
    /// <summary>
    /// Applies a signed perpendicular offset to one 1-based route segment ordinal.
    /// The caller supplies the axis and offset in the ghost's declared world coordinate
    /// frame and length unit. No snapping, unit conversion, collision test, or Physics
    /// feasibility evaluation is performed.
    /// </summary>
    public static CorridorRouteGhost ApplyPerpendicularOffset(
        CorridorRouteGhost ghost,
        long expectedRevision,
        string selectedSegmentId,
        CorridorCoordinateAxis perpendicularAxis,
        long offset)
    {
        ArgumentNullException.ThrowIfNull(ghost);
        if (string.IsNullOrWhiteSpace(selectedSegmentId))
            throw new ArgumentException("A revision-scoped route segment ID is required.", nameof(selectedSegmentId));
        if (expectedRevision != ghost.Revision)
            throw new InvalidOperationException(
                $"Stale route-ghost revision: expected {ghost.Revision}, received {expectedRevision}.");
        var selected = ghost.Segments.SingleOrDefault(segment =>
            StringComparer.Ordinal.Equals(segment.Id, selectedSegmentId));
        if (selected is null)
            throw new ArgumentException("The selected segment does not belong to the exact route-ghost revision.", nameof(selectedSegmentId));
        return ApplyPerpendicularOffset(ghost, expectedRevision, selected.Ordinal, perpendicularAxis, offset);
    }

    /// <summary>
    /// Convenience overload for a 1-based segment ordinal. Interactive callers should
    /// prefer the revision-scoped segment ID overload so stale selections fail closed.
    /// </summary>
    public static CorridorRouteGhost ApplyPerpendicularOffset(
        CorridorRouteGhost ghost,
        long expectedRevision,
        int selectedSegmentOrdinal,
        CorridorCoordinateAxis perpendicularAxis,
        long offset)
    {
        ArgumentNullException.ThrowIfNull(ghost);
        if (expectedRevision != ghost.Revision)
            throw new InvalidOperationException(
                $"Stale route-ghost revision: expected {ghost.Revision}, received {expectedRevision}.");
        if (!Enum.IsDefined(perpendicularAxis))
            throw new ArgumentOutOfRangeException(nameof(perpendicularAxis));
        if (offset == 0)
            throw new ArgumentOutOfRangeException(nameof(offset), "A perpendicular edit requires a nonzero signed offset.");

        var points = ghost.Waypoints;
        if (selectedSegmentOrdinal < 1 || selectedSegmentOrdinal >= points.Count)
            throw new ArgumentOutOfRangeException(nameof(selectedSegmentOrdinal));

        var start = points[selectedSegmentOrdinal - 1];
        var end = points[selectedSegmentOrdinal];
        var segmentAxis = GetSegmentAxis(start, end);
        if (segmentAxis == perpendicularAxis)
            throw new ArgumentException("The offset axis must be perpendicular to the selected segment.", nameof(perpendicularAxis));

        var shiftedStart = Offset(start, perpendicularAxis, offset);
        var shiftedEnd = Offset(end, perpendicularAxis, offset);
        var revisedWaypoints = new List<CorridorWaypoint>(points.Count + 2);
        for (var index = 0; index < selectedSegmentOrdinal; index++)
            revisedWaypoints.Add(points[index]);
        revisedWaypoints.Add(shiftedStart);
        revisedWaypoints.Add(shiftedEnd);
        for (var index = selectedSegmentOrdinal; index < points.Count; index++)
            revisedWaypoints.Add(points[index]);

        return new CorridorRouteGhost(
            ghost.Id,
            checked(ghost.Revision + 1),
            ghost.World,
            ghost.StartSlot,
            ghost.TargetSlot,
            revisedWaypoints);
    }

    private static CorridorCoordinateAxis GetSegmentAxis(CorridorWaypoint start, CorridorWaypoint end)
    {
        var changedAxes = (start.X != end.X ? 1 : 0)
            + (start.Y != end.Y ? 1 : 0)
            + (start.Z != end.Z ? 1 : 0);
        if (changedAxes != 1)
            throw new ArgumentException("The selected route span must be nonzero and axis-aligned.");
        if (start.X != end.X) return CorridorCoordinateAxis.X;
        if (start.Y != end.Y) return CorridorCoordinateAxis.Y;
        return CorridorCoordinateAxis.Z;
    }

    private static CorridorWaypoint Offset(
        CorridorWaypoint point,
        CorridorCoordinateAxis axis,
        long amount) => axis switch
        {
            CorridorCoordinateAxis.X => point with { X = checked(point.X + amount) },
            CorridorCoordinateAxis.Y => point with { Y = checked(point.Y + amount) },
            CorridorCoordinateAxis.Z => point with { Z = checked(point.Z + amount) },
            _ => throw new ArgumentOutOfRangeException(nameof(axis))
        };
}
