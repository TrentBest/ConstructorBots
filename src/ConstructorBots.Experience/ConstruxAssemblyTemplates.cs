namespace ConstructorBots.Experience;

/// <summary>
/// Canonical, editable Construx reference assemblies. These are built from catalogued
/// physical parts; no monolithic station mesh or decorative-only proxy is introduced.
/// </summary>
public static class ConstruxAssemblyTemplates
{
    public static ConstruxAssemblyDesign CreateRawWarStarbase01()
    {
        var design = ConstruxAssemblyDesign.CreateStarter("rawwar-starbase-01");
        var pieces = new Dictionary<string, ConstruxPiece>(StringComparer.Ordinal);
        var centerX = 0d;
        var centerY = 12d;
        var centerZ = -30d;

        ConstruxPiece Add(
            string id, string shapeId, double x, double y, double z,
            int rotationX = 0, int rotationY = 0, int rotationZ = 0)
        {
            var shape = ConstruxShapeCatalog.Get(shapeId);
            var piece = new ConstruxPiece(
                id, shapeId, new ConstruxTransform(centerX + x, centerY + y, centerZ + z),
                rotationY, shape.Connectors.Select(connector => connector.Id).ToArray())
            {
                RotationXDegrees = rotationX,
                RotationZDegrees = rotationZ
            };
            design = design.Place(piece);
            pieces.Add(id, piece);
            return piece;
        }

        void Link(string firstId, string secondId)
        {
            var first = pieces[firstId];
            var second = pieces[secondId];
            var firstShape = ConstruxShapeCatalog.Get(first.ShapeId);
            var secondShape = ConstruxShapeCatalog.Get(second.ShapeId);
            var candidates = first.ConnectorIds
                .Select(id => (Id: id, Connector: firstShape.GetConnector(id)))
                .SelectMany(a => second.ConnectorIds.Select(id =>
                    (FirstId: a.Id, First: a.Connector, SecondId: id, Second: secondShape.GetConnector(id))))
                .Where(candidate => ConstruxShapeCatalog.AreCompatible(candidate.First, candidate.Second))
                .ToArray();

            var firstPose = new ConstruxPartPose(
                new System.Numerics.Vector3((float)first.Transform.X, (float)first.Transform.Y, (float)first.Transform.Z),
                new System.Numerics.Vector3(first.RotationXDegrees, first.RotationDegrees, first.RotationZDegrees));
            var secondPose = new ConstruxPartPose(
                new System.Numerics.Vector3((float)second.Transform.X, (float)second.Transform.Y, (float)second.Transform.Z),
                new System.Numerics.Vector3(second.RotationXDegrees, second.RotationDegrees, second.RotationZDegrees));

            var pair = candidates.FirstOrDefault(candidate =>
                ConstruxSpatialConnectionValidator.Validate(
                    new ConstruxConnectorFrame(
                        new System.Numerics.Vector3((float)candidate.First.X, (float)candidate.First.Y, (float)candidate.First.Z),
                        candidate.First.LocalOutwardNormal,
                        candidate.First.Kind),
                    firstPose,
                    new ConstruxConnectorFrame(
                        new System.Numerics.Vector3((float)candidate.Second.X, (float)candidate.Second.Y, (float)candidate.Second.Z),
                        candidate.Second.LocalOutwardNormal,
                        candidate.Second.Kind),
                    secondPose,
                    connectorKindsCompatible: true).IsValid);

            if (pair.First is null)
            {
                var nearest = candidates
                    .Select(candidate => new
                    {
                        Candidate = candidate,
                        Result = ConstruxSpatialConnectionValidator.Validate(
                            new ConstruxConnectorFrame(
                                new System.Numerics.Vector3((float)candidate.First.X, (float)candidate.First.Y, (float)candidate.First.Z),
                                candidate.First.LocalOutwardNormal,
                                candidate.First.Kind),
                            firstPose,
                            new ConstruxConnectorFrame(
                                new System.Numerics.Vector3((float)candidate.Second.X, (float)candidate.Second.Y, (float)candidate.Second.Z),
                                candidate.Second.LocalOutwardNormal,
                                candidate.Second.Kind),
                            secondPose,
                            connectorKindsCompatible: true)})
                    .OrderBy(item => item.Result.Separation)
                    .FirstOrDefault();
                var reason = nearest?.Result.Reason ?? "No compatible connector types exist.";
                throw new InvalidOperationException(
                    $"Template parts '{firstId}' and '{secondId}' have no spatially compatible connector pair: {reason}");
            }

            design = design.Connect(new ConstruxConnection(
                $"link-{firstId}-{secondId}", firstId, pair.FirstId, secondId, pair.SecondId));
        }

        // The central service spine and its primary structural hub.
        Add("spine-main", "construx.beam.8m", 0, 0, 0);
        Add("spine-extension", "construx.beam.4m", 6, 0, 0);
        Add("core-hub", "construx.joint.hub", -4.16, 0, 0);
        Link("spine-main", "spine-extension");
        Link("spine-main", "core-hub");

        // Eight individually editable ring members form the habitat torus frame.
        var ringIds = new List<string>();
        for (var i = 0; i < 8; i++)
        {
            var angle = i * 45d;
            var radians = angle * Math.PI / 180d;
            var id = $"habitat-ring-member-{i + 1:00}";
            Add(id, "construx.beam.8m",
                Math.Cos(radians) * 10, 0, Math.Sin(radians) * 10,
                rotationY: (int)angle + 90);
            ringIds.Add(id);
            Link("core-hub", id);
        }

        // Four radial trusses tie the inhabited ring back to the service spine.
        var spokeIds = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            var angle = i * 90d;
            var radians = angle * Math.PI / 180d;
            var id = $"habitat-spoke-{i + 1:00}";
            Add(id, "construx.beam.8m",
                Math.Cos(radians) * 5, 0, Math.Sin(radians) * 5,
                rotationY: (int)angle);
            spokeIds.Add(id);
            Link("spine-main", id);
            Link(id, ringIds[i * 2]);
        }

