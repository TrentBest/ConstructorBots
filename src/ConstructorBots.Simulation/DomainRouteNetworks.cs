namespace ConstructorBots.Simulation;

/// <summary>
/// A named waypoint in an air-route graph. Coordinates and altitude are simulation-space
/// values; they are not geographic coordinates or measured flight envelopes.
/// </summary>
public sealed record AirWaypoint(string Id, int X, int Y, int Altitude);

/// <summary>
/// A directed, domain-tagged air corridor. EnergyCost is an owner-defined deterministic
/// simulation cost, not an aircraft performance estimate.
/// </summary>
public sealed record AirCorridor(
    string Id, string FromWaypointId, string ToWaypointId, int EnergyCost,
    int MinimumAltitude, int MaximumAltitude, VehicleDomain Domain = VehicleDomain.Air);

/// <summary>
/// A named waypoint in a water-route graph. Depth is an owner-defined simulation unit,
/// not a measured nautical chart or hydrodynamic clearance.
/// </summary>
public sealed record WaterWaypoint(string Id, int X, int Y, int Depth);

/// <summary>
/// A directed, domain-tagged waterway. EnergyCost is an owner-defined deterministic
/// simulation cost, not a vessel performance estimate.
/// </summary>
public sealed record WaterwaySegment(
    string Id, string FromWaypointId, string ToWaypointId, int EnergyCost,
    int MinimumDepth, VehicleDomain Domain = VehicleDomain.Water);

internal sealed class DirectedRouteTopology
{
    private readonly HashSet<string> _waypoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string From, string To, int Cost)> _legs = new(StringComparer.Ordinal);

    public void AddWaypoint(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A route waypoint needs an ID.", nameof(id));
        if (!_waypoints.Add(id)) throw new InvalidOperationException($"Duplicate route waypoint {id}.");
    }

    public void AddLeg(string id, string from, string to, int cost)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(from)
            || string.IsNullOrWhiteSpace(to) || StringComparer.Ordinal.Equals(from, to))
            throw new ArgumentException("A route leg needs an ID and two distinct waypoint IDs.");
        if (cost <= 0) throw new ArgumentOutOfRangeException(nameof(cost));
        if (!_waypoints.Contains(from) || !_waypoints.Contains(to))
            throw new InvalidOperationException($"Route leg {id} references an unknown waypoint.");
        if (!_legs.TryAdd(id, (from, to, cost)))
            throw new InvalidOperationException($"Duplicate route leg {id}.");
    }

    public IReadOnlyList<string> FindRoute(string start, string destination)
    {
        EnsureWaypoint(start, "start");
        EnsureWaypoint(destination, "destination");
        if (StringComparer.Ordinal.Equals(start, destination)) return Array.Empty<string>();

        var distances = new Dictionary<string, int>(StringComparer.Ordinal) { [start] = 0 };
        var previous = new Dictionary<string, (string Waypoint, string Leg)>(StringComparer.Ordinal);
        var comparer = Comparer<(int Cost, string Waypoint)>.Create((a, b) =>
        {
            var cost = a.Cost.CompareTo(b.Cost);
            return cost != 0 ? cost : StringComparer.Ordinal.Compare(a.Waypoint, b.Waypoint);
        });
        var frontier = new SortedSet<(int Cost, string Waypoint)>(comparer) { (0, start) };

        while (frontier.Count > 0)
        {
            var current = frontier.Min;
            frontier.Remove(current);
            if (!distances.TryGetValue(current.Waypoint, out var best) || best != current.Cost) continue;
            if (StringComparer.Ordinal.Equals(current.Waypoint, destination)) break;

            foreach (var leg in _legs.Where(pair => pair.Value.From == current.Waypoint)
                .OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var nextCost = checked(current.Cost + leg.Value.Cost);
                if (distances.TryGetValue(leg.Value.To, out var known) && nextCost >= known) continue;
                if (distances.TryGetValue(leg.Value.To, out known)) frontier.Remove((known, leg.Value.To));
                distances[leg.Value.To] = nextCost;
                previous[leg.Value.To] = (current.Waypoint, leg.Key);
                frontier.Add((nextCost, leg.Value.To));
            }
        }

        if (!distances.ContainsKey(destination))
            throw new InvalidOperationException($"No directed route connects {start} to {destination}.");

        var route = new List<string>();
        var cursor = destination;
        while (!StringComparer.Ordinal.Equals(cursor, start))
        {
            var step = previous[cursor];
            route.Add(step.Leg);
            cursor = step.Waypoint;
        }
        route.Reverse();
        return Array.AsReadOnly(route.ToArray());
    }

    public IReadOnlyList<string> ResolveRoute(string start, IReadOnlyList<string> orderedLegIds)
    {
        EnsureWaypoint(start, "start");
        ArgumentNullException.ThrowIfNull(orderedLegIds);
        if (orderedLegIds.Count == 0) throw new ArgumentException("A traversal route must contain at least one leg.", nameof(orderedLegIds));
        var cursor = start;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in orderedLegIds)
        {
            if (!seen.Add(id)) throw new InvalidOperationException($"Route leg {id} is repeated.");
            if (!_legs.TryGetValue(id, out var leg)) throw new InvalidOperationException($"Unknown route leg {id}.");
            if (!StringComparer.Ordinal.Equals(leg.From, cursor))
                throw new InvalidOperationException($"Route leg {id} does not continue from waypoint {cursor} in the declared direction.");
            cursor = leg.To;
        }
        return Array.AsReadOnly(orderedLegIds.ToArray());
    }

    private void EnsureWaypoint(string id, string role)
    {
        if (string.IsNullOrWhiteSpace(id) || !_waypoints.Contains(id))
            throw new InvalidOperationException($"Unknown route {role} waypoint {id}.");
    }
}

