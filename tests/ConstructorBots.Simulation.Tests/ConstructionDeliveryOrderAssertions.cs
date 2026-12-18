using ConstructorBots.Simulation;

internal static class ConstructionDeliveryOrderAssertions
{
    public static object Projection { get; private set; } = new
    {
        orderId = "not-run",
        projectId = "not-run",
        orderStatus = "NOT RUN",
        projectState = "NOT RUN",
        laneSurface = "NOT RUN",
        mineLevel = 0,
        deliveredMaterial = 0,
        mineDeliveryQuantity = 0
    };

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
        simulation.Tracks.AddNode(new TrackNode("project-yard", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("project-source", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("project-site-node", 2, 0));
        simulation.Tracks.Add(new TrackSegment("yard-source", "project-yard", "project-source", 1));
        simulation.Tracks.Add(new TrackSegment("source-site", "project-source", "project-site-node", 1));
        simulation.AddFacility(new Facility("project-site", "project-site-node", FacilityKind.Warehouse, new Inventory()));
        var yard = new Facility("project-yard-warehouse", "project-yard", FacilityKind.Warehouse, new Inventory());
        simulation.AddFacility(yard);
        var factoryStock = new Inventory();
        factoryStock.Add(ResourceKind.BridgeKit, 1);
        simulation.AddFacility(new Facility("project-factory-stock", "project-site-node", FacilityKind.Warehouse, factoryStock));

        simulation.Design.Place(new DesignElement("project-road-design", "infrastructure.road.pavement",
            3, 0, 2, 1, ["road-in", "road-out"]));
        var construction = new ConstructionSystem(simulation);
        construction.RegisterFactory(new ConstructionFactory("project-roadworks", "project-site-node", factoryStock));
        construction.ManufactureUnit("project-roadworks", "project-crane", ConstructionUnitKind.Crane,
            batteryCapacity: 20, cargoCapacity: 2,
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 });
        var craneReceipt = construction.BeginUnitCommissioning("project-crane", ["source-site", "source-site"]).Complete();
        var forgedCraneReceipt = new ConstructionUnitCommissioningReceipt(simulation, "project-crane",
            "project-roadworks", "project-site-node", ["source-site", "source-site"], "project-site-node",
            craneReceipt.Fingerprint);
        Throws<InvalidOperationException>(() => construction.CommissionUnit(forgedCraneReceipt),
            "a matching-looking receipt that was not registered by a completed traversal cannot commission a unit");
        Check(!simulation.Vehicles["project-crane"].IsCommissioned,
            "rejected forged construction evidence leaves the manufactured unit uncommissioned");
        construction.CommissionUnit(craneReceipt);
        var project = construction.CreateProject("project-road-paving", "project-road-design", "project-site",
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 2, [ResourceKind.RawOre] = 1 }, workRequired: 3);
        var roads = new MineRoadSystem(simulation,
            new RoadClassSpecification(RoadSurface.Dirt, 30, 20, 1),
            new RoadClassSpecification(RoadSurface.Pavement, 60, 40, 1));
        var mine = roads.RegisterMine("project-mine", "project-site-node", ResourceKind.RawOre, stock: 10, extractionPerCycle: 1);
        roads.ConnectDirtRoad("project-upgrade-lane", mine.Id, yard.Id, receiverThroughputPerCycle: 8);

