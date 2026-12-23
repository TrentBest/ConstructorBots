using TheSingularityWorkshop.GrammarAi;
using TheSingularityWorkshop.ProtocolAi;

namespace ConstructorBots.GrammarAiIntegration;

/// <summary>
/// Immutable ProtocolAi catalog/capability view for one authoring request.
/// Protocol identities and symbol IDs come from supplied ProtocolDefinition instances;
/// this adapter allocates no vocabulary identities and exposes no ambient catalog.
/// </summary>
public sealed class ConstructionProtocolSnapshot : IGrammarExternalReferenceResolver
{
    private readonly IReadOnlyDictionary<ulong, ProtocolDefinition> _protocols;
    private readonly IReadOnlySet<GrammarProtocolReference> _exposed;

    public ConstructionProtocolSnapshot(
        string snapshotId,
        IEnumerable<ProtocolDefinition> protocols,
        IEnumerable<ProtocolReference> exposedReferences)
    {
        if (string.IsNullOrWhiteSpace(snapshotId))
            throw new ArgumentException("A request-scoped ProtocolAi snapshot identity is required.", nameof(snapshotId));
        ArgumentNullException.ThrowIfNull(protocols);
        ArgumentNullException.ThrowIfNull(exposedReferences);

        var protocolMap = new Dictionary<ulong, ProtocolDefinition>();
        foreach (var protocol in protocols)
        {
            if (protocol is null)
                throw new ArgumentException("Protocol snapshots cannot contain null definitions.", nameof(protocols));
            if (!protocolMap.TryAdd(protocol.Id, protocol))
                throw new ArgumentException($"Protocol identity '{protocol.Id}' is duplicated in the snapshot.", nameof(protocols));
        }

        var exposed = new HashSet<GrammarProtocolReference>();
        foreach (var reference in exposedReferences)
        {
            if (!protocolMap.TryGetValue(reference.ProtocolId, out var protocol))
                throw new ArgumentException($"Exposed reference names unknown protocol '{reference.ProtocolId}'.", nameof(exposedReferences));
            if (!protocol.Symbols.Any(symbol => symbol.Id == reference.SymbolId))
                throw new ArgumentException($"Exposed reference names unknown symbol '{reference.ProtocolId}:{reference.SymbolId}'.", nameof(exposedReferences));
            if (!exposed.Add(new GrammarProtocolReference(reference.ProtocolId, reference.SymbolId)))
                throw new ArgumentException($"Exposed reference '{reference.ProtocolId}:{reference.SymbolId}' is duplicated.", nameof(exposedReferences));
        }

        SnapshotId = snapshotId;
        _protocols = new System.Collections.ObjectModel.ReadOnlyDictionary<ulong, ProtocolDefinition>(protocolMap);
        _exposed = exposed;
    }

    public string SnapshotId { get; }

    public GrammarExternalReferenceStatus Resolve(GrammarProtocolReference reference)
    {
        if (!_protocols.TryGetValue(reference.ProtocolId, out var protocol))
            return GrammarExternalReferenceStatus.UnknownProtocol;

        if (!protocol.Symbols.Any(symbol => symbol.Id == reference.SymbolId))
            return GrammarExternalReferenceStatus.UnknownSymbol;

        return _exposed.Contains(reference)
            ? GrammarExternalReferenceStatus.ResolvedAndExposed
            : GrammarExternalReferenceStatus.NotExposed;
    }
}
