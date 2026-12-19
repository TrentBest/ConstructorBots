using System.Text.Json;

namespace ConstructorBots.Simulation;

[Flags]
public enum VehicleTool { None = 0, MiningDrill = 1, CargoHandling = 2, HandCollection = 4, HarvestingImplement = 8 }

public enum FacilityKind { Mine, ResourceDump, FreightInterchange, Refinery, Pallet, Warehouse }
public enum VehicleRole { Miner, Transfer, Freight, General }
public enum ResourceKind { RawOre, RefinedAlloy, BridgeKit }

public sealed record InventoryLineState(ResourceKind Resource, int Quantity);

/// <summary>
/// Deterministic component state for inventory contents and capacity. Inventory identity
/// belongs to its owning Facility or Vehicle and is deliberately not invented here.
/// </summary>
public sealed record InventoryState(
    int SchemaVersion,
    int? Capacity,
    IReadOnlyList<InventoryLineState> Items);

public sealed class Inventory
{
    private readonly SortedDictionary<ResourceKind, int> _items = new();
    public int? Capacity { get; }
    public int TotalQuantity => _items.Values.Sum();
    public int this[ResourceKind resource] => _items.GetValueOrDefault(resource);
    public IReadOnlyDictionary<ResourceKind, int> Items => _items;

    public Inventory(int? capacity = null)
    {
        if (capacity is <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
    }

    /// <summary>Captures capacity and resource lines in enum order for deterministic serialization.</summary>
    public InventoryState CaptureState() => new(
        SchemaVersion: 1,
        Capacity,
        Array.AsReadOnly(_items.Select(item => new InventoryLineState(item.Key, item.Value)).ToArray()));

    /// <summary>
    /// Restores a detached inventory component. The owning Facility/Vehicle must rebind it
    /// explicitly; this component state does not carry or assign an owner identity.
    /// </summary>
    public static Inventory RestoreState(InventoryState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported inventory state schema version {state.SchemaVersion}.", nameof(state));
        if (state.Capacity is <= 0)
            throw new ArgumentException("Inventory state capacity must be positive when bounded.", nameof(state));
        ArgumentNullException.ThrowIfNull(state.Items);

        var restored = new Inventory(state.Capacity);
        ResourceKind? previous = null;
        foreach (var item in state.Items)
        {
            if (!Enum.IsDefined(item.Resource))
                throw new ArgumentException("Inventory state contains an unknown resource kind.", nameof(state));
            if (item.Quantity <= 0)
                throw new ArgumentException("Inventory state lines must contain positive quantities.", nameof(state));
            if (previous is ResourceKind prior && prior.CompareTo(item.Resource) >= 0)
                throw new ArgumentException("Inventory state lines must be unique and in canonical resource order.", nameof(state));
            restored.Add(item.Resource, item.Quantity);
            previous = item.Resource;
        }
        return restored;
    }


    internal void EnsureCanAdd(ResourceKind resource, int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        _ = checked(this[resource] + quantity);
        if (Capacity is int capacity && checked(TotalQuantity + quantity) > capacity)
            throw new InvalidOperationException($"Inventory capacity {capacity} would be exceeded by adding {quantity} units.");
    }

    internal void EnsureCanRemove(ResourceKind resource, int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (this[resource] < quantity) throw new InvalidOperationException($"Insufficient {resource}: need {quantity}, have {this[resource]}.");
    }

    public void Add(ResourceKind resource, int quantity)
    {
        EnsureCanAdd(resource, quantity);
        _items[resource] = this[resource] + quantity;
    }

    public void Remove(ResourceKind resource, int quantity)
    {
        EnsureCanRemove(resource, quantity);
        var remaining = this[resource] - quantity;
        if (remaining == 0) _items.Remove(resource);
        else _items[resource] = remaining;
    }

    internal void ApplyRecipe(
        IReadOnlyDictionary<ResourceKind, int> inputs,
        IReadOnlyDictionary<ResourceKind, int> outputs,
        int batches)
    {
        var consumed = new SortedDictionary<ResourceKind, int>();
        var produced = new SortedDictionary<ResourceKind, int>();
        var consumedTotal = 0;
        var producedTotal = 0;

        foreach (var (resource, quantity) in inputs)
        {
            var amount = checked(quantity * batches);
            EnsureCanRemove(resource, amount);
            consumed[resource] = amount;
            consumedTotal = checked(consumedTotal + amount);
        }
        foreach (var (resource, quantity) in outputs)
        {
            var amount = checked(quantity * batches);
            produced[resource] = amount;
            producedTotal = checked(producedTotal + amount);
        }

        var projectedTotal = checked(TotalQuantity - consumedTotal + producedTotal);
        if (Capacity is int capacity && projectedTotal > capacity)
            throw new InvalidOperationException($"Inventory capacity {capacity} would be exceeded by recipe output; projected total is {projectedTotal}.");

        foreach (var resource in consumed.Keys.Union(produced.Keys))
        {
            var projectedQuantity = checked(this[resource] - consumed.GetValueOrDefault(resource) + produced.GetValueOrDefault(resource));
            if (projectedQuantity < 0) throw new InvalidOperationException($"Recipe would make {resource} inventory negative.");
        }

        foreach (var (resource, quantity) in consumed) Remove(resource, quantity);
        foreach (var (resource, quantity) in produced) Add(resource, quantity);
    }
}

public sealed record FacilityState(
    int SchemaVersion,
    string Id,
    string NodeId,
    FacilityKind Kind,
    InventoryState Stock);

public sealed record Facility(string Id, string NodeId, FacilityKind Kind, Inventory Stock)
{
    /// <summary>Captures stable facility identity and its detached stock component.</summary>
    public FacilityState CaptureState() => new(
        SchemaVersion: 1, Id, NodeId, Kind, Stock.CaptureState());

    /// <summary>Restores a detached facility; Simulation registration and node ownership are validated separately.</summary>
    public static Facility RestoreState(FacilityState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported facility state schema version {state.SchemaVersion}.", nameof(state));
        if (string.IsNullOrWhiteSpace(state.Id) || string.IsNullOrWhiteSpace(state.NodeId))
            throw new ArgumentException("Facility state requires nonblank facility and node IDs.", nameof(state));
        if (!Enum.IsDefined(state.Kind))
            throw new ArgumentException("Facility state contains an unknown facility kind.", nameof(state));
        return new Facility(state.Id, state.NodeId, state.Kind, Inventory.RestoreState(state.Stock));
    }
}

public sealed record VehicleState(
    int SchemaVersion,
    string Id,
    VehicleRole Role,
    VehicleTool Tools,
    string NodeId,
    int BatteryCapacity,
    int Energy,
    int CargoCapacity,
    InventoryState Cargo,
    bool IsCommissioned);

public sealed class Vehicle
{
    public string Id { get; }
    public VehicleRole Role { get; }
    public VehicleTool Tools { get; }
    public string NodeId { get; internal set; }
    public int BatteryCapacity { get; }
    public int Energy { get; internal set; }
    public int CargoCapacity { get; }
    public Inventory Cargo { get; }

