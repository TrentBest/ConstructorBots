using ConstructorBots.GrammarAiIntegration;
using TheSingularityWorkshop.GrammarAi;

namespace ConstructorBots.Simulation.Tests;

internal static class GrammarAiConstructionAssertions
{
    public static void Run()
    {
        var graph = CreateBridgeGraph();
        var encoded = GrammarStructureProposalCodec.Serialize(graph);
        var decoded = GrammarStructureProposalCodec.Deserialize(encoded, ConstructionAuthoringGrammar.Definition);
        if (decoded.Nodes.Count != graph.Nodes.Count || decoded.Relationships.Count != graph.Relationships.Count)
            throw new InvalidOperationException("FAIL: GrammarAi round-trip preserves the typed bridge graph.");

        var values = new[]
        {
            new ConstructionAuthoringValue(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
            new ConstructionAuthoringValue(2, ConstructionAuthoringField.DeckWidth, 6, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.PlayerEntered),
            new ConstructionAuthoringValue(11, ConstructionAuthoringField.MemberLength, 4, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ObservedContext),
            new ConstructionAuthoringValue(12, ConstructionAuthoringField.MemberLength, 4, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
            new ConstructionAuthoringValue(13, ConstructionAuthoringField.UniformLoad, 12, ConstructionAuthoringUnit.KilonewtonsPerMetre, ConstructionAuthoringProvenance.ModelProposed)
        };
        var proposal = ConstructionAuthoringProposal.Decode("catalog-snapshot-42", encoded, values);
        if (proposal.SnapshotId != "catalog-snapshot-42" || proposal.Structure.Nodes.Count != 13
            || proposal.Values.Count != 5
            || proposal.Values.Single(value => value.Field == ConstructionAuthoringField.SpanLength).Value != 24)
            throw new InvalidOperationException("FAIL: proposal binds typed SI values to the GrammarAi graph and request snapshot.");

        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("", encoded, values),
            "snapshot identity is mandatory");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("snapshot", encoded,
            [new(999, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)]),
            "unknown node instance cannot receive a typed value");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("snapshot", encoded,
            [new(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.KilonewtonsPerMetre, ConstructionAuthoringProvenance.ModelProposed)]),
            "dimensionally incorrect units are rejected");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("snapshot", encoded,
            [
                new(3, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed),
                new(3, ConstructionAuthoringField.SpanLength, 25, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)
            ]),
            "duplicate sidecar fields are rejected");
        Throws<ArgumentOutOfRangeException>(() => ConstructionAuthoringProposal.Decode("snapshot", encoded,
            [new(3, ConstructionAuthoringField.SpanLength, double.NaN, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)]),
            "non-finite scalar values are rejected");
        Throws<ArgumentException>(() => ConstructionAuthoringProposal.Decode("snapshot", encoded,
            [new(2, ConstructionAuthoringField.SpanLength, 24, ConstructionAuthoringUnit.Metres, ConstructionAuthoringProvenance.ModelProposed)]),
            "a field cannot be attached to the wrong grammar node kind");
        Throws<ArgumentException>(() => GrammarStructureProposalCodec.Deserialize(
            encoded.Replace("\"gv\":1", "\"gv\":2", StringComparison.Ordinal),
            ConstructionAuthoringGrammar.Definition),
            "stale GrammarAi schema versions are rejected");

        static void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }
    }

    private static GrammarStructureInstance CreateBridgeGraph()
    {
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
            new GrammarNodeInstance(10, ConstructionAuthoringGrammar.MaterialSelectionNode),
            new GrammarNodeInstance(11, ConstructionAuthoringGrammar.MemberNode),
            new GrammarNodeInstance(12, ConstructionAuthoringGrammar.MemberNode),
            new GrammarNodeInstance(13, ConstructionAuthoringGrammar.EvaluationRequestNode)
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
            new GrammarRelationship(6, ConstructionAuthoringGrammar.MemberMaterialSlot, 10),
            new GrammarRelationship(3, ConstructionAuthoringGrammar.SpanMemberSlot, 11),
            new GrammarRelationship(3, ConstructionAuthoringGrammar.SpanMemberSlot, 12),
            new GrammarRelationship(11, ConstructionAuthoringGrammar.MemberConnectionSlot, 8),
            new GrammarRelationship(11, ConstructionAuthoringGrammar.MemberConnectionSlot, 9),
            new GrammarRelationship(11, ConstructionAuthoringGrammar.MemberMaterialSlot, 10),
            new GrammarRelationship(2, ConstructionAuthoringGrammar.DesignEvaluationSlot, 13)
        };
        return new GrammarStructureInstance(ConstructionAuthoringGrammar.Definition, nodes, relationships);
    }
}
