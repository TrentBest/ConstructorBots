namespace ConstructorBots.Simulation;

/// <summary>
/// Traffic-controller aggregate snapshot. It deliberately references an already restored
/// vehicle and track graph; it is not a complete Simulation/world snapshot.
/// </summary>
public sealed record SimulationTrafficState(
    int SchemaVersion,
    IReadOnlyList<LiftBridgeCrossingState> LiftBridges,
    IReadOnlyList<AtGradeIntersectionState> Intersections);

public sealed partial class Simulation
{
    public SimulationTrafficState CaptureTrafficState() => new(
        1,
        Array.AsReadOnly(_liftBridges.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.CaptureState()).ToArray()),
        Array.AsReadOnly(_intersections.Values.OrderBy(x => x.Id, StringComparer.Ordinal)
            .Select(x => x.CaptureState()).ToArray()));

    /// <summary>
    /// Restores traffic controllers into an already populated Simulation whose vehicles and
    /// topology have been restored. All references and cross-controller reservations are
    /// validated before controller registries or controlled-junction topology are mutated.
    /// </summary>
    public void RestoreTrafficState(SimulationTrafficState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1 || state.LiftBridges is null || state.Intersections is null)
            throw new ArgumentException("Unsupported or incomplete Simulation traffic state.", nameof(state));
        if (_liftBridges.Count != 0 || _intersections.Count != 0
            || _liftBridgeReservationByVehicle.Count != 0 || _intersectionReservationByVehicle.Count != 0)
            throw new InvalidOperationException("Traffic state can only be restored into a Simulation with no registered traffic controllers.");
        if (state.LiftBridges.Any(x => x is null) || state.Intersections.Any(x => x is null)
            || !state.LiftBridges.Select(x => x.Id).SequenceEqual(state.LiftBridges.Select(x => x.Id).OrderBy(x => x, StringComparer.Ordinal))
            || !state.Intersections.Select(x => x.Id).SequenceEqual(state.Intersections.Select(x => x.Id).OrderBy(x => x, StringComparer.Ordinal))
            || state.LiftBridges.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != state.LiftBridges.Count
            || state.Intersections.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != state.Intersections.Count)
            throw new ArgumentException("Traffic controller collections must be non-null, unique, and in canonical ID order.", nameof(state));

        var bridges = state.LiftBridges.Select(LiftBridgeCrossing.RestoreState).ToArray();
        var intersections = state.Intersections.Select(AtGradeIntersection.RestoreState).ToArray();
        var activeVehicles = new HashSet<string>(StringComparer.Ordinal);
        var bridgeSegments = new HashSet<string>(StringComparer.Ordinal);
        var intersectionNodes = new HashSet<string>(StringComparer.Ordinal);
        var controlledNodes = Tracks.ControlledJunctionNodeIds.ToHashSet(StringComparer.Ordinal);

        foreach (var bridge in bridges)
        {
            if (!bridgeSegments.Add(bridge.SegmentId))
                throw new ArgumentException("A track segment cannot have multiple lift-bridge controllers.", nameof(state));
            var segment = Tracks.Segments.SingleOrDefault(x => x.Id == bridge.SegmentId);
            if (segment is null || !segment.RequiresBridge || !segment.IsOpen
                || segment.A != bridge.NodeA || segment.B != bridge.NodeB)
                throw new ArgumentException($"Lift bridge {bridge.Id} does not match a completed bridge-gated track segment.", nameof(state));
            if (bridge.State == LiftBridgeState.DrainingTraffic && bridge.Occupant is null
                || bridge.State is LiftBridgeState.RaisedOpenToVessel or LiftBridgeState.LoweringToTraffic
                    && bridge.Occupant is not null)
                throw new ArgumentException($"Lift bridge {bridge.Id} has an impossible mechanical/occupant combination.", nameof(state));
            foreach (var reservation in bridge.Reservations.Where(x =>
                x.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.OccupyingSpan))
            {
                if (!Vehicles.TryGetValue(reservation.VehicleId, out var vehicle)
                    || !activeVehicles.Add(vehicle.Id)
                    || vehicle.NodeId != reservation.OriginNodeId
                    || vehicle.Energy < segment.EnergyCost
                    || !((reservation.OriginNodeId == bridge.NodeA && reservation.DestinationNodeId == bridge.NodeB)
                        || (reservation.OriginNodeId == bridge.NodeB && reservation.DestinationNodeId == bridge.NodeA)))
                    throw new ArgumentException($"Lift bridge {bridge.Id} has an unresolved or conflicting vehicle reservation.", nameof(state));
            }
        }

        foreach (var intersection in intersections)
        {
            if (!intersectionNodes.Add(intersection.NodeId))
                throw new ArgumentException($"Intersection node {intersection.NodeId} is duplicated.", nameof(state));
            var junctionNode = Tracks.Nodes.SingleOrDefault(x => x.Id == intersection.NodeId);
            if (junctionNode is null || junctionNode.Layer != 0
                || Tracks.Segments.Count(x => x.A == intersection.NodeId || x.B == intersection.NodeId) < 3)
                throw new ArgumentException($"Intersection {intersection.Id} requires a surface node with at least three connected segments.", nameof(state));
            foreach (var approachId in intersection.CaptureState().ApproachA.Concat(intersection.CaptureState().ApproachB))
            {
                var approach = Tracks.Segments.SingleOrDefault(x => x.Id == approachId);
                if (approach is null || approach.RequiresBridge
                    || (approach.A != intersection.NodeId && approach.B != intersection.NodeId))
                    throw new ArgumentException($"Intersection {intersection.Id} has an invalid approach segment {approachId}.", nameof(state));
            }
            foreach (var reservation in intersection.Reservations.Where(x =>
                x.Status is IntersectionReservationStatus.Requested or IntersectionReservationStatus.Granted or IntersectionReservationStatus.Occupied))
            {
                var incoming = Tracks.Segments.SingleOrDefault(x => x.Id == reservation.IncomingSegmentId);
                var outgoing = Tracks.Segments.SingleOrDefault(x => x.Id == reservation.OutgoingSegmentId);
                if (incoming is null || incoming.RequiresBridge || !incoming.IsOpen
                    || incoming.Id == reservation.OutgoingSegmentId
                    || (incoming.A != intersection.NodeId && incoming.B != intersection.NodeId)
                    || outgoing is null || outgoing.RequiresBridge || !outgoing.IsOpen
                    || (outgoing.A != intersection.NodeId && outgoing.B != intersection.NodeId))
                    throw new ArgumentException($"Intersection {intersection.Id} has invalid incoming/outgoing topology.", nameof(state));
                if (!Vehicles.TryGetValue(reservation.VehicleId, out var vehicle)
                    || !activeVehicles.Add(vehicle.Id))
                    throw new ArgumentException($"Intersection {intersection.Id} has an unresolved or conflicting vehicle reservation.", nameof(state));
                var expectedVehicleNode = reservation.Status == IntersectionReservationStatus.Requested
                    ? incoming.Other(intersection.NodeId) : intersection.NodeId;
                var requiredRemainingEnergy = reservation.Status == IntersectionReservationStatus.Requested
                    ? checked(incoming.EnergyCost + outgoing.EnergyCost) : outgoing.EnergyCost;
                if (vehicle.NodeId != expectedVehicleNode || vehicle.Energy < requiredRemainingEnergy)
                    throw new ArgumentException($"Intersection {intersection.Id} vehicle position or remaining energy does not match reservation phase.", nameof(state));
            }
        }

        // A restored TrackNetworkState may already contain the controlled-junction IDs.
        // They must correspond exactly to the controllers being restored; otherwise the
        // topology/controller aggregate is incomplete or forged.
        if (controlledNodes.Except(intersectionNodes, StringComparer.Ordinal).Any())
            throw new ArgumentException("Track topology contains a controlled junction with no restored intersection controller.", nameof(state));

        // All state and cross-domain references have been checked. Register only nodes not
        // already marked controlled by a previously restored TrackNetworkState.
        foreach (var intersection in intersections)
            if (!controlledNodes.Contains(intersection.NodeId))
                Tracks.RegisterControlledJunction(intersection.NodeId);
        foreach (var bridge in bridges)
        {
            _liftBridges.Add(bridge.Id, bridge);
            foreach (var reservation in bridge.Reservations.Where(x =>
                x.Status is BridgeTransitStatus.Queued or BridgeTransitStatus.OccupyingSpan))
                _liftBridgeReservationByVehicle.Add(reservation.VehicleId, reservation.Id);
        }
        foreach (var intersection in intersections)
        {
            _intersections.Add(intersection.Id, intersection);
            foreach (var reservation in intersection.Reservations.Where(x =>
                x.Status is IntersectionReservationStatus.Requested or IntersectionReservationStatus.Granted or IntersectionReservationStatus.Occupied))
                _intersectionReservationByVehicle.Add(reservation.VehicleId, reservation.Id);
        }
    }
}
