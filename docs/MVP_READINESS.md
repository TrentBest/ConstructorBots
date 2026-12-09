# ConstructorBots MVP readiness

**Assessment:** the headless simulation has a substantial, test-oriented foundation, but ConstructorBots is not yet a player-facing MVP. The principal gap is integration: the repository has working domain subsystems and a read-only complete-circuit planner, but no single player-driven scenario currently carries a planned delivery all the way through movement, acquisition, handoff, construction, and visible progression.

This document defines a deliberately narrow first MVP. It is not a promise that the larger RTS vision—persistent worlds, large autonomous fleets, factions, ancient wonders, naval logistics, or fully authored 3D environments—is complete.

## Execution contract

The missing order-level transaction is specified in [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md). That document is an implementation contract, not evidence of an implemented dispatcher. It defines the required monotonic lifecycle, order/step identity, in-memory replay semantics, cargo conservation, controlled-junction boundaries, and test matrix. The MVP remains blocked until those contracts exist in executable code and pass at one exact candidate revision.

## MVP target

A player can start a deterministic starter site, operate one finite-resource mine, deliver material through a constrained dirt-road service lane to a named receiver, use delivered material to complete one meaningful infrastructure upgrade, and inspect the resulting change. The experience must explain what is implemented and what remains simulated or planned.

The first release does not need generated worlds, multiplayer, large-scale bot counts, autonomous economies, faction warfare, durable multi-map persistence, or the full industrial progression.

## Readiness by capability

| Capability | Current evidence | MVP status |
|---|---|---|
| Finite resource acquisition | Registered finite `ResourceSource` profiles; gather/harvest/mine tool matching; tick-stepped capture; optional hard `ResourceAcquisitionJob` quantity ceiling, including a partial final cycle and atomic blocked-cycle retry | Bounded job primitive implemented; `Simulation.AcquireResource` does not yet bind a delivery order's planned quantity or return an operation receipt |
| Starter mine logistics | Finite `ResourceMine`, assigned mine-road service lane, constrained vehicle/load envelope, receiver throughput, discrete round-trip progress, typed cargo handoffs | Strong existing vertical slice; needs to be the single player-facing happy path |
| Cargo and inventory | Typed inventories, capacity checks, atomic multi-resource transfers, deterministic physical handoff receipts | Implemented primitives; order-level orchestration remains |
| Route planning | Deterministic lowest-energy routes and a three-leg source/receiver/return delivery plan with command-shaped move and controlled-junction passage actions | Planning only; no delivery-trip dispatcher/executor |
| Traffic | Explicit at-grade junction reservations and tick-stepped passage/clearance | Bounded single-junction protocol; no general multi-junction traffic scheduler |
| Construction | Authored design intent, approval-gated projects, manufactured units, crew reservations, material delivery, work progression, selected facility realization, and project-backed road upgrades | Several useful lifecycle slices; not yet one guided player loop |
| Finance | Economy-backed fictional currency, treasury, project budgets, and idempotent financial operation receipts | Implemented integration; financial settlement remains distinct from physical delivery |
| World/session | In-memory multi-map catalog and deterministic scenario fixtures | No durable save/load or process-restart recovery |
| Player experience | Pages provides source-derived exhibits and evidence projections | Orientation/showcase, not a playable world or interactive game loop |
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
- [ ] Planned quantity, cargo capacity, receiver capacity, and finite source stock are enforced together by one accepted delivery order (the bounded job primitive alone does not satisfy this gate).
- [ ] A controlled-junction passage, when present, uses the existing reservation and tick protocol.
- [ ] Retrying any accepted delivery step cannot duplicate stock debit, energy charge, cargo, or receiver credit.
- [ ] Delivered material completes one approved construction/upgrade project and changes operational state.
- [ ] The experience exposes current state and honest boundaries; no planned feature is presented as implemented.
- [ ] Every major data exhibit has a relevant visual companion; the canonical mine-to-receiver-to-upgrade story is visually represented at each stage, with source-derived visuals tied to the same fixture/revision and conceptual art explicitly labeled.
- [ ] Deterministic regression tests cover success, capacity/stock/energy blockers, interruption, retry, and completion.
- [ ] Simulation and Pages checks pass at the exact candidate SHA; documentation and StoryBuilder narrative match that SHA.

## What this means in practice

The project is **closer to a simulation-systems MVP than to a playable game MVP**. There is no value in inventing a percentage or calendar estimate while the integration contract is still open. The shortest route is to turn the existing mine-road extraction/delivery/upgrade slice into one coherent, player-controlled scenario, then use the graph delivery planner as a separately integrated capability once its execution and retry semantics are proven.

The larger RTS direction remains the north star. It should not be allowed to delay a small, honest first release—or be smuggled into the MVP by presenting roadmap concepts as working features.
