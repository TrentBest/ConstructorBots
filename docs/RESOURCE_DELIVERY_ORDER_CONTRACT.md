# Resource delivery order contract

**Status:** first sequential executor implemented and CI-verified. Simulation #289 and Pages #504 both passed at exact source `29f1f5f05f4ceba3de96b90750f1a4088ed8cd3c`; Pages uploaded artifact `16258176300`. The deployment gate was skipped.
**Owner:** ConstructorBots owns order lifecycle and physical logistics policy. Existing simulation subsystems remain authoritative for route planning, movement, controlled intersections, finite acquisition, inventory, and cargo handoffs.

## Purpose and scope

A delivery order composes the read-only `ResourceDeliveryTripPlan` with existing mutation APIs. The first executable slice turns one accepted plan into a bounded, observable, retry-safe delivery and return trip. It is an API-level simulation transaction, not yet a player-facing control.

The supported slice is deliberately narrow: one vehicle, one finite source, one resource kind, one receiver, one requested quantity, and one return node. It accepts only circuits that do not require a controlled-intersection passage. Multi-vehicle dispatch, simultaneous execution, durable recovery, and generalized production scheduling are not included.

## Accepted order

`Simulation.CreateResourceDeliveryOrder(orderId, vehicleId, sourceId, destinationFacilityId, quantity)`:
- Requires a nonblank, unique order ID within the Simulation instance and a positive quantity.
- Captures the current `ResourceDeliveryTripPlan`, resource kind, exact requested quantity, and original vehicle node as the return node.
- Rejects an infeasible plan, a requested quantity above the planner's currently feasible quantity, or any circuit requiring a controlled-intersection passage.
- Does not reserve source stock, receiver capacity, traffic, or energy. Existing authorities validate live state when each mutation occurs.

The order snapshot is exposed by `GetResourceDeliveryOrder`. The order's route plan is retained internally; callers receive an immutable `ResourceDeliveryOrderSnapshot`.

## Lifecycle

The implemented progression is:

1. **Accepted** — immutable order identity, plan, quantity, and return node recorded.
2. **Acquiring** — the first advance has executed the outbound move (or confirmed the vehicle is already at the source); the vehicle is at the registered source.
3. **Delivering** — the bounded acquisition job has captured the exact requested quantity. This phase first moves to the receiver, then performs the physical unload on a later advance.
4. **Returning** — the receiver has credited the manifest and issued a typed cargo-transfer receipt; the vehicle is returning to its original node.
5. **Completed** — the delivery receipt exists and the vehicle is back at its original node.
6. **Blocked** — an `InvalidOperationException` prevents the current stage from progressing; the reason and resume stage are retained.

The public `Outbound` enum value is reserved but is not currently emitted as a snapshot state; outbound movement is the first operation performed while the order is Accepted. Cancellation is not implemented. A depleted source that cannot satisfy the accepted quantity leaves the order Blocked; no partial-delivery policy is inferred.

## Operation identity and replay

`Simulation.AdvanceResourceDeliveryOrder(orderId, operationId, acquisitionTicks)` performs one stage operation. The journal key is the pair `(OrderId, OperationId)`. The acquisition-tick argument is recorded with the result:
- Same key and same arguments returns the original immutable snapshot without repeating the operation.
- Same key with different acquisition-tick arguments fails as a conflict.
- A blocked result is replayed for the same operation ID. A later retry uses a new operation ID and retries the retained stage.
- New operation IDs after completion return the completed snapshot without mutating the world.

The journal is in-memory and scoped to one Simulation instance. It is not durable, crash-safe, process-restart capable, or a distributed exactly-once guarantee. Concurrent callers are not serialized by a thread-safe transaction boundary.

## Existing authorities and invariants

- **Route and movement:** the accepted plan's outbound, delivery, and return segment lists are executed through `Simulation.Move`. Each ordinary leg is one movement command; live route openness, position, and energy are revalidated by the movement authority.
- **Acquisition:** `Simulation.AcquireResource` now accepts a lifetime maximum quantity. The order passes its exact requested quantity to the existing `ResourceAcquisitionJob`; a partial final capture cycle is capped at the remaining order quantity.
- **Cargo handoff:** the receiver unload uses `Simulation.UnloadCargo` with the exact requested manifest. The existing atomic inventory preflight and typed `CargoTransferReceipt` remain authoritative.
- **Conservation:** the source reserve is debited only by successful capture; captured units enter vehicle cargo; the receiver is credited only by the successful unload. Replay must not duplicate source debit, movement energy charge, cargo, or receiver credit.
- **Controlled intersections:** all circuits with controlled-intersection passages are rejected by this first executor. No route may bypass `RequestIntersectionPassage` and `AdvanceTrafficTick`.
- **Construction:** the order does not consume a construction-project manifest or advance project work. `ConstructionSystem` remains the authority for approvals, materials, crews, equipment, and work.

## Verified evidence and remaining work

Simulation #295 verifies duplicate order rejection; rejection of overlapping active orders on one vehicle; a complete non-junction outbound/acquisition/delivery/return circuit; exact bounded capture including a partial final cycle; same-operation replay; conflicting arguments; a blocked receiver-capacity handoff with stable blocked-operation replay and successful retry under a new operation ID; fresh acquisition session for a subsequent order; one receiver credit and typed receipt; cargo conservation; and fail-closed rejection of a controlled-junction circuit. Pages #510 runs the same-source deterministic harness, validates the order projection, and uploads the source-derived process schematic. Neither workflow deployed Pages.

Still required: controlled-junction request/wait/grant/occupancy/clearance as replayable order steps; failure-injection and stale-state tests at every mutation boundary; concurrency policy; cancellation/compensation; approved construction-project integration; and a consequential player-controlled scenario. The current Pages diagram is a deterministic process schematic, not a live player session or a spatial map.

Do not create a second route graph, traffic manager, inventory ledger, or construction lifecycle to fill these gaps. Extend the existing domain owners and keep every documented claim tied to executable evidence.
