using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace ConstructorBots.Experience;

/// <summary>
/// A host-neutral proposal for one bounded first-person movement step.
/// </summary>
/// <remarks>
/// The proposal preserves Physics-owned movement and support evidence. It does not
/// mutate the player session, commit an actor pose, or establish a dynamic grounded state.
/// </remarks>
public sealed class FirstPersonPhysicsResolution
{
    /// <summary>Gets the Physics-owned movement response and its explicit support classification.</summary>
    public SweptAabbTangentialSlideResult Movement { get; }

    /// <summary>
    /// Gets the bounds translated by the displacement Physics reports as achieved.
    /// This is a proposal, not an instruction to commit player state.
    /// </summary>
    public AxisAlignedBounds ProposedBounds { get; }

    /// <summary>Gets the geometric top-face support observation at the proposed bounds.</summary>
    public SweptAabbSupportObservation SupportObservation { get; }

    /// <summary>True when the requested movement was resolved within the Physics model's declared scope.</summary>
    public bool IsMovementSupported => Movement.IsSupported;

    /// <summary>True when a qualifying geometric support surface was observed; this is not a grounded-state claim.</summary>
    public bool HasGeometricSupportSurface => SupportObservation.IsSupported;

    internal FirstPersonPhysicsResolution(
        SweptAabbTangentialSlideResult movement,
        AxisAlignedBounds proposedBounds,
        SweptAabbSupportObservation supportObservation)
    {
        Movement = movement;
        ProposedBounds = proposedBounds;
        SupportObservation = supportObservation;
    }
}

/// <summary>
/// Adapts Physics-owned swept-AABB motion and top-face support observations for first-person hosts.
/// </summary>
/// <remarks>
/// Inputs and outputs use world-frame metres. The obstacle sequence is snapshotted once
/// for both movement and support queries. The host remains responsible for supplying a
/// coherent world snapshot, checking its revision, and deciding whether to commit the
/// proposed bounds. Unsupported Physics outcomes remain explicit and are never converted
/// into a successful movement or a grounded-state claim.
/// </remarks>
public static class FirstPersonPhysicsAdapter
{
    /// <summary>
    /// Resolves one requested translation with at most one planar slide and observes
    /// geometric support beneath the resulting proposed bounds.
    /// </summary>
    /// <param name="visitorBounds">The visitor's world-space AABB in metres.</param>
    /// <param name="requestedDisplacement">The requested world-space displacement in metres.</param>
    /// <param name="obstacles">The immutable static-obstacle snapshot for this step.</param>
    /// <param name="maximumSupportSeparationMetres">The caller's maximum vertical support gap in metres.</param>
    public static FirstPersonPhysicsResolution Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumSupportSeparationMetres)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        var snapshot = obstacles.ToArray();

        var movement = SweptAabbTangentialSlideResponse.Resolve(
            visitorBounds,
            requestedDisplacement,
            snapshot);

        var proposedBounds = Translate(visitorBounds, movement.AchievedDisplacement);
        var support = SweptAabbSupportQuery.Observe(
            proposedBounds,
            snapshot,
            maximumSupportSeparationMetres);

        return new FirstPersonPhysicsResolution(movement, proposedBounds, support);
    }

    private static AxisAlignedBounds Translate(AxisAlignedBounds bounds, Vector3d displacement) =>
        new(
            bounds.Min.X + displacement.X,
            bounds.Min.Y + displacement.Y,
            bounds.Min.Z + displacement.Z,
            bounds.Max.X + displacement.X,
            bounds.Max.Y + displacement.Y,
            bounds.Max.Z + displacement.Z);
}


