using ConstructorBots.GrammarAiIntegration;
using TheSingularityWorkshop.GrammarAi;

namespace ConstructorBots.Simulation.Tests;

internal static class GrammarAiConstructionAssertions
{
    public static void Run()
    {
        GrammarAiProtocolSnapshotAssertions.Run();
        ConstructionMaterialProtocolAssertions.Run();

        var snapshot = ConstructionMaterialProtocolCatalog.CreateSnapshot(
            "catalog-snapshot-42",
            ["metal.civilian", "concrete.military"]);
        var graph = CreateBridgeGraph(snapshot);
        var encoded = GrammarStructureProposalCodec.Serialize(graph);
        var decoded = GrammarStructureProposalCodec.Deserialize(
            encoded, ConstructionAuthoringGrammar.Definition, snapshot);
        if (decoded.Nodes.Count != graph.Nodes.Count || decoded.Relationships.Count != graph.Relationships.Count)
            throw new InvalidOperationException("FAIL: GrammarAi round-trip preserves the typed bridge graph and external material references.");

        var values = new[]
        {
            new ConstructionAuthoringValue(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
            new ConstructionAuthoringValue(2, ConstructionAuthoringField.DeckWidth, 6, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.PlayerEntered),
            new ConstructionAuthoringValue(6, ConstructionAuthoringField.MemberLength, 4, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ObservedContext),
            new ConstructionAuthoringValue(7, ConstructionAuthoringField.MemberLength, 4, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
            new ConstructionAuthoringValue(12, ConstructionAuthoringField.UniformLoad, 12, ConstructionAuthoringUnit.KilonewtonsPerMetre, ConstructionAuthoringProvenance.ModelProposed)
        };
        var proposal = ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded, values, snapshot);
        if (proposal.SnapshotId != "catalog-snapshot-42" || proposal.Structure.Nodes.Count != 10
            || proposal.Values.Count != 5
            || proposal.Values.Single(value => value.Field == ConstructionAuthoringField.SpanLength).Value != 24
            || proposal.Structure.Relationships.Count(item => item.ExternalReference is not null) != 2)
            throw new InvalidOperationException("FAIL: proposal binds typed SI values and ProtocolAi material references to the same request snapshot.");

        var restrictedSnapshot = ConstructionMaterialProtocolCatalog.CreateSnapshot(
            "catalog-snapshot-restricted",
            ["metal.civilian"]);
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode(
            "catalog-snapshot-restricted", encoded, values, restrictedSnapshot),
            "a material identity outside the request's exposed ProtocolAi vocabulary is rejected");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("different-snapshot", encoded, values, snapshot),
            "proposal and ProtocolAi resolver snapshot identities must match");

        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("", encoded, values),
            "snapshot identity is mandatory");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded,
            [new(999, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)], snapshot),
            "unknown node instance cannot receive a typed value");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded,
            [new(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.KilonewtonsPerMetre, ConstructionAuthoringProvenance.ModelProposed)], snapshot),
            "dimensionally incorrect units are rejected");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded,
            [
                new(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
                new(3, ConstructionAuthoringField.SpanLength, 25, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)
            ], snapshot),
            "duplicate sidecar fields are rejected");
        Throws<ArgumentOutOfRangeException>(() => ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded,
            [new(3, ConstructionAuthoringField.SpanLength, double.NaN, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)], snapshot),
            "non-finite scalar values are rejected");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded,
            [new(2, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)], snapshot),
            "a field cannot be attached to the wrong grammar node kind");
        Throws<ArgumentException>(() => GrammarStructureProposalCodec.Deserialize(
            encoded.Replace("\"gv\":1", "\"gv\":2", StringComparison.Ordinal),
            ConstructionAuthoringGrammar.Definition, snapshot),
            "stale GrammarAi schema versions are rejected");

        static void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }
    }

    private static GrammarStructureInstance CreateBridgeGraph(ConstructionProtocolSnapshot snapshot)
    {
        var metal = ConstructionMaterialProtocolCatalog.GetReference("metal.civilian");
        var concrete = ConstructionMaterialProtocolCatalog.GetReference("concrete.military");
        var nodes = new[]
        {
            new GrammarNodeInstance(1, ConstructionAuthoringGrammar.IntentNode),
            new GrammarNodeInstance(2, ConstructionAuthoringGrammar.BridgeDesignNode),
            new GrammarNodeInstance(3, ConstructionAuthoringGrammar.SpanNode),
            new GrammarNodeInstance(4, ConstructionAuthoringGrammar.SupportNode),
            new GrammarNodeInstance(5, ConstructionAuthoringGrammar.SupportNode),
            new GrammarNodeInstance(6, ConstructionAuthoringGrammar.MemberNode),
            new GrammarNodeInstance(7, ConstructionAuthoringGrammar.MemberNode),
            new GrammarNodeInstance(8, ConstructionAuthoringGrammar.ConnectionNode),
            new GrammarNodeInstance(9, ConstructionAuthoringGrammar.ConnectionNode),
            new GrammarNodeInstance(12, ConstructionAuthoringGrammar.EvaluationRequestNode)
        };
        var relationships = new[]
        {
            new GrammarRelationship(1, ConstructionAuthoringGrammar.IntentDesignSlot, 2),
            new GrammarRelationship(2, ConstructionAuthoringGrammar.DesignSpanSlot, 3),
            new GrammarRelationship(2, ConstructionAuthoringGrammar.DesignSupportSlot, 4),
            new GrammarRelationship(2, ConstructionAuthoringGrammar.DesignSupportSlot, 5),
            new GrammarRelationship(3, ConstructionAuthoringGrammar.SpanMemberSlot, 6),
            new GrammarRelationship(3, ConstructionAuthoringGrammar.SpanMemberSlot, 7),
            new GrammarRelationship(6, ConstructionAuthoringGrammar.MemberConnectionSlot, 8),
            new GrammarRelationship(6, ConstructionAuthoringGrammar.MemberConnectionSlot, 9),
            new GrammarRelationship(6, ConstructionAuthoringGrammar.MemberMaterialSlot,
                new GrammarProtocolReference(metal.ProtocolId, metal.SymbolId)),
            new GrammarRelationship(7, ConstructionAuthoringGrammar.MemberConnectionSlot, 8),
            new GrammarRelationship(7, ConstructionAuthoringGrammar.MemberConnectionSlot, 9),
            new GrammarRelationship(7, ConstructionAuthoringGrammar.MemberMaterialSlot,
                new GrammarProtocolReference(concrete.ProtocolId, concrete.SymbolId)),
            new GrammarRelationship(2, ConstructionAuthoringGrammar.DesignEvaluationSlot, 12)
        };
        return new GrammarStructureInstance(ConstructionAuthoringGrammar.Definition, nodes, relationships, snapshot);
    }
}
