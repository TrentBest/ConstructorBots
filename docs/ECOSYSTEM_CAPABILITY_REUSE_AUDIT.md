# Ecosystem Capability Reuse Audit — First-Person Construction World

**Audit date:** 2026-12-19  
**Consumer:** ConstructorBots / The Construction Foundry  
**Authority:** source inspection of the named repositories' `development` heads. This is an integration inventory, not a claim that the capabilities are already connected to ConstructorBots.

## Decision

**Do not create a ConstructorBots terrain engine, collision engine, renderer, or device-input framework.** The ecosystem already contains substantial source-owned capabilities. Compose them through their owning contracts and extend those owners only where an exact gap remains.

The target is one host-neutral construction-world experience: terrain and physical state remain authoritative in Physics; ConstructorBots owns construction/logistics domain behavior and its player interaction semantics; FSM_UserIO carries semantic interactions; each host acquires devices and presents the same Experience; Renderer/Visualize manifest observer-specific geometry and pixels.

## Existing capability inventory

### Physics — authoritative terrain, spatial volume, and collision

Inspected `TheSingularityWorkshop.Physics` development head `30320bc0b56023d0f94c0bd17399815ee9027781`.

**Already implemented:**

- `TerrainHeightField2D`: immutable cell-centred elevation samples, explicit coordinate frame, vertical datum, linear unit and positive vertical direction; plane/ramp/bowl construction; bilinear in-bounds sampling and surface-normal calculation; deterministic radial-brush editing.
- `GeologicalTerrainRevision2D` and its revision store/candidate flow: immutable revision identity, parent lineage, event provenance, optimistic commit and stale-candidate rejection. `QueryElevation` returns revision-bound `TerrainElevationQueryResult2D` with explicit supported/outside/invalid/numerical-failure outcomes.
- `SparseMaterialVoxelVolume3d`: sparse chunked 3D material occupancy, material counts, validated edits, immutable snapshots and deterministic boundary-surface extraction. `VoxelSurfaceMesh3d` is exposed-face block geometry with per-triangle material IDs and outward normals; it is not a smooth isosurface.
- Geological 3D voxel revisions, envelopes, provenance and column/material queries; `IcosphereSurfaceMesh3d` provides deterministic spherical triangular topology.
- Collision MicroBundles 5204–5208: swept-AABB query, bounded stop/slide response, top-face support observation and static support-polygon feasibility.

**Important gaps:**

- The 2D height field cannot represent caves, overhangs or multiple surfaces.
- Sparse voxels and their boundary mesh do not by themselves provide a terrain character-collision controller or a smooth walkable surface.
- Current collision MicroBundles are bounded static-AABB contracts; they are not general triangle-mesh/heightfield character collision, dynamic grounding, or a complete first-person controller.
- The Physics MicroBundle inventory currently exposes collision/kinematics/contact adapters, not a terrain/heightfield/voxel-terrain query provider.
- The producer's 2D terrain, 3D geological volume, derived mesh and collision query must remain distinct representations with explicit spatial metadata and revision linkage.

