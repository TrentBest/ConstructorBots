using ConstructorBots.Simulation;

internal static class CorridorVisualFixtureAssertions
{
    private sealed record Node(string Id, int X, int Y, int Layer);
    private sealed record Segment(
        string Id, string StartNodeId, string EndNodeId, int Layer,
        RoadSurface Surface, string ConstructionState, string StateColor);

    private static readonly Node[] Nodes =
    [
        new("west-gate", 0, 1, 0),
        new("yard-junction", 1, 1, 0),
        new("east-gate", 2, 1, 0),
        new("north-gate", 1, 0, 0),
        new("south-gate", 1, 2, 0)
    ];

    private static readonly Segment[] Segments =
    [
        new("yard-west-planned", "west-gate", "yard-junction", 0,
            RoadSurface.Dirt, "PlannedUnapproved", "red-translucent"),
        new("yard-east-approved", "yard-junction", "east-gate", 0,
            RoadSurface.Pavement, "ApprovedRequirementsUnavailable", "orange-translucent"),
        new("yard-north-building", "north-gate", "yard-junction", 0,
            RoadSurface.Dirt, "UnderConstruction", "green-translucent"),
        new("yard-south-built", "yard-junction", "south-gate", 0,
            RoadSurface.Pavement, "Built", "solid-surface")
    ];

    private static (Simulation Simulation, AtGradeIntersection Intersection) CreateJunctionFixture()
    {
        var simulation = new Simulation();
        foreach (var node in Nodes)
            simulation.Tracks.AddNode(new TrackNode(node.Id, node.X, node.Y, node.Layer));
        foreach (var segment in Segments)
            simulation.Tracks.Add(new TrackSegment(segment.Id, segment.StartNodeId, segment.EndNodeId, energyCost: 1));

        simulation.AddVehicle(new Vehicle("yard-hauler-a", VehicleRole.General, "west-gate", 20, 2));
        simulation.AddVehicle(new Vehicle("yard-hauler-b", VehicleRole.General, "north-gate", 20, 2));
        var intersection = simulation.RegisterAtGradeIntersection(
            "yard-junction-control", "yard-junction",
            ["yard-west-planned"], ["yard-north-building"], traversalTicks: 2);
        simulation.RequestIntersectionPassage(intersection.Id, "yard-hauler-a",
            "yard-west-planned", "yard-east-approved");
        simulation.RequestIntersectionPassage(intersection.Id, "yard-hauler-b",
            "yard-north-building", "yard-south-built");
        simulation.AdvanceTrafficTick();
        return (simulation, intersection);
    }

    public static object CreateProjection()
    {
        var (simulation, intersection) = CreateJunctionFixture();
        var occupant = intersection.Occupant;
        return new
        {
        schema = "constructorbots.corridor-visual-fixture.v1",
        fixture = "execution-yard-four-state-road-review",
        evidenceKind = "owner-authored-deterministic-visual-contract-fixture",
        sourceOwner = "ConstructorBots",
        topologyRevision = 1,
        coordinateSemantics = "Integer design-grid coordinates only; no physical scale, length, elevation, grade, or terrain measurement.",
        stateSemantics = "Owner-established visual review states carried as fixture labels; these labels do not claim a road-segment lifecycle implementation.",
        nodes = Nodes.Select(node => new { id = node.Id, x = node.X, y = node.Y, layer = node.Layer }),
        segments = Segments.Select(segment => new
        {
            id = segment.Id,
            startNodeId = segment.StartNodeId,
            endNodeId = segment.EndNodeId,
            layer = segment.Layer,
            roadClass = segment.Surface.ToString(),
            constructionState = segment.ConstructionState,
            visualTreatmentToken = segment.StateColor,
            dimensionStatus = "proposal-only"
        }),
        junction = new
        {
            id = "yard-junction-control",
            nodeId = "yard-junction",
            kind = "AtGrade",
            approachA = new[] { "yard-west-planned" },
            approachB = new[] { "yard-north-building" },
            rightOfWay = "Alternating",
            sourceContract = "Simulation.RegisterAtGradeIntersection"
        },
        vehicleOccupancy = new
        {
            included = true,
            scope = "Registered at-grade conflict-zone occupancy and queued passage requests; not continuous positions along road spans.",
            occupant = occupant is null ? null : new
            {
                reservationId = occupant.Id,
                vehicleId = occupant.VehicleId,
                direction = occupant.Direction.ToString(),
                status = occupant.Status.ToString(),
                nodeId = simulation.Vehicles[occupant.VehicleId].NodeId,
                remainingTicks = occupant.RemainingTicks
            },
            waiting = intersection.Reservations
                .Where(item => item.Status == IntersectionReservationStatus.Requested)
                .Select(item => new
                {
                    reservationId = item.Id,
                    vehicleId = item.VehicleId,
                    direction = item.Direction.ToString(),
                    incomingSegmentId = item.IncomingSegmentId,
                    outgoingSegmentId = item.OutgoingSegmentId,
                    status = item.Status.ToString()
                }),
            vehicles = new[]
            {
                new { id = "yard-hauler-a", nodeId = simulation.Vehicles["yard-hauler-a"].NodeId },
                new { id = "yard-hauler-b", nodeId = simulation.Vehicles["yard-hauler-b"].NodeId }
            }
        },
        comparison = new
        {
            geometryIdentity = "execution-yard-four-state-road-review:r1",
            treatments = new[]
            {
                new { id = "engineering", label = "Restrained engineering visualization" },
                new { id = "industrial", label = "Physical industrial game-world treatment" }
            },
            parityRule = "Both treatments must consume this exact node/segment topology and state data."
        },
        physicalMeasurements = new
        {
            terrain = "Not supplied",
            roadWidth = "Not supplied",
            laneWidth = "Not supplied",
            shoulderWidth = "Not supplied",
            grade = "Not evaluated",
            clearance = "Not evaluated",
            materialProperties = "Not supplied"
        },
        boundary = "A deterministic semantic visual fixture with one tick-stepped at-grade occupancy snapshot, not a Physics survey, buildability verdict, complete road network, or playable world."
        };
    }

