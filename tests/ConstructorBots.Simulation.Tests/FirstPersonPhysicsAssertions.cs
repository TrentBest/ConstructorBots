using System.Text.Json;
using ConstructorBots.Experience;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_UserIO;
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

        var worksiteWorld = WorksiteSceneLayout.CreatePhysicsWorldSnapshot(logicalTick: 1);
        Require(worksiteWorld.WorldSnapshotId == WorksiteSceneLayout.WorldSnapshotId
            && worksiteWorld.WorldRevision == 5
            && worksiteWorld.CoordinateFrameId == WorksiteSceneLayout.CoordinateFrameId
            && worksiteWorld.LengthUnitId == "metre",
            "the authored worksite layout must provide explicit revision, frame, and SI unit provenance");
        Require(worksiteWorld.Obstacles.Any(item => item.ObstacleId == "fabrication-site")
            && worksiteWorld.Obstacles.Any(item => item.ObstacleId == "bot-workcell")
            && worksiteWorld.Obstacles.Any(item => item.ObstacleId == "worksite.floor"),
            "the same authored worksite layout must supply static obstacles and a floor support surface");

        var hallObjects = WorksiteSceneLayout.Objects
            .Where(item => item.Id.StartsWith("assembly-hall-frame-", StringComparison.Ordinal))
            .ToArray();
        Require(!WorksiteSceneLayout.Objects.Any(item => item.Id == "distant-assembly-hall")
            && hallObjects.Count(item => item.Id.EndsWith("-column", StringComparison.Ordinal)) == 10
            && hallObjects.Count(item => item.Id.EndsWith("-roof-truss", StringComparison.Ordinal)) == 5
            && hallObjects.Where(item => item.Id.EndsWith("-column", StringComparison.Ordinal)).All(item => item.BlocksMovement)
            && hallObjects.Where(item => item.Id.EndsWith("-roof-truss", StringComparison.Ordinal)).All(item => !item.BlocksMovement),
            "the assembly hall must use discrete Physics-blocking posts and render-only open roof trusses, never a monolithic invisible wall");
        var purlins = WorksiteSceneLayout.Objects
            .Where(item => item.Id.StartsWith("assembly-hall-purlin-", StringComparison.Ordinal))
            .OrderBy(item => item.EntityId)
            .ToArray();
        Require(purlins.Length == 5
            && purlins.Select(item => item.EntityId).SequenceEqual([136UL, 137UL, 138UL, 139UL, 140UL])
            && purlins.All(item => item.MaterialRole == WorksiteSceneMaterialRole.Steel
                && item.SizeX == 24d
                && !item.BlocksMovement)
            && purlins.Select(item => item.SemanticRole).SequenceEqual([
                "worksite.campus.assembly-hall.purlin.west-eave",
                "worksite.campus.assembly-hall.purlin.west-slope",
                "worksite.campus.assembly-hall.purlin.ridge",
                "worksite.campus.assembly-hall.purlin.east-slope",
                "worksite.campus.assembly-hall.purlin.east-eave"
            ]),
            "the assembly hall must expose five stable, 24-metre steel purlin runs as render-only semantic members");
        var hallVisitor = new AxisAlignedBounds(101.7d, 0d, -42.3d, 102.3d, 1.8d, -41.7d);
        var hallWalk = FirstPersonPhysicsAdapter.Resolve(
            hallVisitor,
            new Vector3d(20d, 0d, 0d),
            worksiteWorld.Obstacles,
            maximumSupportSeparationMetres: 0.05d);
        Require(hallWalk.Movement.Status == SweptAabbTangentialSlideStatus.Completed
            && Near(hallWalk.Movement.AchievedDisplacement.X, 20d)
            && hallWalk.IsMovementSupported,
            "a visitor must traverse the assembly hall's central aisle without colliding with invisible structure");

        var sceneEntityIds = WorksiteSceneLayout.Objects.Select(item => item.EntityId).ToArray();
        var reservedProjectionEntityIds = new HashSet<ulong>(
            [20UL, 21UL, 22UL, 23UL, 30UL, 40UL, 41UL, 42UL, 43UL, 44UL, 45UL, 46UL,
             47UL, 48UL, 49UL, 50UL, 51UL, 52UL, 53UL, 54UL, 55UL, 56UL, 57UL, 58UL, 59UL]);
        Require(sceneEntityIds.Distinct().Count() == sceneEntityIds.Length
            && !sceneEntityIds.Any(reservedProjectionEntityIds.Contains),
            "authored campus fixtures must have unique Renderer entity IDs outside the live vehicle, second-lane, bot, and output projection ranges");

        var tunnelObjects = WorksiteSceneLayout.Objects
            .Where(item => item.Id.StartsWith("tunnel-interior-", StringComparison.Ordinal))
            .ToDictionary(item => item.Id, StringComparer.Ordinal);
        Require(tunnelObjects.Count == 4
            && tunnelObjects["tunnel-interior-west-wall"].BlocksMovement
            && tunnelObjects["tunnel-interior-east-wall"].BlocksMovement
            && !tunnelObjects["tunnel-interior-roof"].BlocksMovement
            && tunnelObjects["tunnel-interior-end-wall"].BlocksMovement,
            "the tunnel must have Physics-blocking side/end walls and a render-only roof");
        var tunnelVisitor = new AxisAlignedBounds(-42.3d, 0d, -20.3d, -41.7d, 1.8d, -19.7d);
        var tunnelWalk = FirstPersonPhysicsAdapter.Resolve(
            tunnelVisitor,
            new Vector3d(0d, 0d, -35d),
            worksiteWorld.Obstacles,
            maximumSupportSeparationMetres: 0.05d);
        Require(tunnelWalk.Movement.Status == SweptAabbTangentialSlideStatus.Completed
            && Near(tunnelWalk.Movement.AchievedDisplacement.Z, -35d)
            && tunnelWalk.IsMovementSupported,
            "a visitor must be able to walk from outside the portal through the full tunnel corridor without roof collision");
        var tunnelSideVisitor = new AxisAlignedBounds(-42.3d, 0d, -40.3d, -41.7d, 1.8d, -39.7d);
        var tunnelSideContact = FirstPersonPhysicsAdapter.Resolve(
            tunnelSideVisitor,
            new Vector3d(-10d, 0d, 0d),
            worksiteWorld.Obstacles,
            maximumSupportSeparationMetres: 0.05d);
        Require(tunnelSideContact.Movement.Status == SweptAabbTangentialSlideStatus.StoppedAtImpact
            && tunnelSideContact.Movement.AchievedDisplacement.X > -10d,
            "the tunnel sidewall must prevent a visitor from leaving the corridor laterally");

        using var player = new FirstPersonPlayerSession("Physics acceptance visitor", movementSpeed: 5d);
        var movement = new SemanticInteraction(
            new SemanticIntent(FirstPersonPlayerSession.MoveIntent),
            new InteractionContext(Guid.NewGuid(), ParticipantId: "physics-acceptance"),
            new SemanticObservation("physics-acceptance.move", DateTimeOffset.UtcNow, "test", Confidence: 1d),
            new SemanticExpression("move.axis", DateTimeOffset.UtcNow, "test"),
            new SemanticPayload(
                "application/json",
                FirstPersonPlayerSession.MovePayloadSchema,
                JsonSerializer.SerializeToUtf8Bytes(new { Forward = 0d, Strafe = 1d })));
        Require(player.ApplyInteraction(movement).Kind == FeedbackKind.Accepted,
            "the player session must accept semantic movement before Physics resolution");

        var testWorld = new FirstPersonPhysicsWorldSnapshot(
            "first-person-physics-acceptance",
            1,
            "test.y-up.v1",
            "metre",
            1,
            [
                floor,
                new StaticAabbObstacle("wall", new AxisAlignedBounds(1d, 0d, -2d, 1.5d, 3d, 2d))
            ]);
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var contactPose = player.AdvanceFrame(0.25d, testWorld);
        Require(contactPose.X > 0.69d && contactPose.X < 0.71d,
            "the player session must commit only the Physics-reported first-contact displacement");
        Require(player.LastPhysicsObservation is
            {
                MovementStatus: SweptAabbTangentialSlideStatus.StoppedAtImpact,
                SupportStatus: SweptAabbSupportStatus.Supported,
                WorldRevisionAccepted: true
            } observation
            && observation.ContactObstacleIds.Contains("wall", StringComparer.Ordinal)
            && observation.SupportingObstacleIds.Contains("floor", StringComparer.Ordinal),
            "the committed pose must retain contact, support, world revision, and logical tick evidence");

        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var blockedPose = player.AdvanceFrame(0.25d,
            new FirstPersonPhysicsWorldSnapshot(
                "first-person-physics-acceptance", 1, "test.y-up.v1", "metre", 2, [floor, testWorld.Obstacles[1]]));
        Require(Near(blockedPose.X, contactPose.X),
            "continued input into a wall must not move the player through the obstacle");

        var overlappingRevision = new FirstPersonPhysicsWorldSnapshot(
            "first-person-physics-acceptance",
            2,
            "test.y-up.v1",
            "metre",
            3,
            [
                floor,
                new StaticAabbObstacle("new-overlap", new AxisAlignedBounds(0.5d, 0d, -1d, 1.1d, 2d, 1d))
            ]);
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var rejectedRevisionPose = player.AdvanceFrame(0d, overlappingRevision);
        Require(Near(rejectedRevisionPose.X, contactPose.X)
            && player.LastPhysicsObservation is { WorldRevisionAccepted: false },
            "a new world revision that overlaps the current actor must be rejected without committing movement");

        var staleTickRejected = false;
        try
        {
            _ = player.AdvanceFrame(0d,
                new FirstPersonPhysicsWorldSnapshot(
                    "first-person-physics-acceptance", 1, "test.y-up.v1", "metre", 3, [floor, testWorld.Obstacles[1]]));
        }
        catch (InvalidOperationException)
        {
            staleTickRejected = true;
        }
        Require(staleTickRejected, "a repeated logical tick must be rejected as stale Physics evidence");
    }

    private static bool Near(double left, double right) => Math.Abs(left - right) <= 1e-9d;

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"FAIL: {message}");
    }
}
