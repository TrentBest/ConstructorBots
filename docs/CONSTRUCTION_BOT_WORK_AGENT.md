# Construction bot work agent

**Status:** an FSM_API-backed project work agent is implemented in ConstructorBots.Experience. It advances existing Simulation construction projects; it is not yet connected to a rendered bot scene or the first-person player session.

## Domain boundary

The agent wraps the existing Simulation construction domain. It does not invent a parallel bot entity system.

- The project manifest must explicitly require at least one `ConstructionUnitKind.ConstructionBot`.
- `ConstructionSystem` remains authoritative for project approval, commissioned equipment selection, crew reservation, material availability and commitment, work progress, and completion.
- The agent calls only `ConstructionSystem.Advance(projectId, workUnitsPerTick)`; it does not write project progress directly.
- The Simulation selects and reserves the actual crew. The agent snapshot reports the exact `AssignedUnitIds` and filters the actual `ConstructionBotVehicleIds` from `ConstructionSystem.Units`.
- Manufacturing and route-based commissioning remain explicit Simulation operations. The agent does not bypass a commissioning receipt or move a unit by assertion.

## FSM_API contract

The shared processing group is `ConstructorBots.ConstructionCrews`; the definition is `ConstructorBots.ConstructionBotWork`. Each project agent owns a caller-provided context and retained `FSMHandle`.

FSM lifecycle states:

- `WaitingForWork`: project may await approval, commissioned equipment, or materials. The current Simulation project state distinguishes those reasons.
- `Working`: the Simulation reports `InProgress`; each agent tick advances the configured bounded work grant.
- `Completed`: terminal; reached only when the Simulation reports `WorkComplete`.
- `Failed`: terminal; reached when an expected domain rejection is captured as a failure message.

The host owns cadence. It calls `FsmApi.Interaction.Update(ConstructionBotWorkAgent.ProcessingGroup)` once per simulation tick, not once per bot or once per rendered frame. FSM_API is configured with `processRate = -1`, meaning each explicit group update processes the group. A host can therefore run visual rendering at its own frame rate and call the construction-crew group only at the chosen deterministic simulation cadence. FSM_API runtime interaction and handle destruction remain serialized on the host thread.

One agent is a project/crew coordinator, not a pathfinding brain for each unit. The first implementation intentionally demonstrates a small, truthful work loop. Multiple visible bots can be represented by the actual vehicle IDs assigned by Simulation; do not infer work or animate a bot as complete before project state changes.

## Current limitations

- The agent does not manufacture, commission, route, or animate units. Those remain explicit domain/host operations.
- The agent does not allocate work across multiple projects or solve traffic/queue contention. Simulation owns crew reservation; a broader dispatcher is future work.
- It does not create a 3D representation, camera, collision, or Renderer/Visualize resources.
- It is not yet invoked from the first-person player session or a browser scene.
- Water/air vehicle manufacturing and route domains exist elsewhere in Simulation, but this agent currently targets construction projects whose manifest requires a ConstructionBot. It does not imply naval combat, shipyard assembly, or air-versus-sea gameplay.

## Verification

`tests/ConstructorBots.Simulation.Tests/ConstructionBotWorkAgentAssertions.cs` covers approval gating, waiting for commissioned equipment, waiting for materials, source-backed bot manufacture and commissioning, work advancement, exact assigned bot vehicle identity, terminal completion, and rejection of projects without a ConstructionBot manifest. The assertion runs in the ordinary Simulation test harness.

