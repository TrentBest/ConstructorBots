# Simulation State Ownership and Persistence Readiness

**Status:** architecture inventory and incremental component-state implementation for issue [#37](https://github.com/TrentBest/ConstructorBots/issues/37). `Inventory`, `Facility`, `Vehicle`, `TrackNetwork`, `ResourceSource`, `ResourceAcquisitionJob`, `LiftBridgeCrossing`, and `AtGradeIntersection` now have validated schema-version-1 component capture/restore contracts. These are detached component states, not a composed world snapshot; durable saves, process-restart restore, and browser resume do not exist.

## Why this inventory exists

The current Fabrication Yard and Garage execute a real but bounded browser-local Simulation. The host-side file adapter persists the route-ghost design ledger only. A durable world save must capture the authoritative state behind gameplay commands, including in-flight work and replay guards; serializing the visible scene or a handful of public collections would produce a misleading and unsafe save.

The Simulation is implemented as a set of partial-domain modules. Snapshot design must be coordinated with those owners rather than reflecting over private fields or serializing arbitrary live object graphs.

## State ownership map

| State family | Current owner(s) | Persistence obligations |
|---|---|---|
| Core topology and world entities | `Simulation.cs` | Track nodes/segments and bridge progress; facilities and inventories; vehicle identity, role, tools, node, energy, cargo, and lifecycle classification; event history and cargo-transfer receipts. |
| Ground track topology | `Simulation.cs` (`TrackNetwork`) | `TrackNetworkState` schema version 1 captures canonical node/segment identities, endpoints, layers, energy costs, bridge requirements/progress, and controlled junction registrations. Restore rejects null/blank/duplicate identities before sorting, requires canonical unique ordering, and rebuilds through normal endpoint/layer/crossing and junction validation. Lift-bridge reservations, vehicle positions, and other Simulation-owned operations remain separate state families. |
| Design intent | `Simulation.cs` (`DesignPlan`) | Preserve schema, revision, elements, and connections independently of whether they are currently buildable. Existing `DesignPlan.ToJson/FromJson` is a component codec, not a world snapshot. |
| Inventory contents | `Simulation.cs` (`Inventory`) | `InventoryState` schema version 1 captures bounded/unbounded capacity and positive resource lines in canonical enum order. Restore rejects unknown schemas/resources, duplicate or noncanonical lines, nonpositive quantities, and aggregate contents beyond capacity. Inventory identity is intentionally not assigned by this value component. |
| Facility identity and stock | `Simulation.cs` (`Facility`) | `FacilityState` schema version 1 captures facility ID, node ID, facility kind, and nested stock state. Restore rejects unknown schemas/kinds and blank identities, and restores stock through the validated inventory contract. Simulation registration and live TrackNetwork node resolution remain separate composition checks. |
| Vehicle-local state | `Simulation.cs` (`Vehicle`) | `VehicleState` schema version 1 captures vehicle ID, role, tool flags, node, battery capacity/current energy, cargo capacity/content, and commissioning flag. Restore rejects unknown schemas/roles/tool flags, invalid energy/capacity, and cargo-capacity mismatch. Simulation registration, live topology validation, architecture/part ownership, and active-job rebinding remain aggregate responsibilities. |
| Resource sources and acquisition | `ResourceAcquisition.cs`, `Simulation.cs` | `ResourceSourceState` schema version 1 captures/restores source identity, acquisition profile, capture rate, initial/remaining stock, and spatial remaining/extracted blocks with validation. `ResourceAcquisitionJobState` schema version 1 captures/restores partial or completed-but-blocked work-cycle position, total/maximum accepted quantity, multiplier, equipped tool, source ID, and source profile compatibility fields. Restore rejects same-ID sources with a different resource/method/tool/capture rate. Restore requires caller-resolved source and destination instances; destination inventory content and owning Facility/Vehicle binding remain explicit composition work. |
| Domain-specific routes | `DomainRouteNetworks.cs`, `VehicleDomainMovement.cs` | Air and water waypoint/route topology and any authoritative movement state; do not coerce these networks into ground track segments. |
| Mine-road logistics | `MineRoads.cs`, `ResourceDeliveryOrders.cs`, `ResourceDeliveryPlanning.cs`, `ConstructionDeliveryOrders.cs` | Lane identity/configuration, source and receiver bindings, vehicle profiles/assignments, active trips and stages, finite stock, upgrade/reconfiguration progress, and replay/idempotency receipts. |
| Controlled traffic | `AtGradeIntersections.cs`, `LiftBridgeOperations.cs` | `LiftBridgeCrossingState` schema version 1 preserves bridge/controller identity, mechanical state, reservation history, exact FIFO queue including cancelled tombstones, next sequence, occupant, and remaining traversal ticks. `AtGradeIntersectionState` schema version 1 preserves canonical approach sets, both directional FIFO queues including cancelled tombstones, fairness turn, next sequence, reservations, occupant, and remaining ticks. Component restore validates local invariants and rebuilds intersection vehicle reservation lookup; cross-controller vehicle exclusivity, vehicle/track binding, Simulation-level indexes, and controlled-junction registration remain aggregate responsibilities. |
| Construction and manufacturing | `Construction.cs`, `ConstructionTreasury.cs`, `ConstructionDeliveryOrders.cs` | Factories, units, unit-to-factory ownership, projects, assigned crews, work, material commitment, relocation, manufacture batches, issued/consumed commissioning receipts, and realized facilities. |
| Player-authored corridors | `CorridorDesign.cs`, `CorridorEndpointSlots.cs`, `RoadCorridorBuildPlan.cs`, `RoadSegmentInstruction.cs`, `RoadSegmentInstructionExecution.cs`, `CorridorRouteGhost*.cs` | Keep design revisions and instruction acknowledgement distinct from operational track/lane traversal. Route-ghost ledger persistence is a separate document concern. |
| Vehicle assembly and commissioning | `VehicleAssembly.cs`, `VehicleCommissioning.cs`, `VehicleTestDriveTraversal.cs`, `VehicleArchitecture.cs`, `VehicleArchitectureCommissioning.cs`, `PlayerBuiltVehicleRegistration.cs` | Preserve exact-build bindings, commissioning-required/commissioned classification, receipt identity, and issued/consumed replay guards. Never restore a vehicle as operational by trusting a caller-supplied receipt summary. |
| Primary lander progression | `PrimaryLanderProgression.cs`, `PrimaryLanderCommandAuthority.cs` | Lander identity, installed modules/bays, project installations, capability revisions, assigned construction bots, command authority/ownership, and refinery/acquisition operation receipts. |
| Map catalog and access | `WorldMaps.cs` | Multiple independent Simulation instances, active-map selection, availability, progression references, and externally verified purchase-entitlement evidence. In-memory map switching is not process-restart persistence. |
| External domains | Economy dependency; Physics integration contract | Financial ledger state must come from an Economy-owned snapshot/restore contract. Physics-owned world/compatibility state must be versioned and validated by Physics. ConstructorBots must not fabricate either domain's authority. |

This map is a starting inventory from the current source tree, not proof that every nested field or transient state has already been enumerated. Each subsystem owner must add its full state and invariants before that subsystem is marked snapshot-capable.

## Required snapshot architecture

1. **Simulation-owned immutable document.** Define explicit DTOs and a schema version. Include stable world identity, compatibility metadata, and deterministic ordering. Do not serialize service objects, delegates, renderer state, or object references.
2. **Capture completeness gate.** Capture must either represent every authoritative state family in the declared snapshot profile or return a structured unsupported-state result. It must never silently omit an active job, reservation, construction project, receipt guard, or map entitlement.
3. **Validate before construction.** Check duplicate identities, enum/schema validity, reference closure, inventory and capacity constraints, route continuity, job/vehicle ownership, construction crew exclusivity, receipt provenance, and cross-domain versions before creating a live world.
4. **Restore into a new instance.** Reconstruct dependencies in a deterministic order and publish the new Simulation only after all validation succeeds. A failed restore must not partially mutate an existing live world.
5. **Prove continuation.** Compare an uninterrupted command sequence with capture → restore → identical command sequence using a canonical authoritative-state digest and event/replay assertions.
6. **Add adapters after semantics stabilize.** File, browser, and future remote stores consume the same immutable document. Atomic replacement, integrity, optimistic concurrency, backup recovery, and failure injection belong in adapters, not in Simulation.
7. **Cross-domain contracts remain explicit.** Economy and Physics contribute versioned domain snapshots/evidence through their own APIs. No private-field serialization or duplicated authority.

## Minimum acceptance matrix

| Test | Required proof |
|---|---|
| Canonical capture | Same authoritative world produces byte-stable canonical snapshot content. |
| Round trip | Every state family declared supported is equivalent after restore. |
| Deterministic continuation | Same commands after restore produce the same final digest and domain events as uninterrupted execution. |
| In-flight work | Acquisition, mine trips, construction, manufacture, traffic reservations, and commissioning sessions either resume exactly or are explicitly rejected as unsupported by that snapshot profile. |
| Replay safety | Issued/consumed receipts and operation IDs remain replay-safe across restart. |
| Invalid document | Bad schema, duplicate IDs, dangling references, impossible quantities, forged ownership, or invalid receipt bindings fail before a world is published. |
| Storage interruption | Failed write/replace leaves the last valid snapshot loadable. |
| Browser resume | Reload restores the same world identity and gameplay state, then accepts a continuation command; a static page reload is not sufficient. |

## Current capability statement

- Implemented: in-process Simulation domain model; separate design-plan JSON codec; route-ghost ledger codec and host-file ledger adapter; independent in-memory map simulations; validated, explicitly versioned `ResourceSourceState` and `ResourceAcquisitionJobState` component capture/restore for finite source ledgers and in-flight job progress; `LiftBridgeCrossingState` and `AtGradeIntersectionState` component capture/restore for controller-local traffic queues, reservations, fairness, and occupant progress.
- Not implemented: authoritative Simulation-world snapshot/restore and composition; Vehicle Simulation registration and topology/architecture/job rebinding; cross-component continuation; durable world store; process-restart map persistence; browser save/reload/resume; deterministic continuation across a restored world.
- Not implied: Economy ledger restoration, Physics-world restoration, public Pages deployment, or validated 100,000+ bot performance.

See [issue #37](https://github.com/TrentBest/ConstructorBots/issues/37) for implementation tracking and the [Implementation/Documentation Matrix](IMPLEMENTATION_DOCUMENTATION_MATRIX.md) for the visitor-facing capability boundary.