    public Vehicle(string id, VehicleRole role, string nodeId, int batteryCapacity, int cargoCapacity, VehicleTool tools = VehicleTool.None)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nodeId)) throw new ArgumentException("Vehicle and node IDs are required.");
        if (batteryCapacity <= 0 || cargoCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(batteryCapacity));
        Id = id;
        Role = role;
        Tools = tools;
        NodeId = nodeId;
        BatteryCapacity = batteryCapacity;
        Energy = batteryCapacity;
        CargoCapacity = cargoCapacity;
        Cargo = new Inventory(cargoCapacity);
    }

    public int CargoCount => Cargo.Items.Values.Sum();
    public bool IsCommissioned { get; internal set; }

    public VehicleState CaptureState() => new(
        SchemaVersion: 1, Id, Role, Tools, NodeId, BatteryCapacity, Energy,
        CargoCapacity, Cargo.CaptureState(), IsCommissioned);

    /// <summary>
    /// Restores vehicle-local state. Simulation registration, topology resolution,
    /// architecture/part ownership, and active-job rebinding remain aggregate responsibilities.
    /// </summary>
    public static Vehicle RestoreState(VehicleState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported vehicle state schema version {state.SchemaVersion}.", nameof(state));
        if (string.IsNullOrWhiteSpace(state.Id) || string.IsNullOrWhiteSpace(state.NodeId))
            throw new ArgumentException("Vehicle state requires nonblank vehicle and node IDs.", nameof(state));
        if (!Enum.IsDefined(state.Role))
            throw new ArgumentException("Vehicle state contains an unknown role.", nameof(state));
        const VehicleTool validTools = VehicleTool.MiningDrill | VehicleTool.CargoHandling
            | VehicleTool.HandCollection | VehicleTool.HarvestingImplement;
        if ((state.Tools & ~validTools) != 0)
            throw new ArgumentException("Vehicle state contains unknown tool flags.", nameof(state));
        if (state.BatteryCapacity <= 0 || state.Energy < 0 || state.Energy > state.BatteryCapacity)
            throw new ArgumentException("Vehicle state energy must be within its positive battery capacity.", nameof(state));
        if (state.CargoCapacity <= 0)
            throw new ArgumentException("Vehicle state cargo capacity must be positive.", nameof(state));
        if (state.Cargo is null || state.Cargo.Capacity != state.CargoCapacity)
            throw new ArgumentException("Vehicle cargo state capacity must match vehicle cargo capacity.", nameof(state));

        var cargo = Inventory.RestoreState(state.Cargo);
        var restored = new Vehicle(state.Id, state.Role, state.NodeId,
            state.BatteryCapacity, state.CargoCapacity, state.Tools)
        {
            Energy = state.Energy,
            IsCommissioned = state.IsCommissioned
        };
        foreach (var item in cargo.Items)
            restored.Cargo.Add(item.Key, item.Value);
        return restored;
    }

    public void Recharge() => Energy = BatteryCapacity;
}

public sealed record TrackNode(string Id, int X, int Y, int Layer = 0);

public sealed record TrackSegmentState(
    string Id, string A, string B, int EnergyCost, bool RequiresBridge,
    int BridgeWorkRequired, int BridgeWorkCompleted, int Layer);

public sealed record TrackNetworkState(
    int SchemaVersion,
    IReadOnlyList<TrackNode> Nodes,
    IReadOnlyList<TrackSegmentState> Segments,
    IReadOnlyList<string> ControlledJunctionNodeIds);

public sealed class TrackSegment
{
    public string Id { get; }
    public string A { get; }
    public string B { get; }
    public int Layer { get; }
    public int EnergyCost { get; }
    public bool RequiresBridge { get; }
    public int BridgeWorkRequired { get; }
    public int BridgeWorkCompleted { get; internal set; }
    public bool IsOpen => !RequiresBridge || BridgeWorkCompleted >= BridgeWorkRequired;

    public TrackSegment(string id, string a, string b, int energyCost, bool requiresBridge = false, int bridgeWorkRequired = 0, int layer = 0)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b) || a == b)
            throw new ArgumentException("A segment needs an ID and two distinct endpoint nodes.");
        if (energyCost <= 0) throw new ArgumentOutOfRangeException(nameof(energyCost));
        if (layer < 0) throw new ArgumentOutOfRangeException(nameof(layer));
        if (requiresBridge && bridgeWorkRequired <= 0) throw new ArgumentOutOfRangeException(nameof(bridgeWorkRequired));
        Id = id; A = a; B = b; Layer = layer; EnergyCost = energyCost;
        RequiresBridge = requiresBridge; BridgeWorkRequired = bridgeWorkRequired;
    }

    public string Other(string node) => node == A ? B : node == B ? A : throw new InvalidOperationException($"Node {node} is not on segment {Id}.");
}

public sealed class TrackNetwork
{
    private readonly Dictionary<string, TrackNode> _nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TrackSegment> _segments = new(StringComparer.Ordinal);
    private readonly HashSet<string> _controlledJunctionNodes = new(StringComparer.Ordinal);
    public IReadOnlyCollection<TrackNode> Nodes => _nodes.Values;
    public IReadOnlyCollection<TrackSegment> Segments => _segments.Values;
    public IReadOnlyCollection<string> ControlledJunctionNodeIds => _controlledJunctionNodes;

    /// <summary>Captures canonical topology and bridge-construction progress.</summary>
    public TrackNetworkState CaptureState() => new(
        SchemaVersion: 1,
        Nodes: _nodes.Values.OrderBy(node => node.Id, StringComparer.Ordinal).ToArray(),
        Segments: _segments.Values.OrderBy(segment => segment.Id, StringComparer.Ordinal)
            .Select(segment => new TrackSegmentState(segment.Id, segment.A, segment.B,
                segment.EnergyCost, segment.RequiresBridge, segment.BridgeWorkRequired,
                segment.BridgeWorkCompleted, segment.Layer)).ToArray(),
        ControlledJunctionNodeIds: _controlledJunctionNodes.OrderBy(id => id, StringComparer.Ordinal).ToArray());

