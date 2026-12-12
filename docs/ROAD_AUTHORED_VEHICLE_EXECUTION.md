## Latest verified route-ghost ledger file persistence — 2026-12-12

The route-ghost commit ledger now has a separate host-side file adapter. At exact development source `099331f17b0d65fba52c32c0811f371b855a1667`, Simulation [#473](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636061) passed .NET 10 assertions on Ubuntu 24.04, macOS 15, and Windows 2025. Tests cover create-only writes, SHA-256 compare-and-save, independent writer processes competing on the same expected digest (exactly one commits), stale-digest rejection, backup recovery, and injected failures before temporary-file creation, during partial write, after flush, during backup replacement, and during primary replacement. Pages [#752](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329) passed static validation, source-derived scenario projection, WebAssembly publishing, and live Chromium acceptance; artifact [16637323938](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329#artifacts) uploaded (20,551,399 bytes; SHA-256 `f41aeb867bf7d3aea71646c80e994307bb5831a9d8482269f7556f81ff6388b7`). Deployment was skipped. This is host-side route-ledger persistence, not general world/session persistence. Filesystem-specific crash and power-loss guarantees remain unqualified.


# Road-authored vehicle execution contract

## Latest verified revision-history increment — 2026-12-12

Simulation [#456](https://github.com/TrentBest/ConstructorBots/actions/runs/49010896817) and Pages [#737](https://github.com/TrentBest/ConstructorBots/actions/runs/49010897158) passed at the same exact development source, `e2ed64de0cb849cb7d3d5ccc835db19a21bf4b2a`. The simulation regression accepts two consecutive route-ghost edits and verifies the first accepted candidate becomes the second commit's exact source, the original baseline remains available, identity sets and declared lineage remain revision-bound, both receipts are retained in order, and a wrong-world candidate is rejected against the current revision. Pages passed static assembly, deterministic source-derived scenario projection, .NET WebAssembly Fabrication Yard packaging, live Chromium acceptance, and artifact upload. Artifact `16632492685`: 20,525,671 bytes; SHA-256 `882de423b3dba4bcf37477c5880dc9a015f99fe68bb514ff6221f94c42412122`. The deployment guard and deploy job were skipped on `development`; no live Pages publication is claimed. The design ledger object remains in-memory and single-writer; its separate host-side file adapter now provides versioned save/load, compare-and-save, backup recovery, and same-host cross-process coordination, qualified by Simulation #473 across Ubuntu 24.04, macOS 15, and Windows 2025. This does not establish general world/session persistence or filesystem-specific power-loss durability.


**Status:** Owner-established gameplay direction · conceptual contract, not implemented runtime behavior  
**Owner:** ConstructorBots  
**Physics boundary:** Physics owns physical feasibility and vehicle/road dynamics  
**Presentation boundary:** Renderer/Visualize owns scene geometry and telemetry; StoryBuilder owns visitor narrative

## Core principle

**Roads tell vehicles how to move.** A vehicle executes an ordered sequence of road-segment instructions. It does not independently invent the route geometry. This separates player-authored network intent from vehicle execution and Physics evaluation.

A future segment instruction needs:
- Stable logical segment identity, independent of any one geometry revision.
- Revision-scoped geometry/evaluation identity, so stale Physics evidence cannot be reused after edits.
- Start and end positions in a declared coordinate frame.
- A typed function, initially including straight-flat, straight-grade, and curve.
- Operating policy such as a speed limit and optional signs/drive overrides.
- A validated connection to its predecessor/successor and endpoint port.

The existing TrackSegment is an endpoint graph edge with energy cost and bridge metadata. `CorridorEndpointSlot` and `CorridorEndpointSlotSet` now capture owner-declared HQ entrance and resource-edge endpoints with explicit IDs, positions, outward cardinal directions, and availability. The slot set is immutable metadata only: it does not reserve a slot or select an endpoint. `CorridorRouteGhost` now captures an explicit candidate path bound to one available HQ entrance and one available resource edge slot, with immutable waypoints, a world snapshot reference, and a route revision. It validates exact endpoint positions, the declared outward direction at the HQ, approach from the declared outward side at the resource, nonzero axis-aligned spans, and no waypoint revisits. The caller supplies the path; the type does not generate bends, reserve either endpoint, mutate the road network, or prove buildability. `CorridorAlignment` remains an ordered waypoint span whose segment IDs are scoped to a corridor revision. `CorridorSegmentIdentitySet` now supplies a separate caller-assigned logical ID for every span in one exact revision, for both `CorridorAlignment` and `CorridorRouteGhost`. `CorridorSegmentLineage` records explicit one-to-one continuity, split fan-out, and merge fan-in across revisions. Route-ghost editing can therefore preserve or split logical identities explicitly across immutable revisions without inferring continuity from the new segment ordinals. It rejects identities outside the referenced revisions and duplicate links. Missing links mean retired or newly introduced identity; no identity is inferred from ordinal, coordinates, or geometric similarity. The contract deliberately leaves identity inheritance choices to the route-authoring authority. `RoadSegmentInstruction` and `RoadSegmentInstructionSet` now add a road-authored, ordered instruction contract over those spans. Each instruction binds the exact corridor ID/revision, revision-scoped segment ID, start/end waypoints, a Straight/Curve function, and a signed owner-declared grade percentage (positive uphill, negative downhill). The set requires exactly one instruction per segment in traversal order and rejects stale revisions or mismatched endpoints. `FabricationYardSession.AuthorRoadInstructions` accepts a complete ordered set for the current drafted corridor, retains the exact instruction revision, ordered functions, and owner-declared grades in the visitor-session snapshot, rejects incomplete or stale/mismatched sets through `RoadSegmentInstructionSet`, and clears the set whenever geometry is revised. The Blazor Fabrication Yard now exposes controls for both spans: visitors select Straight/Curve and enter signed grade percentages, then inspect the resulting revision-bound instruction list. The Chromium smoke test authors both spans, checks the function/grade readouts, revises geometry, verifies invalidation, and authors the next revision. Simulation [#499](https://github.com/TrentBest/ConstructorBots/actions/runs/49037383174) passed on Ubuntu 24.04, macOS 15, and Windows 2025 at source `f27dbf5136e6dd5bca309a91154a6ac936ba9c6a`. Pages [#781](https://github.com/TrentBest/ConstructorBots/actions/runs/49037685121) passed source-derived projection, WebAssembly packaging, and live Chromium acceptance at source `4cf345da5839c32be964c3c71157262e2dcf7a7e`. Artifact [16644150267](https://github.com/TrentBest/ConstructorBots/actions/runs/49037685121#artifacts) uploaded (20,806,754 bytes; SHA-256 `b1dc90846a82830b4adcffe064fea9984ebbce16e7b51727990db6ff38ebca29`). The branch-pair deployment gate was skipped; no public Pages deployment occurred. This remains visitor-session design authoring, not vehicle instruction consumption, task-FSM traversal, physical road construction, or Physics-evaluated road/gait.

## Vehicle state and task loop

Owner-proposed vehicle FSM states:
1. MovingForward
2. TurningLeft
3. TurningRight
4. YieldingToCrossTraffic
5. Working
6. Unloading

The vehicle consumes the next segment instruction and performs the corresponding movement state until the supplied endpoint/curve completion condition is met. At a segment boundary it requests/reads the next segment instruction. Geometry and path progression belong to the road instruction, not an ad hoc vehicle route solver.

A resource worker repeats Working (mining, gathering, or another assigned operation) until its finite storage capacity is reached, then returns on its assigned route and Unloads. Work quantity is therefore bounded by available source stock, tool eligibility, and remaining vehicle capacity. The existing resource acquisition and delivery foundations are discrete and quantity-bounded, but do not yet implement this continuous FSM/work-until-full loop.

### Destroyed-road response

If the next road segment is destroyed, the vehicle must stop at the adjacent non-destroyed tile and enter YieldingToCrossTraffic; it must not enter the destroyed segment. Safe-stop tile selection, occupancy/reservation, right-of-way semantics, recovery, and deadlock handling require explicit contracts and deterministic tests. Do not infer that the existing controlled-intersection reservation model already covers destroyed-road incidents.

## Player-authored route ghost

Route authoring begins from either an HQ edge entrance slot or a target resource edge slot. Dragging creates a route ghost. The initial route:
- Uses the longest axis-aligned dimension directly off the start according to the start slot's direction.
- Then turns toward the closest available slot on the target's approached edge, using the shortest final leg.
- Exposes directional arrows when a ghost segment is selected.
- Allows perpendicular dragging of that selected segment. The edit inserts perpendicular leg(s), producing the early turn, a turn back toward the target edge, and the final approach; it removes/replaces the maximum-axis routing that is no longer applicable.
- Must support the extreme valid case: a purely zig-zag route.

The preview and committed route must be generated by the same deterministic edit model. The UI must not show a drag result that the authoritative command model cannot commit. Endpoint slots/ports need explicit identities and availability rules. Split/merge edits need explicit segment lineage; ordinal or coordinate similarity is not sufficient identity.

**Latest route-ghost commit-ledger evidence:** Simulation [#450](https://github.com/TrentBest/ConstructorBots/actions/runs/48947995263) passed at exact source `d704059f64b407a34fde92aca49d0a4b7d58ff15`; Pages [#731](https://github.com/TrentBest/ConstructorBots/actions/runs/48947995467) also passed on that exact source, including Chromium acceptance and artifact upload [16605649259](https://github.com/TrentBest/ConstructorBots/actions/runs/48947995467) (20.5 MB; SHA-256 `bc8942d49eb862c506bee40dda10efb05642c66564bab8bf9026ec6c498cb6a3`). Deployment was skipped. A follow-on code/test increment (`098ce729980a2364282d98f67a205f6c7a1d2cc9`, `389ae7c5b7654153d0e97ee91814ca000578cd17`) makes lineage-link hashing independent of input enumeration order because lineage is a relation rather than an ordered traversal; its regression passed Simulation [#48948447824](https://github.com/TrentBest/ConstructorBots/actions/runs/48948447824) at exact source `389ae7c5b7654153d0e97ee91814ca000578cd17`; Pages [#48948447942](https://github.com/TrentBest/ConstructorBots/actions/runs/48948447942) passed at that same exact source, including live Chromium acceptance and upload of artifact [16606225453](https://github.com/TrentBest/ConstructorBots/actions/runs/48948447942) (20,523,561 bytes). Deployment was skipped.

## Deterministic perpendicular route editing

`CorridorRouteGhostEditor.ApplyPerpendicularOffset` accepts an existing ghost, its expected revision, a revision-scoped selected segment ID (or a 1-based ordinal convenience overload), a perpendicular coordinate axis, and a signed offset in the ghost's declared world coordinate frame/unit. It replaces the selected span with a three-span dogleg: move onto the offset axis, traverse parallel to the selected span, then return to the original endpoint. The returned ghost preserves its ID, world snapshot, and selected endpoint slots while incrementing the revision. The normal ghost constructor revalidates the HQ departure and resource approach constraints, so an edit that displaces either constrained endpoint span is rejected.

Each route ghost exposes ordered spans with revision-scoped IDs and exact waypoint endpoints, so a selection is valid only within the exact revision that produced it. Repeated edits can create a zig-zag from explicit caller inputs. Simulation [#435](https://github.com/TrentBest/ConstructorBots/actions/runs/48940931299) and Pages [#716](https://github.com/TrentBest/ConstructorBots/actions/runs/48940931646) both passed at exact source `213b9d7a85eac52bc96a998d6308ea790a391e80`; Pages uploaded artifact `16602756880` (20.5 MB), with deployment skipped. The follow-on implementation adds a `CorridorSegmentIdentitySet(CorridorRouteGhost, ...)` overload and deterministic assertions for caller-declared one-to-three split lineage after a perpendicular edit. Source and test commits are present at `cfe2c238807312883fc24f7b76f100e3fd61bf5c`; Simulation [#437](https://github.com/TrentBest/ConstructorBots/actions/runs/48946286830) passed the .NET 10 build and deterministic assertions, while Pages [#718](https://github.com/TrentBest/ConstructorBots/actions/runs/48946286983) passed on the same exact source: static experience assembly, source-derived scenario projection, live C# WebAssembly Fabrication Yard, Chromium acceptance, and artifact upload [16604718425](https://github.com/TrentBest/ConstructorBots/actions/runs/48946286983) (20.5 MB). Deployment was skipped. The operation performs no snapping, unit conversion, automatic route generation, collision or crossing check, endpoint reservation, road-network mutation, receipt creation, or Physics feasibility evaluation. The same deterministic operation is suitable as the future authoritative preview/commit calculation, but no browser drag UI exists yet.

## Segment operating policy and signs

The owner proposes CRUD over road signs attached to a segment. Signs communicate operating policy and vehicles obey that policy. Initial examples:
- Speed limit 25 through a turn, then 35 on the straight after it.
- 60 as the current proposed upper speed ceiling.
- Optional grade-specific drive/gear overrides on slope segments.

These values are owner examples, not universal constants or currently enforced limits. Policy must be typed, validated, and versioned with the segment. The exact sign vocabulary, precedence, directionality, default policies, and drivetrain controls need further definition before implementation.

## Physics-owned dynamics

Physics must evaluate geometry and vehicle/load conditions. Downhill segments require braking/retarding behavior; uphill segments require greater effort. A loaded vehicle entering a curve too quickly may overturn. Physics—not the road editor or Renderer—must own the feasibility and quantitative consequences:
- Grade, traction, braking, speed, load, and drivetrain evaluation.
- Curve path/radius and rollover safety.
- Road/vehicle compatibility and supported operating envelope.
- Crossing, ramp, clearance, and structural feasibility.

Do not invent coefficients, safe-speed formulas, gear ratios, grade thresholds, or universal limits from the examples. A road segment may carry requested operating policy; Physics returns evaluated feasibility/evidence for a precise geometry and world snapshot.

## Intersections and vertical layers

At-grade intersections are permitted only when lanes cross at the same elevation. The owner describes capacity for up to three lanes high and four below. This is a design constraint to formalize, not a capability established by the current integer-layer graph. Distinct vertical layers, ramps, and crossings require explicit topology plus Physics validation. Existing registered graph nodes and bounded at-grade reservations are narrower primitives.

## Ownership and implementation order

1. **ConstructorBots:** stable logical segment identity, revision-bound geometry, endpoint slots, route ghost generation, perpendicular drag edit commands, split/merge lineage, immutable receipts, stale-revision rejection, topology rules, vehicle task state, traffic and gameplay commands.
2. **Physics:** physical survey/evaluation, grade and curve dynamics, braking/traction, rollover, compatibility, and crossing feasibility.
3. **Renderer/Visualize:** route ghost, segment geometry, direction arrows, signs, road/vehicle inspection, and execution telemetry.
4. **StoryBuilder:** narrative reveal and continuity. It must not imply an inert or conceptual editor is live.

Recommended slices:
- Define the segment instruction and identity/evidence model.
- Define endpoint slots and deterministic ghost routing.
- Implement perpendicular edit commands, zig-zag coverage, receipts, stale-edit rejection, and split/merge lineage.
- Define and test the vehicle instruction protocol and FSM transitions.
- Add capacity-bounded work and destroyed-road safe-stop/yield behavior.
- Add typed segment policies/sign CRUD, then Physics evaluation.
- Connect the tested command model to the Fabrication Yard UI and source-derived Pages evidence.

## Current evidence boundary

**Implemented:** TrackSegment graph edges, corridor waypoint spans, revision-scoped corridor segment IDs, explicit logical identity sets and split/merge lineage metadata, stale corridor revision checks, `RoadSegmentInstruction` / `RoadSegmentInstructionSet` with typed Straight/Curve function, signed declared grade, exact endpoint/revision binding, and ordered completeness validation; owner-declared endpoint slot inventories; `CorridorRouteGhost` as an immutable, explicitly supplied candidate path with revision-scoped segment IDs; and `CorridorRouteGhostEditor.ApplyPerpendicularOffset` as a deterministic immutable revision operation that selects by exact segment ID (with ordinal convenience overload) that inserts a three-span dogleg on a caller-selected perpendicular axis and signed offset. Assertions cover repeated edits and zig-zag paths. Also implemented: build-plan specifications; bounded resource acquisition/delivery; controlled-intersection reservation/tick behavior; and the separate source-derived Pages experience. Deterministic assertions now cover ordered instructions, stale-revision rejection, missing segments, and out-of-range grade declarations.

**Not implemented:** automatic route-ghost generation or endpoint selection; endpoint reservation; browser/editor drag interaction and directional-arrow UI (the domain edit command now accepts an explicit selected segment, axis, and offset); durable preview/commit history and road-network mutation; collision/intersection/clearance checks for edited paths; vehicle consumption/execution of the instruction set; automatic or persisted logical identity assignment (the current identity and lineage sets are explicit metadata contracts only); persisted lineage and runtime use of split/merge lineage; vehicle FSM states listed above; work-until-capacity loop; destroyed-road safe-stop/yield; road signs/speed policies; grade/curve vehicle dynamics; and owner-described layer capacity rules.

A visual demonstration of any unimplemented behavior must be labeled conceptual. Build and test the authoritative contract before exposing a live interaction.


## Revision-bound route-ghost preview and commit

`CorridorRouteGhostCommitLedger` is the in-memory, single-writer design commit boundary. It is initialized with one committed route-ghost revision and its complete ordered logical segment identity set. A preview must target the same route identity, exactly the next revision, the unchanged world snapshot/coordinate conventions, a complete candidate identity set, and explicit lineage from the current committed revision. The preview digest is deterministic over the complete source and candidate route snapshots: route identity/revision, world reference, both endpoint slots (slot and owner IDs, role, position, outward direction, and availability), ordered waypoints, segment identities, and lineage edges. Changing an endpoint owner while preserving the slot ID and route geometry is covered by a regression assertion. The digest's length prefixes and integer values use invariant-culture formatting, with a regression run under `ar-SA` to prevent process locale from changing preview identity. The canonical stream uses explicit section tags and collection counts for route snapshots, endpoint slots, waypoints, identities, and lineage links, avoiding ambiguous concatenation between variable-length collections.

Commit rechecks that the preview's base revision is still current, verifies its content digest and identity/lineage bindings, then advances the ledger and returns an immutable `CorridorRouteGhostCommitReceipt`. Replaying the same committed preview returns its original receipt. A competing preview based on the superseded revision is rejected without changing the current route. The receipt identifies the accepted design revision and counts; it is not a build authorization or physical-feasibility result.

The ledger is deliberately in-memory and single-writer. It does not provide durable recovery, cross-process identity, concurrent-caller safety, Physics evaluation, cost estimation, construction approval, endpoint reservation, or live `TrackNetwork` mutation. It now also retains an in-memory `RevisionHistory`: the initial route/identity baseline and, for every accepted commit, the exact source and candidate route snapshots, both identity sets, declared lineage, and immutable receipt. The exposed history is a defensive read-only collection. This is an inspectable audit chain within one ledger instance—not serialized storage, restart recovery, tamper-evident journaling, or cross-process replay. The new regression checks the retained transition and rejects collection mutation. Simulation [#454](https://github.com/TrentBest/ConstructorBots/actions/runs/48949600866) passed the .NET 10 build and deterministic domain assertions at exact source `0a1c52194938489349cd8cc96d289a25d4b54f0e`. Pages [#735](https://github.com/TrentBest/ConstructorBots/actions/runs/48949601113) passed static assembly, deterministic scenario projection, WebAssembly Fabrication Yard packaging, live Chromium acceptance, and artifact upload. Artifact `16606112866` is 20,527,580 bytes (SHA-256 `61fab5e5859aae83f6c4ec1d1b78eb1e133b78b59e0bbc2622297f4df47ea6a9`). The deployment gate and deploy job were skipped; public Pages was not changed. The first candidate's Simulation #443 and Pages #724 runs exposed a route-fixture error: the test edited the final span and correctly tripped the endpoint-approach invariant. The fixture was corrected to edit an interior segment; Simulation #444 passed at `eeb8c7e30329f2917642971d1ead87c7ad830d85`. A separate deterministic-digest assertion is now included. Simulation [#445](https://github.com/TrentBest/ConstructorBots/actions/runs/48947491114) passed at exact source `cea9cb2f6d595fe0bf34cac2dc14aeb32a2e2567`, including independent preview-digest reproducibility; Pages [#726](https://github.com/TrentBest/ConstructorBots/actions/runs/48947491294) is still running its browser/WebAssembly acceptance pipeline.


## Latest codec verification — 2026-12-12

The versioned route-ghost ledger codec and its strengthened deterministic regressions passed Simulation [#461](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217481) and Pages [#742](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217810) at exact source `9c9fb97df2791379df2a2c259d1634798a1584ca`. The regression proves byte-for-byte JSON round-trip stability and adjacent-revision continuity for route geometry and identity assignments. Pages completed live Chromium acceptance and uploaded artifact [16632309075](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217810#artifacts) (20,548,154 bytes; SHA-256 `d2c4b7292629da87297fc74c1c85644dc684f13bbcd30c4531434bb6f61c7dff`). Deployment was skipped on development. Serialization does not imply durable persistence, atomic file replacement, crash recovery, or multi-writer safety. Full evidence and scope: [Codec verification record](CORRIDOR_ROUTE_GHOST_LEDGER_CODEC_VERIFICATION.md).


## Modular vehicle construction and test-drive contract — 2026-12-12

The first modular vehicle assembly slice is now implemented in `VehicleAssembly.cs`. A chassis declares its vehicle domain (Ground, Air, or Water), archetype, dry mass, base payload, gross-mass ceiling, and required part slots. A part declares its compatible domain, slot, mass, payload contribution, propulsion contribution, and optional ground mobility interface. Assembly rejects duplicate slots, missing required slots, cross-domain parts, absent propulsion, and gross-mass-limit violations. Its immutable resultant reports the selected part IDs, calculated dry mass, payload capacity, maximum gross mass, propulsion rating, and mobility interfaces.

Every domain receives the same test-drive acceptance protocol: a course declares its domain, required checkpoints, minimum propulsion rating, and maximum test load; a run supplies completed checkpoints, observed load, and a safe-completion assertion. The evaluator binds its receipt to the exact chassis and ordered part IDs. Domain mismatch is rejected; incomplete, unsafe, underpowered, or overloaded runs fail. The current regression fixture demonstrates a modular ground kart and rejection cases.

**Scope boundary:** these are deterministic construction and acceptance contracts, not a rendered garage, live parts catalog, interactive Mario-Kart-style selector, real vehicle dynamics, or a Physics-backed test-drive simulation. Test-drive run measurements are currently supplied by the caller; this increment does not yet enforce a persisted test-drive receipt in vehicle dispatch/operation. Airframe and hull archetypes are represented in the domain vocabulary, but air/water propulsion, lift, buoyancy, stability, and control-surface part catalogs remain to be defined. The resultant is a declared accounting model, not a prediction of real-world performance. Physics must own physical feasibility and telemetry; Renderer/Visualize owns the build bay and test-course presentation; StoryBuilder owns the reveal and visitor narrative.

## Modular assembly verification — 2026-12-12

At exact source `55588808135d1e5359ca11b4574af4cb58652825`, Simulation [#49029077664](https://github.com/TrentBest/ConstructorBots/actions/runs/49029077664) passed the .NET 10 build and all deterministic assertions on Ubuntu 24.04, macOS 15, and Windows 2025. The new vehicle-assembly assertions include a ground kart, fixed-wing aircraft, and workboat build/test-drive, plus rejection coverage for invalid slot selections, wrong-domain courses, unsafe/incomplete runs, payload overload, and gross-mass overload.

Pages [#49029078034](https://github.com/TrentBest/ConstructorBots/actions/runs/49029078034) passed source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance. Artifact [16640575558](https://github.com/TrentBest/ConstructorBots/actions/runs/49029078034) uploaded (20,569,899 bytes). The deployment job was skipped; public Pages was not changed. The test-drive protocol still evaluates caller-supplied run evidence and is not yet integrated as an operational dispatch gate or backed by Physics telemetry.


## Chassis-defined mobility, transactors, and ancient combination — 2026-12-12

`VehicleArchitecture.cs` extends the earlier slot model with explicit chassis mounting mechanics. A chassis now declares its locomotion profile (wheels, treads, bipedal, tripedal, quadrupedal, hexapedal, flight, buoyancy, water propulsion, or rail-bound), supported travel environments, individually identified mount points, accepted module kinds, mount mass limits, and optional combination-role metadata. Modules contribute mass, payload, propulsion, and optional work-transactor capabilities. The first transactor vocabulary includes drills, backhoes, tractor blades, mechanical hands, cargo manipulators, and harvesters; currently mounted module definitions cover drill, backhoe, tractor blade, mechanical hand, and cargo manipulator.

The architecture resultant reports the chassis-owned locomotion profile, exact mounted modules, mass, payload, gross-mass ceiling, propulsion, and distinct work capabilities. A road-compatible walking chassis can therefore be represented without treating it as a wheeled vehicle. This remains a deterministic capability/accounting contract: locomotion names do not implement gait, balance, traction, flight, buoyancy, rail guidance, or Physics feasibility.

The same file adds a five-role ancient combination contract: Core, LeftArm, RightArm, LeftLeg, and RightLeg. Five distinct pilot identities must each supply one relic chassis; AI pilots count as players. The current validator requires a shared combination standard and shared docking-interface identifier. It produces a five-member resultant only; it does not animate docking, simulate combined locomotion, merge inventories, transfer control, or implement combat.

The next game-design layer is deliberately separate: player starter chassis and earnable module/chassis unlocks; resource-backed fabrication and repair; operational commissioning with Physics-derived test evidence; relic discovery across a seeded multi-world search; and boss encounter/combat systems. Those are not claimed as implemented by this increment.


## Vehicle architecture and relic assembly verification — 2026-12-12

The expanded VehicleArchitecture.cs contract now binds ancient relic identity to actual chassis configuration: a relic-role chassis must declare a mandatory combination mount, assembly must include exactly one mounted CombinationCoupler, and that module carries the docking-interface identifier. AncientRelicParticipant can only be constructed from the resulting relic build, so a normal constructor cannot claim an ancient role by supplying arbitrary strings. The five-role combiner verifies five unique pilot identities, roles, standards, and the shared docking interface; AI pilots count toward the five.

Simulation [#487](https://github.com/TrentBest/ConstructorBots/actions/runs/49033994893) passed at exact source cd526b17eec1e00a95ffd96dfbfac523cdcf3d92 on Ubuntu 24.04, macOS 15, and Windows 2025. Tests cover chassis mount compatibility, walking locomotion metadata, work-transactor resultants, mount mass limits, five-role assembly, AI participation, duplicate pilots/roles, incompatible docking, and rejection of non-relic builds. The result remains a headless assembly/compatibility contract; it does not physically dock vehicles or simulate combined movement/combat.


Pages [#766](https://github.com/TrentBest/ConstructorBots/actions/runs/49033995226) passed at the same exact source cd526b17eec1e00a95ffd96dfbfac523cdcf3d92: source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance all succeeded. Artifact [16642297817](https://github.com/TrentBest/ConstructorBots/actions/runs/49033995226#artifacts) uploaded (20,597,402 bytes; SHA-256 08a278065a7219801559c37f82c97a07c5b1a80dc958e26f2701dad875142647). The deployment gate and deploy job were skipped; public Pages was not changed. This is a validated build artifact, not a public deployment.


**Current integration boundary:** chassis-owned Wheels, Treads, and bipedal/tripedal/quadrupedal/hexapedal Walking declarations now adapt into the existing MineRoadSystem mobility interface through an explicitly supplied interface kind and size tier. The commissioned build's road environment and dry mass must agree with the road profile. Mine delivery additionally requires mounted Drill and CargoManipulator transactors and bounds quantity by the chassis payload and gross-mass envelope. A deterministic bipedal fixture now completes assignment and a full mine-to-receiver round trip. This is not a gait implementation or Physics evidence: traction, foot placement, balance, terrain clearance, braking, and dynamic safety remain unverified. The existing owner-configured Wheels/Maglev compatibility rules are not bypassed.


## Commissioned walking chassis integration — 2026-12-12

At exact development source `94f12e85406cd074c1edf51e8dbaf84a9f40269d`, Simulation [#49035158033](https://github.com/TrentBest/ConstructorBots/actions/runs/49035158033) passed the .NET 10 build and deterministic assertions on Ubuntu 24.04, macOS 15, and Windows 2025. The integration adds explicit `Walking` and `Treads` road mobility interface kinds alongside existing `Wheels` and `Maglev`; the chassis-to-road adapter requires the commissioned locomotion mode to map to the supplied interface, requires `TravelEnvironment.Road`, and requires road empty weight to match chassis dry mass. The mine-road delivery path checks the assembled build for Drill and CargoManipulator transactors and caps the load by its payload and gross-mass envelope. A bipedal constructor fixture is assigned to a scenario-configured Walking/Medium dirt lane, starts a bounded mine duty, and completes the existing outbound/return trip. An air-only chassis is rejected by the road adapter.

This is a headless compatibility and duty-execution contract, not physical locomotion. It does not consume `RoadSegmentInstructionSet`, execute a vehicle FSM, or prove gait, foot placement, balance, traction, braking, clearance, or terrain feasibility. Physics-owned evaluation is still required before calling the walker physically road-capable. Existing wheel/maglev compatibility remains scenario-authored and unchanged. Pages [#49035158233](https://github.com/TrentBest/ConstructorBots/actions/runs/49035158233) passed source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance at the same exact source `94f12e85406cd074c1edf51e8dbaf84a9f40269d`. Artifact [16643006244](https://github.com/TrentBest/ConstructorBots/actions/runs/49035158233#artifacts) uploaded (20,601,141 bytes; SHA-256 `f9efd941b3d47b4a0388539f44d91e4b13016e86019536b48114ece1a2df24ca`). The branch-pair deployment gate and deploy job were skipped; no public Pages deployment occurred.

## Revision-bound instruction execution cursor — 2026-12-12

RoadSegmentInstructionExecution is the deterministic handoff between a complete authored instruction set and a future vehicle/task consumer. It exposes the next ordered segment through BeginNext(activeCorridorRevision) and advances only when the caller explicitly acknowledges that exact active segment with CompleteCurrent(segmentId, activeCorridorRevision).

- The cursor is permanently bound to the instruction set's corridor ID and revision.
- Repeated begin requests while a segment is active return the same instruction; they do not skip or duplicate progression.
- Out-of-order completion and completion without an active segment are rejected without changing state.
- Repeating the immediately preceding completion acknowledgement is idempotent.
- Every begin/completion operation checks the caller's active corridor revision and rejects stale design state.
- Completion is reached only after every authored segment has been acknowledged in order.

The deterministic assertion fixture verifies ordering, begin retry, rejected out-of-order completion, duplicate completion acknowledgement, stale-revision rejection without state mutation, preservation of function/grade metadata, and terminal completion.

This cursor is a progression protocol, not a vehicle movement solver, task FSM, route planner, road-construction operation, or Physics evaluation. It does not decide when a physical segment has been traversed; a future vehicle/task integration must supply a trustworthy completion signal and handle occupancy, obstacles, destroyed roads, reservations, and recovery through their owning contracts.
