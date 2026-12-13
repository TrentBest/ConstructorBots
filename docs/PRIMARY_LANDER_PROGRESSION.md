# Primary Lander — Bootstrap Industry and Modular Progression

**Status:** Lander identity, typed module bays, project-gated installation, revisioned capability snapshots, output-driven constructor-bot batch manufacture, selected finite-source acquisition throughput, and active construction-bot command admission/release are implemented on `development`. The starter refinery now has an explicit recipe registration and replay-safe batch-processing command; timed production queues, the complete bootstrap industry, and the player-facing progression loop remain unimplemented.


## Implemented foundation — 2026-12-13

The lander foundation is present in `src/ConstructorBots.Simulation/PrimaryLanderProgression.cs` and reuses `ConstructionSystem` for authoritative manufacturing and `Simulation.Refine` for starter-industry recipe transformation:

- A primary lander has a stable ID anchored to an existing facility and its network node.
- Scenario-authored module bays declare the specialization axes they accept.
- Module definitions carry explicit axis, tier, and capability values; no tier curve or upgrade cost is inferred.
- Installation requires a matching, approved, work-complete `ConstructionProject` at the lander's facility, whose captured design archetype is `lander.module.installation`.
- One project can authorize only one installation; identical retries return the existing installation. A specialization upgrades in its existing bay and must advance its tier.
- Every accepted installation advances the lander revision. The system exposes an immutable capability snapshot with independent output, acquisition, and overcommand values.

**Starter industry is now partially operational, but this is not the complete progression loop.** `RegisterStarterRefinery` binds an existing co-located `FacilityKind.Refinery` to an explicit scenario-authored `Recipe`; `ProcessStarterRefineryBatch` runs a declared number of batches through `Simulation.Refine`, records primary outputs and byproducts, and uses an operation ID to make identical retries idempotent. The existing inventory recipe transaction remains authoritative for aggregate input stock and output capacity. This is command/batch processing, not timed production. **The output axis now has one real operational consumer:** `ManufactureConstructionBots` binds a command to a registered factory co-located with the lander and requires exactly the effective output multiplier's number of IDs. `ConstructionSystem.ManufactureUnits` preflights all IDs and aggregate per-unit recipe inputs before mutation, consumes the full configured recipe for each unit, creates units in stable ordinal order, and records an operation receipt. An identical retry returns the original receipt without additional consumption or duplicate units; a changed payload under the same operation ID is rejected. Deterministic assertions cover base 1x and upgraded 2x output, proportional input consumption, stable ordering, replay, changed-payload rejection, and insufficient-stock atomicity. The current integration manufactures constructor-bot batches through an explicitly selected factory; it does not yet provide lander-specific timed queues, refinery operation, or general `ProcessFacilityBatch` integration. **The acquisition axis now has one real operational consumer:** `RegisterAcquisitionSource` explicitly binds a finite `ResourceSource` to a lander, and `CreateAcquisitionJob` applies that lander's current acquisition multiplier to the selected source's `ResourceAcquisitionJob`. The existing source still owns finite stock and capture transactions; the job still enforces its required tool, work-cycle timing, lifetime quantity limit, and destination inventory capacity. A blocked destination leaves source stock untouched and preserves the completed work-cycle for retry. The multiplier applies only to source IDs explicitly registered to that lander; it is not a world-wide modifier. The overcommand axis now has a real active-command consumer. `PrimaryLanderCommandAuthority` tracks a stable active roster per lander, admits only registered `ConstructionBot` units while the current module-derived capacity has room, treats duplicate assignment as idempotent, and releases a slot without destroying the manufactured unit. `PrimaryLanderSystem` additionally enforces exclusive active-command ownership across all registered landers, so one bot cannot occupy two lander rosters simultaneously. Module tier upgrades cannot reduce an already-installed capability, and an overcommand upgrade cannot lower capacity beneath the current active roster. `AssignConstructionBot`, `ReleaseConstructionBot`, and `ActiveConstructionBotIds` expose the lander-scoped authority. Manufacturing does not automatically assign a bot. The initial command limit is enforced independently of factory output, mine lanes, and vehicle inventory; an installed overcommand module raises the active admission ceiling while preserving existing assignments. Broader bootstrap production chains, timed queues, relocation/reconfiguration invalidation, and the Fabrication Yard visitor flow remain follow-on work. The acquisition and initial overcommand integrations passed exact-source CI and browser acceptance at `6259b0dc5e80efe63438e95eb619d3d206abc88b`: Simulation #520 passed on Ubuntu 24.04, macOS 15, and Windows 2025; Pages #802 passed source projection, WebAssembly packaging, and live Chromium Fabrication Yard acceptance. Artifact `16658663062` (20,829,944 bytes; SHA-256 `cbf27cec6c469357a00f8841aa8c5c6e5a521b58a479a74e90de5ffae772a1bd`) was uploaded; deployment was skipped. A subsequent hardening increment enforces exclusive command ownership across landers and monotonic capability upgrades. The starter-refinery recipe/batch implementation passed Simulation #526 on Ubuntu 24.04, macOS 15, and Windows 2025 at exact source `ceec21adece553931e846afc04d9f8742147ffd3`. Pages [#809](https://github.com/TrentBest/ConstructorBots/actions/runs/49073765815) passed source-derived scenario projection, Blazor WebAssembly packaging, and live Chromium acceptance at the same exact source. Artifact [16659685987](https://github.com/TrentBest/ConstructorBots/actions/runs/49073765815#artifacts) was uploaded (20,839,637 bytes; SHA-256 `9a6e87e199922e3a968c876ecc5c41229b2667ebd71fedda080ced95d0dfe060`). The canonical branch-pair deployment gate and deploy job were skipped; no public Pages deployment occurred.

