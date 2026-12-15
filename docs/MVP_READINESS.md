## Latest playable-demo increment — modular garage candidate

A player-operated ground-only modular garage has been added at the Blazor route `/garage`. The visitor selects a typed mobility package and powertrain, sees the `VehicleAssembly` resultant, and advances an exact two-checkpoint ground proving traversal. An underpowered configuration is rejected before vehicle registration. A valid player-built vehicle is registered as commissioning-required, earns a traversal-originated receipt, consumes it once, and then demonstrates ordinary operational movement by returning to the yard.

Implementation: [Player Garage Vertical Slice](PLAYER_GARAGE_VERTICAL_SLICE.md), `src/ConstructorBots.Experience/PlayerGarageSession.cs`, `src/ConstructorBots.Browser/Pages/Garage.razor`, and `Simulation.RegisterPlayerBuiltVehicle`.

**Verification status:** code and deterministic/browser acceptance coverage are committed on `development`; exact-head Simulation and Pages workflows are pending. Do not call this slice verified until both pass. The garage is ground-only and volatile; Air/Water remain headless capabilities, and no Physics certification is implied.

---

# ConstructorBots MVP readiness

**Assessment:** The player-operated Fabrication Yard now runs the authoritative C# Simulation in a .NET 10 Blazor WebAssembly host, with a second project-backed mine lane, shared dual-lane delivery ticks, and a separate live lift-bridge control fixture. The expanded multi-lane and bridge experience was validated by Simulation #381 at C# source `93b77102067a6339b2904d2aead329e2f27b338c` and Pages #644 at exact candidate `94dd669ec41219ee3153a01f3c1a23cbf834b30d` (artifact `16360130140`; deployment skipped). Visitors can dispatch BridgeKit and RawOre orders independently, advance each order, observe the incomplete-manifest hold, advance crane-gated construction, commission the paved mine lane, and deliver ore to the warehouse. This is a bounded authored scenario with volatile browser-local state—not yet a general player-authored RTS world or persistent game session.

This document defines a deliberately narrow first MVP. It is not a promise that the larger RTS vision—persistent worlds, large autonomous fleets, factions, ancient wonders, naval logistics, or fully authored 3D environments—is complete.

## Execution contract

