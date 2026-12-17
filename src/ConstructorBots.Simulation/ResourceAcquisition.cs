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


/// <summary>
/// A read-only feasibility snapshot for sending one equipped vehicle to a registered
/// finite source. It plans the outbound leg only; it does not move the vehicle,
/// reserve traffic capacity, or guarantee a return/delivery route.
/// </summary>
public sealed record ResourceSourceTripPlan(
    string VehicleId,
    string SourceId,
    string StartNodeId,
    string SourceNodeId,
    IReadOnlyList<string> SegmentIds,
    int EnergyRequired,
    int EnergyAvailable,
    int FreeCargoCapacity,
    int SourceRemainingStock,
    ResourceCollectionTool RequiredTool,
    VehicleTool EquippedTools,
    bool RequiresIntersectionPassage)
{
    private VehicleTool RequiredVehicleTool => RequiredTool switch
    {
        ResourceCollectionTool.HandCollection => VehicleTool.HandCollection,
        ResourceCollectionTool.HarvestingImplement => VehicleTool.HarvestingImplement,
        ResourceCollectionTool.MiningDrill => VehicleTool.MiningDrill,
        _ => VehicleTool.None
    };

    public bool HasRequiredTools =>
        (EquippedTools & (RequiredVehicleTool | VehicleTool.CargoHandling))
        == (RequiredVehicleTool | VehicleTool.CargoHandling);
    public bool HasCargoSpace => FreeCargoCapacity > 0;
    public bool HasSourceStock => SourceRemainingStock > 0;
    public bool HasOutboundEnergy => EnergyAvailable >= EnergyRequired;
    public bool IsFeasible => HasRequiredTools && HasCargoSpace && HasSourceStock && HasOutboundEnergy;
}

/// <summary>
/// One discrete, inspectable material block in a spatially modeled underground deposit.
/// Coordinates are scenario/world data; extraction ordering is deterministic and independent
/// of the rendering implementation.
/// </summary>
public sealed record ResourceDepositBlock(string Id, ResourceKind Resource, int X, int Y, int Z);

/// <summary>
/// Immutable, versioned-by-contract state for one finite resource source.
/// This component snapshot is not a Simulation-world save and does not include
/// acquisition jobs, destination inventories, vehicles, or source-node registration.
/// </summary>
public sealed record ResourceSourceState(
    int SchemaVersion,
    string SourceId,
    ResourceKind Resource,
    ResourceAcquisitionMethod Method,
    ResourceCollectionTool RequiredTool,
    int UnitsPerWorkCycle,
    int WorkTicksPerCycle,
    int InitialStock,
    int RemainingStock,
    bool IsSpatiallyInspectable,
    IReadOnlyList<ResourceDepositBlock> RemainingDepositBlocks,
    IReadOnlyList<ResourceDepositBlock> ExtractedDepositBlocks);

/// <summary>
/// A finite, scenario-owned world source. Stock is distinct from inventory material:
/// it is debited only when a capture transaction succeeds. A source may additionally
/// expose its reserve as individual spatial blocks for underground inspection.
/// </summary>
public sealed class ResourceSource
{
    private readonly bool _hasSpatialDeposit;
    private readonly List<ResourceDepositBlock> _remainingDepositBlocks = new();
    private readonly List<ResourceDepositBlock> _extractedDepositBlocks = new();

    public ResourceAcquisitionProfile Profile { get; }
    public int InitialStock { get; private set; }
    public int RemainingStock { get; private set; }
    public bool IsSpatiallyInspectable => _hasSpatialDeposit;
    public IReadOnlyList<ResourceDepositBlock> RemainingDepositBlocks => _remainingDepositBlocks.AsReadOnly();
    public IReadOnlyList<ResourceDepositBlock> ExtractedDepositBlocks => _extractedDepositBlocks.AsReadOnly();

