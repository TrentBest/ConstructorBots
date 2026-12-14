namespace ConstructorBots.Simulation;

public enum IntersectionDirection { A, B }
public enum IntersectionReservationStatus { Requested, Granted, Occupied, Cleared, Cancelled }

public sealed record IntersectionReservation(
    string Id,
    string IntersectionId,
    string VehicleId,
    IntersectionDirection Direction,
    string IncomingSegmentId,
    string OutgoingSegmentId,
    IntersectionReservationStatus Status,
    int RemainingTicks);

public sealed class AtGradeIntersection
{
    private readonly HashSet<string> _approachA;
    private readonly HashSet<string> _approachB;
    private readonly Queue<string> _queueA = new();
    private readonly Queue<string> _queueB = new();
    private readonly Dictionary<string, IntersectionReservation> _reservations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _reservationByVehicle = new(StringComparer.Ordinal);
    private int _nextSequence = 1;
    private IntersectionDirection _nextDirection = IntersectionDirection.A;
    private string? _occupantId;
    private int _remainingTicks;

    public string Id { get; }
    public string NodeId { get; }
    public int TraversalTicks { get; }
    public IReadOnlyList<IntersectionReservation> Reservations => _reservations.Values.OrderBy(item => int.Parse(item.Id[(item.Id.LastIndexOf('-') + 1)..], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    public IntersectionReservation? Occupant => _occupantId is not null ? _reservations[_occupantId] : null;

    internal AtGradeIntersection(string id, string nodeId, IEnumerable<string> approachA, IEnumerable<string> approachB, int traversalTicks)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nodeId)) throw new ArgumentException("Intersection and node IDs are required.");
        if (traversalTicks <= 0) throw new ArgumentOutOfRangeException(nameof(traversalTicks));
        Id = id;
        NodeId = nodeId;
        TraversalTicks = traversalTicks;
        _approachA = new HashSet<string>(approachA, StringComparer.Ordinal);
        _approachB = new HashSet<string>(approachB, StringComparer.Ordinal);
        if (_approachA.Count == 0 || _approachB.Count == 0 || _approachA.Overlaps(_approachB))
            throw new ArgumentException("Each direction needs distinct, non-empty incoming approach segments.");
    }

    internal IntersectionReservation Request(string vehicleId, string incomingSegmentId, string outgoingSegmentId, int remainingTicks)
    {
        if (_reservationByVehicle.ContainsKey(vehicleId)) throw new InvalidOperationException($"Vehicle {vehicleId} already has a reservation at intersection {Id}.");
        var direction = _approachA.Contains(incomingSegmentId) ? IntersectionDirection.A
            : _approachB.Contains(incomingSegmentId) ? IntersectionDirection.B
            : throw new InvalidOperationException($"Segment {incomingSegmentId} is not a registered approach to intersection {Id}.");
        var reservation = new IntersectionReservation($"{Id}-reservation-{_nextSequence++:D6}", Id, vehicleId, direction,
            incomingSegmentId, outgoingSegmentId, IntersectionReservationStatus.Requested, remainingTicks);
        _reservations.Add(reservation.Id, reservation);
        _reservationByVehicle.Add(vehicleId, reservation.Id);
        (direction == IntersectionDirection.A ? _queueA : _queueB).Enqueue(reservation.Id);
        return reservation;
    }

    internal IntersectionReservation? GrantNext()
    {
        if (_occupantId is not null) return null;
        var preferred = _nextDirection == IntersectionDirection.A ? _queueA : _queueB;
        var alternate = _nextDirection == IntersectionDirection.A ? _queueB : _queueA;
        var id = DequeueActive(preferred) ?? DequeueActive(alternate);
        if (id is null) return null;
        var granted = _reservations[id] with { Status = IntersectionReservationStatus.Granted };
        _reservations[id] = granted;
        _occupantId = id;
        _remainingTicks = granted.RemainingTicks;
        return granted;
    }

    internal void MarkOccupied(string reservationId) =>
        _reservations[reservationId] = _reservations[reservationId] with { Status = IntersectionReservationStatus.Occupied };

    internal IntersectionReservation ClearOccupant()
    {
        if (_occupantId is null) throw new InvalidOperationException($"Intersection {Id} has no occupant to clear.");
        var cleared = _reservations[_occupantId] with { Status = IntersectionReservationStatus.Cleared, RemainingTicks = 0 };
        _reservations[cleared.Id] = cleared;
        _reservationByVehicle.Remove(cleared.VehicleId);
        _occupantId = null;
        _remainingTicks = 0;
        _nextDirection = cleared.Direction == IntersectionDirection.A ? IntersectionDirection.B : IntersectionDirection.A;
        return cleared;
    }

    internal bool AdvanceOccupantTick()
    {
        if (_occupantId is null) return false;
        _remainingTicks--;
        var current = _reservations[_occupantId];
        _reservations[_occupantId] = current with { RemainingTicks = _remainingTicks };
        return _remainingTicks == 0;
    }

    internal IntersectionReservation Cancel(string reservationId)
    {
        if (!_reservations.TryGetValue(reservationId, out var reservation))
            throw new InvalidOperationException($"Unknown intersection reservation {reservationId}.");
        if (reservation.Status != IntersectionReservationStatus.Requested)
            throw new InvalidOperationException($"Reservation {reservationId} cannot be cancelled from state {reservation.Status}.");
        var cancelled = reservation with { Status = IntersectionReservationStatus.Cancelled };
        _reservations[reservationId] = cancelled;
        _reservationByVehicle.Remove(reservation.VehicleId);
        return cancelled;
    }

    private string? DequeueActive(Queue<string> queue)
    {
        while (queue.Count > 0)
        {
            var id = queue.Dequeue();
            if (_reservations[id].Status == IntersectionReservationStatus.Requested) return id;
        }
        return null;
    }

    internal bool HasVehicleReservation(string vehicleId) => _reservationByVehicle.ContainsKey(vehicleId);
}

