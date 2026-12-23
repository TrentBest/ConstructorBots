using ConstructorBots.GrammarAiIntegration;
using TheSingularityWorkshop.GrammarAi;
using TheSingularityWorkshop.ProtocolAi;

namespace ConstructorBots.Simulation.Tests;

internal static class GrammarAiProtocolSnapshotAssertions
{
    public static void Run()
    {
        var protocol = new ProtocolBuilder(71001, "Construction.MaterialProfiles")
            .Define(1, "MetalCivilian", "metal.civilian")
            .Define(2, "MetalHeavyArmour", "metal.heavy-armour")
            .Build();
        var snapshot = new ConstructionProtocolSnapshot(
            "construction-catalog:revision-17",
            [protocol],
            [new ProtocolReference(71001, 1)]);

        Equal(GrammarExternalReferenceStatus.ResolvedAndExposed,
            snapshot.Resolve(new GrammarProtocolReference(71001, 1)),
            "exposed ProtocolAi symbol resolves");
        Equal(GrammarExternalReferenceStatus.NotExposed,
            snapshot.Resolve(new GrammarProtocolReference(71001, 2)),
            "known but unexposed ProtocolAi symbol is not exposed");
        Equal(GrammarExternalReferenceStatus.UnknownSymbol,
            snapshot.Resolve(new GrammarProtocolReference(71001, 99)),
            "unknown symbol is distinguished from an unexposed symbol");
        Equal(GrammarExternalReferenceStatus.UnknownProtocol,
            snapshot.Resolve(new GrammarProtocolReference(71002, 1)),
            "unknown protocol is distinguished from an unknown symbol");

        var schema = new GrammarStructureDefinition(
            0x43424F545350524F,
            "ConstructionProtocolReferenceFixture",
            [new GrammarNodeDefinition(1, "MaterialSelection")],
            [new GrammarSlotDefinition(
                10, 1, "material",
                GrammarSlotTarget.ExternalProtocolCategory(protocol.Id), 1, 1)]);
        var structure = new GrammarStructureInstance(
            schema,
            [new GrammarNodeInstance(100, 1)],
            [new GrammarRelationship(100, 10, new GrammarProtocolReference(protocol.Id, 1))],
            snapshot);
        var encoded = GrammarStructureProposalCodec.Serialize(structure);
        var decoded = GrammarStructureProposalCodec.Deserialize(encoded, schema, snapshot);
        Equal(structure.Relationships.Single().ExternalReference,
            decoded.Relationships.Single().ExternalReference,
            "GrammarAi codec accepts only the reference exposed by this ProtocolAi snapshot");

        Throws<ArgumentException>(() => new ConstructionProtocolSnapshot(
            "bad-snapshot", [protocol], [new ProtocolReference(71001, 99)]),
            "snapshot cannot expose an unknown symbol");
        Throws<ArgumentException>(() => new ConstructionProtocolSnapshot(
            "bad-snapshot", [protocol], [new ProtocolReference(71002, 1)]),
            "snapshot cannot expose an unknown protocol");
        Throws<ArgumentException>(() => new ConstructionProtocolSnapshot(
            "bad-snapshot", [protocol, protocol], []),
            "duplicate protocol identities are rejected");
        Throws<ArgumentException>(() => new ConstructionProtocolSnapshot(
            "bad-snapshot", [protocol], [new ProtocolReference(71001, 1), new ProtocolReference(71001, 1)]),
            "duplicate exposed references are rejected");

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
