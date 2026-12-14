using ConstructorBots.Simulation;

internal static class ResourceDeliveryOrderAssertions
{
    public static object Projection { get; private set; } = new
    {
        orderId = "not-run",
        status = "NOT RUN",
        plannedQuantity = 0,
        acquiredQuantity = 0,
        sourceRemaining = 0,
        deliveredQuantity = 0,
        vehicleNode = "unknown",
        energyRemaining = 0,
        receiptId = (string?)null,
        steps = Array.Empty<object>()
    };

    public static object JunctionProjection { get; private set; } = new
    {
        schema = "constructorbots.delivery-order-junction.v1",
        fixture = "not-run",
        status = "NOT RUN",
        vehicleNode = "unknown",
        deliveredQuantity = 0,
        reservations = Array.Empty<object>(),
        steps = Array.Empty<object>(),
        routeActions = Array.Empty<object>()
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
        simulation.Tracks.AddNode(new TrackNode("order-yard", 0, 0));
        simulation.Tracks.AddNode(new TrackNode("order-mine", 1, 0));
        simulation.Tracks.AddNode(new TrackNode("order-receiver", 2, 0));
        simulation.Tracks.Add(new TrackSegment("yard-mine", "order-yard", "order-mine", 1));
        simulation.Tracks.Add(new TrackSegment("mine-receiver", "order-mine", "order-receiver", 1));
        simulation.AddFacility(new Facility("order-warehouse", "order-receiver",
            FacilityKind.Warehouse, new Inventory()));
        var profile = new ResourceAcquisitionProfile("order-deposit", ResourceKind.RawOre,
            ResourceAcquisitionMethod.Mine, ResourceCollectionTool.MiningDrill,
            new ResourceCaptureRate(unitsPerWorkCycle: 3, workTicksPerCycle: 1));
        var source = new ResourceSource(profile, initialStock: 10);
        simulation.RegisterResourceSource(source, "order-mine");
        var vehicle = new Vehicle("order-hauler", VehicleRole.Transfer, "order-yard",
            batteryCapacity: 20, cargoCapacity: 8,
            VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        simulation.AddScenarioVehicle(vehicle);

        var eventCountBeforeRejectedDispatch = simulation.Events.Count;
        Throws<InvalidOperationException>(() => simulation.CreateResourceDeliveryOrder(
            "uncommissioned-order", vehicle.Id, source.Profile.SourceId, "order-warehouse", quantity: 1),
            "production dispatch must reject a legacy scenario vehicle before accepting an order");
        Check(simulation.Events.Count == eventCountBeforeRejectedDispatch,
            "rejected uncommissioned dispatch must not mutate the event ledger");
        
        var accepted = simulation.CreateScenarioResourceDeliveryOrder(
            "order-0001", vehicle.Id, source.Profile.SourceId, "order-warehouse", quantity: 5);
        Throws<InvalidOperationException>(() => simulation.CreateScenarioResourceDeliveryOrder(
            "overlapping-order", vehicle.Id, source.Profile.SourceId, "order-warehouse", quantity: 1),
            "one vehicle cannot accept overlapping delivery orders against the same mutable world state");
        Check(accepted.Status == ResourceDeliveryOrderStatus.Accepted
            && accepted.PlannedQuantity == 5 && accepted.ReturnNodeId == "order-yard",
            "order acceptance must snapshot the exact quantity and original return node");
        Throws<InvalidOperationException>(() => simulation.CreateScenarioResourceDeliveryOrder(
            "order-0001", vehicle.Id, source.Profile.SourceId, "order-warehouse", quantity: 5),
            "an order ID cannot be accepted twice");

        var outbound = simulation.AdvanceResourceDeliveryOrder("order-0001", "outbound");
        var outboundReplay = simulation.AdvanceResourceDeliveryOrder("order-0001", "outbound");
        Check(outbound.Status == ResourceDeliveryOrderStatus.Acquiring
            && outboundReplay == outbound && vehicle.NodeId == "order-mine" && vehicle.Energy == 19,
            "replaying an outbound operation must not move or charge the vehicle twice");

        var captureOne = simulation.AdvanceResourceDeliveryOrder("order-0001", "capture-1");
        var captureReplay = simulation.AdvanceResourceDeliveryOrder("order-0001", "capture-1");
        Check(captureOne.AcquiredQuantity == 3 && captureReplay == captureOne
            && source.RemainingStock == 7 && vehicle.Cargo[ResourceKind.RawOre] == 3,
            "capture replay must return the original outcome without debiting the source twice");
        Throws<InvalidOperationException>(() => simulation.AdvanceResourceDeliveryOrder(
            "order-0001", "capture-1", acquisitionTicks: 2),
            "an operation ID cannot be reused with different arguments");

        var captureTwo = simulation.AdvanceResourceDeliveryOrder("order-0001", "capture-2");
        Check(captureTwo.Status == ResourceDeliveryOrderStatus.Delivering
            && captureTwo.AcquiredQuantity == 5 && source.RemainingStock == 5
            && vehicle.Cargo[ResourceKind.RawOre] == 5,
            "the bounded final capture must stop exactly at the accepted quantity");

        var deliveryMove = simulation.AdvanceResourceDeliveryOrder("order-0001", "delivery-move");
        Check(deliveryMove.Status == ResourceDeliveryOrderStatus.Delivering
            && vehicle.NodeId == "order-receiver" && vehicle.Energy == 18,
            "the delivery leg must use the accepted route and existing movement authority");
        var handoff = simulation.AdvanceResourceDeliveryOrder("order-0001", "delivery-handoff");
        Check(handoff.Status == ResourceDeliveryOrderStatus.Returning
            && handoff.DeliveryReceiptId is not null
            && simulation.Facilities["order-warehouse"].Stock[ResourceKind.RawOre] == 5
            && vehicle.CargoCount == 0 && simulation.CargoTransfers.Count == 1,
            "the receiver handoff must credit the exact manifest once and retain its typed receipt");

        var returned = simulation.AdvanceResourceDeliveryOrder("order-0001", "return");
        var returnedReplay = simulation.AdvanceResourceDeliveryOrder("order-0001", "return");
        Check(returned.Status == ResourceDeliveryOrderStatus.Completed
            && returnedReplay == returned && vehicle.NodeId == "order-yard"
            && vehicle.Energy == 16 && simulation.CargoTransfers.Count == 1,
            "the order completes only after returning, and replay cannot repeat the return leg");
        Check(simulation.GetResourceDeliveryOrder("order-0001") == returned,
            "the query API must expose the same immutable order snapshot");

        Projection = new
        {
            orderId = returned.OrderId,
            status = returned.Status.ToString(),
            plannedQuantity = returned.PlannedQuantity,
            acquiredQuantity = returned.AcquiredQuantity,
            sourceRemaining = source.RemainingStock,
            deliveredQuantity = simulation.Facilities["order-warehouse"].Stock[ResourceKind.RawOre],
            vehicleNode = vehicle.NodeId,
            energyRemaining = vehicle.Energy,
            receiptId = returned.DeliveryReceiptId,
            steps = new[]
            {
                new { operation = "OUTBOUND", status = outbound.Status.ToString() },
                new { operation = "ACQUIRE / CYCLE 1", status = captureOne.Status.ToString() },
                new { operation = "ACQUIRE / FINAL CYCLE", status = captureTwo.Status.ToString() },
                new { operation = "DELIVERY ROUTE", status = deliveryMove.Status.ToString() },
                new { operation = "RECEIVER HANDOFF", status = handoff.Status.ToString() },
                new { operation = "RETURN", status = returned.Status.ToString() }
            }
        };

        var nextOrder = simulation.CreateScenarioResourceDeliveryOrder(
            "order-0002", vehicle.Id, source.Profile.SourceId, "order-warehouse", quantity: 5);
        var nextOutbound = simulation.AdvanceResourceDeliveryOrder("order-0002", "next-outbound");
        var nextCapture = simulation.AdvanceResourceDeliveryOrder("order-0002", "next-capture");
        Check(nextOrder.Status == ResourceDeliveryOrderStatus.Accepted
            && nextOutbound.Status == ResourceDeliveryOrderStatus.Acquiring
            && nextCapture.Status == ResourceDeliveryOrderStatus.Acquiring
            && nextCapture.AcquiredQuantity == 3
            && vehicle.Cargo[ResourceKind.RawOre] == 3 && source.RemainingStock == 2,
            "a completed acquisition job must permit a fresh order with the same bounded quantity");

        var junction = new Simulation();
        junction.Tracks.AddNode(new TrackNode("junction-start", 0, 0));
        junction.Tracks.AddNode(new TrackNode("junction-source", 1, 0));
        junction.Tracks.AddNode(new TrackNode("junction-center", 2, 0));
        junction.Tracks.AddNode(new TrackNode("junction-receiver", 3, 0));
        junction.Tracks.AddNode(new TrackNode("junction-north", 2, -1));
        junction.Tracks.AddNode(new TrackNode("junction-south", 2, 1));
        junction.Tracks.Add(new TrackSegment("junction-start-source", "junction-start", "junction-source", 1));
        junction.Tracks.Add(new TrackSegment("junction-source-center", "junction-source", "junction-center", 1));
        junction.Tracks.Add(new TrackSegment("junction-center-receiver", "junction-center", "junction-receiver", 1));
        junction.Tracks.Add(new TrackSegment("junction-center-north", "junction-center", "junction-north", 1));
        junction.Tracks.Add(new TrackSegment("junction-center-south", "junction-center", "junction-south", 1));
        junction.RegisterAtGradeIntersection("order-junction", "junction-center",
            ["junction-source-center"], ["junction-center-receiver"], traversalTicks: 2);
        junction.AddFacility(new Facility("junction-receiver-facility", "junction-receiver",
            FacilityKind.Warehouse, new Inventory()));
        junction.RegisterResourceSource(new ResourceSource(profile, 10), "junction-source");
        var junctionVehicle = new Vehicle("junction-hauler", VehicleRole.Transfer, "junction-start",
            20, 8, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        junction.AddScenarioVehicle(junctionVehicle);
        var junctionOrder = junction.CreateScenarioResourceDeliveryOrder(
            "junction-order", "junction-hauler", "order-deposit", "junction-receiver-facility", 5);
        var junctionSnapshots = new List<ResourceDeliveryOrderSnapshot>();
        for (var operation = 1; operation <= 30 && junctionOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
        {
            var operationId = $"junction-op-{operation}";
            junctionOrder = junction.AdvanceResourceDeliveryOrder(
                "junction-order", operationId, acquisitionTicks: 1);
            junctionSnapshots.Add(junctionOrder);
            Check(junctionOrder.Status != ResourceDeliveryOrderStatus.Blocked,
                "a fully staged controlled-junction order must not become blocked during its reservation lifecycle");

            var vehicleNodeAfterStep = junctionVehicle.NodeId;
            var energyAfterStep = junctionVehicle.Energy;
            var reservationsAfterStep = junction.Intersections["order-junction"].Reservations.ToArray();
            var replayedStep = junction.AdvanceResourceDeliveryOrder(
                "junction-order", operationId, acquisitionTicks: 1);
            Check(replayedStep == junctionOrder
                && junctionVehicle.NodeId == vehicleNodeAfterStep
                && junctionVehicle.Energy == energyAfterStep
                && junction.Intersections["order-junction"].Reservations.SequenceEqual(reservationsAfterStep),
                "replaying every junction-order operation must not advance traffic, alter reservation state, move, or charge the vehicle twice");
        }
        Check(junctionOrder.Status == ResourceDeliveryOrderStatus.Completed
            && junctionVehicle.NodeId == "junction-start"
            && junction.Facilities["junction-receiver-facility"].Stock[ResourceKind.RawOre] == 5
            && junctionVehicle.CargoCount == 0
            && junction.Intersections["order-junction"].Reservations.Count == 2
            && junction.Intersections["order-junction"].Reservations.All(item => item.Status == IntersectionReservationStatus.Cleared)
            && junctionSnapshots.Any(item => item.PendingIntersectionId == "order-junction"
                && item.PendingReservationId is not null),
            "a complete delivery order must request, wait, occupy, clear, deliver, and return through both staged junction passages");

        var interrupted = new Simulation();
        interrupted.Tracks.AddNode(new TrackNode("interrupt-start", 0, 0));
        interrupted.Tracks.AddNode(new TrackNode("interrupt-source", 1, 0));
        interrupted.Tracks.AddNode(new TrackNode("interrupt-center", 2, 0));
        interrupted.Tracks.AddNode(new TrackNode("interrupt-receiver", 3, 0));
        interrupted.Tracks.AddNode(new TrackNode("interrupt-north", 2, -1));
        interrupted.Tracks.AddNode(new TrackNode("interrupt-south", 2, 1));
        interrupted.Tracks.Add(new TrackSegment("interrupt-start-source", "interrupt-start", "interrupt-source", 1));
        interrupted.Tracks.Add(new TrackSegment("interrupt-source-center", "interrupt-source", "interrupt-center", 1));
        interrupted.Tracks.Add(new TrackSegment("interrupt-center-receiver", "interrupt-center", "interrupt-receiver", 1));
        interrupted.Tracks.Add(new TrackSegment("interrupt-center-north", "interrupt-center", "interrupt-north", 1));
        interrupted.Tracks.Add(new TrackSegment("interrupt-center-south", "interrupt-center", "interrupt-south", 1));
        interrupted.RegisterAtGradeIntersection("interrupt-junction", "interrupt-center",
            ["interrupt-source-center"], ["interrupt-center-receiver"], traversalTicks: 2);
        interrupted.AddFacility(new Facility("interrupt-receiver-facility", "interrupt-receiver",
            FacilityKind.Warehouse, new Inventory()));
        var interruptedSource = new ResourceSource(profile, initialStock: 10);
        interrupted.RegisterResourceSource(interruptedSource, "interrupt-source");
        var interruptedVehicle = new Vehicle("interrupt-hauler", VehicleRole.Transfer, "interrupt-start",
            20, 8, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        interrupted.AddScenarioVehicle(interruptedVehicle);
        var interruptedOrder = interrupted.CreateScenarioResourceDeliveryOrder(
            "interrupt-order", interruptedVehicle.Id, profile.SourceId, "interrupt-receiver-facility", 5);
        interruptedOrder = interrupted.AdvanceResourceDeliveryOrder("interrupt-order", "interrupt-outbound");
        interruptedOrder = interrupted.AdvanceResourceDeliveryOrder("interrupt-order", "interrupt-acquire-1");
        interruptedOrder = interrupted.AdvanceResourceDeliveryOrder("interrupt-order", "interrupt-acquire-2");
        Check(interruptedOrder.Status == ResourceDeliveryOrderStatus.Delivering
            && interruptedOrder.AcquiredQuantity == 5
            && interruptedVehicle.Cargo[ResourceKind.RawOre] == 5,
            "the interruption fixture must stage the exact cargo manifest before requesting right-of-way");

        var requestedBeforeInterruption = interrupted.AdvanceResourceDeliveryOrder(
            "interrupt-order", "interrupt-request-passage");
        var firstReservationId = requestedBeforeInterruption.PendingReservationId;
        var vehicleNodeBeforeInterruption = interruptedVehicle.NodeId;
        var energyBeforeInterruption = interruptedVehicle.Energy;
        Check(firstReservationId is not null
            && interrupted.Intersections["interrupt-junction"].Reservations.Single(item => item.Id == firstReservationId).Status
                == IntersectionReservationStatus.Requested,
            "the delivery order must expose its requested reservation before any traffic tick grants it");

        var cancelledReservation = interrupted.CancelIntersectionPassage("interrupt-junction", firstReservationId!);
        var cancellationObserved = interrupted.AdvanceResourceDeliveryOrder(
            "interrupt-order", "interrupt-observe-cancellation");
        var cancellationReplay = interrupted.AdvanceResourceDeliveryOrder(
            "interrupt-order", "interrupt-observe-cancellation");
        Check(cancelledReservation.Status == IntersectionReservationStatus.Cancelled
            && cancellationObserved == cancellationReplay
            && cancellationObserved.Status == ResourceDeliveryOrderStatus.Delivering
            && cancellationObserved.PendingReservationId is null
            && interruptedVehicle.NodeId == vehicleNodeBeforeInterruption
            && interruptedVehicle.Energy == energyBeforeInterruption
            && interruptedVehicle.Cargo[ResourceKind.RawOre] == 5
            && interruptedSource.RemainingStock == 5,
            "cancelling a requested passage must preserve the order phase, cargo, source debit, vehicle position, and energy; replay must be idempotent");

        var reRequested = interrupted.AdvanceResourceDeliveryOrder(
            "interrupt-order", "interrupt-request-passage-again");
        var replacementReservationId = reRequested.PendingReservationId;
        Check(replacementReservationId is not null && replacementReservationId != firstReservationId
            && interrupted.Intersections["interrupt-junction"].Reservations.Count == 2
            && interrupted.Intersections["interrupt-junction"].Reservations[0].Status == IntersectionReservationStatus.Cancelled
            && interrupted.Intersections["interrupt-junction"].Reservations[1].Status == IntersectionReservationStatus.Requested
            && interruptedVehicle.NodeId == vehicleNodeBeforeInterruption
            && interruptedVehicle.Energy == energyBeforeInterruption
            && interruptedVehicle.Cargo[ResourceKind.RawOre] == 5,
            "the order must issue a fresh reservation after observing cancellation without moving or debiting cargo again");

        interrupted.AdvanceTrafficTick();
        var grantedReservation = interrupted.Intersections["interrupt-junction"].Reservations
            .Single(item => item.Id == replacementReservationId);
        var expectedEnergyAfterGrant = energyBeforeInterruption
            - interrupted.Tracks.Segments.Single(item => item.Id == "interrupt-source-center").EnergyCost;
        var vehicleNodeAfterGrant = interruptedVehicle.NodeId;
        var energyAfterGrant = interruptedVehicle.Energy;
        Check(grantedReservation.Status == IntersectionReservationStatus.Occupied
            && vehicleNodeAfterGrant == "interrupt-center"
            && energyAfterGrant == expectedEnergyAfterGrant,
            "an independent traffic tick must grant and occupy the conflict zone, moving the vehicle to the junction center and charging the incoming segment");
        Throws<InvalidOperationException>(() => interrupted.CancelIntersectionPassage(
            "interrupt-junction", replacementReservationId!),
            "a granted right-of-way reservation cannot be cancelled after it owns the conflict zone");

        for (var operation = 1; operation <= 40 && interruptedOrder.Status != ResourceDeliveryOrderStatus.Completed; operation++)
        {
            interruptedOrder = interrupted.AdvanceResourceDeliveryOrder(
                "interrupt-order", $"interrupt-resume-{operation}", acquisitionTicks: 1);
            Check(interruptedOrder.Status != ResourceDeliveryOrderStatus.Blocked,
                "the interrupted order must resume through the normal reservation protocol");
        }
        var interruptionReservations = interrupted.Intersections["interrupt-junction"].Reservations;
        Check(interruptedOrder.Status == ResourceDeliveryOrderStatus.Completed
            && interruptedVehicle.NodeId == "interrupt-start"
            && interruptedVehicle.CargoCount == 0
            && interruptedSource.RemainingStock == 5
            && interrupted.Facilities["interrupt-receiver-facility"].Stock[ResourceKind.RawOre] == 5
            && interruptionReservations.Count == 3
            && interruptionReservations.Count(item => item.Status == IntersectionReservationStatus.Cancelled) == 1
            && interruptionReservations.Count(item => item.Status == IntersectionReservationStatus.Cleared) == 2,
            "a cancelled requested passage must be replaced, then both delivery and return passages must clear exactly once");

        var interruptionRecovery = new
        {
            firstReservationId,
            firstReservationStatus = cancelledReservation.Status.ToString(),
            cancellationObservedPendingId = cancellationObserved.PendingReservationId,
            replacementReservationId,
            grantedReservationStatus = grantedReservation.Status.ToString(),
            vehicleNodeAfterGrant,
            energyAfterGrant,
            vehicleNodeDuringCancellation = vehicleNodeBeforeInterruption,
            energyDuringCancellation = energyBeforeInterruption,
            cargoDuringCancellation = cancellationObserved.AcquiredQuantity,
            sourceRemainingDuringCancellation = interruptedSource.RemainingStock,
            finalStatus = interruptedOrder.Status.ToString(),
            finalVehicleNode = interruptedVehicle.NodeId,
            deliveredQuantity = interrupted.Facilities["interrupt-receiver-facility"].Stock[ResourceKind.RawOre],
            reservations = interruptionReservations.Select(item => new
            {
                id = item.Id,
                status = item.Status.ToString(),
                direction = item.Direction.ToString()
            }).ToArray()
        };

        var junctionPlan = junction.PlanResourceDeliveryTrip(
            "junction-hauler", "order-deposit", "junction-receiver-facility");
        JunctionProjection = new
        {
            schema = "constructorbots.delivery-order-junction.v1",
            fixture = "staged-two-direction-controlled-junction",
            orderId = junctionOrder.OrderId,
            status = junctionOrder.Status.ToString(),
            vehicleNode = junctionVehicle.NodeId,
            deliveredQuantity = junction.Facilities["junction-receiver-facility"].Stock[ResourceKind.RawOre],
            routeActions = junctionPlan.RouteActions.Select(action => new
            {
                leg = action.Leg.ToString(),
                kind = action.Kind.ToString(),
                segmentIds = action.SegmentIds,
                intersectionId = action.IntersectionId,
                traversalTicks = action.TraversalTicks
            }).ToArray(),
            reservations = junction.Intersections["order-junction"].Reservations.Select(item => new
            {
                id = item.Id,
                direction = item.Direction.ToString(),
                incomingSegmentId = item.IncomingSegmentId,
                outgoingSegmentId = item.OutgoingSegmentId,
                status = item.Status.ToString(),
                remainingTicks = item.RemainingTicks
            }).ToArray(),
            steps = junctionSnapshots.Select(item => new
            {
                operationId = item.LastOperationId,
                status = item.Status.ToString(),
                pendingIntersectionId = item.PendingIntersectionId,
                pendingReservationId = item.PendingReservationId,
                blockReason = item.BlockReason
            }).ToArray(),
            interruptionRecovery
        };

        var blocked = new Simulation();
        blocked.Tracks.AddNode(new TrackNode("blocked-yard", 0, 0));
        blocked.Tracks.AddNode(new TrackNode("blocked-mine", 1, 0));
        blocked.Tracks.AddNode(new TrackNode("blocked-receiver", 2, 0));
        blocked.Tracks.Add(new TrackSegment("blocked-yard-mine", "blocked-yard", "blocked-mine", 1));
        blocked.Tracks.Add(new TrackSegment("blocked-mine-receiver", "blocked-mine", "blocked-receiver", 1));
        var constrainedReceiver = new Facility("blocked-warehouse", "blocked-receiver",
            FacilityKind.Warehouse, new Inventory(capacity: 5));
        blocked.AddFacility(constrainedReceiver);
        blocked.RegisterResourceSource(new ResourceSource(profile, 5), "blocked-mine");
        var blockedVehicle = new Vehicle("blocked-hauler", VehicleRole.Transfer, "blocked-yard",
            20, 5, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        blocked.AddScenarioVehicle(blockedVehicle);
        var capacityCompetitor = new Vehicle("blocked-hauler-2", VehicleRole.Transfer, "blocked-yard",
            20, 5, VehicleTool.MiningDrill | VehicleTool.CargoHandling);
        blocked.AddScenarioVehicle(capacityCompetitor);
        blocked.CreateScenarioResourceDeliveryOrder("blocked-order", blockedVehicle.Id,
            "order-deposit", constrainedReceiver.Id, quantity: 5);
        Throws<InvalidOperationException>(() => blocked.CreateScenarioResourceDeliveryOrder(
            "blocked-overbooked-order", capacityCompetitor.Id, "order-deposit",
            constrainedReceiver.Id, quantity: 1),
            "active inbound orders must reserve finite receiver capacity before a second vehicle is dispatched");
        blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-outbound");
        blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-capture");
        blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-capture-final");
        blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-delivery-route");
        constrainedReceiver.Stock.Add(ResourceKind.BridgeKit, 1);
        var blockedHandoff = blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-handoff");
        Check(blockedHandoff.Status == ResourceDeliveryOrderStatus.Blocked
            && blockedVehicle.Cargo[ResourceKind.RawOre] == 5
            && constrainedReceiver.Stock[ResourceKind.RawOre] == 0
            && blocked.CargoTransfers.Count == 0,
            "a receiver-capacity blocker must leave vehicle cargo and receiver inventory unchanged");
        var blockedReplay = blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-handoff");
        Check(blockedReplay == blockedHandoff && blockedVehicle.Cargo[ResourceKind.RawOre] == 5,
            "replaying a blocked operation ID must return the same blocker even after world conditions change");
        constrainedReceiver.Stock.Remove(ResourceKind.BridgeKit, 1);
        var resumedHandoff = blocked.AdvanceResourceDeliveryOrder("blocked-order", "blocked-handoff-retry");
        Check(resumedHandoff.Status == ResourceDeliveryOrderStatus.Returning
            && blockedVehicle.CargoCount == 0
            && constrainedReceiver.Stock[ResourceKind.RawOre] == 5
            && blocked.CargoTransfers.Count == 1,
            "a blocked receiver handoff must resume under a new operation ID without loss or duplication");
    }
}