    /// <summary>
    /// Rebuilds a detached topology through normal registration rules. All endpoints,
    /// layers, crossings, bridge progress, and controlled junctions are revalidated.
    /// </summary>
    public static TrackNetwork RestoreState(TrackNetworkState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported track-network state schema version {state.SchemaVersion}.", nameof(state));
        ArgumentNullException.ThrowIfNull(state.Nodes);
        ArgumentNullException.ThrowIfNull(state.Segments);
        ArgumentNullException.ThrowIfNull(state.ControlledJunctionNodeIds);
        // Validate null entries before deriving sort keys so hostile/incomplete payloads
        // fail with a domain validation error rather than a NullReferenceException.
        if (state.Nodes.Any(node => node is null || string.IsNullOrWhiteSpace(node.Id))
            || state.Segments.Any(segment => segment is null || string.IsNullOrWhiteSpace(segment.Id))
            || state.ControlledJunctionNodeIds.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Track-network state contains a null entry or blank identity.", nameof(state));
        static bool IsCanonical<T>(IReadOnlyList<T> values, Func<T, string> key) =>
            values.Select(key).SequenceEqual(values.Select(key).OrderBy(value => value, StringComparer.Ordinal));
        if (!IsCanonical(state.Nodes, node => node.Id)
            || !IsCanonical(state.Segments, segment => segment.Id)
            || !state.ControlledJunctionNodeIds.SequenceEqual(
                state.ControlledJunctionNodeIds.OrderBy(id => id, StringComparer.Ordinal))
            || state.Nodes.Select(node => node.Id).Distinct(StringComparer.Ordinal).Count() != state.Nodes.Count
            || state.Segments.Select(segment => segment.Id).Distinct(StringComparer.Ordinal).Count() != state.Segments.Count
            || state.ControlledJunctionNodeIds.Distinct(StringComparer.Ordinal).Count() != state.ControlledJunctionNodeIds.Count)
            throw new ArgumentException("Track-network state collections must use unique, canonical ID order.", nameof(state));

        var restored = new TrackNetwork();
        foreach (var node in state.Nodes)
        {
            if (node is null || string.IsNullOrWhiteSpace(node.Id))
                throw new ArgumentException("Track-network state contains an invalid node.", nameof(state));
            restored.AddNode(node);
        }
        foreach (var segment in state.Segments)
        {
            if (segment is null || string.IsNullOrWhiteSpace(segment.Id))
                throw new ArgumentException("Track-network state contains an invalid segment.", nameof(state));
            if (segment.BridgeWorkCompleted < 0
                || (segment.RequiresBridge
                    ? segment.BridgeWorkRequired <= 0 || segment.BridgeWorkCompleted > segment.BridgeWorkRequired
                    : segment.BridgeWorkRequired != 0 || segment.BridgeWorkCompleted != 0))
                throw new ArgumentException("Track-network state contains invalid bridge construction progress.", nameof(state));
            var restoredSegment = new TrackSegment(segment.Id, segment.A, segment.B,
                segment.EnergyCost, segment.RequiresBridge, segment.BridgeWorkRequired, segment.Layer)
            {
                BridgeWorkCompleted = segment.BridgeWorkCompleted
            };
            restored.Add(restoredSegment);
        }
        foreach (var nodeId in state.ControlledJunctionNodeIds)
            restored.RegisterControlledJunction(nodeId);
        return restored;
    }

    public bool ContainsNode(string nodeId) => _nodes.ContainsKey(nodeId);

    internal void RegisterControlledJunction(string nodeId)
    {
        if (!_nodes.TryGetValue(nodeId, out var node)) throw new InvalidOperationException($"Unknown controlled junction node {nodeId}.");
        if (node.Layer != 0) throw new InvalidOperationException("At-grade intersections must be registered on surface layer zero.");
        var degree = _segments.Values.Count(segment => segment.A == nodeId || segment.B == nodeId);
        if (degree < 3) throw new InvalidOperationException($"Controlled junction {nodeId} needs at least three connected approach segments.");
        if (!_controlledJunctionNodes.Add(nodeId)) throw new InvalidOperationException($"Junction node {nodeId} is already controlled.");
    }

    private bool IsUnregisteredMultiApproachNode(string nodeId)
    {
        if (_controlledJunctionNodes.Contains(nodeId) || !_nodes.TryGetValue(nodeId, out var node)) return false;
        var vectors = _segments.Values
            .Where(segment => segment.A == nodeId || segment.B == nodeId)
            .Select(segment =>
            {
                var other = _nodes[segment.Other(nodeId)];
                return ((long)other.X - node.X, (long)other.Y - node.Y);
            })
            .ToArray();
        if (vectors.Length < 3) return false;
        for (var first = 0; first < vectors.Length; first++)
        for (var second = first + 1; second < vectors.Length; second++)
        {
            var cross = (Int128)vectors[first].Item1 * vectors[second].Item2 - (Int128)vectors[first].Item2 * vectors[second].Item1;
            var dot = (Int128)vectors[first].Item1 * vectors[second].Item1 + (Int128)vectors[first].Item2 * vectors[second].Item2;
            if (cross == 0 && dot < 0) return true;
        }
        return false;
    }

    public void AddNode(TrackNode node)
    {
        if (string.IsNullOrWhiteSpace(node.Id)) throw new ArgumentException("A track node needs an ID.");
        if (node.Layer < 0) throw new ArgumentOutOfRangeException(nameof(node));
        if (!_nodes.TryAdd(node.Id, node)) throw new InvalidOperationException($"Duplicate track node {node.Id}.");
    }

    public void Add(TrackSegment segment)
    {
        if (!_nodes.TryGetValue(segment.A, out var a) || !_nodes.TryGetValue(segment.B, out var b))
            throw new InvalidOperationException($"Track segment {segment.Id} references an unknown endpoint.");
        if (a.Layer != segment.Layer || b.Layer != segment.Layer)
            throw new InvalidOperationException($"Track segment {segment.Id} must use the layer declared by both endpoint nodes.");

        foreach (var existing in _segments.Values)
        {
            if (segment.A == existing.A || segment.A == existing.B || segment.B == existing.A || segment.B == existing.B) continue;
            if (!Intersects(a, b, _nodes[existing.A], _nodes[existing.B])) continue;
            if (existing.Layer == segment.Layer)
                throw new InvalidOperationException($"Track segments {existing.Id} and {segment.Id} cross on the same layer.");
            var upper = existing.Layer > segment.Layer ? existing : segment;
            if (!upper.RequiresBridge)
                throw new InvalidOperationException($"Upper track segment {upper.Id} requires a bridge at its crossing.");
        }
        if (!_segments.TryAdd(segment.Id, segment)) throw new InvalidOperationException($"Duplicate track segment {segment.Id}.");
    }

    private static bool Intersects(TrackNode a, TrackNode b, TrackNode c, TrackNode d)
    {
        static long Orient(TrackNode p, TrackNode q, TrackNode r) =>
            ((long)q.X - p.X) * ((long)r.Y - p.Y) - ((long)q.Y - p.Y) * ((long)r.X - p.X);
        static bool OnSegment(TrackNode p, TrackNode q, TrackNode r) =>
            Orient(p, q, r) == 0
            && r.X >= Math.Min(p.X, q.X) && r.X <= Math.Max(p.X, q.X)
            && r.Y >= Math.Min(p.Y, q.Y) && r.Y <= Math.Max(p.Y, q.Y);

        var abC = Orient(a, b, c);
        var abD = Orient(a, b, d);
        var cdA = Orient(c, d, a);
        var cdB = Orient(c, d, b);
        var properCrossing = ((abC > 0 && abD < 0) || (abC < 0 && abD > 0))
            && ((cdA > 0 && cdB < 0) || (cdA < 0 && cdB > 0));
        return properCrossing || OnSegment(a, b, c) || OnSegment(a, b, d)
            || OnSegment(c, d, a) || OnSegment(c, d, b);
    }

    public IReadOnlyList<string> FindRoute(string startNode, string destinationNode)
    {
        if (!_nodes.ContainsKey(startNode)) throw new InvalidOperationException($"Unknown route start node {startNode}.");
        if (!_nodes.ContainsKey(destinationNode)) throw new InvalidOperationException($"Unknown route destination node {destinationNode}.");
        if (IsUnregisteredMultiApproachNode(startNode)) throw new InvalidOperationException($"Route start {startNode} is an unregistered multi-approach junction.");
        if (startNode == destinationNode) return Array.Empty<string>();

        var distances = new Dictionary<string, int>(StringComparer.Ordinal) { [startNode] = 0 };
        var previous = new Dictionary<string, (string Node, string Segment)>(StringComparer.Ordinal);
        var comparer = Comparer<(int Cost, string Node)>.Create((left, right) =>
        {
            var costOrder = left.Cost.CompareTo(right.Cost);
            return costOrder != 0 ? costOrder : StringComparer.Ordinal.Compare(left.Node, right.Node);
        });
        var frontier = new SortedSet<(int Cost, string Node)>(comparer) { (0, startNode) };

        while (frontier.Count > 0)
        {
            var current = frontier.Min;
            frontier.Remove(current);
            if (current.Cost != distances[current.Node]) continue;
            if (current.Node == destinationNode) break;

            foreach (var segment in _segments.Values
                .Where(item => item.IsOpen && (item.A == current.Node || item.B == current.Node))
                .OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                var next = segment.Other(current.Node);
                if (IsUnregisteredMultiApproachNode(next)) continue;
                var candidate = checked(current.Cost + segment.EnergyCost);
                if (distances.TryGetValue(next, out var known) && candidate >= known) continue;
                if (distances.TryGetValue(next, out known)) frontier.Remove((known, next));
                distances[next] = candidate;
                previous[next] = (current.Node, segment.Id);
                frontier.Add((candidate, next));
            }
        }

        if (!distances.ContainsKey(destinationNode))
            throw new InvalidOperationException($"No open route connects {startNode} to {destinationNode}.");

        var route = new List<string>();
        var cursor = destinationNode;
        while (cursor != startNode)
        {
            var step = previous[cursor];
            route.Add(step.Segment);
            cursor = step.Node;
        }
        route.Reverse();
        return route;
    }

    public IReadOnlyList<TrackSegment> ResolveRoute(string startNode, IReadOnlyList<string> segmentIds) =>
        ResolveRouteCore(startNode, segmentIds, requireOpen: true);

    /// <summary>
    /// Validates an ordered route's static topology without requiring every segment to be
    /// operational yet. Proving-course setup uses this so a closed bridge can be a valid
    /// course obstacle whose failure is observed during traversal, not a malformed course.
    /// </summary>
    public IReadOnlyList<TrackSegment> ResolveRouteTopology(string startNode, IReadOnlyList<string> segmentIds) =>
        ResolveRouteCore(startNode, segmentIds, requireOpen: false);

    private IReadOnlyList<TrackSegment> ResolveRouteCore(
        string startNode, IReadOnlyList<string> segmentIds, bool requireOpen)
    {
        if (!_nodes.ContainsKey(startNode)) throw new InvalidOperationException($"Unknown route start node {startNode}.");
        if (segmentIds.Count == 0) throw new InvalidOperationException("A movement route must contain at least one segment.");
        if (IsUnregisteredMultiApproachNode(startNode)) throw new InvalidOperationException($"Movement start {startNode} is an unregistered multi-approach junction.");
        var current = startNode;
        var resolved = new List<TrackSegment>();
        foreach (var id in segmentIds)
        {
            if (!_segments.TryGetValue(id, out var segment)) throw new InvalidOperationException($"Unknown track segment {id}.");
            if (requireOpen && !segment.IsOpen) throw new InvalidOperationException($"Track segment {id} is closed pending bridge completion.");
            current = segment.Other(current);
            if (IsUnregisteredMultiApproachNode(current)) throw new InvalidOperationException($"Movement enters unregistered multi-approach junction {current}.");
            resolved.Add(segment);
        }
        return resolved;
    }
}

public sealed record Recipe
{
    public IReadOnlyDictionary<ResourceKind, int> Inputs { get; }
    public IReadOnlyDictionary<ResourceKind, int> Outputs { get; }
    public IReadOnlyDictionary<ResourceKind, int> Byproducts { get; }