## Purpose

The primary lander is the player's first industrial foothold. It arrives with a deliberately modest refinery and manufacturing capability: enough to turn a small initial resource flow into useful starter materials and a limited number of construction bots, while the player establishes a larger, more capable industrial operation.

It is a bridge from arrival to independence, not a disposable tutorial prop and not a full-scale factory complex. It must remain useful as the player's first expandable structure.

## Three independent progression axes

The lander exposes distinct upgrade paths. They must remain separate game-rule dimensions rather than one generic level number.

### 1. Output / manufacturing capacity

Output modules increase the quantity of configured production that can be completed per production opportunity. The first meaningful milestone doubles output: if the base configuration can manufacture one constructor bot per batch, the upgraded configuration can manufacture two from that batch.

- Production still consumes the full recipe inputs for every unit produced.
- Every output must fit the configured output buffers and destination inventory capacity before the batch commits.
- Multi-output recipes and byproducts scale according to their declared recipe quantities; no output is created for free.
- Production remains deterministic and replay-safe, using the existing recipe/batch authority.
- Higher tiers may raise the output multiplier beyond 2x. Exact tier schedule and balance are fixture/configuration data pending owner approval; do not hard-code exponential growth or infer costs.

### 2. Input / resource acquisition efficiency

Input modules improve how quickly or efficiently the player's industrial network can obtain required resources. They may affect gathering work rate, mining work cycles, or other explicitly configured acquisition operations.

- The module must name which acquisition profiles it affects; it must not silently accelerate every resource source in the world.
- Faster work may increase units captured per work cycle or reduce work required per capture, but the chosen rule must be explicit and deterministic.
- Finite deposit stock, tool eligibility, vehicle capacity, receiver capacity, route/energy constraints, and cargo handoffs remain authoritative.
- Increased acquisition must not create resources, bypass delivery, or mutate a source before destination capacity is preflighted.

### 3. Command / overcommand capacity

Command modules increase the maximum number of construction bots the player can actively coordinate under the overcommand system.

- This is a player command-authority limit, not factory output, vehicle count, or a mine's service capacity.
- Manufacturing a bot does not automatically grant an additional command slot.
- Bots beyond the current command limit may exist in storage, remain unassigned, or be held in a staging state; the eventual player-facing policy must be explicit.
- Command capacity is checked when a bot is assigned to active overcommand, and is released when it leaves that authority. `PrimaryLanderCommandAuthority` now enforces this rule per lander; a manufactured but unassigned bot remains in construction inventory and consumes no active slot.
- Exact starting capacity, tier increments, and overflow behavior require a named scenario/balance contract.

