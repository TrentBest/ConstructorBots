using ConstructorBots.Simulation;

internal static class CorridorDesignAssertions
{
    private static void AssertThrows<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }

    public static void Run()
    {
        var world = new WorldSnapshotReference("world-01", "basin-west", "snapshot-42",
            "world-local-z-up", "game-unit", "sea-level-datum", 1, 42);
        var authored = new List<CorridorWaypoint>
        {
            new(0, 0, 0), new(10, 2, 1), new(20, 8, 2)
        };
        var corridor = new CorridorAlignment("mine-access-alignment", CorridorMode.Road,
            "mine-access-port", "warehouse-access-port", world, authored);
        authored[1] = new CorridorWaypoint(999, 999, 999);
        if (corridor.Waypoints[1] != new CorridorWaypoint(10, 2, 1)
            || corridor.Revision != 1 || corridor.World.SnapshotId != "snapshot-42")
            throw new InvalidOperationException("FAIL: corridor intent must defensively preserve ordered waypoints and exact world snapshot identity.");

        var initialSegments = corridor.Segments;
        if (initialSegments.Count != 2
            || initialSegments[0].Id != "mine-access-alignment:r1:segment:0001"
            || initialSegments[0].Ordinal != 1
            || initialSegments[0].StartWaypointIndex != 0
            || initialSegments[0].EndWaypointIndex != 1
            || initialSegments[0].Start != new CorridorWaypoint(0, 0, 0)
            || initialSegments[0].End != new CorridorWaypoint(10, 2, 1)
            || initialSegments[1].StartWaypointIndex != 1
            || initialSegments[1].EndWaypointIndex != 2)
            throw new InvalidOperationException("FAIL: corridor segments must preserve deterministic ordered adjacency and revision-scoped identity without inventing physical measurements.");

        var revised = corridor.Revise(1,
        [
            new CorridorWaypoint(0, 0, 0),
            new CorridorWaypoint(10, 4, 1),
            new CorridorWaypoint(20, 8, 2)
        ]);
        if (revised.Revision != 2 || corridor.Revision != 1
            || revised.Waypoints[1] != new CorridorWaypoint(10, 4, 1)
            || revised.World != world
            || revised.Segments.Count != 2
            || revised.Segments[0].Id != "mine-access-alignment:r2:segment:0001"
            || revised.Segments[0].Id == initialSegments[0].Id
            || revised.Segments[0].End != new CorridorWaypoint(10, 4, 1))
            throw new InvalidOperationException("FAIL: revising a corridor must create a new immutable revision without mutating prior design intent or its world binding.");

        var refreshedWorld = new WorldSnapshotReference("world-01", "basin-west", "snapshot-43",
            "world-local-z-up", "game-unit", "sea-level-datum", 1, 43);
        var resurveyed = revised.Revise(2, revised.Waypoints, refreshedWorld);
        if (resurveyed.Revision != 3 || resurveyed.World.SnapshotId != "snapshot-43"
            || resurveyed.World.Revision != 43)
            throw new InvalidOperationException("FAIL: an explicit re-survey must bind the next design revision to the new world snapshot.");

        try
        {
            revised.Revise(1, revised.Waypoints);
            throw new InvalidOperationException("FAIL: stale corridor revisions must not overwrite newer design intent.");
        }
        catch (InvalidOperationException exception) when (exception.Message.Contains("Stale corridor revision", StringComparison.Ordinal))
        {
        }

        try
        {
            _ = new CorridorAlignment("bad-corridor", CorridorMode.Road, "same-port", "same-port",
                world, [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(1, 0, 0)]);
            throw new InvalidOperationException("FAIL: corridor endpoints must be distinct.");
        }
        catch (ArgumentException)
        {
        }

        try
        {
            _ = new CorridorAlignment("bad-points", CorridorMode.Rail, "a", "b",
                world, [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(0, 0, 0)]);
            throw new InvalidOperationException("FAIL: adjacent duplicate waypoints must be rejected.");
        }
        catch (ArgumentException)
        {
        }

        try
        {
            _ = new CorridorAlignment("bad-mode", (CorridorMode)99, "a", "b",
                world, [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(1, 0, 0)]);
            throw new InvalidOperationException("FAIL: corridor transport mode must be a declared Road or Rail value.");
        }
        catch (ArgumentOutOfRangeException)
        {
        }

        try
        {
            _ = new WorldSnapshotReference("world-01", "basin-west", "snapshot-42",
                "world-local", "game-unit", "datum", 0, 42);
            throw new InvalidOperationException("FAIL: world coordinate conventions must declare a valid positive vertical axis.");
        }
        catch (ArgumentOutOfRangeException)
        {
        }
        var roadInstructions = new RoadSegmentInstructionSet(corridor,
        [
            RoadSegmentInstruction.For(corridor.Segments[0], RoadSegmentFunction.Straight, 0m),
            RoadSegmentInstruction.For(corridor.Segments[1], RoadSegmentFunction.Curve, -3m)
        ]);
        if (roadInstructions.CorridorRevision != corridor.Revision
            || roadInstructions.Instructions.Count != 2
            || roadInstructions.Instructions[1].SegmentId != corridor.Segments[1].Id
            || roadInstructions.Instructions[1].GradePercent != -3m
            || roadInstructions.Instructions[1].Function != RoadSegmentFunction.Curve)
            throw new InvalidOperationException("FAIL: road instructions must preserve ordered segment identity, function, and signed owner-declared grade.");

        AssertThrows<ArgumentException>(() => new RoadSegmentInstructionSet(revised,
        [
            RoadSegmentInstruction.For(corridor.Segments[0], RoadSegmentFunction.Straight),
            RoadSegmentInstruction.For(corridor.Segments[1], RoadSegmentFunction.Straight)
        ]), "instructions from an older corridor revision cannot be reused after a geometry edit");
        AssertThrows<ArgumentException>(() => new RoadSegmentInstructionSet(corridor,
        [
            RoadSegmentInstruction.For(corridor.Segments[1], RoadSegmentFunction.Straight),
            RoadSegmentInstruction.For(corridor.Segments[0], RoadSegmentFunction.Straight)
        ]), "instruction order must match corridor traversal order");
        AssertThrows<ArgumentException>(() => new RoadSegmentInstructionSet(corridor,
        [
            RoadSegmentInstruction.For(corridor.Segments[0], RoadSegmentFunction.Straight)
        ]), "every corridor segment must have exactly one instruction");
        var steepDeclaredGrade = new RoadSegmentInstruction(
            corridor.Id, corridor.Revision, corridor.Segments[0].Id,
            corridor.Segments[0].Start, corridor.Segments[0].End,
            RoadSegmentFunction.Straight, 125m);
        if (steepDeclaredGrade.GradePercent != 125m)
            throw new InvalidOperationException("FAIL: grade declarations remain owner data; ConstructorBots does not invent a physical grade limit.");


        var initialIdentity = new CorridorSegmentIdentitySet(corridor,
        [
            new CorridorSegmentIdentity(corridor.Segments[0].Id, "mine-mainline-west"),
            new CorridorSegmentIdentity(corridor.Segments[1].Id, "mine-mainline-east")
        ]);
        var splitRevision = corridor.Revise(corridor.Revision,
        [
            new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(5, 1, 0),
            new CorridorWaypoint(10, 2, 1), new CorridorWaypoint(20, 8, 2)
        ]);
        var splitIdentity = new CorridorSegmentIdentitySet(splitRevision,
        [
            new CorridorSegmentIdentity(splitRevision.Segments[0].Id, "mine-mainline-west"),
            new CorridorSegmentIdentity(splitRevision.Segments[1].Id, "mine-mainline-west-east-spur"),
            new CorridorSegmentIdentity(splitRevision.Segments[2].Id, "mine-mainline-east")
        ]);
        var splitLineage = new CorridorSegmentLineage(initialIdentity, splitIdentity,
        [
            new CorridorSegmentLineageLink("mine-mainline-west", "mine-mainline-west"),
            new CorridorSegmentLineageLink("mine-mainline-east", "mine-mainline-west-east-spur"),
            new CorridorSegmentLineageLink("mine-mainline-east", "mine-mainline-east")
        ]);
        if (splitLineage.Links.Count != 3 || splitLineage.FromRevision != corridor.Revision
            || splitLineage.ToRevision != splitRevision.Revision)
            throw new InvalidOperationException("FAIL: explicit split lineage must support fan-out.");

        var mergeSource = new CorridorSegmentIdentitySet(corridor,
        [
            new CorridorSegmentIdentity(corridor.Segments[0].Id, "mine-west"),
            new CorridorSegmentIdentity(corridor.Segments[1].Id, "mine-east")
        ]);
        var mergedIdentity = new CorridorSegmentIdentitySet(revised,
        [
            new CorridorSegmentIdentity(revised.Segments[0].Id, "mine-west-merged-east"),
            new CorridorSegmentIdentity(revised.Segments[1].Id, "mine-east-continuation")
        ]);
        var mergeLineage = new CorridorSegmentLineage(mergeSource, mergedIdentity,
        [
            new CorridorSegmentLineageLink("mine-west", "mine-west-merged-east"),
            new CorridorSegmentLineageLink("mine-east", "mine-west-merged-east"),
            new CorridorSegmentLineageLink("mine-east", "mine-east-continuation")
        ]);
        if (mergeLineage.Links.Count != 3)
            throw new InvalidOperationException("FAIL: explicit merge lineage must support fan-in.");

        AssertThrows<ArgumentException>(() => new CorridorSegmentIdentitySet(corridor,
        [
            new CorridorSegmentIdentity(corridor.Segments[0].Id, "duplicate"),
            new CorridorSegmentIdentity(corridor.Segments[1].Id, "duplicate")
        ]), "logical identities must be unique within one revision");
        AssertThrows<ArgumentException>(() => new CorridorSegmentLineage(initialIdentity, splitIdentity,
        [
            new CorridorSegmentLineageLink("mine-mainline-west", "unknown")
        ]), "lineage must reference exact source and destination identity sets");
        AssertThrows<ArgumentException>(() => new CorridorSegmentLineage(initialIdentity, splitIdentity,
        [
            new CorridorSegmentLineageLink("mine-mainline-west", "mine-mainline-west"),
            new CorridorSegmentLineageLink("mine-mainline-west", "mine-mainline-west")
        ]), "duplicate lineage edges must be rejected");
        AssertThrows<ArgumentException>(() => new CorridorSegmentIdentitySet(corridor,
            new CorridorSegmentIdentity[] { null! }), "identity collections must reject null entries");
        AssertThrows<ArgumentException>(() => new CorridorSegmentIdentitySet(routeGhost,
            new CorridorSegmentIdentity[] { null! }), "route-ghost identity collections must reject null entries");
        AssertThrows<ArgumentException>(() => new CorridorSegmentLineage(initialIdentity, splitIdentity,
            new CorridorSegmentLineageLink[] { null! }), "lineage collections must reject null entries");

        var slotInput = new List<CorridorEndpointSlot>
        {
            new("hq-east-01", "headquarters", CorridorEndpointKind.HeadquartersEntrance,
                new CorridorWaypoint(4, 2, 0), CorridorEdgeDirection.East, true),
            new("hq-east-02", "headquarters", CorridorEndpointKind.HeadquartersEntrance,
                new CorridorWaypoint(4, 4, 0), CorridorEdgeDirection.East, false)
        };
        var hqSlots = new CorridorEndpointSlotSet("headquarters",
            CorridorEndpointKind.HeadquartersEntrance, slotInput);
        slotInput.Clear();
        if (hqSlots.Slots.Count != 2 || hqSlots.AvailableSlots.Count != 1
            || hqSlots.AvailableSlots[0].Id != "hq-east-01"
            || hqSlots.Slots[1].OutwardDirection != CorridorEdgeDirection.East)
            throw new InvalidOperationException("FAIL: endpoint slot sets must preserve explicit owner, role, position, direction, and caller-declared availability.");

        var resourceSlots = new CorridorEndpointSlotSet("iron-vein-07",
            CorridorEndpointKind.ResourceEdge,
        [
            new CorridorEndpointSlot("vein-north-01", "iron-vein-07", CorridorEndpointKind.ResourceEdge,
                new CorridorWaypoint(20, 8, 0), CorridorEdgeDirection.North, true),
            new CorridorEndpointSlot("vein-west-01", "iron-vein-07", CorridorEndpointKind.ResourceEdge,
                new CorridorWaypoint(18, 6, 0), CorridorEdgeDirection.West, true)
        ]);
        if (resourceSlots.OwnerId != "iron-vein-07" || resourceSlots.AvailableSlots.Count != 2)
            throw new InvalidOperationException("FAIL: resource edge slots must retain their exact resource owner and explicit approach edges.");

        AssertThrows<ArgumentException>(() => new CorridorEndpointSlotSet("headquarters",
            CorridorEndpointKind.HeadquartersEntrance,
        [
            new CorridorEndpointSlot("duplicate", "headquarters", CorridorEndpointKind.HeadquartersEntrance,
                new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.North, true),
            new CorridorEndpointSlot("duplicate", "headquarters", CorridorEndpointKind.HeadquartersEntrance,
                new CorridorWaypoint(1, 0, 0), CorridorEdgeDirection.South, true)
        ]), "slot IDs must be unique within an owner slot set");
        AssertThrows<ArgumentException>(() => new CorridorEndpointSlotSet("headquarters",
            CorridorEndpointKind.HeadquartersEntrance,
        [
            new CorridorEndpointSlot("foreign", "another-owner", CorridorEndpointKind.HeadquartersEntrance,
                new CorridorWaypoint(0, 0, 0), CorridorEdgeDirection.North, true)
        ]), "slot sets cannot silently mix endpoint owners");
        AssertThrows<ArgumentOutOfRangeException>(() => new CorridorEndpointSlot("bad-direction",
            "headquarters", CorridorEndpointKind.HeadquartersEntrance, new CorridorWaypoint(0, 0, 0),
            (CorridorEdgeDirection)99, true), "endpoint direction must be a declared cardinal value");

        var resourceSouthSlot = new CorridorEndpointSlot("vein-south-01", "iron-vein-07",
            CorridorEndpointKind.ResourceEdge, new CorridorWaypoint(8, 6, 0),
            CorridorEdgeDirection.South, true);
        var ghostWaypoints = new List<CorridorWaypoint>
        {
            new(4, 2, 0), new(8, 2, 0), new(8, 6, 0)
        };
        var routeGhost = new CorridorRouteGhost("hq-to-iron-ghost", 1, world,
            hqSlots.AvailableSlots[0], resourceSouthSlot, ghostWaypoints);
        ghostWaypoints[1] = new CorridorWaypoint(999, 999, 999);
        if (routeGhost.Waypoints.Count != 3
            || routeGhost.Waypoints[1] != new CorridorWaypoint(8, 2, 0)
            || routeGhost.StartSlot.Id != "hq-east-01"
            || routeGhost.TargetSlot.Id != "vein-south-01")
            throw new InvalidOperationException("FAIL: route ghosts must preserve an immutable explicit path bound to the selected endpoint slots.");

        AssertThrows<ArgumentException>(() => new CorridorRouteGhost("wrong-start-direction", 1, world,
            hqSlots.AvailableSlots[0], resourceSouthSlot,
            [new CorridorWaypoint(4, 2, 0), new CorridorWaypoint(4, 6, 0), new CorridorWaypoint(8, 6, 0)]),
            "the first route span must obey the headquarters slot's declared outward direction");
        AssertThrows<ArgumentException>(() => new CorridorRouteGhost("diagonal-span", 1, world,
            hqSlots.AvailableSlots[0], resourceSouthSlot,
            [new CorridorWaypoint(4, 2, 0), new CorridorWaypoint(6, 4, 0), new CorridorWaypoint(8, 6, 0)]),
            "diagonal spans must not be accepted as axis-aligned route geometry");
        AssertThrows<ArgumentException>(() => new CorridorRouteGhost("wrong-target-approach", 1, world,
            hqSlots.AvailableSlots[0], resourceSlots.AvailableSlots[0],
            [new CorridorWaypoint(4, 2, 0), new CorridorWaypoint(20, 2, 0), new CorridorWaypoint(20, 8, 0)]),
            "the final span must approach the selected resource slot from its declared outward side");
        AssertThrows<ArgumentException>(() => new CorridorRouteGhost("unavailable-start", 1, world,
            hqSlots.Slots[1], resourceSouthSlot,
            [new CorridorWaypoint(4, 4, 0), new CorridorWaypoint(8, 4, 0), new CorridorWaypoint(8, 6, 0)]),
            "unavailable endpoint slots cannot seed a route ghost");
        AssertThrows<ArgumentException>(() => new CorridorRouteGhost("revisited-waypoint", 1, world,
            hqSlots.AvailableSlots[0], resourceSouthSlot,
            [new CorridorWaypoint(4, 2, 0), new CorridorWaypoint(8, 2, 0),
             new CorridorWaypoint(4, 2, 0), new CorridorWaypoint(8, 6, 0)]),
            "route ghost paths cannot revisit waypoints");

        var northResourceSlot = new CorridorEndpointSlot("vein-south-02", "iron-vein-07",
            CorridorEndpointKind.ResourceEdge, new CorridorWaypoint(12, 6, 0),
            CorridorEdgeDirection.South, true);
        var editableGhost = new CorridorRouteGhost("editable-route", 4, world,
            hqSlots.AvailableSlots[0], northResourceSlot,
            [
                new CorridorWaypoint(4, 2, 0),
                new CorridorWaypoint(8, 2, 0),
                new CorridorWaypoint(8, 4, 0),
                new CorridorWaypoint(12, 4, 0),
                new CorridorWaypoint(12, 6, 0)
            ]);
        if (editableGhost.Segments.Count != 4
            || editableGhost.Segments[1].Id != "editable-route:r4:segment:0002"
            || editableGhost.Segments[1].Ordinal != 2
            || editableGhost.Segments[1].Start != new CorridorWaypoint(8, 2, 0)
            || editableGhost.Segments[1].End != new CorridorWaypoint(8, 4, 0))
            throw new InvalidOperationException("FAIL: route-ghost segments must expose ordered, revision-scoped identities and exact endpoints.");
        var offsetGhost = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, editableGhost.Segments[1].Id, CorridorCoordinateAxis.Z, 3);
        if (offsetGhost.Revision != 5 || editableGhost.Revision != 4
            || offsetGhost.Waypoints.Count != 7
            || offsetGhost.Waypoints[2] != new CorridorWaypoint(8, 2, 3)
            || offsetGhost.Waypoints[3] != new CorridorWaypoint(8, 4, 3)
            || offsetGhost.Waypoints[4] != new CorridorWaypoint(8, 4, 0)
            || offsetGhost.StartSlot.Id != editableGhost.StartSlot.Id
            || offsetGhost.TargetSlot.Id != editableGhost.TargetSlot.Id
            || offsetGhost.World != editableGhost.World)
            throw new InvalidOperationException("FAIL: perpendicular editing must create an immutable three-span dogleg while preserving endpoint and world bindings.");
        var zigZagGhost = CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            offsetGhost, 5, offsetGhost.Segments[2].Id, CorridorCoordinateAxis.X, -2);
        if (offsetGhost.Segments.Count != 6
            || offsetGhost.Segments[1].Id != "editable-route:r5:segment:0002"
            || zigZagGhost.Revision != 6
            || zigZagGhost.Waypoints.Count != 9
            || zigZagGhost.Waypoints[3] != new CorridorWaypoint(6, 2, 3)
            || zigZagGhost.Waypoints[4] != new CorridorWaypoint(6, 4, 3))
            throw new InvalidOperationException("FAIL: successive signed perpendicular edits must preserve deterministic zig-zag waypoints.");

        var ghostIdentity = new CorridorSegmentIdentitySet(editableGhost,
            editableGhost.Segments.Select((segment, index) =>
                new CorridorSegmentIdentity(segment.Id, $"ghost-segment-{index + 1}")));
        var offsetGhostIdentity = new CorridorSegmentIdentitySet(offsetGhost,
        [
            new CorridorSegmentIdentity(offsetGhost.Segments[0].Id, "ghost-segment-1"),
            new CorridorSegmentIdentity(offsetGhost.Segments[1].Id, "ghost-segment-2-entry"),
            new CorridorSegmentIdentity(offsetGhost.Segments[2].Id, "ghost-segment-2-shifted"),
            new CorridorSegmentIdentity(offsetGhost.Segments[3].Id, "ghost-segment-2-exit"),
            new CorridorSegmentIdentity(offsetGhost.Segments[4].Id, "ghost-segment-3"),
            new CorridorSegmentIdentity(offsetGhost.Segments[5].Id, "ghost-segment-4")
        ]);
        var ghostEditLineage = new CorridorSegmentLineage(ghostIdentity, offsetGhostIdentity,
        [
            new CorridorSegmentLineageLink("ghost-segment-1", "ghost-segment-1"),
            new CorridorSegmentLineageLink("ghost-segment-2", "ghost-segment-2-entry"),
            new CorridorSegmentLineageLink("ghost-segment-2", "ghost-segment-2-shifted"),
            new CorridorSegmentLineageLink("ghost-segment-2", "ghost-segment-2-exit"),
            new CorridorSegmentLineageLink("ghost-segment-3", "ghost-segment-3"),
            new CorridorSegmentLineageLink("ghost-segment-4", "ghost-segment-4")
        ]);
        if (ghostIdentity.CorridorId != editableGhost.Id
            || ghostIdentity.CorridorRevision != editableGhost.Revision
            || offsetGhostIdentity.CorridorRevision != offsetGhost.Revision
            || ghostEditLineage.Links.Count != 6
            || ghostEditLineage.Links.Count(link => link.FromLogicalSegmentId == "ghost-segment-2") != 3)
            throw new InvalidOperationException("FAIL: route-ghost edits must support explicit logical segment identity and caller-declared split lineage across immutable revisions.");
        AssertThrows<InvalidOperationException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 3, 2, CorridorCoordinateAxis.Z, 1),
            "stale route-ghost revisions cannot be edited");
        AssertThrows<ArgumentException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, "editable-route:r3:segment:0002", CorridorCoordinateAxis.Z, 1),
            "a segment ID from another revision cannot be selected");
        AssertThrows<ArgumentException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, "unknown-segment", CorridorCoordinateAxis.Z, 1),
            "unknown route segment IDs cannot be selected");
        AssertThrows<ArgumentException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, 2, CorridorCoordinateAxis.Y, 1),
            "the offset axis cannot be parallel to the selected segment");
        AssertThrows<ArgumentOutOfRangeException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, 2, CorridorCoordinateAxis.Z, 0),
            "zero-distance edits are not meaningful");
        AssertThrows<ArgumentException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, 1, CorridorCoordinateAxis.Z, 1),
            "the headquarters departure direction cannot be displaced by a perpendicular edit");
        AssertThrows<ArgumentException>(() => CorridorRouteGhostEditor.ApplyPerpendicularOffset(
            editableGhost, 4, 4, CorridorCoordinateAxis.X, 1),
            "the resource-edge approach direction cannot be displaced by a perpendicular edit");

    }
}
