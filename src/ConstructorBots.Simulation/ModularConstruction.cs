namespace ConstructorBots.Simulation;

/// <summary>
/// Explicit construction scale. Scale is a design/manufacturing identity, not inferred
/// from the current dimensions of an assembly.
/// </summary>
public enum ConstructionScale
{
    Handheld,
    Equipment,
    Building,
    Planetary,
    Orbital
}

public enum ConstructionPartKind
{
    Strut,
    Pattern,
    Panel,
    Wheel,
    Axle,
    Bearing,
    Motor,
    Power,
    Control,
    CustomFabricated
}

public readonly record struct ConstructionPoint3(double X, double Y, double Z)
{
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);
}

public sealed record ConstructionBounds3(ConstructionPoint3 Minimum, ConstructionPoint3 Maximum)
{
    public bool IsValid => Minimum.IsFinite && Maximum.IsFinite
        && Minimum.X <= Maximum.X && Minimum.Y <= Maximum.Y && Minimum.Z <= Maximum.Z;

    public bool Contains(ConstructionPoint3 point) =>
        IsValid && point.IsFinite
        && point.X >= Minimum.X && point.X <= Maximum.X
        && point.Y >= Minimum.Y && point.Y <= Maximum.Y
        && point.Z >= Minimum.Z && point.Z <= Maximum.Z;

    public bool IsContainedBy(ConstructionEnvelopeCube cube) =>
        IsValid
        && Minimum.X >= cube.Minimum.X && Maximum.X <= cube.Maximum.X
        && Minimum.Y >= cube.Minimum.Y && Maximum.Y <= cube.Maximum.Y
        && Minimum.Z >= cube.Minimum.Z && Maximum.Z <= cube.Maximum.Z;
}

/// <summary>
/// A maximum permitted cube for an assembly. This is intentionally not the occupied
/// geometry's bounding box; parts may occupy less than the authorized cube, never more.
/// </summary>
public sealed record ConstructionEnvelopeCube
{
    public ConstructionEnvelopeCube(ConstructionScale scale, ConstructionPoint3 center, double edgeLength)
    {
        if (!Enum.IsDefined(scale)) throw new ArgumentOutOfRangeException(nameof(scale));
        if (!center.IsFinite) throw new ArgumentException("Envelope center must be finite.", nameof(center));
        if (!double.IsFinite(edgeLength) || edgeLength <= 0)
            throw new ArgumentOutOfRangeException(nameof(edgeLength), "Envelope edge length must be finite and positive.");
        Scale = scale;
        Center = center;
        EdgeLength = edgeLength;
        var half = edgeLength / 2;
        var minimum = new ConstructionPoint3(center.X - half, center.Y - half, center.Z - half);
        var maximum = new ConstructionPoint3(center.X + half, center.Y + half, center.Z + half);
        if (!minimum.IsFinite || !maximum.IsFinite
            || minimum.X >= maximum.X || minimum.Y >= maximum.Y || minimum.Z >= maximum.Z)
            throw new ArgumentOutOfRangeException(nameof(edgeLength),
                "Envelope dimensions must remain finite and representable at the selected center.");
        Minimum = minimum;
        Maximum = maximum;
    }

    public ConstructionScale Scale { get; }
    public ConstructionPoint3 Center { get; }
    public double EdgeLength { get; }
    public ConstructionPoint3 Minimum { get; }
    public ConstructionPoint3 Maximum { get; }
}

