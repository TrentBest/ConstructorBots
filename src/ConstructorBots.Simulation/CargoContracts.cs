using System.Collections.ObjectModel;

namespace ConstructorBots.Simulation;

/// <summary>
/// Immutable, positive-quantity cargo batch shared by every transport mode.
/// It describes what is handed off, not how a carrier moves it.
/// </summary>
public sealed class CargoManifest
{
    private readonly ReadOnlyDictionary<ResourceKind, int> _items;

    public CargoManifest(IEnumerable<KeyValuePair<ResourceKind, int>> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var normalized = new SortedDictionary<ResourceKind, int>();
        foreach (var (resource, quantity) in items)
        {
            if (!Enum.IsDefined(resource)) throw new ArgumentOutOfRangeException(nameof(items), $"Unknown resource kind {resource}.");
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(items), "Manifest quantities must be positive.");
            normalized[resource] = checked(normalized.GetValueOrDefault(resource) + quantity);
        }

        if (normalized.Count == 0) throw new ArgumentException("A cargo manifest must contain at least one resource.", nameof(items));
        TotalQuantity = normalized.Values.Aggregate(0, (total, quantity) => checked(total + quantity));
        _items = new ReadOnlyDictionary<ResourceKind, int>(normalized);
    }

    public IReadOnlyDictionary<ResourceKind, int> Items => _items;
    public int TotalQuantity { get; }

    public static CargoManifest Single(ResourceKind resource, int quantity) =>
        new([new KeyValuePair<ResourceKind, int>(resource, quantity)]);
}

public enum CargoEndpointKind { Mine, Facility, Vehicle }

/// <summary>A named physical endpoint in a cargo handoff; it is independent of transport mode.</summary>
public sealed record CargoEndpoint
{
    public CargoEndpoint(CargoEndpointKind kind, string id)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Cargo endpoint ID is required.", nameof(id));
        Kind = kind;
        Id = id;
    }

    public CargoEndpointKind Kind { get; }
    public string Id { get; }
}

/// <summary>
/// Evidence of one completed physical handoff. This is not a financial receipt,
/// route reservation, shipment order, or proof of an entire journey.
/// </summary>
public sealed record CargoTransferReceipt
{
    public CargoTransferReceipt(string id, CargoEndpoint source, CargoEndpoint destination,
        string carrierId, CargoManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Cargo transfer receipt ID is required.", nameof(id));
        if (source is null) throw new ArgumentNullException(nameof(source));
        if (destination is null) throw new ArgumentNullException(nameof(destination));
        if (source == destination) throw new ArgumentException("A physical handoff requires distinct source and destination endpoints.");
        if (string.IsNullOrWhiteSpace(carrierId)) throw new ArgumentException("Cargo carrier ID is required.", nameof(carrierId));
        Id = id;
        Source = source;
        Destination = destination;
        CarrierId = carrierId;
        Manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
    }

    public string Id { get; }
    public CargoEndpoint Source { get; }
    public CargoEndpoint Destination { get; }
    public string CarrierId { get; }
    public CargoManifest Manifest { get; }
}