/// <summary>
/// Directed Air-only waypoint topology. Route resolution is deterministic and validates
/// direction and continuity; it does not simulate lift, weather, aerodynamics, or flightworthiness.
/// </summary>
public sealed class AirRouteNetwork
{
    private readonly Dictionary<string, AirWaypoint> _waypoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AirCorridor> _corridors = new(StringComparer.Ordinal);
    private readonly DirectedRouteTopology _topology = new();

    public IReadOnlyCollection<AirWaypoint> Waypoints => _waypoints.Values;
    public IReadOnlyCollection<AirCorridor> Corridors => _corridors.Values;

    public void AddWaypoint(AirWaypoint waypoint)
    {
        ArgumentNullException.ThrowIfNull(waypoint);
        if (string.IsNullOrWhiteSpace(waypoint.Id)) throw new ArgumentException("An air waypoint needs an ID.", nameof(waypoint));
        if (waypoint.Altitude < 0) throw new ArgumentOutOfRangeException(nameof(waypoint));
        _topology.AddWaypoint(waypoint.Id);
        _waypoints.Add(waypoint.Id, waypoint);
    }

    public void Add(AirCorridor corridor)
    {
        ArgumentNullException.ThrowIfNull(corridor);
        if (corridor.Domain != VehicleDomain.Air) throw new InvalidOperationException("An air route network accepts Air corridors only.");
        if (corridor.MinimumAltitude < 0 || corridor.MaximumAltitude < corridor.MinimumAltitude)
            throw new ArgumentOutOfRangeException(nameof(corridor));
        if (!_waypoints.TryGetValue(corridor.FromWaypointId, out var from)
            || !_waypoints.TryGetValue(corridor.ToWaypointId, out var to))
            throw new InvalidOperationException($"Air corridor {corridor.Id} references an unknown waypoint.");
        if (from.Altitude < corridor.MinimumAltitude || from.Altitude > corridor.MaximumAltitude
            || to.Altitude < corridor.MinimumAltitude || to.Altitude > corridor.MaximumAltitude)
            throw new InvalidOperationException($"Air corridor {corridor.Id} altitude envelope excludes an endpoint.");
        _topology.AddLeg(corridor.Id, corridor.FromWaypointId, corridor.ToWaypointId, corridor.EnergyCost);
        _corridors.Add(corridor.Id, corridor);
    }

    public IReadOnlyList<string> FindRoute(string startWaypointId, string destinationWaypointId) =>
        _topology.FindRoute(startWaypointId, destinationWaypointId);

    public IReadOnlyList<AirCorridor> ResolveRoute(string startWaypointId, IReadOnlyList<string> orderedCorridorIds) =>
        Array.AsReadOnly(_topology.ResolveRoute(startWaypointId, orderedCorridorIds)
            .Select(id => _corridors[id]).ToArray());
}

/// <summary>
/// Directed Water-only waypoint topology. Route resolution is deterministic and validates
/// direction and continuity; it does not simulate buoyancy, currents, hydrodynamics, or seaworthiness.
/// </summary>
public sealed class WaterRouteNetwork
{
    private readonly Dictionary<string, WaterWaypoint> _waypoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WaterwaySegment> _waterways = new(StringComparer.Ordinal);
    private readonly DirectedRouteTopology _topology = new();

    public IReadOnlyCollection<WaterWaypoint> Waypoints => _waypoints.Values;
    public IReadOnlyCollection<WaterwaySegment> Waterways => _waterways.Values;

    public void AddWaypoint(WaterWaypoint waypoint)
    {
        ArgumentNullException.ThrowIfNull(waypoint);
        if (string.IsNullOrWhiteSpace(waypoint.Id)) throw new ArgumentException("A water waypoint needs an ID.", nameof(waypoint));
        if (waypoint.Depth < 0) throw new ArgumentOutOfRangeException(nameof(waypoint));
        _topology.AddWaypoint(waypoint.Id);
        _waypoints.Add(waypoint.Id, waypoint);
    }

    public void Add(WaterwaySegment segment)
    {
        ArgumentNullException.ThrowIfNull(segment);
        if (segment.Domain != VehicleDomain.Water) throw new InvalidOperationException("A water route network accepts Water segments only.");
        if (segment.MinimumDepth < 0) throw new ArgumentOutOfRangeException(nameof(segment));
        if (!_waypoints.TryGetValue(segment.FromWaypointId, out var from)
            || !_waypoints.TryGetValue(segment.ToWaypointId, out var to))
            throw new InvalidOperationException($"Waterway {segment.Id} references an unknown waypoint.");
        if (from.Depth < segment.MinimumDepth || to.Depth < segment.MinimumDepth)
            throw new InvalidOperationException($"Waterway {segment.Id} minimum depth exceeds an endpoint's available depth.");
        _topology.AddLeg(segment.Id, segment.FromWaypointId, segment.ToWaypointId, segment.EnergyCost);
        _waterways.Add(segment.Id, segment);
    }

    public IReadOnlyList<string> FindRoute(string startWaypointId, string destinationWaypointId) =>
        _topology.FindRoute(startWaypointId, destinationWaypointId);

    public IReadOnlyList<WaterwaySegment> ResolveRoute(string startWaypointId, IReadOnlyList<string> orderedWaterwayIds) =>
        Array.AsReadOnly(_topology.ResolveRoute(startWaypointId, orderedWaterwayIds)
            .Select(id => _waterways[id]).ToArray());
}
