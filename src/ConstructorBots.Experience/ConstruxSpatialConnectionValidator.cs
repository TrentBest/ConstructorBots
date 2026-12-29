using System.Numerics;

namespace ConstructorBots.Experience;

/// <summary>
/// A connector's local-space mating frame. The normal points out of the part.
/// Position and tolerance use the same authored construction-unit space.
/// </summary>
public sealed record ConstruxConnectorFrame(
    Vector3 LocalPosition,
    Vector3 LocalOutwardNormal,
    string Kind);

/// <summary>
/// World pose for a part. Rotation is applied X, then Y, then Z; scale is uniform
/// and explicit so the validator never infers physical size from rendered geometry.
/// </summary>
public sealed record ConstruxPartPose(
    Vector3 Position,
    Vector3 RotationDegrees,
    float UniformScale = 1f);

public sealed record ConstruxSpatialConnectionResult(
    bool IsValid,
    float Separation,
    float NormalDot,
    string Reason);

/// <summary>
/// Pure, deterministic mating-frame validation shared by desktop and VR adapters.
/// This is geometric design validation only; it does not claim structural capacity.
/// </summary>
public static class ConstruxSpatialConnectionValidator
{
    public const float DefaultPositionTolerance = 0.025f;
    public const float DefaultAngularToleranceDegrees = 5f;

    public static ConstruxSpatialConnectionResult Validate(
        ConstruxConnectorFrame first,
        ConstruxPartPose firstPose,
        ConstruxConnectorFrame second,
        ConstruxPartPose secondPose,
        bool connectorKindsCompatible,
        float positionTolerance = DefaultPositionTolerance,
        float angularToleranceDegrees = DefaultAngularToleranceDegrees)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(firstPose);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(secondPose);

        if (!connectorKindsCompatible)
            return Reject("Connector kinds are not compatible.");
        if (!IsFinite(firstPose.Position) || !IsFinite(secondPose.Position)
            || !IsFinite(firstPose.RotationDegrees) || !IsFinite(secondPose.RotationDegrees)
            || !float.IsFinite(firstPose.UniformScale) || !float.IsFinite(secondPose.UniformScale)
            || firstPose.UniformScale <= 0 || secondPose.UniformScale <= 0)
            return Reject("Part poses must contain finite positions, rotations, and positive scales.");
        if (!float.IsFinite(positionTolerance) || positionTolerance < 0
            || !float.IsFinite(angularToleranceDegrees)
            || angularToleranceDegrees < 0 || angularToleranceDegrees > 90)
            return Reject("Connection tolerances are outside their supported range.");
        if (!TryNormalize(first.LocalOutwardNormal, out var firstLocalNormal)
            || !TryNormalize(second.LocalOutwardNormal, out var secondLocalNormal))
            return Reject("Connector outward normals must be finite and non-zero.");
        if (!IsFinite(first.LocalPosition) || !IsFinite(second.LocalPosition))
            return Reject("Connector positions must be finite.");

        var firstPosition = TransformPoint(first.LocalPosition, firstPose);
        var secondPosition = TransformPoint(second.LocalPosition, secondPose);
        var firstNormal = TransformDirection(firstLocalNormal, firstPose);
        var secondNormal = TransformDirection(secondLocalNormal, secondPose);
        var separation = Vector3.Distance(firstPosition, secondPosition);
        var normalDot = Vector3.Dot(firstNormal, secondNormal);