The order-level transaction is implemented and documented in [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md). Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`, verifying separate orders for a multi-resource project manifest, incomplete-manifest work gating, independent same-site project reservations, generic-order bypass rejection, finite receiver-capacity reservations, crane reuse, and the completed mine-road paving payoff. Pages uploaded artifact `16263242688`. This remains a single-simulation, in-memory executor—not a durable or concurrent dispatcher. The first command-driven loop is now implemented; the MVP remains gated on broader visual pairing, more meaningful player-authored decisions, and the recovery/persistence contracts below.

## MVP target

A player can start a deterministic starter site, operate one finite-resource mine, deliver material through a constrained dirt-road service lane to a named receiver, use delivered material to complete one meaningful infrastructure upgrade, and inspect the resulting change. The experience must explain what is implemented and what remains simulated or planned.

The first release does not need generated worlds, multiplayer, large-scale bot counts, autonomous economies, faction warfare, durable multi-map persistence, or the full industrial progression.

## Readiness by capability

| Capability | Current evidence | MVP status |
|---|---|---|
| Finite resource acquisition | Registered finite `ResourceSource` profiles; gather/harvest/mine tool matching; tick-stepped capture; hard per-job quantity ceiling | `Simulation.AcquireResource` now accepts the order's lifetime quantity ceiling; the order executor accumulates exact captured quantity and stops at the partial final cycle |
| Starter mine logistics | Finite `ResourceMine`, assigned mine-road service lane, constrained vehicle/load envelope, receiver throughput, discrete round-trip progress, typed cargo handoffs | Strong existing vertical slice; needs to be the single player-facing happy path |
| Cargo and inventory | Typed inventories, capacity checks, atomic multi-resource transfers, deterministic physical handoff receipts | First order executor uses `UnloadCargo` for exactly one accepted manifest; receipt and receiver credit are covered by Simulation #298 |
| Route planning and delivery execution | Deterministic lowest-energy three-leg plan; generic and project-bound order creation, `AdvanceResourceDeliveryOrder`, and `GetResourceDeliveryOrder` | Simulation #314 verifies bounded outbound/acquisition/delivery/return, staged junction passage and per-operation replay, multi-resource project fulfillment through separate orders, incomplete-manifest gating, same-project overbooking rejection, independent same-site project reservations, generic-order bypass rejection, aggregate finite receiver-capacity reservation, exact typed receipts, finite crane reuse, and the completed mine-road construction payoff |
| Traffic | Explicit at-grade junction reservations and tick-stepped passage/clearance | Bounded single-junction protocol now composed into delivery-order execution; no general network-wide traffic scheduler |
| Construction | Authored design intent, approval-gated projects, manufactured units, crew reservations, material delivery, work progression, selected facility realization, and project-backed road upgrades | Project-bound delivery now supplies the approved material manifest; the existing project/crew lifecycle completes a lane upgrade, with a subsequent operational ore delivery verified. Still not one guided player loop |
| Finance | Economy-backed fictional currency, treasury, project budgets, and idempotent financial operation receipts | Implemented integration; financial settlement remains distinct from physical delivery |
| World/session | In-memory multi-map catalog and deterministic scenario fixtures | No durable save/load or process-restart recovery |
| Player experience | Standalone .NET 10 Blazor WebAssembly host runs ConstructorBots.Experience over the real Simulation; order dispatch/advancement, construction attempts, lane commissioning, mine delivery, live snapshot and event trace | First player-operated vertical slice is implemented and CI-packaged; fixed topology/quantities, one project, in-memory tab-local state, no corridor editor, persistence, cancellation, multiplayer, or fleet scheduler |
| Verification | Deterministic .NET assertions and Pages build/projection workflows | Existing foundation; every final MVP path must be verified at one exact commit |

## Critical path to MVP

1. **Lock the canonical starter scenario.** One finite mine, one assigned hauler, one service route, one receiver, one upgrade target, and a bounded resource/material budget. Reuse the existing mine-road system; do not create a second logistics authority.
2. **Extend controlled-junction recovery beyond the verified pending-request case.** The order executor now composes request, grant/occupancy, traversal ticks, and clearance using the existing reservation/tick authority. A Requested reservation can be cancelled, observed, and replaced without losing cargo or debiting stock twice; once granted/occupied, cancellation is rejected and traversal must clear. Next cover route changes, stale-world/restart recovery, and whole-order cancellation/compensation without introducing a second traffic authority.
3. **Connect player-authored corridor intent to world-aware construction.** The browser now includes a bounded two-span CorridorAlignment design bench with revisioned waypoints and declared road technology/lane count. This is design-only and does not alter the live track graph. Next, connect authored alignments to Physics-owned terrain/crossing evidence and a separately approved build path; then expose vehicle/loadout and resource-quantity choices and multiple projects without duplicating simulation rules.
4. **Harden the live session lifecycle.** Add order cancellation/recovery, explicit reset semantics, durable save/load, and safe concurrent command handling before extending the scenario to multiple active projects or fleets.
5. **Finish the visual evidence pass.** Pair every major data exhibit with relevant, clearly classified imagery. Show the mine-to-receiver-to-upgrade sequence and the live browser state, including the measurable before/after result. Source-derived visuals must use the same deterministic fixture and revision; conceptual art must be labeled. Follow [Visual Evidence Standard](VISUAL_EVIDENCE_STANDARD.md).
6. **Lock evidence to the candidate.** Simulation tests, Pages projection/static validation, documentation, and StoryBuilder narrative must describe the same exact candidate. Publish/deploy only under explicit repository authorization.

## MVP exit criteria

- [x] A new browser-local session can start the canonical scenario from a known deterministic state.
- [x] The player can choose the order and timing of two finite material deliveries, attempt work before/after manifest completion, and decide when to commission the completed lane.
- [x] A complete mine-to-receiver delivery runs through the real simulation authorities.
- [x] Planned quantity is bound to one accepted order and enforced at the finite-source capture boundary; cargo and receiver capacity are checked by existing inventory authorities. The non-junction circuit is CI-verified.
- [x] A fully staged controlled-junction passage is composed into the order executor using the existing reservation and tick protocol; routes beginning or ending inside a junction remain infeasible. A Requested reservation cancellation is observed by the order, pending IDs are cleared, a fresh reservation is requested, and the order completes; cancellation is rejected after the reservation occupies the conflict zone.
- [x] Replaying a recorded operation ID in the same live Simulation instance cannot duplicate the tested stock debit, movement charge, or receiver credit. Durable recovery, concurrent callers, and crash/restart replay remain unimplemented.
- [x] A project-bound delivery supplies an approved material manifest; ConstructionSystem completes a crane-gated paving project; the lane becomes operational after an eligible hauler is assigned and performs a subsequent ore delivery.
- [x] The browser experience exposes live session state and explicitly labels its fixed topology, local volatile session, and unimplemented persistence/fleet features.
- [x] A headless Chromium acceptance test exercises the full dispatch → manifest hold → construction → paving → commissioning → delivery loop against the packaged WebAssembly app.
- [x] The visitor can draft and revise a bounded two-span road CorridorAlignment with declared technology and lane count; invalid adjacent waypoints and invalid lane counts fail closed, and a rejected edit preserves the last valid revision. This is design intent only, not physical feasibility or construction.
- [ ] Every major data exhibit has a relevant visual companion; the canonical mine-to-receiver-to-upgrade story is visually represented at each stage, with source-derived visuals tied to the same fixture/revision and conceptual art explicitly labeled.
- [x] Deterministic regression tests cover success, capacity/stock/energy blockers, requested-reservation interruption, retry, and completion. Route-change interruption, whole-order cancellation/compensation, and crash/restart recovery remain open.
- [x] Simulation and Pages checks pass for the exact code/site candidate; documentation and StoryBuilder handoff now cite those exact revisions. Public deployment remains separately unauthorized.

## What this means in practice

The project now has a **first playable, bounded simulation experience**, not a complete game MVP. A browser-local C# session lets the visitor dispatch two material orders, attempt and advance construction, commission the lane, and deliver ore. The next gaps are Physics-backed corridor feasibility and construction/network transition, arbitrary project/blueprint/location authoring (the second-lane expansion is a fixed authored blueprint), durable session/order recovery, whole-order cancellation/compensation, route-change interruption, and complete industrial visual pairing. The controlled-junction requested-reservation recovery slice is verified, but it is not general crash recovery.

The larger RTS direction remains the north star. It should not be allowed to delay a small, honest first release—or be smuggled into the MVP by presenting roadmap concepts as working features.


## Verified replay increment — 2026-12-10

The deterministic construction-delivery test now emits seven ordered checkpoint snapshots from the real C# scenario. Pages renders them as a keyboard-operable replay with accessible stage announcements, progress, inventory/source-stock/work/lane/mine readouts, and a restart-to-first-checkpoint control. The evidence remains immutable: controls select a captured snapshot and never issue a simulation command. Simulation [#315](https://github.com/TrentBest/ConstructorBots/actions/runs/48440453828) passed at C# source 58eef8e4cf3ad2af7317d383940bda60d24a4d12; Pages [#535](https://github.com/TrentBest/ConstructorBots/actions/runs/48440466382) passed at site revision 5c2b1f44b321008a3f3e61f1f1cd552504f6d3da and uploaded artifact 16351072582. This closes a presentation/inspectability increment, not the player-agency exit criterion.

## Player-operated browser slice — 2026-12-10

ConstructorBots.Experience provides the guided FabricationYardSession adapter; ConstructorBots.Browser hosts it as a standalone .NET 10 Blazor WebAssembly app. The visitor's commands mutate the real Simulation and existing ConstructionSystem/MineRoadSystem authorities. The end-to-end session assertions cover fresh deterministic state, separate project-bound dispatch, operation-ID replay, bounded delivery, an attempted work hold with incomplete materials, manifest commitment, work progression, paving only at completion, explicit hauler assignment, and a real mine-to-warehouse ore transfer.

Simulation [#335](https://github.com/TrentBest/ConstructorBots/actions/runs/48443972274) passed at exact code source 8a1d5ceb935917cdf3eb0af133ca13be0e32dfd3 with 0 warnings/errors. Pages [#570](https://github.com/TrentBest/ConstructorBots/actions/runs/48444483644) passed at site revision 6903481e0a778911e963da8548c74a00a61b3ee9 and uploaded artifact 16354225649, including the WebAssembly runtime and all three project assemblies. The deployment gate was skipped. The Pages workflow also ran a headless Chromium acceptance test against the packaged static site. It exercised both order lifecycles, the incomplete-manifest hold, crane-gated paving, service-hauler commissioning, and mine delivery; it reported no browser/runtime/network errors and captured the full-page smoke-preview.png in artifact 16354225649. This closes the first player-control criterion for the authored yard, not the broader authored-world, visual-pairing, durability, cancellation, or fleet-coordination criteria.


## Verified corridor design bench — 2026-12-10

Simulation [#348](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179122) passed at exact code source `8058b4154e5a76d20e0c6b187c94e8e377fdd728` (0 warnings/errors). Pages [#587](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179713) passed at the same source, published the Blazor WebAssembly app, exercised corridor author/revise plus the full live dispatch → manifest hold → construction → paving → commissioning → ore-delivery loop in Chromium, checked mobile overflow and reset, and uploaded artifact `16356710607` (14.6 MB). The publication/deployment gates were skipped.

The browser acceptance test also asserts that a design revision leaves the live TrackNetwork at three nodes and two segments. This is a verified authoring increment, not terrain-aware corridor construction. Physics sampling, grade/clearance/obstacle evaluation, actual network mutation through approved construction, and durable world state remain open.


## Verified corridor preview and order recovery — 2026-12-10

Simulation [#357](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853097) passed the .NET 10 build and deterministic assertions at exact source `d7536671d7696b03788cd2c195d429c9fad36222` (0 warnings/errors). Pages [#599](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853342) passed at the same source, including the Blazor WebAssembly publish and Chromium acceptance, and uploaded artifact `16356856614` (14.6 MB). Chromium verified corridor author/revise, the normalized SVG plan-view updating for changed relative geometry, unchanged live TrackNetwork, the complete dispatch → manifest hold → construction → paving → commissioning → delivery loop, mobile layout, and volatile reset. Deployment gates were skipped.

The corridor preview is a normalized top-down view of the authored local-grid alignment; it is not a surveyed map and retains Z in the coordinate readout. Simulation/session assertions verify that Blocked orders remain retryable through the existing resume phase and that hauler assignment remains unavailable while the lane is upgrading. The browser UI displays the blocker reason and changes the action label to RETRY ORDER. This closes a visitor-control/recoverability gap, not durable cancellation or restart recovery.


## Controlled-junction interruption and safe re-entry — 2026-12-10

Simulation [#360](https://github.com/TrentBest/ConstructorBots/actions/runs/48453324969) passed at exact C# source `d10319358fb9a496c94163461938bca82e5c2620` with 0 warnings/errors. Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed the deterministic projection, Blazor WebAssembly publish, and Chromium acceptance at exact Pages source `138420d396f5a8f676fa6720d294ec9336f29dbb`, uploading artifact `16357512683` (14.7 MB). Chromium verified the full player-operated yard, corridor author/revise and normalized SVG preview, responsive layout/reset, and the source-derived four-stage junction interruption/recovery timeline. The deployment gate was skipped.

The deterministic fixture cancels the first reservation while it is still Requested, then verifies the order observes the cancellation and clears its pending reservation identity without moving the vehicle, spending energy, losing acquired cargo, or refunding the source debit. It requests a new reservation. An independent traffic tick immediately grants and occupies the conflict zone, moves the vehicle to the junction center, and charges the incoming segment. Cancellation is then rejected; the order must finish the traversal and return. The final fixture has one Cancelled reservation and two Cleared passages. Pages renders the same C# projection as a four-stage recovery timeline with preserved-state metrics. This is not whole-order cancellation, route replanning after topology mutation, or durable restart recovery.


## Player-operated second-lane expansion — 2026-12-10

Simulation [#378](https://github.com/TrentBest/ConstructorBots/actions/runs/48455419946) and Pages [#634](https://github.com/TrentBest/ConstructorBots/actions/runs/48455420362) both passed at exact source `0eb92d5d5ec08bec6158c51f4ead0b32fb316f85`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16358771819` (19.9 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick; it also retained corridor author/revise, mobile layout, reset, and junction recovery checks. The deployment gate was skipped.

The visitor may authorize a second construction project only after lane one is paved and staffed. The second project has its own one-BridgeKit/one-RawOre manifest and remains in `WaitingForMaterials` when only one resource has arrived. It reuses the existing crane after project one reaches `WorkComplete`. Lane two remains dirt during its first work unit and becomes pavement only at its own `WorkComplete`. A second eligible service hauler is required before the derived mine level rises from 1 to 2. The visitor can then start both lanes and advance them through `MineRoadSystem.AdvanceAllLanes`; the shared tick completes two deliveries and adds two ore units to the warehouse.

This is a fixed, authored second-lane expansion and a pair of logical mine-road service routes. It is not arbitrary project authoring, surveyed/Physics-derived road geometry, multi-hop distribution, or a collision/junction scheduler. The next milestone is generalized player project/route authoring with Physics-backed feasibility and durable recovery.


## Player-operated lift-bridge control — 2026-12-10

Simulation [#381](https://github.com/TrentBest/ConstructorBots/actions/runs/48456498800) passed at C# source `93b77102067a6339b2904d2aead329e2f27b338c`; Pages [#644](https://github.com/TrentBest/ConstructorBots/actions/runs/48456593324) passed at exact candidate `94dd669ec41219ee3153a01f3c1a23cbf834b30d`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions plus the browser-facing lift-bridge session lifecycle. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16360130140` (20.4 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick. It also queued a three-hauler convoy, drained the bridge for vessel passage, verified the raised state blocks traffic ticks, completed the vessel passage, lowered the bridge, and released the remaining convoy in FIFO order. Corridor author/revise, mobile layout, volatile reset, and the source-derived junction recovery exhibit remained covered. The deployment gate was skipped.

The browser-local `LiftBridgeExperienceSession` owns a separate `Simulation` fixture and delegates all bridge transitions to the existing `LiftBridgeCrossing` state machine. The visitor queues three haulers, advances logical traffic ticks, requests vessel passage, lets the occupied span drain, observes the raised bridge, completes vessel passage, advances the lowering transition, and releases the waiting convoy in FIFO order. The UI disables traffic ticks while the bridge is raised. Reservation, energy, cargo, and endpoint outcomes are asserted by `LiftBridgeExperienceAssertions`.

This is a synthetic gameplay span over a completed bridge-gated track segment. It does not model a connected river, water physics, vessel navigation/geometry, structural capacity, measured clearance, or a Physics waterway adapter. It is volatile browser-local state, not a persistent session or general traffic scheduler.


## Source-derived mine level two expansion exhibit — 2026-12-10

Simulation [#381](https://github.com/TrentBest/ConstructorBots/actions/runs/48456498800) passed at C# source `93b77102067a6339b2904d2aead329e2f27b338c`; Pages [#644](https://github.com/TrentBest/ConstructorBots/actions/runs/48456593324) passed at exact candidate `94dd669ec41219ee3153a01f3c1a23cbf834b30d`. The Pages workflow ran the deterministic harness, published the .NET 10 Blazor WebAssembly app, and passed Chromium acceptance. Artifact `16360130140` (20.4 MB) uploaded; deployment was skipped.

The static Pages report now includes a dedicated `mine-expansion-scene` generated from the C# `FabricationYardSessionAssertions.Projection`. It verifies two distinct paved and staffed logical lanes, the second project's complete BridgeKit/RawOre manifest and WorkComplete state, derived mine level 2 with stock 7, warehouse RawOre 3, and exactly two deliveries through the shared lane tick. The exhibit is explicitly classified as a C#-derived deterministic process schematic—not surveyed road geometry, a spatial map, live telemetry, or Physics feasibility evidence. Its five-stage timeline records project approval, separate material orders, lane-two paving, staffing/mine-level derivation, and shared-tick delivery.
