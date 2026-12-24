namespace ConstructorBots.Experience;

/// <summary>
/// Canonical metre-scale Construx primitives and their local connector frames.
/// The catalog is design metadata; renderers remain responsible for projecting the
/// primitive geometry into their native scene representation.
/// </summary>
public static class ConstruxShapeCatalog
{
    private static readonly IReadOnlyDictionary<string, ConstruxShapeDefinition> Shapes =
        new Dictionary<string, ConstruxShapeDefinition>(StringComparer.Ordinal)
        {
            ["construx.beam.2m"] = new(
                "construx.beam.2m", 2.0, 0.12, 0.12,
                [
                    new("left", -1.0, 0, 0, "axial"),
                    new("right", 1.0, 0, 0, "axial")
                ]),
            ["construx.joint.corner"] = new(
                "construx.joint.corner", 0.24, 0.24, 0.24,
                [
                    new("west", -0.12, 0, 0, "socket"),
                    new("east", 0.12, 0, 0, "socket"),
                    new("north", 0, 0, -0.12, "socket"),
                    new("south", 0, 0, 0.12, "socket"),
                    new("top", 0, 0.12, 0, "socket"),
                    new("bottom", 0, -0.12, 0, "socket")
                ]),
            ["construx.post.2m"] = new(
                "construx.post.2m", 0.12, 2.0, 0.12,
                [
                    new("bottom", 0, -1.0, 0, "axial"),
                    new("top", 0, 1.0, 0, "axial")
                ]),
            ["construx.panel.2x1"] = new(
                "construx.panel.2x1", 2.0, 0.08, 1.0,
                [
                    new("north-west", -1.0, 0, -0.5, "panel"),
                    new("north-east", 1.0, 0, -0.5, "panel"),
                    new("south-west", -1.0, 0, 0.5, "panel"),
                    new("south-east", 1.0, 0, 0.5, "panel")
                ])
        };

    public static IReadOnlyCollection<ConstruxShapeDefinition> All => Shapes.Values.ToArray();

    public static ConstruxShapeDefinition Get(string shapeId) =>
        Shapes.TryGetValue(shapeId, out var shape)
            ? shape
            : throw new KeyNotFoundException($"Construx shape '{shapeId}' is not in the canonical shape catalog.");

    public static bool TryGet(string shapeId, out ConstruxShapeDefinition shape) =>
        Shapes.TryGetValue(shapeId, out shape!);

    public static bool AreCompatible(
        ConstruxConnectorDefinition first,
        ConstruxConnectorDefinition second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return StringComparer.Ordinal.Equals(first.Kind, second.Kind)
            || (first.Kind == "axial" && second.Kind == "socket")
            || (first.Kind == "socket" && second.Kind == "axial");
    }
}

public sealed record ConstruxShapeDefinition(
    string Id,
    double WidthMetres,
    double HeightMetres,
    double DepthMetres,
    IReadOnlyList<ConstruxConnectorDefinition> Connectors)
{
    public ConstruxConnectorDefinition GetConnector(string connectorId) =>
        Connectors.SingleOrDefault(connector => StringComparer.Ordinal.Equals(connector.Id, connectorId))
        ?? throw new KeyNotFoundException($"Connector '{connectorId}' is not defined by Construx shape '{Id}'.");
}

public sealed record ConstruxConnectorDefinition(
    string Id,
    double X,
    double Y,
    double Z,
    string Kind);
