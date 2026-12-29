using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConstructorBots.Experience;

/// <summary>
/// Serializable Construx assembly authoring model. It records design intent only;
/// it is not a construction permit, material reservation, or as-built record.
/// </summary>
public sealed record ConstruxAssemblyDesign(
    string DesignId,
    int Revision,
    ConstruxFootprint Footprint,
    IReadOnlyList<ConstruxPiece> Pieces,
    IReadOnlyList<ConstruxConnection> Connections)
{
    public const string Schema = "constructorbots.construx-assembly.v1";

    public static ConstruxAssemblyDesign CreateStarter(string designId = "fabrication-yard-starter")
    {
        if (string.IsNullOrWhiteSpace(designId))
            throw new ArgumentException("A stable design ID is required.", nameof(designId));

        return new ConstruxAssemblyDesign(
            designId,
            1,
            ConstruxFootprint.CreateStarter(),
            Array.Empty<ConstruxPiece>(),
            Array.Empty<ConstruxConnection>());
    }

    public ConstruxAssemblyDesign Place(ConstruxPiece piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        if (string.IsNullOrWhiteSpace(piece.Id))
            throw new ArgumentException("A stable piece ID is required.", nameof(piece));
        if (Pieces.Any(existing => StringComparer.Ordinal.Equals(existing.Id, piece.Id)))
            throw new InvalidOperationException($"Construx piece '{piece.Id}' already exists.");
        if (piece.RotationDegrees % 45 != 0)
            throw new ArgumentOutOfRangeException(nameof(piece), "Construx rotations must use 45-degree increments.");

        var shape = ConstruxShapeCatalog.Get(piece.ShapeId);
        if (piece.ConnectorIds is null
            || piece.ConnectorIds.Distinct(StringComparer.Ordinal).Count() != piece.ConnectorIds.Count
            || piece.ConnectorIds.Any(connectorId => !shape.Connectors.Any(connector =>
                StringComparer.Ordinal.Equals(connector.Id, connectorId))))
            throw new InvalidOperationException("A Construx piece may declare only unique connectors provided by its catalogued shape.");

        return this with { Revision = checked(Revision + 1), Pieces = Pieces.Append(piece).ToArray() };
    }

    public ConstruxAssemblyDesign Rotate(string pieceId, int deltaDegrees) =>
        Rotate(pieceId, ConstruxRotationAxis.Y, deltaDegrees);

    public ConstruxAssemblyDesign Rotate(string pieceId, ConstruxRotationAxis axis, int deltaDegrees)
    {
        if (deltaDegrees % 45 != 0)
            throw new ArgumentOutOfRangeException(nameof(deltaDegrees), "Rotation increments must be multiples of 45 degrees.");
        var index = FindPieceIndex(pieceId);
        var piece = Pieces[index];
        var updated = Pieces.ToArray();
        updated[index] = axis switch
        {
            ConstruxRotationAxis.X => piece with { RotationXDegrees = NormalizeRotation(piece.RotationXDegrees + deltaDegrees) },
            ConstruxRotationAxis.Y => piece with { RotationDegrees = NormalizeRotation(piece.RotationDegrees + deltaDegrees) },
            ConstruxRotationAxis.Z => piece with { RotationZDegrees = NormalizeRotation(piece.RotationZDegrees + deltaDegrees) },
            _ => throw new ArgumentOutOfRangeException(nameof(axis))
        };
        return this with { Revision = checked(Revision + 1), Pieces = updated };
    }

    public ConstruxAssemblyDesign Move(string pieceId, ConstruxTransform transform)
    {
        var index = FindPieceIndex(pieceId);
        var updated = Pieces.ToArray();
        updated[index] = updated[index] with { Transform = transform };
        return this with { Revision = checked(Revision + 1), Pieces = updated };
    }

    public ConstruxAssemblyDesign Remove(string pieceId)
    {
        var index = FindPieceIndex(pieceId);
        var piece = Pieces[index];
        var updatedPieces = Pieces.Where((_, i) => i != index).ToArray();
        var updatedConnections = Connections.Where(connection =>
            !StringComparer.Ordinal.Equals(connection.FromPieceId, piece.Id)
            && !StringComparer.Ordinal.Equals(connection.ToPieceId, piece.Id)).ToArray();
        return this with
        {
            Revision = checked(Revision + 1),
            Pieces = updatedPieces,
            Connections = updatedConnections
        };
    }

    public ConstruxAssemblyDesign Connect(ConstruxConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        if (StringComparer.Ordinal.Equals(connection.FromPieceId, connection.ToPieceId))
            throw new InvalidOperationException("A piece cannot connect to itself.");
        var fromPiece = Pieces.SingleOrDefault(piece => piece.Id == connection.FromPieceId);
        var toPiece = Pieces.SingleOrDefault(piece => piece.Id == connection.ToPieceId);
        if (fromPiece is null || toPiece is null)
            throw new InvalidOperationException("Both connected pieces must exist in this design.");
        if (string.IsNullOrWhiteSpace(connection.Id)
            || string.IsNullOrWhiteSpace(connection.FromConnectorId)
            || string.IsNullOrWhiteSpace(connection.ToConnectorId))
            throw new InvalidOperationException("A connection and both connector IDs are required.");
        if (!fromPiece.ConnectorIds.Contains(connection.FromConnectorId, StringComparer.Ordinal)
            || !toPiece.ConnectorIds.Contains(connection.ToConnectorId, StringComparer.Ordinal))
            throw new InvalidOperationException("Both connector IDs must be declared by their referenced pieces.");
        var fromConnector = ConstruxShapeCatalog.Get(fromPiece.ShapeId).GetConnector(connection.FromConnectorId);
        var toConnector = ConstruxShapeCatalog.Get(toPiece.ShapeId).GetConnector(connection.ToConnectorId);
        var compatible = ConstruxShapeCatalog.AreCompatible(fromConnector, toConnector);
        var spatial = ConstruxSpatialConnectionValidator.Validate(
            new ConstruxConnectorFrame(
                new System.Numerics.Vector3((float)fromConnector.X, (float)fromConnector.Y, (float)fromConnector.Z),
                fromConnector.LocalOutwardNormal,
                fromConnector.Kind),
            new ConstruxPartPose(
                new System.Numerics.Vector3((float)fromPiece.Transform.X, (float)fromPiece.Transform.Y, (float)fromPiece.Transform.Z),
                new System.Numerics.Vector3(fromPiece.RotationXDegrees, fromPiece.RotationDegrees, fromPiece.RotationZDegrees)),
            new ConstruxConnectorFrame(
                new System.Numerics.Vector3((float)toConnector.X, (float)toConnector.Y, (float)toConnector.Z),
                toConnector.LocalOutwardNormal,
                toConnector.Kind),
            new ConstruxPartPose(
                new System.Numerics.Vector3((float)toPiece.Transform.X, (float)toPiece.Transform.Y, (float)toPiece.Transform.Z),
                new System.Numerics.Vector3(toPiece.RotationXDegrees, toPiece.RotationDegrees, toPiece.RotationZDegrees)),
            compatible);
        if (!spatial.IsValid)
            throw new InvalidOperationException($"The selected Construx connectors cannot mate: {spatial.Reason}");
        if (Connections.Any(existing => existing.Id == connection.Id))
            throw new InvalidOperationException($"Connection '{connection.Id}' already exists.");
        return this with { Revision = checked(Revision + 1), Connections = Connections.Append(connection).ToArray() };
    }

    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);

    public static ConstruxAssemblyDesign Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var design = JsonSerializer.Deserialize<ConstruxAssemblyDesign>(json, JsonOptions)
            ?? throw new InvalidOperationException("Construx design payload was empty.");
        design.Validate();
        return design;
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DesignId) || Revision < 1)
            throw new InvalidOperationException("Construx design identity and revision are required.");
        Footprint.Validate();
        if (Pieces.Select(piece => piece.Id).Distinct(StringComparer.Ordinal).Count() != Pieces.Count)
            throw new InvalidOperationException("Construx piece IDs must be unique.");
        if (Pieces.Any(piece => string.IsNullOrWhiteSpace(piece.Id)
            || string.IsNullOrWhiteSpace(piece.ShapeId)
            || piece.RotationDegrees % 45 != 0
            || piece.RotationXDegrees % 45 != 0
            || piece.RotationZDegrees % 45 != 0))
            throw new InvalidOperationException("Every Construx piece requires an ID, shape, and 45-degree rotation.");
        if (Connections.Select(connection => connection.Id).Distinct(StringComparer.Ordinal).Count() != Connections.Count)
            throw new InvalidOperationException("Construx connection IDs must be unique.");
        foreach (var connection in Connections)
        {
            if (string.IsNullOrWhiteSpace(connection.Id)
                || !Pieces.Any(piece => piece.Id == connection.FromPieceId)
                || !Pieces.Any(piece => piece.Id == connection.ToPieceId)
                || !Pieces.Single(piece => piece.Id == connection.FromPieceId).ConnectorIds.Contains(connection.FromConnectorId, StringComparer.Ordinal)
                || !Pieces.Single(piece => piece.Id == connection.ToPieceId).ConnectorIds.Contains(connection.ToConnectorId, StringComparer.Ordinal))
                throw new InvalidOperationException("Every connection must reference existing pieces and named connectors.");
        }
    }

    private int FindPieceIndex(string pieceId)
    {
        var index = Pieces.ToList().FindIndex(piece => StringComparer.Ordinal.Equals(piece.Id, pieceId));
        return index >= 0 ? index : throw new KeyNotFoundException($"Construx piece '{pieceId}' was not found.");
    }

    private static int NormalizeRotation(int degrees) => (degrees % 360 + 360) % 360;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}