/// <summary>
/// A manufactured connector port in pattern-local coordinates. Orientation is a unit
/// direction pointing outward from the connector; the interface identity is checked
/// against the mating part's keypoint interface.
/// </summary>
public sealed record ConstructionPatternPortDefinition
{
    public ConstructionPatternPortDefinition(string id, string interfaceId,
        ConstructionPoint3 localPosition, ConstructionPoint3 outwardOrientation)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Pattern port ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(interfaceId)) throw new ArgumentException("Pattern port interface identity is required.", nameof(interfaceId));
        if (!localPosition.IsFinite) throw new ArgumentException("Pattern port position must be finite.", nameof(localPosition));
        if (!outwardOrientation.IsFinite) throw new ArgumentException("Pattern port orientation must be finite.", nameof(outwardOrientation));
        var magnitude = Math.Sqrt(outwardOrientation.X * outwardOrientation.X
            + outwardOrientation.Y * outwardOrientation.Y + outwardOrientation.Z * outwardOrientation.Z);
        if (!double.IsFinite(magnitude) || Math.Abs(magnitude - 1d) > 1e-9)
            throw new ArgumentException("Pattern port orientation must be a unit direction vector.", nameof(outwardOrientation));
        Id = id;
        InterfaceId = interfaceId;
        LocalPosition = localPosition;
        OutwardOrientation = outwardOrientation;
    }

    public string Id { get; }
    public string InterfaceId { get; }
    public ConstructionPoint3 LocalPosition { get; }
    public ConstructionPoint3 OutwardOrientation { get; }
}

/// <summary>
/// Explicit manufactured connection-pattern geometry. Mechanical response is referenced
/// by a versioned Physics profile identity; this definition does not solve joint behavior.
/// </summary>
public sealed record ConstructionPatternDefinition
{
    public ConstructionPatternDefinition(string id, string familyId, ConstructionScale scale,
        IEnumerable<ConstructionPatternPortDefinition> ports,
        string? mechanicalProfileId = null, string? mechanicalProfileVersion = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Pattern definition ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(familyId)) throw new ArgumentException("Pattern family identity is required.", nameof(familyId));
        if (!Enum.IsDefined(scale)) throw new ArgumentOutOfRangeException(nameof(scale));
        if ((mechanicalProfileId is null) != (mechanicalProfileVersion is null)
            || (mechanicalProfileId is not null && (string.IsNullOrWhiteSpace(mechanicalProfileId) || string.IsNullOrWhiteSpace(mechanicalProfileVersion))))
            throw new ArgumentException("A Physics mechanical profile identity and version must either both be supplied or both remain unresolved.", nameof(mechanicalProfileId));
        ArgumentNullException.ThrowIfNull(ports);
        var suppliedPorts = ports.ToArray();
        if (suppliedPorts.Any(port => port is null))
            throw new ArgumentException("Pattern ports cannot contain null entries.", nameof(ports));
        var portArray = suppliedPorts.OrderBy(port => port.Id, StringComparer.Ordinal).ToArray();
        if (portArray.Length < 2
            || portArray.Select(port => port.Id).Distinct(StringComparer.Ordinal).Count() != portArray.Length)
            throw new ArgumentException("A connection pattern needs at least two uniquely named ports.", nameof(ports));
        Id = id;
        FamilyId = familyId;
        Scale = scale;
        MechanicalProfileId = mechanicalProfileId;
        MechanicalProfileVersion = mechanicalProfileVersion;
        Ports = Array.AsReadOnly(portArray);
    }

    public string Id { get; }
    public string FamilyId { get; }
    public ConstructionScale Scale { get; }
    public string? MechanicalProfileId { get; }
    public string? MechanicalProfileVersion { get; }
    public bool HasResolvedMechanicalProfile => MechanicalProfileId is not null && MechanicalProfileVersion is not null;
    public IReadOnlyList<ConstructionPatternPortDefinition> Ports { get; }
}

