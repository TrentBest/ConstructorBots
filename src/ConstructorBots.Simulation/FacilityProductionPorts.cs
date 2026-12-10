namespace ConstructorBots.Simulation;

public enum FacilityPortDirection
{
    Input,
    Output
}

/// <summary>
/// A typed facility boundary. BufferCapacity is a per-resource port envelope;
/// MaxTransferPerOperation is a declared transfer ceiling, not a throughput clock.
/// </summary>
public sealed record FacilityPort
{
    public string Id { get; }
    public ResourceKind Resource { get; }
    public FacilityPortDirection Direction { get; }
    public int BufferCapacity { get; }
    public int MaxTransferPerOperation { get; }

    public FacilityPort(
        string id,
        ResourceKind resource,
        FacilityPortDirection direction,
        int bufferCapacity,
        int maxTransferPerOperation)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("A facility port needs an ID.", nameof(id));
        if (!Enum.IsDefined(resource))
            throw new ArgumentOutOfRangeException(nameof(resource));
        if (!Enum.IsDefined(direction))
            throw new ArgumentOutOfRangeException(nameof(direction));
        if (bufferCapacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(bufferCapacity));
        if (maxTransferPerOperation <= 0 || maxTransferPerOperation > bufferCapacity)
            throw new ArgumentOutOfRangeException(nameof(maxTransferPerOperation));

        Id = id;
        Resource = resource;
        Direction = direction;
        BufferCapacity = bufferCapacity;
        MaxTransferPerOperation = maxTransferPerOperation;
    }
}

/// <summary>
/// A declared, point-to-point logical connection between compatible facility ports.
/// RouteSegmentIds are a read-only TrackNetwork route snapshot. This declaration does
/// not dispatch a vehicle, reserve traffic, move cargo, or create shared inventory.
/// </summary>
public sealed record FacilityPortConnection(
    string Id,
    string FromFacilityId,
    string FromPortId,
    string ToFacilityId,
    string ToPortId,
    ResourceKind Resource,
    int TransferLimitPerOperation,
    IReadOnlyList<string> RouteSegmentIds);

public sealed record FacilityProductionReadiness(
    string FacilityId,
    bool CanStartBatch,
    int Batches,
    IReadOnlyList<string> Blockers,
    IReadOnlyList<string> ConnectedInputPorts,
    IReadOnlyList<string> UnconnectedInputPorts,
    IReadOnlyList<string> ConnectedOutputPorts,
    IReadOnlyList<string> UnconnectedOutputPorts);

/// <summary>
/// Typed production boundaries and their logical topology. Physical cargo movement
/// remains owned by the existing vehicle, route, delivery-order, and receipt APIs.
/// </summary>
public sealed partial class Simulation
{
    private readonly Dictionary<(string FacilityId, string PortId), FacilityPort> _facilityPorts = new();
    private readonly Dictionary<string, FacilityPortConnection> _facilityPortConnections = new(StringComparer.Ordinal);

    public IReadOnlyCollection<FacilityPortConnection> FacilityPortConnections => _facilityPortConnections.Values;

    public IReadOnlyCollection<FacilityPort> GetFacilityPorts(string facilityId)
    {
        _ = FacilityById(facilityId);
        return _facilityPorts
            .Where(item => StringComparer.Ordinal.Equals(item.Key.FacilityId, facilityId))
            .OrderBy(item => item.Key.PortId, StringComparer.Ordinal)
            .Select(item => item.Value)
            .ToArray();
    }

    public void AddFacilityPort(string facilityId, FacilityPort port)
    {
        ArgumentNullException.ThrowIfNull(port);
        _ = FacilityById(facilityId);
        if (_facilityPorts.Any(item =>
            StringComparer.Ordinal.Equals(item.Key.FacilityId, facilityId)
            && item.Value.Resource == port.Resource
            && item.Value.Direction == port.Direction))
            throw new InvalidOperationException($"Facility {facilityId} already declares a {port.Direction} port for {port.Resource}.");
        var key = (facilityId, port.Id);
        if (!_facilityPorts.TryAdd(key, port))
            throw new InvalidOperationException($"Facility {facilityId} already has port {port.Id}.");
        _events.Add($"facility.port.added:{facilityId}:{port.Id}:{port.Direction}:{port.Resource}:buffer={port.BufferCapacity}:transfer={port.MaxTransferPerOperation}");
    }

