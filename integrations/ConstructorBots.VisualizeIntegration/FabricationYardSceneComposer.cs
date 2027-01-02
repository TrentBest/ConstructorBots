using System.Numerics;
using ConstructorBots.Experience;
using ConstructorBots.Simulation;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

namespace ConstructorBots.VisualizeIntegration;

/// <summary>A reusable Worksite render scene and the backend-neutral resources it references.</summary>
public sealed record FabricationYardVisualScene(
    RenderSceneSnapshot SceneSnapshot,
    IVisualizerResourceProvider Resources);

/// <summary>
/// Projects the live Fabrication Yard simulation snapshot into the shared Renderer frame
/// contract, then uses the existing Renderer → Visualize adapter and Visualize browser exporter.
/// Geometry is an authored metre-scale layout. The Physics consumer derives bounded static AABB
/// proxies from the same layout; neither is surveyed terrain or a general mesh-collision world.
/// </summary>
public static class FabricationYardSceneComposer
{
    private const ulong CubeGeometryId = 1;
    private const ulong GroundGeometryId = 2;
    private const ulong CraneMastGeometryId = 3;
    private const ulong CraneBoomGeometryId = 4;
    private const ulong IndustrialColumnGeometryId = 5;
    private const ulong IndustrialRoofTrussGeometryId = 6;
    private const ulong AssemblyHallGableTrussGeometryId = 7;
    private const ulong AssemblyHallPurlinGeometryId = 8;
    private const ulong GroundMaterialId = 11;
    private const ulong DirtMaterialId = 12;
    private const ulong PavementMaterialId = 13;
    private const ulong StructureMaterialId = 14;
    private const ulong SteelMaterialId = 15;
    private const ulong CraneMaterialId = 16;
    private const ulong MineMaterialId = 17;
    private const ulong HaulerMaterialId = 18;
    private const ulong OreMaterialId = 19;
    private const ulong StationMaterialId = 20;
    private const ulong BotIdleMaterialId = 21;
    private const ulong BotWorkingMaterialId = 22;
    private const ulong BotCompleteMaterialId = 23;
    private const ulong BotFailedMaterialId = 24;
    private const ulong BotAccentMaterialId = 25;
    private const ulong BotVisorMaterialId = 26;
    private const ulong RouteMaterialId = 27;
    private const ulong SelectedRouteMaterialId = 28;
    private const ulong RouteEndpointMaterialId = 29;

    /// <summary>Exports the simulation-derived Worksite through the existing browser submission contract.</summary>
    /// <param name="yard">The current authoritative Fabrication Yard simulation projection.</param>
    /// <param name="sceneRevision">Monotonic revision owned by this consumer projection for the current session.</param>
    /// <param name="player">The host-neutral player pose used for the initial observer view.</param>
    public static string Export(
        FabricationYardSnapshot yard,
        long sceneRevision,
        PlayerNavigationSnapshot player,
        CorridorRouteGhost? routeGhost = null,
        string? selectedRouteSegmentId = null,
        ConstruxAssemblyDesign? construxDesign = null)
    {
        ArgumentNullException.ThrowIfNull(player);
        var visualScene = CreateRenderScene(yard, sceneRevision, routeGhost, selectedRouteSegmentId, construxDesign);
        var observerPosition = new Vector3((float)player.X, 1.65f, (float)player.Z);
        var yaw = (float)(player.YawDegrees * Math.PI / 180d);
        var pitch = (float)(player.PitchDegrees * Math.PI / 180d);
        var forward = new Vector3(
            MathF.Sin(yaw) * MathF.Cos(pitch),
            MathF.Sin(pitch),
            -MathF.Cos(yaw) * MathF.Cos(pitch));
        var view = new RenderView(
            observerPosition,
            Matrix4x4.CreateLookAt(observerPosition, observerPosition + forward, Vector3.UnitY),
            Matrix4x4.CreatePerspectiveFieldOfView(65f * MathF.PI / 180f, 16f / 9f, 0.1f, 400f));

        var rendererFrame = visualScene.SceneSnapshot.CreateFrame(view, "constructorbots.worksite.visitor", observerRevision: 1);
        var adapted = new RendererFrameAdapter().AdaptWithProvenance(rendererFrame);
        return VisualizerFrameSubmissionExporter.Export(
            adapted.Frame,
            visualScene.Resources,
            new VisualizerFrameProvenance(adapted.SourceId, adapted.SourceRevision, adapted.SourceRevisionId));
    }

