using System.Numerics;
using ConstructorBots.Experience;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

namespace ConstructorBots.VisualizeIntegration;

/// <summary>
/// Projects the live Fabrication Yard simulation snapshot into the shared Renderer frame
/// contract, then uses the existing Renderer → Visualize adapter and Visualize browser exporter.
/// Geometry here is an authored scene-unit layout mapped from Simulation node identities; it is not Physics terrain or a collision mesh.
/// </summary>
public static class FabricationYardSceneComposer
{
    private const ulong CubeGeometryId = 1;
    private const ulong GroundGeometryId = 2;
    private const ulong GroundMaterialId = 11;
    private const ulong DirtMaterialId = 12;
    private const ulong PavementMaterialId = 13;
    private const ulong StructureMaterialId = 14;
    private const ulong SteelMaterialId = 15;
    private const ulong CraneMaterialId = 16;
    private const ulong MineMaterialId = 17;
    private const ulong HaulerMaterialId = 18;
    private const ulong OreMaterialId = 19;

    /// <summary>Exports one immutable simulation-derived worksite frame as Visualize browser-submission v1 JSON.</summary>
    /// <param name="yard">The current authoritative Fabrication Yard simulation projection.</param>
    /// <param name="sceneRevision">Monotonic revision owned by this consumer projection for the current browser session.</param>
    /// <param name="player">The host-neutral player pose used for the initial observer view.</param>
    public static string Export(
        FabricationYardSnapshot yard,
        long sceneRevision,
        PlayerNavigationSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(yard);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sceneRevision);

        var resourceRevision = checked((ulong)sceneRevision);
        var resources = new VisualizerResourceCatalog();
        resources.SetGeometry(new VisualizerResourceId(CubeGeometryId), CreateCube(resourceRevision));
        resources.SetGeometry(new VisualizerResourceId(GroundGeometryId), CreateGround(resourceRevision));

        AddMaterial(resources, GroundMaterialId, resourceRevision, new Vector4(0.16f, 0.22f, 0.19f, 1f));
        AddMaterial(resources, DirtMaterialId, resourceRevision, new Vector4(0.36f, 0.25f, 0.16f, 1f));
        AddMaterial(resources, PavementMaterialId, resourceRevision, new Vector4(0.30f, 0.34f, 0.36f, 1f));
        AddMaterial(resources, StructureMaterialId, resourceRevision, new Vector4(0.43f, 0.49f, 0.51f, 1f));
        AddMaterial(resources, SteelMaterialId, resourceRevision, new Vector4(0.20f, 0.29f, 0.34f, 1f));
        AddMaterial(resources, CraneMaterialId, resourceRevision, new Vector4(0.90f, 0.58f, 0.16f, 1f));
        AddMaterial(resources, MineMaterialId, resourceRevision,
            yard.MineLevel > 0 ? new Vector4(0.26f, 0.66f, 0.43f, 1f) : new Vector4(0.76f, 0.39f, 0.19f, 1f));
        AddMaterial(resources, HaulerMaterialId, resourceRevision, new Vector4(0.18f, 0.67f, 0.75f, 1f));
        AddMaterial(resources, OreMaterialId, resourceRevision, new Vector4(0.67f, 0.35f, 0.20f, 1f));

        var materialForRoad = string.Equals(yard.LaneSurface, "Pavement", StringComparison.Ordinal)
            ? PavementMaterialId
            : DirtMaterialId;
        var materialForCrane = string.Equals(yard.ProjectState, "WorkComplete", StringComparison.Ordinal)
            ? SteelMaterialId
            : CraneMaterialId;