    // Compatibility conveniences for the original one-input/one-output recipe shape.
    // They intentionally reject multi-line recipes rather than silently selecting a line.
    public ResourceKind Input => Inputs.Count == 1 ? Inputs.Keys.Single() : throw new InvalidOperationException("This recipe has multiple inputs; use Inputs.");
    public int InputQuantity => Inputs.Count == 1 ? Inputs.Values.Single() : throw new InvalidOperationException("This recipe has multiple inputs; use Inputs.");
    public ResourceKind Output => Outputs.Count == 1 ? Outputs.Keys.Single() : throw new InvalidOperationException("This recipe has multiple outputs; use Outputs.");
    public int OutputQuantity => Outputs.Count == 1 ? Outputs.Values.Single() : throw new InvalidOperationException("This recipe has multiple outputs; use Outputs.");

    public Recipe(ResourceKind input, int inputQuantity, ResourceKind output, int outputQuantity)
        : this(
            new Dictionary<ResourceKind, int> { [input] = inputQuantity },
            new Dictionary<ResourceKind, int> { [output] = outputQuantity })
    {
    }

    public Recipe(
        IReadOnlyDictionary<ResourceKind, int> inputs,
        IReadOnlyDictionary<ResourceKind, int> outputs,
        IReadOnlyDictionary<ResourceKind, int>? byproducts = null)
    {
        Inputs = FreezeLines(inputs, nameof(inputs));
        Outputs = FreezeLines(outputs, nameof(outputs));
        Byproducts = FreezeLines(byproducts ?? new Dictionary<ResourceKind, int>(), nameof(byproducts));
        if (Inputs.Count == 0 || Outputs.Count == 0)
            throw new ArgumentException("A recipe needs at least one input and one primary output.");
        if (Outputs.Keys.Intersect(Byproducts.Keys).Any())
            throw new ArgumentException("A resource cannot be declared as both a primary output and a byproduct.");
    }