    /// <summary>
    /// Creates the reusable simulation-derived RenderSceneSnapshot and its backend-neutral
    /// resource provider. A host may adapt the same scene snapshot to multiple observer views
    /// (for example, the left and right OpenXR eyes) without rebuilding or duplicating resources.
    /// </summary>
    /// <param name="yard">The authoritative Simulation projection used to author this scene revision.</param>
    /// <param name="sceneRevision">Monotonic revision for the consumer-owned scene projection.</param>
    /// <param name="routeGhost">Optional design-only route visualization.</param>
    /// <param name="selectedRouteSegmentId">Optional route segment selected for emphasis.</param>
    /// <param name="construxDesign">Optional authored assembly overlay.</param>
    public static FabricationYardVisualScene CreateRenderScene(
        FabricationYardSnapshot yard,
        long sceneRevision,
        CorridorRouteGhost? routeGhost = null,
        string? selectedRouteSegmentId = null,
        ConstruxAssemblyDesign? construxDesign = null)
    {
        ArgumentNullException.ThrowIfNull(yard);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sceneRevision);

        var resourceRevision = checked((ulong)sceneRevision);
        var resources = new VisualizerResourceCatalog();
        resources.SetGeometry(new VisualizerResourceId(CubeGeometryId), CreateCube(resourceRevision));
        resources.SetGeometry(new VisualizerResourceId(GroundGeometryId), CreateGround(resourceRevision));
        var craneMast = WorksiteTrussGeometry.CreateTowerCraneMast(resourceRevision);
        var craneBoom = WorksiteTrussGeometry.CreateTowerCraneBoom(resourceRevision);
        resources.SetGeometry(new VisualizerResourceId(CraneMastGeometryId), craneMast.Geometry);
        resources.SetGeometry(new VisualizerResourceId(CraneBoomGeometryId), craneBoom.Geometry);
        var industrialColumn = WorksiteTrussGeometry.CreateIndustrialFrameColumn(resourceRevision);
        var industrialRoofTruss = WorksiteTrussGeometry.CreateIndustrialRoofTruss(resourceRevision);
        resources.SetGeometry(new VisualizerResourceId(IndustrialColumnGeometryId), industrialColumn.Geometry);
        resources.SetGeometry(new VisualizerResourceId(IndustrialRoofTrussGeometryId), industrialRoofTruss.Geometry);
        var assemblyHallGableTruss = WorksiteTrussGeometry.CreateAssemblyHallGableTruss(resourceRevision);
        resources.SetGeometry(new VisualizerResourceId(AssemblyHallGableTrussGeometryId), assemblyHallGableTruss.Geometry);
        var assemblyHallPurlin = WorksiteTrussGeometry.CreateAssemblyHallPurlin(resourceRevision);
        resources.SetGeometry(new VisualizerResourceId(AssemblyHallPurlinGeometryId), assemblyHallPurlin.Geometry);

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
        AddMaterial(resources, StationMaterialId, resourceRevision, new Vector4(0.10f, 0.72f, 0.66f, 1f));
        AddMaterial(resources, BotIdleMaterialId, resourceRevision, new Vector4(0.20f, 0.48f, 0.82f, 1f));
        AddMaterial(resources, BotWorkingMaterialId, resourceRevision, new Vector4(0.96f, 0.52f, 0.12f, 1f));
        AddMaterial(resources, BotCompleteMaterialId, resourceRevision, new Vector4(0.18f, 0.72f, 0.38f, 1f));
        AddMaterial(resources, BotFailedMaterialId, resourceRevision, new Vector4(0.82f, 0.20f, 0.18f, 1f));
        AddMaterial(resources, BotAccentMaterialId, resourceRevision, new Vector4(0.92f, 0.66f, 0.18f, 1f));
        AddMaterial(resources, BotVisorMaterialId, resourceRevision, new Vector4(0.08f, 0.17f, 0.22f, 1f));
        AddMaterial(resources, RouteMaterialId, resourceRevision, new Vector4(0.10f, 0.78f, 0.68f, 1f));
        AddMaterial(resources, SelectedRouteMaterialId, resourceRevision, new Vector4(1f, 0.66f, 0.18f, 1f));
        AddMaterial(resources, RouteEndpointMaterialId, resourceRevision, new Vector4(0.94f, 0.88f, 0.58f, 1f));

