# ConstructorBots Repository Experience Brief

**Coordination state:** Candidate  
**Experience identity:** Execution / Fabrication Yard — Construction & Logistics Simulation  
**Owner:** ConstructorBots  
**Narrative coordinator:** StoryBuilder  
**Repository visibility:** Public  
**Runtime state:** Initial headless logistics runtime implemented; exact-head .NET 10 build and 18 scenario assertions passed  
**Pages state:** Static conceptual orientation; artifact build evidence and publication are tracked separately

## 01 — What should a visitor encounter?

A visitor enters a living industrial network—not a generic dashboard or README. A mine feeds resource loads to a dump; transfer vehicles move cargo to freight; a train carries it to a refinery; refined materials reach a warehouse. The player designs constrained routes, customizes battery-powered vehicles, and expands the network with bridges and facilities.

The high-level construction-and-logistics simulation direction is owner-established. An initial headless slice now implements named track segments, battery and cargo constraints, typed facility inventories, transfers, recipe conversion, bridge-work gating, and an event trace. Exact-head workflow run [#8](https://github.com/TrentBest/ConstructorBots/actions/runs/47719024372) built it on .NET 10 (0 warnings, 0 errors) and passed 18 executable assertions at source `e7622580bb3dfff97bf2ae03418deb9ba563b159`. The broader playable world remains outstanding.

The current [site](../site/index.html) is an orientation and discovery experience that now exposes the exact .NET 10 simulation build/test evidence. Its five stations follow mine/extraction, route/battery, transfer/freight, refine/store, and bridge/expand. The stations and network artwork are conceptual, not a simulation trace. Pages artifact run [#35](https://github.com/TrentBest/ConstructorBots/actions/runs/47719184472) passed at source `9e67bfb0fd7470a2589b7aeec4a8658867dd4288`; artifact upload succeeded and deployment was skipped.

## 02 — Why this visual identity?

StoryBuilder's fabrication-yard visual language should evolve into a kinetic logistics world: glowing resource cargo, mining crawlers, transfer depots, freight interchanges, refinery stacks, warehouse inventory, constrained track routes, and elevated crossings. Routes should be visually legible as infrastructure; vertical crossings should read as costly bridges, not decorative overlapping lines.

The visitor should immediately understand that the strategic problem is planning the network and configuring machines to keep resources flowing. Constructor customization is central: chassis, tooling, battery/energy, cargo handling, and other modules should expose trade-offs once those contracts exist.

The broader horizon includes distributed construction jobs, defensive structures, factories, and war-bot production. Those remain future progression until implemented.

## 03 — How should the visitor explore?

The future visitor journey should let someone:
1. Inspect a mine and see what resource it produces.
2. Follow a mining vehicle's constrained route to a resource dump.
3. Inspect a vehicle loadout, battery, and cargo capacity.
4. Watch a transfer vehicle move cargo to a freight interchange.
5. Follow a freight train to a refinery and inspect the conversion.
6. See refined cargo arrive in a warehouse.
7. Plan a route crossing and understand why a bridge consumes resources before the upper route becomes usable.
8. Inspect the evidence behind every displayed state.

A deterministic teaching scenario is acceptable if it is driven by real contracts/tests and labeled accurately. It should show discrete resource units or batches moving through explicit handoffs rather than presenting decorative particles as logistics.

## 04 — Current experience and future presentation

**Current:** responsive five-screen, full-viewport kiosk experience with CSS industrial artwork and a browser-side conceptual station explorer. The visitor moves between Arrival, Domain, Network, Evidence, and Invitation screens using the top navigation, keyboard arrows, or contextual links; the page itself does not scroll. It is silent-first, has no autoplay audio, provides skip-to-content and replay-introduction controls, keeps station controls keyboard-operable, respects reduced motion, and displays the shared 👐 JAZZ HANDS return link to StoryBuilder. The browser reads Pages build provenance when the artifact is available.

**Implemented headlessly:** constrained segment traversal, movement energy, typed cargo/inventory, co-located loading/unloading, recipe conversion, bridge material/work gating, and deterministic event ordering.

**Not yet implemented:** route-finding, traffic/occupancy, charging, timed production, full constructor customization, playable RTS presentation, or 3D scene. Basic MiningDrill and CargoHandling eligibility is implemented and tested. The browser site remains conceptual and is not connected to the simulation.

The next implementation milestone is to deepen the simulation contract (route finding, explicit vertical geometry, and traffic rules) and then expose a source-backed scenario projection to Pages. Pages should evolve from conceptual artwork to a source-backed visualization of actual scenario state only after a scenario projection is generated by the authoritative simulation and covered by tests.

Any later cinematic should have a purposeful 20–45 second introduction with five beats:
- **Threshold:** enter the industrial network.
- **Reveal:** expose the mine-to-warehouse logistics challenge.
- **Demonstration:** show a real, bounded material transfer.
- **Identity:** name ConstructorBots and state its verified responsibility.
- **Invitation:** hand route planning to the visitor.

Retain Skip and Replay, silent-first comprehension, no autoplay audio, reduced motion, keyboard/touch access, responsive layout, and a persistent route to status/evidence. A cinematic is not proof of the depicted capability.

## 05 — Evidence, continuity, and next step

The static site source and machine-readable destination declaration live in `site/`. The workflow at `.github/workflows/pages-build.yml` validates the static experience, stamps `build.json` and `sourceRevision`, and uploads a GitHub Pages artifact. Its separate manual deployment job calls CiAi's pinned reusable deployer and runs only when an owner dispatches with `deploy: true`; ordinary pushes do not publish.

A successful artifact build, explicit deployment dispatch, any configured GitHub Pages environment approval, and live public-route verification are separate facts. No deployment is authorized by this work.

StoryBuilder owns shared narrative grammar and roster coordination. ConstructorBots owns this experience's implementation, tests, Pages source/workflow, accessibility behavior, and technical claims.

**Publication gate:** build and artifact validation may be prepared and verified. Deployment and public-route verification require their own evidence; deployment remains an explicit owner-controlled action.