    private static IReadOnlyDictionary<ResourceKind, int> FreezeLines(
        IReadOnlyDictionary<ResourceKind, int> lines, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(lines, parameterName);
        var copy = new SortedDictionary<ResourceKind, int>();
        foreach (var (resource, quantity) in lines)
        {
            if (!Enum.IsDefined(resource)) throw new ArgumentOutOfRangeException(parameterName, $"Unknown resource kind {resource}.");
            if (quantity <= 0) throw new ArgumentOutOfRangeException(parameterName, "Recipe quantities must be positive.");
            if (!copy.TryAdd(resource, quantity)) throw new ArgumentException($"Duplicate recipe line for {resource}.", parameterName);
        }
        return new System.Collections.ObjectModel.ReadOnlyDictionary<ResourceKind, int>(copy);
    }
}


public sealed record DesignElement(
    string Id,
    string ArchetypeId,
    int X,
    int Y,
    int Width,
    int Height,
    IReadOnlyList<string> Ports);

public sealed record DesignConnection(
    string Id,
    string FromElementId,
    string FromPortId,
    string ToElementId,
    string ToPortId);

public sealed record DesignFootprintConflict(string FirstElementId, string SecondElementId);

internal sealed record DesignPlanDocument(
    string Schema,
    DesignElement[] Elements,
    DesignConnection[] Connections,
    long Revision = 0);

/// <summary>
/// An owner-authored spatial plan. It records intent independently of current
/// materials, factories, constructors, or whether an archetype is buildable.
/// Footprint conflicts are reported, never used to discard a design placement.
/// </summary>
public sealed class DesignPlan
{
    public const string CurrentSchema = "constructorbots.design-plan.v1";
    private readonly SortedDictionary<string, DesignElement> _elements = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, DesignConnection> _connections = new(StringComparer.Ordinal);
    public long Revision { get; private set; }

    public IReadOnlyCollection<DesignElement> Elements => _elements.Values;
    public IReadOnlyCollection<DesignConnection> Connections => _connections.Values;

    public void Place(DesignElement element)
    {
        var normalized = Validate(element);
        if (!_elements.TryAdd(element.Id, normalized))
            throw new InvalidOperationException($"Duplicate design element {element.Id}.");
        AdvanceRevision();
    }

    public void Revise(DesignElement element)
    {
        if (!_elements.ContainsKey(element.Id))
            throw new InvalidOperationException($"Unknown design element {element.Id}.");
        var normalized = Validate(element);
        foreach (var connection in _connections.Values)
        {
            if (connection.FromElementId == element.Id && !normalized.Ports.Contains(connection.FromPortId, StringComparer.Ordinal))
                throw new InvalidOperationException($"Revision would remove connected port {connection.FromPortId} from {element.Id}.");
            if (connection.ToElementId == element.Id && !normalized.Ports.Contains(connection.ToPortId, StringComparer.Ordinal))
                throw new InvalidOperationException($"Revision would remove connected port {connection.ToPortId} from {element.Id}.");
        }
        _elements[element.Id] = normalized;
        AdvanceRevision();
    }

    public bool Remove(string elementId)
    {
        if (!_elements.Remove(elementId)) return false;
        foreach (var connectionId in _connections.Values
            .Where(item => item.FromElementId == elementId || item.ToElementId == elementId)
            .Select(item => item.Id).ToArray())
            _connections.Remove(connectionId);
        AdvanceRevision();
        return true;
    }

    public bool Disconnect(string connectionId)
    {
        if (!_connections.Remove(connectionId)) return false;
        AdvanceRevision();
        return true;
    }

    private static DesignElement Validate(DesignElement element)
    {
        if (string.IsNullOrWhiteSpace(element.Id) || string.IsNullOrWhiteSpace(element.ArchetypeId))
            throw new ArgumentException("A design element needs an ID and an archetype ID.");
        if (element.Width <= 0 || element.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(element), "Design footprints must have positive dimensions.");
        var ports = element.Ports?.ToArray() ?? throw new ArgumentException("Design ports cannot be null.");
        if (ports.Any(string.IsNullOrWhiteSpace) || ports.Distinct(StringComparer.Ordinal).Count() != ports.Length)
            throw new ArgumentException("Design port IDs must be non-empty and unique.");
        _ = checked(element.X + element.Width);
        _ = checked(element.Y + element.Height);
        return element with { Ports = Array.AsReadOnly(ports) };
    }

    public void Connect(DesignConnection connection)
    {
        if (string.IsNullOrWhiteSpace(connection.Id))
            throw new ArgumentException("A design connection needs an ID.");
        var from = ElementById(connection.FromElementId);
        var to = ElementById(connection.ToElementId);
        if (!from.Ports.Contains(connection.FromPortId, StringComparer.Ordinal))
            throw new InvalidOperationException($"Element {from.Id} has no port {connection.FromPortId}.");
        if (!to.Ports.Contains(connection.ToPortId, StringComparer.Ordinal))
            throw new InvalidOperationException($"Element {to.Id} has no port {connection.ToPortId}.");
        if (connection.FromElementId == connection.ToElementId && connection.FromPortId == connection.ToPortId)
            throw new InvalidOperationException("A design connection must join two distinct ports.");
        if (!_connections.TryAdd(connection.Id, connection))
            throw new InvalidOperationException($"Duplicate design connection {connection.Id}.");
        AdvanceRevision();
    }

    public IReadOnlyList<DesignFootprintConflict> FindFootprintConflicts()
    {
        var elements = _elements.Values.ToArray();
        var conflicts = new List<DesignFootprintConflict>();
        for (var i = 0; i < elements.Length; i++)
        for (var j = i + 1; j < elements.Length; j++)
        {
            var first = elements[i];
            var second = elements[j];
            var overlaps = first.X < second.X + second.Width
                && second.X < first.X + first.Width
                && first.Y < second.Y + second.Height
                && second.Y < first.Y + first.Height;
            if (overlaps) conflicts.Add(new DesignFootprintConflict(first.Id, second.Id));
        }
        return conflicts;
    }

    private void AdvanceRevision() => Revision = checked(Revision + 1);

    public string ToJson() => JsonSerializer.Serialize(
        new DesignPlanDocument(CurrentSchema, _elements.Values.ToArray(), _connections.Values.ToArray(), Revision),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    public static DesignPlan FromJson(string json)
    {
        var document = JsonSerializer.Deserialize<DesignPlanDocument>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Design plan document is empty.");
        if (document.Schema != CurrentSchema)
            throw new InvalidOperationException($"Unsupported design plan schema {document.Schema}.");
        var plan = new DesignPlan();
        foreach (var element in document.Elements) plan.Place(element);
        foreach (var connection in document.Connections) plan.Connect(connection);
        plan.Revision = document.Revision;
        return plan;
    }

    private DesignElement ElementById(string id) => _elements.TryGetValue(id, out var element)
        ? element : throw new InvalidOperationException($"Unknown design element {id}.");
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, Facility> _facilities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Vehicle> _vehicles = new(StringComparer.Ordinal);
    private readonly HashSet<string> _scenarioVehicleIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _commissioningRequiredVehicleIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string NodeId, ResourceSource Source)> _resourceSources = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResourceAcquisitionJob> _resourceAcquisitionJobs = new(StringComparer.Ordinal);
    private readonly List<string> _events = new();
    private readonly List<CargoTransferReceipt> _cargoTransfers = new();
    private readonly HashSet<string> _relocatingFacilities = new(StringComparer.Ordinal);
    public TrackNetwork Tracks { get; } = new();
    public DesignPlan Design { get; } = new();
    public IReadOnlyDictionary<string, Facility> Facilities => _facilities;
    public IReadOnlyDictionary<string, Vehicle> Vehicles => _vehicles;
    public IReadOnlyList<string> Events => _events;
    public IReadOnlyList<CargoTransferReceipt> CargoTransfers => _cargoTransfers;

