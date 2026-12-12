# ConstructorBots Repository Experience Brief

**Coordination state:** Candidate  
**Experience identity:** Execution / Fabrication Yard — Construction & Logistics Simulation  
**Owner:** ConstructorBots  
**Narrative coordinator:** StoryBuilder  
**Repository visibility:** Public  
**Runtime state:** Headless .NET 10 construction/logistics simulation with finite-source acquisition, atomic cargo handoffs, approval-gated projects, Economy-backed finance, corridor design intent, worksite reconfiguration, operational relocation, mine-road/lift-bridge operations, and evidence-gated crossing assessment. Road-authoring contracts include revision-scoped segment identity, split/merge lineage, ordered typed road instructions, owner-declared endpoint slots, deterministic perpendicular route-ghost edits, and revision-bound preview/commit receipts. A separate host-side route-ledger file adapter now supports create-only save, SHA-256 compare-and-save, same-host cross-process exclusion, backup recovery, and injected I/O failure testing. Simulation [#473](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636061) and Pages [#752](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329) passed at exact source `099331f17b0d65fba52c32c0811f371b855a1667`; Simulation passed on Ubuntu 24.04, macOS 15, and Windows 2025, and Pages passed source-derived projection, WebAssembly publishing, and live Chromium acceptance. Pages artifact [16637323938](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329#artifacts) uploaded (20,551,399 bytes; SHA-256 `f41aeb867bf7d3aea71646c80e994307bb5831a9d8482269f7556f81ff6388b7`). Deployment was skipped. Current road instruction types remain design contracts and are not yet consumed by vehicle execution; general world/session persistence, Physics-backed corridor feasibility, and a live route editor remain incomplete. Subsequent commits on `development` reconcile documentation only; no post-documentation test run is claimed.

**Pages state:** Six-screen Execution orientation and source-derived evidence exhibits link to a standalone .NET 10 Blazor WebAssembly Fabrication Yard at the fabrication-yard subpath. The nested app runs the C# Simulation locally in the browser and exposes real order, construction, and mine-road commands in a fixed authored, in-memory scenario—not a persistent open world. The latest validated Pages artifact is #752 at exact source `099331f17b0d65fba52c32c0811f371b855a1667`; it passed static validation, deterministic source-derived scenario projection, WebAssembly publishing, and live Chromium acceptance, then uploaded artifact `16637323938`. Deployment was skipped; no live Pages change is claimed. The visitor can complete the first lane, authorize and fulfill a second project, staff two mine lanes, advance both deliveries, and operate a separate lift-bridge/vessel-passage fixture. The corridor bench remains design-only. Renderer/Visualize scene treatments, Physics-backed corridor feasibility and construction realization, persistent sessions, whole-order cancellation, and general fleet coordination remain pending. NuGet publication and live Pages deployment remain separately gated.

## 01 — What should a visitor encounter?

A visitor enters a living industrial network—not a generic dashboard or README. A mine feeds resource loads to a dump; transfer vehicles move cargo to freight; a train carries it to a refinery; refined materials reach a warehouse. The player designs constrained routes, customizes battery-powered vehicles, and expands the network with bridges and facilities.

The high-level construction-and-logistics simulation direction is owner-established. An initial headless slice now implements registered coordinate/layer nodes, geometric track crossings, battery and cargo constraints, typed facility inventories, transfers, recipe conversion, bridge-required upper crossings, bridge-work gating, and an event trace. Prior exact-head workflow run [#9](https://github.com/TrentBest/ConstructorBots/actions/runs/47719414954) built the earlier .NET 10 baseline with 0 warnings/errors and 18 assertions. Pages run [#65](https://github.com/TrentBest/ConstructorBots/actions/runs/47721857274) at `749ae5e432e8f515c073343409bb675d2647adf5` passed the same .NET 10 harness with 27 assertions, generated 25 events and 2 refined alloy at the warehouse, and uploaded the topology-aware artifact. Dedicated Simulation run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47721856822) also passed at that exact SHA with 0 warnings/errors and 27 assertions. A source-derived SVG topology map was added to the site and highlights the lowest-energy open route from the scenario report; Pages run [#78](https://github.com/TrentBest/ConstructorBots/actions/runs/47722606430) validated and uploaded that artifact at exact source `55207a1dfc86a504743078bd34e096bb3e13051c`; deployment was skipped. The broader playable world remains outstanding. The new corridor visual-review fixture is a separate deterministic five-node/four-segment semantic input with four owner-defined state samples, dirt/pavement classes, and a registered at-grade junction. The Pages panel exposes its state key, one tick-stepped junction occupancy snapshot (one vehicle in the conflict zone while an opposing request waits), and identical-topology comparison targets; Renderer/Visualize captures remain pending. It does not claim continuous positions along road spans, road geometry rendering, a Physics survey, or a playable yard.

The current [site](../site/index.html) is a six-screen, full-viewport orientation experience with a read-only scenario projection generated by the .NET 10 harness during Pages build. Its six stations follow mine/extraction, route/battery, transfer/freight, refine/store, bridge/expand, and treasury/project finance. All six browser-side station descriptions and the network artwork are conceptual. A separate source-derived panel displays node coordinates/layers, segment endpoints/layers/bridge state, a generated SVG topology map with the minimum-energy open route highlighted, all facility inventories, each vehicle's role/tools/node/battery/cargo state, the full event trace from the actual deterministic scenario run, and a separate Economy-backed finance panel with treasury/project balances, approved budget, supplier transfers, and operation receipts. Financial postings are explicitly distinct from physical inventory. Pages run [#156](https://github.com/TrentBest/ConstructorBots/actions/runs/47754976234) validated and uploaded the refreshed six-station artifact at exact site source `4de25b485fceae8253ed71a848d941e7c4fbc72e`; deployment was skipped. Pages #163 validated the follow-on finance evidence-card refresh at exact source `ac59d8f3167ca89ed138da0e9b3833a23db010f4`; Pages #195 subsequently revalidated and uploaded the refreshed Execution artifact at exact source `532e902786f35b876005a4bf8ff3d05562098a73`.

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

**Current:** responsive six-screen, full-viewport kiosk experience with CSS industrial artwork and a six-station browser-side conceptual explorer. The visitor moves between Arrival, Domain, Network, Evidence, and Invitation screens using the top navigation, keyboard arrows, or contextual links; the page itself does not scroll. The Network screen loads a read-only JSON projection generated by running the deterministic logistics, construction, mine-road, and Economy-backed treasury fixture during the Pages build. It is silent-first, has no autoplay audio, provides skip-to-content and replay-introduction controls, keeps station controls keyboard-operable, respects reduced motion, and displays the shared 👐 JAZZ HANDS return link to StoryBuilder. The source-derived panel exposes physical inventories and vehicle state alongside separate financial metrics, approved project budget, allocation, supplier transfers, and operation receipts. Financial receipts are never presented as proof of physical fulfilment. The browser reads Pages build provenance and the generated scenario report from the validated artifact.

**Implemented headlessly:** registered spatial nodes, integer coordinates, discrete vertical layers, straight track edges, same-layer crossing rejection, bridge-required upper-layer crossings, deterministic minimum-energy route planning over open segments, constrained segment traversal, movement energy, typed cargo/inventory, co-located loading/unloading, recipe conversion, bridge material/work gating, and deterministic event ordering. Simulation run [#27](https://github.com/TrentBest/ConstructorBots/actions/runs/47722519568) passed the route-planning candidate at exact source `dd72aaadf22ef60f8173f44d161f5039c6498b2d`: .NET 10, 0 warnings/errors, and 31 assertions covering minimum-energy selection, deterministic tie-breaking, and closed-bridge exclusion/reopening. The SVG map/route-highlight artifact passed Pages run [#78](https://github.com/TrentBest/ConstructorBots/actions/runs/47722606430); deployment was skipped.

**Implemented design contract:** arbitrary design archetypes, spatial footprints, named ports, planned connectivity, footprint-conflict reporting without rejecting placements, safe element revision, selective disconnection/removal, dependent-link cleanup, and JSON persistence under `constructorbots.design-plan.v1`. This preserves plans independently of present-day construction capability. It is not yet a full world save or a construction queue.

**Implemented headlessly:** factory-backed manufacture of typed construction bots, cranes, and concrete trucks; physical delivery over operational tracks; site-specific machinery/material manifests; approval-gated projects; exclusive crew reservations with release at completion; finite scenario-defined resource sources; bounded replay-safe delivery orders; staged controlled-junction passage; assigned-hauler mine-road lanes; and project-backed mine-road paving. The approved-project delivery fixture supplies the exact BridgeKit manifest, completes crane-gated paving, assigns an eligible hauler, and performs a subsequent ore delivery. **Not yet implemented:** persistent construction projects across process restart, technology/prerequisite evaluation, automated factory queues, detailed chassis/tool/work-rate capabilities, arbitrary design-archetype realization, general track/infrastructure realization, Physics-derived deposit composition/grade and research recovery, general autonomous route assignment and multi-vehicle dispatch, network-wide traffic/occupancy beyond the bounded registered-junction controller, charging, timed production, full constructor customization, playable RTS presentation, or a 3D scene. A narrow explicit `RealizeFacility` operation now creates one typed facility after a project's work completes. Simulation #100 and Pages #213 passed at exact source `f7994c664238eb8f0a440dd23927c6606cd75278`; deployment was skipped. Basic MiningDrill and CargoHandling eligibility is implemented and tested. The browser projection is a build-time snapshot, not a live simulation or user-controlled game. The browser station explorer and industrial artwork remain conceptual; the separate scenario panel is a build-time, read-only projection of the deterministic harness. Its source-derived map now distinguishes operational tracks from unrealized planned structures and intended links, including a retained footprint conflict.

The design-intent model now exposes a monotonic plan revision: successful edits advance it, rejected/no-op edits do not, JSON persistence restores it, and the build-time scenario projection reports it. This revision is strictly an edit-sequence marker, not terrain/world revision or construction approval. The current verified candidate now spans persistent design intent, factory-manufactured construction crews delivered over operational tracks, exclusive project crew reservations with release on completion, site-specific machinery/material gating, finite mine stock, free dirt access, funded pavement upgrades, and explicit discrete tick progression through outbound travel, receiver unload, and return. A blocked unload preserves the occupied trip and cargo for retry. The next implementation milestone is to generalize beyond the bounded fixture: traffic arbitration/occupancy scheduling, road geometry/terrain, richer chassis and tool capability contracts, and persistent world/project state. A deterministic shared-tick coordinator now advances every active lane once per logical tick in stable lane-ID order; it does not model simultaneous execution, collision avoidance, road reservations, or shared receiver-capacity arbitration. The initial design-plan tests passed in Simulation run [#33](https://github.com/TrentBest/ConstructorBots/actions/runs/47726129271) at exact source `5cf8ad1af233352875a1185296cd65bd8ea21ae2`: 37 assertions. The expanded design-iteration candidate passed Simulation run [#35](https://github.com/TrentBest/ConstructorBots/actions/runs/47726314657) and Pages run [#86](https://github.com/TrentBest/ConstructorBots/actions/runs/47726315025) at exact source `25df45abe2151a5503fa95d2f948212da14d56cd`: .NET 10, 0 warnings/errors, 42 assertions, and a successful refreshed artifact upload; deployment was skipped. The current report is generated from the executable harness; it must remain a read-only projection and never become a second source of game truth.

Any later cinematic should have a purposeful 20–45 second introduction with five beats:
- **Threshold:** enter the industrial network.
- **Reveal:** expose the mine-to-warehouse logistics challenge.
- **Demonstration:** show a real, bounded material transfer.
- **Identity:** name ConstructorBots and state its verified responsibility.
- **Invitation:** hand route planning to the visitor.

Retain Skip and Replay, silent-first comprehension, no autoplay audio, reduced motion, keyboard/touch access, responsive layout, and a persistent route to status/evidence. A cinematic is not proof of the depicted capability.

## 05 — Evidence, continuity, and next step

The static site source and machine-readable destination declaration live in `site/`. The workflow at `.github/workflows/pages-build.yml` watches site, simulation source, and test changes; it validates the static experience, runs the deterministic scenario harness, stamps `build.json` and `sourceRevision`, packages the generated `scenario.json`, and uploads a GitHub Pages artifact. Its separate manual deployment job calls CiAi's pinned reusable deployer and runs only when an owner dispatches with `deploy: true`; ordinary pushes do not publish.

A successful artifact build, explicit deployment dispatch, any configured GitHub Pages environment approval, and live public-route verification are separate facts. No deployment is authorized by this work.

StoryBuilder owns shared narrative grammar and roster coordination. ConstructorBots owns this experience's implementation, tests, Pages source/workflow, accessibility behavior, and technical claims.

**Publication gate:** build and artifact validation may be prepared and verified. Deployment and public-route verification require their own evidence; deployment remains an explicit owner-controlled action.


## 06 — Construction logistics: the site is the destination

The first construction-system contract is now source-backed. A player selects a design element and creates a project with a target site, required work, material manifest, and machinery manifest. Construction factories manufacture typed construction bots, cranes, and concrete trucks from explicit inventory recipes. Manufactured vehicles appear at the factory's node and must be transported over the actual operational network; a unit at the factory cannot satisfy a remote site's requirements. The site counts only the required machine kinds physically present at its own node. A scenario uses 1 construction bot, 2 cranes, and 6 concrete trucks to make this visible. Once the entire crew manifest and site material stock are ready, the project reserves distinct machines in deterministic ID order. An unfinished project cannot share those machines with another project; completion releases them. Missing machinery/materials leave the project waiting; the selected design remains untouched.

The current contract is intentionally honest about its edge: work reaches `WorkComplete`, then `RealizeFacility` can explicitly materialize one typed facility at the project site. It is not a generic mapping from arbitrary design archetypes and does not yet realize track segments or other infrastructure. Persistent project serialization, technology/prerequisites, automated factory queues, specialized machine work rates, and full chassis/tool capabilities remain future work. The exact-head Simulation #100 / Pages #213 verification includes the facility realization assertions and the expanded map-session scenario. Simulation run [#66](https://github.com/TrentBest/ConstructorBots/actions/runs/47749246678) passed 81 assertions at exact source `4648c1fe9fd9076011d425c0677122082e75c55e`, including cross-project crew exclusivity, stall/resume, and release-on-completion. Pages run [#154](https://github.com/TrentBest/ConstructorBots/actions/runs/47754550802) validated the updated construction and treasury projections; deployment was skipped.


## 07 — The first road is free; throughput is not

The first mine-road demonstration now has a source-backed headless contract. A finite mine is connected to an explicit transfer point with a dirt service lane that costs zero materials and zero construction work. One assigned mining hauler services the lane, extracts only up to the configured mine rate and its own/road/receiver limits, unloads at the named transfer point, and returns. Paving is a material-funded work project: while upgrading, the lane is unavailable; after completion, the road adopts a scenario-supplied higher gross-weight/payload envelope and faster travel duration. It does not raise the mine's extraction rate.

The current fixture's visible story is simple: a 100-unit deposit at 30 units per cycle yields only 8 units over starter dirt access; after investing in pavement, the same mine can deliver 30 per trip in half the reported round-trip duration, with the final load clamped to remaining stock. The source-derived projection shows each delivery, remaining stock, road limits, transfer inventory, and the final vehicle location.

The lane now advances in explicit discrete ticks through outbound travel, receiver unload, and return. DeliverCycle is only a convenience wrapper over that tick-stepped contract. Do not present it as real-time traffic: there is no simultaneous lane scheduler, intermediate road geometry, terrain model, full chassis/wheel taxonomy, or Physics-derived deposit model yet. Simulation run [#60](https://github.com/TrentBest/ConstructorBots/actions/runs/47737912776) passed 77 assertions at exact source `73ac4d9f05611821b28782382a422370e093b99a`, with .NET 10 and zero warnings/errors. The tests prove tick-stepped outbound/return travel, unload at the named receiver, exclusive lane use, retryable blocked unload, road gross limits, vehicle cargo limits, receiver throughput, and failure atomicity. Pages run [#127](https://github.com/TrentBest/ConstructorBots/actions/runs/47737947427) validated and uploaded the event-rich mine-road projection at exact Pages source `09a2276c28d045f49f3c56f717be55609c79edb4`; deployment was skipped. Simulation verification, artifact validation, and live deployment remain distinct evidence states.

## 08 — Background story and canon handoff

The proposed visitor narrative is [The Quiet Inheritance](LOST_AGE_BACKGROUND_STORY_PROPOSAL.md). It gives the industrial network a reason to matter: the new arrivals inherit the remains of a vast but silent construction civilization, not a working empire. Their first achievement is to make a finite, inspectable mine-to-warehouse chain function; later expansion is earned through design, supply, manufacture, delivery, and work.

The story introduces the unresolved **Quiet**, map-specific ancient constructor lineages, and the idea that the player designs a future the present world cannot yet afford to build. The opening transmission is proposed fiction. Lost-age identity, chronology, cultural signatures, abandonment, and specific ancient lineages remain subject to StoryBuilder review. No story element asserts that ancient constructors, restoration gameplay, or a playable world currently exist.

StoryBuilder owns shared canon and continuity. ConstructorBots owns map rosters, discovery/restoration mechanics, special-item effects, simulation state, and all technical claims. See [StoryBuilder coordination issue #30](https://github.com/TrentBest/StoryBuilder/issues/30) and [ConstructorBots issue #3](https://github.com/TrentBest/ConstructorBots/issues/3).


## 06 — Economy-backed project finance station

The sixth station explains the boundary between funding and fulfilment. Economy supplies typed fictional currency and journal-backed ledger receipts; ConstructorBots supplies game authorization, project-budget policy, physical inventory, logistics, and construction. The source-derived finance panel reports a deterministic 500-credit starting capitalization, 300-credit remaining treasury, 200-credit approved/funded project allocation, 125-credit project balance after a 75-credit supplier transfer, and five ledger entries. The operation receipt list is inspectable. This is a process-local fictional ledger, not real-money settlement or proof that goods were delivered.

Simulation runs [#72](https://github.com/TrentBest/ConstructorBots/actions/runs/47754139259) and [#73](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351549) passed the adapter fixture. Pages run [#147](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351831) validated the financial projection, and [#154](https://github.com/TrentBest/ConstructorBots/actions/runs/47754550802) validated the final six-station experience at exact site source `38141430dc2d6d15e4546e0ecfacf4380fbec05a`; deployment was skipped.
## 09 — Cargo is the unit of logistics

The source-derived scenario now exposes physical cargo handoffs as inspectable evidence alongside facility stock, vehicle cargo, and the Economy ledger. A shared immutable manifest can carry multiple resource kinds in one batch. Each completed handoff records the carrier, typed source and destination endpoints, resource quantities, and a deterministic receipt ID. Facility/vehicle batch transfers preflight the entire manifest, so a missing resource or capacity failure cannot partially move the earlier lines. The mine-road service path records both extraction onto the hauler and receiver unload through the same receipt vocabulary.

This is a deliberate narrative distinction: the finance panel answers who was paid; the cargo panel answers what physically changed location. Neither substitutes for the other. The contract does not yet represent shipment orders, route reservations, final-delivery promises, or intermodal transfer facilities. Dedicated Simulation #86 passed at exact source `807e99893ec2a1139424752a44e4d9171af78786` (.NET 10 build, 0 warnings/errors). Pages #191 passed the workflow's eight-core/ten-road receipt assertions and uploaded the cargo-ledger artifact at exact source `232569c945481563c05e2f3125bc554f0cac31a5`; deployment was skipped.

## 10 — World Foundry: design intent implemented; physical evaluation pending

The first player-authored corridor contract is implemented: a road or rail `CorridorAlignment` preserves stable identity, distinct endpoint ports, ordered integer gameplay-coordinate waypoints, immutable successor revisions, optimistic stale-write rejection, and a `WorldSnapshotReference` declaring world/region/snapshot identity, coordinate frame, length-unit identity, elevation datum, positive vertical axis, and world revision. Each revision derives deterministic `CorridorDesignSegment` records between adjacent waypoints; their IDs are revision-scoped and expose ordered endpoint indices without implying physical length or grade. The deterministic Pages scenario emits this record and renders it as a dashed World Foundry overlay with an explicit **DESIGN INTENT ONLY — TERRAIN NOT EVALUATED — NOT BUILDABLE** classification. This is a design fixture, not live player input, a survey, or a playable road-building tool.

The next intended world-building sequence remains: inspect a finite deposit, place an extraction-facility blueprint, evaluate a proposed road/rail corridor against authoritative terrain and crossings, construct required grading/bridge/facility work, then commission an operational route. Physics owns physical measurements and terrain/material/water facts; ConstructorBots owns game policy, project authorization, material/work requirements, and operational eligibility. Physics issue [#57](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/57) is the producer-contract coordination point. Its current foundations do not yet expose the unified, versioned corridor evidence response required by [the local integration contract](PHYSICS_CORRIDOR_INTEGRATION_CONTRACT.md), so no adapter or feasibility result is claimed. CreatorNetwork issue [#7](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/issues/7) governs future publication/provenance boundaries for finalized media.

The visual language can become cinematic—terrain flyover, survey coverage, alignment overlay, bridge assembly, facility commissioning—but all world geometry and progress indicators must be derived from tested source artifacts. Any valley, river, bridge structure, extraction footprint, chassis/part mesh, or cinematic asset not yet backed by implemented and validated mechanics must remain labeled conceptual.

**Route-editor prerequisite:** the current segment IDs are revision-scoped and regenerate after every edit; they do not preserve logical identity for unchanged spans. Before the three empty level-16 slots become a player-operated drag-to-connect / click-drag-bend editor, ConstructorBots must add stable logical segment identity, explicit split/merge lineage, optimistic-revision-bound topology commands, and deterministic receipts/tests. The slots remain empty design affordances until the simulation supports those operations; visitor choreography must not fake an active editor.



## 11 — Persistent maps, ancient constructors, and the continuing war

The owner-established game direction now includes a persistent catalogue of maps. Players may switch among available maps; each inactive map pauses with its structures, inventory, vehicles, projects, opponents, discoveries, and ancient machines intact. Maps may be initially available, progression-unlocked, or optionally offered behind a small purchase. Map access is not permission to erase or relocate progress. The precise catalogue, unlock, and purchase rules remain open.

Ancient constructors are core world content distributed across maps. Each map has its own roster and discovery sites; some machines are map-unique and cannot function on other maps. Restoration is intended to consume explicit materials, work, and prerequisites. Ancient wonders can provide meaningful, inspectable improvements to declared aspects of an empire, with map-local versus empire-wide effect scope made explicit.

The world also carries an ongoing war between two factions whose conflict has persisted for millennia. StoryBuilder is asked to establish shared faction history, names, cultural/engineering signatures, and contested historical records. ConstructorBots owns all simulation, faction behavior, map state, restoration, item effects, and reward mechanics.

**Partially implemented:** WorldMapCatalog registers stable map identities with independent in-memory Simulation instances, supports starting/progression/optional-purchase access modes, records progression or externally verified entitlement evidence, retains each map's in-process state across switches, and rejects commands addressed to inactive maps. This is session-level retention, not durable persistence.

**Not implemented:** durable multi-map saves, process-restart persistence, a general simulation clock and offline pause/resume, active faction-war simulation, ancient wonders and wonder-derived empire modifiers, and a playable discovery/restoration experience. See [Persistent Worlds, Ancient Constructors, and the Long War](PERSISTENT_WORLDS_AND_ANCIENT_WONDERS.md) and [issue #3](https://github.com/TrentBest/ConstructorBots/issues/3).


## 12 — First ancient-constructor restoration contract

A first headless implementation slice now exists in `src/ConstructorBots.Simulation/AncientConstructors.cs`. Each registry is bound to one stable map ID; definitions declare map, faction, lineage, node, restoration facility, explicit material manifest, required work, and a capability identifier. Discovery is idempotent. Restoration fails closed if the complete material manifest is unavailable, commits materials once, retains partial work, and emits one completion/capability event. The capability is recorded as an unlock identifier only; no empire modifier is applied yet.

The new executable assertions are in `tests/ConstructorBots.Simulation.Tests/Program.cs`. Exact-head Simulation run [#92](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328454) passed at `a845988c33b3b6fdda2ece8bcc1b703bb28ba194` (.NET 10, 0 warnings/errors). Pages run [#202](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328837) passed the static experience and deterministic scenario, then uploaded the `github-pages` artifact at the same exact source. Deployment was skipped.

**Still not implemented:** durable map save/restore, process-restart persistence, a general simulation clock and offline pause/resume, faction-war simulation, ancient-wonder effect resolution, cross-map capability rules beyond registry map identity, and a playable discovery/restoration experience. The initial in-memory map catalog, map switching, progression access, and externally verified purchase-entitlement gates are now implemented and tested. Simulation #97 passed the .NET 10 build and full deterministic harness at exact source 9f1ba48683f9a5b7e41217be8ac078fdf6a323cf; Pages #209 verified the same source and uploaded its artifact. Pages #212 validated the initial refreshed Execution experience. Simulation #101 passed at exact source 1c5812b28b6cbf9e5b52a909ada910f6142f0c7a; Pages #218 passed at exact source fd4a496cf5effe9b6e061686dd39a444a9d364c3, validated the source-derived three-map session projection and its access/inventory assertions, and uploaded the github-pages artifact. Deployment was skipped. Both deployment jobs were skipped. See [Persistent Worlds and Ancient Wonders](PERSISTENT_WORLDS_AND_ANCIENT_WONDERS.md).


## Map-session implementation update — 2026-12-07

WorldMapCatalog now owns stable map identities and independent in-memory Simulation instances. It distinguishes starting, progression-gated, and optional-purchase maps; records explicit progression or externally verified entitlement evidence; and exposes RunActive / RunMap command boundaries that reject commands addressed to inactive maps. Switching maps retains each map's in-process simulation object and assets. This is not durable persistence across process restarts and does not yet implement a general world clock or offline pause/resume.

Simulation #97 and Pages #209 passed at exact source 9f1ba48683f9a5b7e41217be8ac078fdf6a323cf. Simulation completed the .NET 10 build and assertion harness; Pages reran the harness, validated the map-session source/test gates, and uploaded the artifact. Deployment was skipped. See [Persistent Worlds and Ancient Wonders](PERSISTENT_WORLDS_AND_ANCIENT_WONDERS.md) for the authoritative design and implementation boundary.


## 13 — Typed destinations: pallet before warehouse

The simulation now has explicit pallet and warehouse destination identities. A pallet can be reached by a dirt or paved lane; a warehouse requires paved access. Each destination has a finite, scenario-declared aggregate storage capacity across resource kinds. Capacity checks are preflight-only and leave inventory unchanged when rejected.

This is now an executable mine-to-destination contract, not yet a complete playable industrial network. MineRoadSystem binds lanes to typed destinations, rejects dirt access to warehouses before extraction, and checks finite aggregate storage before extraction and again at unload. Simulation #116 passed the .NET 10 build and deterministic assertion harness; Pages #236 reran the scenario, validated and uploaded the artifact at exact source `3b4d95bbb463b5935ffd1aa91f0a8972cce758dc`. Deployment was skipped and remains owner-controlled. In-place pallet-to-warehouse upgrades, warehouse-to-depot/shipyard/spaceport distribution, traffic arbitration/occupancy scheduling, and a destination-specific Pages visualization remain unimplemented.


## Pallet upgrade evidence — 2026-12-07

The source now implements an in-place pallet-to-warehouse lifecycle. A pallet needs a connected service lane; all lanes serving it must be paved and idle before upgrade begins. The upgrade consumes its configured material, tracks integer work, and does not change facility type during partial progress. Completion preserves facility ID, destination ID, node, and existing stock while changing the type to Warehouse, enforcing paved-only access, and applying the configured aggregate storage capacity. The harness also verifies that a too-small warehouse capacity or unpaved lane is rejected before material is consumed, and that delivery is paused during upgrade work without changing mine stock or vehicle cargo.

Simulation [#125](https://github.com/TrentBest/ConstructorBots/actions/runs/47933888378) passed at exact source `003aae7dfb6f37cf14358ed58e6222ed639bd287`; Pages [#245](https://github.com/TrentBest/ConstructorBots/actions/runs/47933889465) validated and uploaded the artifact at that source. Deployment was skipped. The current artifact has not yet gained a dedicated source-derived pallet-upgrade panel; this is the next presentation increment. Multi-hop distribution and player-authored geometric roads remain unimplemented.


## Mine capacity is earned, not declared

The source-derived mine-road snapshot now reports the mine's derived level and each service lane's operational state. A lane contributes to level only after its paved upgrade is complete and an eligible hauler is assigned; every additional lane needs its own vehicle. This keeps the visitor evidence honest: a paved but unstaffed lane is visible infrastructure, not active extraction capacity. The Pages workflow asserts the two-lane/two-hauler fixture before packaging the artifact. This remains a deterministic read-only scenario projection, not live gameplay or a traffic simulation.

## Construction projects now build mine-road pavement

Mine-road paving can now use the same construction-project contract as other built infrastructure. A lane is bound to a construction project staged at its mine endpoint; the project must supply its own manufactured equipment, exclusive crew, site material manifest, and work. The lane remains dirt during partial progress and changes to pavement only when the project reports work complete. Simulation [#130](https://github.com/TrentBest/ConstructorBots/actions/runs/47936196469) passed the .NET 10 build and deterministic assertions at exact tested source `b0adc09cd881d3adf2fccfc4887529dc459cd261`; Pages [#253](https://github.com/TrentBest/ConstructorBots/actions/runs/47936196890) passed projection validation and uploaded the artifact from that same test source; deployment was skipped. This is a source-level integration, not a geometric road editor: the adapter does not create corridor shapes or terrain validation. A separate, bounded at-grade right-of-way controller is now implemented; it does not provide concurrent multi-junction traffic.


### Finite fleet, visible work queues

The construction yard's mine-road scenario now tests a real contention story: two lane projects request the same single manufactured crane. One project reserves the crane and advances; the other remains visibly waiting for equipment. The first lane becomes paved only at its own `WorkComplete` state, after which the released crane can be reserved by the waiting project. The second lane remains dirt until its separate project completes. The visitor projection must describe this as source-derived simulation evidence, not a live dispatch simulation. The Construction Yard currently renders a separate historical contention snapshot (a foundry project holding nine machines while a competing crane project waits); it does not yet render this mine-road-specific two-lane sequence end-to-end. The exact-source Pages artifact validation/upload passed in [#254](https://github.com/TrentBest/ConstructorBots/actions/runs/47936907769) at `c32ba77ae3239efb7a27d7e4d49a5f202169b0ec`; the deterministic regression passed in Simulation [#131](https://github.com/TrentBest/ConstructorBots/actions/runs/47936906422). Deployment was skipped.


## Blueprint-to-project boundary

The visitor scenario's construction project evidence now distinguishes the current editable design plan from the immutable design snapshot captured by a project at creation. The snapshot includes archetype, footprint, coordinates, and ports; the captured plan revision is shown as provenance. Later plan edits do not rewrite the project's construction intent. This is a deterministic source-derived projection, not a live approval command surface, live construction visualization, or Physics validation result.


## Construction approval as a visible evidence state

The Execution yard distinguishes an unapproved project from an approved project, work in progress, and completed work. The visitor projection shows whether approval exists and the exact captured plan revision it covers. This is a source-derived status from the deterministic scenario, not a live construction command surface. Approval means the project snapshot was explicitly authorized by the simulation caller; it does not claim Physics validation, terrain clearance, structural safety, or automatic reconciliation with later blueprint edits.


The project-backed mine-road adapter also refuses to bind an unapproved project, preserving the distinction between planned infrastructure and an approved project waiting for resources. The source-derived projection includes the construction approval event so visitors can inspect the audit trail as well as the current state.

## Construction Yard — finite-fleet contention

The source-derived Construction Yard panel now exposes a historical contention snapshot from the deterministic scenario: the foundry project exclusively reserves nine delivered machines while a competing crane project waits in `WaitingForEquipment` with zero machines assigned. The panel lists the reserved machine IDs and both project identities. It is deliberately distinct from the final project state, where completion releases the crew and the waiting project subsequently reuses it. Simulation [#144](https://github.com/TrentBest/ConstructorBots/actions/runs/47940940402) passed; Pages [#277](https://github.com/TrentBest/ConstructorBots/actions/runs/47940971320) validated and uploaded the artifact. This is inspectable deterministic evidence, not a playable dispatch interface or live simulation.


## World Foundry — corridor design evidence

The visitor experience may now show a player-authored road/rail alignment as an ordered, revisioned design artifact pinned to an explicit world snapshot and coordinate convention. The alignment is not a surveyed or validated route: until Physics supplies a supported measurement contract, terrain fit, slope, cut/fill, obstacle, water-crossing, and clearance states must be shown as **not yet evaluated**, not green or buildable. The geometry can be visually distinguished as design intent, while future construction states remain separate.

## World Foundry — corridor design is now inspectable

The Execution Yard now includes a source-derived World Foundry panel and dashed topology overlay for a constructed CorridorAlignment. Visitors can inspect its ordered waypoints, revision-scoped segment IDs and adjacency, road mode, endpoint ports, corridor revision, and exact world/region/snapshot and coordinate conventions. The panel distinguishes this deterministic design fixture from operational infrastructure with an explicit **DESIGN INTENT ONLY / TERRAIN NOT EVALUATED / NOT BUILDABLE** state. The Pages workflow validates the exact metadata and waypoint sequence before artifact packaging. No terrain measurements, slope/earthworks analysis, water or obstacle crossing verdict, or construction realization is claimed; those remain future Physics-bound capabilities.


## World Foundry corridor — evidence and ownership boundary

The current Pages experience now renders a source-derived, dashed corridor design fixture with ordered waypoints, endpoint ports, revision, and exact world/region/snapshot plus coordinate-frame, unit, datum, and vertical-axis metadata. The visitor state is explicitly **DESIGN INTENT ONLY — TERRAIN NOT EVALUATED — NOT BUILDABLE**. Simulation [#147](https://github.com/TrentBest/ConstructorBots/actions/runs/47942076443) passed the immutable corridor and snapshot-binding regression at exact source `07df69bed7135dad24156c418634f1cde12dba98`; Pages [#284](https://github.com/TrentBest/ConstructorBots/actions/runs/47942799540) passed validation, ran the deterministic scenario projection, and uploaded the artifact at exact source `935daa88eb9ec2c5f6d17442417234fe619ea188`. Deployment was skipped. The Physics corridor integration contract is now documented as an acceptance gate, not an implemented adapter: Physics must provide versioned, spatially explicit, coverage-aware evidence before ConstructorBots can evaluate feasibility. See [Physics corridor integration contract](PHYSICS_CORRIDOR_INTEGRATION_CONTRACT.md).


## 05 — Living field manual

The Pages experience now includes a dedicated Field Manual screen that turns implemented source contracts into an operator-facing capability catalogue. It covers construction units and project crew reservations, factory/facility roles and inventory transformation, finite mine stock and service-lane constraints, independent map sessions and ancient-constructor restoration, player-authored design/corridor intent, and the current terrain interaction boundary.

The terrain selector deliberately separates three player-facing route philosophies:
- **Surface:** existing track network and mine-road foundations; not terrain-following geometry.
- **Elevated:** existing discrete track layers and bridge-work gating; not grade, clearance, support, or terrain validation.
- **Underground:** future player-directed volumetric excavation/tunnel gameplay; not implemented in ConstructorBots. Physics owns authoritative terrain/volume capabilities and must supply a stable evidence contract before ConstructorBots consumes them.

The manual is source-linked and labels current implementation, partial foundations, and future work separately. It is an inspectable guide, not a live editor or playable terrain viewer.

## Time-only worksite reconfiguration

The Field Manual now explains the first layout reconfiguration contract. Any authored design element can be moved through an explicit work project. The source footprint remains in place while work is partial; the new coordinates apply only at completion. The move consumes declared work and no material manifest. A stale source edit marks the project terminally stale without consuming work, allowing a corrected move to be planned; overlapping footprints remain visible for the player to inspect.

Operational site movement is now implemented separately from authored design moves. The source-derived exhibit shows a pallet facility and construction foundry moving between registered nodes through work-only projects. Facility inventory and factory stock stay attached; connected mine-road receiver nodes update with the facility; factory production and facility operations are blocked during work; vehicles remain at their original nodes. This is deterministic simulation evidence, not a rendered animation or live player save. Mines/deposits and corridor geometry remain out of scope.


## Fleet Dispatch — finite crew, two independent lanes

The deterministic Pages scenario now includes a separate mine-road contention exhibit generated from the same assertions that exercise project-backed paving. Two approved lane projects require the same single manufactured crane. The exhibit records three checkpoints: project A reserves the crane while project B waits and both lanes remain dirt; A completes, releases the crane, and B receives it while only lane A becomes paved; B then completes and only then does lane B become paved. The exhibit is explicitly labeled as a deterministic test record, not live dispatch telemetry.

This is a narrow proof of exclusive equipment reservation, release/reuse, and project-bound surface transitions. It does not imply autonomous dispatch policy, a traffic scheduler, concurrent vehicle movement, specialized machine productivity, or live multiplayer state. The original Construction Yard foundry-versus-crane snapshot remains a distinct fixture and is not conflated with this mine-road two-lane sequence.


Latest Fleet Dispatch increment: Simulation [#156](https://github.com/TrentBest/ConstructorBots/actions/runs/47955878497) passed the .NET 10 build and deterministic domain assertions at exact source `0886dac60c9391d40f70655243046223170adf1e`. Pages [#307](https://github.com/TrentBest/ConstructorBots/actions/runs/47956113986) validated the three mine-road contention checkpoints, generated the source-derived projection, and uploaded the `github-pages` artifact at exact source `1772086abb55ebfe68650ff3fff202e99d49b48e` (artifact digest `sha256:c8dcca5c5889cdf1e8983a1d7d8a9735d4b662094be4069dc07bdcb980ad9bf3`). The publication gate and deploy jobs were skipped; no live Pages deployment is claimed.


Simulation [#47956986414](https://github.com/TrentBest/ConstructorBots/actions/runs/47956986414) passed the work-only reconfiguration assertions at exact source `54d79df85f4c25d0e211c84d740b925f785a65d0`. Pages [#47956987249](https://github.com/TrentBest/ConstructorBots/actions/runs/47956987249) validated the planned / partial / completed exhibit and uploaded artifact `16121079704`; deployment was skipped.


## Mine-road receiver reconfiguration

The source-derived Network inspector now includes a deterministic three-stage mine-road endpoint rebuild: existing receiver, partial work with the old endpoint retained, and completion with a new registered pallet receiver bound. The operation is work-only; no materials, factory stock, or crew are consumed. Active trips and assigned haulers block the operation. The exhibit explicitly limits the claim to the service-lane endpoint: it is not a rendered road geometry edit, terrain/grade validation, traffic scheduler, or relocation of the receiver facility itself. Simulation [#47957995914](https://github.com/TrentBest/ConstructorBots/actions/runs/47957995914) passed the .NET 10 assertions; Pages [#47958216062](https://github.com/TrentBest/ConstructorBots/actions/runs/47958216062) validated and uploaded artifact `16122810489`. Deployment was skipped.


## Operational pallet, warehouse, and factory movement

The Field Manual now distinguishes authored design moves from actual operational asset relocation. A pallet/warehouse facility can move to another registered node while preserving its inventory and typed destination identity; connected mine-road receiver lanes are closed during work and rebound at completion. Construction factories move through the same time-only rule while manufacture is blocked and factory stock remains attached. Vehicles are not teleported. The exhibit is generated from deterministic simulation assertions and clearly labels the work-only cost model and the remaining mine/deposit/corridor-geometry boundary. Declared work units are the current time-cost proxy, not a wall-clock duration or global tick conversion.


Operational relocation verification: Simulation [#47961897161](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897161) passed the .NET 10 assertions at exact source `b9d5fa949bc459edd63f49868a843eedffa7f006`, including stationary-vehicle and no-material checks; Pages [#47961897491](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897491) validated the Field Manual and source-derived pallet/warehouse/foundry stages and uploaded artifact `16124236010` (SHA-256 `cdb0f19d8a12446be36a7235b14eb68df263022683115a11c00f21f499a6e26c`). Deployment was skipped.


## Shared-tick mine-lane coordination — 2026-12-08

`MineRoadSystem.AdvanceAllLanes(ticks)` provides a deterministic coordinator over independent service lanes. For each logical tick it snapshots active lane IDs in ordinal order and advances each lane exactly once; it returns deliveries completed during the call in stable lane order. Regression assertions exercise two finite haulers on separate lanes and typed pallet receivers, verifying independent outbound delivery, correct receiver handoff, return trips, deterministic completion ordering, cargo conservation, and rejection of non-positive tick counts. Simulation [#180](https://github.com/TrentBest/ConstructorBots/actions/runs/47967837110) passed at exact source `d054c59b569074aa465b7ae59ab4d26503bf039c`; Pages [#348](https://github.com/TrentBest/ConstructorBots/actions/runs/47967837334) validated and deployed the same source.

This is a shared logical-tick coordinator, not a full traffic system: lanes are advanced in deterministic sequence, not concurrently, and there is no collision detection, road occupancy/reservation model, traffic arbitration, or aggregate receiver-capacity scheduler. The Pages artifact remains a read-only projection of the deterministic scenario, not a live simulation.


## Storage progression visual — 2026-12-08

The Field Manual now visualizes the implemented pallet-to-warehouse progression with original SVG facility silhouettes and an upgrade tree. Its deterministic fixture shows the actual gate sequence: pave all serving lanes (1 BridgeKit / 2 work units), preserve existing stock (5 RawOre against a 10-unit pallet), reserve 2 RefinedAlloy, complete 3 work units, then realize a 20-unit warehouse with paved-only access. Deliveries remain paused during the upgrade; facility identity and inventory survive completion. These are fixture values, not global balance rules.

The panel explicitly says recurring upkeep, deterioration, repairs, and periodic maintenance are not implemented. The diagram is an authored static SVG artifact in the Pages experience, not yet a Renderer → Visualize three-view artifact. That handoff is tracked through Visualize issue [#40](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/40).


Storage progression publication: Pages [#47970365885](https://github.com/TrentBest/ConstructorBots/actions/runs/47970365885) passed static experience validation, ran the deterministic .NET 10 harness, uploaded the artifact, passed the exact development/master branch-pair gate, and completed the pinned CiAi deployment handoff at exact source `e34fa6d43ea5176d04972eeb9cb2f01cb04a4cfa`. The published visitor destination manifest includes the new storage beat. Live experience: https://trentbest.github.io/ConstructorBots/.

## 14 — At-grade right-of-way: controlled industrial crossing

The Execution visitor journey now includes a source-derived industrial-yard crossing. Two authored approach groups share one registered graph node. Vehicles request reservations; direction A receives the first grant, then B after full clearance, alternating while both queues are populated. FIFO ordering, empty-queue skipping, exclusive occupancy, multi-tick traversal, cancellation, and deterministic event replay are covered by the headless domain harness. Atomic movement cannot bypass the registered conflict zone.

Simulation [#196](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231395) passed at exact source `62f844811759e08dac0c369aca70bda4066051e5`. Pages [#371](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231676) validated, uploaded, and deployed the right-of-way station at exact candidate source `62f844811759e08dac0c369aca70bda4066051e5`.

The exhibit is a deterministic build-time fixture, not live traffic telemetry or a playable traffic simulation. The controller handles one exclusive conflict zone per registered junction; it does not provide turn-specific conflict matrices, network-wide traffic scheduling, collision detection outside the junction, lane changing, autonomous dispatch, multiplayer, or terrain-aware corridor realization.


## 09 — River crossing choice and owner-reviewed road art (partial implementation)

The next Execution yard vignette should make a consequential infrastructure decision visible: the player can choose a cheaper lift bridge that temporarily blocks a road/rail transit line for vessel passage, or pay more to rebuild the crossing permanently higher and avoid recurring stoppages. Bots wait safely while the lift bridge is raised; they resume only after the bridge is lowered and the line reopens. The lift-bridge span-drain, safe holding, and FIFO-release portion is now implemented and CI-verified as a synthetic gameplay fixture (Simulation #48014231842). The decision-only raised-rebuild choice and fixture cost comparison are now implemented; permanent raised-rebuild construction, connected shipping corridor, navigability, vessel motion, and Physics-backed clearance remain unimplemented. Do not portray the fixture as a live waterway.

Road art must be reviewed, not guessed. The same source-backed yard/corridor geometry should be shown in at least two visual treatments so the owner can compare road profile, surface, edge/shoulder treatment, junction shape, markings, bridge silhouette, and camera framing. Existing owner-established construction-state colors remain red (unapproved), orange (approved but unavailable), green (under construction), and solid (built); unmeasured dimensions are proposal-only. See [ConstructorBots #24](https://github.com/TrentBest/ConstructorBots/issues/24) and [Visualize #57](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/57). StoryBuilder should frame the choice without promoting a planned mechanic to canonized live behavior.

CreatorNetwork was inspected as a possible creative-center toolchain. Its current development documentation supports recorded-media upload, digest/length verification, and explicit publication through a loopback-only prototype; it does not document procedural modeling, mesh/material authoring, or renderer capture. The gap was reported to [CreatorNetwork #7](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/issues/7), respecting that repository's current feature-expansion pause. CreatorNetwork remains a candidate for reviewed media transport, not the rendering engine.


## Road and waterway proof — owner-directed next exhibit

The next infrastructure showcase is a source-backed road/corridor comparison, not a fabricated playable-world claim. Issue [#24](https://github.com/TrentBest/ConstructorBots/issues/24) defines the fixed fixture and review contract: planned/unapproved, approved-but-unavailable, under-construction, and built states; dirt versus paved access; junction/right-of-way; and camera scales that make geometry and declared surface class inspectable. Two visual treatments must use identical topology and source state so the owner can choose art direction without changing simulation semantics. Any unmeasured width, profile, markings, shoulder, or material appearance must be labeled as a proposal rather than simulation truth.

Issue [#23](https://github.com/TrentBest/ConstructorBots/issues/23) separately defines river-crossing gameplay: a lift bridge with deterministic traffic draining/holding/release, or a permanent raised rebuild with fixture-defined capital cost and declared vessel clearance. The lift-bridge traffic lifecycle is implemented as a synthetic gameplay fixture, but permanent raised-rebuild construction, connected shipping corridor, navigability, and measured clearance remain unimplemented. The decision-only named-fixture cost comparison is implemented and fails closed without verified route/clearance evidence. The waterway is a distinct shipping corridor, and Physics remains authoritative for versioned terrain/water measurements; unsupported navigability, clearance, or structural claims stay unknown.

**Ownership for the exhibit:** ConstructorBots supplies semantic state and source-derived fixtures; Renderer defines the observer-facing semantic representation; Visualize owns the rendering/test backend and deterministic captures; Physics supplies physical-world evidence; StoryBuilder frames the visitor narrative and continuity; CreatorNetwork may transport approved captures/assets but does not generate authoritative geometry. The Pages exhibit must identify source revision, fixture, renderer/visualizer version, camera parameters, and proposal-only values. It must distinguish deterministic evidence from a live simulation and from a playable game.


## Lift-bridge operations — source-derived exhibit

The Network/Evidence projection now includes a dedicated lift-bridge operations panel generated by the deterministic .NET scenario harness. It shows a committed vehicle draining the span, the bridge's current state, two queued vehicles held at their endpoint nodes, and the ordered event trace. The exhibit is labeled as a synthetic gameplay fixture. It does not imply a live river, connected waterway, vessel navigation, physical clearance, structural validation, or a playable world. Permanent raised-rebuild construction and vessel-time traversal remain unimplemented; the named-fixture cost/evidence decision is now included in the source-derived report and visitor exhibit. The Pages build validates the projection schema and required evidence-boundary labels before packaging.


Verification: Simulation [#48014231842](https://github.com/TrentBest/ConstructorBots/actions/runs/48014231842) passed the .NET 10 build and executable assertions at exact source 1f7fe69f4f686f3aef880fdab46686ccb7ff5cf0. Pages [#48014353279](https://github.com/TrentBest/ConstructorBots/actions/runs/48014353279) validated and deployed the source-derived Execution exhibit at exact site source 5bfe1193e5b9cc075626486fef8c3aaafe95d823. The deployment workflow also passed the canonical development/master branch-pair gate.

## 10 — The first industrial choice: three workers, three mines

The opening visitor sequence should begin with a constrained industrial yard rather than a prebuilt empire. The player has three mining-capable workers and limited resources. Each level-1 mine accepts one active mining lane/worker, so the first meaningful choice is to draw three separate routes to three available mines. As the workers traverse their assigned alignments, they establish free dirt access. Dirt is intentionally slow and requires large off-road wheels. The exhibit should make mine service capacity, road lane allowance, and vehicle compatibility visibly distinct.

The later progression is a reveal, not a false claim of current functionality: asphalt roads require materials and an approved scheduled construction crew; mag-lev roads require later processed materials and magnet-equipped vehicles; typed building ports connect mines, processors, factories, storage, and transport; shipyards extend distribution across circular port-call routes. Factories visibly idle when starved of inputs, with any staff choreography kept entirely presentation-only. The source-derived experience must label each stage as implemented proof or planned roadmap.

Owner direction and the staged acceptance sequence are recorded in [ConstructorBots #25](https://github.com/TrentBest/ConstructorBots/issues/25). Exact balance and compatibility matrices remain fixture/configuration work; do not turn the illustrative costs into hard-coded universal truths.


## Mobility compatibility — first executable rule

The simulation now models vehicle mobility hardware independently from vehicle weight and cargo capacity. A vehicle profile may declare a Wheels or Maglev interface and one of the Small, Medium, Large, or ExtraLarge size tiers. Each road technology may declare its own allowed interface kind and size set; the compatibility check runs before lane assignment and again before a delivery cycle can begin. Rejected assignments leave lane ownership and the event trace unchanged.

The first deterministic regression fixture encodes the owner-established dirt-road rule: Large wheels are required. A Medium-wheel vehicle is rejected; a Large-wheel vehicle is accepted. The Maglev interface and size vocabulary are present, but asphalt and mag-lev compatibility matrices remain scenario-authored and are not presented as universal defaults. This is an executable domain gate, not physical wheel measurement, geometric clearance, or proof of a rendered road surface. The Pages visitor projection has not yet been extended to display this fixture; StoryBuilder has the handoff to stage it as an inspectable mobility checkpoint.


## Road corridor segment specification — deterministic design evidence

The corridor design now has a revision-bound road build-plan layer. Every authored road span must receive exactly one declaration for road technology (Dirt, Asphalt, or MagLev), lane count, vertical placement/level, and an explicit quote plus cost-unit identity. The plan rejects stale or duplicate segment declarations, missing spans, invalid overpass/depth levels, and mixed units when a combined total is requested. It does not infer length or price from coordinates, and does not claim that a declared crossing is physically feasible or construction-ready. Material availability, route redesign reimbursement, construction crews, physical clearance, and actual build execution remain separate work.


The Network/Evidence experience now includes a corridor engineering inspection: each corridor span is shown with its declared road technology, lane count, vertical placement/level, and scenario quote. This is generated by the .NET fixture and validated during Pages packaging. It is explicitly marked design intent only; no physical feasibility or construction approval is implied.


## Resource discovery and industrial transformation — proposed visitor progression

The next resource story should teach the distinction at the source: a worker gathers loose material directly, a harvesting crew detaches attached/growing/managed output, and a mining crew extracts material from a finite deposit using suitable equipment. The same material identity may come from either source; the source mode is not the inventory product type.

The industrial reveal then follows inspectable recipes: raw collection/extraction → preparation → refining → components → manufactured goods. Facility upgrades improve how efficiently a source is worked; they do not magically turn raw ore into alloy. The visitor should be able to inspect source reserve/availability, collection or extraction output, transport manifests, recipe inputs/outputs/byproducts, and resulting stock.

This is a proposed narrative and domain ladder, not a current playable feature. Current proof includes finite mine stock/rate, mine-road hauling, typed inventory, and synchronous recipe conversion with multi-inputs, multiple primary outputs, separately declared byproducts, checked batch scaling, aggregate-capacity preflight, and failure-atomic inventory mutation. The new acquisition-profile contract distinguishes Gather/Harvest/Mine and validates independently configured capture rates and tool families; its demonstration rates are fixture-only. Actual gather/harvest capture transactions, source reserves/regrowth, source composition/grade, generalized equipment tiers, timed production, automated factory queues, and owner-approved advanced resource recipes remain roadmap. See [issue #26](https://github.com/TrentBest/ConstructorBots/issues/26). StoryBuilder owns the narrative reveal; ConstructorBots owns the mechanics and evidence.


## Three resource acquisition loops — capture-rate proof

The proposed visitor comparison is: gather loose material with a hand-collection tool, harvest attached/growing output with a harvesting implement, and mine an embedded deposit with a mining drill. All three can yield the same inventory ResourceKind while using distinct work cycles and capture rates.

A deterministic profile contract currently demonstrates scenario values of gathering 6 units per 1 tick, harvesting 3 units per 2 ticks, and mining 2 units per 4 ticks. These numbers are illustrative only, not game-wide balance or a measured throughput claim. The exhibit must make the selected source, tool, work duration, and captured quantity visible. The current runtime now includes finite `ResourceSource` reserves and a tick-stepped `ResourceAcquisitionJob` that enforces the profile's equipped tool, captures only after the configured work-cycle duration, caps the final capture at remaining stock, and preflights destination inventory before debiting the source. Deterministic assertions cover delayed capture, depletion, incompatible tools, invalid ticks, overflow failure atomicity, and retrying a completed-but-blocked capture without charging an extra work tick. The source/job contract is now integrated into `Simulation`: finite sources register at existing track nodes, and co-located vehicles with matching collection and cargo-handling tools acquire directly into capacity-limited cargo. A full hold blocks capture without consuming source stock; unloading resumes the completed work cycle. The Pages build emits a separate deterministic registered-node/vehicle-cargo projection. This is not yet autonomous source routing, persistent world registration, or a world-wide gather/harvest ecology; replenishment, source composition/grade, generalized equipment progression, and autonomous orders remain pending. The fixture rates remain illustrative. StoryBuilder may describe the finite-source job as implemented, but must not imply regrowth, live-world telemetry, or a playable world.


## Six-resource industrial economy — proposed worldbuilding

The world should present a compact strategic roster rather than dozens of raw pickups: Ferric Ore, Silicate, Conductive Ore, Carbonaceous Feedstock, plus fictional Veyrium and Aetherium. The first four build steel/frames, asphalt/concrete, motors/electrical networks, and industrial carbon products. Veyrium unlocks advanced superconducting/field-control components; Aetherium enables high-density energy storage. Energy itself is generated and stored by infrastructure, not mined as a seventh ore.

Trees are optional biome content, not assumed world furniture. A forest can provide harvestable standing timber and gatherable fallen wood; a barren moon can omit biomass. The visitor should inspect how a small set of resources branches through recipes into many components and finished machines. This roster is proposed in [issue #27](https://github.com/TrentBest/ConstructorBots/issues/27), not yet implemented or canonized. The current `ResourceKind` enum remains unchanged. StoryBuilder should treat these as candidate worldbuilding until the owner approves names and roles.


## Resource-source outbound route feasibility

`Simulation.PlanResourceSourceTrip` now uses the existing lowest-energy open-track route planner to produce a read-only outbound plan to a registered finite source. The returned `ResourceSourceTripPlan` reports ordered segment IDs, required versus available energy, free vehicle cargo capacity, remaining source stock, collection and cargo-handling tool compatibility, and whether the route touches a registered controlled intersection that requires staged passage. Feasibility is false when the vehicle lacks outbound energy, either required tool, cargo headroom, or the source is depleted. Planning does not move the vehicle, debit energy, reserve an intersection, capture material, or promise a return/delivery leg. The deterministic Pages projection compares one feasible vehicle against low-energy, wrong-tool, and full-hold cases and proves that the world remains unchanged. Autonomous dispatch, per-tick movement, return routing, and destination delivery remain separate implementation work.


The outbound trip-planning slice passed exact-revision verification: Simulation [#258](https://github.com/TrentBest/ConstructorBots/actions/runs/48228987969) passed the .NET 10 build and executable assertions at `c890d63182b90f51509b78c055f05f5decb3184f`. Pages [#458](https://github.com/TrentBest/ConstructorBots/actions/runs/48228989183) validated the four-case route-feasibility projection, uploaded the artifact, passed the canonical branch-pair gate, and completed deployment at the same source revision.


### Controlled-junction handoff exhibit

The source-dispatch panel includes a small controlled-junction handoff proof. It presents a feasible quarry route that crosses a registered three-approach intersection, names the established reservation/tick protocol, and explicitly reports that no reservation was requested and no vehicle moved. This is an evidence-led explanation of the seam between planning and traffic execution—not a simulated dispatch animation or live telemetry.


Controlled-junction trip-planning verification: Simulation [#260](https://github.com/TrentBest/ConstructorBots/actions/runs/48232240377) passed at `10715706157f7ee99436e900202a563bceb2fb57`. Pages [#464](https://github.com/TrentBest/ConstructorBots/actions/runs/48232278052) passed the deterministic projection, controlled-junction assertions, static exhibit validation, and canonical branch-pair gate, then deployed successfully from `92a6e9d15860ab093a79e2797569874f18684218`. Public experience: https://trentbest.github.io/ConstructorBots/.


## Resource delivery circuit — next visitor proof

The simulation now exposes a read-only `ResourceDeliveryTripPlan` for a complete graph-based source delivery circuit: yard → source → receiver → yard. The planned exhibit should make the three route legs visually distinct, show each leg's energy cost and the total return-inclusive battery budget, and expose the tightest material quantity limit across source stock, vehicle cargo, and receiver capacity. Controlled intersections should appear as explicit handoff gates—not as ordinary route segments—and the exhibit must say that no reservation or vehicle movement occurred.

The deterministic assertion fixture covers a feasible circuit, a return-inclusive low-battery blocker, a receiver with no remaining aggregate capacity, a depleted source, and a circuit touching a registered controlled junction. This particular panel remains a read-only planning contract, not a live order or player-operated dispatch. The separate bounded delivery-order executor is implemented and documented below. The Pages build emits the source-derived circuit projection and renders the three route legs, per-leg energy, return-inclusive total, receiver headroom, and feasible/blocked comparison. This is a technical evidence panel, not a live simulation session. Public deployment remains gated behind an explicit workflow-dispatch authorization. Simulation [#48234860285](https://github.com/TrentBest/ConstructorBots/actions/runs/48234860285) passed at `f12918ae9ee3c34117e0b7f55df12d920a87ea11`; Pages [#48234915033](https://github.com/TrentBest/ConstructorBots/actions/runs/48234915033) validated and uploaded artifact `16252347401` at exact source `58984948f98dadb8fab47aea7488ed3602ef1661`, with deployment skipped. StoryBuilder coordination should use this verified source boundary.


### Controlled-junction handoff choreography

The delivery-circuit planning projection shows a junction as a right-of-way handoff: incoming/outgoing segments, named intersection, route leg, and traversal ticks. It remains a read-only plan exhibit, not a live reservation or vehicle-movement trace. Separately, the order executor consumes fully staged passages through the existing reservation/tick authority; routes beginning or ending inside the conflict node remain infeasible. The verified execution and replay behavior is documented in the delivery-order section below. Simulation [#48236089491](https://github.com/TrentBest/ConstructorBots/actions/runs/48236089491) passed the .NET 10 build and deterministic assertions at exact source `22aa53b3887dab652c9f13ca92c13acc31c64a11`; Pages [#48236123339](https://github.com/TrentBest/ConstructorBots/actions/runs/48236123339) passed static validation, generated the source-derived three-leg junction choreography projection, and uploaded artifact `16252540284` at exact source `34e460b413451c579b1191fb76a6258aa13fb02d`. The deploy job was skipped; no public Pages update occurred.

## Delivery route choreography exhibit

The source-derived delivery-circuit panel now exposes a command-shaped itinerary in addition to the three route legs and junction handoffs. Ordinary movement chunks stop before controlled conflict zones; each junction action carries the incoming/outgoing segment pair, combined energy cost, and clearance ticks required by the existing reservation protocol. The panel labels this as a plan, not a running dispatch. It does not request reservations or move a vehicle. Routes beginning or ending inside a controlled junction remain visibly unstaged. Acquisition timing, live execution, retry/recovery, and delivery completion are not implied.

Verification for this increment: Simulation [#48236778402](https://github.com/TrentBest/ConstructorBots/actions/runs/48236778402) passed the deterministic .NET 10 assertions at `02e38ff3b91ffb3dc7a13ca92c13acc31c64a11`. Pages [#48236870926](https://github.com/TrentBest/ConstructorBots/actions/runs/48236870926) passed static validation and generated the route-action projection at `f9b0199781a951649f8bd36d51838ea55b1177fb`; artifact `16253250202` was uploaded. The deployment job was skipped.


### Junction staging is a real feasibility gate

The route exhibit must distinguish a complete reserved through-passage from a route that starts or stops inside a conflict zone. The latter is not merely a caution: the entire delivery circuit is infeasible and no route actions are emitted for the unstaged leg. The source-derived command-boundary label now states this explicitly. This remains a planning fixture; it does not request traffic reservations or move a vehicle.


## Bounded delivery orders — first executable circuit

The simulation now composes `ResourceDeliveryTripPlan` into a sequential order lifecycle. One accepted order fixes a vehicle, finite source, receiver, resource kind, quantity, and return node. Each advance uses a caller-supplied operation ID; replaying that ID within the same live `Simulation` returns the recorded snapshot rather than repeating movement, capture, or receiver credit. Acquisition is capped at the accepted quantity, the existing `UnloadCargo` authority records the physical handoff, and completion requires the vehicle to return to its original node.

The executor is an API-level deterministic simulation transaction, not a live player command interface, durable job queue, multi-vehicle dispatcher, or crash-recovery mechanism. Fully staged controlled-junction passages use the existing reservation/tick authority; routes beginning or ending inside a junction remain infeasible. CreateConstructionDeliveryOrder now binds an order to an approved project's exact site and resource manifest, prevents active inbound overbooking, and lets the existing ConstructionSystem consume the delivered material. The verified fixture completes a crane-gated mine-road paving project, assigns an eligible hauler, and performs a subsequent ore delivery. Simulation #314 and Pages #532 passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`, including multi-resource project fulfillment, incomplete-manifest gating, generic-order bypass rejection, aggregate receiver-capacity reservation, independent same-site project reservations, and finite crane reuse. Pages #532 uploaded the source-derived mine-to-construction scene as artifact `16263242688`. Deployment was skipped. Durable recovery, concurrent dispatch, cancellation, atomic multi-resource order transactions, and consequential player control remain open. See the [Resource Delivery Order Contract](RESOURCE_DELIVERY_ORDER_CONTRACT.md) and [MVP Readiness](MVP_READINESS.md).

### Approved-project-bound delivery and measurable construction payoff

The project-bound order entry point accepts only an approved, unfinished project owned by the same Simulation. It derives the receiver from the project's site facility, requires the source resource to exist in the project's required-material manifest, and accounts for site stock plus active inbound orders before reserving a quantity. The order snapshot retains the bound project ID. A generic order remains available when no construction project is involved.

The deterministic vertical slice sends two finite BridgeKit units and one finite RawOre unit through separate project-bound orders to the approved paving project's site. The source is debited only through bounded acquisition; the receiver is credited through existing typed UnloadCargo receipts. Construction remains blocked until the complete multi-resource manifest is present. The existing ConstructionSystem then commits both materials, reserves the manufactured crane, and advances work. MineRoadSystem keeps the lane dirt during partial work and changes it to pavement only when the project reaches WorkComplete. An eligible service hauler is then assigned and delivers one unit of ore to the warehouse; the mine's derived level becomes 1.

Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`. Pages uploaded artifact `16263242688`; deployment was skipped. This is a deterministic fixture, not a player save or interactive session.

## Visual evidence requirement — owner-aligned pre-MVP gate

The visitor experience must pair major data exhibits with relevant imagery. Data remains the evidence, but a visitor should also see the mine, extraction machine, loaded vehicle, route, transfer point, refinery, storage facility, bridge/junction, and construction result that the data describes. The opening should reveal a coherent industrial world, not rely on an abstract CSS motif or icon-only cards. Source-derived captures/diagrams must come from the same deterministic fixture and revision as adjacent data; conceptual art must be original, clearly captioned, and never represented as runtime proof. See the [Visual Evidence Standard](VISUAL_EVIDENCE_STANDARD.md) for evidence classes, accessibility/provenance rules, and the pre-MVP acceptance gate.


## Verified Fabrication Yard replay — 2026-12-10

The construction-delivery assertion scenario now captures seven checkpoints from its actual C# execution: accepted project-bound dispatch; BridgeKit arrival while RawOre is still missing; incomplete-manifest work hold; complete multi-resource manifest; crane-gated work in progress; paving at project completion; and an eligible hauler's subsequent mine-to-warehouse delivery. The Pages projection serializes those snapshots from the test harness and renders them in a keyboard-operable previous/next/restart replay with project, inventory, finite-source balances, work, lane surface, mine level, and material-commitment readouts. Dynamic checkpoint headings announce changes to assistive technology; the progress indicator and controls are responsive and respect reduced-motion preferences.

Simulation [#315](https://github.com/TrentBest/ConstructorBots/actions/runs/48440453828) passed at exact C# source 58eef8e4cf3ad2af7317d383940bda60d24a4d12 (0 warnings/errors). Pages [#535](https://github.com/TrentBest/ConstructorBots/actions/runs/48440466382) passed at site revision 5c2b1f44b321008a3f3e61f1f1cd552504f6d3da and uploaded artifact 16351072582. The replay controls change only the viewed checkpoint; they do not issue simulation commands or mutate a world. The visitor still cannot author a corridor, dispatch a live order, approve work, or reset a live simulation. This is a meaningful interactive evidence exhibit, not yet the player-operated MVP.

## Player-operated Fabrication Yard — 2026-12-10

The previous seven-checkpoint replay remains available as a deterministic evidence view, but the Pages artifact now also contains a real player-operated browser session. ConstructorBots.Experience wraps the authoritative C# Simulation, ConstructionSystem, and MineRoadSystem; ConstructorBots.Browser hosts it with .NET 10 Blazor WebAssembly. Visitors dispatch the two material orders independently, advance each order one operation at a time, observe the incomplete-manifest hold, advance crane-gated work, commission the paved lane with a service hauler, and perform a mine-to-warehouse delivery. The yard diagram, inventories, source balances, project state, vehicle telemetry, mine level, and event trace are read from the current in-memory C# session.

The scenario is deliberately bounded and honest: one fixed authored topology, fixed material quantities, one approved project, one browser-local volatile session. It does not yet support corridor drawing, arbitrary project creation, multi-vehicle scheduling, order cancellation, durable saves, or multiplayer. The visual map is a coordinate schematic, not a spatially surveyed world.

Simulation [#335](https://github.com/TrentBest/ConstructorBots/actions/runs/48443972274) passed at exact code source 8a1d5ceb935917cdf3eb0af133ca13be0e32dfd3 (0 warnings/errors). Pages [#570](https://github.com/TrentBest/ConstructorBots/actions/runs/48444483644) passed at site revision 6903481e0a778911e963da8548c74a00a61b3ee9 and uploaded artifact 16354225649. The artifact contains the Blazor runtime and Browser/Experience/Simulation assemblies. Pages deployment remains skipped; the public visitor link is not live yet. The Pages workflow also ran a headless Chromium acceptance test against the packaged static site. It exercised both order lifecycles, the incomplete-manifest hold, crane-gated paving, service-hauler commissioning, and mine delivery; it reported no browser/runtime/network errors and captured the full-page smoke-preview.png in artifact 16354225649.


## Player-authored corridor design bench — 2026-12-10

The live Fabrication Yard now includes a bounded corridor-design instrument. A visitor supplies a via waypoint and destination waypoint in the declared local gameplay coordinate frame, chooses Dirt/Asphalt/MagLev and a lane count, and drafts or revises a two-span `CorridorAlignment`. Each successful edit creates a new immutable revision and re-identifies its spans. Invalid adjacent duplicate waypoints and out-of-range lane counts are rejected without replacing the last valid revision.

This is a design-intent surface only. The coordinate frame is a browser-local gameplay grid, not a Physics-owned terrain snapshot. No terrain sampling, grade/clearance/crossing evaluation, distance-derived price, treasury settlement, construction approval, track-network mutation, or vehicle movement occurs. The fixed starter-yard simulation remains unchanged by corridor drafts. The next domain handoff is to establish a Physics-owned world snapshot and a separately verified design-to-buildability contract before connecting corridor intent to operational tracks.

Verification: Simulation [#348](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179122) passed at exact code source `8058b4154e5a76d20e0c6b187c94e8e377fdd728` (0 warnings/errors). Pages [#587](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179713) passed at the same source, published the Blazor WebAssembly app, exercised corridor author/revise plus the full live dispatch → manifest hold → construction → paving → commissioning → ore-delivery loop in Chromium, checked mobile overflow and reset, and uploaded artifact `16356710607` (14.6 MB). The publication/deployment gates were skipped.

The browser smoke test additionally confirmed that the live TrackNetwork remains at 3 nodes / 2 segments after both corridor revisions, and that reset discards both the volatile simulation and the corridor draft. This is not a live route builder or Physics evaluation.


## Corridor preview and retry feedback — 2026-12-10

The corridor design panel now renders a normalized SVG plan view from the saved C# waypoints. The ordered coordinate readout retains X/Y/Z, while the SVG is explicitly labeled top-down/normalized and not surveyed. Browser acceptance changes the relative waypoint geometry and verifies that the path projection changes; a coordinate-scale-only change is not incorrectly treated as a visual-shape change.

Blocked delivery orders remain operable: the UI exposes the existing Simulation resume path as RETRY ORDER and displays the stored blocker reason. A new operation ID is used for each retry. The service-hauler action remains disabled while the lane is still upgrading.

Simulation [#357](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853097) passed the .NET 10 build and deterministic assertions at exact source `d7536671d7696b03788cd2c195d429c9fad36222` (0 warnings/errors). Pages [#599](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853342) passed at the same source, including the Blazor WebAssembly publish and Chromium acceptance, and uploaded artifact `16356856614` (14.6 MB). Chromium verified corridor author/revise, the normalized SVG plan-view updating for changed relative geometry, unchanged live TrackNetwork, the complete dispatch → manifest hold → construction → paving → commissioning → delivery loop, mobile layout, and volatile reset. Deployment gates were skipped.


## Controlled-junction interruption and recovery — 2026-12-10

The latest recovery exhibit is derived from the deterministic C# assertion harness. It distinguishes a queued reservation cancelled before entry, a fresh re-request, a grant that enters and occupies the conflict zone, and the interrupted delivery order resuming only after safe clearance. Occupied reservations cannot be cancelled. This is bounded single-intersection recovery using the existing reservation/tick authority—not a general traffic scheduler or durable crash-recovery journal.

Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed at exact source `138420d396f5a8f676fa6720d294ec9336f29dbb`; the workflow ran the deterministic .NET harness, published the WebAssembly app, and passed headless Chromium acceptance. The browser test re-authored/revised the corridor, completed the live construction/logistics loop, checked mobile overflow and volatile reset, and rendered the four-stage junction recovery timeline without browser/runtime/network errors. Artifact [16357512683](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582#artifacts) was uploaded (14.7 MB). Deployment gates were skipped.

Physics-backed corridor feasibility remains blocked on a complete, revision-bound ordered profile/coverage contract. The current Physics 2D elevation point query is not a corridor survey; ConstructorBots continues to label its corridor as design intent only. Durable session persistence, crash recovery, cancellation of occupied passages, concurrent commands, and general fleet/traffic scheduling remain open.


## Controlled-junction interruption recovery exhibit — 2026-12-10

The source-derived Pages report now presents a four-stage timeline: Requested → Cancelled → Re-requested/Occupied → Resumed. The C# fixture verifies that cancellation while Requested preserves cargo, source debit, vehicle position, and energy; the order clears the stale pending reservation and obtains a new identity. The next traffic tick grants and occupies the conflict zone, moves the vehicle to the junction center, and charges the incoming segment. Cancellation after occupancy is rejected, so the order must clear the conflict zone before delivery and return. The exhibit is deterministic simulation evidence, not live traffic telemetry.

Simulation [#360](https://github.com/TrentBest/ConstructorBots/actions/runs/48453324969) passed at exact C# source `d10319358fb9a496c94163461938bca82e5c2620` with 0 warnings/errors. Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed the deterministic projection, Blazor WebAssembly publish, and Chromium acceptance at exact Pages source `138420d396f5a8f676fa6720d294ec9336f29dbb`, uploading artifact `16357512683` (14.7 MB). Chromium verified the full player-operated yard, corridor author/revise and normalized SVG preview, responsive layout/reset, and the source-derived four-stage junction interruption/recovery timeline. The deployment gate was skipped.


## Second-lane expansion / mine level two — 2026-12-10

The live visitor can expand the commissioned level-one mine by authorizing a second lane project. The second project receives its own BridgeKit and RawOre orders; construction remains held on a partial manifest. It reuses the crane after the first project completes, keeps lane two dirt until its own work completes, then requires a second eligible service hauler. Only then does the mine's derived level rise to 2. The visitor starts both lane deliveries and advances the shared lane tick; both trips complete and deliver two additional ore units.

The second lane is a fixed authored logical service route, not surveyed road geometry or a freeform road editor. `AdvanceAllLanes` is a shared mine-lane tick coordinator, not a collision/junction scheduler.

Simulation [#378](https://github.com/TrentBest/ConstructorBots/actions/runs/48455419946) and Pages [#634](https://github.com/TrentBest/ConstructorBots/actions/runs/48455420362) both passed at exact source `0eb92d5d5ec08bec6158c51f4ead0b32fb316f85`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16358771819` (19.9 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick; it also retained corridor author/revise, mobile layout, reset, and junction recovery checks. The deployment gate was skipped.


## Player-operated lift-bridge experience — 2026-12-10

Simulation [#378](https://github.com/TrentBest/ConstructorBots/actions/runs/48455419946) and Pages [#634](https://github.com/TrentBest/ConstructorBots/actions/runs/48455420362) both passed at exact source `0eb92d5d5ec08bec6158c51f4ead0b32fb316f85`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions plus the browser-facing lift-bridge session lifecycle. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16358771819` (19.9 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick. It also queued a three-hauler convoy, drained the bridge for vessel passage, verified the raised state blocks traffic ticks, completed the vessel passage, lowered the bridge, and released the remaining convoy in FIFO order. Corridor author/revise, mobile layout, volatile reset, and the source-derived junction recovery exhibit remained covered. The deployment gate was skipped.

The nested Blazor app exposes `LiftBridgeExperienceSession` as a second, isolated browser-local C# Simulation fixture. It reuses the existing bridge registration, reservation, vessel-passage, and traffic-tick authority; the UI does not implement a JavaScript bridge state machine. The panel displays west/east holding nodes, the current occupant, queue depth, per-vehicle energy/cargo, and reservation status. A raised bridge disables traffic ticks until the visitor completes vessel passage and the lowering transition is advanced.

The span is synthetic and isolated from the mine-road track network. It is not a river connection, water/ship physics, vessel clearance or structural analysis, a Physics-backed crossing assessment, durable save/load, or general fleet scheduling. The existing source-derived junction recovery exhibit remains a distinct traffic-reservation evidence view.


## Source-derived mine level two expansion exhibit — 2026-12-10

Simulation [#381](https://github.com/TrentBest/ConstructorBots/actions/runs/48456498800) passed at C# source `93b77102067a6339b2904d2aead329e2f27b338c`; Pages [#644](https://github.com/TrentBest/ConstructorBots/actions/runs/48456593324) passed at exact candidate `94dd669ec41219ee3153a01f3c1a23cbf834b30d`. The Pages workflow ran the deterministic harness, published the .NET 10 Blazor WebAssembly app, and passed Chromium acceptance. Artifact `16360130140` (20.4 MB) uploaded; deployment was skipped.

The main Pages report now adds a deterministic C#-derived mine level two scene and five-stage timeline. It verifies two paved and staffed logical service lanes, second-project manifest completion, crane reuse, lane-two paving at WorkComplete, mine level 2, warehouse RawOre 3, and two completed deliveries through the shared lane tick. The scene is a process schematic derived from assertion output, not measured road geometry, a spatial map, live telemetry, or a Physics-backed feasibility result.

## Industrial network exhibit — typed production ports

The Fabrication Yard now includes a source-derived industrial-network panel showing two typed suppliers feeding a refinery, the refinery's primary-product and byproduct exits, and the route segments captured by each logical port connection. The panel also shows a ready batch plus explicit idle cases caused by missing input stock and a full output buffer.

The exhibit now follows the readiness snapshot with one explicitly commanded C# refinery batch. It displays the consumed input manifest, primary output, byproduct, resulting facility inventory, stable operation ID, and successful replay of the same receipt. The deterministic harness also proves that insufficient-input and full-output-buffer commands preserve every inventory line.

The exhibit must preserve the distinction between a declared network edge, a committed local production batch, and a completed physical delivery. Port connections do not move cargo or reserve traffic; production receipts are not cargo receipts. Existing vehicle delivery orders and cargo receipts remain the authoritative physical handoff. The command is synchronous and operation-ID guarded, not a timed production simulation. Keep unimplemented factory queues, production rates, autonomous dispatch, outbound haulers, and warehouse sorting visibly on the roadmap.

Exact-revision verification for this slice: Simulation [#398](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613185) passed the .NET 10 build and deterministic assertions at source `4ef583aca32bda8eb5d6ca50b474f9024901ac48`. Pages [#673](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578) passed static validation, source-derived C# projection, Blazor WebAssembly publish, and Chromium acceptance at the same source; artifact [16364249825](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578#artifacts) uploaded (20.5 MB; SHA-256 `79194fdb759dd6762057f1ec161e427c177ac7df39a30c88b363503f63319393`). The deploy job was skipped; public Pages was not changed.


Exact-revision verification for the committed-batch exhibit: Simulation [#404](https://github.com/TrentBest/ConstructorBots/actions/runs/48477292749) and Pages [#682](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428) passed at source `e5c609de309712bb3bfd7859649375c659570397`. Chromium acceptance verified the industrial-network panel, committed batch manifest/result, replay evidence, and zero-cargo-receipt boundary alongside the existing Fabrication Yard controls. Artifact [16369396715](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428#artifacts) uploaded; deployment was skipped.

## New source-backed exhibit candidate: the four-block underground seam

The Simulation now has an explicit spatial deposit foundation: stable resource-block IDs and scenario coordinates, deterministic removal on successful acquisition, and extracted-block history. A four-unit starter miner test proves that four one-block work cycles remove four deposit records and that a full cargo hold preserves the remaining deposit. This is suitable for a future underground/surface split-screen exhibit once the Pages projection is wired to these records. Do not depict a moving miner, surface emergence, HQ delivery, return trip, or autonomous repeat loop as live behavior yet; those transitions are not part of this slice.


## Crane handling and storage-driven network progression

The evidence panel now has a candidate crane sequence: one arriving vehicle carries four blocks; the fixed storage crane commits four separate one-unit transfers, each with its own physical cargo receipt. This is a source-derived deterministic simulation fixture, not a live animated crane or real-time fleet.

The owner-authored storage progression is displayed as configuration: one, two, then three dirt lanes; progressive asphalt conversion and expansion to six asphalt lanes; one-lane-at-a-time conversion to six mag-lev lanes; then three empty player-placeable slots. The panel explicitly labels this as progression data, not an executable upgrade system. The player-authored drag-to-connect and bend-editing experience remains roadmap.

The crane's visible pick/carry/place motion must be driven by committed transfer receipts. A blocked storage-capacity operation must leave the block on the vehicle. Do not present empty lane slots as roads, or claim that a storage upgrade has changed a live route, until the upgrade and route-editing authorities are implemented and tested.


## Next gameplay reveal — roads instruct, vehicles execute (conceptual)

The owner has defined the intended next experience: create a route ghost from an HQ or resource edge slot, reshape it by dragging selected segments perpendicular to their direction, and inspect the resulting road instructions as a vehicle follows them. The vehicle FSM is intentionally small and resource work repeats until capacity is reached before return/unload. Segment signs will eventually express speed and grade policy, while Physics evaluates braking, traction, curve safety, and crossings. This is not yet a live editor or vehicle behavior. The authoritative domain contract, ownership boundaries, and exact implementation gaps are documented in [ROAD_AUTHORED_VEHICLE_EXECUTION.md](ROAD_AUTHORED_VEHICLE_EXECUTION.md).

## Road endpoint-slot verification — Pages #709

The owner-declared endpoint-slot metadata and its deterministic assertions are now verified together: Simulation [#428](https://github.com/TrentBest/ConstructorBots/actions/runs/48904307347) passed, and Pages [#709](https://github.com/TrentBest/ConstructorBots/actions/runs/48904307661) passed the source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance. The validated artifact [16586620228](https://github.com/TrentBest/ConstructorBots/actions/runs/48904307661#artifacts) is 20.5 MB (SHA-256 `5d0f1e898674ad7c0eadfabdebcb44e846ca00ab50a5757a9cd38a2a3f845c2d`). The deployment job was skipped: this confirms a build/acceptance candidate, not a public deployment. Endpoint slots remain metadata; no route ghost or editor interaction is presented as live.

## Explicit route-ghost path contract — implementation candidate

`CorridorRouteGhost` now records an immutable candidate path tied to an available HQ entrance slot and resource edge slot in a declared world snapshot. It validates endpoint positions and directions, nonzero axis-aligned spans, and no waypoint revisits; callers supply every bend, so an explicit zig-zag can be represented without an invented route heuristic. This is not automatic route generation, endpoint reservation, interactive dragging, network mutation, or Physics approval. Simulation and Pages acceptance are pending for this increment.

## Perpendicular route-edit command — candidate

`CorridorRouteGhostEditor.ApplyPerpendicularOffset` now transforms a selected, revision-bound route span using an explicit signed offset on a perpendicular coordinate axis. It inserts a deterministic three-span dogleg and returns a new immutable route revision while retaining the exact endpoint slots and world snapshot. Each ghost span also has a revision-scoped ID and exact endpoints; the preferred edit call selects that ID, and stale or unknown IDs are rejected. A second signed edit is covered by assertions to prove a zig-zag can be represented. This is a domain command, not a browser drag UI; it does not auto-route, reserve endpoints, test collisions, mutate a road network, or claim Physics feasibility.

Simulation [#432](https://github.com/TrentBest/ConstructorBots/actions/runs/48940711527) passed the .NET 10 build and deterministic assertions. Follow-on Simulation [#435](https://github.com/TrentBest/ConstructorBots/actions/runs/48940931299) passed the segment-identity and stale-selection assertions. Pages [#713](https://github.com/TrentBest/ConstructorBots/actions/runs/48940711945) passed source-derived scenario validation, WebAssembly packaging, live Chromium acceptance, and artifact upload [16602945430](https://github.com/TrentBest/ConstructorBots/actions/runs/48940711945#artifacts) (20.5 MB; SHA-256 `ab71d309b29ec679e971a37c1b53fdf3100ec892f7d8657277f0555cf7a7973b`); deployment was skipped. Pages [#716](https://github.com/TrentBest/ConstructorBots/actions/runs/48940931646) is validating the latest segment-identity source. The latest increment is not yet fully verified.


## Modular vehicle construction — 2026-12-12

A first headless domain slice now defines modular chassis and parts across Ground, Air, and Water vehicle domains. Chassis specifications declare required slots and mass/payload limits; selected parts contribute mass, payload, propulsion, and optional ground mobility interfaces. Assembly produces a formal resultant and rejects incomplete or incompatible builds. A common test-drive evaluator issues a receipt tied to the exact selected chassis and parts, rejecting unsafe, incomplete, underpowered, overloaded, or wrong-domain runs. This is deterministic contract coverage only: no live garage UI, actual vehicle dynamics, air/water handling model, or operational dispatch gate is claimed. See `ROAD_AUTHORED_VEHICLE_EXECUTION.md`.

## Vehicle assembly verification — 2026-12-12

Exact source `55588808135d1e5359ca11b4574af4cb58652825` passed Simulation [#49029077664](https://github.com/TrentBest/ConstructorBots/actions/runs/49029077664) on Ubuntu 24.04, macOS 15, and Windows 2025. Ground kart, fixed-wing aircraft, and workboat assemblies all passed their domain-matched deterministic test-drive fixtures; negative cases covered invalid builds and unsafe, incomplete, wrong-domain, and overloaded runs. Pages [#49029078034](https://github.com/TrentBest/ConstructorBots/actions/runs/49029078034) passed live Chromium acceptance and uploaded artifact [16640575558](https://github.com/TrentBest/ConstructorBots/actions/runs/49029078034) (20,569,899 bytes). Deployment was skipped; public Pages was not changed. Test-run measurements remain caller-supplied and are not Physics telemetry.


## Modular constructor chassis and five-relic campaign direction — 2026-12-12

The player's first vehicle should be a personal constructor chassis, not a disposable menu selection. It is the player's mobile workshop and means of travel through the game universe. Progression should let the player earn resources and points through construction, extraction, logistics, exploration, and combat, then unlock new chassis, mount modules, storage, tools, locomotion systems, and combination hardware. Chassis define the physical mounting points and locomotion mechanics; modules fill those mounts. Work transactors include drills, backhoes, tractor blades, mechanical hands, cargo manipulators, and later specialized implements.

Locomotion is a first-class chassis capability: wheels and treads, bipedal/tripedal/quadrupedal/multi-legged walkers, flight, buoyancy and water propulsion, and rail-bound travel. A pipedal constructor should be able to walk along its assigned road and perform work; the road is its route assignment, not a requirement that it have wheels. Physics must own the actual gait, stability, traction, braking, lift, buoyancy, and safe interaction with terrain and infrastructure.

The long-form campaign direction is an ancient relic hunt. The universe begins with at least ten authored world identities and can scale to a much larger deterministic candidate pool (initial target: 100 worlds, with a later option for several hundred). Most worlds are deliberate false leads: environmental evidence, ruins, records, and partial clues teach the player why a world is not the right one and narrow the search. Five ancient relic chassis are hidden across the world network. The hunt should be clue-driven rather than a blind random search; candidate worlds, clue dependencies, relic placement, and the seed must be reproducible so the campaign can be tested and saved.

Each relic is a distinct, independently operable constructor/war chassis with a required combination role: core, left arm, right arm, left leg, and right leg. The ultimate form requires five separate pilots; an AI-controlled character counts as a player and can fill a role. The chassis themselves must carry compatible docking/mounting mechanics so the five machines physically join into one large robotic warform. The five-role combination contract is now represented in the headless simulation domain, but docking motion, shared command/control, combined movement, weapon systems, and combat are not yet implemented.

The final confrontation should be designed around a colossal adversary approximately ten times the combined warform's height. It should demand coordinated role use, resource preparation, repair/logistics, tactical learning, and meaningful failure/recovery opportunities. Scale alone is not difficulty: the encounter needs readable attack tells, environmental interaction, phase objectives, role-specific contributions, and a victory condition that proves the five-part form was necessary. The actual boss, combat simulation, campaign economy, world generation, exploration, clue graph, player progression, and save/load are future implementation work.

StoryBuilder should stage this as a discovery-and-restoration epic: first the player's humble constructor, then the expanding industrial capability, false worlds and clues, ancient relic awakenings, five-pilot assembly, and finally the earned confrontation. Physics owns feasibility and combat motion; Renderer/Visualize owns the scale, docking and battlefield visualization; Economy owns resource/value rules; ConstructorBots owns game-state and construction rules; StoryBuilder owns narrative presentation.


## Chassis and five-relic assembly — deterministic contract verification

The chassis architecture is now verified at exact source cd526b17eec1e00a95ffd96dfbfac523cdcf3d92: Simulation [#487](https://github.com/TrentBest/ConstructorBots/actions/runs/49033994893) passed the .NET 10 build and assertions on Ubuntu 24.04, macOS 15, and Windows 2025. The five-relic validator is tied to mandatory chassis combination mounts and a real mounted combination-coupler module; a regular constructor cannot self-declare a relic role. AI pilots count as participants. This is not physical docking, shared control, combined movement, or combat.


Pages [#766](https://github.com/TrentBest/ConstructorBots/actions/runs/49033995226) passed at the same exact source cd526b17eec1e00a95ffd96dfbfac523cdcf3d92: source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance all succeeded. Artifact [16642297817](https://github.com/TrentBest/ConstructorBots/actions/runs/49033995226#artifacts) uploaded (20,597,402 bytes; SHA-256 08a278065a7219801559c37f82c97a07c5b1a80dc958e26f2701dad875142647). The deployment gate and deploy job were skipped; public Pages was not changed. This is a validated build artifact, not a public deployment.


**Integration boundary:** the new chassis locomotion profiles are not yet connected to the existing MineRoadSystem vehicle mobility profile or road assignment/work-order execution. In particular, a bipedal/tripedal constructor is not yet proven to walk an assigned road and perform a work duty. The existing road mobility compatibility remains its own contract. A follow-on integration must add a walking-compatible interface without weakening owner-authored wheel/magnet compatibility, then connect Physics-owned gait/terrain evidence to the same assigned-road work lifecycle.
