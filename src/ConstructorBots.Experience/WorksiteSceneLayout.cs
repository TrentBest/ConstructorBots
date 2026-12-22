using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace ConstructorBots.Experience;

/// <summary>Geometry primitive used by the authored first-person worksite presentation.</summary>
public enum WorksiteSceneGeometryKind
{
    GroundPlane,
    Box
}

/// <summary>Semantic material role resolved by the Renderer/Visualize consumer.</summary>
public enum WorksiteSceneMaterialRole
{
    Ground,
    Road,
    Structure,
    Crane,
    Mine,
    Steel,
    Ore,
    Station
}

/// <summary>
/// One authored worksite object. Its center and size are expressed in metres in the
/// worksite presentation coordinate frame; BlocksMovement selects its static AABB proxy.
/// </summary>
public sealed record WorksiteSceneObject(
    ulong EntityId,
    string Id,
    string SemanticRole,
    WorksiteSceneGeometryKind GeometryKind,
    WorksiteSceneMaterialRole MaterialRole,
    double CenterX,
    double CenterY,
    double CenterZ,
    double SizeX,
    double SizeY,
    double SizeZ,
    bool BlocksMovement);

/// <summary>A host-neutral interaction anchor in the worksite presentation frame.</summary>
public sealed record WorksiteStation(string Id, string Name, double X, double Z);

/// <summary>
/// Single source of truth for the authored first-person worksite layout, its station
/// anchors, and the bounded static-AABB world supplied to the Physics-owned adapter.
/// </summary>
/// <remarks>
/// One scene unit is explicitly one metre. The layout is authored presentation geometry,
/// not surveyed terrain. The Physics snapshot is a static AABB approximation derived from
/// the same object definitions; it does not provide mesh collision, dynamic-body collision,
/// vertical dynamics, or a persistent grounded state.
/// </remarks>
public static class WorksiteSceneLayout
{
    public const string WorldSnapshotId = "constructorbots.fabrication-yard.static-world";
    public const long WorldRevision = 5;
    public const string CoordinateFrameId = "constructorbots.fabrication-yard.presentation-y-up.v1";
    public const string LengthUnitId = "metre";