    public void AddFacility(Facility facility)
    {
        if (!Tracks.ContainsNode(facility.NodeId)) throw new InvalidOperationException($"Facility {facility.Id} references unknown track node {facility.NodeId}.");
        if (!_facilities.TryAdd(facility.Id, facility)) throw new InvalidOperationException($"Duplicate facility {facility.Id}.");
        _events.Add($"facility.added:{facility.Id}:{facility.Kind}");
    }

    internal Facility ChangeFacilityKind(string facilityId, FacilityKind expectedKind, FacilityKind newKind)
    {
        EnsureFacilityAvailable(facilityId);
        var facility = FacilityById(facilityId);
        if (facility.Kind != expectedKind)
            throw new InvalidOperationException($"Facility {facilityId} is {facility.Kind}, expected {expectedKind}.");
        var upgraded = facility with { Kind = newKind };
        _facilities[facilityId] = upgraded;
        _events.Add($"facility.kind.changed:{facilityId}:{expectedKind}->{newKind}");
        return upgraded;
    }

    internal void BeginFacilityRelocation(string facilityId)
    {
        var facility = FacilityById(facilityId);
        if (facility.Kind == FacilityKind.Mine)
            throw new InvalidOperationException("Mine relocation requires a separate extraction-site and deposit relocation contract.");
        if (!_relocatingFacilities.Add(facilityId))
            throw new InvalidOperationException($"Facility {facilityId} is already being relocated.");
    }

    internal Facility CompleteFacilityRelocation(string facilityId, string targetNodeId)
    {
        if (!_relocatingFacilities.Contains(facilityId))
            throw new InvalidOperationException($"Facility {facilityId} has no active relocation.");
        if (!Tracks.ContainsNode(targetNodeId))
            throw new InvalidOperationException($"Facility relocation target node {targetNodeId} is not registered.");
        var current = FacilityById(facilityId);
        var moved = current with { NodeId = targetNodeId };
        _facilities[facilityId] = moved;
        _relocatingFacilities.Remove(facilityId);
        _events.Add($"facility.relocated:{facilityId}:{current.NodeId}->{targetNodeId}:inventory-preserved");
        return moved;
    }

    internal void CancelFacilityRelocation(string facilityId)
    {
        if (_relocatingFacilities.Remove(facilityId))
            _events.Add($"facility.relocation.cancelled:{facilityId}");
    }

    internal bool IsFacilityRelocating(string facilityId) => _relocatingFacilities.Contains(facilityId);

    internal void EnsureFacilityAvailable(string facilityId)
    {
        if (_relocatingFacilities.Contains(facilityId))
            throw new InvalidOperationException($"Facility {facilityId} is unavailable while being relocated.");
    }

    /// <summary>
    /// Legacy scenario-fixture registration. Vehicles registered here are not commissioned
    /// and cannot enter production duty or dispatch; use a receipt-backed commissioning path.
    /// </summary>
    public void AddVehicle(Vehicle vehicle) => AddScenarioVehicle(vehicle);

    /// <summary>Registers an explicitly non-production scenario vehicle for deterministic fixtures.</summary>
    internal void AddScenarioVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (vehicle.IsCommissioned)
            throw new InvalidOperationException("Scenario vehicles cannot enter the world with restored or caller-asserted commissioning state.");
        if (!Tracks.ContainsNode(vehicle.NodeId)) throw new InvalidOperationException($"Vehicle {vehicle.Id} references unknown track node {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle)) throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _scenarioVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}");
    }

    /// <summary>Registers factory-manufactured operational equipment as requiring explicit commissioning.</summary>
    internal void RegisterManufacturedVehicle(Vehicle vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        if (vehicle.IsCommissioned)
            throw new InvalidOperationException("Manufactured vehicles must enter the commissioning lifecycle before becoming commissioned.");
        if (!Tracks.ContainsNode(vehicle.NodeId)) throw new InvalidOperationException($"Vehicle {vehicle.Id} references unknown track node {vehicle.NodeId}.");
        if (!_vehicles.TryAdd(vehicle.Id, vehicle)) throw new InvalidOperationException($"Duplicate vehicle {vehicle.Id}.");
        _commissioningRequiredVehicleIds.Add(vehicle.Id);
        _events.Add($"vehicle.added:{vehicle.Id}:{vehicle.Role}:{vehicle.Tools}");
    }

    internal bool IsScenarioVehicle(string vehicleId) => _scenarioVehicleIds.Contains(vehicleId);

    internal void RegisterBuiltVehicle(string vehicleId)
    {
        if (!_vehicles.TryGetValue(vehicleId, out var vehicle))
            throw new InvalidOperationException($"Unknown architecture vehicle {vehicleId}.");
        if (_intersectionReservationByVehicle.ContainsKey(vehicleId)
            || _liftBridgeReservationByVehicle.ContainsKey(vehicleId)
            || _intersections.Values.Any(intersection => intersection.NodeId == vehicle.NodeId))
            throw new InvalidOperationException(
                $"Vehicle {vehicleId} cannot enter the built-vehicle commissioning lifecycle during a controlled transit or while occupying an intersection.");
        _commissioningRequiredVehicleIds.Add(vehicleId);
    }

    internal bool RequiresCommissioning(string vehicleId) => _commissioningRequiredVehicleIds.Contains(vehicleId);

    /// <summary>Prevents newly built operational vehicles from using production resource and cargo services before commissioning.</summary>
    private void EnsureVehicleCommissionedForOperations(Vehicle vehicle)
    {
        if (_commissioningRequiredVehicleIds.Contains(vehicle.Id) && !vehicle.IsCommissioned)
            throw new InvalidOperationException($"Vehicle {vehicle.Id} must complete simulation-backed test-drive commissioning before operational movement, dispatch, resource, or cargo work.");
    }

