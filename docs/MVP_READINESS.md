# ConstructorBots MVP readiness

**Assessment:** the headless simulation now has a CI-verified, bounded delivery-order executor, but ConstructorBots is not yet a player-facing MVP. The remaining gap is integration: the first executor handles ordinary non-junction routes through acquisition, handoff, and return, but it does not yet connect delivery to an approved construction payoff or expose a consequential player-controlled scenario.

This document defines a deliberately narrow first MVP. It is not a promise that the larger RTS vision—persistent worlds, large autonomous fleets, factions, ancient wonders, naval logistics, or fully authored 3D environments—is complete.

## Execution contract

The first order-level transaction is now implemented and documented in [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md). Simulation #281 passed the order assertions at `934e1d1813c7aa65094879608945d6764897dc46`; Pages #496 validated the deterministic harness and order's source-derived process schematic at `acc897e035f783b30871d04a7af38dfecb32c365` and uploaded the artifact. Deployment was skipped. This is a single-simulation, in-memory executor for routes without controlled intersections—not a durable or concurrent dispatcher. The MVP remains blocked on junction integration, construction payoff, and player control.

## MVP target

A player can start a deterministic starter site, operate one finite-resource mine, deliver material through a constrained dirt-road service lane to a named receiver, use delivered material to complete one meaningful infrastructure upgrade, and inspect the resulting change. The experience must explain what is implemented and what remains simulated or planned.

The first release does not need generated worlds, multiplayer, large-scale bot counts, autonomous economies, faction warfare, durable multi-map persistence, or the full industrial progression.

## Readiness by capability

| Capability | Current evidence | MVP status |
|---|---|---|
| Finite resource acquisition | Registered finite `ResourceSource` profiles; gather/harvest/mine tool matching; tick-stepped capture; hard per-job quantity ceiling | `Simulation.AcquireResource` now accepts the order's lifetime quantity ceiling; the order executor accumulates exact captured quantity and stops at the partial final cycle |
| Starter mine logistics | Finite `ResourceMine`, assigned mine-road service lane, constrained vehicle/load envelope, receiver throughput, discrete round-trip progress, typed cargo handoffs | Strong existing vertical slice; needs to be the single player-facing happy path |
| Cargo and inventory | Typed inventories, capacity checks, atomic multi-resource transfers, deterministic physical handoff receipts | First order executor uses `UnloadCargo` for exactly one accepted manifest; receipt and receiver credit are covered by Simulation #279 |
| Route planning and delivery execution | Deterministic lowest-energy three-leg plan; `CreateResourceDeliveryOrder`, `AdvanceResourceDeliveryOrder`, and `GetResourceDeliveryOrder` | Simulation #279 passed bounded outbound/acquisition/delivery/return, replay, argument-conflict, cargo-conservation, receipt, and junction fail-closed assertions. Current executor refuses all controlled-junction circuits |
| Traffic | Explicit at-grade junction reservations and tick-stepped passage/clearance | Bounded single-junction protocol; no general multi-junction traffic scheduler |
| Construction | Authored design intent, approval-gated projects, manufactured units, crew reservations, material delivery, work progression, selected facility realization, and project-backed road upgrades | Several useful lifecycle slices; not yet one guided player loop |
| Finance | Economy-backed fictional currency, treasury, project budgets, and idempotent financial operation receipts | Implemented integration; financial settlement remains distinct from physical delivery |
| World/session | In-memory multi-map catalog and deterministic scenario fixtures | No durable save/load or process-restart recovery |
| Player experience | Pages provides source-derived mine-road and bounded delivery-order exhibits | Source-derived proof is expanding; still an orientation/showcase, not a playable world or interactive game loop |
| Verification | Deterministic .NET assertions and Pages build/projection workflows | Existing foundation; every final MVP path must be verified at one exact commit |

## Critical path to MVP

1. **Choose one canonical starter scenario.** One mine, one assigned hauler, one dirt lane, one receiver, one upgrade target, and a clearly bounded resource/material budget. The existing mine-road loop is the best candidate; avoid building a second logistics authority around the graph planner.
2. **Wire the quantity bound into an order-owned acquisition session.** `ResourceAcquisitionJob` now enforces a hard maximum at the source mutation boundary, including a partial final cycle. The remaining gap is to bind that bounded job to a delivery-order identity and revalidate the planned quantity against current source, cargo, and receiver state; the existing `Simulation.AcquireResource` entry point still creates the default unbounded job.
3. **Compose one safe delivery order.** Reuse the existing movement, intersection reservation/tick, acquisition, and cargo-receipt authorities. A retry must not double-debit source stock, charge movement energy twice, duplicate cargo, or credit the receiver twice. If the current contracts cannot provide an operation identity and replay outcome, fail closed rather than approximate idempotency.
4. **Complete one construction payoff.** The delivered material must satisfy a real project manifest and advance one approved upgrade to completion. The player should see a measurable change such as a paved lane's operational capacity, not a decorative completion message.
5. **Expose the loop as an experience.** Provide a guided, controllable scenario with clear player choices, state inspection, progress, failure/recovery feedback, and a reset/replay path. The current Pages exhibit can introduce the world and prove implementation, but it is not this interaction. Before the MVP presentation is accepted, pair every major data exhibit with relevant, clearly classified imagery; show the mine-to-receiver-to-upgrade sequence visually, including the measurable before/after result. Follow [Visual Evidence Standard](VISUAL_EVIDENCE_STANDARD.md).
6. **Lock evidence to the candidate.** Simulation tests, Pages projection/static validation, and docs must all describe the same exact source revision. Publish/deploy only under the repository's explicit release/deployment authorization.

## MVP exit criteria

- [ ] A new session can start the canonical scenario from a known deterministic state.
- [ ] The player can make at least one consequential logistics choice (vehicle/loadout, route, receiver, or upgrade).
- [ ] A complete mine-to-receiver delivery runs through the real simulation authorities.
- [x] Planned quantity is bound to one accepted order and enforced at the finite-source capture boundary; cargo and receiver capacity are checked by existing inventory authorities. The non-junction circuit is CI-verified.
- [ ] A controlled-junction passage, when present, is composed into the order executor using the existing reservation and tick protocol; the current executor rejects such circuits.
- [x] Replaying a recorded operation ID in the same live Simulation instance cannot duplicate the tested stock debit, movement charge, or receiver credit. Durable recovery, concurrent callers, and crash/restart replay remain unimplemented.
- [ ] Delivered material completes one approved construction/upgrade project and changes operational state.
- [ ] The experience exposes current state and honest boundaries; no planned feature is presented as implemented.
- [ ] Every major data exhibit has a relevant visual companion; the canonical mine-to-receiver-to-upgrade story is visually represented at each stage, with source-derived visuals tied to the same fixture/revision and conceptual art explicitly labeled.
- [ ] Deterministic regression tests cover success, capacity/stock/energy blockers, interruption, retry, and completion.
- [ ] Simulation and Pages checks pass at the exact candidate SHA; documentation and StoryBuilder narrative match that SHA.

## What this means in practice

The project is **closer to a simulation-systems MVP than to a playable game MVP**. The first graph-based delivery executor is now real and tested, but it is not yet the mine-road-to-construction player loop. The shortest route is to integrate controlled-junction passages, connect the receiver manifest to an approved construction project, and then expose those decisions through an interactive, visually grounded experience.

The larger RTS direction remains the north star. It should not be allowed to delay a small, honest first release—or be smuggled into the MVP by presenting roadmap concepts as working features.