/// <summary>Immutable manufactured part definition; instance placement is supplied separately.</summary>
public sealed record ConstructionPartDefinition
{
    public ConstructionPartDefinition(string id, ConstructionScale scale, ConstructionPartKind kind,
        double mass, IEnumerable<ConstructionKeypointPort> keypoints, double? strutLength = null,
        ConstructionPatternDefinition? patternDefinition = null)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Part definition ID is required.", nameof(id));
        if (!Enum.IsDefined(scale)) throw new ArgumentOutOfRangeException(nameof(scale));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (!double.IsFinite(mass) || mass < 0) throw new ArgumentOutOfRangeException(nameof(mass));
        ArgumentNullException.ThrowIfNull(keypoints);
        var ports = keypoints.OrderBy(port => port.Id, StringComparer.Ordinal).ToArray();
        if (ports.Any(port => string.IsNullOrWhiteSpace(port.Id) || string.IsNullOrWhiteSpace(port.InterfaceId))
            || ports.Select(port => port.Id).Distinct(StringComparer.Ordinal).Count() != ports.Length)
            throw new ArgumentException("Keypoint ports need distinct IDs and non-empty interface IDs.", nameof(keypoints));
        if (kind == ConstructionPartKind.Strut && (!strutLength.HasValue
            || !double.IsFinite(strutLength.Value) || strutLength.Value <= 0 || ports.Length < 2))
            throw new ArgumentException("A strut needs a positive length and at least two connection keypoints.", nameof(strutLength));
        if (kind != ConstructionPartKind.Strut && strutLength.HasValue)
            throw new ArgumentException("Only strut definitions may declare strut length.", nameof(strutLength));
        if (kind == ConstructionPartKind.Pattern)
        {
            if (patternDefinition is null)
                throw new ArgumentException("A manufactured pattern part requires an explicit pattern definition.", nameof(patternDefinition));
            if (patternDefinition.Scale != scale)
                throw new ArgumentException("Pattern definition scale must match its manufactured part scale.", nameof(patternDefinition));
            if (patternDefinition.Ports.Count != ports.Length
                || patternDefinition.Ports.Any(patternPort =>
                    !ports.Any(port => port.Id == patternPort.Id && port.InterfaceId == patternPort.InterfaceId)))
                throw new ArgumentException("Pattern definition ports must exactly match the manufactured part keypoint interfaces.", nameof(patternDefinition));
        }
        else if (patternDefinition is not null)
            throw new ArgumentException("Only pattern parts may carry a pattern definition.", nameof(patternDefinition));
        Id = id;
        Scale = scale;
        Kind = kind;
        Mass = mass;
        Keypoints = Array.AsReadOnly(ports);
        StrutLength = strutLength;
        PatternDefinition = patternDefinition;
    }

    public string Id { get; }
    public ConstructionScale Scale { get; }
    public ConstructionPartKind Kind { get; }
    public double Mass { get; }
    public IReadOnlyList<ConstructionKeypointPort> Keypoints { get; }
    public double? StrutLength { get; }
    public ConstructionPatternDefinition? PatternDefinition { get; }
}

public sealed record ConstructionKeypointPort(string Id, string InterfaceId);

public sealed record ConstructionPartInstance
{
    public ConstructionPartInstance(string id, ConstructionPartDefinition definition, ConstructionBounds3 bounds,
        IReadOnlyDictionary<string, ConstructionPoint3> keypointPositions)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Part instance ID is required.", nameof(id));
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(bounds);
        ArgumentNullException.ThrowIfNull(keypointPositions);
        if (!bounds.IsValid) throw new ArgumentException("Part bounds must be finite and ordered.", nameof(bounds));
        if (definition.Keypoints.Count != keypointPositions.Count
            || definition.Keypoints.Any(port => !keypointPositions.TryGetValue(port.Id, out var point) || !point.IsFinite))
            throw new ArgumentException("Instance keypoint positions must exactly match the definition's finite keypoints.", nameof(keypointPositions));
        if (keypointPositions.Values.Any(point => !bounds.Contains(point)))
            throw new ArgumentException("Every keypoint position must lie within its part instance bounds.", nameof(keypointPositions));
        Id = id;
        Definition = definition;
        Bounds = bounds;
        KeypointPositions = new SortedDictionary<string, ConstructionPoint3>(keypointPositions.ToDictionary(item => item.Key, item => item.Value), StringComparer.Ordinal);
    }

    public string Id { get; }
    public ConstructionPartDefinition Definition { get; }
    public ConstructionBounds3 Bounds { get; }
    public IReadOnlyDictionary<string, ConstructionPoint3> KeypointPositions { get; }
}