Existing Physics work to extend rather than duplicate:
- [Physics #57 — terrain authoring, generation, and world-building](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/57)
- [Physics #73 — character/world collision for inhabited 3D Experiences](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/73)

### Singularity City — an existing Physics terrain consumer

Inspected `TheSingularityWorkshop.SingularityCity` development head `a625bf5baa18125cd27030e67eb4cfd7b131207c`.

City already has:
- `assets/js/physics-terrain-adapter.mjs`, a read-only importer for `singularity-physics.terrain-heightfield.v1`, preserving row-major samples and source/frame/grid/vertical provenance.
- A pinned 24×18 Physics-produced volcanic-terrain JSON snapshot and an accessible, initially hidden elevation overlay.
- A separate City-derived finite-difference slope field and overlay; it does not mutate Physics samples.
- Explicit spatial-transform schema and tested affine transform/inverse utilities.

Boundaries that matter:
- The pinned terrain snapshot is a local east/north metre grid with a model-relative datum; it is not georeferenced or aligned to Greenhollow/Tacoma.
- No transform has been assigned to that Physics snapshot.
- The City importer handles the 2D height-field export. The 3D sparse material-volume importer/render path is explicitly not implemented.
- City documentation explicitly assigns physical terrain generation/evolution to Physics, civic geography to City, and terrain meshing/presentation to Renderer/Visualize. City does not claim live Physics collision or a playable first-person terrain world.

This is the strongest existing consumer example. Reuse its source/provenance and transform lessons; do not copy its JavaScript terrain logic into ConstructorBots or treat its 2D overlay as a 3D scene.

### Renderer and Visualize — scene and manifestation contracts

Inspected `TheSingularityWorkshop.Renderer` development head `20a05c8ac699303637c942bb8fb39cd18e60a3c0` and `TheSingularityWorkshop.Visualize` development head `dbeb9239ac97f22b82751679505864eb8f318eb5`.

- Renderer has immutable source-revision-bound scene/resource/entity snapshots and observer-specific `RenderView` transforms. It owns representation/fidelity selection, not physical collision truth.
- Visualize has immutable scene snapshots, indexed CPU geometry with validated vertex/index buffers, draw/material/frame contracts, perspective-projection proof work and a browser WebGPU backend proof.
- The existing browser backend evidence is bounded (single indexed, non-instanced draw; no production depth-tested multi-command scene pipeline). It is not yet a complete ConstructorBots 3D renderer integration.

Reuse the contracts and provider-owned backend. Do not copy a renderer, use Three.js, or substitute an SVG scene for the intended 3D world.

### FSM_UserIO — semantic interaction, not device acquisition

Inspected `FSM_UserIO` development head `800b1645469f569ae63ebf150e79b596611e9b7a`.

- `SemanticInteraction`, intent/context/observation/payload/feedback types provide a source-neutral semantic boundary.
- The FirstPersonInteractionHostSample proves keyboard and touch movement can converge on one application-owned movement intent, pointer look remains separate, and inspect is a distinct host-gated action.
- FSM_UserIO does not own device discovery, player/camera state, collision, authorization, or gameplay policy. The consuming host interprets native observations and constructs the semantic envelope.

ConstructorBots should continue to define its semantic vocabulary once and consume the shared UserIO contract. Host adapters should not grow independent gameplay rules.

### AnyApp, WebApp and MyVR — host maturity is not yet equivalent

Inspected:
- AnyApp development `7247c0195d8682e200aaff958ad39e31353e5cba`
- WebApp development `663d19ce33eb41549fea2dc901d901265e9da645`
- MyVR development `8cdefaab06319f009285bca75dcc785594f44186`

- AnyApp composes Experience manifests through FSM_COS and has a WPF/native host. Its current host contract explicitly lacks a general typed Experience action/event contract; native presentation/input integration is not yet the portable gameplay contract.
- WebApp is an ASP.NET Core host with a static Pages architecture destination; a live shared first-person runtime is not established by that portal.
- MyVR has a real Quest 2 Android/OpenXR lifecycle, stereo view acquisition, swapchain creation and image acquire/wait/release candidate. It still submits zero projection layers; it has no Vulkan drawing path or visible Experience renderer.
- Therefore, one shared domain/Experience is the right architecture, but the three host adapters must each be implemented and independently accepted. Do not call all three playable/supported yet.

### SingularityBunnies and other adjacent repositories

- SingularityBunnies provides valuable scale/fidelity and visitor-experience patterns. Its own current visitor-journey document identifies its browser exhibit as a temporary standalone JavaScript/Three.js page, not the Workshop-native Renderer/Visualize host. Reuse its proven domain/observer separation and narrative lessons, not its browser renderer as the ConstructorBots production stack.
- MyCity and TheSingularityWorkshop.GameSystems were checked for terrain/mesh/physics/world paths; no matching reusable terrain implementation was found in the inspected development trees.
- TheForge contains legacy Unity scenes and packages. It is not the production path for this Experience and is not a reason to reintroduce Unity.
- The relevant production ownership remains Physics + Renderer + Visualize + FSM_UserIO + the host adapters above.

## ConstructorBots integration status and next steps

Current ConstructorBots development contains:
- A host-neutral `FirstPersonPlayerSession` consuming FSM_UserIO semantic interactions.
- A Browser input probe for keyboard/touch movement and mouse/touch look.
- An Experience-layer `FirstPersonPhysicsAdapter` that composes existing swept-AABB movement/support evidence and has deterministic tests.

It does **not** yet contain:
- A revisioned terrain/world snapshot supplied to the player session.
- Heightfield/voxel terrain traversal or mesh collision.
- Dynamic grounded actor state or a complete character controller.
- A Renderer → Visualize → Browser scene path.
- A complete player-operated 3D construction loop.
- independently qualified AnyApp, WebApp and MyVR adapters.

Recommended integration order:

1. **Physics first:** coordinate #57 and #73. Select the right 2.5D height-field versus 3D voxel representation; define a revision-bound surface/contact query and supported/unsupported outcomes; expose stable, independently useful typed MicroBundles only after the contracts are source/test validated. Preserve the current AABB capabilities as a useful bounded fallback, not as the terrain solution.
2. **Use City as the consumer reference:** align the producer envelope, coordinate conventions, provenance and transform rules with the existing City importer. Do not copy City code into ConstructorBots or invent a transform for its local sample.
3. **Manifest through existing graphics contracts:** derive renderer geometry from the Physics revision, preserve source entity/revision identity, and feed the existing Renderer/Visualize pipeline. Visuals and collision must refer to the same world revision but remain separate authorities.
4. **Keep FSM_UserIO semantic vocabulary shared:** movement, look, inspect and interact are domain semantics. WebApp/AnyApp/MyVR each acquire native device observations and deliver those semantics; no platform-specific gameplay.
5. **Build the Construction Foundry around one real vertical slice:** traversable terrain → inspectable station/equipment → a real ConstructorBots Simulation dispatch/delivery/work result → visible state change. The cinematic can preview broader worksites, but each shot must distinguish source-backed facts, authored fiction and roadmap concepts.
6. **Prove each host and the exact Pages artifact independently.** Preserve the current Yard/Garage fallbacks until the new route passes. Keep StoryBuilder as narrative authority; do not invent a competing beat manifest.

## Evidence and governance

- This audit records source inspection, not integration or runtime acceptance.
- ConstructorBots current browser smoke run must pass before claiming a validated Pages artifact. The current candidate's Simulation and CiAi contract passed; the live Chromium Pages acceptance failed at the touch-look telemetry read because the page/context/browser closed. The cause remains unresolved.
- Work on `development`; preserve the canonical `development` + `master` pair. No branch deletion, merge, master promotion, NuGet publication, or public Pages deployment is authorized by this audit.


## Branch-policy observation from the same repository survey

The canonical policy is exactly `development` + `master`. The branch listings inspected during this audit showed:

- ConstructorBots, Physics, Singularity City, Renderer, FSM_UserIO, WebApp, SingularityBunnies, MyCity and GameSystems: the two canonical branches only.
- Visualize: two additional branches — `architecture/visualize-microbundle-delivery`, `experience/visualize-cinematic-arrival`.
- AnyApp: one additional branch — `work/anyapp-live-branch-audit`.
- MyVR: fourteen additional `docs/*` / `feature/*` branches, including Quest 2 host spikes and lifecycle work.
- TheForge: six additional legacy/exploration/feature branches, including Unity-era work.

These are identification findings only. No branch was deleted, adopted, merged, or rewritten. Review useful work against the canonical development head before deciding whether to preserve it or discard it; do not mistake the legacy Unity repository for the production ConstructorBots rendering path.


## Manifest-loaded Workshop convergence — composition is shared, host roles are distinct

**Source heads inspected (2026-12-19):**
- Experiences `e40b839a3219bb7ee8aca3aaf77eec8b874edf90`
- MicroBundleRepository `7fadef355044abdf3c84ed4462da6dfaf6e8e8b1`
- FSM_COS `15051dd8ef78939be141e8c7fd9d07fc3af3d8b0`
- FSM_Execution `fa08b84a4e42460a8437b3a04ff0af0f7453196c`
- AnyApp `69f0de94087a65828e3b29ecd565d58863bf0537`
- WebApp `c38b1a220befab33cda5d5e8f8eb7b700b1c75a7`
- MyVR `0f4adb7d13e77daff3c7e9270f5f56fa07a14d01`
- ServerApp `4295085d3a4684c784cfbd2758f91406ff8afd3f`
- ConsoleApp `a283df9c141a90d813d1580935434951ee057fb5`

### The existing canonical chain

The repositories already contain a substantial shared architecture. Do not replace it with a ConstructorBots-local manifest loader:

1. **Experiences owns authored identity and manifest/session semantics.** Experiences #11 defines the host-neutral Workshop session manifest separately from the per-Experience composition manifest and the FSM_COS runtime manifest. Experiences #55 owns portable Experience → Repository cache → FSM_COS binding; #74 tracks the missing immutable Experience-level identity/content-hash contract. The schema and identity work are still being reconciled; do not manufacture Experience IDs, immutable artifact roots, or hashes for ConstructorBots.
2. **MicroBundleRepository owns delivery and integrity.** Its portable artifact identity is canonical ontology + exact version + SHA-256. Repository-local storage addresses stay private. Its Experience artifact client/repository endpoints are a delivery boundary, not a composition or execution engine.
3. **FSM_COS owns portable closure and composition.** The source-integrated `RestPortableMicroBundleCatalog` retrieves/verifies/materializes a digest-pinned transitive closure, creates explicit platform-slot ↔ Domain-ID bindings, and publishes the catalog generation only after the closure passes validation. `PortableRuntimeManifest` is a runtime projection, not the canonical authored Experience or session schema. These additions are guarded by `WORKSHOP_USE_REPOSITORY_SOURCES`; the released NuGet package does not contain the full development-only path.
4. **FSM_Execution owns execution lifecycle—but the RuntimeAssembly handoff is not complete.** Its current workflow runtime accepts WorkflowDefinition/registered handlers; it does not yet execute FSM_COS RuntimeAssembly as a first-class composed runtime. FSM_Execution #23 is the typed handoff contract. Do not equate a composed RuntimeAssembly with a started, ticking, cancellable Experience.
5. **Hosts manifest, adapt, and present; they do not fork composition or execution.**

### Host role distinctions and current source state

| Host | Correct role | Current source evidence / remaining boundary |
|---|---|---|
| AnyApp | Native desktop client host; discovery, trust, consent, selection, launch and native presentation | Already has Experience manifest codecs, repository-backed publication/readback, a portable repository client, portable composition adapter, startup/offline recovery, and tests. Its legacy numeric `ExperienceManifest` and its source-only `PortableExperienceManifest` are host implementation contracts; reconcile them with the canonical Experiences session/Experience schemas rather than declaring either a second authoring authority. AnyApp #65/#70/#72 track the remaining portable identity, launch/trust and proven-catalogue work. |
| WebApp | Browser/server host and browser presentation | Has `WebAppCosRuntime` and a `WebAppExperienceRuntime`, but its current local runtime owns page/actor FSMs, a heartbeat and lifecycle behavior. WebApp #14 tracks moving generic composed-runtime execution to FSM_Execution while preserving domain-specific web simulation and host behavior. |
| MyVR | Standalone immersive device/session host | Has Experience identity and device-session lifecycle plus Quest 2/OpenXR foundations. It must own headset presentation, frame-critical rendering and device input; it must not require AnyApp. Manifest → FSM_COS → FSM_Execution and actual rendered Moniker startup remain open under MyVR #27 and the Experience 0 work. |
| ServerApp | Optional remote service/compute and server-role host | Its `ServerRoleManifest` is a distinct server provisioning contract, not the canonical client Experience manifest. Its Pages `serverapp.pages-experience.v1` is static site/build metadata and explicitly says there is no live ServerApp connection. ServerApp remains an optional authenticated server process; do not classify it as another peer client manifestation or imply Pages runs it. ServerApp #29 tracks the static/runtime boundary. |
| ConsoleApp | Optional local operations companion / terminal operator host | Current ConsoleApp is a small .NET 10 terminal host with in-process executor registration; it is not yet a manifest-driven Experience executor or a mandatory AnyApp bootstrap. ConsoleApp #3 explores the optional local operations host and must not duplicate FSM_Execution. |

**Important schema distinction:** Experiences #11's session manifest, an authored Experience manifest, AnyApp's source-only portable publication document, FSM_COS's `PortableRuntimeManifest`, and FSM_COS's internal numeric `RuntimeManifest` are not interchangeable. Likewise, ServerApp's role manifest and Pages experience manifest have different purposes. The adapter chain must preserve these distinctions and map each contract explicitly; no host should silently reinterpret another host's JSON.

### ConstructorBots implications

- ConstructorBots is an Experience/domain consumer, not a new host runtime. It owns construction simulation and Experience-specific interactions.
- Its canonical Experience/session identity must eventually be authored through Experiences and published with exact portable roots only after the corresponding MicroBundles and immutable artifact hashes exist.
- The first host preview can continue to be a static Pages experience, but it is not proof that AnyApp/WebApp/MyVR has loaded the same Experience artifact.
- The future native/browser/VR execution path is: canonical session selection → selected Experience manifest + configuration → Repository verified artifacts → FSM_COS atomic composition → typed FSM_Execution handoff → host-specific presentation/input. ServerApp/ConsoleApp participate only when the Experience declares an optional capability requiring those host roles.
- Keep NuGet frozen. Development source integration is the current path for opt-in portable APIs; do not publish development-only FSM_COS/Domain contracts over existing package versions.

### Active coordination points — reuse these, do not open duplicate issues

- Experiences #11 (session manifest), #55 (portable binding), #74 (immutable Experience identity).
- MicroBundleRepository #24 (verified portable artifact resolution).
- FSM_COS #51 (portable identity to platform-local slot, closure and materialization).
- FSM_Execution #23 (typed RuntimeAssembly execution handoff).
- AnyApp #65, #70 and #72 (portable composition, manifest-first host, proven Experience catalogue).
- WebApp #14 (shared manifest/composition/execution path).
- MyVR #27 (shared runtime and standalone immersive manifestation).
- ServerApp #29 (Pages versus optional server runtime).
- ConsoleApp #3 (optional local operations host).

This inventory reflects the inspected development sources and current issue boundaries; it does not claim those cross-repository integrations have all passed end-to-end acceptance.


### Canonical ConstructorBots Experience definition — already owned upstream

Experiences #82 and its draft PR #83 already own the authored, manifestation-neutral ConstructorBots definition alongside SingularityBunnies. This is the correct destination; do not create a duplicate definition or manifest in ConstructorBots.

The current PR explicitly treats the definitions as **preforge**, not runnable manifests. The schema requires an allocated canonical Experience ID and at least one immutable artifact root with exact SHA-256. Those values have not been fabricated. Candidate capability IDs are not treated as registered providers, and host/Physics/Renderer maturity is described as intent or a gap until independently proven.

ConstructorBots' contribution is its source-backed domain truth and maturity evidence. StoryBuilder #47 remains narrative authority; Experiences #82/#83 owns the canonical Experience definition; the shared session/publication/portable artifact contracts remain in Experiences #11/#55/#74. Consume and validate those artifacts when they become available; do not mint a second ConstructorBots identity or hash a Git source revision as a substitute for a published artifact.
