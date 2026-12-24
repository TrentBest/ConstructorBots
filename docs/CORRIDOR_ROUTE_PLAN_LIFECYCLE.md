# Corridor route plan lifecycle

## What

A named player plan is a stable identity and display name layered over the existing CorridorRouteGhostCommitLedger. The ledger remains the sole authority for route geometry, segment identities, lineage, receipts, and revision history. The named-plan host adapter stores only identity metadata separately; it does not serialize a second route model.

## Why

Players need to plan ahead, leave a route unfinished, return later, and revise it without spending materials or changing the world. Planning must remain useful even when the route extends beyond the currently developed or buildable area.

## How

**Implemented host lifecycle — exact-source verified and Pages deployed:**

- CorridorRoutePlanStore.Create(planId, displayName, ledger) creates stable identity metadata and persists the supplied complete ledger through FileCorridorRouteGhostLedgerStore.Create.
- Load(planId) validates the identity schema and exact ID, then reconstructs the ledger through the existing codec/store. An identity with a missing ledger, or a corrupt ledger with no valid backup, fails closed.
- Save(snapshot) persists edits only through the existing digest-based CompareAndSave. The caller must use the returned snapshot for the next save; stale digests are rejected by the underlying store.
- Plan IDs are constrained to lowercase ASCII letters, digits, and hyphens, preventing path traversal. Display names are bounded to 120 printable characters.
- The identity document contains only plan ID, display name, and its schema version. It does not duplicate route geometry or history.

Creating, loading, and saving a plan are design-intent operations only. They do not reserve endpoint cells, reserve inventory, consume materials, create roads, mutate the world, or grant construction authority.

**Still separate and not implemented:** a distinct Build Now request. Before any construction side effect it must require fresh typed evidence for current world/snapshot and endpoint/cell identity and availability, compatible endpoint interfaces and topology, Simulation-owned inventory/materials/capability, and Physics-owned terrain/clearance feasibility. Missing, stale, incompatible, or unavailable evidence must reject before side effects.

A route-ghost commit receipt proves only that a design revision was accepted by the route ledger. It is never a build token, inventory reservation, topology proof, or Physics approval.

## Ownership

- **ConstructorBots** owns plan identity and lifecycle, route intent, revision selection, player interaction, and the explicit plan/build state transition.
- **Simulation** owns physical inventory, material consumption, construction capability, logistics state, and operational consequences.
- **Physics** owns terrain and clearance feasibility evidence.
- **FSM_UserIO** owns semantic select, drag, adjust, keep-plan, resume, and build-request actions; hosts map those actions to input.
- **Renderer / Visualize** show selected endpoints, route ghost, saved-plan state, validation reasons, and build readiness without inventing readiness.
- **StoryBuilder** owns canonical opening beats and tutorial narrative.

## Acceptance

- [x] Host can create a named plan over an existing route ledger.
- [x] Host can resume a named plan with the full validated ledger history intact.
- [x] Host save uses the existing digest compare-and-save boundary.
- [x] Invalid IDs, duplicate creation, incomplete plans, and corrupt ledgers fail closed.
- [x] Named identity metadata does not duplicate route geometry or revision history.
- [ ] Browser-compatible durable storage contract for named plans (the file adapter is host-only).
- [ ] Browser interaction for Keep as Plan / Resume / Edit.
- [ ] Build Now revalidates against current world and authoritative Simulation / Physics evidence before side effects.
- [ ] Tests prove no inventory/cell reservation or world mutation from player-facing keep-plan actions.
- [ ] Opening tutorial flow.

## Current verified boundary

