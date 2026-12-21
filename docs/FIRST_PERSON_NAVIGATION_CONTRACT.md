# First-person navigation and semantic worksite contract

**Status (2026-12-20):** the host-neutral player session, Browser input adapter, Renderer → Visualize WebGPU Worksite, revisioned static Physics collision/support, and Simulation-backed station operations are implemented and browser-verified on `development`. ConstructorBot dispatch uses the FSM_UserIO semantic envelope and an Experience-declared `Act` capability. This remains a source-composed Browser/Pages proof, not the final manifest-loaded five-host runtime.

## Source ownership

- `src/ConstructorBots.Experience/FirstPersonPlayerSession.cs` owns host-neutral player pose, movement/look validation, semantic inspection, and player-session lifecycle.
- The pinned FSM_UserIO development source owns source-neutral interaction values. Browser adapters translate physical input into those values; source labels and correlation metadata are not authenticated identity or permission.
- `FabricationYardSession` owns ConstructorBots domain meaning and validates the machine-dispatch intent, payload, target identities, duplicate state, and host authorization before creating a work agent.
- `ConstructionBotWorkAgent` uses the existing FSM_API handle/processing-group lifecycle and advances the authoritative Simulation `ConstructionSystem` project. It does not invent construction outcomes.
- ConstructorBots.Browser owns browser event acquisition, pointer/touch/keyboard lifecycle, host frame cadence, station proximity policy, and the callback bridge.
- Renderer → Visualize owns the Worksite WebGPU presentation path. Physics owns swept-AABB collision and geometric support queries. Simulation owns inventory, equipment, materials, construction work, and facility outcomes.
- Experiences, MicroBundleDomain, MicroBundleRepository, FSM_COS, FSM_Execution, and the host repositories own the shared manifest, artifact, composition, execution, and manifestation boundaries. ConstructorBots consumes those contracts rather than creating local equivalents.

## Semantic interaction contract

All interactions use the existing `SemanticInteraction` envelope with a non-empty `InteractionContext.CorrelationId`. Observations and expressions preserve descriptive source evidence; they do not grant authority.

| Intent | Payload media type | Schema | Data |
|---|---|---|---|
| `constructorbots.navigation.move` | `application/json` | `constructorbots.navigation.axes.v1` | `Forward`, `Strafe` doubles, each in [-1, 1] |
| `constructorbots.navigation.look` | `application/json` | `constructorbots.navigation.look-delta.v1` | `YawDegrees` in [-360, 360], `PitchDegrees` in [-180, 180] |
| `constructorbots.navigation.inspect` | `text/plain` | `constructorbots.station-reference.v1` | Station identifier, 1–128 UTF-8 bytes |
| `workshop.construction.machine-dispatch` | `application/json` | `workshop.construction.machine-dispatch.v1` | `WorkcellId`, `VehicleId`, and `ProjectId` |

The Experience declares `InteractionCapability("construction.machine-dispatch", InteractionMode.Act)`. The capability descriptor says that this form of action is available; it is not a permission grant. The Browser control is offered only when the capability is declared, the construction-site station is inspected, the player is within its interaction radius, and the bot is staged. The session independently validates the intent, JSON schema/media type and bounded payload, exact workcell/vehicle/project identity, and duplicate/terminal state. A host-denied request leaves the bot staged and consumes no workcell stock.

The current browser handler creates the semantic envelope in a Blazor event callback and calls the application-owned `FabricationYardSession.ApplyInteraction`. This is a real consumer integration of FSM_UserIO's envelope and capability-description contracts, **not** a universal capability resolver, manifest-selected provider, or FSM_UserIO command dispatcher. The declaration is not yet serialized into a canonical Experience manifest. Correlation is not authentication, deduplication, or replay protection.

Movement axes are held state: source release, key-up, touch cancellation, focus loss, visibility loss, and adapter disposal must clear held input. Movement, look, and inspection remain distinct. The host owns player/camera state and the proximity decision.

## Host frame and FSM lifecycle

The shared player processing group is `ConstructorBots.Player`; the host updates it once per frame, not once per session. The Browser host serializes asynchronous .NET frame callbacks and skips an interval while the previous callback is still in flight, preventing an unbounded interop queue.

Each accepted Worksite frame:
1. Updates the player FSM_API processing group once.
2. Creates the revisioned Physics world snapshot with a monotonically increasing host logical tick.
3. Advances the player session using that world snapshot and commits only accepted Physics movement/support results.
4. Exports the source-derived scene submission through Renderer → Visualize.

Before machine dispatch, the player uses the existing Simulation construction-delivery order to move one RawOre from the finite deposit source through the existing hauler into the approved bot project's dedicated workcell. The workcell starts empty; the host keeps dispatch unavailable until the order completes and stock is present. Both delivery-order controls require the inspected in-range workcell.

