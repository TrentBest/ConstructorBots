# ConstructorBots MVP readiness

**Assessment:** the headless simulation now has a CI-verified, bounded delivery-order executor that can traverse fully staged controlled junctions, but ConstructorBots is not yet a player-facing MVP. The remaining gap is integration: delivery is not yet connected to an approved construction payoff, and the visitor cannot operate a consequential player-controlled scenario.

This document defines a deliberately narrow first MVP. It is not a promise that the larger RTS vision—persistent worlds, large autonomous fleets, factions, ancient wonders, naval logistics, or fully authored 3D environments—is complete.

## Execution contract

The order-level transaction is implemented and documented in [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md). Simulation [#298](https://github.com/TrentBest/ConstructorBots/actions/runs/48253052201) and Pages [#513](https://github.com/TrentBest/ConstructorBots/actions/runs/48253053088) passed at exact source `df6578eeb262669c759ca0a692f7382ea326b59a`; the harness verifies per-operation replay stability during junction traversal. Pages #513 uploaded artifact `16259981002`. Pages [#514](https://github.com/TrentBest/ConstructorBots/actions/runs/48253228437) validated the source-derived junction visual at exact site source `f08858be33a0a60799a8d51adf62c9caaa7aef9f` and uploaded artifact `16259568344`. This remains a single-simulation, in-memory executor—not a durable or concurrent dispatcher. The MVP remains blocked on construction payoff and player control.

## MVP target

A player can start a deterministic starter site, operate one finite-resource mine, deliver material through a constrained dirt-road service lane to a named receiver, use delivered material to complete one meaningful infrastructure upgrade, and inspect the resulting change. The experience must explain what is implemented and what remains simulated or planned.

The first release does not need generated worlds, multiplayer, large-scale bot counts, autonomous economies, faction warfare, durable multi-map persistence, or the full industrial progression.

## Readiness by capability

| Capability | Current evidence | MVP status |
|---|---|---|
| Finite resource acquisition | Registered finite `ResourceSource` profiles; gather/harvest/mine tool matching; tick-stepped capture; hard per-job quantity ceiling | `Simulation.AcquireResource` now accepts the order's lifetime quantity ceiling; the order executor accumulates exact captured quantity and stops at the partial final cycle |
| Starter mine logistics | Finite `ResourceMine`, assigned mine-road service lane, constrained vehicle/load envelope, receiver throughput, discrete round-trip progress, typed cargo handoffs | Strong existing vertical slice; needs to be the single player-facing happy path |
| Cargo and inventory | Typed inventories, capacity checks, atomic multi-resource transfers, deterministic physical handoff receipts | First order executor uses `UnloadCargo` for exactly one accepted manifest; receipt and receiver credit are covered by Simulation #298 |
| Route planning and delivery execution | Deterministic lowest-energy three-leg plan; `CreateResourceDeliveryOrder`, `AdvanceResourceDeliveryOrder`, and `GetResourceDeliveryOrder` | Simulation #298 passed bounded outbound/acquisition/delivery/return, replay, argument-conflict, cargo-conservation, typed receipt, fully staged controlled-junction traversal on outbound and return legs, and per-operation replay stability during each junction step |
| Traffic | Explicit at-grade junction reservations and tick-stepped passage/clearance | Bounded single-junction protocol now composed into delivery-order execution; no general network-wide traffic scheduler |
| Construction | Authored design intent, approval-gated projects, manufactured units, crew reservations, material delivery, work progression, selected facility realization, and project-backed road upgrades | Several useful lifecycle slices; not yet one guided player loop |
| Finance | Economy-backed fictional currency, treasury, project budgets, and idempotent financial operation receipts | Implemented integration; financial settlement remains distinct from physical delivery |
| World/session | In-memory multi-map catalog and deterministic scenario fixtures | No durable save/load or process-restart recovery |
| Player experience | Pages provides source-derived mine-road and bounded delivery-order exhibits | Source-derived proof is expanding; still an orientation/showcase, not a playable world or interactive game loop |
| Verification | Deterministic .NET assertions and Pages build/projection workflows | Existing foundation; every final MVP path must be verified at one exact commit |

## Critical path to MVP

1. **Lock the canonical starter scenario.** One finite mine, one assigned hauler, one service route, one receiver, one upgrade target, and a bounded resource/material budget. Reuse the existing mine-road system; do not create a second logistics authority.
2. **Harden controlled-junction order recovery.** The executor now composes request, waiting, grant, occupancy, traversal ticks, and clearance into explicit order operations using the existing reservation/tick authority. Add targeted interruption/recovery and replay tests around pending reservations; do not introduce a second traffic authority.
3. **Complete one construction payoff.** Delivered material must satisfy a real approved project manifest and advance the existing ConstructionSystem lifecycle. The player should see a measurable operational change, such as a lane becoming eligible for service capacity, not a decorative completion message.
4. **Expose the loop as an experience.** Provide a guided, controllable scenario with consequential player choices, state inspection, progress, failure/recovery feedback, and reset/replay. The current Pages experience is a source-grounded showcase, not this interaction.
5. **Finish the visual evidence pass.** Pair every major data exhibit with relevant, clearly classified imagery. Show the mine-to-receiver-to-upgrade sequence, including the measurable before/after result. Source-derived visuals must use the same deterministic fixture and revision; conceptual art must be labeled. Follow [Visual Evidence Standard](VISUAL_EVIDENCE_STANDARD.md).
6. **Lock evidence to the candidate.** Simulation tests, Pages projection/static validation, documentation, and StoryBuilder narrative must describe the same exact candidate. Publish/deploy only under explicit repository authorization.

## MVP exit criteria

- [ ] A new session can start the canonical scenario from a known deterministic state.
- [ ] The player can make at least one consequential logistics choice (vehicle/loadout, route, receiver, or upgrade).
- [ ] A complete mine-to-receiver delivery runs through the real simulation authorities.
- [x] Planned quantity is bound to one accepted order and enforced at the finite-source capture boundary; cargo and receiver capacity are checked by existing inventory authorities. The non-junction circuit is CI-verified.
- [x] A fully staged controlled-junction passage is composed into the order executor using the existing reservation and tick protocol; routes beginning or ending inside a junction remain infeasible. Pending-reservation interruption/recovery still needs dedicated tests.
- [x] Replaying a recorded operation ID in the same live Simulation instance cannot duplicate the tested stock debit, movement charge, or receiver credit. Durable recovery, concurrent callers, and crash/restart replay remain unimplemented.
- [ ] Delivered material completes one approved construction/upgrade project and changes operational state.
- [ ] The experience exposes current state and honest boundaries; no planned feature is presented as implemented.
- [ ] Every major data exhibit has a relevant visual companion; the canonical mine-to-receiver-to-upgrade story is visually represented at each stage, with source-derived visuals tied to the same fixture/revision and conceptual art explicitly labeled.
- [ ] Deterministic regression tests cover success, capacity/stock/energy blockers, interruption, retry, and completion.
- [ ] Simulation and Pages checks pass at the exact candidate SHA; documentation and StoryBuilder narrative match that SHA.

## What this means in practice

The project is **closer to a simulation-systems MVP than to a playable game MVP**. The graph-based delivery executor now handles complete controlled-junction passages, but it is not yet the mine-road-to-construction player loop. The shortest route is to connect the receiver manifest to an approved construction project, then expose those decisions through an interactive, visually grounded experience.

The larger RTS direction remains the north star. It should not be allowed to delay a small, honest first release—or be smuggled into the MVP by presenting roadmap concepts as working features.
