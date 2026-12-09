# Resource delivery order contract

**Status:** sequential delivery-order execution now supports complete staged controlled-junction passages through the existing reservation/tick authority. Simulation [#298](https://github.com/TrentBest/ConstructorBots/actions/runs/48253052201) and Pages [#513](https://github.com/TrentBest/ConstructorBots/actions/runs/48253053088) passed at exact source `df6578eeb262669c759ca0a692f7382ea326b59a`, including per-operation replay checks during junction traversal; Pages uploaded artifact `16259981002`. Pages [#514](https://github.com/TrentBest/ConstructorBots/actions/runs/48253228437) passed the source-derived junction visual at exact site source `f08858be33a0a60799a8d51adf62c9caaa7aef9f` and uploaded artifact `16259568344`. Deployment was skipped.
**Owner:** ConstructorBots owns order lifecycle and physical logistics policy. Existing simulation subsystems remain authoritative for route planning, movement, controlled intersections, finite acquisition, inventory, and cargo handoffs.

## Purpose and scope

A delivery order composes the read-only `ResourceDeliveryTripPlan` with existing mutation APIs. The first executable slice turns one accepted plan into a bounded, observable, retry-safe delivery and return trip. It is an API-level simulation transaction, not yet a player-facing control.

The supported slice is deliberately narrow: one vehicle, one finite source, one resource kind, one receiver, one requested quantity, and one return node. Complete through-passages at explicitly registered controlled intersections are supported; a route leg that starts or terminates inside a controlled junction remains unstaged and is rejected. Multi-vehicle dispatch, simultaneous execution, durable recovery, and generalized production scheduling are not included.

## Accepted order

`Simulation.CreateResourceDeliveryOrder(orderId, vehicleId, sourceId, destinationFacilityId, quantity)`:
- Requires a nonblank, unique order ID within the Simulation instance and a positive quantity.
- Captures the current `ResourceDeliveryTripPlan`, resource kind, exact requested quantity, and original vehicle node as the return node.
- Rejects an infeasible plan, a requested quantity above the planner's currently feasible quantity, any circuit with an unstaged controlled-intersection leg, or a vehicle that already has a non-completed delivery order.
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

- **Route and movement:** the accepted plan compiles outbound, delivery, and return legs into ordered `Move` and `IntersectionPassage` actions. Ordinary chunks use `Simulation.Move`; a complete junction passage uses `RequestIntersectionPassage` and `AdvanceTrafficTick`. The intersection controller alone charges incoming/outgoing segment energy and moves the vehicle through the conflict zone. The executor never bypasses either authority.
- **Acquisition:** `Simulation.AcquireResource` now accepts a lifetime maximum quantity. The order passes its exact requested quantity to the existing `ResourceAcquisitionJob`; a partial final capture cycle is capped at the remaining order quantity.
- **Cargo handoff:** the receiver unload uses `Simulation.UnloadCargo` with the exact requested manifest. The existing atomic inventory preflight and typed `CargoTransferReceipt` remain authoritative.
- **Conservation:** the source reserve is debited only by successful capture; captured units enter vehicle cargo; the receiver is credited only by the successful unload. Replay must not duplicate source debit, movement energy charge, cargo, or receiver credit.
- **Controlled intersections:** fully staged through-passages are executed by retaining a pending intersection/reservation ID in the order snapshot and advancing the existing global `AdvanceTrafficTick` authority until the reservation clears. The route action advances only after clearance. Routes beginning or ending inside a controlled junction remain infeasible; no alternate traffic authority is introduced.
- **Construction:** the order does not consume a construction-project manifest or advance project work. `ConstructionSystem` remains the authority for approvals, materials, crews, equipment, and work.

## Verified evidence and remaining work

Simulation #298 verifies duplicate and overlapping-order rejection; bounded partial-final-cycle capture; operation replay and argument conflicts; blocked receiver-capacity recovery; fresh acquisition after completion; a complete controlled-junction circuit with two cleared reservations; and per-operation junction replay that leaves vehicle position, energy, and reservation state unchanged. The junction fixture advances request → grant/occupancy → multi-tick traversal → clearance on delivery and return. Pages #513 ran the same-source deterministic harness and uploaded artifact `16259981002`. Pages #514 validated and packaged the separate source-derived junction scene in artifact `16259568344`; neither deployment job ran.

Still required: targeted interruption/recovery tests around pending reservations and route changes; concurrency policy; cancellation/compensation; approved construction-project integration; and a consequential player-controlled scenario. The global traffic tick intentionally remains the shared traffic authority and may advance other registered traffic systems in the same Simulation tick. The current Pages diagram is a deterministic process schematic, not a live player session or a spatial map.

Do not create a second route graph, traffic manager, inventory ledger, or construction lifecycle to fill these gaps. Extend the existing domain owners and keep every documented claim tied to executable evidence.
