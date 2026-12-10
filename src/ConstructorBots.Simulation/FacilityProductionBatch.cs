namespace ConstructorBots.Simulation;

/// <summary>
/// Immutable evidence of one explicitly commanded facility batch. Inventory snapshots
/// are local to the facility; this receipt is not a cargo-transfer receipt.
/// </summary>
public sealed record FacilityProductionBatchReceipt(
    string OperationId,
    string FacilityId,
    int Batches,
    IReadOnlyDictionary<ResourceKind, int> ConsumedInputs,
    IReadOnlyDictionary<ResourceKind, int> ProducedPrimaryOutputs,
    IReadOnlyDictionary<ResourceKind, int> ProducedByproducts,
    IReadOnlyDictionary<ResourceKind, int> ResultingInventory,
    bool Replayed);

/// <summary>
/// Explicit, operation-ID guarded production commands. This is synchronous batch
/// execution, not a production clock, queue, dispatcher, or physical cargo handoff.
/// </summary>
public sealed partial class Simulation
{
    private readonly Dictionary<string, FacilityProductionBatchReceipt> _facilityProductionBatchReceipts =
        new(StringComparer.Ordinal);

    public IReadOnlyCollection<FacilityProductionBatchReceipt> FacilityProductionBatchReceipts =>
        _facilityProductionBatchReceipts.Values.ToArray();

    public FacilityProductionBatchReceipt ProcessFacilityBatch(
        string facilityId,
        Recipe recipe,
        int batches,
        string operationId)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A production batch needs a stable operation ID.", nameof(operationId));
        if (batches <= 0)
            throw new ArgumentOutOfRangeException(nameof(batches));

        var facility = FacilityById(facilityId);
        if (facility.Kind != FacilityKind.Refinery)
            throw new InvalidOperationException($"Facility {facilityId} is {facility.Kind}; this processing slice supports Refinery facilities only.");

        var inputs = Freeze(recipe.Inputs);
        var primaryOutputs = Freeze(recipe.Outputs);
        var byproducts = Freeze(recipe.Byproducts);

        if (_facilityProductionBatchReceipts.TryGetValue(operationId, out var previous))
        {
            if (!StringComparer.Ordinal.Equals(previous.FacilityId, facilityId)
                || previous.Batches != batches
                || !SameLines(previous.ConsumedInputs, inputs)
                || !SameLines(previous.ProducedPrimaryOutputs, primaryOutputs)
                || !SameLines(previous.ProducedByproducts, byproducts))
                throw new InvalidOperationException($"Production operation {operationId} was already used with different arguments.");
            return previous with { Replayed = true };
        }

        var readiness = EvaluateProductionReadiness(facilityId, recipe, batches);
        if (!readiness.CanStartBatch)
            throw new InvalidOperationException(
                $"Facility {facilityId} cannot process {batches} batch(es): {string.Join("; ", readiness.Blockers)}");

        var combinedOutputs = new SortedDictionary<ResourceKind, int>(primaryOutputs.ToDictionary(item => item.Key, item => item.Value));
        foreach (var (resource, quantity) in byproducts)
            combinedOutputs.Add(resource, quantity);

        // Inventory.ApplyRecipe preflights all inputs, per-resource outputs, and total
        // capacity before the first mutation; readiness additionally enforces port limits.
        facility.Stock.ApplyRecipe(inputs, combinedOutputs, batches);

        var receipt = new FacilityProductionBatchReceipt(
            operationId,
            facilityId,
            batches,
            inputs,
            primaryOutputs,
            byproducts,
            Freeze(facility.Stock.Items),
            Replayed: false);
        _facilityProductionBatchReceipts.Add(operationId, receipt);
        _events.Add($"facility.production.batch-processed:{operationId}:{facilityId}:batches={batches}");
        return receipt;
    }

    private static IReadOnlyDictionary<ResourceKind, int> Freeze(
        IReadOnlyDictionary<ResourceKind, int> lines) =>
        new System.Collections.ObjectModel.ReadOnlyDictionary<ResourceKind, int>(
            new SortedDictionary<ResourceKind, int>(lines.ToDictionary(item => item.Key, item => item.Value)));

    private static bool SameLines(
        IReadOnlyDictionary<ResourceKind, int> left,
        IReadOnlyDictionary<ResourceKind, int> right) =>
        left.Count == right.Count && left.All(item =>
            right.TryGetValue(item.Key, out var quantity) && quantity == item.Value);
}
