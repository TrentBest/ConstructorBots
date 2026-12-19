# First-person navigation contract

**Status:** the host-neutral navigation/session foundation and a Browser keyboard/touch/pointer input probe are implemented on `development`; rendered scene presentation, collision/grounding, and the playable scene handoff remain incomplete.

## Source ownership

- `src/ConstructorBots.Experience/FirstPersonPlayerSession.cs` owns the host-neutral player pose, semantic-input validation, movement/look application, inspection request, and player-session lifecycle.
- `FSM_UserIO` owns the source-neutral interaction envelope types. Platform adapters translate keyboard, pointer, touch, controller, accessibility, and future VR inputs into these envelopes. A source label is descriptive metadata, not authenticated identity or permission.
- `FSM_API` owns the player session's registered state-machine definition, handle, and lifecycle transitions. ConstructorBots owns the caller-provided context and player data.
- ConstructorBots.Browser owns its DOM/device adapter and translates keyboard, pointer-lock mouse, touch directional controls, and touch-drag look into FSM_UserIO envelopes. The `/navigation-probe` route owns the browser callback bridge and per-frame session update.
- The host owns station-range policy, update cadence, and serialization/thread affinity.
- Simulation remains authoritative for construction, logistics, vehicles, and work completion. This navigation session does not fabricate Simulation outcomes.
- Renderer/Visualize own presentation integration; Physics owns physical collision/contact/grounding outcomes. Neither is implemented by this navigation foundation.

## Semantic input contract

All payloads use `SemanticInteraction`, with a non-empty `InteractionContext.CorrelationId`. The consumer rejects `Guid.Empty` correlation IDs before applying any intent. Observations and expressions preserve source evidence; they do not grant authority.

| Intent | Payload media type | Schema | Data |
|---|---|---|---|
| `constructorbots.navigation.move` | `application/json` | `constructorbots.navigation.axes.v1` | `Forward`, `Strafe` doubles, each in [-1, 1] |
| `constructorbots.navigation.look` | `application/json` | `constructorbots.navigation.look-delta.v1` | `YawDegrees` in [-360, 360], `PitchDegrees` in [-180, 180] |
| `constructorbots.navigation.inspect` | `text/plain` | `constructorbots.station-reference.v1` | Station identifier, 1–128 UTF-8 bytes |

Movement axes are held state: send the current axis values on key/touch/controller changes and send zero axes on key-up, touch cancellation, pointer/focus loss, or source loss. Keyboard and touch must converge on the same semantic movement intent. Look is a separate delta intent and must not move the player. Inspection is also separate; the host must supply its own proximity/range decision. A successful inspection response only records the accepted station reference—it does not execute a construction operation.

The consumer rejects unknown intents/schemas, invalid media types, payloads larger than the declared bounds, malformed UTF-8 station references, missing correlation IDs, non-finite values, and out-of-range axes/deltas. Station identifiers are decoded with strict UTF-8 validation rather than replacement-character decoding. Diagonal movement is normalized so it is not faster than axial movement. Yaw wraps through 360 degrees; pitch is clamped to [-80, 80] degrees.

## Host frame and FSM lifecycle

The shared FSM_API processing group is `ConstructorBots.Player`; its definition is `ConstructorBots.PlayerSession`. Each player has a separate caller-owned context and retained `FSMHandle`. The FSM lifecycle states are:

- `Active`: accepts movement, look, and host-gated inspection.
- `Paused`: rejects input and clears held movement.
- `Completed`: terminal; rejects further input.

The host owns cadence. The Browser adapter serializes its asynchronous `.NET OnFrame` interop callback: if a host frame is still in flight, the next browser animation interval is skipped rather than queued. This bounds callback backlog and prevents stale frame work from accumulating under a slow host. Input observations remain event-driven and separate from frame advancement. On each accepted host frame it must:

1. Call `FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup)` exactly once for the whole host process/group.
2. Call `AdvanceFrame(elapsedSeconds)` for each live player session.
3. Render the returned player/observer snapshot through the selected host's actual presentation pipeline.

