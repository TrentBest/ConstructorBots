namespace ConstructorBots.Simulation;

public enum LiftBridgeState
{
    LoweredOpenToTraffic,
    DrainingTraffic,
    RaisedOpenToVessel,
    LoweringToTraffic
}

public enum BridgeTransitStatus { Queued, OccupyingSpan, Cleared, Cancelled }

public sealed record BridgeTransitReservation(
    string Id, string BridgeId, string VehicleId, string OriginNodeId, string DestinationNodeId,
    BridgeTransitStatus Status, int RemainingTicks);

/// <summary>
/// Deterministic operational controller for one already-constructed lift-bridge span.
/// It models traffic admission and vessel interruption, not water physics or structural safety.
/// </summary>
public sealed record LiftBridgeCrossingState(
    int SchemaVersion, string Id, string SegmentId, string NodeA, string NodeB, int TraversalTicks,
    LiftBridgeState State, int NextSequence, IReadOnlyList<BridgeTransitReservation> Reservations,
    IReadOnlyList<string> Queue, string? OccupantId, int RemainingTicks);

public sealed class LiftBridgeCrossing
{
    private readonly SortedDictionary<string, BridgeTransitReservation> _reservations = new(StringComparer.Ordinal);
    private readonly Queue<string> _queue = new();
    private int _nextSequence = 1;
    private string? _occupantId;
    private int _remainingTicks;

