using ConstructorBots.Simulation;

internal static class TrackNetworkStateAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }

    public static void Run()
    {
        var world = new Simulation();
        var network = world.Tracks;
        network.AddNode(new TrackNode("center", 0, 0));
        network.AddNode(new TrackNode("east", 2, 0));
        network.AddNode(new TrackNode("north", 0, 2));
        network.AddNode(new TrackNode("south", 0, -2));
        network.Add(new TrackSegment("bridge-east", "center", "east", 3,
            requiresBridge: true, bridgeWorkRequired: 5));
        network.Add(new TrackSegment("north-link", "center", "north", 1));
        network.Add(new TrackSegment("south-link", "center", "south", 1));
        world.RegisterAtGradeIntersection("junction", "center", new[] { "north-link" }, new[] { "south-link" });
        network.Segments.Single(segment => segment.Id == "bridge-east").BridgeWorkCompleted = 2;

        var state = network.CaptureState();
        var restored = TrackNetwork.RestoreState(state);
        var roundTrip = restored.CaptureState();
        Check(roundTrip.SchemaVersion == state.SchemaVersion
            && roundTrip.Nodes.SequenceEqual(state.Nodes)
            && roundTrip.Segments.SequenceEqual(state.Segments)
            && roundTrip.ControlledJunctionNodeIds.SequenceEqual(state.ControlledJunctionNodeIds),
            "track nodes, segments, bridge progress, and controlled junctions round-trip canonically");
        Check(!restored.Segments.Single(segment => segment.Id == "bridge-east").IsOpen,
            "partially built bridge remains closed after restore");
        Check(restored.FindRoute("north", "south").SequenceEqual(new[] { "north-link", "south-link" }),
            "restored topology retains deterministic valid routing");

        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with { SchemaVersion = 2 }),
            "unknown track-network schemas fail closed");
        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with
        {
            Nodes = new TrackNode[] { null! }.Concat(state.Nodes.Skip(1)).ToArray()
        }), "null node entries fail with state validation");
        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with
        {
            Segments = new TrackSegmentState[] { null! }.Concat(state.Segments.Skip(1)).ToArray()
        }), "null segment entries fail with state validation");
        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with
        {
            ControlledJunctionNodeIds = new[] { "center", "center" }
        }), "duplicate controlled junction identities are rejected");
        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with
        {
            Nodes = state.Nodes.Reverse().ToArray()
        }), "noncanonical node ordering is rejected");
        Throws<ArgumentException>(() => TrackNetwork.RestoreState(state with
        {
            Segments = state.Segments.Select(segment => segment.Id == "bridge-east"
                ? segment with { BridgeWorkCompleted = 6 } : segment).ToArray()
        }), "bridge progress beyond required work is rejected");
        Throws<InvalidOperationException>(() => TrackNetwork.RestoreState(state with
        {
            Segments = state.Segments.Select(segment => segment.Id == "bridge-east"
                ? segment with { A = "missing-node" } : segment).ToArray()
        }), "dangling segment endpoints are rejected");
        Throws<InvalidOperationException>(() => TrackNetwork.RestoreState(state with
        {
            ControlledJunctionNodeIds = new[] { "east" }
        }), "invalid controlled junction registration is rejected");
    }
}