        var sourceProfile = new ResourceAcquisitionProfile("bridgekit-deposit", ResourceKind.BridgeKit,
            ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
            new ResourceCaptureRate(unitsPerWorkCycle: 2, workTicksPerCycle: 1));
        var source = new ResourceSource(sourceProfile, initialStock: 5);
        simulation.RegisterResourceSource(source, "project-source");
        var rawOreProfile = new ResourceAcquisitionProfile("project-ore-deposit", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
            new ResourceCaptureRate(unitsPerWorkCycle: 1, workTicksPerCycle: 1));
        var rawOreSource = new ResourceSource(rawOreProfile, initialStock: 3);
        simulation.RegisterResourceSource(rawOreSource, "project-source");
        var hauler = new Vehicle("project-hauler", VehicleRole.Transfer, "project-yard",
            batteryCapacity: 30, cargoCapacity: 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddScenarioVehicle(hauler);
        var competingHauler = new Vehicle("project-hauler-2", VehicleRole.Transfer, "project-yard",
            batteryCapacity: 30, cargoCapacity: 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddScenarioVehicle(competingHauler);
        var rawOreHauler = new Vehicle("project-raw-ore-hauler", VehicleRole.Transfer, "project-yard",
            batteryCapacity: 30, cargoCapacity: 5,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddScenarioVehicle(rawOreHauler);

        Throws<InvalidOperationException>(() => simulation.CreateScenarioConstructionDeliveryOrder(
            "unapproved-order", hauler.Id, source.Profile.SourceId, construction, project.Id, quantity: 1),
            "project material dispatch must require explicit construction approval");

        construction.ApproveProject(project.Id);
        roads.BeginPavementUpgrade("project-upgrade-lane", construction, project.Id);

        var accepted = simulation.CreateScenarioConstructionDeliveryOrder(
            "project-material-order", hauler.Id, source.Profile.SourceId, construction, project.Id, quantity: 2);
        Check(accepted.Status == ResourceDeliveryOrderStatus.Accepted
            && accepted.ConstructionProjectId == project.Id
            && accepted.DestinationFacilityId == project.SiteFacilityId,
            "the delivery order must bind to the approved project's exact site and manifest");

        Throws<InvalidOperationException>(() => simulation.CreateScenarioResourceDeliveryOrder(
            "generic-bypass-order", rawOreHauler.Id, source.Profile.SourceId,
            project.SiteFacilityId, quantity: 1),
            "a generic order must not bypass an active project-bound reservation for the same site and resource");

        Throws<InvalidOperationException>(() => simulation.CreateScenarioConstructionDeliveryOrder(
            "project-overbooked-order", competingHauler.Id, source.Profile.SourceId, construction, project.Id, quantity: 1),
            "active inbound material orders must reserve the project's remaining manifest and prevent overbooking");

        var secondProject = construction.CreateProject("project-road-paving-2", "project-road-design", "project-site",
            new Dictionary<ConstructionUnitKind, int> { [ConstructionUnitKind.Crane] = 1 },
            new Dictionary<ResourceKind, int> { [ResourceKind.BridgeKit] = 1 }, workRequired: 3);
        construction.ApproveProject(secondProject.Id);
        var secondProjectOrder = simulation.CreateScenarioConstructionDeliveryOrder(
            "project-material-order-2", competingHauler.Id, source.Profile.SourceId,
            construction, secondProject.Id, quantity: 1);
        Check(secondProjectOrder.Status == ResourceDeliveryOrderStatus.Accepted
            && secondProjectOrder.ConstructionProjectId == secondProject.Id,
            "one project's inbound reservation must not consume another project's distinct material manifest at the same site");
        var rawOreOrder = simulation.CreateScenarioConstructionDeliveryOrder(
            "project-raw-ore-order", rawOreHauler.Id, rawOreSource.Profile.SourceId,
            construction, project.Id, quantity: 1);
        Check(rawOreOrder.Status == ResourceDeliveryOrderStatus.Accepted
            && rawOreOrder.ConstructionProjectId == project.Id
            && rawOreOrder.Resource == ResourceKind.RawOre,
            "a second resource kind in the same project manifest must be supplied by its own bound order");

        var timeline = new List<object>();
        void CaptureTimeline(string id, string title, string detail, string orderStatus)
        {
            timeline.Add(new
            {
                id,
                title,
                detail,
                orderStatus,
                projectState = project.State.ToString(),
                workCompleted = project.WorkCompleted,
                laneSurface = roads.Lanes["project-upgrade-lane"].Surface.ToString(),
                mineLevel = roads.GetMineLevel(mine.Id),
                bridgeKitAtSite = simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.BridgeKit],
                rawOreAtSite = simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.RawOre],
                bridgeKitSourceRemaining = source.RemainingStock,
                rawOreSourceRemaining = rawOreSource.RemainingStock,
                yardRawOre = yard.Stock[ResourceKind.RawOre],
                materialsCommitted = project.MaterialsCommitted
            });
        }

        CaptureTimeline("dispatch", "Dispatch accepted", "Two project-bound orders reserve the exact BridgeKit and RawOre requirements. Construction remains gated.", accepted.Status.ToString());

        var order = accepted;
        for (var operation = 1; operation <= 20 && order.Status != ResourceDeliveryOrderStatus.Completed; operation++)
        {
            order = simulation.AdvanceResourceDeliveryOrder(
                "project-material-order", $"project-material-op-{operation}");
            Check(order.Status != ResourceDeliveryOrderStatus.Blocked,
                "the approved project material order must complete without a logistics blocker");
        }

        Check(order.Status == ResourceDeliveryOrderStatus.Completed
            && order.ConstructionProjectId == project.Id
            && simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.BridgeKit] == 2
            && source.RemainingStock == 3
            && hauler.CargoCount == 0,
            "the exact project manifest must arrive through finite source acquisition and a typed physical handoff");
        CaptureTimeline("bridge-kit", "BridgeKit delivered", "The first physical handoff is complete. The project still waits because RawOre is missing.", order.Status.ToString());

