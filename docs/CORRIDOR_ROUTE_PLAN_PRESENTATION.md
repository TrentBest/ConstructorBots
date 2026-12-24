# Named route plans in the Fabrication Yard

**Status (2026-12-24):** implemented in the Browser worksite as a design-only route fixture and first-person terminal; exact-source CI and Pages acceptance pending. The route is rendered as world geometry through the existing Renderer → Visualize pipeline. The terminal selects revision-scoped spans, applies an explicit one-metre perpendicular offset to an interior span, and supports Keep as Plan, Save Revision, and Resume through origin-local IndexedDB.

## What

The Yard opens with a named route intent, **Yard to Resource Edge**. Its route segments and endpoint markers are rendered in the 3D scene. The terminal is a supporting instrument: it exposes exact span identity and revision, lets the visitor select an interior span, and invokes the domain editor. Endpoint spans remain locked so the route continues to leave and approach the endpoint owners in their declared directions.

Keep as Plan creates the named plan once. Save Revision uses the storage document's digest as an optimistic compare-and-save precondition. Resume restores the validated ledger and its complete revision history. Browser storage is local to this browser profile and origin; it is not cloud backup or cross-device synchronization.

## Why

A route plan is player-authored spatial intent, not a flat report and not a construction order. The 3D line makes the proposed corridor visible in the worksite while the terminal provides readable identity, revision, and editing controls. A saved plan must retain its exact route, endpoint provenance, segment identities, lineage, and commit receipts.

## How

- `CorridorRoutePlanPresentation.CreateStarterLedger` creates a deterministic scenario route with explicit endpoint slots, a world snapshot, and logical segment identities.
- `ToPresentationPosition` is the only route-to-scene adapter. It requires the exact Yard world, region, snapshot, coordinate-frame ID, metre unit, elevation datum, positive vertical axis, and world revision. It maps route `(X,Y,Z)` to presentation `(X,Z,Y)`; it performs no scale or datum inference.
- `OffsetSegment` calls `CorridorRouteGhostEditor` with the exact current revision and selected revision-scoped segment ID. The replaced segment receives three explicit logical identities (`entry`, `offset`, `exit`); untouched spans retain caller-declared identity and lineage. The ledger preview/commit boundary validates the revision transition.
- `FabricationYardSceneComposer` emits bounded cube geometry for each span and distinct endpoint markers. The selected span uses a separate material. Segment IDs and revision are included in semantic entity roles.
- `Worksite.razor` hosts the diegetic route terminal. Its segment buttons select the exact span; it does not yet perform renderer-level pointer ray picking against 3D geometry.
- `BrowserIndexedDbCorridorRoutePlanStorage` stores the existing versioned ledger codec bytes and uses digest compare-and-save. It does not duplicate or reinterpret route geometry.

## See it

Open the [live Fabrication Yard](https://trentbest.github.io/ConstructorBots/) and enter the worksite. The route is visible as a raised teal corridor with endpoint markers. Select an interior span in the Route Control terminal to highlight it amber; apply the offset to create a new design revision. Keep as Plan, then Save Revision. Reload the worksite and Resume the saved plan to restore its history.

The deterministic test `CorridorRoutePlanPresentationAssertions` checks the explicit coordinate mapping, rejection of an unknown frame, interior-span editing, endpoint preservation, logical identity/lineage, and codec round-trip.

## Next

- Add renderer-level ray picking so a visitor can select a route segment directly in the 3D world; the terminal remains the accessible fallback.
- Bind the route fixture to authoritative, versioned world-cell/endpoint data rather than treating authored Yard anchors as surveyed terrain.
- Add fresh Physics terrain/clearance evidence and Simulation inventory/capability evidence as independent Build Now gates. A route ghost, preview, or saved plan is not build authorization.
- Add cross-host plan storage only through the appropriate host adapters; Browser IndexedDB is intentionally origin-local.

## Evidence and limits

**Source-checked:** the implementation paths above and their contracts are present in `development`. The route is a deterministic presentation fixture anchored to the authored worksite world snapshot. It does not claim surveyed terrain, occupancy, pathfinding, cost, ETA, route feasibility, construction approval, resource reservation, or road creation. The scene line is visual intent, not a Physics-certified corridor. Renderer-level pointer picking is not implemented.

**Verification pending:** the exact-source Simulation, CiAi, and Pages workflows must pass for the current commit before this feature is called verified or deployed.