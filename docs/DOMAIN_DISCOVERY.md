# ConstructorBots Domain Discovery

**Current status (2026-12-16):** Owner-established RTS construction-and-logistics direction · Simulation owns deterministic logistics, construction, vehicle build/commissioning, and physical inventory · Experience and the .NET WebAssembly Browser expose the Fabrication Yard plus a player-operated ground garage · Pages [#1013](https://github.com/TrentBest/ConstructorBots/actions/runs/49936222725) passed live Chromium acceptance and uploaded artifact [17063625777](https://github.com/TrentBest/ConstructorBots/actions/runs/49936222725/artifacts/17063625777) at executable source `402089316ef1d911ad579883ba90fc04c7e2affc` · Simulation [#718](https://github.com/TrentBest/ConstructorBots/actions/runs/49936218840) passed Ubuntu 24.04, Windows 2025, and macOS 15 · CiAi [#19](https://github.com/TrentBest/ConstructorBots/actions/runs/49936219033) passed · CiAi [#21](https://github.com/TrentBest/ConstructorBots/actions/runs/49961625832) passed exact current documentation tip `e1fee3145727059fd44815e019e451731fecb0ef` · all commits since tested executable source `402089316ef1d911ad579883ba90fc04c7e2affc` are documentation-only; executable source is unchanged but exact-tip workflows have not run · Air/Water remain headless simulation domains · failed traversals cannot issue or forge commissioning receipts · generic commissioning cannot substitute for the exact architecture receipt registered for mine-road service · issue #35 commissioning lifecycle gate complete · durable Simulation persistence, cancellation, timed factory production, autonomous network-wide dispatch, and general storage sorting remain incomplete
**Authority:** ConstructorBots owns the game domain, simulation rules, implementation, tests, and technical claims.

## 01 — What

ConstructorBots is an RTS construction-and-logistics simulation built around customizable, battery-powered vehicles and player-planned constrained transport networks. The player designs the material flow that makes expansion possible.

The owner-established logistics chain is:
1. A mining vehicle equipped with a mining tool extracts a load and follows a constrained route from mine to resource dump.
2. A transfer vehicle collects cargo and carries it to a freight interchange.
3. A freight vehicle/train carries cargo to a refinery.
4. The refinery transforms raw resources into refined materials.
5. Refined materials travel onward to a warehouse, where they become available for construction and customization.
6. Players use delivered resources to extend networks, construct facilities, modify vehicles, and build defensive infrastructure.
7. Routes may cross at different vertical layers. An elevated crossing requires a bridge and additional construction resources; the upper route must not be usable before completion.

Resources should be tangible, countable, inspectable, and visibly transferred. This is a planning game about constrained routes, capacity, energy, transfer points, bottlenecks, and infrastructure investment.

The broader RTS progression includes customizable constructors, distributed jobs, specialized tooling, defensive structures such as turrets/launchers, factories, and war-bot production. Logistics is the enabling system and first implementation proof.

## 02 — Distinct responsibilities

- ConstructorBots.Simulation owns logistics, construction, vehicle customization, physical inventory, simulation state, and game rules.
- ConstructorBots.Experience owns the bounded guided-scenario adapter and visitor command translation; it consumes existing authorities rather than implementing new game rules.
- ConstructorBots.Browser owns the .NET WebAssembly presentation host and local command surface; rendering and input observe/command the simulation but do not define its truth.
- Economy owns reusable fictional currency, treasury balances, journal-backed operation receipts/idempotency, and project-finance vocabulary. ConstructorBots consumes it through the ConstructionTreasury adapter; game authorization and physical fulfilment remain local.
- FSM_COS owns capability composition.
- FSM_Execution remains general workflow execution authority; it is not the game simulation.
- StoryBuilder owns shared narrative continuity, not game mechanics.
- Rendering, input, audio, networking, and persistence are hosts/adapters unless later contracts prove otherwise.

Dependencies require an owner-directed domain need and a tested source-level consumer. Economy is the explicit financial-domain dependency: it is pinned as a development-branch Git submodule at an exact commit. No NuGet release is assumed. Dynamic market matching, durable finance, and multiplayer remain unimplemented.

## Current verified vehicle and visitor boundary — 2026-12-15

The ground garage is a browser-accepted, bounded build/prove/commission/recall experience. It does not yet expose Air or Water vehicle assembly stations. Air and Water have distinct directed route networks and commissioning traversals, with deterministic altitude/depth, energy, and live-load rules. Both assembly-resultant and architecture-resultant tests cover course maximum load, independent payload/gross-mass rejection, underpowered/discontinuous setup rejection, and interrupted traversal recovery across Ground, Air, and Water. Failed traversals cannot issue receipts, be retried in place, or authorize operational movement; recovery requires a fresh valid route and exact-build receipt. A mine-road regression proves that a generic commissioned flag from an unrelated assembly receipt cannot bypass the exact architecture receipt registered for mine-road service.

Pages validation is a workflow artifact, not a public deployment: the canonical branch-pair gate and deploy job were skipped on `development`. Do not present the current ground garage as a persistent general-purpose editor, or the headless Air/Water simulation as playable aircraft/vessel stations. These rules are deterministic game simulation, not Physics certification. StoryBuilder owns narrative continuity and destination governance; ConstructorBots owns mechanics and technical claims.

## 03 — Owner-established game systems

### Logistics network
- Constrained routes connect facilities and transfer points.
- The current graph planner chooses a minimum-total-energy route through open segments, with deterministic tie-breaking.
- Vehicles move through explicit commands, the bounded single-vehicle resource-delivery executor, or registered junction passage requests. MineRoadSystem supports explicit lane assignment, scheduled mine-road duty, and exclusive shared-equipment reservations; autonomous assignment/dispatch across arbitrary network routes and general network-wide traffic scheduling remain unimplemented. The bounded at-grade controller governs one registered conflict zone.
- Mining, local transfer, and freight transport are distinct roles in the owner's example.
- Resource loads move between vehicles and facilities through explicit handoffs.
- Refinery processing changes resource form; warehouse inventory makes outputs available for construction.

### Vehicle customization
- Vehicles are battery-powered and customizable.
- Tooling/loadouts should create trade-offs in role, cargo handling, energy, and route capability.
- The legacy scenario vehicle API still exposes a minimal tool bitset: `MiningDrill` is required to extract and `CargoHandling` is required to load/unload.
- `VehicleAssembly` supports domain-matched chassis/part slots and deterministic assembly resultants for mass, payload, gross-mass ceiling, propulsion, and ground mobility interfaces. Its caller-supplied `VehicleTestDrive.Evaluate` result is policy evaluation, not traversal evidence.
- `VehicleArchitecture` separately supports typed mount points, accepted module kinds, required mounts, per-mount mass limits, and deterministic resultant accounting for mass, payload, gross mass, propulsion, and work transactors. It has its own fingerprint and commissioning receipt contract; do not merge it with the assembly-resultant contract.
- `AirRouteNetwork` and `WaterRouteNetwork` provide separate directed waypoint topologies, deterministic route discovery/resolution, explicit Air/Water domain checks, owner-defined corridor energy, and altitude/depth endpoint constraints. `Simulation.MoveAir` and `Simulation.MoveWater` perform domain-specific deterministic energy and waypoint progression. Both `VehicleTestDriveTraversal` and `VehicleArchitectureCommissioningTraversal` resolve and traverse their matching domain routes; newly registered aircraft and vessels require commissioning before operational movement. The assembly-resultant and architecture-resultant fingerprints, receipts, and commissioning authorities remain distinct. The movement baseline at `0703f62aa9ef689db9312103c8fd550c69066606` passed Simulation #654 and Pages #936. Follow-up failure-atomicity assertions at `1f15f634d2fb67594f5452e4c014835d582e8703` passed Simulation #655 on Ubuntu 24.04, Windows 2025, and macOS 15; Pages #937 passed Chromium acceptance and artifact upload [16847528603](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223482/artifacts/16847528603). Deployment was skipped on `development`. These are game-simulation rules, not Physics certification.

### Vertical infrastructure
- The current runtime models registered track nodes with integer X/Y coordinates and discrete vertical layers, plus straight undirected track segments.
- Segment endpoints must exist and match the segment's declared layer; facilities and vehicles must be placed on registered nodes.
- Unshared interior crossings on the same layer are rejected. Explicit shared graph nodes may be registered as controlled at-grade junctions; vehicles must use the reservation-gated tick lifecycle to pass.
- A crossing between layers requires the upper segment to declare a bridge; bridge materials and work must be supplied before the upper crossing opens.
- Terrain, ramps, grades, clearance, structural support, general junction geometry, network-wide occupancy, and collision behavior remain unimplemented. Single-conflict-zone junction occupancy is implemented and tested.

### Construction and strategic progression
- Constructors build tracks, bridges, facilities, and defenses.
- World-spread jobs and specialized tools remain part of the broader game.
- Later progression includes factories and war-bot production.
- Opponents ultimately use the same simulation rules; only their orders and policies differ.

## 04 — First logistics proof

The current deterministic headless fixture exercises:
- Mine extraction using a vehicle with the required tool.
- Vehicle movement along ordered connected track segments with fixture-defined battery costs.
- Co-located loading/unloading with typed inventory and cargo-capacity checks.
- Transfer through dump and freight interchange.
- Fixture-defined refinery recipe conversion and warehouse delivery.
- Immutable multi-input recipes with multiple primary outputs and separately declared byproducts; batch processing preflights all input stock, output quantities, and aggregate inventory capacity before committing any inventory change.
- Coordinate/layer-aware topology, same-layer crossing rejection, bridge-required upper-layer crossing, bridge material/work gating, and deterministic minimum-energy route planning.
- A stable event trace and full-scenario replay comparison.

Simulation run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47721856822) passed at exact source `749ae5e432e8f515c073343409bb675d2647adf5`: .NET 10 build, 0 warnings/errors, and 27 assertions, including rejection of unjoined T-junctions and collinear overlaps. Pages run [#65](https://github.com/TrentBest/ConstructorBots/actions/runs/47721857274) at the same SHA validated 8 nodes, 5 track segments, 25 events, and 2 refined alloy at the warehouse. A subsequent SVG map presentation update is awaiting Pages validation. The core remains synchronous and command-oriented. A separate reservation-gated tick lifecycle now controls passage through one explicitly registered at-grade junction. General autonomous route assignment and multi-vehicle dispatch, ramps, terrain, network-wide traffic/occupancy, charging, timed production, and a playable host remain unimplemented; the bounded single-vehicle delivery-order executor is implemented. Simulation run [#27](https://github.com/TrentBest/ConstructorBots/actions/runs/47722519568) passed the 31-assertion route-planning candidate at exact source `dd72aaadf22ef60f8173f44d161f5039c6498b2d` (.NET 10, 0 warnings/errors).

Scenario values (energy, capacity, recipe quantities, bridge work/cost) belong in fixtures, not universal balance constants.

## Shared cargo handoff vocabulary

The simulation now has a mode-neutral physical cargo contract:
- CargoManifest represents an immutable batch of one or more typed resources with positive quantities.
- CargoEndpoint identifies a mine, facility, or vehicle endpoint.
- CargoTransferReceipt records one completed handoff and its carrier, source, destination, and manifest.
- Facility/vehicle batch loading and unloading validate the entire manifest before changing inventory. Existing single-resource calls remain supported as wrappers.
- MineRoadSystem uses the same receipt contract for mine extraction onto the hauler and unloading into the named receiver.

This is a shared description of cargo and handoff evidence, not a universal transport engine. It does not implement shipment orders, intermodal interchange, traffic scheduling, cargo ownership/legal title, or rail/ship/air movement. The receipts are physical evidence and remain distinct from Economy's financial operation receipts. Simulation [#86](https://github.com/TrentBest/ConstructorBots/actions/runs/47757084877) passed at exact source `807e99893ec2a1139424752a44e4d9171af78786` (.NET 10 build, 0 warnings/errors). Pages [#185](https://github.com/TrentBest/ConstructorBots/actions/runs/47757085144) uploaded the cargo-ledger projection at that source; Pages [#191](https://github.com/TrentBest/ConstructorBots/actions/runs/47757306668) passed the added projection assertions for eight core and ten mine-road receipts and uploaded the artifact at exact source `232569c945481563c05e2f3125bc554f0cac31a5`. Deployment was skipped.

## 05 — Broader game issues

- [#2 — Planetary economy and symmetric offensive/defensive multiplayer](https://github.com/TrentBest/ConstructorBots/issues/2): the first finite-capital/treasury slice now consumes Economy; dynamic supply/demand market, persistent base, immutable engagement snapshots, and symmetric resolution remain future work. Integration tracking: [#16](https://github.com/TrentBest/ConstructorBots/issues/16) and [Economy #37](https://github.com/TrentBest/TheSingularityWorkshop.Economy/issues/37).
- [#3 — Ancient constructors and special items](https://github.com/TrentBest/ConstructorBots/issues/3): map-specific lost-age machines, restoration projects, modular host-compatible effects, StoryBuilder lore coordination.
- [#4 — Multi-modal freight](https://github.com/TrentBest/ConstructorBots/issues/4): roads/lanes, rail grades, shipping/shipyards, hydrogen-powered air freight and interchanges.

These are design/implementation tracks, not claims of existing runtime behavior.

## 06 — Evidence rules

- **Verified:** built/run/tested against an identified source revision, with exact command and result.
- **Source-checked:** source and tests inspected, but behavior not executed in the stated environment.
- **Conceptual:** proposal, diagram, visual, or fixture that does not prove implementation.
- **Planned / Unverified:** intended work or a claim without evidence.

The site stations and industrial artwork are conceptual visitor aids. The Network screen consumes a read-only build-time JSON projection generated by the authoritative headless harness; it is not a live or interactive simulation integration.

## 07 — Next

Extend the initial topology with ramps/terrain and general network-wide traffic rules; one registered at-grade junction already has a reservation-gated, replayable right-of-way lifecycle. Pages receives source-derived topology and traffic fixtures alongside inventories, vehicle states, and event traces. Keep the proof small enough that every material unit and vehicle movement can be inspected.


## Design first, realization later

The player's plan is a persistent legislative holding of space and connectivity. Placement records an arbitrary archetype, spatial footprint, and named ports; planned connections record intended relationships. The design layer must accept future, unavailable, or currently unbuildable structures. Resource shortages, missing factories, and unavailable construction bots are realization blockers, not reasons to reject or erase a plan. Conflicting footprints remain visible as planning conflicts so alternative layouts can be iterated.

The first implementation is `DesignPlan` in `src/ConstructorBots.Simulation/Simulation.cs`: arbitrary archetype IDs, integer footprints, declared ports, planned connections, footprint-conflict reporting, safe element revision, selective disconnection/removal, dependent-link cleanup, and JSON round-trip under `constructorbots.design-plan.v1`. Each successful placement, revision, connection, disconnection, or element removal advances a monotonic plan revision; rejected operations and no-op removals do not. The revision is serialized and restored, and the Pages scenario projection exposes it as source-derived evidence. This is a plan mutation revision, not a world/terrain revision and not a construction approval token. The design iteration baseline passed 42 assertions in Simulation run [#35](https://github.com/TrentBest/ConstructorBots/actions/runs/47726314657). The source-derived visitor projection now carries three unrealized structures, one planned connection, and one retained footprint conflict. Simulation run [#38](https://github.com/TrentBest/ConstructorBots/actions/runs/47726838385) passed 44 assertions at exact source `6c62b9608dfdc828c93cfc7dcfaccd1ae5bf313c`; Pages run [#94](https://github.com/TrentBest/ConstructorBots/actions/runs/47726867274) validated and uploaded the same design projection at exact source `eac9390afde1e50f9f9897dd1ac3561683a8edd5`. It is not yet a full world save or construction system. Planned connections do not become operational track until explicitly realized.

## Construction, resources, and industrial progression (accepted direction; not yet implemented)

- Construction bots are manufactured by factories; they do not spawn into existence. Their chassis, tools, work capacity, cargo/material handling, and mobility must be explicit capabilities.
- A construction project persists after it starts. Work advances only while its required materials, eligible machinery, and prerequisites are available; shortages stall it without discarding its progress or design.
- Mines are finite physical deposits. Physics/domain definitions determine deposit composition, appearance/representation, harvestability, and yield. Depletion is real; research/upgrades may improve extraction efficiency or recover marginal yield from otherwise exhausted deposits, with explicit costs and limits rather than infinite resources.
- Processing facilities such as smelters transform extracted materials through explicit recipes, inputs, outputs, byproducts, capacity, and work/throughput.
- Road classes are distinct infrastructure capabilities: dirt is cheapest/fastest to establish but rough and restricted to light off-road vehicles; asphalt admits heavier semi-truck classes; advanced high-compressive-strength road systems admit the heaviest science-fiction haulers. Each tier changes traversal speed, supported load, construction cost, and compatible chassis. Exact physical parameters and balance remain to be derived and tested.
- A road service lane admits one construction/mining bot at a time. Its assigned bot shuttles between the lane endpoints: mine the designated resource only if its equipment supports that resource, fill its finite storage, return to the lane endpoint, unload to a pallet/warehouse/industrial receiver, then repeat. Better transport classes improve traversal speed and throughput.
- The intended world scale is 100,000+ active bots. The architecture must use measured, deterministic, batched/event-driven or otherwise bounded work scheduling; it must not assume one heavyweight object update per bot per rendered frame. Scale claims require representative benchmarks, not aspiration.

## Camera and machine readability (accepted presentation direction; not yet implemented)

The intended camera is a disembodied first-person/fly camera: keyboard-controlled vertical ascent/descent, turning, and zoom from ground inspection to planetary orbit, with no visible player body. Constructor bots themselves must remain visually inspectable as distinct assemblies/components. Camera, rendering, and input remain projections/hosts; they do not own authoritative simulation state.


## Construction-site machinery and work (source-backed first slice)

The initial construction domain is now in `src/ConstructorBots.Simulation/Construction.cs`. Factories hold typed inventory and manufacture typed construction units by consuming caller-supplied recipes. Each unit enters the simulation at the factory node as a vehicle and must be transported over operational tracks to the target site. Projects are created from selected design elements and carry an explicit machinery manifest, site material manifest, and work requirement. The site checks the units' actual vehicle locations; inventory at the factory or machinery elsewhere cannot satisfy the site's requirements. A concrete fixture uses 1 construction bot, 2 cranes, and 6 concrete trucks. Missing machinery or materials blocks work without discarding the design or existing work progress. Material requirements are committed once when work can begin; subsequent work advances deterministically. At that point, the project reserves a deterministic set of distinct units physically present at the site. No unit may satisfy two unfinished project manifests, even when projects share a site; completed projects release their crews for later work.

A completed project can now explicitly realize one typed `Facility` at its construction site's network node through `ConstructionSystem.RealizeFacility`. Realization is gated on `WorkComplete`, rejects an already-used facility ID, records the project-to-facility result, returns the same facility on an identical replay, and rejects conflicting output identity/kind. The deterministic harness in `tests/ConstructorBots.Simulation.Tests/Program.cs` asserts site placement, simulation registration, idempotent replay, and conflicting-output rejection; the full Simulation workflow #716 passed on Ubuntu 24.04, Windows 2025, and macOS 15. This is a narrow facility-realization contract, not arbitrary design-to-archetype mapping: the caller still selects the `FacilityKind`, and road/track/infrastructure construction is not realized by this method.

Projects are not persisted across process restart. Technology/prerequisite graphs, automated factory queues, specialized chassis/tool/work rates, automatic design-archetype-to-facility mapping, and track/infrastructure realization remain separate contracts rather than implied features.



## Resource-source ontology and industrial progression — design contract

A resource source is classified by **how the world makes it available**, independently of the material identity carried in inventory:

- **Gatherable source:** exposed/accessibly present material collected directly by a worker or gatherer into finite carrying capacity or a named stockpile. It may be finite, renewable, seasonal, or replenishing; gatherable does not mean infinite.
- **Mineable source:** material contained in a finite geological deposit that requires discovery/survey as applicable, an extraction site, compatible equipment, and an extraction operation. Reserve, composition/grade, and yield are explicit source data; depletion is real.
- The same material may appear in both forms (exposed ore vs buried ore). Source mode belongs to the source/site, not to `ResourceKind`.

`ResourceKind` describes what the inventory contains, not how it was acquired. The existing `RawOre`, `RefinedAlloy`, and `BridgeKit` values are material identities. A gatherer and a miner may both deliver the same material identity when the source and recipe allow it.

The intended material progression is a **recipe graph**, not an automatic mutation when a mine or gatherer levels up:

| Stage | Domain meaning | Example |
|---|---|---|
| Source | Gatherable field or mineable deposit | exposed stone; buried ore |
| Level 1 — raw | Collected or extracted material enters a carrier/stockpile | gathered timber; raw ore |
| Level 2 — prepared | Sorting, cleaning, crushing, cutting, drying, concentration | ore concentrate; sawn timber |
| Level 3 — refined | Standardized industrial material produced by a recipe | alloy; glass; cement |
| Level 4 — component | Material becomes a usable part | beams; plates; gears |
| Level 5 — manufactured | Components become configured products or advanced goods | chassis; construction modules; mag-lev components |

Not every material follows every stage. Recipes can branch, combine inputs, create byproducts, and stop at any stage. Each transformation consumes explicit physical inputs and produces explicit outputs. There is no free tier conversion or global inventory.

Keep three progression dimensions distinct: (1) source quality, reserve, growth/regrowth, or deposit depth, (2) gathering/harvesting/extraction equipment tier, and (3) material processing stage. Proposed equipment tiers progress from basic/manual collection or extraction (Tier 1), mechanized gathering/harvesting and primary preparation (Tier 2), industrial harvesting/extraction (Tier 3), to advanced/deep/precision operations (Tier 4). These are progression roles only; capacities, rates, tools, power, staffing, costs, and prerequisites remain scenario/owner-defined.


**Three acquisition means and capture rates:** gathering collects loose material; harvesting detaches attached/growing/managed output; mining extracts embedded deposit material. Each source-operation-equipment profile carries a scenario-defined `ResourceCaptureRate` as units per work cycle plus ticks per cycle. The rate is not a universal fixed ranking: equipment tier, source conditions, and scenario balance may make a particular operation faster or slower. A demonstration fixture uses 6 units/1 tick for gathering, 3 units/2 ticks for harvesting, and 2 units/4 ticks for mining solely to prove that profiles preserve distinct rates; these are not global balance values. The immutable profile validates method/tool pairing. Runtime support includes finite `ResourceSource` reserves, atomic destination-preflight capture, tick-stepped `ResourceAcquisitionJob` progress, and `Simulation.RegisterResourceSource/AcquireResource` with explicit vehicle tool and cargo checks. Each job can now be given a hard lifetime quantity ceiling; the final capture is reduced to the exact remaining amount, and a blocked capped capture can retry without consuming another work tick. Capture remains bounded by configured cycle output, remaining source stock, the job ceiling, and destination inventory capacity.

**Current implementation boundary:** the generalized source runtime supports finite gather/harvest/mine profiles and a bounded job primitive. `Simulation.AcquireResource` retains its default unbounded maximum for general callers but now accepts an explicit lifetime quantity ceiling; the delivery-order executor passes its accepted `PlannedDeliveryQuantity` and journals each operation outcome within one live Simulation. The separate `ResourceMine`/`MineRoadSystem` loop implements finite rate-limited mine extraction and assigned-hauler delivery to a named receiver. `Simulation.Extract` remains a separate caller-quantity operation on a mine facility after a co-located MiningDrill check; it is not deposit-definition validation. `Recipe`/`Simulation.Refine` provide a basic single-input/single-output conversion. Deposit composition, grade/depth, regrowth, generalized equipment progression, and a versioned Physics-owned geology evidence contract remain unimplemented. Multi-input/output/byproduct recipe batches are now implemented as synchronous, failure-atomic inventory transformations; timed production and automated factory queues remain unimplemented.

**Important existing naming distinction:** `MineRoadSystem.GetMineLevel` currently counts completed paved lanes with assigned eligible vehicles. It is an operational-lane metric, not geological quality, deposit depth, or facility technology tier. Do not build new progression on that ambiguous label without a compatibility/migration decision.

The design proposal and acceptance questions are tracked in [issue #26](https://github.com/TrentBest/ConstructorBots/issues/26). This section is a domain definition proposal, not an implementation claim.


## Compact world-resource roster and industrial economy — owner review

The proposed canonical world roster is six resources: four familiar industrial foundations plus two fictional periodic-table-style elements. This is a candidate design, not an implemented resource catalog or a locked public canon.

| World resource | Acquisition/source examples | What it builds |
|---|---|---|
| **Ferric Ore** | Mineable iron-bearing deposits; exposed fragments may be gatherable | Iron, steel, structural plate, beams, rails, chassis, tools, conventional ferrite/magnetic materials |
| **Silicate** | Mineable silica/aluminosilicate deposits; loose surface sand/stone may be gatherable | Glass, ceramics, refractory parts, cementitious products, graded road aggregate |
| **Conductive Ore** | Mineable copper-bearing deposits; exposed native copper may be gatherable | Copper, wire, coils, motors, generators, power distribution, electronics |
| **Carbonaceous Feedstock** | Mineable coal/graphite/bituminous shale; loose carbonaceous fragments may be gatherable | Coke/reductant, graphite electrodes, carbon composites, and compatible bituminous binder fractions where source composition supports them |
| **Veyrium (Vy, fictional Z=119)** | Rare mineable exotic deposit | Superconducting/field-conductive dopant for advanced coils, mag-lev guidance, high-efficiency transmission, precision field equipment |
| **Aetherium (Ae, fictional Z=120)** | Rare mineable exotic deposit | Metastable energy-lattice material for advanced storage cores and compact power modules; stores energy but does not generate it |

Veyrium and Aetherium are entirely fictional game elements. Their symbols, atomic numbers, and properties are worldbuilding devices, not claims about real chemistry or actual discovered elements.

**What builds what:** steel requires Ferric Ore plus Carbonaceous Feedstock; asphalt requires Silicate aggregate plus a suitable carbonaceous/bituminous binder; concrete/foundations use silicate-derived binder and aggregate; conventional motors combine conductive coils and ferric magnetic/structural parts; mag-lev adds Veyrium field components and may use Aetherium storage; electronics use Conductive Ore-derived conductors and Silicate-derived glass/ceramic substrates. Advanced construction bots combine steel structures, electrical components, and ceramic/glass parts.

**Trees are not assumed.** Forest biomass/timber is an optional biome feature: standing trees are Harvest sources, fallen wood is Gather; barren moons/asteroids can omit biomass entirely. Timber may offer efficient local recipes for early structures, packaging, or biofuel, but no core progression should require Earth-like flora. A scenario without Carbonaceous Feedstock needs an explicit alternate binder/fuel/import chain; do not silently grant asphalt ingredients.

**Energy is a produced/stored/consumed utility, not a seventh mined resource.** Generation comes from facilities and map conditions (solar, wind, geothermal, hydro, fuel, or later fusion); conductive materials build generators, grids, and motors; batteries store energy; Aetherium improves advanced storage but is not a free energy source. Existing vehicle battery state remains a consumer-side constraint until an explicit generation/storage network is implemented.

All abundance, grades, recipe ratios, generation rates, and capture rates remain scenario-owned. The candidate roster and recipe families are tracked in [issue #27](https://github.com/TrentBest/ConstructorBots/issues/27). This proposal does not expand the current `ResourceKind` enum or claim these recipes are implemented.

## Mine extraction and dirt-to-pavement progression

The starter mine-road loop is now implemented separately from the original track-based freight chain. A ResourceMine has finite integer stock and a fixture-defined extraction rate. MineRoadSystem.ConnectDirtRoad links it to an explicit transfer facility at zero construction cost/work. A service lane has one assigned vehicle and requires mining and cargo-handling tools plus an explicit road-vehicle mass profile. A vehicle cannot be assigned to multiple service lanes simultaneously; the assignment invariant is enforced across the registered lane set before ownership is recorded. A completed cycle delivers to the named receiver and returns the hauler to the mine endpoint.

Delivered quantity is bounded by the minimum of remaining stock, mine extraction rate, vehicle cargo capacity, road payload/gross envelope, and receiver throughput. Dirt and paved road specifications are injected as scenario data. Paving consumes explicit materials, closes the lane during construction, and applies its improved payload/gross limits and travel duration only after work completion. It changes transport capability, not mine yield.

The deterministic fixture passes 77 assertions in Simulation run [#60](https://github.com/TrentBest/ConstructorBots/actions/runs/47737912776), exact source `73ac4d9f05611821b28782382a422370e093b99a`, with .NET 10 and zero warnings/errors. Tests prove zero-cost dirt access, exclusive assignment, a dirt-limited 8-unit delivery, paid pavement work, a 30-unit paved delivery, faster fixture travel duration, exact depletion/delivery of 100 units, tick-stepped outbound/return travel, receiver unload, blocked-unload retry, overweight rejection, independent vehicle-capacity and receiver-throughput limits, and failure atomicity.

The lane now advances in discrete ticks: `BeginDeliveryCycle` loads the assigned hauler and starts outbound travel; `AdvanceLane` consumes ticks, unloads at the explicit receiver, and advances the return leg. The lane remains exclusively occupied until the trip completes. A blocked unload preserves vehicle position, cargo, and trip state so the operation can resume when receiver capacity returns. This is not concurrent traffic: there is no multi-lane scheduler, intermediate road geometry, terrain/grade model, full chassis/wheel compatibility system, Physics-derived deposit composition, or persistent world state. Simulation run [#60](https://github.com/TrentBest/ConstructorBots/actions/runs/47737912776) passed 77 assertions at exact source `73ac4d9f05611821b28782382a422370e093b99a`; Pages run [#127](https://github.com/TrentBest/ConstructorBots/actions/runs/47737947427) validated and uploaded the source-derived lifecycle projection at exact Pages source `09a2276c28d045f49f3c56f717be55609c79edb4`; deployment was skipped. The Pages workflow also ran a headless Chromium acceptance test against the packaged static site. It exercised both order lifecycles, the incomplete-manifest hold, crane-gated paving, service-hauler commissioning, and mine delivery; it reported no browser/runtime/network errors and captured the full-page smoke-preview.png in artifact 16354225649. See [issue #12](https://github.com/TrentBest/ConstructorBots/issues/12) for the next road/mining increments.

## 07 — Finance and physical fulfilment are separate domains

Economy is the authoritative owner of fictional currency identity, account balances, journal entries, and idempotent financial operation receipts. ConstructorBots owns the game policy that authorizes a funding or supplier-settlement operation and retains all physical resource inventory, movement, delivery, and construction fulfilment.

The source-level consumer is `ConstructionTreasury`, backed by the pinned Economy development submodule. Its first tested slice registers a treasury, approved-budget project account, and supplier/payee account; capitalizes finite scenario funds; allocates project funds under the approved budget ceiling; and transfers funds to a supplier. Exact operation retries are idempotent, conflicting operation-ID reuse is rejected, and currency mismatches/insufficient balances/over-budget allocations fail without balance mutation. Supplier settlement does not create or teleport inventory.

Evidence: Simulation runs [#72](https://github.com/TrentBest/ConstructorBots/actions/runs/47754139259) and [#73](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351549) passed the adapter fixture at exact source `6c6e75d971fc77af8c6c52f8bed066ede5bd4c36`. Pages run [#147](https://github.com/TrentBest/ConstructorBots/actions/runs/47754351831) validated the source-derived financial projection; Pages run [#154](https://github.com/TrentBest/ConstructorBots/actions/runs/47754550802) and [#156](https://github.com/TrentBest/ConstructorBots/actions/runs/47754976234) validated six-station visitor artifacts. The follow-on supplier-settlement exact-replay/conflicting-ID test passed dedicated Simulation [#74](https://github.com/TrentBest/ConstructorBots/actions/runs/47754932025) at exact source `0ef94bed5e776a40a2b3b2259bd7733c47baeb8c` (.NET 10 build, 0 warnings/errors); Pages #155 also executed that exact-source harness successfully. Pages #163 validated the updated finance evidence card at exact source `ac59d8f3167ca89ed138da0e9b3833a23db010f4`; Pages #195 subsequently revalidated and uploaded the refreshed Execution artifact at exact source `532e902786f35b876005a4bf8ff3d05562098a73`. This remains process-local fictional accounting—not real-money settlement, market matching, durable finance persistence, procurement, or proof of physical delivery.

## 08 — World-grounded extraction and player-authored infrastructure (planned)

[Issue #17](https://github.com/TrentBest/ConstructorBots/issues/17) records the next owner-established domain slice. The player will select a finite deposit, place an extraction-facility blueprint with footprint/access/extraction ports, draw a road or rail alignment, inspect terrain and crossing constraints, and construct the facility and infrastructure before extraction becomes operational. Design intent, construction progress, and operational connectivity are separate states. Bridges are constructed assets with explicit span/deck/support/clearance/load requirements, not a Boolean route exemption. Rivers are future waterway features with port, depth/width/clearance, and vessel constraints; current shallow-water Physics is not yet a shipping-network model.

Physics issue [#57](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/57) owns terrain/world-building capability discovery. Current inspected foundations include `TerrainHeightField2D` (2D surface elevation, explicit coordinate frame/datum/units), stable-ID radial terrain authoring operations, `SparseMaterialVoxelVolume3d` (sparse 3D material occupancy), and `BathymetricShallowWaterBasin2D` (fixed-bed shallow-water state). They are not interchangeable: surface height fields do not represent underground voids, material IDs do not supply rock mechanics, and the shallow-water basin does not establish river connectivity or vessel navigability. ConstructorBots must consume Physics-owned facts and avoid inventing geology, cut/fill quantities, structural safety, or navigation rules.

CreatorNetwork issue [#7](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/issues/7) remains the trust/rights/provenance review gate for future creator-published cinematics and finalized chassis/part assets. Geometry authoring and physical/gameplay validation remain outside CreatorNetwork. The scale requirement in [issue #8](https://github.com/TrentBest/ConstructorBots/issues/8) is still a target; no 100,000-bot performance claim is made until reproducible benchmarks exist.


## 08 — Ancient constructor lifecycle (initial headless slice)

`AncientConstructorRegistry` is bound to one map ID and owns that map's ancient constructor roster. Definitions identify the map, faction, lineage, site facility/node, explicit restoration materials, work requirement, and restored capability ID. Discovery is idempotent. Restoration validates the full material manifest before mutation, commits materials once, retains partial work, and records one completion event. Registering a map-bound definition through another map's registry is rejected.

This is not yet durable world persistence. The registry and restored state do not yet serialize as part of a complete map save. The capability identifier is recorded, but no empire-wide or map-local gameplay modifier is applied. Ancient wonders, faction-war simulation, map switching/pause, and paid/progression map entitlements remain planned. Simulation [#92](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328454) passed at exact source `a845988c33b3b6fdda2ece8bcc1b703bb28ba194` (.NET 10, 0 warnings/errors). Pages [#202](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328837) validated the exact same source and uploaded the refreshed artifact; deployment was skipped.


## Project-bound design intent

A construction project now owns an immutable snapshot of its selected design element at creation time: archetype, footprint, coordinates, and ports are captured with defensive read-only port storage. It also records the plan-wide revision observed at that moment for provenance. Editing the live plan later changes the current design but not an already-created project's snapshot. This deliberately avoids silently switching an in-flight project to a different blueprint. The revision is not a per-element version and does not represent Physics validation, approved geometry, construction approval, or operational connectivity. Explicit reapproval/cancellation workflows remain future work.


## Explicit authorization before construction work

Construction projects now have a deliberate unapproved state. Creating a project captures a design snapshot but does not authorize work. `ApproveProject` records the captured plan revision and moves the project into the equipment-readiness lifecycle. An attempted `Advance` while unapproved is a no-op with an auditable event: no crew is reserved, no materials are committed, and no work is performed. This approval is a game-level authorization of the captured intent only. It must not be presented as Physics geometry/terrain validation or engineering approval. A later edit to the live plan does not silently rewrite or reapprove the existing project snapshot. Project-backed mine-road lane upgrades reject an unapproved project at binding time; the lane remains planned until the captured project is explicitly approved.

## Construction-fleet contention — verified visitor evidence

The deterministic construction fixture proves exclusive reservation across concurrent projects. The first approved project reserves nine distinct manufactured machines; a second approved project requiring a crane waits without a crew. After the first project completes, its crew is released and the waiting project can proceed. The source-derived Pages report captures the waiting/reserved moment separately from final project state. Simulation [#144](https://github.com/TrentBest/ConstructorBots/actions/runs/47940940402) and Pages [#277](https://github.com/TrentBest/ConstructorBots/actions/runs/47940971320) passed. This proves finite reservation/contention/reuse, not autonomous dispatch or real-time fleet operations.


## World-building: corridor design is now explicit, terrain validation is not

The first player-authored geometry contract is implemented as `CorridorAlignment`: ordered road/rail waypoints, stable endpoints, a monotonic immutable design revision, and an exact world snapshot identity with explicit coordinate frame, unit, elevation datum, vertical-axis direction, and revision. Every revision derives deterministic `CorridorDesignSegment` spans between adjacent waypoints. Segment IDs are scoped to the parent corridor revision and carry ordinal/index/end-point identity, giving future Physics evidence a precise consumer-side attachment key without inventing physical measurements. The simulation harness exercises defensive copies, ordered adjacency, revision-specific segment identity, revision conflicts, and snapshot rebinding. This closes the gap between an abstract graph edge and player-authored corridor intent without claiming that a corridor is physically feasible.

### Owner-review road visual fixture

The deterministic visual-review fixture is separate from player-authored corridor intent. `CorridorVisualFixtureAssertions` defines five stable nodes and four same-layer segments around one registered four-approach at-grade junction. The segments carry Dirt/Pavement examples and the owner-established planned/unapproved, approved/requirements-unavailable, under-construction, and built visual-state samples. A one-tick simulation snapshot records an occupied junction conflict zone and one queued opposing request.

This fixture is authored evidence for Renderer/Visualize to compare two treatments of identical topology. The state labels are not a runtime road-segment lifecycle; coordinates are unscaled design-grid values; no road widths, lanes, shoulders, grade, terrain, clearance, or material properties are measured. The junction snapshot is not continuous road-span occupancy. Simulation #200–#203 verifies fixture integration, occupancy, state-color mapping, and deterministic replay; Pages #384 validates and deploys its source-derived state-key exhibit at exact site source `37ce02a7e4bcf96eabfd2f3ce202d2bf283de6cf`. Renderer [#40](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/40) owns observer-relative semantics; Visualize [#57](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/57) owns backend captures.

Still missing: Physics-backed elevation/slope/material/solid queries, bounds and changed-region semantics, cut/fill measurements, waterway/crossing evidence, construction project realization for corridor segments, and operational route eligibility based on completed infrastructure. Unsupported measurements remain unknown; they are not approximated by ConstructorBots.


## Time-only layout reconfiguration — first slice

The player can now submit an authored `DesignElement` move as a deterministic work project. The project captures the original element snapshot, target coordinates, and explicit work requirement. Partial work leaves the original design position intact; completion revises only the element position and advances the plan revision once. No material manifest or factory/crew prerequisite is charged for this layout-only operation. If the element changes while the project is active, the project becomes terminally `Stale`, fails closed without advancing work, and releases the element for a corrected move rather than overwriting newer design intent. Footprint conflicts remain inspectable after completion.

Operational movement is now implemented as a separate slice in `OperationalRelocationSystem`. Non-mine Facility instances (including pallets and warehouses) and ConstructionFactory instances can move between registered nodes through work-only projects. Facility inventory and factory stock remain attached; facility operations and connected mine-road lanes are blocked during the move; connected lane receiver nodes and typed logistics destinations are rebound only at completion. Factory manufacture is blocked while the factory moves. Vehicles stay at their existing nodes. Mines/deposits and corridor geometry remain excluded pending their own spatial contracts.


The time-only layout move and its planned/partial/completed source projection passed Simulation [#47956986414](https://github.com/TrentBest/ConstructorBots/actions/runs/47956986414) at exact source `54d79df85f4c25d0e211c84d740b925f785a65d0`; Pages [#47956987249](https://github.com/TrentBest/ConstructorBots/actions/runs/47956987249) validated and uploaded the visitor artifact. Deployment was skipped.


## Mine-road endpoint rebuilding — time-only operational slice

An idle mine-road lane can now be retargeted to another transfer facility through a deterministic work project. The lane must be unassigned and have no active trip; once work begins, new assignment and delivery are blocked. Partial work leaves the old receiver bound. Completion changes the transfer facility, node, and optional typed destination together. Registered pallet/warehouse destinations retain their own access/capacity contracts, so a road moved to a warehouse does not bypass the warehouse's paved-access requirement. The operation consumes work only—no materials, factory stock, or crew—and records planned, partial, complete, and stale events.

This does not move the pallet/warehouse/factory facility itself or the mine, and it does not represent road geometry, intermediate positions, terrain, grade, or concurrent traffic. Simulation [#47957995914](https://github.com/TrentBest/ConstructorBots/actions/runs/47957995914) passed at exact source `08bedba800d08c10c31315692e7edacccb4fdac7`; Pages [#47958216062](https://github.com/TrentBest/ConstructorBots/actions/runs/47958216062) validated and uploaded the three-stage endpoint-rebuild exhibit. Deployment was skipped.


## Operational relocation — facility and factory assets

The implementation coordinates a facility's runtime node, its inventory identity, typed logistics-destination metadata, and every mine-road receiver lane connected to that facility. A move cannot begin while any affected lane has an assigned hauler, active trip, upgrade, or other reconfiguration. During work the facility is unavailable to inventory operations and the lanes remain closed. Completion updates the facility node and connected lane receiver nodes together, preserving inventory. Construction factories use a parallel work project; manufacture is blocked during work and the factory's stock is preserved when its node changes. The system does not move vehicles, mines/deposits, or corridor geometry. Simulation [#47961897161](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897161) passed the pallet/warehouse/factory relocation assertions, including stationary vehicles and no-material checks, at exact source `b9d5fa949bc459edd63f49868a843eedffa7f006`; Pages [#47961897491](https://github.com/TrentBest/ConstructorBots/actions/runs/47961897491) validated the three-asset source exhibit and uploaded artifact `16124236010`. Deployment was skipped.


## At-grade intersections and alternating right-of-way — implemented first slice

Same-plane routes can cross through an explicitly authored shared graph node registered as one controlled conflict zone. The controller does not infer connectivity from arbitrary geometric crossings: unshared crossings, unjoined T-junctions, and collinear overlaps remain rejected. Direction A receives the first grant, then B after full clearance; turns alternate while both queues are populated, and an empty preferred queue is skipped. Each approach queue is FIFO.

Vehicles request a reservation for a validated incoming/outgoing segment pair. The granted vehicle enters the junction, occupies it for the configured logical ticks, then clears onto its exit segment. Waiting vehicles do not move or spend energy. Atomic `Simulation.Move` is blocked from bypassing a registered junction, and reservation lifecycle/events are deterministic and replayable. This is one exclusive conflict zone per registered junction, not network-wide traffic scheduling, collision detection, lane changing, autonomous dispatch, multiplayer, or terrain-aware road realization.

Verification: Simulation [#196](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231395) passed the .NET 10 build and executable assertions at exact source `62f844811759e08dac0c369aca70bda4066051e5`; Pages [#371](https://github.com/TrentBest/ConstructorBots/actions/runs/47979231676) validated, uploaded, and deployed the source-derived right-of-way station at exact candidate source `62f844811759e08dac0c369aca70bda4066051e5`. See [Issue #22](https://github.com/TrentBest/ConstructorBots/issues/22). ConstructorBots owns topology and right-of-way; Renderer/Visualize may observe and present source-backed state, while StoryBuilder owns narrative framing. Bridges remain available for genuinely grade-separated crossings.

## At-grade intersections and deterministic right-of-way

A controlled at-grade junction is represented by an explicitly registered shared track node and two distinct incoming approach groups (A and B). It is not inferred from an arbitrary geometric line crossing: unshared same-layer crossings, unjoined T-junctions, and collinear overlaps remain rejected by `TrackNetwork.Add`. Routes are split at the shared node so the topology makes the junction explicit.

`Simulation.RegisterAtGradeIntersection` registers the node, approach segment groups, and a positive logical-tick traversal duration. `RequestIntersectionPassage` validates the vehicle's approach position, incoming/outgoing segment pair, open segment state, and sufficient energy before enqueueing a reservation. `AdvanceTrafficTick` grants one vehicle at a time, initially preferring A, then preferring the opposite direction after the current vehicle fully clears. If the preferred queue is empty, the other queue proceeds. Each direction is FIFO. The reservation records requested, granted, occupied, cleared, and cancelled states; the event trace records grants, occupancy, cancellation, and clearance.

The incoming segment's energy is charged on entry to the conflict node; the outgoing segment's energy is charged only when the vehicle clears to its exit node. A waiting or denied vehicle does not move or spend energy. A vehicle with a pending reservation cannot issue another atomic movement command. `Simulation.Move` also rejects a route that enters a registered conflict node, and rejects direct movement starting from that node, so a caller cannot bypass the staged passage lifecycle.



Route safety is also enforced at graph level: a node with at least three incident track segments and at least one pair of collinear, oppositely directed legs is treated as a geometric multi-approach crossing (including a T-junction). Ordinary route forks without an opposing collinear pair are not misclassified as crossings. Until it is explicitly registered as controlled, `TrackNetwork.FindRoute` will not route through it and `ResolveRoute` will reject movement into it. Registration is limited to a surface-layer-zero node with at least three connected segments. Once registered, the graph may plan through the junction, but `Simulation.Move` still cannot execute across it atomically; the reservation/tick API is required.

The initial model is deliberately one exclusive conflict zone per registered junction. It does not provide turn-specific conflict matrices, collision detection outside registered junctions, arbitrary-network traffic scheduling, lane changing, automatic route dispatch, multiplayer synchronization, or live world traffic. Same-plane junction topology must be authored explicitly; grade-separated routes remain a separate bridge contract. This is simulation behavior backed by deterministic fixtures, not a claim of a playable world.

The executable harness covers A-first admission, exclusive occupancy, multi-tick clearance, B-then-A alternation, FIFO progression, empty-queue skipping, blocked atomic movement, safe cancellation/stale/unknown-token rejection, duplicate pending-request rejection, insufficient-energy preflight without mutation, identical replay of reservation/queue/occupancy/event state, and the source-derived Pages traffic projection. The visitor's right-of-way station renders the deterministic reservation/event fixture and labels it as a fixture rather than live telemetry.


## Shipping crossings and road visual proof — owner direction, not implemented

The owner has established two alternatives for a shipping corridor crossing an existing road/rail transit line: (1) a lower-cost lift bridge that raises for vessel passage and temporarily blocks the crossing transit line, requiring bots to wait safely until the bridge is lowered; or (2) a higher-cost permanent raised rebuild that clears the shipping envelope and avoids recurring lift interruption. Scenario costs remain fixture data. The design and acceptance contract is tracked in [ConstructorBots #23](https://github.com/TrentBest/ConstructorBots/issues/23). The first lift-bridge traffic lifecycle is now implemented over a completed bridge-gated segment (see the executable slice below). This does not establish a navigable river, vessel physics, structural safety, or permanent raised-rebuild construction. A separate evidence-gated decision assessment now compares the two alternatives using named synthetic fixture costs. Physics must provide the relevant versioned water/terrain/clearance evidence; unsupported facts remain unknown.

The owner also requests visual proofs to compare the repository's road interpretation with the intended appearance. [ConstructorBots #24](https://github.com/TrentBest/ConstructorBots/issues/24) defines a source-backed comparison workflow using identical geometry/state in at least two art-direction treatments, semantic parity assertions, deterministic captures, and proposal-only labels for dimensions not supplied by simulation or Physics. [Visualize #57](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/57) owns the backend rendering/capture test work; Renderer owns observer-facing semantics and LOD. ConstructorBots remains authoritative for road topology, road class, construction state, and vehicle/junction state.

CreatorNetwork's inspected development documentation provides a loopback-only recorded-media asset endpoint and host-neutral upload/verified-download client, with a separate explicit publication action. Its creator-studio boundary leaves editing, encoding, thumbnails, and transcoding to authoring/media tools or providers. No procedural geometry, mesh generation, material authoring, or renderer capture capability was evidenced. A discovery request was left on [CreatorNetwork #7](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/issues/7); its existing pause on feature expansion is respected. Captures must not be uploaded or published without creator review and confirmation.


## Crossing strategy assessment — executable decision slice

The pure `CrossingStrategyDecision` policy compares a lower-capital lift bridge with a higher-capital permanent raised rebuild using the named `yard-river-crossing-costs.v1` fixture (120 versus 300 `scenario-credit`). A verified waterway-route evidence item is required for either option; the raised rebuild additionally requires explicit verified shipping-clearance evidence. Missing evidence makes the corresponding option unavailable. Assessment and selection do not consume materials, work, treasury, or mutate track topology; a future construction transaction must revalidate and commit atomically.

The executable assertions cover the cost ordering, named fixture identity/unit, missing-clearance rejection, unknown-route rejection, and selection behavior. The Pages report projects both alternatives and their availability reasons. These are synthetic fixture inputs, not universal balance constants or Physics measurements. A `PhysicsSnapshot` scope label alone is not accepted; the consumer remains fail-closed until a versioned Physics adapter validates source identity, revision, coordinate frame, and coverage. Actual raised-rebuild construction, vessel-time proof of uninterrupted passage, and a versioned Physics evidence adapter remain outstanding.

## Lift-bridge operations — first executable traffic slice

The first operational crossing contract is implemented in src/ConstructorBots.Simulation/LiftBridgeOperations.cs:

- A controller may attach only to a completed bridge-gated track segment, and one segment cannot be registered twice.
- Vehicle transit is endpoint-to-endpoint with a fixture-declared logical traversal duration. The controller records the vehicle's origin and destination while keeping it at the safe holding node until clearance.
- A vessel request transitions the bridge from lowered/open to traffic into draining. No new span admission occurs during draining. The committed occupant completes its remaining ticks before the bridge raises.
- Vehicles arriving while draining, raised, or lowering remain queued. After vessel passage completes and the lowering tick finishes, queued vehicles are admitted FIFO.
- Energy is charged exactly once on clearance. Waiting vehicles do not move, spend energy, or mutate cargo. Pending bridge transit blocks ordinary movement and cargo operations.
- Queued requests may be cancelled; an occupied span may not. Duplicate vessel requests during an active cycle and duplicate controller registration are rejected.

LiftBridgeOperationsAssertions exercises multi-tick span drain, raised-state blocking, endpoint holding, FIFO release, command bypass rejection, cancellation, insufficient-energy preflight, and deterministic replay. The Pages scenario report emits constructorbots.lift-bridge-operations.v1, and the Execution experience presents the occupant, safe holding queue, state, and event trace.

Still not implemented: Physics waterway evidence consumption, connected river topology, vessel draft/navigability, measured clearance, structural safety, permanent raised-rebuild construction and vessel-time traversal, cancellation/failure during vessel passage, and a full shipping simulation. The exhibit is a synthetic gameplay fixture and explicitly labels these gaps. See ConstructorBots #23 and Physics #71.


Verification: Simulation [#48014231842](https://github.com/TrentBest/ConstructorBots/actions/runs/48014231842) passed the .NET 10 build and executable assertions at exact source 1f7fe69f4f686f3aef880fdab46686ccb7ff5cf0. Pages [#48014353279](https://github.com/TrentBest/ConstructorBots/actions/runs/48014353279) validated and deployed the source-derived Execution exhibit at exact site source 5bfe1193e5b9cc075626486fef8c3aaafe95d823. The deployment workflow also passed the canonical development/master branch-pair gate.

## Foundational industrial transport and production graph — owner direction (2026-12-09)

The owner has now defined the opening progression and the larger industrial network in [issue #25](https://github.com/TrentBest/ConstructorBots/issues/25). This is accepted domain direction, not a claim that the full game system is implemented.

The opening decision is deliberately constrained: the player begins with three mining-capable workers, while a level-1 mine accepts one active mining lane/worker. The player must therefore draw routes to separate mines. The route becomes a zero-material, zero-construction-cost dirt road as the assigned workers traverse it. Dirt is the slowest surface and requires large off-road wheels. Later asphalt and mag-lev technologies require compatible vehicle interfaces; mag-lev uses sized magnets rather than wheels. Small, Medium, Large, and XL are the shared size vocabulary, but the compatibility matrix and balance values remain fixture/configuration decisions until explicitly defined.

Keep four capacities separate in the model: (1) mine service capacity (how many miners a mine accepts concurrently), (2) a road resource's maximum lane envelope (up to N lanes, each at the maximum road size), (3) vehicle/road interface compatibility and size, and (4) physical traffic occupancy/right-of-way. The current mine-road service-lane abstraction does not yet represent all four. In particular, its existing per-lane hauler and paved-lane-derived mine-level rules must be reconciled with the new opening dirt-road/miner model before extending them as if they were equivalent.

Road progression is dirt → asphalt → mag-lev. Dirt is free of materials and construction work; asphalt and mag-lev are paid, resource-backed, approved construction projects. Owner-supplied illustrative per-cell values are $1 dirt, $10 asphalt plus asphalt material, and $100 mag-lev plus two processed materials. Example grade-separation values are $1,000 for an asphalt overpass cell and $10,000 for a mag-lev overpass cell plus lane-size cost. These are owner examples, not universal balance constants. Whole-route upgrades retain segment identity and expose per-cell costs. The owner contribution for route redesign is valued at half the material value of the existing roadway; excess redesign cost is charged transparently after that contribution. Exact valuation, rounding, and atomic payment rules remain to be specified in a balance fixture.

Owner topology direction: asphalt supports one overpass layer; mag-lev supports two; underground road layers extend to depth four; rail supports one crossover; shipping and flight corridors do not cross ground roads or each other in the initial ruleset. Existing controlled at-grade intersections and bridge contracts remain distinct and must not be bypassed by generic crossing logic. Exact layer-cost scaling remains a fixture contract.

Buildings are graph nodes with typed input/output ports. Raw resources feed processing facilities; intermediate products feed configurable factories. Production rate depends on recipe cost, available inputs, output capacity, and transport. A factory with missing inputs is idle; any staff animation is presentation-only. Each configured factory output has its own outbound road and dedicated transport bots. Pallets and warehouses expose explicit connection limits; warehouses can add rail connections. A configurable 10-part sorter divides output by priority and reallocates shares when a line cannot accept them, subject to deterministic conservation rules.

Shipyards have explicit docks and port-call services. Ships load/unload at each dock and may repeat circular multi-yard routes. A maximum of three active ships per shipyard is owner direction; ship routes may cross without vessel-vessel collision simulation, but dock occupancy, manifests, calls, route progress, and delivery remain deterministic. Shipyard goods still enter warehouses and continue through ordinary road/vehicle handoffs.

Implementation must reuse existing track/design, construction, finite-fleet, cargo-manifest/receipt, mine-road, typed destination, and bridge/intersection foundations where appropriate. Physics remains the source of measured physical-world evidence; Renderer and Visualize own representation/rendering; StoryBuilder owns narrative continuity rather than mechanics. The staged acceptance sequence and unresolved balance details are recorded in issue #25. The Pages experience should first teach the three-worker/three-mine opening choice, then reveal later industrial stages as clearly labeled implemented proof or roadmap—not as a fictitious playable world.


## Complete resource delivery circuit planning

The graph logistics planner now has a second, read-only planning contract alongside outbound-only `PlanResourceSourceTrip`: `Simulation.PlanResourceDeliveryTrip(vehicleId, sourceId, destinationFacilityId)`. It resolves a deterministic three-leg circuit—vehicle start to source, source to a non-mine receiver, and receiver back to the original start node. The returned `ResourceDeliveryTripPlan` reports each ordered segment list, per-leg and total energy, current battery, source stock, vehicle cargo headroom, receiver inventory headroom, planned delivery quantity, tool compatibility, and whether any leg touches a registered controlled junction.

The planned quantity is the minimum of available source stock, free cargo, aggregate receiver capacity, and remaining integer headroom for the source resource. Circuit energy includes the return leg, preventing an outbound-only battery check from being mistaken for a complete trip. The planner itself remains read-only. The sequential order executor composes it with existing movement, bounded acquisition, cargo handoff, and fully staged controlled-junction reservation/tick authorities; see the delivery-order section below.


### Controlled-junction delivery choreography

The complete delivery-circuit plan now exposes ordered controlled-junction handoff records for each route leg, including incoming/outgoing segment IDs and configured traversal duration. It marks any route that starts or ends inside a conflict node as unstaged. This is planning metadata only; the existing reservation/tick lifecycle remains the sole movement authority, and no traffic is reserved during planning. Simulation [#48236089491](https://github.com/TrentBest/ConstructorBots/actions/runs/48236089491) passed the .NET 10 build and deterministic assertions at exact source `22aa53b3887dab652c9f13ca92c13acc31c64a11`; Pages [#48236123339](https://github.com/TrentBest/ConstructorBots/actions/runs/48236123339) passed static validation, generated the source-derived three-leg junction choreography projection, and uploaded artifact `16252540284` at exact source `34e460b413451c579b1191fb76a6258aa13fb02d`. The deploy job was skipped; no public Pages update occurred.

## Delivery execution boundary — command-shaped route actions

The complete resource-delivery planner now emits a route-action sequence for all three circuit legs. Normal movement actions are segmented so they cannot enter a controlled junction; the junction itself is represented by one exact incoming/outgoing passage action with its energy requirement and traversal duration. This aligns the plan with the actual Simulation.Move, RequestIntersectionPassage, and AdvanceTrafficTick contracts instead of treating a junction crossing as an ordinary movement segment.

The route-action list is now consumed by the order executor. Ordinary chunks use `Simulation.Move`; complete `IntersectionPassage` actions use the existing `RequestIntersectionPassage` and `AdvanceTrafficTick` authorities, retaining pending reservation identity until clearance. The executor handles these actions on outbound, delivery, and return legs without creating a second traffic manager. Approved-project material delivery is implemented through CreateConstructionDeliveryOrder; durable recovery, concurrent callers, cancellation, and multi-resource order transactions remain open.

Verification for this increment: Simulation [#48236778402](https://github.com/TrentBest/ConstructorBots/actions/runs/48236778402) passed the deterministic .NET 10 assertions at `02e38ff3b91ffb3dc7a13ca92c13acc31c64a11`. Pages [#48236870926](https://github.com/TrentBest/ConstructorBots/actions/runs/48236870926) passed static validation and generated the route-action projection at `f9b0199781a951649f8bd36d51838ea55b1177fb`; artifact `16253250202` was uploaded. The deployment job was skipped.


## Controlled-junction feasibility correction

The complete-circuit feasibility predicate now includes complete intersection staging. If any leg begins or ends at a controlled conflict node, the plan is infeasible and that leg has no route actions; a route that is otherwise affordable and correctly equipped is not allowed to masquerade as executable. This follows the existing reservation contract, which requires both an incoming approach and outgoing segment. The Pages command-boundary copy exposes the same rule. Planning remains read-only.

## Bounded resource-delivery order execution

The executor accepts only fully staged circuits and one active order per vehicle. It performs outbound movement, bounded acquisition, delivery movement, atomic receiver unload, and return. Each caller operation ID is replay-safe within one live Simulation instance; blocked operations retain their original result and may be retried with a new ID. Controlled-junction operations are also replay-safe: a repeated operation returns its original snapshot without advancing the traffic tick or changing the reservation. Simulation #298 and Pages #513 verify per-operation replay stability throughout the junction fixture at exact source `df6578eeb262669c759ca0a692f7382ea326b59a`. Pages #514 validates the source-derived junction scene at exact site source `f08858be33a0a60799a8d51adf62c9caaa7aef9f`.

The first execution slice now composes `ResourceDeliveryTripPlan` with the existing simulation authorities. `Simulation.CreateResourceDeliveryOrder` accepts a unique in-memory order ID, one vehicle, one finite registered source, one non-mine receiver, one resource kind, an exact quantity, and the vehicle's original node as the return point. `AdvanceResourceDeliveryOrder` executes one operation at a time: outbound movement, one quantity-bounded acquisition advance, delivery movement, atomic receiver unload, and return. `GetResourceDeliveryOrder` exposes an immutable snapshot.

Operation identity is `(OrderId, OperationId)`. Same-key/same-argument replay returns the original snapshot; conflicting acquisition-tick arguments fail. A blocked stage is retained and may be retried with a new operation ID after its precondition changes. The source capture ceiling is enforced by the existing `ResourceAcquisitionJob`; movement remains `Simulation.Move`; receiver credit remains `Simulation.UnloadCargo` with its typed physical receipt. A completed acquisition session is reset when a new order is accepted for the same vehicle.

This is not a general dispatcher: it accepts only fully staged controlled-intersection circuits and has no durable or concurrent journal, cancellation, or process-restart recovery. The optional CreateConstructionDeliveryOrder path binds one resource-kind order to an approved project owned by the same Simulation, targets the project's site facility, and reserves active inbound quantities against the remaining material manifest. The order delivers physical material but does not approve the project or advance work; ConstructionSystem and the existing MineRoadSystem adapter remain authoritative. Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`, including multi-resource project fulfillment, incomplete-manifest gating, same-project overbooking rejection, independent same-site project reservations, generic-order bypass rejection, aggregate finite receiver-capacity reservation, and finite crane reuse. Pages uploaded artifact `16263242688`; deployment was skipped.


## Approved-project-bound material delivery

`Simulation.CreateConstructionDeliveryOrder` accepts one resource-kind order only when the target project is approved, unfinished, and owned by the same Simulation as the order executor. The method derives the destination from the project's site facility and validates that the source resource is in the required-material manifest. It accounts for site stock and active inbound orders bound to the same project/resource, plus unbound generic orders to the same site/resource. Generic orders cannot bypass an active project-bound reservation, and all active orders reserve finite aggregate receiver capacity. This prevents two active delivery orders from independently promising the same remaining material. A blocked order retains its reservation because cancellation is not implemented.

The verified vertical slice supplies two BridgeKit units and one RawOre unit to an approved paving project through separate project-bound orders. Construction remains blocked until the full multi-resource manifest is present. The delivery vehicles acquire from finite registered sources, unload through existing typed physical receipts, and return. The existing ConstructionSystem then commits both materials and reserves its manufactured crane; MineRoadSystem advances the bound project and changes the lane from dirt to pavement only at `WorkComplete`. An eligible hauler subsequently delivers ore to the warehouse, and the mine's derived level becomes one. The Pages scene is a source-derived process view, not a live player session.

Simulation [#314](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608437) and Pages [#532](https://github.com/TrentBest/ConstructorBots/actions/runs/48260608899) passed at exact source `0ff467df60a8d929d41bca5772f0ed539a04eced`; Pages uploaded the source-derived multi-resource construction scene as artifact `16263242688`. Deployment was skipped.


## Player-operated Fabrication Yard session — first browser slice

The new ConstructorBots.Experience assembly exposes FabricationYardSession, a disposable in-memory adapter over the real simulation. The visitor can independently dispatch the BridgeKit and RawOre orders, advance each order one operation at a time with unique operation IDs, attempt construction while the material manifest is incomplete, advance crane-gated work after the manifest is complete, assign a service hauler only after the lane is paved, and run a mine-to-warehouse delivery cycle. Snapshots expose project/work state, material commitment, site inventory, finite-source balances, vehicle position/energy/cargo, lane state, mine stock/level, warehouse ore, and recent events.

The standalone ConstructorBots.Browser project hosts this adapter through .NET 10 Blazor WebAssembly. The C# Simulation and Experience assemblies execute in the browser; JavaScript does not recreate resource, traffic, construction, or mine-road rules. The session is ephemeral and local to the tab. The fixed authored yard does not yet let players draw corridors, change resource quantities, manage multiple projects, cancel orders, persist state, or coordinate concurrent fleets.

Simulation [#335](https://github.com/TrentBest/ConstructorBots/actions/runs/48443972274) passed at exact code source 8a1d5ceb935917cdf3eb0af133ca13be0e32dfd3 with 0 warnings/errors. Pages [#570](https://github.com/TrentBest/ConstructorBots/actions/runs/48444483644) passed at site revision 6903481e0a778911e963da8548c74a00a61b3ee9 and uploaded artifact 16354225649; deployment was skipped.


## Player-authored corridor intent — bounded design surface

The browser session now composes the existing `CorridorAlignment` model rather than inventing a JavaScript geometry authority. Visitors can author three ordered gameplay-grid waypoints (yard, via, mine), choose one declared road technology and lane count for the two spans, and revise the immutable alignment. Revision IDs scope each span; invalid geometry and lane counts fail closed, and rejected edits leave the last valid design intact.

The local coordinate frame is explicitly a gameplay-grid fixture. The design is not terrain-aware and does not imply buildability, physical length, price, construction resources, crossing clearance, or a live TrackNetwork edge. Physics remains the owner of terrain/material/clearance evidence; ConstructorBots must consume a declared Physics snapshot before any terrain-dependent buildability claim. The live Fabrication Yard logistics route remains the original fixed topology and is unaffected by this design instrument.


Verification: Simulation [#348](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179122) passed at exact code source `8058b4154e5a76d20e0c6b187c94e8e377fdd728` (0 warnings/errors). Pages [#587](https://github.com/TrentBest/ConstructorBots/actions/runs/48449179713) passed at the same source, published the Blazor WebAssembly app, exercised corridor author/revise plus the full live dispatch → manifest hold → construction → paving → commissioning → ore-delivery loop in Chromium, checked mobile overflow and reset, and uploaded artifact `16356710607` (14.6 MB). The publication/deployment gates were skipped.


## Corridor visual projection and blocked-order recovery

The normalized corridor plan view is presentation derived from the current immutable CorridorAlignment. It maps X/Y into a fixed SVG frame for legibility; Z remains in the ordered coordinate readout. This is not a measured scale, terrain survey, Physics query, or spatially accurate world map.

The visitor command adapter exposes the simulation's existing blocked-order resume behavior. A Blocked order may advance again with a fresh operation ID; the original resume phase is retained by Simulation, and the UI surfaces the current blocker reason. This is transient retry, not cancellation, durable recovery, or a concurrent command protocol.

Simulation [#357](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853097) passed the .NET 10 build and deterministic assertions at exact source `d7536671d7696b03788cd2c195d429c9fad36222` (0 warnings/errors). Pages [#599](https://github.com/TrentBest/ConstructorBots/actions/runs/48450853342) passed at the same source, including the Blazor WebAssembly publish and Chromium acceptance, and uploaded artifact `16356856614` (14.6 MB). Chromium verified corridor author/revise, the normalized SVG plan-view updating for changed relative geometry, unchanged live TrackNetwork, the complete dispatch → manifest hold → construction → paving → commissioning → delivery loop, mobile layout, and volatile reset. Deployment gates were skipped.


## Physics terrain-query producer update — 2026-12-10

TheSingularityWorkshop.Physics `development` now has an exact-head-verified 2D elevation point query: `GeologicalTerrainRevision2D.QueryElevation` returns `TerrainElevationQueryResult2D` tied to the queried revision, with coordinate frame, vertical datum, linear unit, positive vertical direction, requested coordinates, and explicit `Supported` / `OutsideBounds` / `InvalidInput` / `NumericalFailure` outcomes. Elevation is nullable outside the supported outcome. Physics Build and Tests [#47987576896](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47987576896) passed at exact source `ae1afeddcb4e7d535c4a318ef65515d8e5e9a98a`.

ConstructorBots does not yet consume this query. A point result does not prove ordered segment coverage or corridor buildability, and the 2D height field cannot answer caves/overhangs/multiple surfaces. The separate 3D material query still requires explicit coverage semantics. The corridor adapter remains deferred until these boundaries are represented by a stable producer contract.


## Controlled-junction order interruption and recovery

The delivery order now has a tested recovery path when its pending intersection reservation is cancelled while still `Requested`. On the next operation it observes the Cancelled reservation, clears the pending reservation identity, and retries the same route action with a new reservation ID. Cargo, source debit, vehicle position, and energy are preserved. A traffic tick then grants and immediately occupies the replacement reservation, moving the vehicle into the junction node and charging the incoming segment. Once occupied, cancellation is rejected; the order must finish the crossing before it can proceed. The final fixture has one Cancelled reservation and two Cleared passages.

This does not implement whole-order cancellation, compensation, route replanning after topology changes, concurrent callers, or durable crash/restart recovery. The Pages timeline is derived from the same C# assertion projection.

Simulation [#360](https://github.com/TrentBest/ConstructorBots/actions/runs/48453324969) passed at exact C# source `d10319358fb9a496c94163461938bca82e5c2620` with 0 warnings/errors. Pages [#611](https://github.com/TrentBest/ConstructorBots/actions/runs/48453348582) passed the deterministic projection, Blazor WebAssembly publish, and Chromium acceptance at exact Pages source `138420d396f5a8f676fa6720d294ec9336f29dbb`, uploading artifact `16357512683` (14.7 MB). Chromium verified the full player-operated yard, corridor author/revise and normalized SVG preview, responsive layout/reset, and the source-derived four-stage junction interruption/recovery timeline. The deployment gate was skipped.


## Multi-project mine expansion and level-two operation

The FabricationYardSession now composes a second approved construction project with a second logical mine-road lane. The visitor must deliver the second project's own BridgeKit and RawOre manifest; a partial manifest keeps construction waiting. The first completed project's crane is reused, lane two changes from dirt to pavement only at its own `WorkComplete`, and a second eligible service hauler must be assigned before mine level becomes 2. Both lane trips can then be started and advanced through `MineRoadSystem.AdvanceAllLanes`; two deliveries complete on the shared tick.

This is a fixed authored expansion fixture, not arbitrary project authoring, player-drawn road geometry, Physics-backed route feasibility, or a general traffic/collision scheduler.

Simulation [#378](https://github.com/TrentBest/ConstructorBots/actions/runs/48455419946) and Pages [#634](https://github.com/TrentBest/ConstructorBots/actions/runs/48455420362) both passed at exact source `0eb92d5d5ec08bec6158c51f4ead0b32fb316f85`. Simulation completed with 0 warnings/errors and passed the multi-project/multi-lane FabricationYardSession assertions. Pages passed the deterministic scenario, Blazor WebAssembly publish, and Chromium acceptance, uploading artifact `16358771819` (19.9 MB). Chromium exercised the second project's separate BridgeKit/RawOre manifest hold, crane reuse, lane-two paving gate, second hauler assignment, mine level two, and two deliveries through the shared `AdvanceAllLanes` tick; it also retained corridor author/revise, mobile layout, reset, and junction recovery checks. The deployment gate was skipped.

## Typed production graph vocabulary

- **Facility port:** a named, resource-typed input or output boundary belonging to one operational facility.
- **Port buffer envelope:** the maximum resource quantity the port can represent as available/accepted stock in the current readiness model.
- **Transfer ceiling:** a per-operation maximum declared on a port and bounded again by the connection. It is not a per-tick throughput rate.
- **Port connection:** a point-to-point logical output-to-input edge with matching resource identity and a currently open route snapshot. It is topology, not cargo movement.
- **Production readiness:** a read-only assessment of recipe input stock, port declarations, port buffer room, and aggregate inventory capacity. A blocked facility is idle for the proposed batch; no production clock is implied.

The first runtime slice is deliberately narrow: one port per resource and direction on a facility, one connection per endpoint, matching-resource edges only, and deterministic TrackNetwork route evidence. Physical deliveries still require the existing vehicle/order/cargo-receipt lifecycle. No automatic inventory sharing, transport dispatch, timed production, or factory output configuration is implied.

Exact-revision verification for this slice: Simulation [#398](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613185) passed the .NET 10 build and deterministic assertions at source `4ef583aca32bda8eb5d6ca50b474f9024901ac48`. Pages [#673](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578) passed static validation, source-derived C# projection, Blazor WebAssembly publish, and Chromium acceptance at the same source; artifact [16364249825](https://github.com/TrentBest/ConstructorBots/actions/runs/48469613578#artifacts) uploaded (20.5 MB; SHA-256 `79194fdb759dd6762057f1ec161e427c177ac7df39a30c88b363503f63319393`). The deploy job was skipped; public Pages was not changed.


## Explicit industrial batch command

Typed facility ports now support an explicit synchronous processing command at a refinery. The caller supplies the facility, immutable recipe, batch count, and operation ID. Readiness enforces input stock, input/output port buffers, per-operation transfer ceilings, and aggregate inventory capacity before the existing atomic recipe mutation is applied. A replay-safe production receipt captures the consumed inputs, primary outputs, byproducts, and resulting local inventory.

This is not an autonomous factory. There is no production clock, queue, scheduler, implicit port transfer, shared inventory, or cargo movement. Suppliers must still be delivered to physically by existing vehicle/delivery-order mechanisms; produced stock must likewise be loaded and delivered through those mechanisms. This keeps ConstructorBots' industrial processing authority distinct from its physical logistics authority.


Exact-revision industrial batch evidence: Simulation [#404](https://github.com/TrentBest/ConstructorBots/actions/runs/48477292749) and Pages [#682](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428) passed at `e5c609de309712bb3bfd7859649375c659570397`. The Pages artifact [16369396715](https://github.com/TrentBest/ConstructorBots/actions/runs/48477293428#artifacts) was uploaded; deployment was skipped.

## Spatially inspectable mining deposits — implemented foundation

A finite mine may now use discrete ResourceDepositBlock records rather than only an aggregate stock count. Each block has a stable identity, resource kind, and scenario-owned X/Y/Z coordinate. Acquisition removes captured blocks from the remaining underground set only after destination inventory capacity has been preflighted; extracted blocks are retained as an inspectable history. Ordering is deterministic (depth, row, column, then ID). A four-capacity starter-miner fixture proves four one-block work cycles deplete exactly four blocks and that a full hold cannot remove a fifth. Existing scalar-stock sources remain supported.

**Not yet implemented:** generated voxel terrain, geometric excavation/cut surfaces, underground camera/rendering, starter off-road chassis and tool-slot placement, player-drawn route assignment, surface emergence, physical delivery to headquarters, return-to-face routing, or a repeated mining policy. The new records are authoritative simulation data for a future observer; they are not themselves a rendered underground view.


## Storage crane and traversal vocabulary

- **Crane pick/place operation:** one explicit command transferring exactly one resource unit from a co-located vehicle to a registered Pallet/Warehouse inventory.
- **Crane transfer receipt:** the existing physical CargoTransferReceipt emitted for each committed one-unit move; the source of truth for observer animation.
- **Crane reservation:** a session-level single-vehicle lock held until the vehicle is empty or the session is explicitly cancelled.
- **Storage traversal composition:** owner-authored per-upgrade counts of dirt, asphalt, and mag-lev lanes, kept distinct from storage capacity, mine service capacity, and road throughput.
- **Empty player-placeable lane slot:** a design affordance unlocked after six mag-lev lanes; it is not a constructed or operational lane.

The configured progression is level 1 = 1 dirt; level 2 = 2 dirt; level 3 = 3 dirt; level 4 = 1 asphalt + 2 dirt; level 5 = 2 asphalt + 1 dirt; level 6 = 3 asphalt; levels 7–9 = 4, 5, then 6 asphalt; levels 10–15 convert one asphalt lane per level to mag-lev until six mag-lev lanes; level 16 exposes three empty slots.

Implemented on development: one-block crane transactions, per-block receipts, in-memory idempotent replay, single-vehicle crane reservation, capacity-blocked atomicity, and the explicit progression configuration. Not implemented: a moving crane/animation engine, upgrade construction, route editing, drag-to-connect, bend editing, or physical feasibility. The Pages panel labels the progression as configuration rather than an executable upgrade system.


Exact-revision verification for the storage crane and traversal progression: Simulation [#419](https://github.com/TrentBest/ConstructorBots/actions/runs/48485064755) passed at source `833231b98a5f0299578b637f8f16ee487e7fbbb8`. Pages [#700](https://github.com/TrentBest/ConstructorBots/actions/runs/48485065113) passed deterministic projection validation, Blazor WebAssembly publishing, and Chromium acceptance; artifact [16372846614](https://github.com/TrentBest/ConstructorBots/actions/runs/48485065113#artifacts) uploaded. The deploy job was skipped; public Pages was not changed.


## Owner direction — road-authored vehicle execution (2026-12-11)

The owner has clarified that roads, not vehicles, own route instructions. Vehicles execute typed ordered segment instructions; the proposed vehicle FSM is MovingForward, TurningLeft, TurningRight, YieldingToCrossTraffic, Working, and Unloading. Resource workers repeat Working until finite cargo capacity is reached, then return and unload. Destroyed-road handling requires a stop on the adjacent intact tile and a yield state. Player route ghost authoring begins at HQ/resource edge slots, creates a longest-axis initial route, and supports perpendicular segment dragging with directional arrows, inserted bends, and zig-zag outcomes. Road segments will eventually own typed operating policy/signs; Physics owns grade, braking/traction, curve rollover, and crossing feasibility. At-grade crossings require equal elevation; the owner-described three-above/four-below lane capacity remains a design constraint, not current runtime behavior. The detailed conceptual contract and implementation boundary are in [Road-Authored Vehicle Execution](ROAD_AUTHORED_VEHICLE_EXECUTION.md). `RoadSegmentInstruction` / `RoadSegmentInstructionSet` now provide a source-implemented ordered Straight/Curve instruction contract with signed declared grade and exact corridor-revision/segment/endpoint validation. Vehicles do not yet consume these instructions. None of the proposed vehicle FSM, capacity loop, ghost editor, sign/speed enforcement, Physics dynamics, or destroyed-road behavior should be presented as implemented.

## Host-side route-ghost ledger persistence qualification — 2026-12-12

The separate `ConstructorBots.Persistence` assembly now implements the local host-file adapter for the versioned route-ghost ledger. It provides explicit missing/load/recovery results, create-only writes, digest-based compare-and-save, same-host cross-process coordination with a named OS mutex, backup preservation/recovery, and injectable file-operation failures. The browser-hosted Simulation and Experience remain independent of the persistence assembly.

At exact development source `099331f17b0d65fba52c32c0811f371b855a1667`, Simulation [#473](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636061) passed the expanded .NET 10 assertions on Ubuntu 24.04, macOS 15, and Windows 2025. The suite injects failures before temporary-file creation, during partial write, after flush, during backup replacement, and during primary replacement; it verifies preservation of committed data and backup recovery. Two independent .NET writer processes compete with the same expected digest and distinct candidates; exactly one commits and the other receives an explicit stale-digest rejection. Pages [#752](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329) passed static validation, source-derived scenario projection, WebAssembly publishing, and live Chromium acceptance. Artifact [16637323938](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329#artifacts) uploaded (20,551,399 bytes; SHA-256 `f41aeb867bf7d3aea71646c80e994307bb5831a9d8482269f7556f81ff6388b7`). Deployment was skipped; public Pages was not changed.

This persists the route-ghost design ledger only. It does not persist world sessions, construction projects, vehicles, inventories, or Economy state. It does not turn authored route geometry into constructed roads or Physics-certified corridors. Filesystem-specific crash and power-loss guarantees remain unqualified.

## Simulation aggregate persistence boundary — 2026-12-17

The current source does not expose a durable Simulation snapshot or process-restart restore contract. The route-ghost host-file adapter is a separate document store and must not be described as world/session persistence.

A correct save boundary spans a composition of bound operational systems, not a serializer around one project or one `Simulation` instance. `ConstructionSystem` is separately constructed against a Simulation and owns factory/manufacturing provenance, construction projects, realized-facility identity, batch replay receipts, and construction commissioning issuance/consumption state. The Simulation partials own topology (including controlled-junction membership), design-plan content/revision, facilities and inventories, vehicles and their energy/cargo/commissioning state, scenario/manufactured registration, resource sources and active acquisition jobs, cargo-transfer receipts, event history, and operational/commissioning receipt registries. Additional operational systems (including mine-road and relocation coordinators) bind to these same domain objects and must be included or reconstructed through an explicit composition contract.

Resource-source state is not reducible to a remaining-stock integer: spatial deposits retain remaining and extracted block identities/order. Active acquisition jobs are live per-vehicle state created against that vehicle's cargo inventory. A restore must preserve source depletion, extraction history, job progress, and the single vehicle/cargo relationship. Similarly, receipt object identity, consumed fingerprints, build bindings, and relocation guards are correctness state, not disposable telemetry.

The safe design is versioned immutable DTOs with stable identities, dependency-ordered hydration into a private unpublished composition, cross-reference and invariant validation, and atomic publication only after validation succeeds. Each transitional subsystem must either have a reconstructable continuation DTO or an explicit quiescent-save rejection policy; opaque object-bound traversal/commissioning continuations must never be serialized as if they were durable. This contract is not implemented yet; see [issue #5](https://github.com/TrentBest/ConstructorBots/issues/5) for the implementation sequence and acceptance requirements.



## Primary lander — bootstrap industry and modular progression

The primary lander is owner-established progression direction: a modest starter refinery/manufacturer that sustains the player while a larger industrial operation is established, and remains expandable as a permanent first structure. The proposed upgrade axes are deliberately independent: output/manufacturing multiplier (first milestone doubles a one-constructor batch to two), scoped input/resource-acquisition efficiency, and active player overcommand capacity for construction bots. The lander uses typed module bays and project-gated upgrades; tier schedules and costs remain fixture/configuration inputs pending owner approval. This is not yet implemented as an authoritative lander or player command system. Reuse ConstructionSystem manufacturing, typed production recipes/batches, finite resource acquisition, and approved project work/material/equipment gates. Do not conflate overcommand with vehicle count, mine service level, road lane capacity, or factory output. See [Primary Lander Progression](PRIMARY_LANDER_PROGRESSION.md) and [issue #29](https://github.com/TrentBest/ConstructorBots/issues/29).


## Vehicle domain verification refresh — 2026-12-15

Air and Water are no longer merely vocabulary/policy fixtures: the Simulation owns separate directed route networks and domain-specific movement. Both distinct build contracts now have route-backed commissioning traversals, with regression tests for live-load changes, failed/terminal traversal behavior, receipt denial, fresh-route recovery, and static setup rejection. Live-load violations are evaluated after the successful segment movement and retain that movement's state changes; insufficient-energy movement is preflighted atomically. The browser experience still exposes only Ground garage/proving, and none of these tests are Physics certification.

Exact CI: Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123) passed Ubuntu 24.04 and Windows 2025; macOS 15 remains queued. Pages [#49496812364](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364) passed Chromium acceptance and uploaded artifact [16857139672](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364/artifacts/16857139672). Public deployment was skipped on `development`.


## Air/Water commissioning enrollment and receipt-registry accounting — 2026-12-15

The final lifecycle hardening now verifies more than state snapshots. After underpowered or discontinuous Air/Water setup is rejected, a different valid build fingerprint can enroll the same vehicle, proving preflight rejection did not leave stale enrollment behind. After a live-load or energy-interrupted traversal fails, a different build fingerprint is rejected, preserving the original enrollment binding; only a fresh traversal of that exact build can recover. Matching-looking forged receipts are rejected without changing commissioned state or event history, and successful traversals reject duplicate receipt issuance. Both independent build abstractions exercise these checks in Air and Water.

Simulation [#49498891354](https://github.com/TrentBest/ConstructorBots/actions/runs/49498891354) passed the .NET 10 deterministic assertion harness on Ubuntu 24.04, Windows 2025, and macOS 15 at exact source `f818e841ef1d62e811e8df72a2f163a0083030a8`. Pages [#49498892031](https://github.com/TrentBest/ConstructorBots/actions/runs/49498892031) passed source-derived validation, WebAssembly packaging, and live Chromium acceptance; artifact [16859272579](https://github.com/TrentBest/ConstructorBots/actions/runs/49498892031/artifacts/16859272579) uploaded (21,329,053 bytes). The canonical branch gate and deploy job were skipped on `development`; no public deployment is claimed.

**Boundary:** the visitor-operated garage remains Ground-only. Air/Water are headless deterministic game-simulation capabilities, not playable flight/boat stations and not aerodynamics, hydrodynamics, flightworthiness, seaworthiness, or Physics certification.