        roads.AdvancePavementUpgrade("project-upgrade-lane", construction, workUnits: 1);
        Check(project.State == ConstructionProjectState.WaitingForMaterials
            && project.WorkCompleted == 0
            && roads.Lanes["project-upgrade-lane"].Surface == RoadSurface.Dirt
            && !project.MaterialsCommitted,
            "a partial material manifest must block construction without committing any resources or work");
        CaptureTimeline("manifest-block", "Incomplete manifest blocks work", "No materials are committed and the lane remains dirt while the second resource is outstanding.", order.Status.ToString());

        var rawOreDelivery = rawOreOrder;
        for (var operation = 1; operation <= 20 && rawOreDelivery.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            rawOreDelivery = simulation.AdvanceResourceDeliveryOrder(
                "project-raw-ore-order", $"project-raw-ore-op-{operation}");
        Check(rawOreDelivery.Status == ResourceDeliveryOrderStatus.Completed
            && simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.RawOre] == 1
            && rawOreSource.RemainingStock == 2,
            "the remaining resource-kind order must complete the approved project's exact material manifest");
        CaptureTimeline("manifest-ready", "Full manifest assembled", "Both required resource kinds are physically at the site. The construction authority can now commit the manifest.", rawOreDelivery.Status.ToString());

        roads.AdvancePavementUpgrade("project-upgrade-lane", construction, workUnits: 1);
        Check(project.State == ConstructionProjectState.InProgress
            && project.WorkCompleted == 1
            && roads.Lanes["project-upgrade-lane"].Surface == RoadSurface.Dirt
            && project.MaterialsCommitted,
            "only a complete multi-resource manifest may be committed for partial project work");
        CaptureTimeline("work-started", "Construction underway", "The manifest is committed and the crane has advanced the project; the lane is not yet operational.", rawOreDelivery.Status.ToString());
        roads.AdvancePavementUpgrade("project-upgrade-lane", construction, workUnits: 2);
        Check(project.State == ConstructionProjectState.WorkComplete
            && roads.Lanes["project-upgrade-lane"].Surface == RoadSurface.Pavement
            && !roads.Lanes["project-upgrade-lane"].IsUpgrading
            && simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.BridgeKit] == 0,
            "the lane must become paved only when its material- and crew-gated project completes");
        CaptureTimeline("paved", "Paving complete", "The existing construction lifecycle reaches WorkComplete before the lane surface changes to pavement.", rawOreDelivery.Status.ToString());

        var secondOrder = secondProjectOrder;
        for (var operation = 1; operation <= 20 && secondOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
            secondOrder = simulation.AdvanceResourceDeliveryOrder(
                "project-material-order-2", $"project-material-op-2-{operation}");
        Check(secondOrder.Status == ResourceDeliveryOrderStatus.Completed
            && secondOrder.ConstructionProjectId == secondProject.Id
            && simulation.Facilities[secondProject.SiteFacilityId].Stock[ResourceKind.BridgeKit] == 1,
            "a separate project's reserved material order must complete without being mistaken for the first project's inbound reservation");
        construction.Advance(secondProject.Id, 1);
        Check(secondProject.State == ConstructionProjectState.InProgress
            && secondProject.WorkCompleted == 1
            && secondProject.AssignedUnitIds.Contains("project-crane", StringComparer.Ordinal)
            && simulation.Facilities[secondProject.SiteFacilityId].Stock[ResourceKind.BridgeKit] == 0,
            "the same finite construction crew must be reusable by a second project after the first project completes");
        construction.Advance(secondProject.Id, int.MaxValue);
        Check(secondProject.State == ConstructionProjectState.WorkComplete
            && secondProject.WorkCompleted == secondProject.WorkRequired,
            "a maximum positive work grant must cap at remaining work without overflowing after material commitment or crew reservation");

        var serviceHauler = new Vehicle("project-service-hauler", VehicleRole.Transfer,
            "project-site-node", batteryCapacity: 20, cargoCapacity: 8, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddScenarioVehicle(serviceHauler);
        roads.RegisterVehicleProfile(serviceHauler.Id, new RoadVehicleProfile(emptyWeight: 10, weightPerCargoUnit: 2));
        roads.AssignScenarioVehicle("project-upgrade-lane", serviceHauler.Id);
        Check(roads.GetMineLevel(mine.Id) == 1
            && roads.GetQualifyingLaneIds(mine.Id).SequenceEqual(["project-upgrade-lane"]),
            "a completed paved lane contributes to derived mine level only after an eligible hauler is assigned");

        var delivery = roads.DeliverCycle("project-upgrade-lane");
        Check(delivery.Delivered == 1
            && mine.Stock == 9
            && yard.Stock[ResourceKind.RawOre] == 1
            && roads.GetMineLevel(mine.Id) == 1,
            "the newly operational lane must perform a real mine-to-warehouse delivery");
        CaptureTimeline("operational", "Mine logistics online", "An eligible hauler uses the completed paved lane and delivers ore to the warehouse.", order.Status.ToString());

        Projection = new
        {
            orderId = order.OrderId,
            projectId = project.Id,
            orderStatus = order.Status.ToString(),
            projectState = project.State.ToString(),
            laneSurface = roads.Lanes["project-upgrade-lane"].Surface.ToString(),
            mineLevel = roads.GetMineLevel(mine.Id),
            deliveredMaterial = simulation.Facilities[project.SiteFacilityId].Stock[ResourceKind.BridgeKit],
            mineDeliveryQuantity = delivery.Delivered,
            sourceRemaining = source.RemainingStock,
            rawOreSourceRemaining = rawOreSource.RemainingStock,
            materialManifest = new
            {
                bridgeKit = project.RequiredMaterials[ResourceKind.BridgeKit],
                rawOre = project.RequiredMaterials[ResourceKind.RawOre],
                committed = project.MaterialsCommitted
            },
            secondProjectState = secondProject.State.ToString(),
            yardRawOre = yard.Stock[ResourceKind.RawOre],
            projectCrew = project.AssignedUnitIds.ToArray(),
            timeline = timeline
        };
    }
}