public sealed record ConstructionJoint(string Id, string PartAId, string KeypointAId,
    string PartBId, string KeypointBId, string InterfaceId);

/// <summary>
/// Deterministic assembly graph for player-built modular constructions. This owns
/// connection compatibility and maximum-envelope checks, not rendering or structural
/// certification. Physics remains responsible for physical evaluation.
/// </summary>
public sealed class ModularConstructionAssembly
{
    private readonly SortedDictionary<string, ConstructionPartInstance> _parts = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, ConstructionJoint> _joints = new(StringComparer.Ordinal);
    private readonly HashSet<(string PartId, string KeypointId)> _connectedKeypoints = new();

    public ModularConstructionAssembly(string id, ConstructionEnvelopeCube envelope)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Assembly ID is required.", nameof(id));
        ArgumentNullException.ThrowIfNull(envelope);
        Id = id;
        Envelope = envelope;
    }

    public string Id { get; }
    public ConstructionEnvelopeCube Envelope { get; }
    public IReadOnlyDictionary<string, ConstructionPartInstance> Parts => _parts;
    public IReadOnlyDictionary<string, ConstructionJoint> Joints => _joints;

    public void AddPart(ConstructionPartInstance part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (part.Definition.Scale != Envelope.Scale)
            throw new InvalidOperationException($"Part {part.Id} uses {part.Definition.Scale} scale; assembly {Id} requires {Envelope.Scale}.");
        if (!part.Bounds.IsContainedBy(Envelope))
            throw new InvalidOperationException($"Part {part.Id} exceeds assembly {Id}'s maximum construction envelope cube.");
        if (!_parts.TryAdd(part.Id, part))
            throw new InvalidOperationException($"Part instance {part.Id} is already in assembly {Id}.");
    }

    public ConstructionJoint Connect(string jointId, string partAId, string keypointAId,
        string partBId, string keypointBId)
    {
        if (string.IsNullOrWhiteSpace(jointId)) throw new ArgumentException("Joint ID is required.", nameof(jointId));
        if (partAId == partBId) throw new InvalidOperationException("A joint must connect two distinct part instances.");
        if (!_parts.TryGetValue(partAId, out var partA) || !_parts.TryGetValue(partBId, out var partB))
            throw new InvalidOperationException("Both parts must belong to the assembly before they can be connected.");
        var portA = partA.Definition.Keypoints.SingleOrDefault(port => port.Id == keypointAId)
            ?? throw new InvalidOperationException($"Part {partAId} has no keypoint {keypointAId}.");
        var portB = partB.Definition.Keypoints.SingleOrDefault(port => port.Id == keypointBId)
            ?? throw new InvalidOperationException($"Part {partBId} has no keypoint {keypointBId}.");
        if (!StringComparer.Ordinal.Equals(portA.InterfaceId, portB.InterfaceId))
            throw new InvalidOperationException($"Keypoints {partAId}/{keypointAId} and {partBId}/{keypointBId} have incompatible interfaces.");
        if (partA.KeypointPositions[keypointAId] != partB.KeypointPositions[keypointBId])
            throw new InvalidOperationException("Connected keypoints must occupy the same assembly-space position.");
        if (_connectedKeypoints.Contains((partAId, keypointAId)) || _connectedKeypoints.Contains((partBId, keypointBId)))
            throw new InvalidOperationException("A keypoint can participate in only one joint in this construction grammar version.");
        var joint = new ConstructionJoint(jointId, partAId, keypointAId, partBId, keypointBId, portA.InterfaceId);
        if (!_joints.TryAdd(jointId, joint)) throw new InvalidOperationException($"Joint {jointId} already exists.");
        _connectedKeypoints.Add((partAId, keypointAId));
        _connectedKeypoints.Add((partBId, keypointBId));
        return joint;
    }
}
