namespace ConstructorBots.Simulation;

public enum CrossingStrategy
{
    LiftBridge,
    PermanentRaisedRebuild
}

public enum CrossingEvidenceScope
{
    ScenarioFixture,
    PhysicsSnapshot
}

/// <summary>
/// Explicit, versioned fixture inputs for comparing crossing strategies.
/// Values are scenario-local gameplay inputs, never universal balance constants.
/// </summary>
public sealed record CrossingStrategyCostFixture
{
    public string FixtureId { get; }
    public string CurrencyUnitId { get; }
    public int LiftBridgeCapitalCost { get; }
    public int PermanentRaisedRebuildCapitalCost { get; }

    public CrossingStrategyCostFixture(
        string fixtureId,
        string currencyUnitId,
        int liftBridgeCapitalCost,
        int permanentRaisedRebuildCapitalCost)
    {
        if (string.IsNullOrWhiteSpace(fixtureId) || string.IsNullOrWhiteSpace(currencyUnitId))
            throw new ArgumentException("A crossing cost fixture needs stable identity and a unit.");
        if (liftBridgeCapitalCost <= 0 || permanentRaisedRebuildCapitalCost <= 0)
            throw new ArgumentOutOfRangeException(nameof(liftBridgeCapitalCost), "Fixture costs must be positive.");
        if (permanentRaisedRebuildCapitalCost <= liftBridgeCapitalCost)
            throw new ArgumentException("The raised-rebuild fixture must cost more than the lift-bridge fixture.");
        FixtureId = fixtureId;
        CurrencyUnitId = currencyUnitId;
        LiftBridgeCapitalCost = liftBridgeCapitalCost;
        PermanentRaisedRebuildCapitalCost = permanentRaisedRebuildCapitalCost;
    }
}

public sealed record CrossingEvidence(
    string WaterwayEvidenceId,
    CrossingEvidenceScope Scope,
    bool WaterwayRouteVerified,
    string? ClearanceEvidenceId,
    bool ShippingClearanceVerified)
{
    public void ValidateForLiftBridge()
    {
        if (string.IsNullOrWhiteSpace(WaterwayEvidenceId) || !WaterwayRouteVerified)
            throw new InvalidOperationException("Lift-bridge selection requires an identified, verified waterway-route evidence item.");
    }

    public void ValidateForRaisedRebuild()
    {
        ValidateForLiftBridge();
        if (string.IsNullOrWhiteSpace(ClearanceEvidenceId) || !ShippingClearanceVerified)
            throw new InvalidOperationException("Permanent raised rebuild requires explicit verified shipping-clearance evidence.");
    }
}

public sealed record CrossingStrategyOption(
    CrossingStrategy Strategy,
    int CapitalCost,
    string CostFixtureId,
    bool Available,
    string AvailabilityReason);

public sealed record CrossingStrategyAssessment(
    string Schema,
    string FixtureId,
    string CurrencyUnitId,
    CrossingStrategyOption LiftBridge,
    CrossingStrategyOption PermanentRaisedRebuild,
    string EvidenceBoundary);

/// <summary>
/// Pure decision policy. Assessment/selection never consumes inventory, work, or treasury.
/// Construction is a separate transaction and must revalidate before committing.
/// </summary>
public static class CrossingStrategyDecision
{
    public static CrossingStrategyAssessment Assess(
        CrossingStrategyCostFixture costs,
        CrossingEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(costs);
        ArgumentNullException.ThrowIfNull(evidence);

        // Until the Physics adapter contract is implemented, a caller-supplied
        // PhysicsSnapshot label is not sufficient provenance to authorize a choice.
        var evidenceScopeSupported = evidence.Scope == CrossingEvidenceScope.ScenarioFixture;
        var liftAvailable = evidenceScopeSupported
            && !string.IsNullOrWhiteSpace(evidence.WaterwayEvidenceId)
            && evidence.WaterwayRouteVerified;
        var raisedAvailable = liftAvailable
            && !string.IsNullOrWhiteSpace(evidence.ClearanceEvidenceId)
            && evidence.ShippingClearanceVerified;

        return new CrossingStrategyAssessment(
            "constructorbots.crossing-strategy-assessment.v1",
            costs.FixtureId,
            costs.CurrencyUnitId,
            new CrossingStrategyOption(
                CrossingStrategy.LiftBridge,
                costs.LiftBridgeCapitalCost,
                costs.FixtureId,
                liftAvailable,
                liftAvailable ? "Verified waterway-route evidence is present."
                    : "Unavailable: a verified waterway-route evidence item is required."),
            new CrossingStrategyOption(
                CrossingStrategy.PermanentRaisedRebuild,
                costs.PermanentRaisedRebuildCapitalCost,
                costs.FixtureId,
                raisedAvailable,
                raisedAvailable ? "Verified shipping-clearance evidence is present."
                    : "Unavailable: verified waterway-route and shipping-clearance evidence are required."),
            evidenceScopeSupported
                ? "Synthetic scenario evidence only; not a Physics measurement or real-world clearance claim."
                : "Unavailable: PhysicsSnapshot evidence is not accepted until a versioned producer adapter validates identity, revision, coordinate frame, and coverage.");
    }

    public static CrossingStrategyOption Select(
        CrossingStrategyAssessment assessment,
        CrossingStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        var option = strategy switch
        {
            CrossingStrategy.LiftBridge => assessment.LiftBridge,
            CrossingStrategy.PermanentRaisedRebuild => assessment.PermanentRaisedRebuild,
            _ => throw new ArgumentOutOfRangeException(nameof(strategy))
        };
        if (!option.Available)
            throw new InvalidOperationException($"Crossing strategy {strategy} is unavailable: {option.AvailabilityReason}");
        return option;
    }
}
