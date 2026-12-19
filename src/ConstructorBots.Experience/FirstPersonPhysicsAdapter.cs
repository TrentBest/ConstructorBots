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