        var entities = new List<RenderSceneEntity>();
        AddEntity(entities, 1, "worksite.ground", GroundGeometryId, GroundMaterialId,
            ScaleTranslate(28f, 1f, 18f, 4f, -0.12f, 0f), 6);
        AddEntity(entities, 2, "worksite.mine-road", CubeGeometryId, materialForRoad,
            ScaleTranslate(10f, 0.12f, 1.55f, 4f, 0.02f, 0f), 36);
        AddEntity(entities, 3, "facility.yard-warehouse", CubeGeometryId, StructureMaterialId,
            ScaleTranslate(2.2f, 1.7f, 2f, 0f, 0.85f, -4f), 36);
        AddEntity(entities, 4, "facility.fabrication-site", CubeGeometryId, StructureMaterialId,
            ScaleTranslate(2.3f, 0.75f, 2f, 8f, 0.38f, -2f), 36);
        AddEntity(entities, 5, "construction.crane-mast", CubeGeometryId, materialForCrane,
            ScaleTranslate(0.34f, 2.8f, 0.34f, 7.5f, 1.4f, -2f), 36);
        AddEntity(entities, 6, "construction.crane-boom", CubeGeometryId, materialForCrane,
            ScaleTranslate(3.2f, 0.22f, 0.24f, 8.85f, 2.7f, -2f), 36);
        AddEntity(entities, 7, "resource.deposit", CubeGeometryId, MineMaterialId,
            ScaleTranslate(2.1f, 1.15f, 1.7f, 4f, 0.58f, 0f), 36);
        AddEntity(entities, 8, "resource.bridgekit-stock", CubeGeometryId, SteelMaterialId,
            ScaleTranslate(0.8f, 0.38f, 0.7f, -1.45f, 0.19f, -2.8f), 36);
        AddEntity(entities, 9, "resource.rawore-stock", CubeGeometryId, OreMaterialId,
            ScaleTranslate(0.8f, 0.3f, 0.7f, -2.45f, 0.15f, -2.8f), 36);

        // Simulation node IDs are mapped to stable presentation anchors (yard 0, deposit 4,
        // construction-site 8). These scene units are intentionally not Simulation grid coordinates.
        foreach (var vehicle in yard.Vehicles)
        {
            var vehicleEntityId = vehicle.Id switch
            {
                "yard-bridgekit-hauler" => 20UL,
                "yard-rawore-hauler" => 21UL,
                "yard-service-hauler" => 22UL,
                "yard-service-hauler-2" => 23UL,
                _ => throw new InvalidOperationException($"No stable Renderer entity identity is assigned to Yard vehicle '{vehicle.Id}'.")
            };
            var x = vehicle.NodeId switch
            {
                "yard" => -0.7f,
                "deposit" => 4f,
                "construction-site" => 8f,
                _ => 0f
            };
            var z = vehicle.NodeId switch
            {
                "yard" => 1.4f,
                "deposit" => 1.4f,
                "construction-site" => 1.4f,
                _ => 2.4f
            };
            var offset = (float)(vehicleEntityId - 20UL) * 0.52f;
            AddEntity(entities, vehicleEntityId, "vehicle." + vehicle.Id, CubeGeometryId, HaulerMaterialId,
                ScaleTranslate(0.95f, 0.48f, 0.58f, x + offset, 0.34f, z), 36);
        }

        if (yard.SecondLaneProjectCreated)
        {
            AddEntity(entities, 30, "worksite.second-mine-road", CubeGeometryId, DirtMaterialId,
                ScaleTranslate(10f, 0.10f, 1.1f, 4f, 0.02f, 3f), 36);
        }