    /// <summary>Registers a finite acquisition source at a coordinate-bearing track node.</summary>
    public void RegisterResourceSource(ResourceSource source, string nodeId)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!Tracks.ContainsNode(nodeId)) throw new InvalidOperationException($"Resource source {source.Profile.SourceId} references unknown track node {nodeId}.");
        if (!_resourceSources.TryAdd(source.Profile.SourceId, (nodeId, source)))
            throw new InvalidOperationException($"Duplicate resource source {source.Profile.SourceId}.");
        _events.Add($"resource.source.registered:{source.Profile.SourceId}:{source.Profile.Method}:{source.Profile.Resource}:{nodeId}:stock={source.RemainingStock}");
    }

    /// <summary>
    /// Computes the lowest-energy open outbound route and checks source, equipment,
    /// cargo, and battery feasibility without mutating the world.
    /// </summary>
    public ResourceSourceTripPlan PlanResourceSourceTrip(string vehicleId, string sourceId)
    {
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleNotInLiftTransit(vehicleId);
        if (!_resourceSources.TryGetValue(sourceId, out var registration))
            throw new InvalidOperationException($"Unknown resource source {sourceId}.");

        var profile = registration.Source.Profile;
        var route = Tracks.FindRoute(vehicle.NodeId, registration.NodeId);
        var energyRequired = route.Sum(id => Tracks.Segments.Single(segment => segment.Id == id).EnergyCost);
        var requiredTool = profile.RequiredTool;
        var routeNodes = new List<string> { vehicle.NodeId };
        var cursor = vehicle.NodeId;
        foreach (var segmentId in route)
        {
            var segment = Tracks.Segments.Single(item => item.Id == segmentId);
            cursor = segment.Other(cursor);
            routeNodes.Add(cursor);
        }
        var requiresIntersectionPassage = routeNodes.Any(node =>
            _intersections.Values.Any(intersection => intersection.NodeId == node));

        return new ResourceSourceTripPlan(
            vehicle.Id, sourceId, vehicle.NodeId, registration.NodeId,
            Array.AsReadOnly(route.ToArray()), energyRequired, vehicle.Energy,
            vehicle.CargoCapacity - vehicle.CargoCount, registration.Source.RemainingStock,
            requiredTool, vehicle.Tools, requiresIntersectionPassage)
        {
            // Feasibility is represented by the source, equipment, cargo, and energy
            // fields. Intersection passage is an execution protocol, not a rejection.
        };
    }

    /// <summary>
    /// Advances a co-located vehicle's source job into its capacity-limited cargo.
    /// Collection tooling and cargo handling are both explicit vehicle capabilities.
    /// </summary>
    public int AcquireResource(
        string vehicleId, string sourceId, int ticks, int maximumTotalQuantity = int.MaxValue)
    {
        if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
        if (maximumTotalQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(maximumTotalQuantity));
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        EnsureVehicleNotInLiftTransit(vehicleId);
        if (!_resourceSources.TryGetValue(sourceId, out var registration))
            throw new InvalidOperationException($"Unknown resource source {sourceId}.");
        if (vehicle.NodeId != registration.NodeId)
            throw new InvalidOperationException($"Vehicle {vehicleId} is at {vehicle.NodeId}, not resource source {sourceId} at {registration.NodeId}.");

        var requiredTool = registration.Source.Profile.RequiredTool switch
        {
            ResourceCollectionTool.HandCollection => VehicleTool.HandCollection,
            ResourceCollectionTool.HarvestingImplement => VehicleTool.HarvestingImplement,
            ResourceCollectionTool.MiningDrill => VehicleTool.MiningDrill,
            _ => throw new ArgumentOutOfRangeException(nameof(sourceId))
        };
        RequireTool(vehicle, requiredTool);
        RequireTool(vehicle, VehicleTool.CargoHandling);

        if (_resourceAcquisitionJobs.TryGetValue(vehicleId, out var existing))
        {
            if (!ReferenceEquals(existing.Source, registration.Source) && !existing.IsComplete)
                throw new InvalidOperationException($"Vehicle {vehicleId} already has an active acquisition job at {existing.Source.Profile.SourceId}.");
            if (!ReferenceEquals(existing.Source, registration.Source))
                _resourceAcquisitionJobs.Remove(vehicleId);
            else if (existing.MaximumTotalQuantity != maximumTotalQuantity)
            {
                if (existing.IsComplete)
                    _resourceAcquisitionJobs.Remove(vehicleId);
                else
                    throw new InvalidOperationException($"Vehicle {vehicleId} already has an acquisition job with quantity limit {existing.MaximumTotalQuantity}; requested limit {maximumTotalQuantity} conflicts.");
            }
        }

        if (!_resourceAcquisitionJobs.TryGetValue(vehicleId, out var job))
        {
            job = new ResourceAcquisitionJob(registration.Source, vehicle.Cargo, registration.Source.Profile.RequiredTool, maximumTotalQuantity);
            _resourceAcquisitionJobs.Add(vehicleId, job);
        }

        var captured = job.Advance(ticks);
        _events.Add($"resource.acquired:{vehicleId}:{sourceId}:captured={captured}:cargo={vehicle.CargoCount}/{vehicle.CargoCapacity}:sourceRemaining={registration.Source.RemainingStock}:work={job.WorkTicksIntoCycle}");
        return captured;
    }

    public void Extract(string vehicleId, string mineId, ResourceKind resource, int quantity)
    {
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        EnsureVehicleNotInLiftTransit(vehicleId);
        var mine = FacilityAt(mineId, FacilityKind.Mine);
        RequireTool(vehicle, VehicleTool.MiningDrill);
        RequireCoLocated(vehicle, mine);
        mine.Stock.Add(resource, quantity);
        _events.Add($"resource.extracted:{vehicleId}:{mineId}:{resource}:{quantity}");
    }

    /// <summary>Executes an operational movement command; newly built vehicles must be commissioned first.</summary>
    public void Move(string vehicleId, IReadOnlyList<string> segmentIds) =>
        MoveCore(vehicleId, segmentIds, allowCommissioningTraversal: false);

    /// <summary>Restricted movement used only by simulation-backed commissioning traversals.</summary>
    internal void MoveForCommissioning(string vehicleId, IReadOnlyList<string> segmentIds)
    {
        var vehicle = VehicleById(vehicleId);
        if (!_commissioningRequiredVehicleIds.Contains(vehicleId) || vehicle.IsCommissioned)
            throw new InvalidOperationException($"Vehicle {vehicleId} is not awaiting commissioning traversal.");
        MoveCore(vehicleId, segmentIds, allowCommissioningTraversal: true);
    }

    private void MoveCore(string vehicleId, IReadOnlyList<string> segmentIds, bool allowCommissioningTraversal)
    {
        var vehicle = VehicleById(vehicleId);
        if (!allowCommissioningTraversal)
            EnsureVehicleCommissionedForOperations(vehicle);
        if (_intersectionReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} has a pending intersection passage and cannot take another movement command.");
        EnsureVehicleNotInLiftTransit(vehicleId);
        if (_intersections.Values.Any(intersection => intersection.NodeId == vehicle.NodeId))
            throw new InvalidOperationException($"Vehicle {vehicleId} is inside a controlled intersection; only its active reservation may clear it.");
        var route = Tracks.ResolveRoute(vehicle.NodeId, segmentIds);
        var destination = vehicle.NodeId;
        foreach (var segment in route)
        {
            destination = segment.Other(destination);
            if (_intersections.Values.Any(intersection => intersection.NodeId == destination))
                throw new InvalidOperationException($"Route enters controlled intersection node {destination}; use RequestIntersectionPassage and AdvanceTrafficTick.");
        }
        var cost = route.Sum(segment => segment.EnergyCost);
        if (vehicle.Energy < cost) throw new InvalidOperationException($"Vehicle {vehicleId} needs {cost} energy but has {vehicle.Energy}.");
        vehicle.Energy -= cost;
        vehicle.NodeId = destination;
        _events.Add($"vehicle.moved:{vehicleId}:{string.Join(",", segmentIds)}:{destination}:energy={vehicle.Energy}");
    }

    public void Load(string vehicleId, string facilityId, ResourceKind resource, int quantity) =>
        LoadCargo(vehicleId, facilityId, CargoManifest.Single(resource, quantity));

    public CargoTransferReceipt LoadCargo(string vehicleId, string facilityId, CargoManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        EnsureVehicleNotInLiftTransit(vehicleId);
        EnsureFacilityAvailable(facilityId);
        var facility = FacilityById(facilityId);
        RequireTool(vehicle, VehicleTool.CargoHandling);
        RequireCoLocated(vehicle, facility);
        if (checked(vehicle.CargoCount + manifest.TotalQuantity) > vehicle.CargoCapacity)
            throw new InvalidOperationException($"Vehicle {vehicleId} cargo capacity exceeded.");

        foreach (var (resource, quantity) in manifest.Items)
        {
            facility.Stock.EnsureCanRemove(resource, quantity);
            vehicle.Cargo.EnsureCanAdd(resource, quantity);
        }

        foreach (var (resource, quantity) in manifest.Items)
        {
            facility.Stock.Remove(resource, quantity);
            vehicle.Cargo.Add(resource, quantity);
            _events.Add($"cargo.loaded:{vehicleId}:{facilityId}:{resource}:{quantity}");
        }

        return RecordCargoTransfer(
            new CargoEndpoint(CargoEndpointKind.Facility, facilityId),
            new CargoEndpoint(CargoEndpointKind.Vehicle, vehicleId),
            vehicleId, manifest);
    }

    public void Unload(string vehicleId, string facilityId, ResourceKind resource, int quantity) =>
        UnloadCargo(vehicleId, facilityId, CargoManifest.Single(resource, quantity));

    public CargoTransferReceipt UnloadCargo(string vehicleId, string facilityId, CargoManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        EnsureVehicleNotInLiftTransit(vehicleId);
        EnsureFacilityAvailable(facilityId);
        var facility = FacilityById(facilityId);
        RequireTool(vehicle, VehicleTool.CargoHandling);
        RequireCoLocated(vehicle, facility);

        foreach (var (resource, quantity) in manifest.Items)
        {
            vehicle.Cargo.EnsureCanRemove(resource, quantity);
            facility.Stock.EnsureCanAdd(resource, quantity);
        }

        foreach (var (resource, quantity) in manifest.Items)
        {
            vehicle.Cargo.Remove(resource, quantity);
            facility.Stock.Add(resource, quantity);
            _events.Add($"cargo.unloaded:{vehicleId}:{facilityId}:{resource}:{quantity}");
        }

        return RecordCargoTransfer(
            new CargoEndpoint(CargoEndpointKind.Vehicle, vehicleId),
            new CargoEndpoint(CargoEndpointKind.Facility, facilityId),
            vehicleId, manifest);
    }

    internal CargoTransferReceipt RecordCargoTransfer(CargoEndpoint source, CargoEndpoint destination,
        string carrierId, CargoManifest manifest)
    {
        var receipt = new CargoTransferReceipt(
            $"cargo-transfer-{_cargoTransfers.Count + 1:D6}", source, destination, carrierId, manifest);
        _cargoTransfers.Add(receipt);
        _events.Add($"transfer.recorded:{receipt.Id}:{source.Kind}:{source.Id}->{destination.Kind}:{destination.Id}:units={manifest.TotalQuantity}");
        return receipt;
    }

    public void Refine(string refineryId, Recipe recipe, int batches = 1)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (batches <= 0) throw new ArgumentOutOfRangeException(nameof(batches));
        var refinery = FacilityAt(refineryId, FacilityKind.Refinery);
        var outputs = new SortedDictionary<ResourceKind, int>();
        foreach (var (resource, quantity) in recipe.Outputs)
            outputs.Add(resource, quantity);
        foreach (var (resource, quantity) in recipe.Byproducts)
            outputs.Add(resource, quantity);
        refinery.Stock.ApplyRecipe(recipe.Inputs, outputs, batches);
        var inputsText = string.Join(",", recipe.Inputs.Select(item => $"{item.Key}:{checked(item.Value * batches)}"));
        var outputsText = string.Join(",", outputs.Select(item => $"{item.Key}:{checked(item.Value * batches)}"));
        _events.Add($"resource.refined:{refineryId}:batches={batches}:inputs={inputsText}:outputs={outputsText}");
    }

    public void BuildBridge(string segmentId, string materialFacilityId, ResourceKind material, int materialCost, int workUnits)
    {
        if (materialCost <= 0 || workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(materialCost));
        var segment = Tracks.Segments.SingleOrDefault(item => item.Id == segmentId)
            ?? throw new InvalidOperationException($"Unknown track segment {segmentId}.");
        if (!segment.RequiresBridge) throw new InvalidOperationException($"Track segment {segmentId} does not require a bridge.");
        if (segment.IsOpen) throw new InvalidOperationException($"Bridge on {segmentId} is already complete.");
        EnsureFacilityAvailable(materialFacilityId);
        var stock = FacilityById(materialFacilityId);
        var completed = Math.Min(segment.BridgeWorkRequired, checked(segment.BridgeWorkCompleted + workUnits));
        stock.Stock.Remove(material, materialCost);
        segment.BridgeWorkCompleted = completed;
        _events.Add($"bridge.worked:{segmentId}:{segment.BridgeWorkCompleted}/{segment.BridgeWorkRequired}:{material}:{materialCost}");
    }

    private Facility FacilityById(string id) => _facilities.TryGetValue(id, out var facility)
        ? facility : throw new InvalidOperationException($"Unknown facility {id}.");
    private Vehicle VehicleById(string id) => _vehicles.TryGetValue(id, out var vehicle)
        ? vehicle : throw new InvalidOperationException($"Unknown vehicle {id}.");
    private Facility FacilityAt(string id, FacilityKind kind)
    {
        EnsureFacilityAvailable(id);
        var facility = FacilityById(id);
        if (facility.Kind != kind) throw new InvalidOperationException($"Facility {id} is {facility.Kind}, expected {kind}.");
        return facility;
    }
    private static void RequireCoLocated(Vehicle vehicle, Facility facility)
    {
        if (vehicle.NodeId != facility.NodeId) throw new InvalidOperationException($"Vehicle {vehicle.Id} and facility {facility.Id} are not co-located.");
    }
    private static void RequireTool(Vehicle vehicle, VehicleTool tool)
    {
        if ((vehicle.Tools & tool) != tool) throw new InvalidOperationException($"Vehicle {vehicle.Id} lacks required tool {tool}.");
    }


    internal void RecordConstructionEvent(string value) => _events.Add(value);

    private VehicleManufacturingSystem? _vehicleManufacturing;

    /// <summary>Factory-backed typed vehicle production, with output entering commissioning uncommissioned.</summary>
    public VehicleManufacturingSystem VehicleManufacturing => _vehicleManufacturing ??= new VehicleManufacturingSystem(this);
}