    public ResourceSource(ResourceAcquisitionProfile profile, int initialStock)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (initialStock < 0) throw new ArgumentOutOfRangeException(nameof(initialStock));
        Profile = profile;
        InitialStock = initialStock;
        RemainingStock = initialStock;
    }

    /// <summary>
    /// Creates a finite deposit whose stock is represented by discrete world blocks.
    /// Each successful capture removes the same number of blocks from the inspectable
    /// deposit and records them in deterministic extraction order.
    /// </summary>
    public ResourceSource(ResourceAcquisitionProfile profile, IEnumerable<ResourceDepositBlock> depositBlocks)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(depositBlocks);
        var blocks = depositBlocks.ToArray();
        if (blocks.Any(block => block is null
            || string.IsNullOrWhiteSpace(block.Id)
            || block.Resource != profile.Resource))
            throw new ArgumentException("Every deposit block must have an ID and match the source resource.", nameof(depositBlocks));
        if (blocks.Select(block => block.Id).Distinct(StringComparer.Ordinal).Count() != blocks.Length)
            throw new ArgumentException("Deposit block IDs must be unique.", nameof(depositBlocks));

        Profile = profile;
        InitialStock = blocks.Length;
        _hasSpatialDeposit = true;
        _remainingDepositBlocks.AddRange(blocks
            .OrderBy(block => block.Z)
            .ThenBy(block => block.Y)
            .ThenBy(block => block.X)
            .ThenBy(block => block.Id, StringComparer.Ordinal));
        RemainingStock = _remainingDepositBlocks.Count;
    }

    /// <summary>Captures the finite source's authoritative state in deterministic order.</summary>
    public ResourceSourceState CaptureState() => new(
        SchemaVersion: 1,
        SourceId: Profile.SourceId,
        Profile.Resource,
        Profile.Method,
        Profile.RequiredTool,
        Profile.CaptureRate.UnitsPerWorkCycle,
        Profile.CaptureRate.WorkTicksPerCycle,
        InitialStock,
        RemainingStock,
        _hasSpatialDeposit,
        Array.AsReadOnly(_remainingDepositBlocks.ToArray()),
        Array.AsReadOnly(_extractedDepositBlocks.ToArray()));

    /// <summary>
    /// Reconstructs one source component after validating its complete reserve ledger.
    /// The caller must separately rebind the source to a Simulation node and any jobs.
    /// </summary>
    public static ResourceSource RestoreState(ResourceSourceState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported resource-source state schema version {state.SchemaVersion}.", nameof(state));
        if (string.IsNullOrWhiteSpace(state.SourceId))
            throw new ArgumentException("A source state requires a stable source ID.", nameof(state));
        if (!Enum.IsDefined(state.Resource) || !Enum.IsDefined(state.Method) || !Enum.IsDefined(state.RequiredTool))
            throw new ArgumentException("A source state contains an unknown resource, method, or collection tool.", nameof(state));
        if (state.InitialStock < 0 || state.RemainingStock < 0 || state.RemainingStock > state.InitialStock)
            throw new ArgumentException("A source state has an invalid initial or remaining reserve.", nameof(state));
        if (state.UnitsPerWorkCycle <= 0 || state.WorkTicksPerCycle <= 0)
            throw new ArgumentException("A source state has an invalid capture rate.", nameof(state));
        ArgumentNullException.ThrowIfNull(state.RemainingDepositBlocks);
        ArgumentNullException.ThrowIfNull(state.ExtractedDepositBlocks);

        var profile = new ResourceAcquisitionProfile(
            state.SourceId, state.Resource, state.Method, state.RequiredTool,
            new ResourceCaptureRate(state.UnitsPerWorkCycle, state.WorkTicksPerCycle));
        ResourceSource restored;
        if (state.IsSpatiallyInspectable)
        {
            var allBlocks = state.RemainingDepositBlocks.Concat(state.ExtractedDepositBlocks).ToArray();
            if (state.RemainingDepositBlocks.Count != state.RemainingStock
                || allBlocks.Length != state.InitialStock
                || allBlocks.Any(block => block is null
                    || string.IsNullOrWhiteSpace(block.Id)
                    || block.Resource != state.Resource)
                || allBlocks.Select(block => block.Id).Distinct(StringComparer.Ordinal).Count() != allBlocks.Length)
                throw new ArgumentException("A spatial source state has an inconsistent reserve/block ledger.", nameof(state));

            static IEnumerable<ResourceDepositBlock> Ordered(IEnumerable<ResourceDepositBlock> blocks) =>
                blocks.OrderBy(block => block.Z).ThenBy(block => block.Y)
                    .ThenBy(block => block.X).ThenBy(block => block.Id, StringComparer.Ordinal);
            if (!state.RemainingDepositBlocks.SequenceEqual(Ordered(state.RemainingDepositBlocks))
                || !state.ExtractedDepositBlocks.SequenceEqual(Ordered(state.ExtractedDepositBlocks)))
                throw new ArgumentException("Spatial deposit blocks must retain canonical extraction order.", nameof(state));

            restored = new ResourceSource(profile, state.RemainingDepositBlocks);
            // The public spatial constructor initializes both totals from the supplied
            // remaining blocks. A restored source must retain the original finite reserve.
            restored.InitialStock = state.InitialStock;
            restored._extractedDepositBlocks.AddRange(state.ExtractedDepositBlocks);
        }
        else
        {
            if (state.RemainingDepositBlocks.Count != 0 || state.ExtractedDepositBlocks.Count != 0)
                throw new ArgumentException("A non-spatial source cannot contain spatial deposit blocks.", nameof(state));
            restored = new ResourceSource(profile, state.InitialStock);
            restored.RemainingStock = state.RemainingStock;
        }

        if (restored.RemainingStock != state.RemainingStock || restored.InitialStock != state.InitialStock)
            throw new ArgumentException("The restored source reserve does not match its declared totals.", nameof(state));
        return restored;
    }

    internal int CaptureInto(Inventory destination, int maximumQuantity, int unitsPerWorkCycleMultiplier = 1)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (maximumQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(maximumQuantity));
        if (unitsPerWorkCycleMultiplier <= 0) throw new ArgumentOutOfRangeException(nameof(unitsPerWorkCycleMultiplier));
        if (RemainingStock == 0) return 0;
        var effectiveCycleQuantity = checked(Profile.CaptureRate.UnitsPerWorkCycle * unitsPerWorkCycleMultiplier);
        var quantity = Math.Min(Math.Min(effectiveCycleQuantity, RemainingStock), maximumQuantity);
        if (_hasSpatialDeposit && _remainingDepositBlocks.Count < quantity)
            throw new InvalidOperationException("Spatial deposit block count no longer matches its finite stock.");
        // Preflight the destination before consuming the source reserve or removing blocks.
        destination.EnsureCanAdd(Profile.Resource, quantity);
        destination.Add(Profile.Resource, quantity);
        if (_hasSpatialDeposit)
        {
            _extractedDepositBlocks.AddRange(_remainingDepositBlocks.Take(quantity));
            _remainingDepositBlocks.RemoveRange(0, quantity);
        }
        RemainingStock -= quantity;
        return quantity;
    }
}

