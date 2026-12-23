using ConstructorBots.GrammarAiIntegration;
using TheSingularityWorkshop.GrammarAi;

namespace ConstructorBots.Simulation.Tests;

internal static class ConstructionMaterialProtocolAssertions
{
    public static void Run()
    {
        var definition = ConstructionMaterialProtocolCatalog.CreateDefinition();
        if (definition.Id != ConstructionMaterialProtocolCatalog.ProtocolId
            || definition.Symbols.Count != ConstructionMaterialCatalog.All.Count
            || definition.Symbols.Count != 9)
            throw new InvalidOperationException("FAIL: the ProtocolAi material vocabulary contains exactly the nine foundational catalog identities.");

        foreach (var symbol in definition.Symbols)
        {
            var material = ConstructionMaterialCatalog.Get(symbol.Value);
            var reference = ConstructionMaterialProtocolCatalog.GetReference(material.Id);
            if (reference.ProtocolId != definition.Id || reference.SymbolId != symbol.Id)
                throw new InvalidOperationException($"FAIL: material '{material.Id}' retains its stable qualified ProtocolAi identity.");
        }

        var schemaSlot = ConstructionAuthoringGrammar.Definition.Slots
            .Single(slot => slot.Id == ConstructionAuthoringGrammar.MemberMaterialSlot);
        if (schemaSlot.Target.Kind != GrammarSlotTargetKind.ExternalProtocolCategory
            || schemaSlot.TargetProtocolCategoryId != ConstructionMaterialProtocolCatalog.ProtocolId)
            throw new InvalidOperationException("FAIL: bridge member material slot targets the ProtocolAi-owned material category.");

        var snapshot = ConstructionMaterialProtocolCatalog.CreateSnapshot(
            "material-catalog-test",
            ["metal.civilian"]);
        Equal(GrammarExternalReferenceStatus.ResolvedAndExposed,
            snapshot.Resolve(new GrammarProtocolReference(
                ConstructionMaterialProtocolCatalog.GetReference("metal.civilian").ProtocolId,
                ConstructionMaterialProtocolCatalog.GetReference("metal.civilian").SymbolId)),
            "selected material identity resolves");
        var hidden = ConstructionMaterialProtocolCatalog.GetReference("plastic.heavy-armour");
        Equal(GrammarExternalReferenceStatus.NotExposed,
            snapshot.Resolve(new GrammarProtocolReference(hidden.ProtocolId, hidden.SymbolId)),
            "known but unselected material identity remains unavailable to the model");

        Throws<KeyNotFoundException>(() => ConstructionMaterialProtocolCatalog.GetReference("material.not-real"),
            "unknown material IDs cannot be converted into ProtocolAi references");

        static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException($"FAIL: {message}; expected '{expected}', got '{actual}'.");
        }

        static void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }
    }
}