After an authorized machine-dispatch, the host advances the `ConstructionBotWorkAgent` processing group at one logical work tick per second. The agent advances the existing Simulation project and consumes the delivered material manifest. The host calls `RealizeConstructionBotOutput` only after the project reports `WorkComplete`; the resulting Refinery is not fabricated at dispatch time.

FSM_API runtime operations and handle destruction remain serialized on the host thread. Each agent owns a distinct caller context/handle while sharing the named definition and processing group.

## Physics and presentation boundary

The authored metre-scale `WorksiteSceneLayout` supplies the same static objects to Renderer composition, station anchors, and a revisioned Physics AABB world. World revision 4 expands the compact yard into a continuous construction campus with a north industrial frame/tower crane, east haul-road and earthworks front, west tunnel portal and enterable interior corridor, southern service road, and distant assembly-hall landmark. The same authored object identities feed Renderer presentation and static AABB obstacle generation. The ground plane and support bounds are authored fixtures, not surveyed terrain. The player actor bounds are 0.6 m × 1.8 m × 0.6 m. Chromium verifies swept-AABB wall contact, navigation around static obstacles, and geometric top-face support evidence.

This is not persistent dynamic grounded state. Gravity, jumping, dynamic vehicle/bot collision, mesh/terrain collision, depenetration, general multi-plane/corner response, and a production character controller remain unimplemented. The expanded campus is a first spatial-scale pass: several large project elements are still authored box primitives, the tunnel is a static authored corridor with blocking side/end walls and a render-only roof, not a lined/as-built underground asset or geotechnically validated excavation, and no claim of streaming or distant-agent simulation is made. The bot actor itself is not a dynamic Physics body.

Renderer → Visualize submits the authored Worksite and state-driven ConstructorBot/output representations through the browser WebGPU path. The bot currently uses state-driven block-part poses, not a full skeletal/articulated rig. The workcell starts empty and receives its RawOre through the existing Simulation resource-delivery order; this does not yet establish a generalized bot supply/logistics planner.

## Dependency mode and package truth

ConstructorBots pins FSM_API development source at `4f9dc2a1c25c42aad45ff02c3811a748df44ff08`, FSM_UserIO development source at `1e2f866e642fc5048eee1cc943afc1bed2e57a1f`, and Physics development source at `a34299810088848492a43e4fae61b2ab6c2b0a2a` as submodules under `dependencies/`. Experience uses ProjectReferences to those source projects, not stale NuGet snapshots. The expanded FSM_UserIO contracts used here are development-source contracts; they are not implied to exist in the published Alpha 1 package. No NuGet package was published or modified.

## Current limitations and next integration steps

- The Worksite is still pinned source composition, not a manifest-loaded MicroBundle runtime.
- Experiences #74 still owns the missing immutable published Experience identity. MicroBundleDomain #28 / #17, Repository #24, FSM_COS #51 / #57, and FSM_Execution #23 own the portable identity, verified artifact, composition, and RuntimeAssembly execution contracts. Do not invent an Experience ID, artifact root/hash, local loader, or second runner while those contracts remain open.
- The independently verified host is the Browser Pages/WebAssembly experience. AnyApp, MyVR, ServerApp, and ConsoleApp compatibility and execution are not claimed from this Browser result.
- The bot currently uses state-driven block-part poses rather than a full articulated rig and has no dynamic Physics body. Additional bot roles and behaviors remain future work.
- StoryBuilder owns the canonical Foundry introduction and visitor narrative sequence; the Worksite provides the real technical gameplay beat, not the completed cinematic journey.

At exact source `00d9db8c53a42e7b880ca7e34931d3bbeee7b06e`, Pages [run #1252](https://github.com/TrentBest/ConstructorBots/actions/runs/50606077493) passed the .NET 10 build, deterministic Simulation projection, WebAssembly publish, Simulation assertions on Ubuntu/Windows/macOS, exact-source CiAi gate, live Chromium delivery/dispatch/work/output journey, canonical branch gate, artifact upload, and deployment.

Next: deepen the bot's articulated presentation and add further bot roles while preserving Simulation authority. In parallel, consume the shared Experience identity/manifest → verified MicroBundle closure → FSM_COS → FSM_Execution path only when the upstream contracts provide a valid published identity and typed execution handoff. In parallel, consume the shared Experience identity/manifest → verified MicroBundle closure → FSM_COS → FSM_Execution path only when the upstream contracts provide a valid published identity and typed execution handoff. Verify each host independently.

## Visual reference boundary

SingularityBunnies is useful for visitor experience lessons—first-person entry, pointer-look, legible approach prompts, and visible agents—but its Three.js/WebGL implementation is not part of the ConstructorBots production path. Borrow the experience lessons, not the rendering dependency. ConstructorBots uses Workshop Renderer/Visualize.