        var materialForRoad = string.Equals(yard.LaneSurface, "Pavement", StringComparison.Ordinal)
            ? PavementMaterialId
            : DirtMaterialId;
        var materialForCrane = string.Equals(yard.ProjectState, "WorkComplete", StringComparison.Ordinal)
            ? SteelMaterialId
            : CraneMaterialId;

        var entities = new List<RenderSceneEntity>();
        foreach (var item in WorksiteSceneLayout.Objects)
        {
            // These two legacy stockpile props were fixed-size scenery. Their replacements
            // below are projected from the live Simulation inventory snapshot.
            if (item.Id is "bridgekit-stock" or "rawore-stock")
                continue;

            // The mast and jib retain their authored scene identities and Physics AABB
            // proxies, but their visual manifestation is an open truss mesh rather than a
            // solid rectangular block.
            var geometryId = item.Id switch
            {
                "campus-tower-crane-mast" => CraneMastGeometryId,
                "campus-tower-crane-boom" => CraneBoomGeometryId,
                "industrial-frame-west-column" or "industrial-frame-east-column"
                    or "industrial-frame-north-column" or "industrial-frame-south-column" => IndustrialColumnGeometryId,
                "industrial-frame-roof-beam" => IndustrialRoofTrussGeometryId,
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-roof-truss", StringComparison.Ordinal) => AssemblyHallGableTrussGeometryId,
                var id when id.StartsWith("assembly-hall-purlin-", StringComparison.Ordinal) => AssemblyHallPurlinGeometryId,
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-column", StringComparison.Ordinal) => IndustrialColumnGeometryId,
                _ => item.GeometryKind == WorksiteSceneGeometryKind.GroundPlane
                    ? GroundGeometryId
                    : CubeGeometryId
            };
            var materialId = item.MaterialRole switch
            {
                WorksiteSceneMaterialRole.Ground => GroundMaterialId,
                WorksiteSceneMaterialRole.Road => materialForRoad,
                WorksiteSceneMaterialRole.Structure => StructureMaterialId,
                WorksiteSceneMaterialRole.Crane => materialForCrane,
                WorksiteSceneMaterialRole.Mine => MineMaterialId,
                WorksiteSceneMaterialRole.Steel => SteelMaterialId,
                WorksiteSceneMaterialRole.Ore => OreMaterialId,
                WorksiteSceneMaterialRole.Station => StationMaterialId,
                _ => throw new ArgumentOutOfRangeException(nameof(item.MaterialRole))
            };
            var transform = item.Id switch
            {
                "campus-tower-crane-mast" => ScaleTranslate(1f, 1f, 1f, 38f, 0f, -30f),
                "campus-tower-crane-boom" => ScaleTranslate(1f, 1f, 1f, 38f, 30f, -30f),
                "industrial-frame-west-column" => ScaleTranslate(1f, 1f, 1f, 44f, 0f, -40f),
                "industrial-frame-east-column" => ScaleTranslate(1f, 1f, 1f, 64f, 0f, -40f),
                "industrial-frame-north-column" => ScaleTranslate(1f, 1f, 1f, 44f, 0f, -28f),
                "industrial-frame-south-column" => ScaleTranslate(1f, 1f, 1f, 64f, 0f, -28f),
                "industrial-frame-roof-beam" => ScaleTranslate(1f, 1f, 1f, 43.5f, 12f, -34f),
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-column", StringComparison.Ordinal) => ScaleTranslate(0.78f, 0.54f, 0.78f, (float)item.CenterX, 0f, (float)item.CenterZ),
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-roof-truss", StringComparison.Ordinal) => Matrix4x4.CreateRotationY(-MathF.PI / 2f) * Matrix4x4.CreateTranslation((float)item.CenterX, (float)item.CenterY, -51f),
                var id when id.StartsWith("assembly-hall-purlin-", StringComparison.Ordinal) => Matrix4x4.CreateTranslation(100f, (float)item.CenterY, (float)item.CenterZ),
                _ => ScaleTranslate(
                    (float)item.SizeX, (float)item.SizeY, (float)item.SizeZ,
                    (float)item.CenterX, (float)item.CenterY, (float)item.CenterZ)
            };
            var indexCount = item.Id switch
            {
                "campus-tower-crane-mast" => craneMast.IndexCount,
                "campus-tower-crane-boom" => craneBoom.IndexCount,
                "industrial-frame-west-column" or "industrial-frame-east-column"
                    or "industrial-frame-north-column" or "industrial-frame-south-column" => industrialColumn.IndexCount,
                "industrial-frame-roof-beam" => industrialRoofTruss.IndexCount,
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-roof-truss", StringComparison.Ordinal) => assemblyHallGableTruss.IndexCount,
                var id when id.StartsWith("assembly-hall-purlin-", StringComparison.Ordinal) => assemblyHallPurlin.IndexCount,
                var id when id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal) && id.EndsWith("-column", StringComparison.Ordinal) => industrialColumn.IndexCount,
                _ => item.GeometryKind == WorksiteSceneGeometryKind.GroundPlane ? 6 : 36
            };
            AddEntity(entities, item.EntityId, item.SemanticRole, geometryId, materialId, transform, indexCount);
        }

        // Inventory is world geometry, not a dashboard-only statistic. Every pile is
        // driven by the authoritative Simulation snapshot and carries its exact quantity
        // in the semantic role; dimensions change as stock is delivered or consumed.
        AddInventoryPile(entities, 60, "yard.bridgekit", yard.BridgeKitAtSite,
            SteelMaterialId, -1.45f, -2.8f);
        AddInventoryPile(entities, 61, "site.rawore", yard.RawOreAtSite,
            OreMaterialId, 8.5f, -2.8f);
        AddInventoryPile(entities, 62, "yard.rawore", yard.YardRawOre,
            OreMaterialId, -1.6f, -4.0f);
        AddInventoryPile(entities, 63, "bot-workcell.rawore", yard.BotWorkcellRawOre,
            OreMaterialId, 10.45f, -3.0f);
        AddInventoryPile(entities, 64, "mine.rawore", yard.MineStock,
            OreMaterialId, 4.0f, 1.8f);
        AddInventoryPile(entities, 65, "deposit.bridgekit", yard.BridgeKitSourceRemaining,
            SteelMaterialId, 2.9f, -0.6f);
        AddInventoryPile(entities, 66, "deposit.rawore", yard.RawOreSourceRemaining,
            OreMaterialId, 3.8f, -0.6f);

        if (routeGhost is not null)
            AddRouteGhostEntities(entities, routeGhost, selectedRouteSegmentId);
        if (construxDesign is not null)
            AddConstruxEntities(entities, construxDesign);

        // Simulation node IDs are mapped to stable presentation anchors in metres; these
        // positions are deliberately independent of Simulation grid coordinates.
        foreach (var vehicle in yard.Vehicles)
        {
            if (vehicle.Id == FabricationYardSession.ConstructionBotVehicleId)
            {
                AddConstructorBotEntities(
                    entities,
                    yard.ConstructionBotWork?.AgentState ?? "Staged",
                    9.55f,
                    -1.8f);
                continue;
            }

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

        if (yard.BotOutputFacilityKind == FacilityKind.Refinery.ToString())
        {
            AddEntity(
                entities,
                47,
                "worksite.bot-output.refinery",
                CubeGeometryId,
                SteelMaterialId,
                ScaleTranslate(0.5f, 0.5f, 0.45f, 10.45f, 0.95f, -1.8f),
                36);
        }

        if (yard.SecondLaneProjectCreated)
        {
            AddEntity(entities, 30, "worksite.second-mine-road", GroundGeometryId, DirtMaterialId,
                ScaleTranslate(10f, 1f, 1.1f, 4f, 0.005f, 3f), 6);
        }

        var renderResources = new List<RenderSceneResource>
        {
            new(new RenderResourceId(CubeGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(GroundGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(CraneMastGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(CraneBoomGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(IndustrialColumnGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(IndustrialRoofTrussGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(AssemblyHallGableTrussGeometryId), RenderSceneResourceKind.Geometry, sceneRevision),
            new(new RenderResourceId(AssemblyHallPurlinGeometryId), RenderSceneResourceKind.Geometry, sceneRevision)
        };
        foreach (var materialId in new[]
        {
            GroundMaterialId, DirtMaterialId, PavementMaterialId, StructureMaterialId,
            SteelMaterialId, CraneMaterialId, MineMaterialId, HaulerMaterialId, OreMaterialId, StationMaterialId,
            BotIdleMaterialId, BotWorkingMaterialId, BotCompleteMaterialId, BotFailedMaterialId,
            BotAccentMaterialId, BotVisorMaterialId,
            RouteMaterialId, SelectedRouteMaterialId, RouteEndpointMaterialId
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
            WorksiteSceneLayout.CoordinateFrameId,
            WorksiteSceneLayout.LengthUnitId,
            entities,
            renderResources,
            sourceRevisionId);

        return new FabricationYardVisualScene(scene, resources);
    }

    private static void AddConstruxEntities(
        ICollection<RenderSceneEntity> entities,
        ConstruxAssemblyDesign design)
    {
        ArgumentNullException.ThrowIfNull(design);
        design.Validate();
        if (design.Pieces.Count > 128)
            throw new InvalidOperationException("The Fabrication Yard editor is bounded to 128 visible Construx pieces.");

        foreach (var piece in design.Pieces.OrderBy(piece => piece.Id, StringComparer.Ordinal))
        {
            var shape = ConstruxShapeCatalog.Get(piece.ShapeId);
            var radians = piece.RotationDegrees * MathF.PI / 180f;
            var rotation = Matrix4x4.CreateRotationX(piece.RotationXDegrees * MathF.PI / 180f)
                * Matrix4x4.CreateRotationY(radians)
                * Matrix4x4.CreateRotationZ(piece.RotationZDegrees * MathF.PI / 180f);
            var transform = Matrix4x4.CreateScale(
                    (float)shape.WidthMetres,
                    (float)shape.HeightMetres,
                    (float)shape.DepthMetres)
                * rotation
                * Matrix4x4.CreateTranslation(
                    (float)piece.Transform.X,
                    (float)piece.Transform.Y,
                    (float)piece.Transform.Z);
            AddEntity(entities, StableConstruxEntityId("piece:" + piece.Id),
                "construx.design." + design.DesignId + ".piece." + piece.Id,
                CubeGeometryId, SteelMaterialId, transform, 36);

            foreach (var connectorId in piece.ConnectorIds.OrderBy(id => id, StringComparer.Ordinal))
            {
                var connector = shape.GetConnector(connectorId);
                var local = Vector3.Transform(
                    new Vector3((float)connector.X, (float)connector.Y, (float)connector.Z),
                    rotation);
                var x = (float)piece.Transform.X + local.X;
                var y = (float)piece.Transform.Y + local.Y;
                var z = (float)piece.Transform.Z + local.Z;
                AddEntity(entities, StableConstruxEntityId("connector:" + piece.Id + ":" + connectorId),
                    "construx.design." + design.DesignId + ".connector." + piece.Id + "." + connectorId,
                    CubeGeometryId, BotAccentMaterialId,
                    ScaleTranslate(0.14f, 0.14f, 0.14f, x, y, z), 36);
            }
        }
    }

    private static ulong StableConstruxEntityId(string identity)
    {
        const ulong offset = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;
        var hash = offset;
        foreach (var character in identity)
        {
            hash ^= character;
            hash *= prime;
        }
        return 2_000UL + (hash % 1_000_000_000UL);
    }

    private static void AddRouteGhostEntities(
        ICollection<RenderSceneEntity> entities,
        CorridorRouteGhost route,
        string? selectedSegmentId)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (route.Segments.Count > 64)
            throw new InvalidOperationException("The worksite route preview is bounded to 64 visible segments.");

        const float routeLift = 0.16f;
        foreach (var segment in route.Segments)
        {
            var start = CorridorRoutePlanPresentation.ToPresentationPosition(segment.Start, route.World);
            var end = CorridorRoutePlanPresentation.ToPresentationPosition(segment.End, route.World);
            var delta = end - start;
            var length = delta.Length();
            if (!float.IsFinite(length) || length <= 0f)
                throw new InvalidOperationException("A route segment must map to a finite, nonzero presentation span.");

            var scale = MathF.Abs(delta.X) > 0f
                ? new Vector3(length, 0.12f, 0.12f)
                : MathF.Abs(delta.Z) > 0f
                    ? new Vector3(0.12f, 0.12f, length)
                    : new Vector3(0.12f, length, 0.12f);
            var center = (start + end) * 0.5f;
            center.Y += routeLift;
            var selected = StringComparer.Ordinal.Equals(segment.Id, selectedSegmentId);
            var materialId = selected ? SelectedRouteMaterialId : RouteMaterialId;
            AddEntity(entities, checked(1000UL + (ulong)segment.Ordinal),
                $"route.{route.Id}.revision-{route.Revision}.segment-{segment.Ordinal}.{segment.Id}",
                CubeGeometryId, materialId,
                ScaleTranslate(scale.X, scale.Y, scale.Z, center.X, center.Y, center.Z), 36);
        }

        var startPosition = CorridorRoutePlanPresentation.ToPresentationPosition(route.StartSlot.Position, route.World);
        var targetPosition = CorridorRoutePlanPresentation.ToPresentationPosition(route.TargetSlot.Position, route.World);
        startPosition.Y += 0.32f;
        targetPosition.Y += 0.32f;
        AddEntity(entities, 1100, $"route.{route.Id}.revision-{route.Revision}.endpoint.start.{route.StartSlot.Id}",
            CubeGeometryId, RouteEndpointMaterialId,
            ScaleTranslate(0.34f, 0.34f, 0.34f, startPosition.X, startPosition.Y, startPosition.Z), 36);
        AddEntity(entities, 1101, $"route.{route.Id}.revision-{route.Revision}.endpoint.target.{route.TargetSlot.Id}",
            CubeGeometryId, RouteEndpointMaterialId,
            ScaleTranslate(0.34f, 0.34f, 0.34f, targetPosition.X, targetPosition.Y, targetPosition.Z), 36);
    }

    private static void AddInventoryPile(
        ICollection<RenderSceneEntity> entities,
        ulong entityId,
        string inventoryId,
        int quantity,
        ulong materialId,
        float x,
        float z)
    {
        if (quantity < 0)
            throw new InvalidOperationException($"Simulation inventory '{inventoryId}' reported a negative quantity.");
        if (quantity == 0)
            return;

        // A single cube keeps geometry bounded while making stock changes visible.
        // The semantic role carries the exact quantity; scale is only a visual cue.
        var units = (float)quantity;
        var footprint = MathF.Min(3.5f, 0.34f + MathF.Sqrt(units) * 0.13f);
        var height = MathF.Min(2.5f, 0.08f + units * 0.025f);
        AddEntity(entities, entityId, $"inventory.{inventoryId}.quantity-{quantity}",
            CubeGeometryId, materialId,
            ScaleTranslate(footprint, height, footprint, x, height / 2f, z), 36);
    }

    private static void AddConstructorBotEntities(
        List<RenderSceneEntity> entities,
        string agentState,
        float x,
        float z)
    {
        var materialId = agentState switch
        {
            "Working" => BotWorkingMaterialId,
            "Completed" => BotCompleteMaterialId,
            "Failed" => BotFailedMaterialId,
            _ => BotIdleMaterialId
        };

        // The bot is deliberately assembled from shared cube geometry, but each limb is a
        // separately transformed part. This keeps the state-driven pose legible without
        // pretending that a skeletal animation runtime or dynamic Physics body exists.
        var leftShoulderAngle = agentState switch
        {
            "Working" => -0.22f,
            "Completed" => -0.58f,
            "Failed" => 0.34f,
            _ => 0f
        };
        var rightShoulderAngle = agentState switch
        {
            "Working" => 0.72f,
            "Completed" => 0.28f,
            "Failed" => -0.35f,
            _ => 0f
        };
        var leftElbowAngle = agentState == "Completed" ? 0.32f : -0.12f;
        var rightElbowAngle = agentState == "Working" ? -0.82f : 0.18f;

        AddEntity(entities, 40, "agent.constructor-bot.torso", CubeGeometryId, materialId,
            ScaleTranslate(0.46f, 0.68f, 0.34f, x, 0.98f, z), 36);
        AddEntity(entities, 41, "agent.constructor-bot.head", CubeGeometryId, materialId,
            ScaleTranslate(0.34f, 0.32f, 0.32f, x, 1.53f, z), 36);
        AddEntity(entities, 52, "agent.constructor-bot.visor", CubeGeometryId, BotVisorMaterialId,
            ScaleTranslate(0.27f, 0.095f, 0.035f, x, 1.55f, z - 0.17f), 36);
        AddEntity(entities, 53, "agent.constructor-bot.power-core", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.18f, 0.2f, 0.045f, x, 1.03f, z - 0.19f), 36);

        AddEntity(entities, 48, "agent.constructor-bot.left-shoulder", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.2f, 0.2f, 0.2f, x - 0.29f, 1.22f, z), 36);
        AddEntity(entities, 49, "agent.constructor-bot.right-shoulder", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.2f, 0.2f, 0.2f, x + 0.29f, 1.22f, z), 36);
        AddEntity(entities, 42, "agent.constructor-bot.left-upper-arm", CubeGeometryId, materialId,
            ScaleRotateTranslate(0.14f, 0.38f, 0.14f, leftShoulderAngle, x - 0.34f, 1.04f, z), 36);
        AddEntity(entities, 43, "agent.constructor-bot.right-upper-arm", CubeGeometryId, materialId,
            ScaleRotateTranslate(0.14f, 0.38f, 0.14f, rightShoulderAngle, x + 0.34f, 1.04f, z), 36);
        AddEntity(entities, 50, "agent.constructor-bot.left-forearm", CubeGeometryId, materialId,
            ScaleRotateTranslate(0.12f, 0.34f, 0.12f, leftElbowAngle, x - 0.4f, 0.78f, z), 36);
        AddEntity(entities, 51, "agent.constructor-bot.right-forearm", CubeGeometryId, materialId,
            ScaleRotateTranslate(0.12f, 0.34f, 0.12f, rightElbowAngle, x + 0.4f, 0.78f, z), 36);

        AddEntity(entities, 44, "agent.constructor-bot.left-leg", CubeGeometryId, materialId,
            ScaleTranslate(0.17f, 0.52f, 0.18f, x - 0.13f, 0.32f, z), 36);
        AddEntity(entities, 45, "agent.constructor-bot.right-leg", CubeGeometryId, materialId,
            ScaleTranslate(0.17f, 0.52f, 0.18f, x + 0.13f, 0.32f, z), 36);
        AddEntity(entities, 54, "agent.constructor-bot.left-knee", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.19f, 0.13f, 0.2f, x - 0.13f, 0.36f, z - 0.02f), 36);
        AddEntity(entities, 55, "agent.constructor-bot.right-knee", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.19f, 0.13f, 0.2f, x + 0.13f, 0.36f, z - 0.02f), 36);
        AddEntity(entities, 56, "agent.constructor-bot.left-foot", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.23f, 0.12f, 0.34f, x - 0.13f, 0.08f, z - 0.06f), 36);
        AddEntity(entities, 57, "agent.constructor-bot.right-foot", CubeGeometryId, BotAccentMaterialId,
            ScaleTranslate(0.23f, 0.12f, 0.34f, x + 0.13f, 0.08f, z - 0.06f), 36);

        if (agentState == "Working")
        {
            AddEntity(entities, 46, "agent.constructor-bot.tool", CubeGeometryId, SteelMaterialId,
                ScaleRotateTranslate(0.1f, 0.38f, 0.1f, -0.35f, x + 0.49f, 0.72f, z - 0.04f), 36);
            AddEntity(entities, 58, "agent.constructor-bot.tool-jaw-left", CubeGeometryId, BotAccentMaterialId,
                ScaleRotateTranslate(0.045f, 0.16f, 0.06f, -0.5f, x + 0.57f, 0.51f, z - 0.04f), 36);
            AddEntity(entities, 59, "agent.constructor-bot.tool-jaw-right", CubeGeometryId, BotAccentMaterialId,
                ScaleRotateTranslate(0.045f, 0.16f, 0.06f, 0.5f, x + 0.65f, 0.51f, z - 0.04f), 36);
        }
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

    private static Matrix4x4 ScaleRotateTranslate(
        float x, float y, float z, float rotationZ, float tx, float ty, float tz) =>
        Matrix4x4.CreateScale(x, y, z)
        * Matrix4x4.CreateRotationZ(rotationZ)
        * Matrix4x4.CreateTranslation(tx, ty, tz);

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
