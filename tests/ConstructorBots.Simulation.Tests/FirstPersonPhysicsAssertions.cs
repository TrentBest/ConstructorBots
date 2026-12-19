using ConstructorBots.Experience;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace ConstructorBots.Simulation.Tests;

public static class FirstPersonPhysicsAssertions
{
    public static void Run()
    {
        var visitor = new AxisAlignedBounds(-0.25d, 0d, -0.25d, 0.25d, 1.8d, 0.25d);
        var floor = new StaticAabbObstacle(
            "floor",
            new AxisAlignedBounds(-10d, -1d, -10d, 10d, 0d, 10d));
        var wall = new StaticAabbObstacle(
            "wall",
            new AxisAlignedBounds(1d, 0d, -2d, 1.5d, 3d, 2d));

        var slide = FirstPersonPhysicsAdapter.Resolve(
            visitor,
            new Vector3d(2d, 0d, 1d),
            [floor, wall],
            maximumSupportSeparationMetres: 0.05d);

        Require(slide.Movement.Status == SweptAabbTangentialSlideStatus.SlidAlongSinglePlane,
            "a single wall contact preserves the tangential continuation");
        Require(slide.IsMovementSupported
            && Near(slide.ProposedBounds.Min.X, 0.5d)
            && Near(slide.ProposedBounds.Min.Z, 0.75d),
            "the adapter proposes only the Physics-reported achieved displacement");
        Require(slide.HasGeometricSupportSurface
            && slide.SupportObservation.SupportingObstacleIds.SequenceEqual(["floor"]),
            "the adapter preserves a geometric top-face support observation without claiming dynamic grounding");

        var secondaryObstacle = new StaticAabbObstacle(
            "secondary-wall",
            new AxisAlignedBounds(0.5d, 0d, 0.75d, 0.65d, 3d, 1.2d));
        var secondaryImpact = FirstPersonPhysicsAdapter.Resolve(
            visitor,
            new Vector3d(2d, 0d, 1d),
            [floor, wall, secondaryObstacle],
            maximumSupportSeparationMetres: 0.05d);
        Require(secondaryImpact.Movement.Status == SweptAabbTangentialSlideStatus.UnsupportedSecondaryImpact
            && !secondaryImpact.IsMovementSupported,
            "a second obstacle on the tangent leg remains explicitly unsupported");
        Require(Near(secondaryImpact.Movement.AchievedDisplacement.X, 0.75d)
            && Near(secondaryImpact.Movement.AchievedDisplacement.Z, 0.375d),
            "the unsupported tangent leg reports only its safe first-contact segment");

        var clear = FirstPersonPhysicsAdapter.Resolve(
            visitor,
            new Vector3d(0d, 0d, -1d),
            [],
            maximumSupportSeparationMetres: 0d);
        Require(clear.Movement.Status == SweptAabbTangentialSlideStatus.Completed
            && Near(clear.ProposedBounds.Min.Z, -1.25d),
            "clear motion is proposed in full when the Physics query reports no collision");
        Require(clear.SupportObservation.Status == SweptAabbSupportStatus.UnsupportedNoSupport,
            "absence of a support surface remains explicit instead of defaulting to grounded");

        var embedded = new StaticAabbObstacle(
            "embedded",
            new AxisAlignedBounds(-0.1d, 0.5d, -0.1d, 0.1d, 1.2d, 0.1d));
        var overlap = FirstPersonPhysicsAdapter.Resolve(
            visitor,
            new Vector3d(1d, 0d, 0d),
            [floor, embedded],
            maximumSupportSeparationMetres: 0.05d);
        Require(overlap.Movement.Status == SweptAabbTangentialSlideStatus.UnsupportedInitialOverlap
            && overlap.Movement.AchievedDisplacement == Vector3d.Zero,
            "initial overlap remains an explicit unsupported movement result");
        Require(overlap.SupportObservation.Status == SweptAabbSupportStatus.UnsupportedInitialOverlap,
            "initial overlap cannot be hidden by a nearby floor support observation");
    }

    private static bool Near(double left, double right) => Math.Abs(left - right) <= 1e-9d;

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"FAIL: {message}");
    }
}