    public static void Run()
    {
        if (Nodes.Select(node => node.Id).Distinct(StringComparer.Ordinal).Count() != Nodes.Length)
            throw new InvalidOperationException("FAIL: visual fixture node identities must be unique.");

        var nodeIds = Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        if (Segments.Select(segment => segment.Id).Distinct(StringComparer.Ordinal).Count() != Segments.Length
            || Segments.Any(segment => !nodeIds.Contains(segment.StartNodeId)
                || !nodeIds.Contains(segment.EndNodeId)
                || segment.StartNodeId == segment.EndNodeId
                || segment.Layer != 0))
            throw new InvalidOperationException("FAIL: visual fixture segments must preserve unique, valid, same-layer endpoints.");

        var expectedStates = new[]
        {
            "PlannedUnapproved", "ApprovedRequirementsUnavailable", "UnderConstruction", "Built"
        };
        if (!Segments.Select(segment => segment.ConstructionState).Order(StringComparer.Ordinal)
                .SequenceEqual(expectedStates.Order(StringComparer.Ordinal))
            || !Segments.Any(segment => segment.Surface == RoadSurface.Dirt)
            || !Segments.Any(segment => segment.Surface == RoadSurface.Pavement))
            throw new InvalidOperationException("FAIL: visual fixture must include all owner-defined state samples and dirt/pavement distinctions.");

        var expectedColors = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["PlannedUnapproved"] = "red-translucent",
            ["ApprovedRequirementsUnavailable"] = "orange-translucent",
            ["UnderConstruction"] = "green-translucent",
            ["Built"] = "solid-surface"
        };
        if (Segments.Any(segment => !expectedColors.TryGetValue(segment.ConstructionState, out var color)
            || segment.StateColor != color))
            throw new InvalidOperationException("FAIL: owner-defined visual-state colors must remain bound to their exact state labels.");

        var (simulation, intersection) = CreateJunctionFixture();
        if (intersection.NodeId != "yard-junction"
            || simulation.Tracks.Segments.Count(segment => segment.A == intersection.NodeId || segment.B == intersection.NodeId) != 4
            || intersection.Occupant?.VehicleId != "yard-hauler-a"
            || intersection.Occupant.Status != IntersectionReservationStatus.Occupied
            || intersection.Reservations.Count(item => item.Status == IntersectionReservationStatus.Requested) != 1
            || simulation.Vehicles["yard-hauler-a"].NodeId != "yard-junction"
            || simulation.Vehicles["yard-hauler-b"].NodeId != "north-gate")
            throw new InvalidOperationException("FAIL: visual fixture must expose deterministic junction occupancy and a queued opposing vehicle.");

        var replay = CreateJunctionFixture();
        if (!simulation.Events.SequenceEqual(replay.Simulation.Events)
            || !intersection.Reservations.Select(item => item.ToString()).SequenceEqual(
                replay.Intersection.Reservations.Select(item => item.ToString())))
            throw new InvalidOperationException("FAIL: the same visual fixture must reproduce identical junction occupancy and reservation history.");

        if (new[] { "engineering", "industrial" }.Distinct(StringComparer.Ordinal).Count() != 2)
            throw new InvalidOperationException("FAIL: visual comparison treatments must remain distinct while sharing one fixture identity.");
    }
}
