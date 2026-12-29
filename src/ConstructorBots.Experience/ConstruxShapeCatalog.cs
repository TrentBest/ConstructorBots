using System.Numerics;

namespace ConstructorBots.Experience;

/// <summary>
/// The shared digital-toy vocabulary. Every entry is a real, dimensioned part with
/// explicit connector frames; assemblies are built from these parts at any scale.
/// </summary>
public static class ConstruxShapeCatalog
{
    private static readonly IReadOnlyDictionary<string, ConstruxShapeDefinition> Shapes = Build();

    public static IReadOnlyCollection<ConstruxShapeDefinition> All =>
        Shapes.Values.OrderBy(shape => shape.Family, StringComparer.Ordinal)
            .ThenBy(shape => shape.WidthMetres)
            .ThenBy(shape => shape.HeightMetres)
            .ThenBy(shape => shape.DepthMetres)
            .ToArray();

    public static ConstruxShapeDefinition Get(string shapeId) =>
        Shapes.TryGetValue(shapeId, out var shape)
            ? shape
            : throw new KeyNotFoundException($"Construx shape '{shapeId}' is not in the canonical shape catalog.");

    public static bool TryGet(string shapeId, out ConstruxShapeDefinition shape) =>
        Shapes.TryGetValue(shapeId, out shape!);

    public static bool AreCompatible(ConstruxConnectorDefinition first, ConstruxConnectorDefinition second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return StringComparer.Ordinal.Equals(first.Kind, second.Kind)
            || (first.Kind == "axial" && second.Kind == "socket")
            || (first.Kind == "socket" && second.Kind == "axial")
            || (first.Kind == "panel" && second.Kind == "socket")
            || (first.Kind == "socket" && second.Kind == "panel")
            // Rail-clamp interfaces let an infill plate mount directly to a structural member.
            || (first.Kind == "axial" && second.Kind == "panel")
            || (first.Kind == "panel" && second.Kind == "axial");
    }

    private static IReadOnlyDictionary<string, ConstruxShapeDefinition> Build()
    {
        var shapes = new Dictionary<string, ConstruxShapeDefinition>(StringComparer.Ordinal);
        AddMember(shapes, "beam", "Beam", [0.5, 1, 2, 4, 8], 0.12, 0.12);
        AddMember(shapes, "post", "Post", [0.5, 1, 2, 4], 0.12, 0.12, vertical: true);
        AddJoint(shapes, "joint.corner", "Corner joint", 0.24);
        AddJoint(shapes, "joint.hub", "Six-way hub", 0.32);

        // These are actual infill plates, not decorative textures. Their dimensions let
        // a player close the openings between a chosen frame's members.
        AddPlate(shapes, 0.5, 0.5);
        AddPlate(shapes, 1, 1);
        AddPlate(shapes, 2, 1);
        AddPlate(shapes, 2, 2);
        AddPlate(shapes, 4, 2);
        AddPlate(shapes, 4, 4);
        AddPlate(shapes, 8, 4);
        // Preserve the first editor prototype ID so existing local designs still resume.
        var originalPanel = shapes["construx.plate.2x1m"];
        shapes.Add("construx.panel.2x1", originalPanel with { Id = "construx.panel.2x1" });
        return shapes;
    }

    private static void AddMember(
        IDictionary<string, ConstruxShapeDefinition> shapes,
        string family,
        string label,
        IReadOnlyList<double> lengths,
        double width,
        double depth,
        bool vertical = false)
    {
        foreach (var length in lengths)
        {
            var id = $"construx.{family}.{length:0.##}m";
            var connectors = vertical
                ? new[] {
                    new ConstruxConnectorDefinition("bottom", 0, -length / 2, 0, "axial", -Vector3.UnitY),
                    new ConstruxConnectorDefinition("top", 0, length / 2, 0, "axial", Vector3.UnitY)
                }
                : new[] {
                    new ConstruxConnectorDefinition("left", -length / 2, 0, 0, "axial", -Vector3.UnitX),
                    new ConstruxConnectorDefinition("right", length / 2, 0, 0, "axial", Vector3.UnitX)
                };
            shapes.Add(id, new ConstruxShapeDefinition(
                id, label, family,
                vertical ? width : length,
                vertical ? length : width,
                depth,
                connectors));
        }
    }

    private static void AddJoint(
        IDictionary<string, ConstruxShapeDefinition> shapes,
        string suffix,
        string label,
        double size)
    {
        var half = size / 2;
        var connectors = new[]
        {
            new ConstruxConnectorDefinition("west", -half, 0, 0, "socket", -Vector3.UnitX),
            new ConstruxConnectorDefinition("east", half, 0, 0, "socket", Vector3.UnitX),
            new ConstruxConnectorDefinition("north", 0, 0, -half, "socket", -Vector3.UnitZ),
            new ConstruxConnectorDefinition("south", 0, 0, half, "socket", Vector3.UnitZ),
            new ConstruxConnectorDefinition("top", 0, half, 0, "socket", Vector3.UnitY),
            new ConstruxConnectorDefinition("bottom", 0, -half, 0, "socket", -Vector3.UnitY)
        };
        var id = $"construx.{suffix}";
        shapes.Add(id, new ConstruxShapeDefinition(id, label, "Joint", size, size, size, connectors));
    }

    private static void AddPlate(IDictionary<string, ConstruxShapeDefinition> shapes, double width, double height)
    {
        const double thickness = 0.08;
        var halfWidth = width / 2;
        var halfHeight = height / 2;
        var id = $"construx.plate.{width:0.##}x{height:0.##}m";
        var connectors = new[]
        {
            new ConstruxConnectorDefinition("north-west", -halfWidth, 0, -halfHeight, "panel", Vector3.Normalize(new Vector3(-1, 0, -1))),
            new ConstruxConnectorDefinition("north-east", halfWidth, 0, -halfHeight, "panel", Vector3.Normalize(new Vector3(1, 0, -1))),
            new ConstruxConnectorDefinition("south-west", -halfWidth, 0, halfHeight, "panel", Vector3.Normalize(new Vector3(-1, 0, 1))),
            new ConstruxConnectorDefinition("south-east", halfWidth, 0, halfHeight, "panel", Vector3.Normalize(new Vector3(1, 0, 1))),
            new ConstruxConnectorDefinition("north", 0, 0, -halfHeight, "panel", -Vector3.UnitZ),
            new ConstruxConnectorDefinition("east", halfWidth, 0, 0, "panel", Vector3.UnitX),
            new ConstruxConnectorDefinition("south", 0, 0, halfHeight, "panel", Vector3.UnitZ),
            new ConstruxConnectorDefinition("west", -halfWidth, 0, 0, "panel", -Vector3.UnitX)
        };
        shapes.Add(id, new ConstruxShapeDefinition(id, "Infill plate", "Plate", width, thickness, height, connectors));
    }
}

public sealed record ConstruxShapeDefinition(
    string Id,
    string DisplayName,
    string Family,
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
    string Kind,
    Vector3 LocalOutwardNormal = default);
