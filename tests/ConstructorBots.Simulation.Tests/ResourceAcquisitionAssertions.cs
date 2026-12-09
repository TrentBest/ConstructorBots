using ConstructorBots.Simulation;

internal static class ResourceAcquisitionAssertions
{
    public static void Run()
    {
        var gather = new ResourceAcquisitionProfile(
            "surface-stone", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.HandCollection, new ResourceCaptureRate(6, 1));
        var harvest = new ResourceAcquisitionProfile(
            "managed-timber", ResourceKind.RawOre, ResourceAcquisitionMethod.Harvest,
            ResourceCollectionTool.HarvestingImplement, new ResourceCaptureRate(3, 2));
        var mine = new ResourceAcquisitionProfile(
            "deep-ore", ResourceKind.RawOre, ResourceAcquisitionMethod.Mine,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(2, 4));

        if (gather.Method == harvest.Method || harvest.Method == mine.Method || gather.Method == mine.Method)
            throw new InvalidOperationException("Gather, harvest, and mine must remain distinct acquisition methods.");
        if (gather.Resource != harvest.Resource || harvest.Resource != mine.Resource)
            throw new InvalidOperationException("Acquisition method must not change material identity.");
        if (gather.CaptureRate.UnitsPerWorkCycle != 6 || gather.CaptureRate.WorkTicksPerCycle != 1
            || harvest.CaptureRate.UnitsPerWorkCycle != 3 || harvest.CaptureRate.WorkTicksPerCycle != 2
            || mine.CaptureRate.UnitsPerWorkCycle != 2 || mine.CaptureRate.WorkTicksPerCycle != 4)
            throw new InvalidOperationException("Each source-operation profile must preserve its configured capture rate.");

        Throws<ArgumentException>(() => new ResourceAcquisitionProfile(
            "invalid-gather", ResourceKind.RawOre, ResourceAcquisitionMethod.Gather,
            ResourceCollectionTool.MiningDrill, new ResourceCaptureRate(1, 1)),
            "gathering cannot be configured with a mining drill");
        Throws<ArgumentOutOfRangeException>(() => new ResourceCaptureRate(0, 1),
            "capture rates must be positive");
        Throws<ArgumentOutOfRangeException>(() => new ResourceCaptureRate(1, 0),
            "work-cycle duration must be positive");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
