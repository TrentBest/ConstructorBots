# Player-built mine duty vertical slice

**Status: implemented and exact-source browser-verified on development.** This document records the source-backed architecture-to-production mine-duty contract for issue [#30](https://github.com/TrentBest/ConstructorBots/issues/30). The validated Pages artifact is not a public deployment.

## Current verified boundaries

- The legacy `PlayerGarageSession` remains an isolated `garage → quarry → mine` proving fixture for regression coverage. The browser production garage now uses `PlayerMineDutySession` over the scoped Yard world.
- `FabricationYardSession` owns the authoritative live topology `yard → deposit → construction-site`, and the mine `yard-mine` is registered at `construction-site`. The shared-world Garage now builds at `yard`, proves over `yard-deposit` and `deposit-site`, and recalls over the reverse live route.
- Browser DI registers `FabricationYardSession`, the legacy garage fixture, and `PlayerMineDutySession` as scoped services. The production garage receives the Yard instance and uses its authoritative `Simulation`.
- The Yard already has a second project-backed mine lane, `yard-mine-lane-2`. It is assigned to the scenario fixture `yard-service-hauler-2` through `AssignScenarioVehicle`; that is not a player-vehicle production path.
- Production `MineRoadSystem.AssignVehicle` is distinct from the internal scenario-fixture assignment method. Keep that boundary intact.
- The browser garage now assembles a `VehicleArchitectureResultant` from typed wheel, engine, controller, Drill, and CargoManipulator modules. Runtime `VehicleTool` flags are derived from the resultant's declared transactors; the legacy `VehicleAssemblyResultant` remains a separate regression fixture.
- The player mine-duty architecture fixture is designed at dry mass 58, payload capacity 4, and maximum gross mass 60. The live paved road remains 60 gross / 40 payload and cargo mass is 2 per unit, so gross mass limits the production load to one unit per cycle. No road limit is raised.

## Implemented integration

1. **One scoped world.** Browser DI injects the scoped Yard into `PlayerMineDutySession`; the Garage uses the Yard's existing `Simulation` and track segments. The legacy parameterless `PlayerGarageSession` remains only as an isolated proving-ground regression fixture. No singleton, copied vehicle, or second browser topology is introduced. The dependency remains one-way (Garage depends on Yard/world authority; Yard does not depend on Garage).
2. **One real proving route.** `PlayerMineDutySession` registers the player vehicle at `yard` and uses the Yard's existing `yard-deposit` / `deposit-site` route to reach `construction-site`. The architecture traversal moves the same registered vehicle that is later commissioned and assigned, with exact-build, world-bound receipt consumption.
3. **Use the architecture contract for work capability.** The browser assembles `VehicleArchitectureResultant` from typed WheelSet, Engine, Controller, Drill, and CargoManipulator modules. Drill and CargoManipulator are part of the architecture fingerprint; runtime `VehicleTool` flags are derived from the resultant transactors through an explicit, tested mapping. The legacy `VehicleAssemblyResultant` remains a separate fixture.
4. **Respect the road envelope.** The current heavy-wheel/hauler-motor build has dry mass 58, payload capacity 4, and maximum gross mass 60. Its road profile uses cargo mass 2 per unit, so the existing paved road's 60 gross / 40 payload specification admits one ore unit per cycle. No `RoadVehicleProfile.EmptyWeight` is falsified and no road limit is raised.
5. **Use production admission.** Yard preflights the exact architecture commission, live mine endpoint, tool/transactor agreement, mobility, dry mass, cargo envelope, and idle scenario fixture before releasing the fixture. It then calls the production architecture-aware `RegisterVehicleProfile` and public `AssignVehicle`. Existing scenario vehicles and the dual-lane regression path remain intact.
6. **Prove the complete duty cycle.** The player-facing session executes production delivery through `MineRoadSystem.DeliverCycle`, exposes the returned delivery quantity and live mine/warehouse stock, supports repeat cycles, and safely releases and recalls the same player vehicle.

## Regression evidence and remaining hardening

- Garage and Yard refer to the same Simulation instance; no cross-world vehicle transfer is possible or needed.
- The selected player build's resultant, fingerprint, transactors, runtime tools, mobility, dry mass, and road profile agree.
- A pre-commissioning production profile/assignment attempt fails closed and leaves lane assignment, mine stock, cargo, and event/receipt ledgers unchanged.
- A mismatched or stale architecture receipt cannot authorize the vehicle; only the exact vehicle/build receipt consumed in the shared world can.
- A build that exceeds the active road gross/payload envelope or lacks required Drill/CargoManipulator transactors is rejected before assignment and extraction.
- After valid commissioning and production assignment, the player vehicle completes a full extract/return/delivery cycle with deterministic quantities and receipt identity.
- Existing Yard scenario haulers, both mine lanes, and their current deterministic delivery assertions remain green.
- Browser acceptance verifies the same player vehicle and authoritative simulation state across garage, proving, mine assignment, and delivery.

## Presentation and ownership boundary

ConstructorBots owns assembly, commissioning, vehicle admission, road/load rules, extraction, delivery, and deterministic evidence. Physics owns physical feasibility evidence where required. StoryBuilder owns the visitor narrative and destination placement, not simulation mechanics or CI. The verified visitor sequence is **prepare Yard → select modules → inspect resultant → prove → consume receipt → assign player hauler → extract/deliver → recall**. StoryBuilder can frame this complete bounded loop while preserving the Yard-paving prerequisite and the non-Physics-certified simulation boundary.

## Evidence policy

Record exact source SHA, Simulation workflow run and matrix result, Pages/browser workflow run and artifact digest, and any deployment status separately. A passing Pages artifact is not a public deployment. Development-branch deployment gates remain skipped unless explicitly authorized. No release, merge, master promotion, branch deletion, or public deployment is implied by this design note.


## Existing primitives confirmed by the deeper follow-up audit

The previous section describes required integration work; the following domain primitives already exist and should be reused rather than reimplemented:

- `Simulation.RegisterPlayerBuiltVehicle(Vehicle)` registers a player-owned vehicle in the production lifecycle and marks commissioning as required.
- `VehicleArchitectureCommissioningTraversal` already validates a complete ground/air/water route topology before lifecycle enrollment, advances one live Simulation segment per checkpoint, checks live cargo against the architecture envelope, and issues a simulation-bound receipt.
- `Simulation.CommissionExistingArchitectureVehicle` consumes the traversal-issued receipt for the exact vehicle and architecture fingerprint. `IsArchitectureBuildCommissioned` exposes the exact-build check.
- `MineRoadSystem.RegisterVehicleProfile(vehicleId, profile, commissionedBuild)` already checks that profile empty weight equals architecture dry mass, verifies the road environment and compatible mobility interface, and retains the architecture resultant for exact commissioning checks.
- Production `AssignVehicle` and `BeginDeliveryCycle` already enforce commissioning, registered architecture identity, staging at the mine endpoint, and Drill plus CargoManipulator transactors.
- Existing `VehicleArchitectureAssertions` exercise architecture assembly, failed/recovered proving, exact receipt identity, and rejection of a generic commissioned flag as a substitute for exact architecture commissioning. `PlayerGarageSessionAssertions` still exercise the older legacy garage route only.

The experience composition is now implemented by `PlayerMineDutySession` and the Yard-owned handoff methods. The browser uses one scoped Yard Simulation, assembles a real `VehicleChassisArchitecture`, maps declared transactors into runtime tools, proves and commissions the same player vehicle, registers its architecture-bound road profile, releases the idle scenario fixture safely, assigns the player vehicle through production admission, and executes repeatable delivery cycles. Simulation and Chromium assertions cover the same vehicle identity from assembly through return.

The existing `RegisterPlayerBuiltVehicle` and architecture traversal must not be treated as two independent registration steps that create two vehicles. Register once, then let the architecture traversal bind the build fingerprint to that existing player vehicle. The mine-road profile overload's `RegisterBuiltVehicle` call is lifecycle marking, not vehicle creation; preserve that idempotent commissioning enrollment behavior.


## Player architecture-to-mine-duty implementation

`PlayerMineDutySession` now composes the existing domain contracts in one browser-facing path:

1. Assemble the selected wheel and powertrain with mandatory controller, Drill, and CargoManipulator mounts through `VehicleArchitecture.Assemble`.
2. Derive `VehicleTool.MiningDrill` and `VehicleTool.CargoHandling` from the exact resultant transactors; reject underpowered builds before registering a vehicle.
3. Register one player vehicle in the Yard Simulation and traverse the existing two-segment Yard proving route with `VehicleArchitectureCommissioningTraversal`.
4. Consume the exact world/vehicle/build-bound architecture receipt through `CommissionExistingArchitectureVehicle`.
5. Build the road profile from the actual architecture dry mass and selected wheel interface. Yard preflights the lane, fixture position, empty cargo, exact architecture commissioning, tools, mobility, mass, and one-unit live road load before releasing its idle scenario service hauler.
6. Use production `MineRoadSystem.RegisterVehicleProfile` and `AssignVehicle`, then execute repeatable production delivery cycles and safely release/recall the player vehicle.

The Yard's scenario fixture is never relabeled as the player vehicle. Handoff is permitted only when the first paved lane is operational, its scenario hauler is assigned but idle, and that fixture is at the mine endpoint with empty cargo. The player vehicle must already be commissioned at that same endpoint. Existing scenario and dual-lane paths remain separate.

**Exact-source verification:** Simulation #716 passed the .NET 10 build and deterministic assertions on Ubuntu 24.04 and Windows 2025, including underpowered rejection, exact receipt commissioning, safe fixture handoff, two production deliveries, stock accounting, and return; macOS remains queued. CiAi repository contract #7 passed. Pages #1010 passed WebAssembly packaging and live Chromium acceptance at exact browser/source SHA `9b0d6b3ae6a50e4527a73b38db9196ff328a0e41`; artifact `16961975535` uploaded (22,781,108 bytes; SHA-256 `fe02918bb90597834fe4b6f70c2e2f7b268d10704f942f9d66843c2f8e19ed06`). Deployment guard and deploy job were skipped on `development`; no public deployment is claimed.
