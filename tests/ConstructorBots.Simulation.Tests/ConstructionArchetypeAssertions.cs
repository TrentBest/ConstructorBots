using ConstructorBots.Simulation;

internal static class ConstructionArchetypeAssertions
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

    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("archetype-factory", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("archetype-site", 1, 0));
        simulation.Tracks.Add(new TrackSegment("factory-to-site", "archetype-factory", "archetype-site", 1));

        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.BridgeKit, 1);
        var siteStock = new Inventory();
        siteStock.Add(ResourceKind.RawOre, 2);
        simulation.AddFacility(new Facility("archetype-site", "archetype-site", FacilityKind.Warehouse, siteStock));
        simulation.Design.Place(new DesignElement("planned-refinery", "industry.refinery.v1", 0, 0, 3, 2, ["ore-in", "alloy-out"]));
        simulation.Design.Place(new DesignElement("future-foundry", "industry.foundry.future", 4, 0, 4, 3, ["input", "output"]));

        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("archetype-factory", "archetype-factory", factoryStock));

        var requiredUnits = new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 };
        var requiredMaterials = new Dictionary<ResourceKind, int> { [ResourceKind.RawOre] = 1 };
        construction.RegisterArchetype(new ConstructionArchetypeSpecification(
            "industry.refinery.v1", FacilityKind.Refinery, requiredUnits, requiredMaterials, WorkRequired: 2));
        requiredUnits[ConstructionUnitKind.Crane] = 99;
        requiredMaterials[ResourceKind.RawOre] = 99;

        Throws<InvalidOperationException>(() => construction.CreateProjectFromDesign(
            "future-project", "future-foundry", "archetype-site"),
            "an unmapped future archetype remains design intent but cannot be built by inference");
        Check(simulation.Design.Elements.Any(item => item.Id == "future-foundry"),
            "failed project creation never removes unsupported design intent");

        var unit = construction.ManufactureUnit("archetype-factory", "archetype-crane",
            ConstructionUnitKind.Crane, batteryCapacity: 10, cargoCapacity: 1,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });
        var receipt = construction.BeginUnitCommissioning(unit.VehicleId, ["factory-to-site"]).Complete();
        construction.CommissionUnit(receipt);

        var project = construction.CreateProjectFromDesign("refinery-project", "planned-refinery", "archetype-site");
        Check(project.SitePreparation.ProjectId == project.Id
            && project.SitePreparation.DesignPlanRevision == project.DesignPlanRevision
            && project.SitePreparation.Stage == SitePreparationStage.Natural,
            "each construction project owns site preparation bound to its immutable design revision");
        Check(project.RequiredUnits[ConstructionUnitKind.Crane] == 1
            && project.RequiredMaterials[ResourceKind.RawOre] == 1
            && project.WorkRequired == 2
            && project.PlannedOutputKind == FacilityKind.Refinery,
            "project captures a defensive, typed copy of the explicit archetype construction recipe");
        simulation.Design.Revise(new DesignElement("planned-refinery", "industry.refinery.v1",
            0, 0, 5, 2, ["ore-in", "alloy-out"]));
        Check(project.DesignSnapshot.Width == 3 && simulation.Design.Elements.Single(item => item.Id == "planned-refinery").Width == 5,
            "project retains its immutable design snapshot after the owner revises the plan");

        construction.ApproveProject(project.Id);
        construction.Advance(project.Id, 2);
        Check(project.State == ConstructionProjectState.WorkComplete && siteStock[ResourceKind.RawOre] == 1,
            "mapped project consumes its manifest and completes only with commissioned equipment at the site");

        var facilitiesBefore = simulation.Facilities.Count;
        var eventsBefore = simulation.Events.Count;
        Throws<InvalidOperationException>(() => construction.RealizeFacility(
            project.Id, "wrong-output", FacilityKind.Warehouse),
            "mapped project cannot be realized as a different facility kind");
        Check(simulation.Facilities.Count == facilitiesBefore
            && construction.RealizedFacilities.Count == 0
            && simulation.Events.Count == eventsBefore,
            "wrong output rejection is failure-atomic");
        var realized = construction.RealizeDesignedFacility(project.Id, "realized-refinery");
        Check(realized.Kind == FacilityKind.Refinery && realized.NodeId == "archetype-site"
            && construction.RealizedFacilities[project.Id] == realized,
            "mapped design project realizes its declared operational facility at the selected site");
        Check(ReferenceEquals(realized, construction.RealizeDesignedFacility(project.Id, "realized-refinery")),
            "same project/output identity is idempotent");
        Throws<InvalidOperationException>(() => construction.RealizeDesignedFacility(project.Id, "conflicting-refinery"),
            "a completed project cannot be realized under a conflicting output identity");

        Throws<InvalidOperationException>(() => construction.RegisterArchetype(
            new ConstructionArchetypeSpecification("industry.refinery.v1", FacilityKind.Refinery,
                new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
                new Dictionary<ResourceKind, int>(), 1)),
            "archetype mapping identity cannot be silently replaced");
    }
}
