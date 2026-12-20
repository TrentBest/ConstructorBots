using ConstructorBots.Simulation;

internal static class SitePreparationAssertions
{
    public static void Run()
    {
        var plan = new SitePreparationPlan("project-01", "industrial-facility", 7);
        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException($"FAIL: {message}");
        }
        void Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
        }

        Throws<InvalidOperationException>(() => plan.RecordClearing(
            new SitePreparationEvidence("clear-early", "terrain-r1", "survey crew")),
            "clearing cannot precede survey");
        Throws<ArgumentException>(() => plan.RecordSurvey(
            new SitePreparationEvidence("survey-invalid", "terrain-r1", "survey crew", SurveyCoveragePercent: 0)),
            "zero-coverage survey is not accepted");

        plan.RecordSurvey(new SitePreparationEvidence("survey-01", "terrain-r1", "survey-control",
            SurveyCoveragePercent: 100));
        Throws<ArgumentException>(() => plan.RecordClearing(
            new SitePreparationEvidence("clear-unmeasured", "terrain-r1", "clearing-work-package")),
            "clearing must report its measured area");
        plan.RecordClearing(new SitePreparationEvidence("clear-01", "terrain-r1", "clearing-work-package",
            Quantity: 240, QuantityUnit: "m2"));
        plan.RecordTopsoilStrip(new SitePreparationEvidence("strip-01", "terrain-r1", "topsoil-work-package",
            Quantity: 120, QuantityUnit: "m3"));
        Throws<ArgumentException>(() => plan.RecordEarthworks(
            new SitePreparationEvidence("earthworks-zero", "terrain-r2", "work-package", Quantity: 0, QuantityUnit: "m3")),
            "zero-volume earthworks are not accepted as completed work");
        plan.RecordEarthworks(new SitePreparationEvidence("earthworks-01", "terrain-r2", "cut-fill-work-package",
            Quantity: 480, QuantityUnit: "m3"));
        Throws<ArgumentException>(() => plan.AcceptFormation(
            new SitePreparationEvidence("formation-no-test", "terrain-r2", "site-inspection")),
            "formation cannot be accepted without supporting inspection/test evidence");
        Throws<ArgumentException>(() => plan.AcceptFormation(
            new SitePreparationEvidence("formation-blank-ref", "terrain-r2", "site-inspection",
                SupportingEvidenceIds: new[] { "density-test-01", " " })),
            "formation evidence references cannot be blank");
        Throws<ArgumentException>(() => plan.AcceptFormation(
            new SitePreparationEvidence("formation-duplicate-ref", "terrain-r2", "site-inspection",
                SupportingEvidenceIds: new[] { "density-test-01", "density-test-01" })),
            "formation evidence references must be distinct");
        var supporting = new List<string> { "density-test-01", "formation-inspection-01" };
        plan.AcceptFormation(new SitePreparationEvidence("formation-01", "terrain-r2", "site-quality",
            SupportingEvidenceIds: supporting));
        supporting.Clear();

        Check(plan.Stage == SitePreparationStage.FormationAccepted
            && plan.Evidence.Count == 5
            && plan.Evidence[^1].SupportingEvidenceIds!.Count == 2,
            "site preparation advances through evidence-backed stages and defensively snapshots supporting evidence");
        Check(plan.ProjectId == "project-01" && plan.DesignElementId == "industrial-facility"
            && plan.DesignPlanRevision == 7,
            "site preparation remains bound to the approved project design identity and revision");
        Throws<InvalidOperationException>(() => plan.RecordEarthworks(
            new SitePreparationEvidence("late-earthworks", "terrain-r2", "work-package", Quantity: 1, QuantityUnit: "m3")),
            "accepted formation cannot be silently regressed or rewritten");
        Console.WriteLine("PASS: evidence-led site preparation lifecycle");
    }
}