    /// <summary>
    /// Declares one output-to-input edge when both endpoints carry the same resource
    /// and a deterministic open track route currently exists between their facilities.
    /// This is topology only; delivery orders remain the cargo-movement authority.
    /// </summary>
    public FacilityPortConnection ConnectFacilityPorts(
        string connectionId,
        string fromFacilityId,
        string fromPortId,
        string toFacilityId,
        string toPortId,
        int transferLimitPerOperation)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
            throw new ArgumentException("A port connection needs an ID.", nameof(connectionId));
        if (transferLimitPerOperation <= 0)
            throw new ArgumentOutOfRangeException(nameof(transferLimitPerOperation));
        if (_facilityPortConnections.ContainsKey(connectionId))
            throw new InvalidOperationException($"Duplicate facility port connection {connectionId}.");

        var fromFacility = FacilityById(fromFacilityId);
        var toFacility = FacilityById(toFacilityId);
        var from = FacilityPortById(fromFacilityId, fromPortId);
        var to = FacilityPortById(toFacilityId, toPortId);
        if (from.Direction != FacilityPortDirection.Output)
            throw new InvalidOperationException($"Port {fromFacilityId}/{fromPortId} is not an output port.");
        if (to.Direction != FacilityPortDirection.Input)
            throw new InvalidOperationException($"Port {toFacilityId}/{toPortId} is not an input port.");
        if (from.Resource != to.Resource)
            throw new InvalidOperationException($"Port resource mismatch: {from.Resource} cannot feed {to.Resource}.");
        if (transferLimitPerOperation > from.MaxTransferPerOperation
            || transferLimitPerOperation > to.MaxTransferPerOperation)
            throw new InvalidOperationException("Connection transfer limit exceeds an endpoint port limit.");
        if (_facilityPortConnections.Values.Any(item =>
            item.FromFacilityId == fromFacilityId && item.FromPortId == fromPortId))
            throw new InvalidOperationException($"Output port {fromFacilityId}/{fromPortId} is already connected.");
        if (_facilityPortConnections.Values.Any(item =>
            item.ToFacilityId == toFacilityId && item.ToPortId == toPortId))
            throw new InvalidOperationException($"Input port {toFacilityId}/{toPortId} already has a connection.");