public sealed record ConstruxFootprint(
    int BaysAcross,
    int BaysLong,
    IReadOnlyList<ConstruxSideBay> SideBays)
{
    public static ConstruxFootprint CreateStarter()
    {
        var bays = new List<ConstruxSideBay>();
        for (var bay = 0; bay < 6; bay++)
        {
            bays.Add(new ConstruxSideBay($"north-{bay + 1}", ConstruxBuildingSide.North, bay));
            bays.Add(new ConstruxSideBay($"south-{bay + 1}", ConstruxBuildingSide.South, bay));
        }
        return new ConstruxFootprint(4, 6, bays);
    }

    public void Validate()
    {
        if (BaysAcross != 4 || BaysLong != 6)
            throw new InvalidOperationException("The starter footprint is four bays across by six bays long.");
        if (SideBays.Any(bay => bay.Side is ConstruxBuildingSide.East or ConstruxBuildingSide.West))
            throw new InvalidOperationException("The two short ends must remain closed: no ports or bays are permitted.");
        if (SideBays.Count(bay => bay.Side == ConstruxBuildingSide.North) != 6
            || SideBays.Count(bay => bay.Side == ConstruxBuildingSide.South) != 6)
            throw new InvalidOperationException("Each long side must expose exactly six bays.");
        if (SideBays.Select(bay => bay.Id).Distinct(StringComparer.Ordinal).Count() != SideBays.Count)
            throw new InvalidOperationException("Footprint bay IDs must be unique.");
    }
}

public enum ConstruxBuildingSide { North, South, East, West }

public sealed record ConstruxSideBay(string Id, ConstruxBuildingSide Side, int Index);

public sealed record ConstruxPiece(
    string Id,
    string ShapeId,
    ConstruxTransform Transform,
    int RotationDegrees,
    IReadOnlyList<string> ConnectorIds)
{
    // Additive defaults keep previously saved one-axis designs readable.
    public int RotationXDegrees { get; init; }
    public int RotationZDegrees { get; init; }
}

public enum ConstruxRotationAxis { X, Y, Z }

public sealed record ConstruxTransform(double X, double Y, double Z);

public sealed record ConstruxConnection(
    string Id,
    string FromPieceId,
    string FromConnectorId,
    string ToPieceId,
    string ToConnectorId);