Do not call the FSM group update once per session; it updates all handles in the group. FSM_API runtime operations and synchronous handle destruction must remain serialized on the host thread. `FirstPersonPlayerSession.Dispose()` explicitly unregisters its handle; it does not transfer or dispose the caller-owned context through FSM_API.

FSM_UserIO's `InteractionContext` constructor rejects empty correlation IDs before an envelope can reach this session; the session retains a defensive check for default or otherwise invalid envelopes. Regression coverage verifies malformed UTF-8 station references are rejected before state changes. The current default movement speed is 5 world units/second. Frame deltas are accepted only when finite and between 0 and 0.25 seconds. The current pose is planar X/Z with yaw/pitch. A narrow Physics-backed movement/support adapter now exists, but the host has not yet supplied world geometry or connected the adapter to player-session movement; camera, vertical motion, and dynamic grounding remain absent.

## Dependency mode

ConstructorBots pins FSM_API development source at `4f9dc2a1c25c42aad45ff02c3811a748df44ff08`, FSM_UserIO development source at `1e2f866e642fc5048eee1cc943afc1bed2e57a1f`, and Physics development source at `a34299810088848492a43e4fae61b2ab6c2b0a2a` as submodules under `dependencies/`. Experience uses ProjectReferences to those source projects, not stale NuGet snapshots. No NuGet package was published or modified. The current FSM_API 2.0 development API and expanded FSM_UserIO development contracts must not be described as present in the published FSM_API 1.x or FSM_UserIO Alpha 1 packages.

This integration follows [FSM_APILLM.md](https://github.com/TrentBest/FSM_API/blob/development/FSM_APILLM.md), [FSM_API_LLM_USAGE.md](https://github.com/TrentBest/FSM_API/blob/development/FSM_API_LLM_USAGE.md), and the FSM_UserIO [FirstPersonInteractionHostSample](https://github.com/TrentBest/FSM_UserIO/tree/development/samples/FirstPersonInteractionHostSample).

## Current limitations and next integration steps

This contract is a navigation/session foundation, not a rendered first-person game. A separate FSM_API-backed [ConstructionBotWorkAgent](CONSTRUCTION_BOT_WORK_AGENT.md) advances real ConstructionSystem projects and exposes assigned bot vehicle IDs, but this player session does not yet invoke it through a station interaction. Visualize development now provides a C# `VisualizerFrameSubmissionExporter`, an immutable `visualize.browser-submission.v1` browser decoder, and a Visualize-owned WebGPU backend for one indexed, non-instanced draw; its reported Chromium/SwiftShader pixel proof is recorded at Visualize source `6115fb538fe4a681d00831edcd5b063d8725b70d`. That provider proof is not yet consumed by ConstructorBots. It currently lacks depth attachment, multi-command composition, instancing, retained-image pixel resolution, and a reusable resize/device-loss recovery contract; the sample host owns device/canvas acquisition and configuration. The Browser adapter is limited to keyboard/arrow movement, touch directional controls and touch-drag look, pointer-lock mouse look, focus/visibility release, and planar pose telemetry. A separate [FirstPersonPhysicsAdapter](FIRST_PERSON_PHYSICS_ADAPTER.md) now composes Physics swept-AABB single-plane slide and top-face support observations, with explicit unsupported outcomes; it is not yet called by the player session or Browser loop, and no world obstacle snapshot/revision is supplied. The route still has no camera/projection or world scene, controller or VR pose adapter, dynamic grounding, water/vehicle physics, or station operation wired to the Simulation. It is not yet an AnyApp, WebApp, or MyVR playable release.

Next: supply a revisioned world-obstacle snapshot and wire the Physics adapter into host movement/commit policy; replace telemetry-only output with a small first-person Yard scene through the Workshop presentation contracts; connect one station interaction to a real deterministic Simulation work loop; then port the same host-neutral session contract to AnyApp and MyVR with independent acceptance evidence.

## Visual reference boundary

SingularityBunnies is useful for the visitor experience—first-person entry, pointer-look, legible approach prompts, and visible agents—but its current Pages source uses Three.js 0.160.0 with WebGLRenderer. That renderer is not part of the ConstructorBots production path and must not be copied here. Borrow the experience lessons, not the rendering dependency. ConstructorBots must use the Workshop Renderer/Visualize path.