**Verified at exact development source `03bd45f9bca3b2b1113c05636145a65f71b1ff4c`:** Simulation run [#1064](https://github.com/TrentBest/ConstructorBots/actions/runs/51489191245) passed on Ubuntu 24.04, Windows 2025, and macOS 15; CiAi repository contract [#426](https://github.com/TrentBest/ConstructorBots/actions/runs/51489191564) passed; Pages [#1395](https://github.com/TrentBest/ConstructorBots/actions/runs/51489191627) passed experience assembly, deterministic scenario projection, .NET 10 WebAssembly publish, live Chromium Fabrication Yard acceptance, canonical branch-pair gate, artifact upload, and public deployment. The current public build is [ConstructorBots Pages](https://trentbest.github.io/ConstructorBots/).

**Browser boundary:** the Pages host remains a Blazor WebAssembly app and intentionally does not reference `ConstructorBots.Persistence`; the host-file adapter is not available inside the browser. A host-neutral `ICorridorRoutePlanStorage` port now exists in Experience, with a Browser IndexedDB adapter candidate in `ConstructorBots.Browser`. It stores the existing `CorridorRouteGhostLedgerCodec` JSON as the sole route representation and performs create-only plus digest compare-and-save inside IndexedDB transactions. This is origin-local browser-profile persistence, not server backup, cross-device synchronization, or a distributed lock. The adapter is not yet covered by exact-source CI/Chromium acceptance, and no player-facing Keep as Plan / Resume / Edit UI is wired. Do not claim browser leave-and-return durability until those tests pass.

**Verified in source:** route-ghost revision ledger, deterministic preview digest, exact segment identity sets, lineage, immutable commit receipts, complete revision chain, versioned JSON codec, validated load, create-only persistence, digest compare-and-save, backup recovery, exclusive host writer coordination, and atomic same-directory file replacement.

**Not implemented:** browser-compatible durable named-plan storage, player-facing Keep as Plan / Resume / Edit controls, a distinct Build Now authorization path backed by fresh Simulation and Physics evidence, and the opening tutorial. Diagonal topology remains separately gated by issue [#50](https://github.com/TrentBest/ConstructorBots/issues/50).

## See it / Next

- Named-plan adapter: src/ConstructorBots.Persistence/CorridorRoutePlanStore.cs
- Ledger: src/ConstructorBots.Simulation/CorridorRouteGhostCommitLedger.cs
- Codec: src/ConstructorBots.Simulation/CorridorRouteGhostLedgerCodec.cs
- Host persistence: src/ConstructorBots.Persistence/FileCorridorRouteGhostLedgerStore.cs
- Route evaluation: [orthogonal corridor route evaluation](CORRIDOR_ROUTE_GHOST_EVALUATION.md)
- Implementation frontier: [issue #49](https://github.com/TrentBest/ConstructorBots/issues/49)
- Diagonal topology prerequisite: [issue #50](https://github.com/TrentBest/ConstructorBots/issues/50)

## Browser storage candidate — implementation not yet verified

The host-neutral port is declared in `src/ConstructorBots.Experience/CorridorRoutePlanStorage.cs`. `BrowserIndexedDbCorridorRoutePlanStorage` implements it using `src/ConstructorBots.Browser/wwwroot/js/corridor-route-plans.js`. IndexedDB stores plan identity plus the exact serialized ledger document; it does not define a second route model. SHA-256 is recomputed in .NET when loading and saving, and a read/write IndexedDB transaction compares the expected digest before replacement. Duplicate create and stale writers fail closed.

Candidate commits on `development`: `b4a0092593a6c5d3869051b30d692686a8ae9816` (Experience port), `272889f6b0e87dd1370b4003baa91b30fd50f6ec` (Browser adapter), `b9f50323e4b7df45cf3ace39e5182e1c3f4fa50b` (IndexedDB operations), `6296c38bc1684b2384e73ed8dd6d6b438f7a953f` (DI registration), and `6ce2f85d1a8693c9a3dad42df2affd9f299fba91` (cleanup). These commits have not yet received exact-source build, browser persistence acceptance, or Pages deployment evidence. The adapter is registered but not yet consumed by a player-facing route-planning UI.

Next proof: test create/list/load/reload/compare-and-save, duplicate IDs, stale digest, corrupt or unsupported ledger documents, and multi-tab transaction behavior in Chromium. Then wire the existing plan lifecycle into the Worksite interaction without granting Build Now authority. The host storage provider is browser-profile local; server persistence remains a separate ServerApp concern.