        // Eight real infill plates close the ring's broad structural openings.
        for (var i = 0; i < 8; i++)
        {
            var angle = i * 45d;
            var radians = angle * Math.PI / 180d;
            var id = $"habitat-hull-plate-{i + 1:00}";
            Add(id, "construx.plate.4x2m",
                Math.Cos(radians) * 10, 0, Math.Sin(radians) * 10,
                rotationY: (int)angle);
            Link(ringIds[i], id);
        }

        // Four docking berths: approach arm, structural collar, and berth deck plate.
        for (var i = 0; i < 4; i++)
        {
            var angle = i * 90d;
            var radians = angle * Math.PI / 180d;
            var x = Math.Cos(radians) * 15;
            var z = Math.Sin(radians) * 15;
            var arm = $"docking-berth-{i + 1:00}-arm";
            var collar = $"docking-berth-{i + 1:00}-collar";
            var deck = $"docking-berth-{i + 1:00}-deck";
            Add(arm, "construx.beam.4m", x, 0, z, rotationY: (int)angle);
            Add(collar, "construx.joint.corner", x + Math.Cos(radians) * 2, 0,
                z + Math.Sin(radians) * 2);
            Add(deck, "construx.plate.2x2m", x + Math.Cos(radians) * 2, -0.2,
                z + Math.Sin(radians) * 2, rotationY: (int)angle);
            Link(spokeIds[i], arm);
            Link(arm, collar);
            Link(collar, deck);
        }

        // Twin solar wings are made from large plates plus smaller infill sections.
        foreach (var side in new[] { -1, 1 })
        {
            var wing = side < 0 ? "port" : "starboard";
            var main = $"{wing}-solar-wing-main";
            Add(main, "construx.plate.8x4m", 0, 0, side * 17);
            Link("spine-extension", main);
            for (var panel = 0; panel < 2; panel++)
            {
                var id = $"{wing}-solar-wing-infill-{panel + 1:00}";
                Add(id, "construx.plate.4x2m", (panel == 0 ? -3 : 3), 0.08, side * 17);
                Link(main, id);
            }
        }

        // The hangar is a framed, openable volume with distinct floor, roof and bulkheads.
        Add("hangar-floor", "construx.plate.4x2m", 0, -3, -5);
        Add("hangar-roof", "construx.plate.4x2m", 0, 0, -5, rotationX: 90);
        Add("hangar-port-bulkhead", "construx.plate.2x2m", -2, -1.5, -5, rotationZ: 90);
        Add("hangar-starboard-bulkhead", "construx.plate.2x2m", 2, -1.5, -5, rotationZ: 90);
        Add("hangar-aft-bulkhead", "construx.plate.2x2m", 0, -1.5, -7, rotationX: 90);
        Link("spine-main", "hangar-floor");
        Link("hangar-floor", "hangar-roof");
        Link("hangar-floor", "hangar-port-bulkhead");
        Link("hangar-floor", "hangar-starboard-bulkhead");
        Link("hangar-floor", "hangar-aft-bulkhead");

        // A raised communications mast and dish are separate replaceable parts.
        Add("communications-mast", "construx.post.4m", 0, 4, 0);
        Add("communications-hub", "construx.joint.hub", 0, 6, 0);
        Add("communications-dish", "construx.plate.2x2m", 0, 7, 0, rotationX: 45);
        Link("spine-main", "communications-mast");
        Link("communications-mast", "communications-hub");
        Link("communications-hub", "communications-dish");

        design.Validate();
        return design;
    }
}
