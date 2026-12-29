using ConstructorBots.Experience;

namespace ConstructorBots.Simulation.Tests;

public static class ConstruxAssemblyDesignAssertions
{
    public static void Run()
    {
        var design = ConstruxAssemblyDesign.CreateStarter();
        design.Validate();
        Check(design.Footprint.BaysAcross == 4 && design.Footprint.BaysLong == 6,
            "starter footprint is four bays across by six bays long");
        Check(design.Footprint.SideBays.Count == 12,
            "starter exposes six bays on each long side");
        Check(design.Footprint.SideBays.All(bay =>
                bay.Side is ConstruxBuildingSide.North or ConstruxBuildingSide.South),
            "starter short ends remain closed");

        var first = new ConstruxPiece(
            "piece-a", "construx.beam.2m",
            new ConstruxTransform(0, 0, 0), 0, ["left", "right"]);
        var second = new ConstruxPiece(
            "piece-b", "construx.joint.corner",
            new ConstruxTransform(1.12, 0, 0), 0, ["west", "east"]);
        Check(ConstruxShapeCatalog.Get("construx.beam.2m").WidthMetres == 2.0,
            "canonical beam exposes metre-scale geometry dimensions");
        Check(ConstruxShapeCatalog.Get("construx.beam.0.5m").WidthMetres == 0.5
            && ConstruxShapeCatalog.Get("construx.beam.8m").WidthMetres == 8.0,
            "structural members are available in multiple physical scales");
        Check(ConstruxShapeCatalog.Get("construx.plate.4x2m") is { WidthMetres: 4.0, HeightMetres: 0.08, DepthMetres: 2.0 },
            "four-by-two metre infill plate has a thin physical panel section");
        Check(ConstruxShapeCatalog.Get("construx.plate.8x4m").Connectors.Count == 8,
            "large infill plates expose corner and edge mounting connectors");
        Check(ConstruxShapeCatalog.Get("construx.panel.2x1").WidthMetres == 2.0,
            "original panel identity remains compatible with saved local designs");
        Check(ConstruxShapeCatalog.AreCompatible(
                ConstruxShapeCatalog.Get("construx.plate.2x1m").GetConnector("north-west"),
                ConstruxShapeCatalog.Get("construx.joint.corner").GetConnector("west")),
            "infill panel mounting connectors mate with structural sockets");
        var fixedFrame = new ConstruxConnectorFrame(
            new System.Numerics.Vector3(1, 0, 0), System.Numerics.Vector3.UnitX, "axial");
        var fixedPose = new ConstruxPartPose(
            new System.Numerics.Vector3(3, 2, -1),
            new System.Numerics.Vector3(0, 90, 0));
        var candidateFrame = new ConstruxConnectorFrame(
            new System.Numerics.Vector3(-0.12f, 0, 0), -System.Numerics.Vector3.UnitX, "socket");
        Check(ConstruxSpatialConnectionValidator.TrySolvePlacement(
                fixedFrame, fixedPose, candidateFrame, 1f, out var solvedPose)
            && solvedPose is not null
            && ConstruxSpatialConnectionValidator.Validate(
                fixedFrame, fixedPose, candidateFrame, solvedPose, true).IsValid,
            "connector placement solver derives a candidate pose from a rotated fixed mating frame");
        Check(!ConstruxSpatialConnectionValidator.TrySolvePlacement(
                fixedFrame, fixedPose,
                new ConstruxConnectorFrame(
                    System.Numerics.Vector3.Zero,
                    System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(1, 1, 1)),
                    "socket"),
                1f, out _),
            "connector placement solver rejects normals outside its supported 45-degree orientation grid");

        Check(ConstruxShapeCatalog.AreCompatible(
                ConstruxShapeCatalog.Get("construx.beam.2m").GetConnector("left"),
                ConstruxShapeCatalog.Get("construx.plate.2x1m").GetConnector("west")),
            "infill plates can use rail-clamp connections to structural members");