        if (separation > positionTolerance)
            return new(false, separation, normalDot,
                $"Connector origins are {separation:0.####} units apart; tolerance is {positionTolerance:0.####}.");
        var opposingLimit = -MathF.Cos(angularToleranceDegrees * MathF.PI / 180f);
        if (normalDot > opposingLimit)
            return new(false, separation, normalDot,
                $"Connector faces are not opposing within {angularToleranceDegrees:0.##} degrees.");
        return new(true, separation, normalDot, "Connector frames are spatially aligned.");
    }

    /// <summary>
    /// Finds a deterministic 45-degree-grid pose for a candidate connector against a
    /// fixed connector. The candidate origin is solved from the two connector frames;
    /// callers must still validate every other edge in a multi-connection assembly.
    /// </summary>
    public static bool TrySolvePlacement(
        ConstruxConnectorFrame fixedConnector,
        ConstruxPartPose fixedPose,
        ConstruxConnectorFrame candidateConnector,
        float candidateUniformScale,
        out ConstruxPartPose? candidatePose,
        float angularToleranceDegrees = DefaultAngularToleranceDegrees)
    {
        ArgumentNullException.ThrowIfNull(fixedConnector);
        ArgumentNullException.ThrowIfNull(fixedPose);
        ArgumentNullException.ThrowIfNull(candidateConnector);
        candidatePose = null;

        if (!IsFinite(fixedPose.Position) || !IsFinite(fixedPose.RotationDegrees)
            || !float.IsFinite(fixedPose.UniformScale) || fixedPose.UniformScale <= 0
            || !float.IsFinite(candidateUniformScale) || candidateUniformScale <= 0
            || !IsFinite(fixedConnector.LocalPosition) || !IsFinite(candidateConnector.LocalPosition)
            || !TryNormalize(fixedConnector.LocalOutwardNormal, out var fixedNormal)
            || !TryNormalize(candidateConnector.LocalOutwardNormal, out var candidateNormal)
            || !float.IsFinite(angularToleranceDegrees)
            || angularToleranceDegrees < 0 || angularToleranceDegrees > 90)
            return false;

        var fixedWorldPosition = TransformPoint(fixedConnector.LocalPosition, fixedPose);
        var fixedWorldNormal = TransformDirection(fixedNormal, fixedPose);
        var opposingLimit = -MathF.Cos(angularToleranceDegrees * MathF.PI / 180f);
        for (var x = 0; x < 360; x += 45)
        for (var y = 0; y < 360; y += 45)
        for (var z = 0; z < 360; z += 45)
        {
            var rotation = new Vector3(x, y, z);
            var orientation = CreateRotation(rotation);
            var worldNormal = Vector3.Normalize(Vector3.Transform(candidateNormal, orientation));
            if (Vector3.Dot(fixedWorldNormal, worldNormal) > opposingLimit)
                continue;

            var candidateOffset = Vector3.Transform(
                candidateConnector.LocalPosition * candidateUniformScale, orientation);
            var origin = fixedWorldPosition - candidateOffset;
            var solved = new ConstruxPartPose(origin, rotation, candidateUniformScale);
            var check = Validate(
                fixedConnector, fixedPose, candidateConnector, solved,
                connectorKindsCompatible: true,
                angularToleranceDegrees: angularToleranceDegrees);
            if (!check.IsValid)
                continue;

            candidatePose = solved;
            return true;
        }

        return false;
    }

    private static Vector3 TransformPoint(Vector3 point, ConstruxPartPose pose) =>
        Vector3.Transform(point * pose.UniformScale, CreateRotation(pose.RotationDegrees)) + pose.Position;

    private static Vector3 TransformDirection(Vector3 direction, ConstruxPartPose pose) =>
        Vector3.Normalize(Vector3.Transform(direction, CreateRotation(pose.RotationDegrees)));

    private static Quaternion CreateRotation(Vector3 degrees)
    {
        var radians = MathF.PI / 180f;
        var x = Quaternion.CreateFromAxisAngle(Vector3.UnitX, degrees.X * radians);
        var y = Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees.Y * radians);
        var z = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, degrees.Z * radians);
        return Quaternion.Normalize(z * y * x);
    }

    private static bool TryNormalize(Vector3 value, out Vector3 normalized)
    {
        normalized = default;
        if (!IsFinite(value) || value.LengthSquared() < 1e-12f)
            return false;
        normalized = Vector3.Normalize(value);
        return true;
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);

    private static ConstruxSpatialConnectionResult Reject(string reason) =>
        new(false, float.PositiveInfinity, 1f, reason);
}
