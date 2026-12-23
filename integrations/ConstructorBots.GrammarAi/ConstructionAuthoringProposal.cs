using TheSingularityWorkshop.GrammarAi;

namespace ConstructorBots.GrammarAiIntegration;

/// <summary>
/// GrammarAi-owned structural schema for a proposed bridge. These IDs are local to this
/// schema; they are not ProtocolAi identities and carry no domain authority.
/// </summary>
public static class ConstructionAuthoringGrammar
{
    public const ulong DefinitionId = 0x43424F5453425247;
    public const uint DefinitionVersion = 1;

    public const ulong IntentNode = 1;
    public const ulong BridgeDesignNode = 2;
    public const ulong SpanNode = 3;
    public const ulong SupportNode = 4;
    public const ulong MemberNode = 5;
    public const ulong ConnectionNode = 6;
    public const ulong MaterialSelectionNode = 7;
    public const ulong EvaluationRequestNode = 8;

    public const ulong IntentDesignSlot = 101;
    public const ulong DesignSpanSlot = 102;
    public const ulong DesignSupportSlot = 103;
    public const ulong SpanMemberSlot = 104;
    public const ulong MemberConnectionSlot = 105;
    public const ulong MemberMaterialSlot = 106;
    public const ulong DesignEvaluationSlot = 107;

    public static GrammarStructureDefinition Definition { get; } = new(
        DefinitionId,
        "ConstructorBots bridge authoring proposal",
        [
            new(IntentNode, "ConstructionIntent"),
            new(BridgeDesignNode, "BridgeDesign"),
            new(SpanNode, "Span"),
            new(SupportNode, "Support"),
            new(MemberNode, "StructuralMember"),
            new(ConnectionNode, "Connection"),
            new(MaterialSelectionNode, "MaterialSelection"),
            new(EvaluationRequestNode, "EvaluationRequest")
        ],
        [
            new(IntentDesignSlot, IntentNode, "design", BridgeDesignNode),
            new(DesignSpanSlot, BridgeDesignNode, "spans", SpanNode, 1, 4),
            new(DesignSupportSlot, BridgeDesignNode, "supports", SupportNode, 2, 16),
            new(SpanMemberSlot, SpanNode, "members", MemberNode, 2, 64),
            new(MemberConnectionSlot, MemberNode, "connections", ConnectionNode, 2, 8),
            new(MemberMaterialSlot, MemberNode, "material", MaterialSelectionNode),
            new(DesignEvaluationSlot, BridgeDesignNode, "evaluation", EvaluationRequestNode)
        ],
        DefinitionVersion);
}

public enum ConstructionAuthoringField : byte
{
    SpanLength = 1,
    DeckWidth = 2,
    MemberLength = 3,
    Clearance = 4,
    UniformLoad = 5
}

public enum ConstructionAuthoringUnit : byte
{
    Metres = 1,
    KilonewtonsPerMetre = 2
}

public enum ConstructionAuthoringProvenance : byte
{
    PlayerEntered = 1,
    ObservedContext = 2,
    ModelProposed = 3
}

/// <summary>A typed scalar value outside GrammarAi's graph, bound to a grammar node instance.</summary>
public sealed record ConstructionAuthoringValue(
    ulong NodeInstanceId,
    ConstructionAuthoringField Field,
    double Value,
    ConstructionAuthoringUnit Unit,
    ConstructionAuthoringProvenance Provenance);

/// <summary>
/// Immutable, structurally validated proposal. Decoding never mutates Simulation, inventory,
/// Physics, or the world. A host must still validate domain truth and obtain authorization.
/// </summary>
public sealed class ConstructionAuthoringProposal
{
    private readonly IReadOnlyList<ConstructionAuthoringValue> _values;

    private ConstructionAuthoringProposal(string snapshotId, GrammarStructureInstance structure,
        IReadOnlyList<ConstructionAuthoringValue> values)
    {
        SnapshotId = snapshotId;
        Structure = structure;
        _values = values;
    }

    public string SnapshotId { get; }
    public GrammarStructureInstance Structure { get; }
    public IReadOnlyList<ConstructionAuthoringValue> Values => _values;