public sealed partial class Simulation
{
    private readonly Dictionary<string, AtGradeIntersection> _intersections = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _intersectionReservationByVehicle = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, AtGradeIntersection> Intersections => _intersections;

    public AtGradeIntersection RegisterAtGradeIntersection(
        string id, string nodeId, IReadOnlyCollection<string> approachASegmentIds,
        IReadOnlyCollection<string> approachBSegmentIds, int traversalTicks = 1)
    {
        if (!Tracks.Nodes.Any(node => node.Id == nodeId)) throw new InvalidOperationException($"Unknown intersection node {nodeId}.");
        var allApproaches = approachASegmentIds.Concat(approachBSegmentIds).ToArray();
        foreach (var segmentId in allApproaches)
        {
            var segment = Tracks.Segments.SingleOrDefault(item => item.Id == segmentId)
                ?? throw new InvalidOperationException($"Unknown intersection approach segment {segmentId}.");
            if (segment.A != nodeId && segment.B != nodeId)
                throw new InvalidOperationException($"Approach segment {segmentId} does not connect to intersection node {nodeId}.");
            if (segment.RequiresBridge)
                throw new InvalidOperationException("At-grade approaches cannot be bridge-gated segments.");
        }
        if (_intersections.ContainsKey(id)) throw new InvalidOperationException($"Duplicate intersection {id}.");
        var intersection = new AtGradeIntersection(id, nodeId, approachASegmentIds, approachBSegmentIds, traversalTicks);
        Tracks.RegisterControlledJunction(nodeId);
        _intersections.Add(id, intersection);
        _events.Add($"intersection.registered:{id}:{nodeId}:A={string.Join(",", approachASegmentIds.Order(StringComparer.Ordinal))}:B={string.Join(",", approachBSegmentIds.Order(StringComparer.Ordinal))}:ticks={traversalTicks}");
        return intersection;
    }