/// <summary>
/// Versioned in-flight acquisition progress. The destination inventory is intentionally
/// supplied by the restoring owner; its own contents/identity belong to inventory/world state.
/// </summary>
public sealed record ResourceAcquisitionJobState(
    int SchemaVersion,
    string SourceId,
    ResourceKind Resource,
    ResourceAcquisitionMethod Method,
    ResourceCollectionTool EquippedTool,
    int UnitsPerWorkCycle,
    int WorkTicksPerCycle,
    int WorkTicksIntoCycle,
    int TotalCaptured,
    int MaximumTotalQuantity,
    int UnitsPerWorkCycleMultiplier);

/// <summary>
/// Tick-stepped work against one registered source profile. The caller supplies the
/// tool actually equipped; no vehicle role or faction receives a special-case bypass.
/// </summary>
public sealed class ResourceAcquisitionJob
{
    public ResourceSource Source { get; }
    public Inventory Destination { get; }
    public ResourceCollectionTool EquippedTool { get; }
    public int WorkTicksIntoCycle { get; private set; }
    public int TotalCaptured { get; private set; }
    /// <summary>The hard lifetime quantity limit for this acquisition job.</summary>
    public int MaximumTotalQuantity { get; }
    /// <summary>Explicit multiplier applied to this job's source capture quantity per completed work cycle.</summary>
    public int UnitsPerWorkCycleMultiplier { get; }
    public int RemainingQuantity => Math.Max(0, MaximumTotalQuantity - TotalCaptured);
    public bool IsComplete => RemainingQuantity == 0 || Source.RemainingStock == 0;

