using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class ModularConstructionAssertions
{
    public static void Run()
    {
        Throws<ArgumentOutOfRangeException>(() => new ConstructionEnvelopeCube(
                ConstructionScale.Equipment, new ConstructionPoint3(double.MaxValue, 0, 0), 4),
            "finite inputs that overflow the computed envelope are rejected");
        Throws<ArgumentOutOfRangeException>(() => new ConstructionEnvelopeCube(
                ConstructionScale.Equipment, new ConstructionPoint3(1e20, 0, 0), 1),
            "envelopes too small to represent around their center are rejected");

        var envelope = new ConstructionEnvelopeCube(ConstructionScale.Equipment,
            new ConstructionPoint3(0, 0, 0), 20);
        var assembly = new ModularConstructionAssembly("vehicle-scale-bridge-bay", envelope);
        var strut = new ConstructionPartDefinition("vehicle-strut", ConstructionScale.Equipment,
            ConstructionPartKind.Strut, 4,
            [new("left", "blue-pattern-v1"), new("right", "blue-pattern-v1")], strutLength: 4);
        var patternDefinition = new ConstructionPatternDefinition("blue-pattern.v1", "blue-node",
            ConstructionScale.Equipment,
            [
                new("member-a", "blue-pattern-v1", new(0, 0, 0), new(-1, 0, 0)),
                new("member-b", "blue-pattern-v1", new(1, 0, 0), new(1, 0, 0))
            ]);
        var pattern = new ConstructionPartDefinition("blue-pattern", ConstructionScale.Equipment,
            ConstructionPartKind.Pattern, 1,
            [new("member-a", "blue-pattern-v1"), new("member-b", "blue-pattern-v1")],
            patternDefinition: patternDefinition);
        var a = new ConstructionPartInstance("strut-a", strut,
            new ConstructionBounds3(new(-2, -1, -1), new(2, 1, 1)),
            new Dictionary<string, ConstructionPoint3>
            {
                ["left"] = new(-2, 0, 0), ["right"] = new(2, 0, 0)
            });
        var b = new ConstructionPartInstance("pattern-a", pattern,
            new ConstructionBounds3(new(1, -1, -1), new(3, 1, 1)),
            new Dictionary<string, ConstructionPoint3>
            {
                ["member-a"] = new(2, 0, 0), ["member-b"] = new(3, 0, 0)
            });
        assembly.AddPart(a);
        assembly.AddPart(b);
        if (pattern.PatternDefinition?.Id != "blue-pattern.v1"
            || pattern.PatternDefinition.Ports.Count != 2
            || pattern.PatternDefinition.HasResolvedMechanicalProfile)
            throw new InvalidOperationException("FAIL: a starter pattern preserves its explicit two-port geometry and reports unresolved Physics mechanics honestly.");

        Throws<ArgumentException>(() => new ConstructionPartDefinition("missing-pattern", ConstructionScale.Equipment,
                ConstructionPartKind.Pattern, 1, [new("a", "blue-pattern-v1"), new("b", "blue-pattern-v1")]),
            "a pattern part cannot exist without a pattern definition");
        Throws<ArgumentException>(() => new ConstructionPatternPortDefinition("bad-axis", "blue-pattern-v1",
                new(0, 0, 0), new(2, 0, 0)),
            "pattern port orientation must be a unit direction");
        Throws<ArgumentException>(() => new ConstructionPatternDefinition("null-port", "blue-node",
                ConstructionScale.Equipment,
                new ConstructionPatternPortDefinition[]
                {
                    new("a", "blue-pattern-v1", new(0, 0, 0), new(-1, 0, 0)),
                    null!
                }),
            "pattern definitions reject null port entries");
        Throws<ArgumentException>(() => new ConstructionPartDefinition("wrong-pattern-scale", ConstructionScale.Building,
                ConstructionPartKind.Pattern, 1,
                [new("member-a", "blue-pattern-v1"), new("member-b", "blue-pattern-v1")],
                patternDefinition: patternDefinition),
            "pattern definition scale must match its manufactured part");
        Throws<ArgumentException>(() => new ConstructionPartDefinition("wrong-pattern-interfaces", ConstructionScale.Equipment,
                ConstructionPartKind.Pattern, 1,
                [new("member-a", "blue-pattern-v1"), new("member-b", "other-interface")],
                patternDefinition: patternDefinition),
            "pattern definition interfaces must exactly match manufactured keypoints");
        Throws<ArgumentException>(() => new ConstructionPatternDefinition("bad-profile", "blue-node",
                ConstructionScale.Equipment,
                [new("a", "blue-pattern-v1", new(0, 0, 0), new(-1, 0, 0)),
                 new("b", "blue-pattern-v1", new(1, 0, 0), new(1, 0, 0))],
                mechanicalProfileId: "physics.profile", mechanicalProfileVersion: null),
            "Physics profile identity and version cannot be partially specified");

        var joint = assembly.Connect("joint-a", "strut-a", "right", "pattern-a", "member-a");
        if (assembly.Parts.Count != 2 || assembly.Joints.Count != 1
            || joint.InterfaceId != "blue-pattern-v1")
            throw new InvalidOperationException("FAIL: compatible scale-matched keypoints must create a real assembly joint.");

        Throws<InvalidOperationException>(() => assembly.Connect("joint-b", "strut-a", "right", "pattern-a", "member-a"),
            "a connected keypoint cannot be connected twice");

        var incompatibleDefinition = new ConstructionPatternDefinition("incompatible-pattern.v1", "incompatible-node",
            ConstructionScale.Equipment,
            [
                new("socket", "different-interface", new(0, 0, 0), new(-1, 0, 0)),
                new("spare", "different-interface", new(1, 0, 0), new(1, 0, 0))
            ]);
        var incompatible = new ConstructionPartDefinition("incompatible-pattern", ConstructionScale.Equipment,
            ConstructionPartKind.Pattern, 1,
            [new("socket", "different-interface"), new("spare", "different-interface")],
            patternDefinition: incompatibleDefinition);
        var c = new ConstructionPartInstance("pattern-b", incompatible,
            new ConstructionBounds3(new(3, -1, -1), new(4, 1, 1)),
            new Dictionary<string, ConstructionPoint3> { ["socket"] = new(3, 0, 0), ["spare"] = new(4, 0, 0) });
        assembly.AddPart(c);
        Throws<InvalidOperationException>(() => assembly.Connect("bad-interface", "strut-a", "left", "pattern-b", "socket"),
            "different manufactured connection interfaces cannot connect");

        var wrongScale = new ConstructionPartDefinition("building-strut", ConstructionScale.Building,
            ConstructionPartKind.Strut, 10,
            [new("left", "blue-pattern-v1"), new("right", "blue-pattern-v1")], strutLength: 8);
        var wrongScaleInstance = new ConstructionPartInstance("wrong-scale", wrongScale,
            new ConstructionBounds3(new(-1, -1, -1), new(1, 1, 1)),
            new Dictionary<string, ConstructionPoint3> { ["left"] = new(-1, 0, 0), ["right"] = new(1, 0, 0) });
        Throws<InvalidOperationException>(() => assembly.AddPart(wrongScaleInstance),
            "assembly scale is explicit and rejects a different scale family");

        var outsideEnvelope = new ConstructionPartInstance("outside-envelope", strut,
            new ConstructionBounds3(new(9, -1, -1), new(11, 1, 1)),
            new Dictionary<string, ConstructionPoint3> { ["left"] = new(9, 0, 0), ["right"] = new(11, 0, 0) });
        Throws<InvalidOperationException>(() => assembly.AddPart(outsideEnvelope),
            "parts cannot exceed the maximum construction envelope cube");

        Throws<ArgumentException>(() => new ConstructionPartInstance("invalid-keypoint-bounds", strut,
                new ConstructionBounds3(new(-1, -1, -1), new(1, 1, 1)),
                new Dictionary<string, ConstructionPoint3> { ["left"] = new(-2, 0, 0), ["right"] = new(1, 0, 0) }),
            "every connection keypoint must lie inside its owning part bounds");

        var bridgeEnvelope = new ConstructionEnvelopeCube(ConstructionScale.Equipment,
            new ConstructionPoint3(0, 0, 0), 40);
        var bridgeAssembly = new ModularConstructionAssembly("bridge-span", bridgeEnvelope);
        bridgeAssembly.AddPart(a);
        if (bridgeAssembly.Envelope.Scale != ConstructionScale.Equipment
            || bridgeAssembly.Envelope.EdgeLength != 40)
            throw new InvalidOperationException("FAIL: bridge assemblies use the same explicit vehicle/equipment-scale construction grammar.");

        static void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }
    }
}
