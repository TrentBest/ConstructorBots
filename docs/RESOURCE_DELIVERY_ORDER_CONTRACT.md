# Resource delivery order contract

**Status:** sequential delivery orders now support staged controlled-junction passages and approved-project material delivery. Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`; Pages uploaded artifact `16263242688`. The harness verifies multi-resource project manifests supplied by separate bound orders, incomplete-manifest work gating, same-project overbooking rejection, independent reservations for a second project sharing the site, finite crane reuse, generic-order bypass rejection, and aggregate finite receiver-capacity reservation. Deployment was skipped.
**Owner:** ConstructorBots owns order lifecycle and physical logistics policy. Existing simulation subsystems remain authoritative for route planning, movement, controlled intersections, finite acquisition, inventory, and cargo handoffs.

## Purpose and scope

A delivery order composes the read-only `ResourceDeliveryTripPlan` with existing mutation APIs. The executable slice turns one accepted plan into a bounded, observable, retry-safe delivery and return trip. An optional project-bound entry point delivers one required resource into an approved construction project's exact site; the existing ConstructionSystem then consumes the manifest and advances work. This remains an API-level simulation transaction, not yet a player-facing control.

The supported slice is deliberately narrow: one vehicle, one finite source, one resource kind, one receiver, one requested quantity, and one return node. Complete through-passages at explicitly registered controlled intersections are supported; a route leg that starts or terminates inside a controlled junction remains unstaged and is rejected. Multi-vehicle dispatch, simultaneous execution, durable recovery, and generalized production scheduling are not included.

## Accepted order

`Simulation.CreateResourceDeliveryOrder(orderId, vehicleId, sourceId, destinationFacilityId, quantity)`:
- Requires a nonblank, unique order ID within the Simulation instance and a positive quantity.
- Captures the current `ResourceDeliveryTripPlan`, resource kind, exact requested quantity, and original vehicle node as the return node.
- Rejects an infeasible plan, a requested quantity above the planner's currently feasible quantity, any circuit with an unstaged controlled-intersection leg, or a vehicle that already has a non-completed delivery order.
- Does not reserve source stock, receiver capacity, traffic, or energy. Existing authorities validate live state when each mutation occurs.

`Simulation.CreateConstructionDeliveryOrder(orderId, vehicleId, sourceId, construction, projectId, quantity)` is the approved-project path. It requires the supplied `ConstructionSystem` to belong to the same `Simulation`, the project to be approved and unfinished, and the source resource to appear in the project's required-material manifest. The destination is fixed to the project's site facility. Site stock plus active inbound orders bound to that project/resource, plus unbound generic orders to the same site/resource, are counted before accepting a quantity. A generic order cannot be added after a matching project-bound order is active, and all active inbound orders reserve finite receiver capacity across resources. The accepted snapshot records `ConstructionProjectId`. Generic facility orders remain available through `CreateResourceDeliveryOrder`.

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
- **Construction:** a project-bound order delivers material to the approved project's site and reserves its inbound quantity against the remaining material manifest. The order itself does not approve the project, commit materials, assign crews, or advance work. `ConstructionSystem` remains authoritative for approval, material commitment, equipment, crews, and work. The existing `MineRoadSystem.BeginPavementUpgrade/AdvancePavementUpgrade` adapter changes a bound lane to pavement only when its ConstructionSystem project reaches `WorkComplete`.

## Verified evidence and remaining work

Simulation #314 verifies the project-bound vertical slice: unapproved dispatch rejection; same-Simulation ownership; project/site/resource binding; separate BridgeKit and RawOre orders; incomplete-manifest work gating; same-project overbooking rejection; independent reservation for a second project at the same site; exact finite-source acquisition; typed physical receipts; project material commitment; crane-gated partial work; pavement transition only at `WorkComplete`; finite crane reuse; eligible-hauler assignment; and subsequent mine-to-warehouse ore delivery with derived mine level 1. The generic-order bypass guard, aggregate receiver-capacity reservation, controlled-junction passage, and per-operation replay are also covered. Pages #532 uploaded artifact `16263242688`; deployment was skipped.

Still required: targeted interruption/recovery tests around pending reservations and route changes; concurrency policy; cancellation/compensation; a single atomic multi-resource order transaction (projects can currently be supplied with separate single-resource orders); durable recovery; and a consequential player-controlled scenario. Active inbound quantities remain reserved until an order completes because cancellation is not implemented. The global traffic tick remains the shared traffic authority and may advance other registered traffic systems in the same Simulation tick. The original delivery-circuit and junction diagrams are deterministic process schematics, not live traffic telemetry or spatial maps; the nested Blazor app is a separate live browser-local C# player session.

Do not create a second route graph, traffic manager, inventory ledger, or construction lifecycle to fill these gaps. Extend the existing domain owners and keep every documented claim tied to executable evidence.


## Browser command recovery boundary

The browser Experience adapter now treats `Blocked` orders as retryable because `Simulation.AdvanceResourceDeliveryOrder` resumes the recorded phase when a new operation ID is supplied. The visitor sees the stored `BlockReason` and a `RETRY ORDER` action. This is an explicit UI over the existing single-simulation retry semantics, not a second queue or retry authority. It does not add cancellation, compensation, durable restart recovery, or a guarantee that a retry succeeds while the underlying blocker remains.

Simulation [#357](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853097) passed at exact source `d7536671d7696b03788cd2c195d429c9fad36222`; Pages [#599](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853342) passed the browser experience at the same source and uploaded artifact `16356856614`. The Experience assertions cover blocked-order retry eligibility and prevent service-hauler assignment while a lane upgrade is in progress.


## Controlled-junction reservation interruption contract

A pending order may hold a reservation in `Requested` state. If the intersection authority cancels that reservation before grant, the next order operation observes `Cancelled`, clears the stale pending intersection/reservation IDs, and returns without changing the order phase or cargo. A subsequent operation requests a fresh reservation. The operation ID is still replay-safe.

A traffic tick grants and immediately occupies the replacement reservation, moves the vehicle to the junction node, and charges the incoming segment. Once Occupied, `CancelIntersectionPassage` rejects cancellation; the vehicle must complete the traversal and clear the conflict zone. The regression fixture verifies one Cancelled reservation, a fresh Occupied reservation, and two Cleared passages (delivery and return), with exact source/cargo conservation. This is not whole-order cancellation, route-change recovery, or durable restart recovery.

Simulation [#360](https://github.com/TrentBest/ConstructorBots/actions/runs/48453324969) passed at exact C# source `d10319358fb9a496c94163461938bca82e5c2620` with 0 warnings/errors. Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed the deterministic projection, Blazor WebAssembly publish, and Chromium acceptance at exact Pages source `138420d396f5a8f676fa6720d294ec9336f29dbb`, uploading artifact `16357512683` (14.7 MB). Chromium verified the full player-operated yard, corridor author/revise and normalized SVG preview, responsive layout/reset, and the source-derived four-stage junction interruption/recovery timeline. The deployment gate was skipped.
