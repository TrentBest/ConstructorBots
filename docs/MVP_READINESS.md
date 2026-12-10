# ConstructorBots MVP readiness

**Assessment:** The headless simulation has a CI-verified, bounded delivery-order executor that traverses fully staged controlled junctions and supplies approved construction projects through their exact material manifests. The verified vertical slice completes mine-road paving and a subsequent ore delivery. Pages now provides a keyboard-operable seven-checkpoint replay sourced from the C# assertion run, but it only navigates captured snapshots; it does not issue simulation commands or mutate a world. ConstructorBots is still not a player-facing MVP: the visitor cannot operate a consequential player-controlled scenario.

This document defines a deliberately narrow first MVP. It is not a promise that the larger RTS vision—persistent worlds, large autonomous fleets, factions, ancient wonders, naval logistics, or fully authored 3D environments—is complete.

## Execution contract

The order-level transaction is implemented and documented in [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md). Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`, verifying separate orders for a multi-resource project manifest, incomplete-manifest work gating, independent same-site project reservations, generic-order bypass rejection, finite receiver-capacity reservations, crane reuse, and the completed mine-road paving payoff. Pages uploaded artifact `16263242688`. This remains a single-simulation, in-memory executor—not a durable or concurrent dispatcher. The MVP remains blocked on player control and the remaining visual-evidence pass.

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
| Player experience | Pages provides source-derived exhibits plus a keyboard-operable seven-checkpoint replay serialized from the C# construction-delivery assertions | Interactive evidence navigation only; no player commands, live world mutation, session persistence, or consequential choices |
| Verification | Deterministic .NET assertions and Pages build/projection workflows | Existing foundation; every final MVP path must be verified at one exact commit |

## Critical path to MVP

1. **Lock the canonical starter scenario.** One finite mine, one assigned hauler, one service route, one receiver, one upgrade target, and a bounded resource/material budget. Reuse the existing mine-road system; do not create a second logistics authority.
2. **Harden controlled-junction order recovery.** The executor now composes request, waiting, grant, occupancy, traversal ticks, and clearance into explicit order operations using the existing reservation/tick authority. Add targeted interruption/recovery and replay tests around pending reservations; do not introduce a second traffic authority.
3. **Expose the verified construction payoff as player control.** The simulation now delivers the exact approved project material, completes the crane-gated paving work, and proves a subsequent ore delivery. The Pages replay exposes seven C#-captured checkpoints; the next increment must replace checkpoint-only navigation with commands against the real simulation authorities.
4. **Expose the loop as an experience.** Provide a guided, controllable scenario with consequential player choices, state inspection, progress, failure/recovery feedback, and reset/replay. The current Pages replay is source-grounded and interactive as a viewer, but it is not a player-operated simulation.
5. **Finish the visual evidence pass.** Pair every major data exhibit with relevant, clearly classified imagery. Show the mine-to-receiver-to-upgrade sequence, including the measurable before/after result. Source-derived visuals must use the same deterministic fixture and revision; conceptual art must be labeled. Follow [Visual Evidence Standard](VISUAL_EVIDENCE_STANDARD.md).
6. **Lock evidence to the candidate.** Simulation tests, Pages projection/static validation, documentation, and StoryBuilder narrative must describe the same exact candidate. Publish/deploy only under explicit repository authorization.

## MVP exit criteria

- [ ] A new session can start the canonical scenario from a known deterministic state.
- [ ] The player can make at least one consequential logistics choice (vehicle/loadout, route, receiver, or upgrade).
- [ ] A complete mine-to-receiver delivery runs through the real simulation authorities.
- [x] Planned quantity is bound to one accepted order and enforced at the finite-source capture boundary; cargo and receiver capacity are checked by existing inventory authorities. The non-junction circuit is CI-verified.
- [x] A fully staged controlled-junction passage is composed into the order executor using the existing reservation and tick protocol; routes beginning or ending inside a junction remain infeasible. Pending-reservation interruption/recovery still needs dedicated tests.
- [x] Replaying a recorded operation ID in the same live Simulation instance cannot duplicate the tested stock debit, movement charge, or receiver credit. Durable recovery, concurrent callers, and crash/restart replay remain unimplemented.
- [x] A project-bound delivery supplies an approved material manifest; ConstructionSystem completes a crane-gated paving project; the lane becomes operational after an eligible hauler is assigned and performs a subsequent ore delivery.
- [ ] The experience exposes current state and honest boundaries; no planned feature is presented as implemented.
- [ ] Every major data exhibit has a relevant visual companion; the canonical mine-to-receiver-to-upgrade story is visually represented at each stage, with source-derived visuals tied to the same fixture/revision and conceptual art explicitly labeled.
- [ ] Deterministic regression tests cover success, capacity/stock/energy blockers, interruption, retry, and completion.
- [ ] Simulation and Pages checks pass at the exact candidate SHA; documentation and StoryBuilder narrative match that SHA.

## What this means in practice

The project is **closer to a simulation-systems MVP than to a playable game MVP**. The graph-based delivery executor now handles complete controlled-junction passages and supplies approved construction projects; a verified vertical slice completes crane-gated mine-road paving and a subsequent ore delivery. The next gap is to expose those decisions through an interactive, visually grounded experience.

The larger RTS direction remains the north star. It should not be allowed to delay a small, honest first release—or be smuggled into the MVP by presenting roadmap concepts as working features.


## Verified replay increment — 2026-12-10

The deterministic construction-delivery test now emits seven ordered checkpoint snapshots from the real C# scenario. Pages renders them as a keyboard-operable replay with accessible stage announcements, progress, inventory/source-stock/work/lane/mine readouts, and a restart-to-first-checkpoint control. The evidence remains immutable: controls select a captured snapshot and never issue a simulation command. Simulation [#315](https://github.com/TrentBest/ConstructorBots/actions/runs/48440453828) passed at C# source 58eef8e4cf3ad2af7317d383940bda60d24a4d12; Pages [#535](https://github.com/TrentBest/ConstructorBots/actions/runs/48440466382) passed at site revision 5c2b1f44b321008a3f3e61f1f1cd552504f6d3da and uploaded artifact 16351072582. This closes a presentation/inspectability increment, not the player-agency exit criterion.