## Expandable structure and player choice

The lander is an expandable structure with explicit module bays and typed upgrade installations. The player chooses which capability to prioritize. The architecture should permit specialization and, where the structure has sufficient bays and prerequisites, investment across multiple axes.

Do not assume one mutually exclusive global branch or allow arbitrary unlimited stacking. Model stable lander identity and revision; named module bays and compatibility; installed module identity and tier; explicit upgrade project, costs, work, and prerequisites; resulting capability snapshot; deterministic invalidation/revalidation if the structure is reconfigured or relocated.

The initial visitor scenario should make the trade-off legible: double constructor output, improve resource acquisition, or expand the active construction-bot command ceiling. Later tiers can extend each path without changing the meaning of the axis.

## How this fits the existing domain

Reuse, rather than duplicate, current authorities:
- ConstructionSystem.ManufactureUnit is the existing factory-manufacturing starting point.
- Typed industrial ports and recipe readiness/batch processing are the production starting point.
- ResourceAcquisitionProfile, finite ResourceSource/deposit blocks, capture work, and cargo transfer contracts are the acquisition starting point.
- Approved ConstructionProject work/material/equipment gating is the upgrade-installation starting point.
- The new player overcommand capacity contract is a distinct missing domain capability; do not overload MineRoadSystem, mine level, road lane count, or factory stock to represent it.

The existing production system is command/batch-oriented. A lander progression implementation must not claim timed continuous production unless a deterministic production-clock/queue contract is implemented separately.

## Suggested implementation sequence

1. Define PrimaryLander identity, typed module bays, installed module records, revision, and a read-only capability snapshot. No balance constants yet.
2. Define explicit upgrade project/install lifecycle using the existing construction approval, material, equipment, and work gates.
3. [x] Connect output modules to constructor-bot batch manufacture with aggregate recipe-input preflight and replay-safe receipts. Prove base 1x and upgraded 2x manufacture, insufficient inputs, and retry behavior. Remaining: integrate declared production recipes/byproducts and any destination-output buffering contract.
4. [x] Connect input modules to explicitly registered finite sources through `ResourceAcquisitionJob`. Prove base versus upgraded capture, finite-stock conservation, source/tool scoping, and destination-capacity failure atomicity.
5. [x] Define player overcommand authority and command-slot admission/release. Prove manufacturing alone does not bypass the limit, assignments are idempotent, full capacity rejects another bot, and release frees a slot without deleting the bot.
6. Add higher tiers as fixture-driven configuration, including mixed specialization and incompatible/occupied bay rejection.
7. Expose the real C# capability snapshot and commands through the Fabrication Yard. Chromium should demonstrate the base lander, one upgrade decision, its material/work cost, and the resulting change in production, acquisition, or active command limit.
8. Update StoryBuilder's narrative only after the implementation and browser acceptance prove the behavior.

## Ownership and truth boundaries

- ConstructorBots owns lander rules, upgrade economy, manufacturing, acquisition policy, and overcommand state.
- Economy owns reusable financial ledger primitives; ConstructorBots owns game authorization and physical fulfillment.
- Physics owns physical feasibility and world evidence; no lander module may imply terrain/vehicle performance without that evidence.
- Renderer/Visualize own visual representation and telemetry, not the capability rules.
- StoryBuilder owns the visitor narrative and continuity, not simulation mechanics.

## Acceptance criteria

- Base lander has a finite, inspectable starter recipe and constrained production capability.
- Output tier 2 produces exactly twice the configured batch output while consuming proportionate inputs and respecting all output capacity.
- Input tier changes only the explicitly targeted acquisition profiles and preserves finite-stock/cargo conservation.
- Command tier changes only the player's active overcommand limit; factory output and mine/road capacities remain independent.
- Upgrade installation is gated by a real approved project and is revision-bound, deterministic, and replay-safe.
- Failed or stale upgrades leave inventory, capability snapshot, and active assignments unchanged.
- Cross-platform deterministic assertions and live Chromium acceptance agree with the same source-derived state.
- Documentation distinguishes implemented behavior from planned tiers and never presents the lander as already playable before these criteria pass.