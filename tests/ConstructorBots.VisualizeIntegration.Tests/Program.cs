using System.Numerics;
using ConstructorBots.Experience;
using ConstructorBots.VisualizeIntegration;
using TheSingularityWorkshop.Renderer;
using TheSingularityWorkshop.Renderer.VisualizeAdapter;
using TheSingularityWorkshop.Visualize.GPU;

using var session = new FabricationYardSession();
var yard = session.Snapshot();
var scene = FabricationYardSceneComposer.CreateRenderScene(yard, sceneRevision: 1);

Require(scene.SceneSnapshot.Entities.Count > 0, "The Simulation snapshot must produce Worksite render entities.");
Require(scene.SceneSnapshot.SourceId == "constructorbots.fabrication-yard.experience-projection",
    "The render source must remain a consumer projection, not a canonical Experience identity.");

var adapter = new RendererFrameAdapter();
var left = adapter.AdaptSnapshot(scene.SceneSnapshot, CreateView(-0.032f), "quest2.left", observerRevision: 1);
var right = adapter.AdaptSnapshot(scene.SceneSnapshot, CreateView(0.032f), "quest2.right", observerRevision: 1);

Require(left.HasSourceProvenance && right.HasSourceProvenance, "Both eye frames must retain Renderer source provenance.");
Require(left.HasObserverProvenance && right.HasObserverProvenance, "Both eye frames must retain observer provenance.");
Require(left.ObserverId == "quest2.left" && right.ObserverId == "quest2.right",
    "Each eye frame must retain its own observer identity.");
Require(left.ObserverRevision == 1 && right.ObserverRevision == 1,
    "Each eye frame must retain the supplied observer revision.");

var leftPlan = VisualizerFrameResourcePlanner.Plan(left.Frame, scene.Resources);
var rightPlan = VisualizerFrameResourcePlanner.Plan(right.Frame, scene.Resources);
var leftWorkload = VisualizerFrameWorkloadEncoder.Encode(leftPlan);
var rightWorkload = VisualizerFrameWorkloadEncoder.Encode(rightPlan);

Require(leftPlan.Draws.Count > 0 && rightPlan.Draws.Count > 0, "Both eyes must resolve at least one ordered draw.");
Require(leftWorkload.Draws.Count == leftPlan.Draws.Count, "The left packed workload must preserve every draw.");
Require(rightWorkload.Draws.Count == rightPlan.Draws.Count, "The right packed workload must preserve every draw.");
Require(leftWorkload.Vertices.Length > 0 && leftWorkload.Indices.Length > 0 && leftWorkload.Instances.Length > 0,
    "The left workload must contain packed geometry, indices, and instances.");
Require(rightWorkload.Vertices.Length > 0 && rightWorkload.Indices.Length > 0 && rightWorkload.Instances.Length > 0,
    "The right workload must contain packed geometry, indices, and instances.");

Console.WriteLine(
    $"PASS: Worksite entities={scene.SceneSnapshot.Entities.Count}; " +
    $"left/right draws={leftWorkload.Draws.Count}/{rightWorkload.Draws.Count}; " +
    $"vertices={leftWorkload.Vertices.Length} bytes; indices={leftWorkload.Indices.Length} bytes; " +
    $"instances={leftWorkload.Instances.Length} bytes; source={left.SourceId}; " +
    $"observers={left.ObserverId}/{right.ObserverId}.");

static RenderView CreateView(float eyeOffsetX)
{
    var position = new Vector3(eyeOffsetX, 1.65f, 5f);
    var target = new Vector3(eyeOffsetX, 1.5f, -5f);
    return new RenderView(
        position,
        Matrix4x4.CreateLookAt(position, target, Vector3.UnitY),
        Matrix4x4.CreatePerspectiveFieldOfView(95f * MathF.PI / 180f, 1f, 0.05f, 200f));
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
