using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

public static class CrossingStrategyDecisionAssertions
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }

    public static object CreateProjection()
    {
        var costs = new CrossingStrategyCostFixture(
            "yard-river-crossing-costs.v1", "scenario-credit",
            liftBridgeCapitalCost: 120, permanentRaisedRebuildCapitalCost: 300);
        var evidence = new CrossingEvidence(
            "fixture:shipping-corridor-01", CrossingEvidenceScope.ScenarioFixture,
            WaterwayRouteVerified: true,
            ClearanceEvidenceId: "fixture:shipping-envelope-01", ShippingClearanceVerified: true);
        var assessment = CrossingStrategyDecision.Assess(costs, evidence);
        return new
        {
            schema = assessment.Schema,
            fixtureId = assessment.FixtureId,
            currencyUnitId = assessment.CurrencyUnitId,
            options = new[]
            {
                new { strategy = assessment.LiftBridge.Strategy.ToString(), capitalCost = assessment.LiftBridge.CapitalCost, available = assessment.LiftBridge.Available, availabilityReason = assessment.LiftBridge.AvailabilityReason },
                new { strategy = assessment.PermanentRaisedRebuild.Strategy.ToString(), capitalCost = assessment.PermanentRaisedRebuild.CapitalCost, available = assessment.PermanentRaisedRebuild.Available, availabilityReason = assessment.PermanentRaisedRebuild.AvailabilityReason }
            },
            comparison = new
            {
                lowerCapitalOption = assessment.LiftBridge.Strategy.ToString(),
                capitalDifference = assessment.PermanentRaisedRebuild.CapitalCost - assessment.LiftBridge.CapitalCost,
                recurringInterruption = "LiftBridge",
                uninterruptedCrossing = "PermanentRaisedRebuild"
            },
            evidenceBoundary = assessment.EvidenceBoundary,
            construction = "decision-only; no materials, work, treasury, track topology, or physical geometry mutated"
        };
    }

    public static void Run()
    {
        var costs = new CrossingStrategyCostFixture(
            "yard-river-crossing-costs.v1", "scenario-credit", 120, 300);
        var routeOnly = new CrossingEvidence(
            "fixture:shipping-corridor-01", CrossingEvidenceScope.ScenarioFixture,
            WaterwayRouteVerified: true, ClearanceEvidenceId: null, ShippingClearanceVerified: false);
        var assessment = CrossingStrategyDecision.Assess(costs, routeOnly);

        Check(assessment.LiftBridge.Available && assessment.LiftBridge.CapitalCost == 120,
            "the lower-capital lift-bridge option is available with verified route evidence");
        Check(!assessment.PermanentRaisedRebuild.Available,
            "raised rebuild fails closed when shipping-clearance evidence is absent");
        Throws<InvalidOperationException>(
            () => CrossingStrategyDecision.Select(assessment, CrossingStrategy.PermanentRaisedRebuild),
            "an unavailable raised rebuild cannot be selected");
        Check(CrossingStrategyDecision.Select(assessment, CrossingStrategy.LiftBridge).CapitalCost == 120,
            "a feasible lift-bridge choice returns its named fixture cost");

        var verifiedClearance = routeOnly with
        {
            ClearanceEvidenceId = "fixture:shipping-envelope-01",
            ShippingClearanceVerified = true
        };
        var complete = CrossingStrategyDecision.Assess(costs, verifiedClearance);
        Check(complete.PermanentRaisedRebuild.Available
            && complete.PermanentRaisedRebuild.CapitalCost == 300
            && complete.PermanentRaisedRebuild.CapitalCost > complete.LiftBridge.CapitalCost,
            "the higher-capital raised-rebuild option requires and records explicit fixture clearance evidence");

        var unknownRoute = routeOnly with { WaterwayRouteVerified = false };
        var unavailable = CrossingStrategyDecision.Assess(costs, unknownRoute);
        Check(!unavailable.LiftBridge.Available && !unavailable.PermanentRaisedRebuild.Available,
            "unknown waterway route evidence makes both strategies unavailable");

        var unadaptedPhysicsLabel = new CrossingEvidence(
            "physics:waterway-01", CrossingEvidenceScope.PhysicsSnapshot,
            WaterwayRouteVerified: true,
            ClearanceEvidenceId: "physics:clearance-01", ShippingClearanceVerified: true);
        var physicsNotYetAdapted = CrossingStrategyDecision.Assess(costs, unadaptedPhysicsLabel);
        Check(!physicsNotYetAdapted.LiftBridge.Available
            && !physicsNotYetAdapted.PermanentRaisedRebuild.Available
            && physicsNotYetAdapted.EvidenceBoundary.Contains("not accepted", StringComparison.Ordinal),
            "a caller-supplied PhysicsSnapshot label cannot bypass the missing versioned producer adapter");
        Throws<ArgumentException>(
            () => new CrossingStrategyCostFixture("bad-costs", "scenario-credit", 300, 120),
            "fixture ordering cannot silently reverse the owner-defined capital tradeoff");

        Check(assessment.FixtureId == "yard-river-crossing-costs.v1"
            && assessment.CurrencyUnitId == "scenario-credit",
            "capital comparison remains scoped to an explicitly named fixture unit, not universal game balance");
    }
}