    public IntersectionReservation RequestIntersectionPassage(
        string intersectionId, string vehicleId, string incomingSegmentId, string outgoingSegmentId)
    {
        if (!_intersections.TryGetValue(intersectionId, out var intersection))
            throw new InvalidOperationException($"Unknown intersection {intersectionId}.");
        if (_intersectionReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has a pending intersection passage.");
        if (_liftBridgeReservationByVehicle.ContainsKey(vehicleId))
            throw new InvalidOperationException($"Vehicle {vehicleId} already has a pending lift-bridge transit.");
        var vehicle = VehicleById(vehicleId);
        EnsureVehicleCommissionedForOperations(vehicle);
        var incoming = Tracks.Segments.SingleOrDefault(item => item.Id == incomingSegmentId)
            ?? throw new InvalidOperationException($"Unknown incoming segment {incomingSegmentId}.");
        var outgoing = Tracks.Segments.SingleOrDefault(item => item.Id == outgoingSegmentId)
            ?? throw new InvalidOperationException($"Unknown outgoing segment {outgoingSegmentId}.");
        if (incoming.Other(intersection.NodeId) != vehicle.NodeId)
            throw new InvalidOperationException($"Vehicle {vehicleId} is not at the approach end of {incomingSegmentId}.");
        if (outgoing.A != intersection.NodeId && outgoing.B != intersection.NodeId)
            throw new InvalidOperationException($"Outgoing segment {outgoingSegmentId} does not leave intersection {intersectionId}.");
        if (incoming.Id == outgoing.Id || !incoming.IsOpen || !outgoing.IsOpen)
            throw new InvalidOperationException("A passage requires distinct, open incoming and outgoing segments.");
        var requiredEnergy = checked(incoming.EnergyCost + outgoing.EnergyCost);
        if (vehicle.Energy < requiredEnergy)
            throw new InvalidOperationException($"Vehicle {vehicleId} needs {requiredEnergy} energy for the passage but has {vehicle.Energy}.");
        var reservation = intersection.Request(vehicleId, incomingSegmentId, outgoingSegmentId, intersection.TraversalTicks);
        _intersectionReservationByVehicle.Add(vehicleId, reservation.Id);
        _events.Add($"intersection.requested:{reservation.Id}:{vehicleId}:{reservation.Direction}:{incomingSegmentId}->{outgoingSegmentId}");
        return reservation;
    }

    public IntersectionReservation CancelIntersectionPassage(string intersectionId, string reservationId)
    {
        if (!_intersections.TryGetValue(intersectionId, out var intersection))
            throw new InvalidOperationException($"Unknown intersection {intersectionId}.");
        var reservation = intersection.Cancel(reservationId);
        _intersectionReservationByVehicle.Remove(reservation.VehicleId);
        _events.Add($"intersection.cancelled:{reservation.Id}:{reservation.VehicleId}");
        return reservation;
    }

    public void AdvanceTrafficTick()
    {
        foreach (var intersection in _intersections.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var occupant = intersection.Occupant;
            if (occupant is not null)
            {
                if (intersection.AdvanceOccupantTick())
                {
                    var vehicle = VehicleById(occupant.VehicleId);
                    var outgoing = Tracks.Segments.Single(item => item.Id == occupant.OutgoingSegmentId);
                    vehicle.Energy -= outgoing.EnergyCost;
                    vehicle.NodeId = outgoing.Other(intersection.NodeId);
                    var cleared = intersection.ClearOccupant();
                    _intersectionReservationByVehicle.Remove(vehicle.Id);
                    _events.Add($"intersection.cleared:{cleared.Id}:{vehicle.Id}:{vehicle.NodeId}:energy={vehicle.Energy}");
                }
                continue;
            }

            var granted = intersection.GrantNext();
            if (granted is null) continue;
            var enteringVehicle = VehicleById(granted.VehicleId);
            var incoming = Tracks.Segments.Single(item => item.Id == granted.IncomingSegmentId);
            enteringVehicle.Energy -= incoming.EnergyCost;
            enteringVehicle.NodeId = intersection.NodeId;
            intersection.MarkOccupied(granted.Id);
            _events.Add($"intersection.granted:{granted.Id}:{granted.Direction}");
            _events.Add($"intersection.occupied:{granted.Id}:{enteringVehicle.Id}:{intersection.NodeId}:ticks={intersection.TraversalTicks}");
        }
        AdvanceLiftBridgeTrafficTick();
    }
}
