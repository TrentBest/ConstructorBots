using ConstructorBots.Simulation;
using TheSingularityWorkshop.ProtocolAi;

namespace ConstructorBots.GrammarAiIntegration;

/// <summary>
/// ConstructorBots-owned stable ProtocolAi vocabulary for the nine foundational material
/// identities. IDs are owned here, not by GrammarAi or ProtocolAi. Existing identities must
/// never be renumbered or have their meaning changed.
/// </summary>
public static class ConstructionMaterialProtocolCatalog
{
    public const ulong ProtocolId = 0x43424F54534D4154;

    private static readonly IReadOnlyDictionary<string, ulong> SymbolIds =
        new Dictionary<string, ulong>(StringComparer.Ordinal)
        {
            ["metal.civilian"] = 1,
            ["metal.military"] = 2,
            ["metal.heavy-armour"] = 3,
            ["concrete.civilian"] = 4,
            ["concrete.military"] = 5,
            ["concrete.heavy-armour"] = 6,
            ["plastic.civilian"] = 7,
            ["plastic.military"] = 8,
            ["plastic.heavy-armour"] = 9
        };

    /// <summary>Builds the immutable, versioned-by-source material vocabulary definition.</summary>
    public static ProtocolDefinition CreateDefinition()
    {
        var builder = new ProtocolBuilder(ProtocolId, "ConstructorBots.ConstructionMaterials");
        foreach (var pair in SymbolIds.OrderBy(pair => pair.Value))
        {
            var material = ConstructionMaterialCatalog.Get(pair.Key);
            var name = $"{material.Family}{material.Grade}";
            builder.Define(pair.Value, name, material.Id);
        }

        return builder.Build();
    }

    /// <summary>Returns the stable ProtocolAi reference for a known material catalog identity.</summary>
    public static ProtocolReference GetReference(string materialId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(materialId);
        return SymbolIds.TryGetValue(materialId, out var symbolId)
            ? new ProtocolReference(ProtocolId, symbolId)
            : throw new KeyNotFoundException($"Unknown construction material protocol identity '{materialId}'.");
    }

    /// <summary>Returns all nine stable material references in deterministic catalog order.</summary>
    public static IReadOnlyList<ProtocolReference> GetAllReferences() =>
        Array.AsReadOnly(SymbolIds.OrderBy(pair => pair.Value)
            .Select(pair => new ProtocolReference(ProtocolId, pair.Value)).ToArray());

    /// <summary>
    /// Creates a request-scoped resolver exposing only the material identities selected by
    /// the host for this model request.
    /// </summary>
    public static ConstructionProtocolSnapshot CreateSnapshot(
        string snapshotId,
        IEnumerable<string> exposedMaterialIds)
    {
        ArgumentNullException.ThrowIfNull(exposedMaterialIds);
        var references = exposedMaterialIds.Select(GetReference).ToArray();
        return new ConstructionProtocolSnapshot(snapshotId, [CreateDefinition()], references);
    }
}
