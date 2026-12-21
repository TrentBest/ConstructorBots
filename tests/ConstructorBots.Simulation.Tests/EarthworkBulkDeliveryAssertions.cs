using ConstructorBots.Simulation;

namespace ConstructorBots.Simulation.Tests;

internal static class EarthworkBulkDeliveryAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Tracks.AddNode(new TrackNode("bulk-test-start", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("bulk-test-stockpile", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("bulk-test-receiver", 2, 0));
        simulation.Tracks.Add(new TrackSegment("bulk-test-commission", "bulk-test-start", "bulk-test-stockpile", 1));
        simulation.Tracks.Add(new TrackSegment("bulk-test-delivery", "bulk-test-stockpile", "bulk-test-receiver", 2));
        simulation.Tracks.Add(new TrackSegment("bulk-test-return", "bulk-test-receiver", "bulk-test-stockpile", 2));

        var vehicle = new Vehicle("bulk-test-hauler", VehicleRole.General,
            "bulk-test-start", 20, 10, VehicleTool.CargoHandling);
        simulation.AddVehicle(vehicle);
        var build = new VehicleArchitectureResultant(
            "bulk-test-chassis",
            new VehicleLocomotionProfile(LocomotionMode.Bipedal, 2, TravelEnvironment.Road),
            Array.Empty<VehicleMountedModule>(),
            100, 100, 200, 10,
            Array.Empty<VehicleTransactorKind>(), null, null, null,
            BulkVolumeCapacityCubicMetres: 5d);
        var traversal = new VehicleArchitectureCommissioningTraversal(
            simulation, vehicle.Id, build,
            new VehicleTestDriveCourse("bulk-test-course", VehicleDomain.Ground, 1, 10, 100),
            ["bulk-test-commission"]);
        Check(traversal.AdvanceNextCheckpoint(1d)
            && traversal.Status == VehicleTestDriveSessionStatus.Completed,
            "bulk hauler completes its exact-architecture proving checkpoint with a measured positive volume observation");
        simulation.CommissionExistingArchitectureVehicle(vehicle.Id, build, traversal.IssueReceipt());
        Check(simulation.IsArchitectureBulkVolumeCapacityProven(vehicle.Id, build)
            && vehicle.NodeId == "bulk-test-stockpile",
            "bulk shipment starts only after the exact vehicle architecture has a complete commissioned volume proof");

        var material = new EarthworkMaterialIdentity(17, "layer.bulk-test", "formation.cut");
        var sourceLedger = new EarthworkMaterialDispositionLedger(
            "bulk-test-source-evidence", "terrain-source-r1", "m^3",
            [new EarthworkMeasuredMaterial(material, 8, 2d)]);
        sourceLedger.Allocate("bulk-test-allocation", material,
            EarthworkMaterialDisposition.Stockpiled, "stockpile.bulk-test", 2d, "m^3");
        var withdrawal = sourceLedger.WithdrawStockpile("bulk-test-withdrawal",
            "stockpile.bulk-test", material, "formation.bulk-test-receiver", 1.5d, "m^3");
        var manifest = EarthworkBulkCargoManifest.Create("bulk-test-manifest",
            vehicle.Id, build, simulation, sourceLedger, withdrawal);

        var receiverLedger = new EarthworkMaterialDispositionLedger(
            "bulk-test-receiver-evidence", "terrain-receiver-r1", "m^3",
            [new EarthworkMeasuredMaterial(material, 4, 1d)]);
        var accepted = simulation.CreateEarthworkBulkDeliveryOrder(
            "bulk-test-order", manifest, build, sourceLedger, receiverLedger,
            "bulk-test-stockpile", "bulk-test-receiver",
            "receiver.facility-01", "formation.bulk-test-receiver", "terrain-receiver-r2");
        Check(accepted.Status == EarthworkBulkDeliveryOrderStatus.Accepted
            && !accepted.IsLoaded && receiverLedger.Imports.Count == 0,
            "accepting a typed bulk manifest neither loads the vehicle nor records receiver import");

        var outbound = simulation.AdvanceEarthworkBulkDeliveryOrder("bulk-test-order", "bulk-step-1");
        Check(outbound.Status == EarthworkBulkDeliveryOrderStatus.Loading
            && receiverLedger.Imports.Count == 0,
            "the vehicle must reach the stockpile node before loading");
        var loaded = simulation.AdvanceEarthworkBulkDeliveryOrder("bulk-test-order", "bulk-step-2");
        Check(loaded.Status == EarthworkBulkDeliveryOrderStatus.Delivering
            && loaded.IsLoaded && receiverLedger.Imports.Count == 0,
            "the loading step records the typed manifest as onboard without creating a receiver receipt");
        var delivered = simulation.AdvanceEarthworkBulkDeliveryOrder("bulk-test-order", "bulk-step-3");
        Check(delivered.Status == EarthworkBulkDeliveryOrderStatus.Returning
            && !delivered.IsLoaded
            && delivered.ImportReceiptOperationId == "bulk-test-order:receiver-handoff"
            && receiverLedger.Imports.Count == 1
            && receiverLedger.Imports[0].ManifestId == manifest.ManifestId
            && receiverLedger.Imports[0].Quantity == manifest.MeasuredVolumeCubicMetres,
            "receiver import is emitted with manifest provenance only after route arrival at the receiver");
        var completed = simulation.AdvanceEarthworkBulkDeliveryOrder("bulk-test-order", "bulk-step-4");
        Check(completed.Status == EarthworkBulkDeliveryOrderStatus.Completed
            && vehicle.NodeId == "bulk-test-stockpile"
            && receiverLedger.Imports.Count == 1,
            "shipment completion requires the vehicle to return to its original node without duplicating import");
        var replay = simulation.AdvanceEarthworkBulkDeliveryOrder("bulk-test-order", "bulk-step-4");
        Check(replay == completed && receiverLedger.Imports.Count == 1,
            "identical shipment operation replay returns its original snapshot and does not duplicate receiver import");
        Console.WriteLine("PASS: typed earthwork bulk shipment lifecycle");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"FAIL: {message}");
    }
}