        var starbase = ConstruxAssemblyTemplates.CreateRawWarStarbase01();
        starbase.Validate();
        Check(starbase.DesignId == "rawwar-starbase-01" && starbase.Pieces.Count >= 40,
            "RawWar Starbase 01 is a real multi-part Construx assembly");
        Check(starbase.Pieces.Any(piece => piece.Id == "habitat-hull-plate-01")
            && starbase.Pieces.Any(piece => piece.Id == "port-solar-wing-infill-01")
            && starbase.Pieces.Any(piece => piece.Id == "docking-berth-04-deck"),
            "Starbase includes individually addressable hull infill, solar, and docking parts");
        Check(starbase.Connections.Count >= 30,
            "Starbase assembly records a connected structural graph");
        Check(starbase.Pieces.Any(piece => piece.ShapeId == "construx.plate.8x4m")
            && starbase.Pieces.Any(piece => piece.ShapeId == "construx.plate.2x2m"),
            "Starbase uses multiple physical plate sizes to fill structural openings");
        Check(starbase.Pieces.Single(piece => piece.Id == "spine-main").Transform is { X: 0, Z: -30 },
            "Starbase is placed directly ahead of the initial first-person worksite spawn");
        Throws<KeyNotFoundException>(
            () => design.Place(new ConstruxPiece(
                "unknown-shape", "construx.unknown",
                new ConstruxTransform(0, 0, 0), 0, [])),
            "unknown Construx shape is rejected");
        Throws<InvalidOperationException>(
            () => design.Place(new ConstruxPiece(
                "bad-connector", "construx.beam.2m",
                new ConstruxTransform(0, 0, 0), 0, ["left", "imaginary"])),
            "piece cannot declare connectors absent from its shape");
        design = design.Place(first).Place(second);
        design = design.Connect(new ConstruxConnection(
            "connection-a-b", "piece-a", "right", "piece-b", "west"));
        Throws<InvalidOperationException>(
            () => design.Connect(new ConstruxConnection(
                "connection-invalid", "piece-a", "undeclared", "piece-b", "north")),
            "connection rejects a connector not declared by its source piece");
        Throws<InvalidOperationException>(
            () => design.Connect(new ConstruxConnection(
                "connection-invalid-target", "piece-a", "right", "piece-b", "south")),
            "connection rejects a connector not declared by its target piece");
        Throws<InvalidOperationException>(
            () => design.Connect(new ConstruxConnection(
                "connection-spatially-invalid", "piece-a", "right", "piece-b", "east")),
            "connection rejects compatible connector kinds when their world-space mating frames do not align");
        design = design.Rotate("piece-a", 45);
        Check(design.Pieces.Single(piece => piece.Id == "piece-a").RotationDegrees == 45,
            "piece rotates in 45-degree increments");
        design = design.Rotate("piece-a", 45);
        Check(design.Pieces.Single(piece => piece.Id == "piece-a").RotationDegrees == 90,
            "two 45-degree increments produce a 90-degree placement");
        design = design.Rotate("piece-a", ConstruxRotationAxis.X, 90)
            .Rotate("piece-a", ConstruxRotationAxis.Z, 45);
        var fullyOriented = design.Pieces.Single(piece => piece.Id == "piece-a");
        Check(fullyOriented.RotationXDegrees == 90 && fullyOriented.RotationDegrees == 90
            && fullyOriented.RotationZDegrees == 45,
            "a Construx part can orient on all three spatial axes for walls, decks, and hull plates");
        design = design.Move("piece-a", new ConstruxTransform(1, 0, 1));
        Check(design.Pieces.Single(piece => piece.Id == "piece-a").Transform.X == 1,
            "piece transform can be moved");

        var resumed = ConstruxAssemblyDesign.Deserialize(design.Serialize());
        Check(resumed.Revision == design.Revision
            && resumed.Pieces.Count == 2
            && resumed.Connections.Count == 1,
            "design serializes and resumes with stable pieces and connections");

        resumed = resumed.Remove("piece-a");
        Check(resumed.Pieces.Count == 1 && resumed.Connections.Count == 0,
            "removing a piece also removes its dependent connections");

        Throws<ArgumentOutOfRangeException>(
            () => design.Place(new ConstruxPiece(
                "bad-rotation", "construx.beam.2m",
                new ConstruxTransform(0, 0, 0), 30, [])),
            "unsupported rotation is rejected");
        Throws<InvalidOperationException>(
            () => new ConstruxFootprint(4, 6,
                [new ConstruxSideBay("east-1", ConstruxBuildingSide.East, 0)]).Validate(),
            "short-end bay is rejected");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
