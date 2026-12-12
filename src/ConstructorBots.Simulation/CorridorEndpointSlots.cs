namespace ConstructorBots.Simulation;

/// <summary>Owner-declared role for a route endpoint slot. This is not a construction or access grant.</summary>
public enum CorridorEndpointKind
{
    HeadquartersEntrance,
    ResourceEdge
}

/// <summary>Outward cardinal direction declared by the endpoint owner.</summary>
public enum CorridorEdgeDirection
{
    North,
    East,
    South,
    West
}

/// <summary>
/// A named endpoint slot supplied by its owning gameplay object. Position uses the
/// coordinate frame and length unit declared by the associated world snapshot.
/// Availability is caller-declared; this type does not reserve or mutate the slot.
/// </summary>
public sealed record CorridorEndpointSlot
{
    public CorridorEndpointSlot(string id, string ownerId, CorridorEndpointKind kind,
        CorridorWaypoint position, CorridorEdgeDirection outwardDirection, bool isAvailable)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An endpoint slot ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new ArgumentException("An endpoint owner ID is required.", nameof(ownerId));
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        if (!Enum.IsDefined(outwardDirection))
            throw new ArgumentOutOfRangeException(nameof(outwardDirection));

        Id = id;
        OwnerId = ownerId;
        Kind = kind;
        Position = position;
        OutwardDirection = outwardDirection;
        IsAvailable = isAvailable;
    }

    public string Id { get; }
    public string OwnerId { get; }
    public CorridorEndpointKind Kind { get; }
    public CorridorWaypoint Position { get; }
    public CorridorEdgeDirection OutwardDirection { get; }
    public bool IsAvailable { get; }
}

/// <summary>
/// Immutable slot inventory for one owner and one endpoint role. Slots are explicit
/// inputs to future route authoring; this set does not choose a route or reserve capacity.
/// </summary>
public sealed class CorridorEndpointSlotSet
{
    private readonly CorridorEndpointSlot[] _slots;

    public CorridorEndpointSlotSet(string ownerId, CorridorEndpointKind kind,
        IEnumerable<CorridorEndpointSlot> slots)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
            throw new ArgumentException("An endpoint owner ID is required.", nameof(ownerId));
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));
        ArgumentNullException.ThrowIfNull(slots);

        var items = slots.ToArray();
        if (items.Any(item => item is null))
            throw new ArgumentException("Endpoint slot collections cannot contain null entries.", nameof(slots));
        if (items.Any(item => item.OwnerId != ownerId || item.Kind != kind))
            throw new ArgumentException("Every slot must belong to the declared owner and endpoint role.", nameof(slots));
        if (items.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("Endpoint slot IDs must be unique within an owner slot set.", nameof(slots));

        OwnerId = ownerId;
        Kind = kind;
        _slots = items;
    }

    public string OwnerId { get; }
    public CorridorEndpointKind Kind { get; }
    public IReadOnlyList<CorridorEndpointSlot> Slots => Array.AsReadOnly(_slots.ToArray());
    public IReadOnlyList<CorridorEndpointSlot> AvailableSlots =>
        Array.AsReadOnly(_slots.Where(item => item.IsAvailable).ToArray());
}
