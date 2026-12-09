using ConstructorBots.Simulation;

internal static class RoadCorridorBuildPlanAssertions
{
    public static void Run()
    {
        var world = new WorldSnapshotReference("world", "region", "snapshot",
            "local-z-up", "game-unit", "datum", 1, 1);
        var corridor = new CorridorAlignment("industrial-road", CorridorMode.Road,
            "mine-port", "warehouse-port", world,
            [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(10, 0, 0), new CorridorWaypoint(20, 0, 1)]);
        var plan = new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "scenario-credit"),
            new RoadSegmentBuildSpecification(corridor.Segments[1].Id, 1,
                RoadTechnology.Asphalt, 2, RoadVerticalPlacement.Overpass, 1, 100m, "scenario-credit")
        ]);
        if (plan.CorridorId != corridor.Id || plan.CorridorRevision != corridor.Revision
            || plan.Segments.Count != 2 || plan.Segments[0].SegmentId != corridor.Segments[0].Id
            || plan.TotalQuotedCost != 110m || plan.CostUnitId != "scenario-credit")
            throw new InvalidOperationException("FAIL: road build plans must preserve ordered, revision-bound per-segment technology, layer, lane, and quote data.");

        Throws<ArgumentException>(() => new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "scenario-credit")
        ]), "every corridor segment must be specified exactly once");

        Throws<ArgumentException>(() => new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "scenario-credit"),
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Asphalt, 2, RoadVerticalPlacement.AtGrade, 0, 20m, "scenario-credit")
        ]), "duplicate segment declarations must be rejected");

        Throws<ArgumentException>(() => new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "scenario-credit"),
            new RoadSegmentBuildSpecification(corridor.Segments[1].Id, 2,
                RoadTechnology.Asphalt, 2, RoadVerticalPlacement.AtGrade, 0, 20m, "scenario-credit")
        ]), "specifications from another corridor revision must be rejected");

        Throws<ArgumentOutOfRangeException>(() => new RoadSegmentBuildSpecification("segment", 1,
            RoadTechnology.Dirt, 1, RoadVerticalPlacement.Overpass, 1, 10m, "scenario-credit"),
            "dirt overpasses are not in the declared ruleset");
        Throws<ArgumentOutOfRangeException>(() => new RoadSegmentBuildSpecification("segment", 1,
            RoadTechnology.Asphalt, 1, RoadVerticalPlacement.Overpass, 2, 10m, "scenario-credit"),
            "asphalt supports one overpass level");
        Throws<ArgumentOutOfRangeException>(() => new RoadSegmentBuildSpecification("segment", 1,
            RoadTechnology.MagLev, 1, RoadVerticalPlacement.Overpass, 3, 10m, "scenario-credit"),
            "maglev supports at most two overpass levels");
        Throws<ArgumentOutOfRangeException>(() => new RoadSegmentBuildSpecification("segment", 1,
            RoadTechnology.Dirt, 1, RoadVerticalPlacement.Underground, 5, 10m, "scenario-credit"),
            "underground depth is capped at four");
        Throws<ArgumentException>(() => new RoadSegmentBuildSpecification("segment", 1,
            RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 1, 10m, "scenario-credit"),
            "at-grade segments must use level zero");

        var mixedUnits = new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, 1,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "credits"),
            new RoadSegmentBuildSpecification(corridor.Segments[1].Id, 1,
                RoadTechnology.Asphalt, 1, RoadVerticalPlacement.AtGrade, 0, 10m, "tokens")
        ]);
        Throws<InvalidOperationException>(() => _ = mixedUnits.CostUnitId,
            "mixed quote units cannot be summed into one monetary total");

        var rail = new CorridorAlignment("rail-line", CorridorMode.Rail,
            "rail-a", "rail-b", world,
            [new CorridorWaypoint(0, 0, 0), new CorridorWaypoint(1, 0, 0)]);
        Throws<ArgumentException>(() => new RoadCorridorBuildPlan(rail,
        [
            new RoadSegmentBuildSpecification(rail.Segments[0].Id, 1,
                RoadTechnology.Asphalt, 1, RoadVerticalPlacement.AtGrade, 0, 1m, "scenario-credit")
        ]), "road technology specifications cannot be applied to rail corridors");
    }

    public static object CreateProjection()
    {
        var world = new WorldSnapshotReference("world:road-plan-fixture", "region:industrial-yard",
            "snapshot:owner-authored-fixture", "game-local-z-up", "gameplay-unit", "local-zero", 1, 1);
        var corridor = new CorridorAlignment("corridor:technology-progression", CorridorMode.Road,
            "mine-port", "warehouse-port", world,
            [
                new CorridorWaypoint(0, 0, 0),
                new CorridorWaypoint(10, 0, 0),
                new CorridorWaypoint(20, 0, 1),
                new CorridorWaypoint(30, 0, -2)
            ]);
        var plan = new RoadCorridorBuildPlan(corridor,
        [
            new RoadSegmentBuildSpecification(corridor.Segments[0].Id, corridor.Revision,
                RoadTechnology.Dirt, 1, RoadVerticalPlacement.AtGrade, 0, 1m, "scenario-credit"),
            new RoadSegmentBuildSpecification(corridor.Segments[1].Id, corridor.Revision,
                RoadTechnology.Asphalt, 2, RoadVerticalPlacement.Overpass, 1, 10m, "scenario-credit"),
            new RoadSegmentBuildSpecification(corridor.Segments[2].Id, corridor.Revision,
                RoadTechnology.MagLev, 2, RoadVerticalPlacement.Underground, 2, 100m, "scenario-credit")
        ]);
        return new
        {
            schema = "constructorbots.road-corridor-build-plan.v1",
            fixture = "owner-authored-road-technology-layer-and-quote-example",
            evidenceKind = "deterministic-simulation-fixture",
            corridorId = plan.CorridorId,
            corridorRevision = plan.CorridorRevision,
            costUnitId = plan.CostUnitId,
            totalQuotedCost = plan.TotalQuotedCost,
            quoteBoundary = "Illustrative per-segment scenario quotes only; no distance-derived cell count, universal price, material availability, or treasury settlement.",
            segments = plan.Segments.Select(item => new
            {
                segmentId = item.SegmentId,
                technology = item.Technology.ToString(),
                laneCount = item.LaneCount,
                placement = item.Placement.ToString(),
                verticalLevel = item.VerticalLevel,
                quotedCost = item.QuotedCost,
                costUnitId = item.CostUnitId
            }),
            constructionState = "DesignIntentOnly",
            physicalFeasibility = "NotEvaluated"
        };
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