    public ResourceAcquisitionJob(
        ResourceSource source,
        Inventory destination,
        ResourceCollectionTool equippedTool,
        int maximumTotalQuantity = int.MaxValue,
        int unitsPerWorkCycleMultiplier = 1)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        if (!Enum.IsDefined(equippedTool)) throw new ArgumentOutOfRangeException(nameof(equippedTool));
        if (maximumTotalQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(maximumTotalQuantity));
        if (unitsPerWorkCycleMultiplier <= 0) throw new ArgumentOutOfRangeException(nameof(unitsPerWorkCycleMultiplier));
        if (source.Profile.RequiredTool != equippedTool)
            throw new InvalidOperationException(
                $"{source.Profile.Method} source {source.Profile.SourceId} requires {source.Profile.RequiredTool}; equipped tool is {equippedTool}.");
        Source = source;
        Destination = destination;
        EquippedTool = equippedTool;
        MaximumTotalQuantity = maximumTotalQuantity;
        UnitsPerWorkCycleMultiplier = unitsPerWorkCycleMultiplier;
    }

    /// <summary>Captures the job's exact work-cycle and accepted-quantity progress.</summary>
    public ResourceAcquisitionJobState CaptureState() => new(
        SchemaVersion: 1,
        SourceId: Source.Profile.SourceId,
        Resource: Source.Profile.Resource,
        Method: Source.Profile.Method,
        EquippedTool,
        UnitsPerWorkCycle: Source.Profile.CaptureRate.UnitsPerWorkCycle,
        WorkTicksPerCycle: Source.Profile.CaptureRate.WorkTicksPerCycle,
        WorkTicksIntoCycle,
        TotalCaptured,
        MaximumTotalQuantity,
        UnitsPerWorkCycleMultiplier);

    /// <summary>
    /// Restores job progress against caller-resolved source and destination instances.
    /// Destination identity and inventory contents must be restored by their owning domain.
    /// </summary>
    public static ResourceAcquisitionJob RestoreState(
        ResourceAcquisitionJobState state,
        ResourceSource source,
        Inventory destination)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        if (state.SchemaVersion != 1)
            throw new ArgumentException($"Unsupported acquisition-job state schema version {state.SchemaVersion}.", nameof(state));
        if (!StringComparer.Ordinal.Equals(state.SourceId, source.Profile.SourceId))
            throw new ArgumentException("The acquisition-job state does not belong to the supplied source.", nameof(source));
        if (!Enum.IsDefined(state.Resource) || !Enum.IsDefined(state.Method)
            || !Enum.IsDefined(state.EquippedTool)
            || state.Resource != source.Profile.Resource
            || state.Method != source.Profile.Method
            || state.EquippedTool != source.Profile.RequiredTool
            || state.UnitsPerWorkCycle != source.Profile.CaptureRate.UnitsPerWorkCycle
            || state.WorkTicksPerCycle != source.Profile.CaptureRate.WorkTicksPerCycle)
            throw new ArgumentException("The restored acquisition job source profile does not match the captured job contract.", nameof(state));
        if (state.MaximumTotalQuantity <= 0 || state.TotalCaptured < 0
            || state.TotalCaptured > state.MaximumTotalQuantity)
            throw new ArgumentException("The acquisition-job quantity ledger is invalid.", nameof(state));
        if (state.UnitsPerWorkCycleMultiplier <= 0)
            throw new ArgumentException("The acquisition-job capture multiplier must be positive.", nameof(state));
        if (state.WorkTicksIntoCycle < 0
            || state.WorkTicksIntoCycle > source.Profile.CaptureRate.WorkTicksPerCycle)
            throw new ArgumentException("The acquisition-job work-cycle position is invalid.", nameof(state));

        var restored = new ResourceAcquisitionJob(
            source, destination, state.EquippedTool,
            state.MaximumTotalQuantity, state.UnitsPerWorkCycleMultiplier)
        {
            WorkTicksIntoCycle = state.WorkTicksIntoCycle,
            TotalCaptured = state.TotalCaptured
        };
        return restored;
    }

    /// <summary>Advances discrete work ticks and returns the quantity captured during this call.</summary>
    public int Advance(int ticks)
    {
        if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
        var capturedThisAdvance = 0;
        var remainingTicks = ticks;

        // A prior capture may have completed its work cycle but failed destination
        // preflight. Retry that same completed cycle before consuming more work.
        if (WorkTicksIntoCycle >= Source.Profile.CaptureRate.WorkTicksPerCycle)
        {
            var pendingCapture = Source.CaptureInto(Destination, RemainingQuantity, UnitsPerWorkCycleMultiplier);
            TotalCaptured = checked(TotalCaptured + pendingCapture);
            capturedThisAdvance = checked(capturedThisAdvance + pendingCapture);
            WorkTicksIntoCycle = 0;
            if (IsComplete) return capturedThisAdvance;
        }

        for (var tick = 0; tick < remainingTicks && !IsComplete; tick++)
        {
            WorkTicksIntoCycle++;
            if (WorkTicksIntoCycle < Source.Profile.CaptureRate.WorkTicksPerCycle) continue;

            // CaptureInto preflights destination inventory before mutating either side.
            // If it throws, the completed work-cycle marker remains at the threshold;
            // the next Advance retries this capture without requiring another work tick.
            var captured = Source.CaptureInto(Destination, RemainingQuantity, UnitsPerWorkCycleMultiplier);
            TotalCaptured = checked(TotalCaptured + captured);
            capturedThisAdvance = checked(capturedThisAdvance + captured);
            WorkTicksIntoCycle = 0;
        }
        return capturedThisAdvance;
    }
}