    internal LiftBridgeCrossing(string id, string segmentId, string nodeA, string nodeB, int traversalTicks)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(segmentId))
            throw new ArgumentException("Bridge and segment IDs are required.");
        if (traversalTicks <= 0) throw new ArgumentOutOfRangeException(nameof(traversalTicks));
        Id = id;
        SegmentId = segmentId;
        NodeA = nodeA;
        NodeB = nodeB;
        TraversalTicks = traversalTicks;
    }

    public string Id { get; }
    public string SegmentId { get; }
    public string NodeA { get; }
    public string NodeB { get; }
    public int TraversalTicks { get; }
    public LiftBridgeState State { get; internal set; } = LiftBridgeState.LoweredOpenToTraffic;
    public BridgeTransitReservation? Occupant => _occupantId is null ? null : _reservations[_occupantId];
    public IReadOnlyList<BridgeTransitReservation> Reservations => _reservations.Values.ToArray();
    public int QueuedCount => _reservations.Values.Count(item => item.Status == BridgeTransitStatus.Queued);

    public LiftBridgeCrossingState CaptureState() => new(
        1, Id, SegmentId, NodeA, NodeB, TraversalTicks, State, _nextSequence,
        Array.AsReadOnly(_reservations.Values.ToArray()), Array.AsReadOnly(_queue.ToArray()),
        _occupantId, _remainingTicks);

    /// <summary>Restores a detached controller component; Simulation vehicle/track ownership is validated by its aggregate.</summary>
    public static LiftBridgeCrossing RestoreState(LiftBridgeCrossingState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1) throw new ArgumentException($"Unsupported lift-bridge state schema {state.SchemaVersion}.", nameof(state));
        if (string.IsNullOrWhiteSpace(state.Id) || string.IsNullOrWhiteSpace(state.SegmentId)
            || string.IsNullOrWhiteSpace(state.NodeA) || string.IsNullOrWhiteSpace(state.NodeB)
            || state.NodeA == state.NodeB || state.TraversalTicks <= 0 || state.NextSequence <= 0
            || !Enum.IsDefined(state.State) || state.Reservations is null || state.Queue is null)
            throw new ArgumentException("Lift-bridge state contains invalid identity, configuration, or collections.", nameof(state));

        var restored = new LiftBridgeCrossing(state.Id, state.SegmentId, state.NodeA, state.NodeB, state.TraversalTicks)
        { State = state.State };
        string? previousId = null;
        var maxSequence = 0;
        foreach (var reservation in state.Reservations)
        {
            if (reservation is null || string.IsNullOrWhiteSpace(reservation.Id)
                || reservation.BridgeId != state.Id || string.IsNullOrWhiteSpace(reservation.VehicleId)
                || string.IsNullOrWhiteSpace(reservation.OriginNodeId) || string.IsNullOrWhiteSpace(reservation.DestinationNodeId)
                || !((reservation.OriginNodeId == state.NodeA && reservation.DestinationNodeId == state.NodeB)
                    || (reservation.OriginNodeId == state.NodeB && reservation.DestinationNodeId == state.NodeA))
                || !Enum.IsDefined(reservation.Status) || reservation.RemainingTicks < 0
                || reservation.RemainingTicks > state.TraversalTicks
                || (reservation.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.Cancelled
                    ? reservation.RemainingTicks != state.TraversalTicks
                    : reservation.Status == BridgeTransitStatus.Cleared
                        ? reservation.RemainingTicks != 0 : reservation.RemainingTicks <= 0)
                || (previousId is not null && StringComparer.Ordinal.Compare(previousId, reservation.Id) >= 0)
                || !reservation.Id.StartsWith(state.Id + "-transit-", StringComparison.Ordinal)
                || !int.TryParse(reservation.Id[(state.Id.Length + 9)..], out var sequence) || sequence <= 0
                || reservation.Id != $"{state.Id}-transit-{sequence:D6}")
                throw new ArgumentException("Lift-bridge reservations must be valid, unique, and in canonical order.", nameof(state));
            restored._reservations.Add(reservation.Id, reservation);
            previousId = reservation.Id;
            maxSequence = Math.Max(maxSequence, sequence);
        }
        if (state.NextSequence <= maxSequence)
            throw new ArgumentException("Lift-bridge next sequence must exceed every captured reservation.", nameof(state));
        if (state.Queue.Any(string.IsNullOrWhiteSpace) || state.Queue.Distinct(StringComparer.Ordinal).Count() != state.Queue.Count
            || state.Queue.Any(id => !restored._reservations.TryGetValue(id, out var item)
                || item.Status is not (BridgeTransitStatus.Queued or BridgeTransitStatus.Cancelled)))
            throw new ArgumentException("Lift-bridge queue contains an invalid, duplicate, or non-queued reservation.", nameof(state));
        var queuedIds = restored._reservations.Values.Where(x => x.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.Cancelled)
            .Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        if (!queuedIds.SetEquals(state.Queue))
            throw new ArgumentException("Lift-bridge queue must preserve every queued request and cancelled tombstone.", nameof(state));
        var occupants = restored._reservations.Values.Where(x => x.Status == BridgeTransitStatus.OccupyingSpan).ToArray();
        if (occupants.Length > 1 || (occupants.Length == 0) != (state.OccupantId is null)
            || (occupants.Length == 1 && (occupants[0].Id != state.OccupantId
                || occupants[0].RemainingTicks <= 0 || occupants[0].RemainingTicks != state.RemainingTicks))
            || (occupants.Length == 0 && state.RemainingTicks != 0))
            throw new ArgumentException("Lift-bridge occupant and remaining-tick state is inconsistent.", nameof(state));
        if (restored._reservations.Values.Where(x => x.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.OccupyingSpan)
            .GroupBy(x => x.VehicleId, StringComparer.Ordinal).Any(group => group.Count() != 1))
            throw new ArgumentException("A vehicle cannot hold multiple active reservations at one lift bridge.", nameof(state));
        restored._queue.Clear();
        foreach (var id in state.Queue) restored._queue.Enqueue(id);
        restored._nextSequence = state.NextSequence;
        restored._occupantId = state.OccupantId;
        restored._remainingTicks = state.RemainingTicks;
        return restored;
    }


    internal BridgeTransitReservation Request(string vehicleId, string origin, string destination)
    {
        if (_reservations.Values.Any(item => item.VehicleId == vehicleId
            && item.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.OccupyingSpan))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has a pending transit at bridge {Id}.");
        var reservation = new BridgeTransitReservation(
            $"{Id}-transit-{_nextSequence++:D6}", Id, vehicleId, origin, destination,
            BridgeTransitStatus.Queued, TraversalTicks);
        _reservations.Add(reservation.Id, reservation);
        _queue.Enqueue(reservation.Id);
        return reservation;
    }

    internal BridgeTransitReservation? BeginNext()
    {
        if (State != LiftBridgeState.LoweredOpenToTraffic || _occupantId is not null) return null;
        while (_queue.Count > 0)
        {
            var id = _queue.Dequeue();
            var request = _reservations[id];
            if (request.Status != BridgeTransitStatus.Queued) continue;
            var occupying = request with { Status = BridgeTransitStatus.OccupyingSpan };
            _reservations[id] = occupying;
            _occupantId = id;
            _remainingTicks = TraversalTicks;
            return occupying;
        }
        return null;
    }

    internal bool AdvanceOccupantTick()
    {
        if (_occupantId is null) return false;
        _remainingTicks--;
        var current = _reservations[_occupantId];
        _reservations[_occupantId] = current with { RemainingTicks = _remainingTicks };
        return _remainingTicks == 0;
    }

    internal BridgeTransitReservation ClearOccupant()
    {
        if (_occupantId is null) throw new InvalidOperationException($"Bridge {Id} has no span occupant.");
        var cleared = _reservations[_occupantId] with { Status = BridgeTransitStatus.Cleared, RemainingTicks = 0 };
        _reservations[cleared.Id] = cleared;
        _occupantId = null;
        _remainingTicks = 0;
        return cleared;
    }

    internal BridgeTransitReservation Cancel(string reservationId)
    {
        if (!_reservations.TryGetValue(reservationId, out var request))
            throw new InvalidOperationException($"Unknown bridge transit reservation {reservationId}.");
        if (request.Status != BridgeTransitStatus.Queued)
            throw new InvalidOperationException($"Bridge transit {reservationId} cannot be cancelled from {request.Status}.");
        var cancelled = request with { Status = BridgeTransitStatus.Cancelled };
        _reservations[reservationId] = cancelled;
        return cancelled;
    }

    internal void RequestVesselPassage()
    {
        if (State != LiftBridgeState.LoweredOpenToTraffic)
            throw new InvalidOperationException($"Bridge {Id} cannot accept a vessel request while {State}.");
        State = _occupantId is null
            ? LiftBridgeState.RaisedOpenToVessel
            : LiftBridgeState.DrainingTraffic;
    }

    internal void CompleteVesselPassage()
    {
        if (State != LiftBridgeState.RaisedOpenToVessel)
            throw new InvalidOperationException($"Bridge {Id} is not raised for a vessel.");
        State = LiftBridgeState.LoweringToTraffic;
    }

    internal void AdvanceMechanicalTick()
    {
        if (State == LiftBridgeState.LoweringToTraffic)
            State = LiftBridgeState.LoweredOpenToTraffic;
    }
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, LiftBridgeCrossing> _liftBridges = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _liftBridgeReservationByVehicle = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, LiftBridgeCrossing> LiftBridges => _liftBridges;

    public LiftBridgeCrossing RegisterLiftBridge(string id, string segmentId, int traversalTicks = 1)
    {
        if (_liftBridges.ContainsKey(id)) throw new InvalidOperationException($"Duplicate lift bridge {id}.");
        var segment = Tracks.Segments.SingleOrDefault(item => item.Id == segmentId)
            ?? throw new InvalidOperationException($"Unknown lift-bridge segment {segmentId}.");
        if (_liftBridges.Values.Any(item => item.SegmentId == segmentId))
            throw new InvalidOperationException($"Track segment {segmentId} already has a lift-bridge controller.");
        if (!segment.RequiresBridge || !segment.IsOpen)
            throw new InvalidOperationException("A lift bridge requires a completed bridge-gated track segment.");
        var bridge = new LiftBridgeCrossing(id, segment.Id, segment.A, segment.B, traversalTicks);
        _liftBridges.Add(id, bridge);
        _events.Add($"lift-bridge.registered:{id}:{segmentId}:ticks={traversalTicks}");
        return bridge;
    }

    public BridgeTransitReservation RequestBridgeTransit(string bridgeId, string vehicleId)
    {
        if (!_liftBridges.TryGetValue(bridgeId, out var bridge))
            throw new InvalidOperationException($"Unknown lift bridge {bridgeId}.");
        if (_liftBridgeReservationByVehicle.ContainsKey(vehicleId)
            || _intersectionReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has a pending controlled transit.");
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        var segment = Tracks.Segments.Single(item => item.Id == bridge.SegmentId);
        var destination = vehicle.NodeId == segment.A ? segment.B
            : vehicle.NodeId == segment.B ? segment.A
            : throw new InvalidOperationException($"Vehicle {vehicleId} is not at either safe holding node for bridge {bridgeId}.");
        if (!segment.IsOpen) throw new InvalidOperationException($"Bridge span {segment.Id} is not constructed.");
        if (vehicle.Energy < segment.EnergyCost)
            throw new InvalidOperationException($"Vehicle {vehicleId} needs {segment.EnergyCost} energy but has {vehicle.Energy}.");
        var reservation = bridge.Request(vehicleId, vehicle.NodeId, destination);
        _liftBridgeReservationByVehicle.Add(vehicleId, reservation.Id);
        _events.Add($"lift-bridge.queued:{reservation.Id}:{vehicleId}:{reservation.OriginNodeId}->{destination}");
        return reservation;
    }

    public BridgeTransitReservation CancelBridgeTransit(string bridgeId, string reservationId)
    {
        if (!_liftBridges.TryGetValue(bridgeId, out var bridge))
            throw new InvalidOperationException($"Unknown lift bridge {bridgeId}.");
        var reservation = bridge.Cancel(reservationId);
        _liftBridgeReservationByVehicle.Remove(reservation.VehicleId);
        _events.Add($"lift-bridge.cancelled:{reservation.Id}:{reservation.VehicleId}");
        return reservation;
    }

    public void RequestLiftBridgeVesselPassage(string bridgeId)
    {
        if (!_liftBridges.TryGetValue(bridgeId, out var bridge))
            throw new InvalidOperationException($"Unknown lift bridge {bridgeId}.");
        bridge.RequestVesselPassage();
        _events.Add($"lift-bridge.vessel-requested:{bridgeId}:{bridge.State}");
        if (bridge.State == LiftBridgeState.RaisedOpenToVessel)
            _events.Add($"lift-bridge.raised:{bridgeId}:span-clear");
    }

    public void CompleteLiftBridgeVesselPassage(string bridgeId)
    {
        if (!_liftBridges.TryGetValue(bridgeId, out var bridge))
            throw new InvalidOperationException($"Unknown lift bridge {bridgeId}.");
        bridge.CompleteVesselPassage();
        _events.Add($"lift-bridge.lowering:{bridgeId}");
    }

    private void AdvanceLiftBridgeTrafficTick()
    {
        foreach (var bridge in _liftBridges.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            if (bridge.State == LiftBridgeState.LoweringToTraffic)
            {
                bridge.AdvanceMechanicalTick();
                _events.Add($"lift-bridge.lowered:{bridge.Id}");
                continue;
            }

            if (bridge.Occupant is not null)
            {
                if (bridge.AdvanceOccupantTick())
                {
                    var cleared = bridge.ClearOccupant();
                    var vehicle = VehicleById(cleared.VehicleId);
                    var segment = Tracks.Segments.Single(item => item.Id == bridge.SegmentId);
                    vehicle.NodeId = cleared.DestinationNodeId;
                    vehicle.Energy -= segment.EnergyCost;
                    _liftBridgeReservationByVehicle.Remove(vehicle.Id);
                    _events.Add($"lift-bridge.cleared:{cleared.Id}:{vehicle.Id}:{vehicle.NodeId}:energy={vehicle.Energy}");
                    if (bridge.State == LiftBridgeState.DrainingTraffic)
                    {
                        bridge.State = LiftBridgeState.RaisedOpenToVessel;
                        _events.Add($"lift-bridge.raised:{bridge.Id}:span-clear");
                    }
                }
                continue;
            }

            if (bridge.State == LiftBridgeState.DrainingTraffic)
            {
                bridge.State = LiftBridgeState.RaisedOpenToVessel;
                _events.Add($"lift-bridge.raised:{bridge.Id}:span-clear");
                continue;
            }

            var granted = bridge.BeginNext();
            if (granted is not null)
                _events.Add($"lift-bridge.occupied:{granted.Id}:{granted.VehicleId}:ticks={bridge.TraversalTicks}");
        }
    }

    private void EnsureVehicleNotInLiftTransit(string vehicleId)
    {
        if (_liftBridgeReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} has a queued or active lift-bridge transit and cannot perform another command.");
    }
}