    private static readonly WorksiteSceneObject[] SceneObjects =
    [
        new(1, "ground", "worksite.ground", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Ground,
            20d, 0d, 0d, 260d, 1d, 160d, false),
        new(2, "mine-road", "worksite.mine-road", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Road,
            24d, 0.005d, 8d, 150d, 1d, 4.5d, false),
        new(3, "yard-warehouse", "worksite.yard-warehouse", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            0d, 0.85d, -4d, 2.2d, 1.7d, 2d, true),
        new(4, "fabrication-site", "worksite.fabrication-site", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            8d, 0.375d, -2d, 2.3d, 0.75d, 2d, true),
        new(5, "crane-mast", "worksite.crane-mast", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Crane,
            7.5d, 1.4d, -2d, 0.34d, 2.8d, 0.34d, true),
        new(6, "crane-boom", "worksite.crane-boom", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Crane,
            8.85d, 2.7d, -2d, 3.2d, 0.22d, 0.24d, true),
        new(7, "resource-deposit", "worksite.resource-deposit", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Mine,
            4d, 0.575d, 0d, 2.1d, 1.15d, 1.7d, true),
        new(8, "bridgekit-stock", "worksite.bridgekit-stock", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            -1.45d, 0.19d, -2.8d, 0.8d, 0.38d, 0.7d, true),
        new(9, "rawore-stock", "worksite.rawore-stock", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Ore,
            -2.45d, 0.15d, -2.8d, 0.8d, 0.3d, 0.7d, true),
        new(10, "yard-station-terminal", "worksite.station.yard", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Station,
            0d, 0.55d, -2d, 0.3d, 1.1d, 0.3d, false),
        new(11, "deposit-station-terminal", "worksite.station.deposit", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Station,
            5.8d, 0.55d, 0d, 0.3d, 1.1d, 0.3d, false),
        new(12, "construction-station-terminal", "worksite.station.construction", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Station,
            11d, 0.55d, -0.5d, 0.3d, 1.1d, 0.3d, false),
        new(13, "bot-workcell", "worksite.bot-workcell", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Station,
            10.45d, 0.35d, -1.8d, 0.8d, 0.7d, 0.6d, true),

        // The expanded campus is still an authored fixture, but now has distinct work fronts
        // separated by walkable travel distances rather than a single compact diorama.
        new(100, "campus-north-access-road", "worksite.campus.access.north", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Road,
            45d, 0.006d, -22d, 82d, 1d, 4.5d, false),
        new(101, "industrial-frame-foundation", "worksite.project.industrial.foundation", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            54d, 0.35d, -34d, 24d, 0.7d, 18d, true),
        new(102, "industrial-frame-west-column", "worksite.project.industrial.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            44d, 6d, -40d, 0.7d, 12d, 0.7d, true),
        new(103, "industrial-frame-east-column", "worksite.project.industrial.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            64d, 6d, -40d, 0.7d, 12d, 0.7d, true),
        new(104, "industrial-frame-north-column", "worksite.project.industrial.column.north", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            44d, 6d, -28d, 0.7d, 12d, 0.7d, true),
        new(105, "industrial-frame-south-column", "worksite.project.industrial.column.south", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            64d, 6d, -28d, 0.7d, 12d, 0.7d, true),
        new(106, "industrial-frame-roof-beam", "worksite.project.industrial.roof-beam", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            54d, 12d, -34d, 21d, 0.8d, 0.8d, true),
        new(107, "campus-tower-crane-mast", "worksite.campus.crane.mast", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Crane,
            38d, 15d, -30d, 1.1d, 30d, 1.1d, true),
        new(108, "campus-tower-crane-boom", "worksite.campus.crane.boom", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Crane,
            50d, 30d, -30d, 25d, 0.7d, 0.8d, true),
        new(109, "campus-east-haul-road", "worksite.campus.haul-road.east", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Road,
            82d, 0.007d, 12d, 82d, 1d, 5d, false),
        new(110, "earthworks-stockpile", "worksite.project.earthworks.stockpile", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Mine,
            92d, 2d, 25d, 18d, 4d, 12d, true),
        new(111, "earthworks-cut-edge", "worksite.project.earthworks.cut-edge", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Mine,
            82d, 1.5d, 34d, 30d, 3d, 1.5d, true),
        new(112, "tunnel-portal-left-wall", "worksite.project.tunnel.portal.left", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            -48d, 3d, -24d, 1.2d, 6d, 3d, true),
        new(113, "tunnel-portal-right-wall", "worksite.project.tunnel.portal.right", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            -36d, 3d, -24d, 1.2d, 6d, 3d, true),
        new(114, "tunnel-portal-lintel", "worksite.project.tunnel.portal.lintel", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            -42d, 6d, -24d, 13d, 0.8d, 3d, true),
        new(115, "campus-south-service-road", "worksite.campus.service-road.south", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Road,
            24d, 0.008d, 42d, 120d, 1d, 4d, false),
        // The assembly hall is an open, traversable fixture: discrete Physics posts and
        // render-only gable trusses replace the former monolithic blocking AABB.
        new(121, "assembly-hall-frame-1-west-column", "worksite.campus.assembly-hall.frame.1.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            100d, 3.25d, -50.5d, 0.55d, 6.5d, 0.55d, true),
        new(122, "assembly-hall-frame-1-east-column", "worksite.campus.assembly-hall.frame.1.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            100d, 3.25d, -33.5d, 0.55d, 6.5d, 0.55d, true),
        new(123, "assembly-hall-frame-2-west-column", "worksite.campus.assembly-hall.frame.2.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            106d, 3.25d, -50.5d, 0.55d, 6.5d, 0.55d, true),
        new(124, "assembly-hall-frame-2-east-column", "worksite.campus.assembly-hall.frame.2.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            106d, 3.25d, -33.5d, 0.55d, 6.5d, 0.55d, true),
        new(125, "assembly-hall-frame-3-west-column", "worksite.campus.assembly-hall.frame.3.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 3.25d, -50.5d, 0.55d, 6.5d, 0.55d, true),
        new(126, "assembly-hall-frame-3-east-column", "worksite.campus.assembly-hall.frame.3.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 3.25d, -33.5d, 0.55d, 6.5d, 0.55d, true),
        new(127, "assembly-hall-frame-4-west-column", "worksite.campus.assembly-hall.frame.4.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            118d, 3.25d, -50.5d, 0.55d, 6.5d, 0.55d, true),
        new(128, "assembly-hall-frame-4-east-column", "worksite.campus.assembly-hall.frame.4.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            118d, 3.25d, -33.5d, 0.55d, 6.5d, 0.55d, true),
        new(129, "assembly-hall-frame-5-west-column", "worksite.campus.assembly-hall.frame.5.column.west", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            124d, 3.25d, -50.5d, 0.55d, 6.5d, 0.55d, true),
        new(130, "assembly-hall-frame-5-east-column", "worksite.campus.assembly-hall.frame.5.column.east", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            124d, 3.25d, -33.5d, 0.55d, 6.5d, 0.55d, true),
        new(131, "assembly-hall-frame-1-roof-truss", "worksite.campus.assembly-hall.frame.1.roof-truss", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            100d, 6.5d, -42d, 0.35d, 1.7d, 18d, false),
        new(132, "assembly-hall-frame-2-roof-truss", "worksite.campus.assembly-hall.frame.2.roof-truss", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            106d, 6.5d, -42d, 0.35d, 1.7d, 18d, false),
        new(133, "assembly-hall-frame-3-roof-truss", "worksite.campus.assembly-hall.frame.3.roof-truss", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 6.5d, -42d, 0.35d, 1.7d, 18d, false),
        new(134, "assembly-hall-frame-4-roof-truss", "worksite.campus.assembly-hall.frame.4.roof-truss", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            118d, 6.5d, -42d, 0.35d, 1.7d, 18d, false),
        new(135, "assembly-hall-frame-5-roof-truss", "worksite.campus.assembly-hall.frame.5.roof-truss", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            124d, 6.5d, -42d, 0.35d, 1.7d, 18d, false),
        new(136, "assembly-hall-purlin-west-eave", "worksite.campus.assembly-hall.purlin.west-eave", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 6.5d, -50.5d, 24d, 0.24d, 0.24d, false),
        new(137, "assembly-hall-purlin-west-slope", "worksite.campus.assembly-hall.purlin.west-slope", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 7.35d, -46.25d, 24d, 0.24d, 0.24d, false),
        new(138, "assembly-hall-purlin-ridge", "worksite.campus.assembly-hall.purlin.ridge", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 8.2d, -42d, 24d, 0.24d, 0.24d, false),
        new(139, "assembly-hall-purlin-east-slope", "worksite.campus.assembly-hall.purlin.east-slope", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 7.35d, -37.75d, 24d, 0.24d, 0.24d, false),
        new(140, "assembly-hall-purlin-east-eave", "worksite.campus.assembly-hall.purlin.east-eave", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            112d, 6.5d, -33.5d, 24d, 0.24d, 0.24d, false),

        // The portal opens toward negative Z. The interior is a real walk-through
        // corridor: sidewalls are Physics blockers, while the roof is render-only.
        new(117, "tunnel-interior-west-wall", "worksite.project.tunnel.interior.west-wall", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            -48d, 3d, -44d, 1.2d, 6d, 40d, true),
        new(118, "tunnel-interior-east-wall", "worksite.project.tunnel.interior.east-wall", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            -36d, 3d, -44d, 1.2d, 6d, 40d, true),
        new(119, "tunnel-interior-roof", "worksite.project.tunnel.interior.roof", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Steel,
            -42d, 6.2d, -44d, 13d, 0.8d, 40d, false),
        new(120, "tunnel-interior-end-wall", "worksite.project.tunnel.interior.end-wall", WorksiteSceneGeometryKind.Box, WorksiteSceneMaterialRole.Structure,
            -42d, 3d, -64d, 13d, 6d, 1.2d, true)
    ];

    private static readonly WorksiteStation[] StationAnchors =
    [
        new("yard", "Yard dispatch", 0d, -2d),
        new("deposit", "Resource deposit", 5.8d, 0d),
        new("construction-site", "Crane / mine / bot workcell", 11d, -0.5d)
    ];

    public static IReadOnlyList<WorksiteSceneObject> Objects { get; } = Array.AsReadOnly(SceneObjects);
    public static IReadOnlyList<WorksiteStation> Stations { get; } = Array.AsReadOnly(StationAnchors);

    /// <summary>
    /// Creates a host-ticked, revisioned static AABB snapshot from the same authored
    /// objects used to compose the Renderer scene.
    /// </summary>
    public static FirstPersonPhysicsWorldSnapshot CreatePhysicsWorldSnapshot(long logicalTick)
    {
        var obstacles = new List<StaticAabbObstacle>
        {
            new(
                "worksite.floor",
                new AxisAlignedBounds(-110d, -1d, -80d, 150d, 0d, 80d))
        };

        foreach (var item in SceneObjects.Where(item => item.BlocksMovement))
        {
            obstacles.Add(new StaticAabbObstacle(
                item.Id,
                new AxisAlignedBounds(
                    item.CenterX - item.SizeX / 2d,
                    item.CenterY - item.SizeY / 2d,
                    item.CenterZ - item.SizeZ / 2d,
                    item.CenterX + item.SizeX / 2d,
                    item.CenterY + item.SizeY / 2d,
                    item.CenterZ + item.SizeZ / 2d)));
        }

        return new FirstPersonPhysicsWorldSnapshot(
            WorldSnapshotId,
            WorldRevision,
            CoordinateFrameId,
            LengthUnitId,
            logicalTick,
            obstacles);
    }
}
