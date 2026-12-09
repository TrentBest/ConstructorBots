namespace ConstructorBots.Simulation;

/// <summary>
/// Describes how a world source makes its material available. This is deliberately
/// independent of ResourceKind, which describes the material in inventory.
/// </summary>
public enum ResourceAcquisitionMethod
{
    /// <summary>Collect already-detached or loose material from an accessible source.</summary>
    Gather,
    /// <summary>Detach or collect attached, growing, or managed output from a living/producing source.</summary>
    Harvest,
    /// <summary>Extract material embedded in a finite deposit.</summary>
    Mine
}

/// <summary>The equipment family required to work a source by its acquisition method.</summary>
public enum ResourceCollectionTool
{
    HandCollection,
    HarvestingImplement,
    MiningDrill
}

/// <summary>
/// Scenario-defined capture throughput. UnitsPerWorkCycle is the amount captured
/// during WorkTicksPerCycle simulation ticks; neither value is a universal balance constant.
/// </summary>
public sealed record ResourceCaptureRate
{
    public int UnitsPerWorkCycle { get; }
    public int WorkTicksPerCycle { get; }

    public ResourceCaptureRate(int unitsPerWorkCycle, int workTicksPerCycle)
    {
        if (unitsPerWorkCycle <= 0) throw new ArgumentOutOfRangeException(nameof(unitsPerWorkCycle));
        if (workTicksPerCycle <= 0) throw new ArgumentOutOfRangeException(nameof(workTicksPerCycle));
        UnitsPerWorkCycle = unitsPerWorkCycle;
        WorkTicksPerCycle = workTicksPerCycle;
    }
}

/// <summary>
/// Immutable scenario contract for one source-operation-equipment combination.
/// Source reserve/replenishment and the actual capture transaction are separate concerns.
/// </summary>
public sealed record ResourceAcquisitionProfile
{
    public string SourceId { get; }
    public ResourceKind Resource { get; }
    public ResourceAcquisitionMethod Method { get; }
    public ResourceCollectionTool RequiredTool { get; }
    public ResourceCaptureRate CaptureRate { get; }

    public ResourceAcquisitionProfile(
        string sourceId,
        ResourceKind resource,
        ResourceAcquisitionMethod method,
        ResourceCollectionTool requiredTool,
        ResourceCaptureRate captureRate)
    {
        if (string.IsNullOrWhiteSpace(sourceId)) throw new ArgumentException("A resource source ID is required.", nameof(sourceId));
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method));
        if (!Enum.IsDefined(requiredTool)) throw new ArgumentOutOfRangeException(nameof(requiredTool));
        ArgumentNullException.ThrowIfNull(captureRate);

        var expectedTool = method switch
        {
            ResourceAcquisitionMethod.Gather => ResourceCollectionTool.HandCollection,
            ResourceAcquisitionMethod.Harvest => ResourceCollectionTool.HarvestingImplement,
            ResourceAcquisitionMethod.Mine => ResourceCollectionTool.MiningDrill,
            _ => throw new ArgumentOutOfRangeException(nameof(method))
        };
        if (requiredTool != expectedTool)
            throw new ArgumentException($"{method} acquisition requires {expectedTool}, not {requiredTool}.", nameof(requiredTool));

        SourceId = sourceId;
        Resource = resource;
        Method = method;
        RequiredTool = requiredTool;
        CaptureRate = captureRate;
    }
}
