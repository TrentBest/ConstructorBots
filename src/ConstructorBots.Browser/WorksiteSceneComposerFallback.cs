#if !WORKSHOP_VISUALIZE_SOURCE
using ConstructorBots.Experience;

namespace ConstructorBots.VisualizeIntegration;

/// <summary>Standalone-build marker; the Pages composition supplies the sibling Renderer/Visualize source adapter.</summary>
public static class FabricationYardSceneComposer
{
    public static string Export(FabricationYardSnapshot yard, long sceneRevision, PlayerNavigationSnapshot player) =>
        throw new InvalidOperationException("The Renderer → Visualize source integration is not composed in this standalone build.");
}
#endif