/// <summary>
/// Immutable, revisioned static world supplied by a first-person host for one physics step.
/// </summary>
/// <remarks>
/// Obstacles are world-frame AABBs in metres. Logical tick is supplied by the host and is
/// independent of render-frame timing. The snapshot carries identity and provenance because
/// the Physics adapter intentionally does not own or mutate the host's world.
/// </remarks>
public sealed class FirstPersonPhysicsWorldSnapshot
{
    /// <summary>Gets the stable identity of the authored world snapshot.</summary>
    public string WorldSnapshotId { get; }

    /// <summary>Gets the monotonically increasing revision of the obstacle world.</summary>
    public long WorldRevision { get; }

    /// <summary>Gets the explicit world coordinate-frame identity.</summary>
    public string CoordinateFrameId { get; }

    /// <summary>Gets the world length unit; first-person Physics inputs require metres.</summary>
    public string LengthUnitId { get; }

    /// <summary>Gets the host-owned logical tick for this observation.</summary>
    public long LogicalTick { get; }

    /// <summary>Gets the immutable, ordinally ordered static obstacle snapshot.</summary>
    public IReadOnlyList<StaticAabbObstacle> Obstacles { get; }

    public FirstPersonPhysicsWorldSnapshot(
        string worldSnapshotId,
        long worldRevision,
        string coordinateFrameId,
        string lengthUnitId,
        long logicalTick,
        IEnumerable<StaticAabbObstacle> obstacles)
    {
        if (string.IsNullOrWhiteSpace(worldSnapshotId))
            throw new ArgumentException("A stable world snapshot identity is required.", nameof(worldSnapshotId));
        if (worldRevision <= 0)
            throw new ArgumentOutOfRangeException(nameof(worldRevision), "World revisions must be positive.");
        if (string.IsNullOrWhiteSpace(coordinateFrameId))
            throw new ArgumentException("An explicit coordinate-frame identity is required.", nameof(coordinateFrameId));
        if (!string.Equals(lengthUnitId, "metre", StringComparison.Ordinal))
            throw new ArgumentException("First-person Physics world snapshots must use SI metres.", nameof(lengthUnitId));
        if (logicalTick < 0)
            throw new ArgumentOutOfRangeException(nameof(logicalTick));
        ArgumentNullException.ThrowIfNull(obstacles);

        var supplied = obstacles.ToArray();
        if (supplied.Length == 0)
            throw new ArgumentException("A static world snapshot must include at least one obstacle or support surface.", nameof(obstacles));
        if (supplied.Any(obstacle => obstacle is null))
            throw new ArgumentException("Static world snapshots cannot contain null obstacles.", nameof(obstacles));
        var snapshot = supplied
            .OrderBy(obstacle => obstacle.ObstacleId, StringComparer.Ordinal)
            .ToArray();
        if (snapshot.Select(obstacle => obstacle.ObstacleId).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Static obstacle identities must be unique within a world revision.", nameof(obstacles));

        WorldSnapshotId = worldSnapshotId;
        WorldRevision = worldRevision;
        CoordinateFrameId = coordinateFrameId;
        LengthUnitId = lengthUnitId;
        LogicalTick = logicalTick;
        Obstacles = Array.AsReadOnly(snapshot);
    }
}

/// <summary>
/// One host-committed first-person Physics observation, retaining world and logical-time provenance.
/// </summary>
/// <remarks>
/// Support is geometric top-face evidence only; it is deliberately not named or exposed as grounded state.
/// </remarks>
public sealed record FirstPersonPhysicsObservation(
    string WorldSnapshotId,
    long WorldRevision,
    long LogicalTick,
    string CoordinateFrameId,
    string LengthUnitId,
    SweptAabbTangentialSlideStatus MovementStatus,
    bool MovementSupported,
    Vector3d RequestedDisplacement,
    Vector3d AchievedDisplacement,
    SweptAabbSupportStatus SupportStatus,
    bool HasGeometricSupportSurface,
    IReadOnlyList<string> ContactObstacleIds,
    IReadOnlyList<string> SupportingObstacleIds,
    double? SupportGapMetres,
    bool WorldRevisionAccepted);
