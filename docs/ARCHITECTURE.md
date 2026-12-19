

## Persistence capability boundary — 2026-12-17

The browser Fabrication Yard and Garage remain volatile, browser-local Simulation experiences. The only implemented host-file persistence adapter stores the independent revision-bound route-ghost ledger. It does **not** save or restore Simulation/world state, vehicles, inventories, resource deposits/jobs, construction projects, factories, commissioning/replay receipts, or Economy state. A durable Simulation composition snapshot and restart/resume contract is not implemented; see [issue #37](https://github.com/TrentBest/ConstructorBots/issues/37). The full-domain persistence responsibility listed below is an architectural target, not a delivered capability.

## First-person navigation and Physics integration boundary — 2026-12-19

ConstructorBots now has a host-neutral `FirstPersonPlayerSession` with FSM_UserIO semantic move/look/inspect envelopes and a Browser `/navigation-probe` route for keyboard/arrow movement, touch directional controls and touch-drag look, and pointer-lock mouse look. The route advances the player FSM_API group from the browser animation frame and displays planar-pose telemetry; it is an input/session probe, not a rendered worksite.

`ConstructorBots.Experience` now pins Physics development source and exposes `FirstPersonPhysicsAdapter`, which composes Physics-owned swept-AABB single-plane slide and top-face support observations. It preserves unsupported initial-overlap, ambiguous-impact, and secondary-impact outcomes and returns proposed bounds without committing actor state. The host must supply a coherent obstacle snapshot and revision and own the commit policy. This adapter is not yet wired into `FirstPersonPlayerSession` or the Browser movement loop, and a geometric support observation is not a dynamic grounded-state claim.

The rendered first-person worksite remains blocked on the provider-owned Renderer → Visualize scene path, a source-derived world/obstacle snapshot, Physics adapter integration, and a station operation that invokes the existing Simulation-backed ConstructionBotWorkAgent. See [first-person navigation contract](FIRST_PERSON_NAVIGATION_CONTRACT.md), [Physics adapter contract](FIRST_PERSON_PHYSICS_ADAPTER.md), and [Browser input adapter contract](BROWSER_NAVIGATION_INPUT_ADAPTER.md). StoryBuilder retains narrative canon and visitor-journey authority; Experiences owns the portable Experience identity/definition.


## Latest exact-source architecture status — 2026-12-16

The player-operated Garage is integrated with the shared Fabrication Yard Simulation. `PlayerMineDutySession` builds and commissions an exact `VehicleArchitectureResultant`, derives work tools from mounted Drill/CargoManipulator transactors, and hands the same vehicle into production `MineRoadSystem` only after the Yard lane is paved, operational, and staffed. Pages [#1012](https://github.com/TrentBest/ConstructorBots/actions/runs/49717030397) passed live Chromium acceptance at exact candidate `7d846e862f290e2988ccc393525296d99cfb627e`: Yard-to-Garage transition without resetting the scoped Simulation, underpowered-build rejection, exact receipt commissioning, guarded fixture handoff, two consecutive production ore deliveries by the same vehicle, stock deltas, and recall. Artifact [16961607763](https://github.com/TrentBest/ConstructorBots/actions/runs/49717030397/artifacts/16961607763) is a validated development artifact, not a public Pages deployment.

The current player build is 58 dry mass against the 60 gross paved-road ceiling and carries one ore unit per cycle. Simulation [#716](https://github.com/TrentBest/ConstructorBots/actions/runs/49714518997) passed Ubuntu 24.04, Windows 2025, and macOS 15 (retry attempt 3). CiAi [#7–#17](https://github.com/TrentBest/ConstructorBots/actions) passed its repository-contract gates. This is deterministic game simulation, not Physics certification or persistent-world behavior. Air/Water remain headless rather than player-operated Garage stations. StoryBuilder owns narrative, continuity, destination placement, and cross-experience links; ConstructorBots owns mechanics and technical claims.
---

## Latest exact-head architecture admission verification — 2026-12-15

Mine-road service now binds its operational admission check to the exact architecture resultant registered for a vehicle. `MineRoadSystem.AssignVehicleCore` checks ordinary commissioning and then calls `EnsureRegisteredArchitectureCommissioned`; `BeginDeliveryCycle` repeats the check before extracting mine stock or creating a delivery trip. If the vehicle has a registered architecture, `Simulation.IsArchitectureBuildCommissioned(vehicleId, architecture)` must confirm that the retained architecture fingerprint matches the commissioned fingerprint. A generic `Vehicle.IsCommissioned` flag is not sufficient evidence for an architecture-built vehicle.

The regression constructs the negative case deliberately: the vehicle is generically marked commissioned but has no exact architecture commissioning record. `AssignVehicle` rejects it with the exact-build requirement and leaves the lane unassigned. Its transfer fixture includes a pallet facility so the test exercises the intended mine-road setup rather than failing earlier on unrelated topology.

At exact development source `0d62f756dd751fb03de434584738304ad1994a47`, Simulation [#49443218572](https://github.com/TrentBest/ConstructorBots/actions/runs/49443218572) passed .NET 10 build and deterministic assertions on Windows 2025, Ubuntu 24.04, and macOS 15. Pages [#49443219026](https://github.com/TrentBest/ConstructorBots/actions/runs/49443219026) passed static assembly, source-derived scenario projection, WebAssembly packaging, live Chromium Fabrication Yard acceptance, and artifact upload [16834127497](https://github.com/TrentBest/ConstructorBots/actions/runs/49443219026/artifacts/16834127497) (20,870,989 bytes; SHA-256 `0c65a48d9bb42c01f6a8461cde5baa6a4d166d95a525a9c4c6bb83296cc73365`). The canonical deployment gate and deploy job were skipped on `development`.

The player-facing garage/build-and-prove flow, air/water movement and proving, and remaining cross-domain operational admission audit remain open. This is deterministic game acceptance, not Physics certification. StoryBuilder retains visitor-journey and destination authority; no canonical route or deployment readiness is asserted. No release, merge, `master` promotion, branch deletion, or public Pages deployment occurred.

---

## Exact-head commissioning and experience verification — 2026-12-15

The construction-unit commissioning receipt registry now records the exact receipt object produced by a successful `ConstructionUnitCommissioningTraversal`. Registration validates the originating simulation, manufactured unit/factory provenance, vehicle destination, and deterministic fingerprint before adding that instance to a reference-identity set. `ConstructionSystem.CommissionUnit` requires the same issued instance and separately checks build/factory/route binding and one-shot consumption. This closes the issuance gap without weakening the forged-same-fingerprint regression: constructing a second receipt object with identical fingerprint data does not confer issuance authority.

Exact-source verification at `0f23df8c5039cc7e243186faa283d7b9fed0f86f`:
- Simulation [#49441840250](https://github.com/TrentBest/ConstructorBots/actions/runs/49441840250): .NET 10 build and deterministic domain assertions passed on Windows 2025, Ubuntu 24.04, and macOS 15.
- Pages [#49441840460](https://github.com/TrentBest/ConstructorBots/actions/runs/49441840460): static assembly, source-derived scenario projection, WebAssembly packaging, live Chromium Fabrication Yard acceptance, and artifact upload passed. Artifact [16835085099](https://github.com/TrentBest/ConstructorBots/actions/runs/49441840460/artifacts/16835085099) is 20,870,076 bytes (SHA-256 `2eb7c73d1da1e2b77af03a10138a7c1dc8a27d86f39eef4d3561c2f7f6f76657`).

The Pages canonical-branch gate and deploy job were skipped. The repository currently lists only `development` and `master`; `master` remains unchanged. The browser garage/player-operated chassis-and-part build/prove path, air/water domain movement and proving, and the remaining cross-domain admission audit are still boundaries, not completed features. StoryBuilder issue [#47](https://github.com/TrentBest/StoryBuilder/issues/47) remains the narrative coordination authority; no canonical route or deployment readiness is asserted. This is deterministic game acceptance, not Physics certification.

---

# ConstructorBots Architecture

**Status:** Headless .NET 10 logistics/construction simulation plus a player-operated Fabrication Yard experience adapter and standalone Blazor WebAssembly host. The bounded browser experience is source-derived and runs the C# Simulation locally; its authored scenario is not a persistent open-world RTS. Revision-bound corridor route ghosts support deterministic edits, identity/lineage tracking, preview/commit receipts, versioned codec reconstruction, and a separate host-side route-ledger file adapter with digest-guarded writes, backup recovery, injected I/O failure coverage, and independent-process writer contention. Simulation [#49221834653](https://github.com/TrentBest/ConstructorBots/actions/runs/49221834653) and Pages [#49221834942](https://github.com/TrentBest/ConstructorBots/actions/runs/49221834942) passed at exact source `c385faf6f203a83e9b16bbce166c0cd4c9cedc5b`; Simulation passed on Ubuntu 24.04, macOS 15, and Windows 2025, and Pages uploaded artifact [16720304698](https://github.com/TrentBest/ConstructorBots/actions/runs/49221834942/artifacts/16720304698) after live Chromium acceptance. Artifact SHA-256 is `84fe892b9a5b64fd6748a5ecd5e87f2ec2c42de70a70f334417389bf9ea496d4`. Deployment was skipped. Route ghosts remain design intent: no automatic route generation, browser drag UI, endpoint reservation, vehicle consumption of route instructions, Physics-backed corridor feasibility, or physical road construction is claimed. The host adapter persists the route-ghost ledger only, not world sessions or simulation state. Filesystem-specific crash and power-loss guarantees remain unqualified.
**Authority:** ConstructorBots owns the simulation and its domain contracts.



## Controlled-transit commissioning admission — 2026-12-14

At exact development source `825c3e902c4f63d37c4348394fbbd994c049af6b`, Simulation [#49227026628](https://github.com/TrentBest/ConstructorBots/actions/runs/49227026628) passed the .NET 10 deterministic assertion harness on Ubuntu 24.04, macOS 15, and Windows 2025. Pages [#49227026856](https://github.com/TrentBest/ConstructorBots/actions/runs/49227026856) passed source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance of the C# Fabrication Yard. Artifact [#16723329395](https://github.com/TrentBest/ConstructorBots/actions/runs/49227026856/artifacts/16723329395) uploaded (20,871,065 bytes; SHA-256 `0d85e40ed9b4eb67f223a3a6949135bf25387e7c6d58a23dd7e0afe4144fbfed`). The canonical branch-pair gate and deploy job were skipped; this is a validated artifact, not a public Pages deployment.

The operational-admission audit found controlled traffic paths that bypass ordinary `Simulation.Move`: `RequestIntersectionPassage` and `RequestBridgeTransit`. Both now require commissioning for vehicles registered as newly built. `RegisterBuiltVehicle` also refuses to promote a vehicle while it has a pending intersection/lift-bridge reservation or occupies a controlled intersection. Regression assertions prove rejection occurs before reservation, movement, energy charge, or event-ledger mutation. This closes the newly identified controlled-transit bypasses while preserving explicit scenario fixtures.

The wider production boundary remains enforced: newly built vehicles cannot use operational `Move`, source acquisition/extraction, cargo load/unload, resource-delivery dispatch, mine-road duty, or construction-project crew admission before commissioning. Crane unloading delegates to the guarded cargo-transfer authority. The three proving traversals use the restricted internal `MoveForCommissioning` path. These are deterministic game rules, not Physics certification.

**Remaining boundaries:** issue [#30](https://github.com/TrentBest/ConstructorBots/issues/30) tracks the authoritative vehicle build/commissioning integration and eventual player-facing garage/test-drive flow. Issue [#34](https://github.com/TrentBest/ConstructorBots/issues/34) tracks Air/Water movement and commissioning for both build abstractions. Separate directed `AirRouteNetwork` and `WaterRouteNetwork` topology primitives now exist, but they are not connected to vehicle movement or traversal. The authoritative commissioning paths remain ground-only; neither a policy result nor ground-track movement is Air/Water evidence. StoryBuilder owns narrative and destination governance; ConstructorBots owns simulation mechanics. No release, master promotion, branch deletion, or public Pages deployment occurred.


## 01 — What

ConstructorBots is an RTS construction-and-logistics simulation. Players customize battery-powered vehicles and plan constrained transport networks that move resources from mines through dumps and freight interchanges to refineries and warehouses. Construction extends the network; elevated crossings require bridges and additional resources. The broader game includes distributed construction jobs, specialized tooling, defensive construction, factories, and eventually war-bot production.

The architecture makes network state and game rules authoritative. Rendering and input observe and command the simulation; they do not define its truth.

## 02 — Why

The strategic challenge is to make the whole material chain work. A mining vehicle must be equipped to extract, load cargo, and travel along a valid route within energy and capacity constraints. Other vehicles transfer cargo between facilities. Refineries transform resources; warehouses store outputs. New routes can relieve bottlenecks but may require costly bridges. Every facility and route changes network capacity, cost, and constraints.

This is not a free-roaming vehicle game with decorative rails, nor a generic workflow engine. Tracks constrain movement and logistics; cargo transfers and construction costs are explicit state transitions.

## 03 — Candidate domain boundaries

These are architectural responsibilities proposed for the full game, not a claim that all are implemented:

- **Transport network:** nodes, segments, junctions, direction, connectivity, layers/elevation, occupancy, and crossings.
- **Vehicle:** chassis, tools/modules, role, battery/energy, cargo capacity, route/order, and inspectable state.
- **Cargo/resource:** resource identity, quantity or discrete units, ownership, container/location, and transfer history.
- **Facility:** mine, dump/depot, freight interchange, refinery, warehouse, and optional charging/service facility.
- **Logistics order:** source, destination, resource type, vehicle, route, eligibility, capacity/energy feasibility, and outcome.
- **Construction project:** required materials, work units, prerequisites, progress, completion, and resulting infrastructure/facility.
- **Processing recipe:** accepted inputs, output resources, conversion quantities, throughput, and byproducts.
- **Economy/market:** Economy owns typed fictional currency, treasury accounts, ledger receipts/idempotency, and reusable project-finance records. ConstructorBots owns game authorization, pricing policy when specified, physical inventory, logistics, and fulfilment. A ledger receipt is not proof that material was delivered; a physical transfer is not a financial posting. Dynamic market matching is not implemented.
- **Persistence:** versioned authoritative base/scenario state and deterministic restore.
- **Opponent policy:** chooses orders; it does not receive privileged state-transition rules.
- **Simulation:** deterministic command ordering, state transitions, and event publication.
- **Projections/hosts:** rendering, UI, input, audio, networking, persistence adapters, and headless evaluation.


## Resource source, material identity, and processing

The source classification is separate from product identity in inventory. Gatherable sources expose loose material for direct collection; harvestable sources contain attached, growing, or managed output that must be detached; mineable sources hold embedded deposits requiring extraction equipment. Any of these may produce the same `ResourceKind`. `ResourceKind` is therefore not a synonym for acquisition method.

Material progression is a recipe graph: raw collection/extraction → preparation/beneficiation → refinement → components → manufactured goods. These are conceptual processing stages, not a mandatory linear chain or automatic mine-level conversion. Facility tiers improve acquisition capability (tools, throughput, work, power, footprint, and prerequisites); recipes change material identity. Keep source/deposit quality, facility tier, and processing stage as independent dimensions.

Current implementation remains narrower: finite `ResourceMine` stock/rate, assigned mine-road extraction/hauling, typed `Inventory`, and a basic `Recipe` conversion. `ResourceAcquisitionProfile` distinguishes Gather, Harvest, and Mine and stores scenario-defined units-per-work-cycle plus ticks-per-cycle with method/tool validation. `ResourceSource` owns a finite scenario reserve, and `ResourceAcquisitionJob` performs tick-stepped captures into a destination inventory, enforces the required tool, caps final capture at remaining stock, and preflights destination overflow before mutation. If a completed work cycle is blocked by destination overflow, its completed-work marker is retained and the next advance retries the same capture before consuming new work ticks. `Simulation.RegisterResourceSource` now registers the finite source against an existing track node. `Simulation.AcquireResource` requires a vehicle to be co-located, carry the matching collection tool plus cargo-handling capability, and acquire directly into its capacity-limited cargo inventory. A full hold blocks capture without debiting the source; the completed work cycle is retained and retried after unloading. This is a deterministic registered-node integration, not autonomous source routing or a persistent world registry. The demonstration rates are illustrative only; replenishment/regrowth, equipment tiers, Physics-backed deposit composition, and multi-input/output/byproduct processing is now implemented through immutable recipe manifests and atomic inventory application. Recipe inputs, primary outputs, and byproducts are separately declared; batch scaling, input sufficiency, aggregate inventory capacity, and projected per-resource balances are preflighted before any mutation. The original one-input/one-output constructor remains supported, while legacy single-line convenience properties reject multi-line recipes instead of silently choosing a resource. See [Domain Discovery](DOMAIN_DISCOVERY.md) and [issue #26](https://github.com/TrentBest/ConstructorBots/issues/26).


## Compact resource economy

The proposed six-resource roster is Ferric Ore, Silicate, Conductive Ore, Carbonaceous Feedstock, and two fictional periodic-table-style elements: Veyrium (Vy, fictional 119) and Aetherium (Ae, fictional 120). The first four support steel, roads, concrete, motors, power distribution, and electronics; Veyrium enables advanced superconducting/field components; Aetherium supports advanced energy storage. See [Domain Discovery](DOMAIN_DISCOVERY.md) and [issue #27](https://github.com/TrentBest/ConstructorBots/issues/27).

Trees/biomass are optional biome sources, not a universal assumption. Energy is a produced/stored/consumed utility, not a mined ore. Resource source mode (Gather/Harvest/Mine), material identity, recipe output, and energy carrier remain separate concepts. The roster and recipes are proposed; current `ResourceKind` remains `RawOre`, `RefinedAlloy`, and `BridgeKit`, and the six-resource economy is not implemented.

## 04 — First architecture slice

The first proof is a deterministic, headless mine-to-warehouse logistics chain:

1. A mine contains or produces fixture-defined raw resources.
2. A configured mining vehicle extracts and carries cargo to a dump.
3. A transfer vehicle carries cargo to a freight interchange.
4. A freight carrier moves it to a refinery.
5. The refinery transforms the resource and a delivery vehicle moves output to a warehouse.
6. A bridge segment remains closed until explicit construction work and material costs are satisfied.

The track/facility/construction core remains synchronous and command-oriented. MineRoadSystem is a separate bounded exception: its assigned lane advances through explicit discrete ticks for outbound travel, unload, and return. This does not provide concurrent lane scheduling, continuous-time simulation, or road geometry. Scenario quantities remain caller/fixture supplied. Tests cover route validity, tool eligibility, energy, capacity, inventory accounting, handoffs, processing, bridge construction, failure atomicity, deterministic replay, and lane lifecycle transitions.

The first fixture may use one player's network; the architecture must not bake side-specific rules into transitions. Opponents later submit orders through the same command boundary.

## Shared physical cargo handoffs

CargoManifest is an immutable, positive-quantity, multi-resource batch. CargoEndpoint identifies a named mine, facility, or vehicle without assuming a transport mode. CargoTransferReceipt records one completed physical handoff, its carrier, endpoints, and manifest. Simulation.LoadCargo/UnloadCargo preflight all resource quantities and carrier/facility capacity before mutating any inventory; the existing single-resource Load/Unload methods remain convenience wrappers. MineRoadSystem records the same receipt contract when a load leaves a finite mine and when it is unloaded at the receiver.

These receipts are deliberately narrower than a shipment order or journey: they do not reserve a route, schedule a carrier, establish legal ownership, model an interchange between transport modes, or imply delivery to a final destination. They are not Economy ledger receipts. Road, rail, shipping, and air implementations can reuse the manifest and handoff vocabulary while retaining independent movement, eligibility, throughput, and facility rules.

The new implementation and deterministic regression harness are present in CargoContracts.cs, Simulation.cs, MineRoads.cs, and tests/ConstructorBots.Simulation.Tests/Program.cs. Dedicated Simulation [#86](https://github.com/TrentBest/ConstructorBots/actions/runs/47757084877) passed at exact source `807e99893ec2a1139424752a44e4d9171af78786` (.NET 10 build, 0 warnings/errors, deterministic harness). Pages [#185](https://github.com/TrentBest/ConstructorBots/actions/runs/47757085144) uploaded the cargo-ledger experience at that exact source. Pages [#191](https://github.com/TrentBest/ConstructorBots/actions/runs/47757306668) passed the strengthened projection gates for eight core-chain and ten mine-road receipts and uploaded the artifact at exact source `232569c945481563c05e2f3125bc554f0cac31a5`; deployment was skipped.

## 05 — Neighboring systems

- **Economy:** required financial-domain dependency, tracked in [ConstructorBots #16](https://github.com/TrentBest/ConstructorBots/issues/16) and [Economy #37](https://github.com/TrentBest/TheSingularityWorkshop.Economy/issues/37). Economy owns simulated currency, treasury/ledger receipts and reusable project-finance primitives; ConstructorBots retains game policy and all physical simulation state. The source dependency is implemented as a Git submodule pinned to an exact Economy development commit; simulation and Pages CI initialize submodules recursively. ConstructionTreasury is the first source-level consumer. The current adapter supports finite scenario capitalization, approved-budget-bounded project allocation, idempotent supplier-account settlement, and receipt inspection; it does not place orders, deliver stock, or implement a full procurement lifecycle. Simulation runs [#72](https://github.com/TrentBest/ConstructorBots/actions/runs/47754139259) and [#73](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351549) passed the adapter and deterministic finance fixture. Pages run [#147](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351831) validated the financial projection; Pages run [#154](https://github.com/TrentBest/ConstructorBots/actions/runs/47754550802) validated the final six-station visitor experience. A supplier-settlement exact-replay/conflicting-operation-ID regression was added at `0ef94bed5e776a40a2b3b2259bd7733c47baeb8c`; Pages #155 executed that exact-source harness successfully, while dedicated Simulation #74 passed that exact source with a .NET 10 build (0 warnings/errors) and the deterministic harness. Simulation #75 passed at exact source `b45ad722ab5d671553443872c933c7c546c204e6`, adding original/replayed funding and supplier receipts to the scenario report while preserving five ledger entries. Pages #156 validated and uploaded the refreshed six-station artifact at `4de25b485fceae8253ed71a848d941e7c4fbc72e`; the follow-on finance evidence-card refresh is being validated by Pages #163. The tested adapter source is `6c6e75d971fc77af8c6c52f8bed066ede5bd4c36`; the latest verified artifact source is `4de25b485fceae8253ed71a848d941e7c4fbc72e`; the follow-on finance evidence-card refresh is being validated by Pages #163.
- **FSM_Execution:** general workflow execution authority; it is not the game simulation.
- **MicroBundleRepository / Experiences:** potential future artifact/experience handoff only if a real game contract requires it.
- **StoryBuilder:** shared narrative grammar and destination continuity; no runtime dependency.

Add a dependency only when an actual source-level consumer and tests establish the contract and lifecycle.

## 06 — Implemented headless contract (current slice)

The source-backed implementation is in `src/ConstructorBots.Simulation/Simulation.cs`:

- `TrackNetwork` stores registered `TrackNode` records with integer X/Y coordinates and discrete vertical layers. `TrackSegment` records two endpoint IDs and a layer; both endpoints must be registered on that layer. `FindRoute` uses a deterministic Dijkstra-style search to choose the lowest sum of fixture-defined energy costs among open segments; equal-cost choices are resolved deterministically by node and segment ordering. Ordered route resolution rejects unknown, disconnected, empty, or closed paths. Vehicle-specific battery sufficiency is checked by `Simulation.Move` when the route is executed.
- Unshared interior geometric crossings on the same layer are rejected; a controlled at-grade junction is traversable only when the route is explicitly split at a registered shared graph node and uses its reservation lifecycle. A crossing between layers is allowed only when the upper segment declares bridge construction. The upper segment remains closed until its material/work threshold is met. This is a deliberately small straight-edge geometry contract, not terrain, ramp, clearance, support, collision, or traffic simulation.
- `Vehicle` carries role metadata, an explicit tool bitset, node, battery capacity/current energy, cargo capacity, and typed cargo. Mining requires a mining-drill tool; loading/unloading requires cargo-handling capability. Roles are not yet a full chassis/loadout compatibility system.
- `Facility` owns typed inventory. Loading/unloading require co-location and preserve quantities. Inventory/capacity checks are performed before mutation to avoid partial transfers.
- `Simulation` applies ordinary track-network extraction, movement, loading/unloading, recipe conversion, and bridge work synchronously in caller-supplied order. Registered at-grade junction passages use a separate reservation-gated, tick-stepped lifecycle (`RequestIntersectionPassage` / `AdvanceTrafficTick`) that cannot be bypassed by `Simulation.Move`. Accepted transitions append deterministic events. `MineRoadSystem` owns a separate `BeginDeliveryCycle` / `AdvanceLane` lifecycle that advances one assigned mine-road trip in discrete ticks. A vehicle may be assigned to at most one mine-road lane at a time; assignment checks the entire registered lane set before committing ownership. Lane occupancy is exclusive per lane, and vehicle ownership is exclusive across lanes. This does not yet model shared road geometry or a global dispatch scheduler.
- `ConstructionSystem` separates project work completion from operational realization. Factory-manufactured construction units are registered as requiring commissioning; `ConstructionUnitCommissioningTraversal` executes a factory-origin route through authoritative `Simulation.Move`, then issues a one-shot receipt bound to the exact unit, kind, factory, route, and destination. `CommissionUnit` consumes that receipt before setting `Vehicle.IsCommissioned`. `Advance` admits only commissioned project crews and rejects an uncommissioned assigned unit before material commitment or work progression. `PrimaryLanderCommandAuthority` applies the same commissioned-state requirement before granting active bot command capacity. `RealizeFacility` still requires `WorkComplete`, creates one typed `Facility` at the project's site, and returns the same facility for an exact replay; conflicting output identity is rejected. This is an explicit first realization adapter, not a general archetype compiler or infrastructure realization system.
- `Recipe` and scenario quantities are supplied by the caller. No universal balance constants are embedded in the engine.
- Bridge work computes its next progress before consuming materials, preventing arithmetic failure from consuming stock without advancing construction.

The executable harness is `tests/ConstructorBots.Simulation.Tests/Program.cs`. It runs without third-party test packages and exercises the full mine-to-warehouse event trace, minimum-energy route selection and deterministic tie-breaking, closed-bridge route exclusion and post-build access, vehicle tool eligibility, registered-node placement, spatial topology, same-layer crossing rejection, bridge-required upper crossings, capacity/inventory/energy failures, bridge gating, failure atomicity, and repeatable full-scenario replay. Simulation run [#27](https://github.com/TrentBest/ConstructorBots/actions/runs/47722519568) passed at exact source `dd72aaadf22ef60f8173f44d161f5039c6498b2d`: .NET 10 build, 0 warnings/errors, 31 assertions. The tests include minimum-energy path selection, deterministic tie-breaking, and bridge-aware route exclusion/reopening. Simulation run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47721856822) verified exact source `749ae5e432e8f515c073343409bb675d2647adf5`: .NET 10 build, 0 warnings/errors, and 27 assertions, including T-junction and collinear-overlap rejection. Pages run [#65](https://github.com/TrentBest/ConstructorBots/actions/runs/47721857274) at the same SHA generated the topology-aware report and uploaded the artifact. Pages run [#78](https://github.com/TrentBest/ConstructorBots/actions/runs/47722606430) succeeded at `55207a1dfc86a504743078bd34e096bb3e13051c`, validating and uploading the SVG map and planned-route highlight artifact; deployment was skipped. The initial design-plan implementation passed Simulation run [#33](https://github.com/TrentBest/ConstructorBots/actions/runs/47726129271) and Pages run [#84](https://github.com/TrentBest/ConstructorBots/actions/runs/47726129823) at exact source `5cf8ad1af233352875a1185296cd65bd8ea21ae2`: .NET 10 build, 0 warnings/errors, 37 assertions. The expanded safe-revision/selective-removal contract passed Simulation run [#35](https://github.com/TrentBest/ConstructorBots/actions/runs/47726314657) and Pages run [#86](https://github.com/TrentBest/ConstructorBots/actions/runs/47726315025) at exact source `25df45abe2151a5503fa95d2f948212da14d56cd`: .NET 10 build, 0 warnings/errors, 42 assertions. The later scenario projection includes three unrealized design structures, one planned connection, and one retained footprint conflict. Simulation run [#38](https://github.com/TrentBest/ConstructorBots/actions/runs/47726838385) passed 44 assertions at exact source `6c62b9608dfdc828c93cfc7dcfaccd1ae5bf313c`; Pages run [#94](https://github.com/TrentBest/ConstructorBots/actions/runs/47726867274) validated the design projection and uploaded the artifact at exact source `eac9390afde1e50f9f9897dd1ac3561683a8edd5`. Deployment was skipped. The Pages workflow also ran a headless Chromium acceptance test against the packaged static site. It exercised both order lifecycles, the incomplete-manifest hold, crane-gated paving, service-hauler commissioning, and mine delivery; it reported no browser/runtime/network errors and captured the full-page smoke-preview.png in artifact 16354225649.

## 07 — Design authority and realization boundary

`DesignPlan` is an independent, serializable spatial-intent model. A `DesignElement` records an arbitrary stable archetype ID, integer footprint, and named ports; a `DesignConnection` records a planned link between two declared ports. Placement does not require a registered transport node, a known implementation archetype, available materials, a factory, or an available construction bot. This is intentional: the design layer describes what the player wants to exist, not what the current economy can realize.

Footprint overlaps are retained and surfaced through `FindFootprintConflicts()` rather than rejecting placement. `Revise` changes an existing element only if its connected ports remain valid; `Disconnect` selectively removes a planned link; `Remove` deletes an element and its dependent links. Failed revisions leave the previous design unchanged. This lets the player preserve competing layouts and iterate without losing earlier intent. Plans serialize/restore using `constructorbots.design-plan.v1`; unsupported schema identifiers fail closed. Every successful design mutation advances a monotonic `Revision` included in JSON persistence and the source-derived Pages report; rejected operations and no-op removals leave it unchanged. This revision identifies the plan's edit sequence only—it is not a terrain/world revision, geometry-validation approval, or construction state. `Simulation.Design` exposes the current plan alongside the operational logistics network. The Pages scenario report projects design elements, planned links, and retained footprint conflicts separately from operational track. Dashed amber outlines/links indicate unrealized design intent; conflicted footprints are marked distinctly. The design document is not yet a complete persistent world save.

Construction remains a separate domain boundary: a future project must translate a selected design element into explicit prerequisites, materials, work, eligible construction machinery, and a resulting operational entity. A planned connection is not an operational track segment; only realized infrastructure may enter movement and route planning. None of the material, factory, constructor, or project realization rules are implemented by this design-plan slice.

## 08 — Conceptual data flow

```text
Mine → Mining Vehicle → Resource Dump
                         |
                         v
                Transfer Vehicle
                         |
                         v
                 Freight Interchange
                         |
                         v
               Freight Vehicle / Train
                         |
                         v
                     Refinery
                         |
                         v
                    Warehouse
                         |
                         v
              Construction / Upgrades

Track network constrains every vehicle leg.
A bridge-gated segment cannot be traversed until its work threshold is met.
Battery, capacity, inventory, and facility throughput constrain the flow.
```

This is a conceptual domain flow. The current implementation covers a subset of these transitions; it does not yet model autonomous logistics orders, facility throughput, or timed production.

## 09 — Explicitly unimplemented contracts

- Terrain, curved/graded track geometry, ramps, clearance, structural support, and full collision/occupancy rules; the current junction is a single explicitly registered conflict zone, not general junction geometry.
- Autonomous route assignment, multi-junction policy, network-wide occupancy, collision, blocking, deadlock, and general traffic scheduling.
- Chassis/module slots, full loadout compatibility, tool upgrades, and role-specific movement constraints.
- Battery depletion over time, charging facilities, and recharge logistics.
- Cargo batch identity, ownership, provenance, and persistent transfer ledger.
- Facility production rates, throughput, storage limits, timed recipe scheduling, and automated factory queues.
- Design-to-construction project work is partially implemented: factory-manufactured typed units now require factory-provenance-bound route commissioning before production crew admission; project progress requires commissioned equipment, physical network delivery, site-specific equipment/material manifests, deterministic progress to `WorkComplete`, and exclusive reservation of distinct construction units by unfinished projects (released when work completes). The Primary Lander active command roster also rejects uncommissioned bots. Exact-source Simulation #49219587307 and Pages #49219587889 passed at `f91f7a366e070b11ed7bde531c6c2ab0f4447e7b`; the Pages artifact was uploaded and deployment skipped. Remaining cross-domain operational admission surfaces, process-restart persistence, prerequisite/technology evaluation, automated factory queues, specialized machine work rates, and archetype-to-operational-entity realization remain open.
- Finite physics-derived deposits, depletion/research recovery, economy, dynamic market, persistent planetary world state, generated maps, and multiplayer.
- Opponent policies, combat, defenses, factories, war-bot production, and renderer integration.

Do not hide these rules in renderer code or scenario-specific magic numbers.

## 10 — Roadmap from the current slice

1. Extend vehicle capabilities and loadout compatibility behind tests.
2. Extend the initial integer-coordinate/layer crossing contract with ramps, terrain/grade, and validated physical geometry; expand from the current single registered conflict zone to general traffic/occupancy only behind explicit movement and replay tests.
3. Define explicit logistics orders and deterministic step/traffic semantics.
5. Add transport modes, economy, persistence, and strategic engagements in bounded issues.
6. Coordinate map-specific ancient constructors and lore with StoryBuilder without creating a runtime dependency.


## 11 — Construction system (implemented first slice)

`src/ConstructorBots.Simulation/Construction.cs` introduces a construction domain separate from the design plan and the operational logistics simulation:

- `ConstructionFactory` owns typed inventory at a registered network node. `ManufactureUnit` validates an explicit positive recipe, consumes its material inputs, creates a vehicle at the factory node, and registers a typed `ConstructionUnit` (construction bot, crane, or concrete truck). Units are not spawned at a construction site.
- `ConstructionProject` selects an existing design element and records a target site facility, exact per-kind unit counts, required site materials, and required work. It does not delete or mutate the independent design plan.
- `Advance` counts only registered units whose vehicles are physically co-located with the site facility. Missing equipment yields `WaitingForEquipment`; once equipment is present, missing site inventory yields `WaitingForMaterials`. The required material manifest is committed once, then deterministic work units advance to `InProgress` and `WorkComplete`. Before work begins, the project claims a deterministic set of distinct, co-located units. Those units are reserved against every other unfinished project, preventing one crane or bot from satisfying multiple active manifests. A completed project releases its crew for subsequent projects; a reserved unit that leaves the site stalls its project until it returns.
- Units use the existing `Simulation.Move` path, so delivery is constrained by registered nodes, open track segments, and battery energy. The current example manifest is 1 construction bot, 2 cranes, and 6 concrete trucks; counts are project data, not universal constants.
- Construction transitions append to the simulation event trace.

Simulation run [#42](https://github.com/TrentBest/ConstructorBots/actions/runs/47727951544) passed the .NET 10 build and 53 executable assertions at exact source `670317e4e0932812addfc8e1743239cb537b5e6f`. Tests prove material-backed factory manufacture, physical delivery of all nine machines, rejection of progress before machinery/material readiness, and deterministic work completion while retaining the design. Simulation run [#66](https://github.com/TrentBest/ConstructorBots/actions/runs/47749246678) passed 81 assertions at exact source `4648c1fe9fd9076011d425c0677122082e75c55e`, including cross-project crew exclusivity, stall/resume when an assigned machine leaves and returns, and release-on-completion. Pages run [#139](https://github.com/TrentBest/ConstructorBots/actions/runs/47749500167) validated and uploaded the matching scenario report; deployment was skipped. This is deliberately only the first slice: project/world persistence, prerequisite/technology evaluation, automatic production queues, specialized vehicle movement/work-rate models, and design-archetype-to-operational-entity realization remain outstanding. `WorkComplete` is not yet equivalent to a facility/track being materialized.


## 07 — Mine-road production and transport

MineRoadSystem is a separate road/service-lane contract, not a TrackSegment alias. It registers a finite ResourceMine with resource identity, stock, and extraction-per-cycle rate; connects that mine to one explicit facility transfer point with a free dirt lane; and assigns one compatible vehicle profile to the lane. The lane's road specification and receiver throughput are explicit fixture inputs.

DeliverCycle checks tool compatibility, empty starting cargo, vehicle staging, road gross/payload limits, mine stock/rate, vehicle cargo capacity, and receiver throughput before applying the deterministic delivery. The vehicle is recorded at the receiver for unload and returns to the mine endpoint with empty cargo. The result reports the trip's fixture-derived travel ticks. The starter dirt connection costs zero materials/work. A pavement upgrade consumes its declared material once, closes the lane while work advances, and switches the lane to its supplied paved specification only when required work is complete.

The tested fixture demonstrates a mine with 100 units and 30 units/cycle, a receiver throughput of 50, and a vehicle profile with 4 empty weight / 1 weight per cargo unit. Its scenario-provided dirt specification permits 12 gross / 8 payload at 4 ticks one-way; pavement permits 48 gross / 36 payload at 2 ticks one-way. The dirt cycle delivers 8, then paved cycles deliver 30, 30, 30, and 2. The mine is depleted exactly and the receiver holds all 100 units. `BeginDeliveryCycle` extracts and loads the hauler and begins the outbound leg; `AdvanceLane` consumes discrete ticks, unloads at the named receiver, and advances the return leg. The lane remains occupied for the full trip. If unloading is blocked by receiver capacity, no cargo or vehicle movement is committed; the trip remains active and can resume when capacity is restored. Mine level is now derived from completed paved lanes through MineRoadSystem.GetMineLevel; GetQualifyingLaneIds exposes the stable contributing lane identities. Dirt-only or in-progress pavement lanes do not count, and adding a lane does not directly increase mine level until its pavement work completes. `DeliverCycle` is a convenience wrapper over this lifecycle. Simulation run [#60](https://github.com/TrentBest/ConstructorBots/actions/runs/47737912776) passed 77 assertions with .NET 10, 0 warnings/errors, at exact source `73ac4d9f05611821b28782382a422370e093b99a`. Pages run [#127](https://github.com/TrentBest/ConstructorBots/actions/runs/47737947427) validated and uploaded the tick-stepped mine-road lifecycle projection at exact Pages source `09a2276c28d045f49f3c56f717be55609c79edb4`; deployment was skipped.

**Limits:** the lane now advances through explicit integer ticks. BeginDeliveryCycle creates an outbound trip and loads the vehicle; AdvanceLane advances the outbound leg, commits the receiver handoff only when capacity is available, then advances the return leg. The lane remains occupied by its assigned hauler for the entire trip. A failed receiver credit leaves the trip at the transfer boundary with cargo intact and retryable. DeliverCycle is a convenience wrapper that advances all trip ticks. This is not a multi-lane traffic scheduler, intermediate road-geometry simulation, terrain/grade model, or chassis/wheel/module taxonomy. It does not claim a Physics-derived deposit profile or save-game persistence. Road class values and extraction rates remain scenario data, not universal balance.

## 09 — Financial adapter boundary

`ConstructionTreasury` composes Economy's `SimulationLedger`, `SimulatedCurrency`, `SimulationAccount`, `CapitalProject`, and approved `ProjectBudgetBaseline` contracts. The adapter registers same-currency project and payee accounts, issues finite scenario capital, bounds project allocations by the approved baseline total, and pays registered suppliers from project escrow. Exact retries return Economy's original receipt; conflicting reuse is rejected by the ledger. The adapter does not mint physical stock, order goods, or advance logistics. Tests verify financial balance conservation, budget limits, currency safety, operation idempotency, and that supplier settlement leaves the simulation's physical inventory unchanged.

## 10 — World construction and cross-repository physics

The next domain extension is tracked in [issue #17](https://github.com/TrentBest/ConstructorBots/issues/17). It introduces player-authored extraction-site placement, facility blueprints, road/rail corridor intent, terrain-aware validation, and explicit bridge/crossing construction. Proposed alignment, constructed infrastructure, and operational route eligibility must remain distinct states. A bridge is a typed construction asset with geometry, span, supports/abutments, deck profile, clearance, material/work requirements, and vehicle/load eligibility; the current `TrackSegment.RequiresBridge` gate is only a narrow route-availability fixture, not that domain model.

Physics is authoritative for terrain/material/elevation/solid-volume and water measurements. ConstructorBots consumes those facts to evaluate player designs and owns facility/project/gameplay state. The existing Physics development sources include an immutable cell-centred `TerrainHeightField2D`, stable-ID radial terrain authoring operations, sparse chunked `SparseMaterialVoxelVolume3d`, and a bounded fixed-bed shallow-water solver. These capabilities have different dimensional and physical scopes: the height field cannot represent caves/overhangs; voxel material IDs do not themselves define geotechnical properties; fixed-bed shallow water is not a river-network/navigability model. Cross-repository integration must declare coordinate frame, units, vertical datum, resolution, bounds, and conversion/tolerance rules. If Physics cannot answer cut/fill, slope, support, or navigability questions from an implemented model, ConstructorBots must surface unknown/unsupported rather than inventing values.

CreatorNetwork may publish and deliver finalized cinematic/mesh/media artifacts with provenance and rights declarations after its trust/rights gate is satisfied. It does not author geometry, establish physical correctness, or grant runtime attachment authorization. Rendering/authoring hosts remain presentation and interaction adapters. The 100,000+ bot goal remains a target governed by issue #8; visibility and render cadence must not control authoritative simulation existence or progression.

### Road visual fixture and rendering boundary

`CorridorVisualFixtureAssertions` in the simulation test harness owns a deterministic five-node/four-segment yard fixture for visual review. It preserves stable endpoint identity, a four-approach registered at-grade junction, dirt/pavement examples, and the owner-established red/orange/green/solid state-key samples. The state labels are fixture metadata, not a claim that every road segment has a runtime construction lifecycle. Coordinates are integer design-grid values only; widths, lanes, shoulders, grade, terrain, clearance, and material properties are not supplied. The fixture includes one tick-stepped at-grade occupancy snapshot: an occupied vehicle in the junction conflict zone and an opposing queued request. It does not claim continuous positions along road spans; the full traffic lifecycle remains covered by the separate executable intersection projection.

The same fixture revision is the required input for both the restrained engineering and physical industrial treatments. ConstructorBots owns its topology and state labels; Renderer owns observer-facing semantic representation and detail selection; Visualize owns backend manifestation and deterministic capture tests. The local Pages exhibit exposes the source fixture and state key but does not impersonate either renderer output. See [ConstructorBots #24](https://github.com/TrentBest/ConstructorBots/issues/24), [Renderer #40](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/40), and [Visualize #57](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/57).


## 07 — Ancient constructors and world persistence boundary

The first ancient-constructor contract is map-scoped. `AncientConstructorRegistry` binds a roster to one map identity, validates its map-local restoration facility, records faction/lineage provenance, and gates restoration on explicit materials and work. Discovery is idempotent; restoration material commitment and completion are recorded once; partial work is retained. The restored capability is an identifier, not yet an applied gameplay modifier.

This registry is not a complete persistent world. It does not serialize map state or preserve it across process restarts. WorldMapCatalog separately provides in-memory map switching and inactive-map command rejection, but it does not provide a general simulation clock or offline pause/resume. Ancient-wonder bonuses and the two factions' ongoing war also remain future contracts in [Persistent Worlds and Ancient Wonders](PERSISTENT_WORLDS_AND_ANCIENT_WONDERS.md). Simulation [#92](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328454) passed at exact source `a845988c33b3b6fdda2ece8bcc1b703bb28ba194` (.NET 10, 0 warnings/errors); Pages [#202](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328837) validated the same source and uploaded the artifact; deployment was skipped.


## 16 — Independent world-map sessions

`WorldMapCatalog` owns stable map identities and one independent `Simulation` instance per registered map. Access mode is explicit: starting maps are immediately available, progression-gated maps require the declared progression reference, and optional-purchase maps require an externally verified entitlement receipt identifier. The catalog does not contact a store or process payment.

Only the selected map is addressable through `RunActive` or `RunMap`; explicitly targeting an inactive map is rejected before the command executes. Switching changes the active map ID and retains each inactive simulation object in memory. This provides an initial command-routing and session-retention contract, not durable world persistence. Full save/load must serialize all authoritative map state (network geometry and bridge work, facilities/inventories, vehicles/cargo/energy, design plans, construction projects/crews, mine-road trips and upgrades, ancient constructor lifecycle, and event/provenance records) under a versioned schema before it can be described as a complete world save. The current simulation has no general world clock, so offline advancement and scheduler pause/resume remain future contracts.

Simulation #97/#101 and Pages #209/#218 passed the map-session source and regression gates. Pages #218 validated the deterministic three-map roster projection and uploaded the artifact; deployment was skipped. The roster is a test fixture, not live player save data.

The catalog's purchase-entitlement method records a verified external grant; it is not a payment integration. Map access metadata, player progression, purchase entitlements, and map-local simulation state remain separate domains.


## 17 — Typed logistics destinations

`LogisticsDestinationRegistry` registers stable destination IDs against existing simulation facilities. A pallet is a distinct `FacilityKind.Pallet` destination with dirt as its minimum road-access class; paved access also satisfies that requirement. A warehouse is a `FacilityKind.Warehouse` destination and requires pavement. Each destination has a scenario-defined aggregate storage capacity across all resource kinds. `EnsureCanReceive` preflights both aggregate capacity and per-resource integer overflow without mutating the inventory.

`MineRoadSystem` exposes the same registry and `ConnectDestinationRoad` binds a lane to a typed destination. Dispatch checks the lane's current surface against the destination's minimum access class and preflights aggregate storage capacity before extracting finite mine stock. Arrival repeats the capacity/access check before unloading, so a receiver that fills while a vehicle is outbound cannot cause cargo loss; the active trip and cargo remain available for retry. Tests cover a dirt lane delivering to a pallet, a dirt lane being rejected by a warehouse without extracting stock, paving that lane to unlock warehouse service, and pallet capacity rejection without changing mine stock or vehicle cargo. Simulation #116 and Pages #236 passed at exact source `3b4d95bbb463b5935ffd1aa91f0a8972cce758dc`; Pages uploaded the artifact and skipped deployment.

The remaining logistics gaps are an in-place pallet-to-warehouse upgrade lifecycle, explicit onward lanes and multi-hop cargo receipts to depots/shipyards/spaceports, concurrent traffic scheduling, and a Pages visualization of these destination assignments. See [issue #18](https://github.com/TrentBest/ConstructorBots/issues/18).


## 09 — Typed destination progression

`LogisticsDestinationRegistry` binds a stable destination ID to a typed facility, node, access class, and aggregate storage capacity. `MineRoadSystem.BeginPalletWarehouseUpgrade` adds an explicit material-and-work lifecycle for the pallet-to-warehouse progression:

- At least one service lane must be connected to the pallet.
- Every serving lane must already be paved, idle, and outside an active lane upgrade.
- The requested warehouse capacity must hold all existing pallet inventory.
- Required material is consumed at upgrade start; the facility and destination remain pallets while work is partial, and lane deliveries are paused without extracting or loading cargo.
- Completion changes the existing facility kind and destination kind in place, preserving their IDs, node, and inventory while switching access to paved-only and applying the new capacity.

The transition is atomic at completion from the simulation's perspective: the destination is not exposed as a warehouse before work reaches its requirement. This remains a narrow domain lifecycle and does not yet reuse the general `ConstructionSystem` project/crew machinery. Exact-source evidence: Simulation [#125](https://github.com/TrentBest/ConstructorBots/actions/runs/47933888378) and Pages [#245](https://github.com/TrentBest/ConstructorBots/actions/runs/47933889465), both at `003aae7dfb6f37cf14358ed58e6222ed639bd287`; Pages uploaded an artifact and skipped deployment.


## 18 — Mine level is operational capacity

A paved lane is infrastructure, but it is not productive capacity until an eligible service vehicle is assigned. `MineRoadLane.IsOperational` is derived from completed pavement, the absence of an active lane upgrade, and an assigned vehicle. `MineRoadSystem.GetMineLevel` and `GetQualifyingLaneIds` count only those operational lanes; neither mine level nor lane count is manually assigned. A second paved lane without its own hauler does not increase the mine level. The deterministic scenario now uses two distinct haulers to prove level two, and the Pages scenario projection carries the operational flag for every lane. Simulation [#126](https://github.com/TrentBest/ConstructorBots/actions/runs/47934971977) passed at exact source `99f61b34104e46562ffad01842d812a2ba620dbb`; Pages [#247](https://github.com/TrentBest/ConstructorBots/actions/runs/47935068471) validated and uploaded the projection at exact source `eefd7e536627dbe72f246c88f8dbd0ed4bc8ac71`; deployment was skipped. This is still a fixture-level service-lane rule: it does not yet prove terrain-valid geometry, concurrent traffic, or a constructed lane project.

## 19 — Construction-backed mine-road paving

Mine-road pavement can now be advanced by an existing `ConstructionSystem` project through the overloads `MineRoadSystem.BeginPavementUpgrade(laneId, construction, projectId)` and `AdvancePavementUpgrade(laneId, construction, workUnits)`. The adapter binds one unused project to one idle, unassigned dirt lane and requires the project's site facility to be staged at the lane's mine endpoint. It does not copy or separately consume the project's material manifest: ConstructionSystem remains authoritative for eligible manufactured units, exclusive crew reservation, site materials, and work completion. The lane remains dirt and unavailable while the project is waiting or in progress; it becomes paved only when the bound project reaches `WorkComplete`. The lane retains the project ID and mirrors project work for inspection.

The deterministic destination assertions now construct a crane at a factory, stage a material-backed project at the mine endpoint, and prove partial work leaves the lane dirt while completion changes it to pavement with the exact assigned crew and consumed material evidence. This closes the earlier split between fixture-only lane upgrade work and the general construction-project lifecycle.

Scope remains intentionally bounded: the adapter binds a project to a lane but does not yet realize player-authored road geometry, terrain/corridor footprints, intersections, or traffic capacity. The existing direct material/work upgrade remains available for legacy deterministic fixtures; new domain scenarios should prefer the project-backed path when construction equipment and manifests are part of the intended proof.


## 20 — Finite fleet contention across mine-road projects

The mine-road adapter composes with `ConstructionSystem`'s exclusive crew reservation rather than introducing a second fleet model. Two independently bound lane projects can compete for one manufactured construction unit. The first project advanced reserves that unit; the other remains `WaitingForEquipment`, has no assigned crew, and leaves its lane dirt. Once the first project reaches `WorkComplete`, its reservation is released and the waiting project may claim the same unit. Its lane remains dirt until that project's own work reaches `WorkComplete`. The deterministic regression exercises both lanes and the exact shared crane. This proves finite reservation/reuse, not a dispatch queue, multi-unit capability optimization, or specialized machine productivity. Simulation [#131](https://github.com/TrentBest/ConstructorBots/actions/runs/47936906422) passed the .NET 10 build and deterministic harness at exact source `c32ba77ae3239efb7a27d7e4d49a5f202169b0ec`; Pages [#254](https://github.com/TrentBest/ConstructorBots/actions/runs/47936907769) validated the visitor experience, ran the source-derived projection, and uploaded the artifact from that same source. Deployment was skipped.


## Construction design snapshots

Creating a `ConstructionProject` captures the referenced `DesignElement` as an immutable value, including a defensive read-only copy of its declared ports, plus the plan-wide `DesignPlan.Revision` observed at creation. Subsequent edits to the live design plan do not silently rewrite the project's construction intent; work and explicit realization continue to refer to the captured snapshot. The captured plan revision is provenance only, not an element-specific version, geometry approval, construction authorization, or operational-network revision. The current design plan and each project's captured design are distinct records. This slice does not yet implement formal reapproval, cancellation, or automatic reconciliation when a blueprint changes.


## Construction authorization boundary

A newly created `ConstructionProject` starts in `AwaitingApproval`. `ConstructionSystem.ApproveProject` explicitly authorizes the project's immutable `DesignSnapshot` and records `ApprovedDesignPlanRevision`, which is the plan-wide revision captured when the project was created. Calling `Advance` before approval records an awaiting-approval event and performs no equipment reservation, material commitment, or work. Approval is idempotent for an already approved project. The approved revision is provenance for the captured project intent; it is not a per-element revision and does not mean that geometry, terrain, cut/fill, underground conditions, clearance, or structural safety have been validated. Physics remains the authority for world measurements and physical validation. Project-backed `MineRoadSystem` lane upgrades also require approval before the lane can enter its upgrading state, keeping unapproved infrastructure in the planned state. Construction authorization and physical validation are separate contracts; no Physics validation adapter is implied by this change.

## Finite-fleet contention evidence

`ConstructionSystem` retains exclusive machine reservations while a project is in progress and releases them at completion. The Pages scenario now captures the intermediate contention state before completion/release: a foundry project reserves nine distinct machines, while a second project requiring one crane remains `WaitingForEquipment` with zero assigned units. The report separates this historical contention snapshot from each project's final state, so the later crew release/reuse does not erase the evidence or misrepresent final reservations. This remains deterministic scenario evidence; it is not automated dispatch, a live fleet monitor, or a claim of specialized machine productivity.


## Player-authored corridor intent and world-snapshot binding

`CorridorDesign.cs` defines a host-neutral, immutable design object for an ordered road or rail alignment. `WorldSnapshotReference` pins the intent to world, region, snapshot, coordinate frame, length unit, elevation datum, vertical-axis convention, and world revision. Waypoints are integer gameplay coordinates interpreted only under that declared reference. The constructor rejects undefined transport-mode enum values rather than allowing an invalid mode into a persisted or projected alignment. A corridor revision is created with optimistic expected-revision checking; prior revisions remain unchanged, and an explicit re-survey can bind the new revision to a different snapshot. Each revision derives one `CorridorDesignSegment` for every adjacent waypoint pair. Segment IDs include the parent corridor ID and revision, and each segment carries its ordinal, zero-based endpoint waypoint indices, and exact design-coordinate endpoints. The IDs are deliberately revision-scoped: physical evidence attached to an older alignment must not silently attach to an edited one. These segments carry no physical length, grade, or terrain measurement.

This is a strict ownership seam, not a Physics adapter implementation. ConstructorBots owns the player's alignment, endpoint ports, design revision, and later construction authorization. Physics owns authoritative terrain/material/water facts and supported measurements. No slope, clearance, cut/fill, occupancy, waterway, or structural result is inferred by this type. A stale or absent Physics snapshot must eventually fail closed at the validation adapter rather than produce guessed values.

**Route-edit identity boundary (source-checked):** the current implementation gives each segment a revision-scoped ID derived from corridor ID, revision, and ordinal. This is intentionally safe for evidence invalidation, but it is not a persistent logical identity across edits: even an unchanged span receives a new ID after `Revise`. The player editor must not treat those IDs as stable across revisions. The next design step is to separate stable logical segment identity from revision-scoped segment/evaluation identity, with explicit lineage supplied for split/merge edits. Identity must not be guessed from ordinal or coordinate equality. Optimistic revision checks and exact-snapshot evidence binding remain mandatory. No drag-to-connect, bend editor, or editable route topology is implemented by this corridor type.


## World Foundry corridor projection

The deterministic scenario report now constructs a CorridorAlignment against an explicit WorldSnapshotReference and emits a typed constructorbots.corridor-design-projection.v1 record. The record preserves endpoint port IDs, corridor mode and revision, ordered integer waypoints, revision-scoped adjacent-waypoint segment IDs and endpoints, world/region/snapshot identity, coordinate frame, length unit, elevation datum, vertical-axis convention, and world revision. The Pages workflow validates the complete fixture, segment ordering and revision binding, and requires evaluation=NotEvaluated and constructionState=DesignIntentOnly.

The Execution Yard renders the alignment as a distinct dashed overlay and exposes its snapshot provenance in a dedicated World Foundry panel. This is a deterministic design fixture, not a live user-authored edit, survey, or build command. The display intentionally refuses to imply terrain fit, grade, earthworks, crossing clearance, or traversability. Physics remains the owner of authoritative measurements; integration waits for its supported evidence contract.


## Physics corridor evidence integration gate

The inspected Physics development foundations include immutable cell-centred `TerrainHeightField2D` snapshots with explicit coordinate frame, datum, unit, spacing, sampling, and normal calculation; immutable geological height-field revisions; provenance-bound sparse geological volume revisions; and sparse binary solid occupancy. These are reusable foundations, not yet a single consumer-ready corridor-evaluation contract. See [Physics corridor integration contract](PHYSICS_CORRIDOR_INTEGRATION_CONTRACT.md) for the required versioned snapshot identity, spatial metadata, coverage, explicit outcomes, measurement provenance, and invalidation semantics. ConstructorBots will not add a guessed Physics dependency or treat unsupported/partial evidence as a passing evaluation.


## Time-only layout reconfiguration

`LayoutReconfigurationSystem` treats repositioning as a deterministic work project rather than an instantaneous edit or a material purchase. `BeginRelocation` captures the selected `DesignElement`, its ports/footprint/archetype, and the plan revision observed at project creation, then records a target coordinate and explicit work requirement. `Advance` retains the source footprint throughout partial work and applies the new coordinates only at completion. The plan revision advances once at completion. No inventory, construction-factory stock, or crew is consumed; the caller-supplied work amount is the only project cost in this slice.

Before every advance, the system compares the current element with the captured source snapshot. An intervening edit to that element marks the project terminally `Stale`, records an event, and rejects the command without advancing its work; the stale project releases the element for a corrected move. Unrelated plan edits do not invalidate the move. A completed move does not discard footprint overlaps; the existing conflict query remains the authority for showing competing layout intent.

**Boundary:** `LayoutReconfigurationSystem` still moves authored `DesignElement` records only. Operational movement is implemented separately by `OperationalRelocationSystem`: it moves non-mine `Facility` and `ConstructionFactory` node bindings through explicit work projects. A facility remains at its source during partial work; connected mine-road lanes are closed, then their transfer node and registered logistics destination are rebound atomically at completion. Facility inventory and factory stock remain attached to the moved asset. Factory manufacture and facility operations are blocked during the move. Vehicles remain at their original nodes and are never teleported. Mines/deposits and `CorridorAlignment` geometry are excluded pending dedicated spatial contracts. Simulation [#47961897161](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897161) passed the .NET 10 build and pallet/warehouse/factory relocation assertions—including vehicle-position and no-material checks—at exact source `b9d5fa949bc459edd63f49868a843eedffa7f006`; Pages [#47961897491](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897491) validated the Field Manual and three-asset projection and uploaded artifact `16124236010` (38,004 bytes, SHA-256 `cdb0f19d8a12446be36a7235b14eb68df263022683115a11c00f21f499a6e26c`); deployment was skipped.


## Mine-road finite-fleet contention and evidence projection

MineRoadDestinationAssertions.Run now exposes a read-only projection from the same fixture that asserts two approved paving projects compete for one manufactured crane. The scenario report serializes three observed checkpoints: exclusive reservation with project B waiting; project A completion and crane reassignment to B; and independent completion of B. The Pages workflow validates project states, exact crew ownership, and both lane surfaces at every checkpoint before the Fleet Dispatch exhibit renders the record.

The important domain boundary is that ConstructionSystem owns exclusive machine reservation, work progression, and crew release, while MineRoadSystem owns each bound lane's surface transition. A lane remains dirt until its own project reaches WorkComplete. This evidence proves deterministic reservation/reuse and project-bound paving; it is not an autonomous dispatcher, traffic scheduler, real-time telemetry stream, or specialized machine productivity model.


Latest Fleet Dispatch increment: Simulation [#156](https://github.com/TrentBest/ConstructorBots/actions/runs/47955878497) passed the .NET 10 build and deterministic domain assertions at exact source `0886dac60c9391d40f70655243046223170adf1e`. Pages [#307](https://github.com/TrentBest/ConstructorBots/actions/runs/47956113986) validated the three mine-road contention checkpoints, generated the source-derived projection, and uploaded the `github-pages` artifact at exact source `1772086abb55ebfe68650ff3fff202e99d49b48e` (artifact digest `sha256:c8dcca5c5889cdf1e8983a1d7d8a9735d4b662094be4069dc07bdcb980ad9bf3`). The publication gate and deploy jobs were skipped; no live Pages deployment is claimed.


## Time-only mine-road endpoint rebuilding

`MineRoadSystem.BeginReconfiguration/AdvanceReconfiguration` extends the work-only layout rule to the operational mine-road service-lane endpoint. The lane must have no assigned hauler, active trip, or concurrent upgrade/reconfiguration. Beginning the project closes the lane to new assignment and delivery cycles. The old transfer facility/node/destination remain bound through partial work; completion atomically switches the transfer facility, node, and optional registered pallet/warehouse destination. The lane then becomes available for assignment and trips against the new receiver. No materials, factory stock, or crew are consumed.

The project captures the exact source endpoint tuple and marks a project terminally `Stale` if that tuple changes before an advance. It does not move the receiver facility itself, relocate the mine, generate intermediate road geometry, evaluate terrain/grade, schedule traffic, or move a vehicle. Warehouse destinations still enforce their paved-access rule at delivery time; endpoint reconfiguration does not bypass that eligibility contract. Simulation [#47957995914](https://github.com/TrentBest/ConstructorBots/actions/runs/47957995914) passed the .NET 10 build and deterministic lane-reconfiguration assertions at exact source `08bedba800d08c10c31315692e7edacccb4fdac7`. Pages [#47958216062](https://github.com/TrentBest/ConstructorBots/actions/runs/47958216062) validated the source-derived road exhibit and uploaded artifact `16122810489`; deployment was skipped.


## Operational asset relocation

`OperationalRelocationSystem` coordinates `Simulation`, `ConstructionSystem`, and `MineRoadSystem`. Non-mine facilities and construction factories are moved between already-registered track nodes after a caller-specified amount of work. The project does not move vehicles or invent a travel animation. Facility relocation first locks the facility against inventory operations and asks MineRoadSystem to preflight every connected receiver lane. All affected lanes must be unassigned, idle, and not upgrading/reconfiguring; they remain closed for the relocation duration. At completion the Facility record changes node, logistics-destination node metadata is updated, and each connected lane's transfer node is rebound. The inventory object is preserved. Factory relocation blocks manufacture until completion and updates only the factory node; its stock object is preserved. No materials or crew are consumed. Declared work units are the current simulation-time cost proxy; no wall-clock duration or universal tick conversion is implied. Mine relocation is rejected because the ResourceMine deposit/site identity is a separate domain.


## At-grade intersection and right-of-way contract — implemented first slice

The owner direction is to allow ordinary same-plane routes to meet at controlled intersections rather than requiring an overpass/underpass for every crossing. The first traffic policy is a single shared conflict zone with deterministic alternating right-of-way: direction A first, direction B after A fully clears, then A and B repeatedly while both have demand. An empty direction is skipped so the other side can proceed. Per-direction queues must be deterministic and starvation-free; entry is a reservation lifecycle, not a decorative signal.

This is a **planned contract**, tracked in [ConstructorBots issue #22](https://github.com/TrentBest/ConstructorBots/issues/22), not current behavior. `TrackNetwork.Add` currently rejects same-layer geometric crossings, while `Simulation.Move` executes a whole route synchronously and does not represent shared intersection occupancy. Therefore simply relaxing the geometry check would be unsafe: route planning and vehicle entry must be integrated with reservation acquisition and deterministic clearance before an intersection is considered operational. Keep the initial conflict model intentionally simple; turning-movement conflict matrices, lane-changing, arbitrary-network collision avoidance, and multiplayer synchronization are not implied. Bridges remain for genuinely grade-separated routes.

## At-grade intersections and deterministic right-of-way

A controlled at-grade junction is represented by an explicitly registered shared track node and two distinct incoming approach groups (A and B). It is not inferred from an arbitrary geometric line crossing: unshared same-layer crossings, unjoined T-junctions, and collinear overlaps remain rejected by `TrackNetwork.Add`. Routes are split at the shared node so the topology makes the junction explicit.

`Simulation.RegisterAtGradeIntersection` registers the node, approach segment groups, and a positive logical-tick traversal duration. `RequestIntersectionPassage` validates the vehicle's approach position, incoming/outgoing segment pair, open segment state, and sufficient energy before enqueueing a reservation. `AdvanceTrafficTick` grants one vehicle at a time, initially preferring A, then preferring the opposite direction after the current vehicle fully clears. If the preferred queue is empty, the other queue proceeds. Each direction is FIFO. The reservation records requested, granted, occupied, cleared, and cancelled states; the event trace records grants, occupancy, cancellation, and clearance.

The incoming segment's energy is charged on entry to the conflict node; the outgoing segment's energy is charged only when the vehicle clears to its exit node. A waiting or denied vehicle does not move or spend energy. A vehicle with a pending reservation cannot issue another atomic movement command. `Simulation.Move` also rejects a route that enters a registered conflict node, and rejects direct movement starting from that node, so a caller cannot bypass the staged passage lifecycle.



Route safety is also enforced at graph level: a node with at least three incident track segments and at least one pair of collinear, oppositely directed legs is treated as a geometric multi-approach crossing (including a T-junction). Ordinary route forks without an opposing collinear pair are not misclassified as crossings. Until it is explicitly registered as controlled, `TrackNetwork.FindRoute` will not route through it and `ResolveRoute` will reject movement into it. Registration is limited to a surface-layer-zero node with at least three connected segments. Once registered, the graph may plan through the junction, but `Simulation.Move` still cannot execute across it atomically; the reservation/tick API is required.

The initial model is deliberately one exclusive conflict zone per registered junction. It does not provide turn-specific conflict matrices, collision detection outside registered junctions, arbitrary-network traffic scheduling, lane changing, automatic route dispatch, multiplayer synchronization, or live world traffic. Same-plane junction topology must be authored explicitly; grade-separated routes remain a separate bridge contract. This is simulation behavior backed by deterministic fixtures, not a claim of a playable world.

The executable harness covers A-first admission, exclusive occupancy, multi-tick clearance, B-then-A alternation, FIFO progression, empty-queue skipping, blocked atomic movement, safe cancellation/stale cancellation rejection, duplicate pending-request rejection, and the source-derived Pages traffic projection. The visitor's right-of-way station renders the deterministic reservation/event fixture and labels it as a fixture rather than live telemetry.


## Controlled at-grade right-of-way

The initial traffic controller is a deliberately narrow extension to the synchronous track-network command model. A registered `AtGradeIntersection` binds one existing shared graph node to two distinct incoming approach groups. The topology is explicit: arbitrary same-plane line crossings, unjoined T-junctions, and collinear overlaps are not auto-connected.

`RequestIntersectionPassage` validates the vehicle's current approach node, the incoming/outgoing segment pair, segment availability, and sufficient energy before it creates a reservation. `AdvanceTrafficTick` grants one vehicle at a time, initially favoring A, then alternating after full clearance; FIFO order is preserved within each approach, and an empty preferred queue is skipped. The granted vehicle enters the conflict node, occupies it for the configured logical ticks, then clears to its outgoing node. Incoming-segment energy is charged on entry and outgoing-segment energy on clearance; queued vehicles do not move or spend energy.

Reservation state and ordered events expose requested, granted, occupied, cleared, and cancelled transitions. The executable regression verifies A/B alternation, FIFO, exclusive occupancy, multi-tick clearance, empty-side progress, duplicate/stale/cancelled request handling, atomic-movement bypass rejection, and deterministic replay. Simulation [#196](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231395) passed at exact source `62f844811759e08dac0c369aca70bda4066051e5`; Pages [#371](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231676) validated and deployed the source-derived visitor station at exact candidate source `62f844811759e08dac0c369aca70bda4066051e5`.

This is one exclusive conflict zone per registered junction. It is not a turn-conflict matrix, network-wide traffic scheduler, arbitrary collision detector, lane-changing model, autonomous dispatcher, multiplayer traffic system, or terrain-aware corridor implementation. Mine-road shared ticks remain a separate abstract logistics coordinator; they are not geometric road occupancy.


## Crossing strategy decision policy

`CrossingStrategyDecision.Assess` compares two owner-defined options against a named, versioned scenario cost fixture. The current deterministic fixture uses `yard-river-crossing-costs.v1` and `scenario-credit` values of 120 for a lift bridge and 300 for a permanent raised rebuild. These are scenario inputs, not universal balance constants or real currency prices. A verified waterway-route evidence item is required before either option is selectable; the raised-rebuild option additionally requires an explicit verified shipping-clearance evidence item. Missing evidence leaves the option unavailable. `Select` returns the assessed option but does not consume materials, construction work, treasury, or mutate topology; a future construction transaction must independently revalidate and commit atomically.

The executable assertions cover the lower-capital tradeoff, missing-clearance rejection, unknown-route rejection, fixture identity/unit preservation, and deterministic assessment. The current clearance proof is explicitly a synthetic scenario fixture, not a Physics measurement. A caller-supplied `PhysicsSnapshot` scope label is deliberately rejected until a versioned producer adapter validates source identity, revision, coordinate frame, and coverage. A Physics snapshot adapter, actual raised-rebuild construction, and proof of uninterrupted vessel-time crossing remain outstanding.


## Lift-bridge operations and span occupancy

LiftBridgeCrossing is a simulation-owned operational controller bound to one completed bridge-gated TrackSegment. Its states are LoweredOpenToTraffic, DrainingTraffic, RaisedOpenToVessel, and LoweringToTraffic. Vehicle passage requests are recorded with stable IDs and endpoint identities. One vehicle occupies the span at a time; a vessel request stops admission, allows the current occupant to finish its declared traversal ticks, then raises the bridge. New requests remain queued at their endpoint. After vessel completion, a lowering tick returns the bridge to traffic-open and queued vehicles are admitted FIFO.

Simulation.AdvanceTrafficTick advances bridge controllers on the same deterministic logical clock as registered at-grade intersections. Vehicle energy is charged once when the span is cleared, not when queued or admitted; cargo remains untouched. A pending bridge reservation prevents atomic Move, cargo loading/unloading, extraction, and conflicting controlled-intersection admission. Queued reservations can be cancelled; active span occupancy cannot.

This slice assumes the bridge segment has already passed the existing material/work construction gate. It does not implement waterway topology, vessel navigation, measured clearance, structural support/capacity, Physics evidence consumption, or permanent raised-rebuild construction. The named-fixture cost comparison exists as a separate pure decision assessment and does not construct the raised route. Physics #71 is the producer-side waterway evidence work; no synthetic values in the gameplay fixture are presented as Physics facts. The fixture is deterministic and source-derived for the Pages exhibit.


Verification: Simulation [#48014231842](https://github.com/TrentBest/ConstructorBots/actions/runs/48014231842) passed the .NET 10 build and executable assertions at exact source 1f7fe69f4f686f3aef880fdab46686ccb7ff5cf0. Pages [#48014353279](https://github.com/TrentBest/ConstructorBots/actions/runs/48014353279) validated and deployed the source-derived Execution exhibit at exact site source 5bfe1193e5b9cc075626486fef8c3aaafe95d823. The deployment workflow also passed the canonical development/master branch-pair gate.

## Registered resource-source trip planning

`Simulation.PlanResourceSourceTrip` asks the existing `TrackNetwork.FindRoute` planner for the lowest-energy open route from a vehicle's current node to a registered finite resource source. It returns a `ResourceSourceTripPlan` snapshot with ordered segment IDs, outbound energy required/available, free cargo capacity, remaining source stock, required collection tool, equipped tools, and a flag when the route touches a registered controlled intersection and therefore needs staged passage.

The plan is read-only. It does not move the vehicle, spend energy, reserve an intersection, advance an acquisition job, or debit source stock. Feasibility requires an open route, adequate outbound energy, both the source-specific collection tool and cargo handling, available cargo headroom, and remaining source stock. It does not promise a return leg, destination access, delivery, or autonomous dispatch. The Pages fixture compares a feasible vehicle with insufficient-energy, missing-tool, and full-cargo cases and verifies world non-mutation.


Exact-revision verification: Simulation [#258](https://github.com/TrentBest/ConstructorBots/actions/runs/48228987969) passed at `c890d63182b90f51509b78c055f05f5decb3184f`; Pages [#458](https://github.com/TrentBest/ConstructorBots/actions/runs/48228989183) validated the read-only outbound planning projection, uploaded the visitor artifact, passed the canonical branch-pair gate, and completed deployment at the same source revision.


## Controlled-junction awareness in resource trip planning

`Simulation.PlanResourceSourceTrip` computes a read-only outbound route and reports whether any route node is a registered at-grade intersection. This metadata does not alter the existing feasibility decision: source stock, collection/cargo tooling, cargo headroom, and outbound energy remain the feasibility conditions. A route that crosses a controlled junction must use the established `RequestIntersectionPassage` and `AdvanceTrafficTick` execution protocol; ordinary `Simulation.Move` explicitly rejects routes entering controlled intersection nodes.

The deterministic `registered-three-approach-quarry-crossing` fixture verifies the route, energy budget, passage flag, and non-mutation of vehicle/source state. It does not enqueue a reservation, advance traffic, dispatch a vehicle, or claim an end-to-end logistics order. See the source-trip planning exhibit and its Pages workflow assertions for the executable evidence.


## Complete graph-based resource delivery circuit planning

`Simulation.PlanResourceDeliveryTrip` composes the existing finite `ResourceSource`, `Vehicle`, `Facility`, and deterministic track planner into one read-only three-leg feasibility snapshot:

1. Vehicle's current node → registered source.
2. Source node → selected non-mine receiver facility.
3. Receiver facility → vehicle's original start node.

The returned `ResourceDeliveryTripPlan` preserves each ordered segment list and each leg's energy cost, then checks the total circuit energy against the vehicle's current battery. Planned delivery quantity is bounded by source stock, free vehicle cargo, aggregate receiver inventory capacity, and the receiver's remaining per-resource integer range. Tool compatibility is checked using the source profile's collection tool plus CargoHandling. Any route leg touching a registered controlled intersection sets `RequiresIntersectionPassage`; the existing reservation/tick protocol remains the only supported crossing mechanism.

This is a read-only planner. It does not move the vehicle, capture source material, mutate receiver inventory, spend energy, enqueue reservations, or create an autonomous order. The Pages build serializes a separate deterministic two-case fixture and renders its three legs and return-inclusive energy budget; this visitor projection is not simulation state. Simulation [#48234860285](https://github.com/TrentBest/ConstructorBots/actions/runs/48234860285) passed at `f12918ae9ee3c34117e0b7f55df12d920a87ea11`; Pages [#48234915033](https://github.com/TrentBest/ConstructorBots/actions/runs/48234915033) validated and uploaded artifact `16252347401` at exact source `58984948f98dadb8fab47aea7488ed3602ef1661`. Public deployment was skipped. It does not model capture work duration, traffic waiting time, concurrent receiver throughput, or mid-trip replanning. A future executor must compose the existing acquisition job, ordinary route chunks, controlled-junction reservations, and physical cargo receipts without duplicating resource or inventory authorities.


### Delivery-circuit junction handoff projection

`ResourceDeliveryTripPlan.IntersectionPassages` now describes each controlled-junction traversal in route order: circuit leg, intersection ID/node, incoming segment, outgoing segment, and configured traversal ticks. The sequence is derived independently for outbound, delivery, and return legs. `HasCompleteIntersectionPassagePlan` is false when a route starts or terminates inside a controlled junction, because the existing reservation protocol is a through-passage and cannot safely execute a partial entry/exit. This remains read-only choreography: it does not request reservations, advance traffic ticks, move vehicles, or spend energy. Source and deterministic assertion coverage are in `ResourceDeliveryPlanning.cs` and `ResourceDeliveryPlanningAssertions.cs`; Simulation [#48236089491](https://github.com/TrentBest/ConstructorBots/actions/runs/48236089491) passed the .NET 10 build and deterministic assertions at exact source `22aa53b3887dab652c9f13ca92c13acc31c64a11`; Pages [#48236123339](https://github.com/TrentBest/ConstructorBots/actions/runs/48236123339) passed static validation, generated the source-derived three-leg junction choreography projection, and uploaded artifact `16252540284` at exact source `34e460b413451c579b1191fb76a6258aa13fb02d`. The deploy job was skipped; no public Pages update occurred.

## Delivery-circuit command choreography

ResourceDeliveryTripPlan.RouteActions compiles each planned outbound, source-to-receiver, and return leg into a deterministic command-shaped itinerary. Ordinary Move actions contain only contiguous segments outside controlled conflict zones. IntersectionPassage actions contain the exact incoming/outgoing segment pair, intersection/node identity, combined segment energy, and configured traversal ticks. The incoming segment is deliberately held inside the passage action: Simulation.Move rejects entry into a controlled junction, while RequestIntersectionPassage must be requested from the incoming segment's approach endpoint and AdvanceTrafficTick owns both energy charges and the final vehicle position.

The planner's action list remains a read-only itinerary. The delivery-order executor consumes those actions: ordinary chunks use `Simulation.Move`; complete `IntersectionPassage` actions request reservations and advance the existing `AdvanceTrafficTick` authority through clearance. The order executor also performs bounded acquisition, typed cargo handoff, operation-ID replay, and return. Legs that start or end inside a controlled junction remain unstaged and make the circuit infeasible. Pending-reservation interruption recovery, durable persistence, concurrent callers, and cancellation remain open.

Verification for this increment: Simulation [#48236778402](https://github.com/TrentBest/ConstructorBots/actions/runs/48236778402) passed the deterministic .NET 10 assertions at `02e38ff3b91ffb3dc7a13ca92c13acc31c64a11`. Pages [#48236870926](https://github.com/TrentBest/ConstructorBots/actions/runs/48236870926) passed static validation and generated the route-action projection at `f9b0199781a951649f8bd36d51838ea55b1177fb`; artifact `16253250202` was uploaded. The deployment job was skipped.


### Delivery feasibility includes junction staging

`ResourceDeliveryTripPlan.IsFeasible` now requires `HasExecutableIntersectionPassages`, which is true only when every controlled junction touched by all three legs has a complete through-passage plan. A route that starts or terminates inside a controlled intersection remains listed in `UnstagedIntersectionNodeIds`, receives no route actions for that leg, and makes the entire circuit infeasible. This is deliberately conservative: the existing reservation contract requires an incoming approach and outgoing segment, so a partial entry/exit is not dispatchable. The deterministic regression fixture verifies this independently of energy, tool, stock, and receiver-capacity blockers. The Pages command-boundary label now explicitly identifies unstaged circuits as infeasible.

## Bounded sequential resource-delivery order execution

The read-only `PlanResourceDeliveryTrip` now has a deliberately narrow execution counterpart in `ResourceDeliveryOrders.cs`:

- `CreateResourceDeliveryOrder` accepts one unique in-memory order ID, one vehicle, one finite registered source, one non-mine receiver, one resource kind, and one positive requested quantity. It retains the return-inclusive plan and original vehicle node.
- `AdvanceResourceDeliveryOrder` performs one deterministic stage operation: outbound movement, one bounded acquisition advance, delivery movement, receiver unload, or return movement. `GetResourceDeliveryOrder` returns an immutable snapshot of the current lifecycle.
- Each advance is keyed by `(OrderId, OperationId)`. Replaying the same operation ID and acquisition-tick argument returns the recorded snapshot; conflicting arguments fail. A blocked stage can be retried under a new operation ID after its preconditions change.
- `Simulation.AcquireResource` accepts a lifetime quantity ceiling, so a final work cycle cannot capture more than the order requested. A completed acquisition session is cleared when a new order is accepted for that vehicle.
- The executor reuses `Simulation.Move`, `ResourceAcquisitionJob`, `Inventory`, and `UnloadCargo`; the typed physical receipt remains the receiver-handoff evidence.

The executor composes each route leg into ordinary `Move` chunks and exact `IntersectionPassage` actions. A passage action requests a reservation, retains its intersection/reservation IDs in the order snapshot, and advances the existing `AdvanceTrafficTick` authority until clearance before the route action completes. The same order lifecycle is used on outbound, delivery, and return legs. It does not persist orders across process restart, serialize concurrent callers, cancel accepted orders, or coordinate multiple vehicles. The in-memory operation journal is scoped to one live Simulation instance. Pages' delivery and junction scenes remain deterministic process views, not spatial maps or live player sessions.

Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`, verifying multi-resource project fulfillment, incomplete-manifest gating, generic-order bypass rejection, aggregate receiver-capacity reservation, independent same-site project reservations, finite crane reuse, crane-gated paving, and subsequent mine delivery. Pages uploaded artifact [16263242688](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899#artifacts); deployment was skipped.


## Approved-project-bound material delivery and mine-road construction payoff

`Simulation.CreateConstructionDeliveryOrder(orderId, vehicleId, sourceId, construction, projectId, quantity)` is the project-aware dispatch path. It requires a ConstructionSystem owned by the same Simulation, an approved unfinished project, and a source resource present in the project's required-material manifest. The project site facility is the receiver; callers cannot substitute another facility. Before accepting an order, the method subtracts site stock and active inbound orders bound to that project/resource, plus unbound generic orders to the same site/resource, from the project's required quantity. A generic order cannot bypass a matching active project-bound reservation. Every active inbound order also reserves finite aggregate receiver capacity across resource kinds. The order snapshot records `ConstructionProjectId`. Generic `CreateResourceDeliveryOrder` remains project-agnostic.

The order delivers through the existing finite-source acquisition, movement/intersection passage, and `UnloadCargo` receipt authorities. It does not approve the project, commit the manifest, reserve a crew, or advance work. `ConstructionSystem.Advance` remains authoritative for material commitment, commissioned manufactured crew, and progress. `MineRoadSystem.BeginPavementUpgrade/AdvancePavementUpgrade` binds the approved project to an idle lane and changes its surface only when the project reaches `WorkComplete`. The verified fixture then assigns an eligible hauler and performs a real mine-to-warehouse ore delivery; the mine's derived level becomes one. No second project/work authority is introduced.

The active inbound reservation is conservative: a blocked or incomplete order continues to reserve its planned quantity until it completes because cancellation is not implemented. This path supports one resource kind per order; a multi-resource manifest is fulfilled by separate bound orders, and ConstructionSystem work remains gated until all required materials are present. The operation journal remains in-memory and single-simulation, with no durable restart recovery or concurrent-caller guarantee.


## Browser-hosted Fabrication Yard experience boundary

The project graph now includes three deliberately separate responsibilities:

- **ConstructorBots.Simulation** owns transport, inventory, finite-source acquisition, delivery-order execution, project material commitment, construction work, mine-road surface transitions, and mine production/delivery. It remains the sole source of simulation truth.
- **ConstructorBots.Experience** provides a disposable FabricationYardSession adapter. It creates one authored starter yard and translates visitor commands into the existing Simulation, ConstructionSystem, and MineRoadSystem APIs. It exposes snapshots for presentation; it does not create a second logistics or construction authority.
- **ConstructorBots.Browser** is a standalone .NET 10 Blazor WebAssembly host. It runs the Experience adapter and referenced C# simulation assemblies in the visitor's browser, presenting order dispatch/advancement, construction work attempts, service-hauler assignment, mine delivery, current state, and a bounded revisioned corridor-design bench. The Pages workflow publishes it under the fabrication-yard subpath.

The session is local to one browser tab and volatile. Refresh/reset creates a new deterministic world; no state is saved or synchronized to a server. The visitor can choose the order in which the two material orders are dispatched and advanced, attempt construction before the manifest is complete and observe the authoritative hold, and decide when to commission the completed lane. The live simulation topology and quantities remain fixed. The corridor bench creates a two-span design-only CorridorAlignment with declared road technology/lane count; it does not mutate TrackNetwork, quote construction, or evaluate Physics terrain/crossings. The experience is not yet a live corridor builder, multi-project dispatcher, persistent world, cancellation system, or concurrent fleet manager.

Simulation [#335](https://github.com/TrentBest/ConstructorBots/actions/runs/48443972274) passed at exact code source 8a1d5ceb935917cdf3eb0af133ca13be0e32dfd3 with 0 warnings/errors. Pages [#570](https://github.com/TrentBest/ConstructorBots/actions/runs/48444483644) passed at site revision 6903481e0a778911e963da8548c74a00a61b3ee9 and uploaded artifact 16354225649, including the static Blazor runtime and Browser/Experience/Simulation Webcil assemblies. Deployment was skipped.


## Verified player corridor design increment — 2026-12-10

Simulation [#348](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179122) passed at exact code source `8058b4154e5a76d20e0c6b187c94e8e377fdd728` (0 warnings/errors). Pages [#587](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179713) passed at the same source, published the Blazor WebAssembly app, exercised corridor author/revise plus the full live dispatch → manifest hold → construction → paving → commissioning → ore-delivery loop in Chromium, checked mobile overflow and reset, and uploaded artifact `16356710607` (14.6 MB). The publication/deployment gates were skipped.

The session exposes the live TrackNetwork node/segment counts alongside the design. The deterministic assertion and browser smoke test prove corridor authoring/revision does not mutate that network. The design uses a browser-local gameplay-grid WorldSnapshotReference and does not claim a Physics snapshot or physical feasibility.


## Recoverable visitor commands and corridor preview — 2026-12-10

Simulation [#357](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853097) passed the .NET 10 build and deterministic assertions at exact source `d7536671d7696b03788cd2c195d429c9fad36222` (0 warnings/errors). Pages [#599](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853342) passed at the same source, including the Blazor WebAssembly publish and Chromium acceptance, and uploaded artifact `16356856614` (14.6 MB). Chromium verified corridor author/revise, the normalized SVG plan-view updating for changed relative geometry, unchanged live TrackNetwork, the complete dispatch → manifest hold → construction → paving → commissioning → delivery loop, mobile layout, and volatile reset. Deployment gates were skipped.

The Experience snapshot now treats a Blocked order as retryable because Simulation.AdvanceResourceDeliveryOrder resumes its recorded phase when supplied a new operation ID. The browser shows the blocker reason and offers RETRY ORDER; it does not invent a separate retry queue. Hauler assignment also checks the in-progress upgrade state. The corridor SVG is a normalized plan-view projection of the immutable local-grid CorridorAlignment, not a world survey.


## Controlled-junction interruption and recovery — 2026-12-10

Simulation [#360](https://github.com/TrentBest/ConstructorBots/actions/runs/48453324969) passed at exact C# source `d10319358fb9a496c94163461938bca82e5c2620` with 0 warnings/errors. Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed the deterministic projection, Blazor WebAssembly publish, and Chromium acceptance at exact Pages source `138420d396f5a8f676fa6720d294ec9336f29dbb`, uploading artifact `16357512683` (14.7 MB). Chromium verified the full player-operated yard, corridor author/revise and normalized SVG preview, responsive layout/reset, and the source-derived four-stage junction interruption/recovery timeline. The deployment gate was skipped.

The order executor observes a cancelled reservation only while the reservation is still Requested. It clears its pending reservation IDs and retries the same route action with a fresh reservation; cargo, source debit, vehicle node, and energy remain unchanged during this cancellation. `AdvanceTrafficTick` grants and immediately marks the new reservation Occupied, moves the vehicle to the junction node, and charges the incoming segment. Once Occupied, cancellation is rejected; the order must finish the traversal and then the return passage. The projection contains one Cancelled and two Cleared reservations and is rendered by Pages as a source-derived timeline. This remains a bounded interruption case, not a durable recovery protocol.


## Player-operated second mine lane and derived mine level two — 2026-12-10

Simulation [#378](https://github.com/TrentBest/ConstructorBots/actions/runs/48455419946) and Pages [#634](https://github.com/TrentBest/ConstructorBots/actions/runs/48455420362) both passed at exact source `0eb92d5d5ec08bec6158c51f4ead0b32fb316f85`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16358771819` (19.9 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick; it also retained corridor author/revise, mobile layout, reset, and junction recovery checks. The deployment gate was skipped.

`FabricationYardSession.CreateSecondLaneProject` adds a second authored design element and creates a separate approved construction project at the existing fabrication site. The project requires one BridgeKit and one RawOre delivered through separate project-bound orders. An incomplete manifest keeps the project waiting; after the first project is `WorkComplete`, the same crane is available for the second project. `MineRoadSystem.BeginPavementUpgrade/AdvancePavementUpgrade` binds lane two to that project and changes its surface only at the second project's `WorkComplete`. A second eligible service hauler must be assigned before the derived mine level rises to 2. Both lanes can then start independent delivery cycles and advance through `MineRoadSystem.AdvanceAllLanes`, which completes the two trips through one shared lane tick. This coordinator is not a collision or junction scheduler.

Lane two is a fixed logical mine-road service route in the authored fixture. It is not a player-drawn road geometry or a Physics-backed terrain result. Arbitrary project/blueprint/location authoring, general route feasibility, multi-hop distribution, persistence, and automated fleet scheduling remain open.

## Typed facility production ports

FacilityPort defines one resource-specific input or output boundary with a positive buffer capacity and a maximum transfer quantity per operation. The current contract permits one port per (facility, resource, direction) so readiness cannot silently choose among ambiguous ports.

Simulation.ConnectFacilityPorts declares a point-to-point output-to-input edge. It validates endpoint direction, matching ResourceKind, both port transfer ceilings, single-edge endpoint occupancy, and an open deterministic TrackNetwork route. The route segment IDs are captured as topology evidence. The edge is not a transport order and does not reserve road occupancy or transfer inventory.

Simulation.EvaluateProductionReadiness is a pure preflight for a scenario-defined Recipe. It checks all input stock, required input/output ports, per-port buffer envelopes, and aggregate facility inventory capacity for the requested batch count. A positive result means one or more declared batches fit the current stock/capacity snapshot; it does not execute a batch or imply a production rate. Missing inputs and full outputs are inspectable idle blockers.

Physical cargo movement continues to use registered sources, vehicles, TrackNetwork, resource-delivery orders, LoadCargo / UnloadCargo, and typed transfer receipts. Port topology does not introduce global inventory, implicit transfer, autonomous dispatch, or a second movement authority.

The Pages projection constructorbots.facility-production-ports.v1 is generated by deterministic C# assertions and displays connection endpoints/routes, readiness, blocked-input and blocked-output examples, and the explicit simulation boundary. It is a build-time fixture, not live telemetry.

Exact-revision verification for this slice: Simulation [#398](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613185) passed the .NET 10 build and deterministic assertions at source `4ef583aca32bda8eb5d6ca50b474f9024901ac48`. Pages [#673](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578) passed static validation, source-derived C# projection, Blazor WebAssembly publish, and Chromium acceptance at the same source; artifact [16364249825](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578#artifacts) uploaded (20.5 MB; SHA-256 `79194fdb759dd6762057f1ec161e427c177ac7df39a30c88b363503f63319393`). The deploy job was skipped; public Pages was not changed.


## Explicit facility batch execution

`Simulation.ProcessFacilityBatch` is the command boundary for a caller-authorized, synchronous refinery batch. It requires a stable operation ID, positive batch count, a refinery facility, and a recipe whose inputs, primary outputs, and byproducts fit the current typed-port buffer/transfer envelopes and aggregate inventory capacity. A blocked readiness result fails before inventory mutation.

A successful command uses the existing atomic `Inventory.ApplyRecipe` path and records an immutable `FacilityProductionBatchReceipt`: consumed inputs, primary outputs, byproducts, resulting inventory, facility, batch count, and operation ID. Replaying the same operation ID and arguments returns the original receipt without processing twice; conflicting arguments are rejected. Production remains local inventory mutation. The receipt is not a `CargoTransferReceipt`, and the command does not dispatch vehicles, reserve traffic, move cargo, create shared inventory, start a queue, or introduce a production clock. Physical outbound delivery remains the existing vehicle/delivery-order authority.


Exact-revision verification for explicit facility batch execution: Simulation [#404](https://github.com/TrentBest/ConstructorBots/actions/runs/48477292749) passed the .NET 10 build and deterministic assertions; Pages [#682](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428) passed source-derived projection validation, Blazor WebAssembly publish, and Chromium acceptance at source `e5c609de309712bb3bfd7859649375c659570397`. Artifact [16369396715](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428#artifacts) uploaded (20.5 MB; SHA-256 `f81ef7909fe1792b58ea496b9d3ab96ec35e8cddc70837b4d4d8e2dd5e80607a`). Deployment was skipped.

## Spatially inspectable resource deposits

ResourceSource may be backed either by the existing scalar finite reserve or by an explicit collection of ResourceDepositBlock records. Each spatial block has a stable ID, ResourceKind, and scenario/world X/Y/Z coordinates. Successful acquisition removes exactly the captured number of blocks from the remaining deposit and records them in deterministic order; failed destination-capacity preflight leaves both source blocks and vehicle inventory unchanged. The scalar-source constructor remains supported for existing scenarios. This is simulation-owned spatial deposit data, not terrain/voxel generation, excavation geometry, a camera/underground renderer, or Physics-derived geology. The starter fixture proves four discrete captures into a four-unit cargo hold and fail-closed behavior when the hold is full. The full surface loop (emerge, follow player route, deliver, return, repeat) remains unimplemented.


## Storage crane handling and traversal progression

A FacilityCargoCrane is registered to a Pallet or Warehouse. Simulation.UnloadOneBlockWithCrane is a discrete pick/place command: it selects one available resource kind deterministically, delegates the actual mutation to the existing UnloadCargo path, and returns the resulting one-unit CargoTransferReceipt. Operation IDs are scoped to a crane and are idempotent within one Simulation instance; reusing an ID for a different vehicle conflicts. A crane is reserved to one vehicle while that vehicle has cargo, and may be explicitly released by cancelling the session. A blocked destination-capacity preflight leaves vehicle and facility inventories unchanged.

The crane is fixed at its storage facility in this slice. It does not have independent movement, reach/boom geometry, lift physics, animation state, autonomous dispatch, or durable recovery. Renderer/Visualize should animate only from committed transfer receipts; animation must never mutate inventory.

StorageTraversalProgression stores the owner's 16-step composition ladder as explicit scenario configuration. Levels 1–3 add dirt lanes; levels 4–6 replace dirt lanes with asphalt; levels 7–9 expand asphalt to six lanes; levels 10–15 replace asphalt with mag-lev one lane at a time; level 16 exposes three empty player-placeable slots. These slots are not built lanes. This configuration is separate from mine service level, road traffic capacity, and actual route/segment technology. Upgrade transactions, construction work, route preservation/revision, slot placement, drag-to-connect, bend editing, vehicle compatibility, and Physics feasibility remain future implementation.


Exact-revision verification for the receipt-backed storage crane and traversal configuration: Simulation [#419](https://github.com/TrentBest/ConstructorBots/actions/runs/48485064755) passed the .NET 10 build and deterministic domain assertions at source `833231b98a5f0299578b637f8f16ee487e7fbbb8`. Pages [#700](https://github.com/TrentBest/ConstructorBots/actions/runs/48485065113) passed static assembly, deterministic source-derived projection, Blazor WebAssembly publishing, and live Chromium acceptance; artifact [16372846614](https://github.com/TrentBest/ConstructorBots/actions/runs/48485065113#artifacts) uploaded (20.5 MB; SHA-256 `86db17fe072349bac658f2ed56f9e299c28f744e54360f776f13afa8dfe4c2ee). The canonical branch-pair gate and deployment job were skipped; public Pages was not changed.


## Road-authored vehicle execution — owner direction (2026-12-11)

The first road-authored instruction contract now exists in `RoadSegmentInstruction.cs`: ordered Straight/Curve function declarations, signed owner-declared grade percentages, exact segment endpoints, and corridor-revision binding. `RoadSegmentInstructionSet` rejects incomplete, reordered, mismatched, or stale instruction sets. It is not yet consumed by vehicle movement and does not establish buildability or physical safety. The proposed vehicle FSM and capacity-bounded work loop, route ghost authoring, perpendicular segment edits, segment signs/policies, destroyed-road safe-stop/yield, and same-elevation intersection constraints remain future work in [ROAD_AUTHORED_VEHICLE_EXECUTION.md](ROAD_AUTHORED_VEHICLE_EXECUTION.md). Physics owns grade/curve dynamics and feasibility; Renderer/Visualize owns geometry and telemetry; StoryBuilder owns narrative. Keep stable logical segment identity separate from revision-bound geometry/evaluation evidence.


## Primary lander progression boundary

The proposed primary lander is a persistent expandable bootstrap facility with typed upgrade bays and three independent capability domains: production output multiplier, scoped resource-acquisition efficiency, and player active overcommand capacity. These must not be represented by a generic level scalar. Production modules reuse recipe/batch preflight and receipts; input modules reuse finite acquisition profiles and capture/transfer authority; upgrade installation reuses approved construction project gates. Player overcommand admission/release is a new Simulation authority and remains distinct from the number of manufactured vehicles. The complete lander and its modules are not implemented. See [Primary Lander Progression](PRIMARY_LANDER_PROGRESSION.md) and [issue #29](https://github.com/TrentBest/ConstructorBots/issues/29).