    public static ConstructionAuthoringProposal Decode(
        string snapshotId,
        string grammarProposalJson,
        IEnumerable<ConstructionAuthoringValue> values,
        ConstructionProtocolSnapshot? protocolSnapshot = null)
    {
        if (string.IsNullOrWhiteSpace(snapshotId))
            throw new ArgumentException("A request-scoped catalog/capability snapshot identity is required.", nameof(snapshotId));
        ArgumentNullException.ThrowIfNull(grammarProposalJson);
        ArgumentNullException.ThrowIfNull(values);
        if (protocolSnapshot is not null &&
            !string.Equals(snapshotId, protocolSnapshot.SnapshotId, StringComparison.Ordinal))
            throw new ArgumentException("The proposal snapshot identity must match the supplied ProtocolAi resolver snapshot.", nameof(protocolSnapshot));

        var structure = GrammarStructureProposalCodec.Deserialize(
            grammarProposalJson, ConstructionAuthoringGrammar.Definition, protocolSnapshot);
        var nodeKinds = structure.Nodes.ToDictionary(node => node.Id, node => node.NodeDefinitionId);
        var entries = values.ToArray();
        if (entries.Length == 0)
            throw new ArgumentException("A bridge proposal must include at least one typed value.", nameof(values));

        var seen = new HashSet<(ulong NodeId, ConstructionAuthoringField Field)>();
        foreach (var entry in entries)
        {
            if (entry is null) throw new ArgumentException("Typed values cannot contain null entries.", nameof(values));
            if (!nodeKinds.TryGetValue(entry.NodeInstanceId, out var nodeKind))
                throw new ArgumentException($"Typed value references unknown grammar node instance '{entry.NodeInstanceId}'.", nameof(values));
            if (!seen.Add((entry.NodeInstanceId, entry.Field)))
                throw new ArgumentException($"Typed field '{entry.Field}' is duplicated for node instance '{entry.NodeInstanceId}'.", nameof(values));
            if (!double.IsFinite(entry.Value) || entry.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(values), "Construction dimensions and requested loads must be finite and positive.");
            if (!Enum.IsDefined(entry.Provenance))
                throw new ArgumentOutOfRangeException(nameof(values), "Typed value provenance is unknown.");

            var (requiredNode, requiredUnit, maximum) = entry.Field switch
            {
                ConstructionAuthoringField.SpanLength => (ConstructionAuthoringGrammar.SpanNode, ConstructionAuthoringUnit.Metres, 10_000d),
                ConstructionAuthoringField.DeckWidth => (ConstructionAuthoringGrammar.BridgeDesignNode, ConstructionAuthoringUnit.Metres, 500d),
                ConstructionAuthoringField.MemberLength => (ConstructionAuthoringGrammar.MemberNode, ConstructionAuthoringUnit.Metres, 1_000d),
                ConstructionAuthoringField.Clearance => (ConstructionAuthoringGrammar.BridgeDesignNode, ConstructionAuthoringUnit.Metres, 500d),
                ConstructionAuthoringField.UniformLoad => (ConstructionAuthoringGrammar.EvaluationRequestNode, ConstructionAuthoringUnit.KilonewtonsPerMetre, 100_000d),
                _ => throw new ArgumentOutOfRangeException(nameof(values), "Typed field identity is not supported.")
            };
            if (nodeKind != requiredNode)
                throw new ArgumentException($"Field '{entry.Field}' is not valid on grammar node kind '{nodeKind}'.", nameof(values));
            if (entry.Unit != requiredUnit)
                throw new ArgumentException($"Field '{entry.Field}' requires explicit unit '{requiredUnit}'.", nameof(values));
            if (entry.Value > maximum)
                throw new ArgumentOutOfRangeException(nameof(values), $"Field '{entry.Field}' exceeds its supported proposal range.");
        }

        return new ConstructionAuthoringProposal(
            snapshotId,
            structure,
            Array.AsReadOnly(entries.OrderBy(value => value.NodeInstanceId)
                .ThenBy(value => value.Field).ToArray()));
    }
}
