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
    public const long WorldRevision = 2;
    public const string CoordinateFrameId = "constructorbots.fabrication-yard.presentation-y-up.v1";
    public const string LengthUnitId = "metre";

    private static readonly WorksiteSceneObject[] SceneObjects =
    [
        new(1, "ground", "worksite.ground", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Ground,
            4d, 0d, 0d, 28d, 1d, 18d, false),
        new(2, "mine-road", "worksite.mine-road", WorksiteSceneGeometryKind.GroundPlane, WorksiteSceneMaterialRole.Road,
            4d, 0.005d, 0d, 10d, 1d, 1.55d, false),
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
            10.45d, 0.35d, -1.8d, 0.8d, 0.7d, 0.6d, true)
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
                new AxisAlignedBounds(-10d, -1d, -9d, 18d, 0d, 9d))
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