        var route = Tracks.FindRoute(fromFacility.NodeId, toFacility.NodeId).ToArray();
        var connection = new FacilityPortConnection(
            connectionId, fromFacilityId, fromPortId, toFacilityId, toPortId,
            from.Resource, transferLimitPerOperation, Array.AsReadOnly(route));
        _facilityPortConnections.Add(connectionId, connection);
        _events.Add($"facility.port.connected:{connectionId}:{fromFacilityId}/{fromPortId}->{toFacilityId}/{toPortId}:{from.Resource}:route={string.Join(",", route)}");
        return connection;
    }

    public bool DisconnectFacilityPorts(string connectionId)
    {
        if (!_facilityPortConnections.Remove(connectionId, out var connection))
            return false;
        _events.Add($"facility.port.disconnected:{connectionId}:{connection.FromFacilityId}/{connection.FromPortId}->{connection.ToFacilityId}/{connection.ToPortId}");
        return true;
    }

    /// <summary>
    /// Evaluates whether the facility can accept one or more recipe batches using
    /// current stock and declared port/inventory envelopes. It does not run production.
    /// </summary>
    public FacilityProductionReadiness EvaluateProductionReadiness(
        string facilityId,
        Recipe recipe,
        int batches = 1)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (batches <= 0)
            throw new ArgumentOutOfRangeException(nameof(batches));
        var facility = FacilityById(facilityId);
        var ports = GetFacilityPorts(facilityId);
        var blockers = new List<string>();
        var requiredOutputs = new SortedDictionary<ResourceKind, int>();

        foreach (var (resource, quantity) in recipe.Inputs)
        {
            var required = checked(quantity * batches);
            var port = SinglePortFor(ports, resource, FacilityPortDirection.Input);
            if (port is null)
            {
                blockers.Add($"MissingInputPort:{resource}");
                continue;
            }
            if (facility.Stock[resource] > port.BufferCapacity)
                blockers.Add($"InputBufferExceeded:{resource}");
            if (required > port.MaxTransferPerOperation)
                blockers.Add($"InputTransferLimitExceeded:{resource}:required={required}:limit={port.MaxTransferPerOperation}");
            if (facility.Stock[resource] < required)
                blockers.Add($"InsufficientInput:{resource}:required={required}:available={facility.Stock[resource]}");
        }

        foreach (var (resource, quantity) in recipe.Outputs.Concat(recipe.Byproducts))
        {
            var required = checked(quantity * batches);
            requiredOutputs.Add(resource, required);
            var port = SinglePortFor(ports, resource, FacilityPortDirection.Output);
            if (port is null)
            {
                blockers.Add($"MissingOutputPort:{resource}");
                continue;
            }
            var consumedBeforeOutput = recipe.Inputs.TryGetValue(resource, out var inputQuantity)
                ? checked(inputQuantity * batches)
                : 0;
            var projectedBeforeOutput = Math.Max(0, facility.Stock[resource] - consumedBeforeOutput);
            var available = Math.Max(0, port.BufferCapacity - projectedBeforeOutput);
            if (required > port.MaxTransferPerOperation)
                blockers.Add($"OutputTransferLimitExceeded:{resource}:required={required}:limit={port.MaxTransferPerOperation}");
            if (required > available)
                blockers.Add($"OutputBufferFull:{resource}:required={required}:available={available}");
        }

        var consumedTotal = recipe.Inputs.Values.Aggregate(0, (total, quantity) => checked(total + checked(quantity * batches)));
        var producedTotal = requiredOutputs.Values.Aggregate(0, (total, quantity) => checked(total + quantity));
        var projectedTotal = checked(facility.Stock.TotalQuantity - consumedTotal + producedTotal);
        if (facility.Stock.Capacity is int capacity && projectedTotal > capacity)
            blockers.Add($"InventoryCapacityExceeded:required={projectedTotal}:capacity={capacity}");

        var connectedInputs = ports
            .Where(port => port.Direction == FacilityPortDirection.Input
                && _facilityPortConnections.Values.Any(connection =>
                    connection.ToFacilityId == facilityId && connection.ToPortId == port.Id))
            .Select(port => port.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var connectedOutputs = ports
            .Where(port => port.Direction == FacilityPortDirection.Output
                && _facilityPortConnections.Values.Any(connection =>
                    connection.FromFacilityId == facilityId && connection.FromPortId == port.Id))
            .Select(port => port.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        var requiredInputPorts = recipe.Inputs.Keys
            .Select(resource => SinglePortFor(ports, resource, FacilityPortDirection.Input)?.Id)
            .Where(id => id is not null).Cast<string>().ToHashSet(StringComparer.Ordinal);
        var requiredOutputPorts = requiredOutputs.Keys
            .Select(resource => SinglePortFor(ports, resource, FacilityPortDirection.Output)?.Id)
            .Where(id => id is not null).Cast<string>().ToHashSet(StringComparer.Ordinal);

        return new FacilityProductionReadiness(
            facilityId,
            blockers.Count == 0,
            batches,
            Array.AsReadOnly(blockers.ToArray()),
            Array.AsReadOnly(connectedInputs.Where(requiredInputPorts.Contains).ToArray()),
            Array.AsReadOnly(requiredInputPorts.Except(connectedInputs, StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray()),
            Array.AsReadOnly(connectedOutputs.Where(requiredOutputPorts.Contains).ToArray()),
            Array.AsReadOnly(requiredOutputPorts.Except(connectedOutputs, StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).ToArray()));
    }

    private FacilityPort? SinglePortFor(
        IReadOnlyCollection<FacilityPort> ports,
        ResourceKind resource,
        FacilityPortDirection direction)
    {
        var matches = ports.Where(port => port.Resource == resource && port.Direction == direction).ToArray();
        if (matches.Length > 1)
            throw new InvalidOperationException($"Facility has ambiguous {direction} ports for {resource}; this slice requires one typed port per resource and direction.");
        return matches.SingleOrDefault();
    }

    private FacilityPort FacilityPortById(string facilityId, string portId) =>
        _facilityPorts.TryGetValue((facilityId, portId), out var port)
            ? port
            : throw new InvalidOperationException($"Unknown facility port {facilityId}/{portId}.");
}
