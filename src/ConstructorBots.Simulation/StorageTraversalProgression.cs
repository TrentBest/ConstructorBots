namespace ConstructorBots.Simulation;

/// <summary>
/// One owner-authored storage traversal composition. Empty lane slots are design
/// affordances only; they are not built or operational transport lanes.
/// </summary>
public sealed record StorageTraversalComposition(
    int UpgradeLevel,
    int DirtLanes,
    int AsphaltLanes,
    int MagLevLanes,
    int EmptyPlayerPlacedLaneSlots)
{
    public int BuiltLaneCount => checked(DirtLanes + AsphaltLanes + MagLevLanes);
}

/// <summary>
/// Scenario progression data for the owner's storage-driven traversal ladder.
/// This declares the intended composition only; it does not yet execute storage
/// upgrades, construct roads, mutate player routes, or validate physical feasibility.
/// </summary>
public static class StorageTraversalProgression
{
    private static readonly StorageTraversalComposition[] Steps =
    [
        new(1, 1, 0, 0, 0),
        new(2, 2, 0, 0, 0),
        new(3, 3, 0, 0, 0),
        new(4, 2, 1, 0, 0),
        new(5, 1, 2, 0, 0),
        new(6, 0, 3, 0, 0),
        new(7, 0, 4, 0, 0),
        new(8, 0, 5, 0, 0),
        new(9, 0, 6, 0, 0),
        new(10, 0, 5, 1, 0),
        new(11, 0, 4, 2, 0),
        new(12, 0, 3, 3, 0),
        new(13, 0, 2, 4, 0),
        new(14, 0, 1, 5, 0),
        new(15, 0, 0, 6, 0),
        new(16, 0, 0, 6, 3)
    ];

    public static IReadOnlyList<StorageTraversalComposition> Compositions => Array.AsReadOnly(Steps);

    public static StorageTraversalComposition AtLevel(int upgradeLevel)
    {
        if (upgradeLevel <= 0) throw new ArgumentOutOfRangeException(nameof(upgradeLevel));
        return Steps.SingleOrDefault(step => step.UpgradeLevel == upgradeLevel)
            ?? throw new ArgumentOutOfRangeException(nameof(upgradeLevel),
                $"Storage traversal progression has no configured level {upgradeLevel}.");
    }
}