        var renderResources = new List<RenderSceneResource>
        {
            new(new RenderResourceId(CubeGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(GroundGeometryId), RenderSceneResourceKind.Geometry, sceneRevision)
        };
        foreach (var materialId in new[]
        {
            GroundMaterialId, DirtMaterialId, PavementMaterialId, StructureMaterialId,
            SteelMaterialId, CraneMaterialId, MineMaterialId, HaulerMaterialId, OreMaterialId
        })
        {
            renderResources.Add(new RenderSceneResource(
                new RenderResourceId(materialId), RenderSceneResourceKind.Material, sceneRevision));
        }

        // This is the consumer projection's own monotonic revision, not a claimed native Simulation tick.
        var sourceRevisionId = $"fabrication-yard-projection-{sceneRevision:D8}";
        var scene = new RenderSceneSnapshot(
            "constructorbots.fabrication-yard.experience-projection",
            sceneRevision,
            "constructorbots.fabrication-yard.presentation-y-up.v1",
            "worksite-scene-unit",
            entities,
            renderResources,
            sourceRevisionId);

        var observerPosition = new Vector3((float)player.X, 2.2f, (float)player.Z);
        var yaw = (float)(player.YawDegrees * Math.PI / 180d);
        var pitch = (float)(player.PitchDegrees * Math.PI / 180d);
        var forward = new Vector3(
            MathF.Sin(yaw) * MathF.Cos(pitch),
            MathF.Sin(pitch),
            -MathF.Cos(yaw) * MathF.Cos(pitch));
        var view = new RenderView(
            observerPosition,
            Matrix4x4.CreateLookAt(observerPosition, observerPosition + forward, Vector3.UnitY),
            Matrix4x4.CreatePerspectiveFieldOfView(65f * MathF.PI / 180f, 16f / 9f, 0.1f, 100f));

        var rendererFrame = scene.CreateFrame(view, "constructorbots.worksite.visitor", observerRevision: 0);
        var adapted = new RendererFrameAdapter().AdaptWithProvenance(rendererFrame);
        return VisualizerFrameSubmissionExporter.Export(
            adapted.Frame,
            resources,
            new VisualizerFrameProvenance(adapted.SourceId, adapted.SourceRevision, adapted.SourceRevisionId));
    }

    private static void AddMaterial(
        VisualizerResourceCatalog catalog,
        ulong id,
        ulong revision,
        Vector4 color) =>
        catalog.SetMaterial(new VisualizerResourceId(id), new VisualizerMaterial(revision, color, isDoubleSided: true));

    private static void AddEntity(
        ICollection<RenderSceneEntity> entities,
        ulong entityId,
        string role,
        ulong geometryId,
        ulong materialId,
        Matrix4x4 transform,
        int indexCount) =>
        entities.Add(new RenderSceneEntity(
            new RenderEntityId(entityId),
            role,
            transform,
            new RenderResourceId(geometryId),
            new RenderResourceId(materialId),
            indexCount,
            firstIndex: 0,
            baseVertex: 0,
            RendererRepresentation.Interactive));

    private static Matrix4x4 ScaleTranslate(float x, float y, float z, float tx, float ty, float tz) =>
        Matrix4x4.CreateScale(x, y, z) * Matrix4x4.CreateTranslation(tx, ty, tz);

    private static VisualizerGeometry CreateCube(ulong revision)
    {
        var vertices = new[]
        {
            Vertex(-0.5f, -0.5f, -0.5f), Vertex(0.5f, -0.5f, -0.5f),
            Vertex(0.5f, 0.5f, -0.5f), Vertex(-0.5f, 0.5f, -0.5f),
            Vertex(-0.5f, -0.5f, 0.5f), Vertex(0.5f, -0.5f, 0.5f),
            Vertex(0.5f, 0.5f, 0.5f), Vertex(-0.5f, 0.5f, 0.5f)
        };
        uint[] indices =
        [
            0, 2, 1, 0, 3, 2,
            4, 5, 6, 4, 6, 7,
            0, 1, 5, 0, 5, 4,
            3, 7, 6, 3, 6, 2,
            0, 4, 7, 0, 7, 3,
            1, 2, 6, 1, 6, 5
        ];
        return new VisualizerGeometry(revision, vertices, indices);
    }

    private static VisualizerGeometry CreateGround(ulong revision)
    {
        var vertices = new[]
        {
            Vertex(-0.5f, 0f, -0.5f), Vertex(0.5f, 0f, -0.5f),
            Vertex(0.5f, 0f, 0.5f), Vertex(-0.5f, 0f, 0.5f)
        };
        uint[] indices = [0, 2, 1, 0, 3, 2];
        return new VisualizerGeometry(revision, vertices, indices);
    }

    private static VisualizerVertex Vertex(float x, float y, float z) =>
        new(new Vector3(x, y, z), Vector3.UnitY, Vector2.Zero, Vector4.One);
}
