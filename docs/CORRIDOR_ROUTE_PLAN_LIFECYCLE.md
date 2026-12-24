# Corridor route plan lifecycle

## What

The route-ghost ledger is the authoritative revision history for a corridor design. A player-facing plan is a named handle over that existing design history; it is not a second route model and must not serialize a competing copy of the geometry.

This document defines the next lifecycle contract for issue [#49](https://github.com/TrentBest/ConstructorBots/issues/49). It is a design contract, not a claim that the player-facing lifecycle is already implemented.

## Why

Players need to plan ahead, leave a route unfinished, return later, and revise it without spending materials or changing the world. Planning must remain useful even when the route extends beyond the currently developed or buildable area.

The existing `CorridorRouteGhostCommitLedger` already retains the initial route, current revision, exact segment identities, lineage, receipts, and the full accepted revision chain. `CorridorRouteGhostLedgerCodec` and `FileCorridorRouteGhostLedgerStore` already provide validated reconstruction and host-side persistence. Replacing or duplicating those mechanisms would create competing sources of truth.

## How

The lifecycle must be layered over those existing types:

1. **Create / Keep as Plan** — assign a stable player-facing plan identity and display name to the current route ledger. Persist the ledger through `FileCorridorRouteGhostLedgerStore`. This operation records design intent only: it does not reserve endpoint cells, reserve inventory, consume materials, create road, or imply physical feasibility.
2. **Resume** — load the existing ledger through the store and reconstruct the exact current route revision and identity lineage. A missing or invalid primary/backup document is an explicit load failure, never an implicit empty plan.
3. **Edit** — use `CorridorRouteGhostEditor` to create the next candidate revision, then the ledger's `Preview` and `Commit` boundary. Persist with digest-based `CompareAndSave`; stale writers must be rejected. Do not reset the ledger to its tip and discard the revision chain.
4. **Build Now** — issue a distinct construction request against the selected plan revision. Before any construction side effect, require fresh, typed evidence for:
   - current world/snapshot and endpoint/cell identity and availability;
   - compatible endpoint interfaces and any required cell topology;
   - Simulation-owned inventory, material quantities, and construction capability;
   - Physics-owned terrain, clearance, and physical feasibility.
5. **Authorize / Execute** — only the owning Simulation/Physics contracts may authorize their respective conditions. If any evidence is absent, stale, incompatible, or unavailable, fail closed with a reason and leave the world and inventory unchanged.

A route-ghost commit receipt proves only that a design revision was accepted by the route ledger. It is never a build token, inventory reservation, topology proof, or Physics approval.

## Ownership

- **ConstructorBots** owns plan identity and lifecycle, route intent, revision selection, player interaction, and the explicit plan/build state transition.
- **Simulation** owns physical inventory, material consumption, construction capability, logistics state, and operational consequences.
- **Physics** owns terrain and clearance feasibility evidence.
- **FSM_UserIO** owns semantic select, drag, adjust, keep-plan, resume, and build-request actions; hosts map those actions to input.
- **Renderer / Visualize** show the selected endpoints, route ghost, saved-plan state, validation reasons, and build readiness without inventing readiness.
- **StoryBuilder** owns the canonical opening beats and tutorial narrative.

## Acceptance

- A player can name and keep the current route as a plan.
- Keeping a plan persists the exact ledger history and current revision without reserving or consuming materials or mutating the world.
- The plan can be loaded after a host restart with route ID, world provenance, endpoint identities, segment identities, lineage, receipts, and revision history intact.
- The player can resume and edit the plan; a stale concurrent writer cannot silently overwrite a newer revision.
- The player sees an explicit distinction between **Saved plan**, **Needs validation**, **Ready to build**, and **Build rejected**. Do not show **Ready to build** until all required fresh owner evidence exists.
- Build Now revalidates against the current world and owner contracts; stale or missing evidence rejects the request before side effects.
- Tests prove that keep-plan and edit operations do not consume inventory, reserve cells, or create roads.
- Tests prove that a route-ledger commit receipt alone cannot authorize construction.

## Current verified boundary

**Verified in source:** route-ghost revision ledger, deterministic preview digest, exact segment identity sets, lineage, immutable commit receipts, complete revision chain, versioned JSON codec, validated load, create-only persistence, digest compare-and-save, backup recovery, exclusive host writer coordination, and atomic same-directory file replacement.

**Not yet implemented:** named plan identity and player-facing Keep as Plan / Resume lifecycle; the browser interaction for those actions; a distinct Build Now request connected to fresh authoritative Simulation and Physics evidence; and the opening tutorial flow. The diagonal topology contract remains separately gated by issue [#50](https://github.com/TrentBest/ConstructorBots/issues/50).

## See it / Next

- Ledger: `src/ConstructorBots.Simulation/CorridorRouteGhostCommitLedger.cs`
- Codec: `src/ConstructorBots.Simulation/CorridorRouteGhostLedgerCodec.cs`
- Host persistence: `src/ConstructorBots.Persistence/FileCorridorRouteGhostLedgerStore.cs`
- Route evaluation: [orthogonal corridor route evaluation](CORRIDOR_ROUTE_GHOST_EVALUATION.md)
- Implementation frontier: [issue #49](https://github.com/TrentBest/ConstructorBots/issues/49)
- Diagonal topology prerequisite: [issue #50](https://github.com/TrentBest/ConstructorBots/issues/50)

The next implementation increment is the plan identity and host lifecycle adapter over the existing ledger/store, followed by tests and an actual player-facing interaction. Do not claim the full opening journey complete until the player can perform that journey in the live experience.
