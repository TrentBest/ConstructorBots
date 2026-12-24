namespace ConstructorBots.Simulation;

/// <summary>
/// Deterministic first-pass orthogonal route proposal between two explicitly selected,
/// available endpoint slots. This creates design-only ghost geometry; it does not inspect
/// terrain, reserve cells, consume inventory, or claim that a road can be built.
/// </summary>
public static class CorridorRouteGhostPlanner
{
    /// <summary>
    /// Extends from the start slot along its declared cardinal axis to the target's
    /// coordinate on that axis, then makes at most one perpendicular turn to the exact
    /// target slot. Both endpoints and the world snapshot remain explicit inputs.
    /// </summary>
    public static CorridorRouteGhost CreateOrthogonal(
        string id,
        long revision,
        WorldSnapshotReference world,
        CorridorEndpointSlot startSlot,
        CorridorEndpointSlot targetSlot)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(startSlot);
        ArgumentNullException.ThrowIfNull(targetSlot);

        if (!startSlot.IsAvailable || startSlot.Kind != CorridorEndpointKind.HeadquartersEntrance)
            throw new ArgumentException("The start must be an available headquarters entrance slot.", nameof(startSlot));
        if (!targetSlot.IsAvailable || targetSlot.Kind != CorridorEndpointKind.ResourceEdge)
            throw new ArgumentException("The target must be an available resource edge slot.", nameof(targetSlot));
        if (startSlot.Position.Z != targetSlot.Position.Z)
            throw new ArgumentException("The first orthogonal planner supports endpoints on the same declared vertical level.");

        var start = startSlot.Position;
        var target = targetSlot.Position;
        var points = new List<CorridorWaypoint> { start };

        switch (startSlot.OutwardDirection)
        {
            case CorridorEdgeDirection.East:
                if (target.X <= start.X)
                    throw new ArgumentException("The target must lie east of an east-facing start slot.", nameof(targetSlot));
                AddDistinct(points, new CorridorWaypoint(target.X, start.Y, start.Z));
                break;
            case CorridorEdgeDirection.West:
                if (target.X >= start.X)
                    throw new ArgumentException("The target must lie west of a west-facing start slot.", nameof(targetSlot));
                AddDistinct(points, new CorridorWaypoint(target.X, start.Y, start.Z));
                break;
            case CorridorEdgeDirection.North:
                if (target.Y <= start.Y)
                    throw new ArgumentException("The target must lie north of a north-facing start slot.", nameof(targetSlot));
                AddDistinct(points, new CorridorWaypoint(start.X, target.Y, start.Z));
                break;
            case CorridorEdgeDirection.South:
                if (target.Y >= start.Y)
                    throw new ArgumentException("The target must lie south of a south-facing start slot.", nameof(targetSlot));
                AddDistinct(points, new CorridorWaypoint(start.X, target.Y, start.Z));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(startSlot));
        }

        AddDistinct(points, target);
        return new CorridorRouteGhost(id, revision, world, startSlot, targetSlot, points);
    }

    private static void AddDistinct(List<CorridorWaypoint> points, CorridorWaypoint point)
    {
        if (points[^1] != point)
            points.Add(point);
    }
}
