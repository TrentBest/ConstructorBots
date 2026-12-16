# Player-built mine duty vertical slice

**Status: implementation candidate added on development; exact-source Simulation and browser validation pending.** This document records the source-derived integration contract for issue [#30](https://github.com/TrentBest/ConstructorBots/issues/30). It is not evidence of a working player mine-duty loop or a Pages deployment.

## Current verified boundaries

- The legacy `PlayerGarageSession` remains an isolated `garage → quarry → mine` proving fixture for regression coverage. The browser production garage now uses `PlayerMineDutySession` over the scoped Yard world.
- `FabricationYardSession` owns the authoritative live topology `yard → deposit → construction-site`, and the mine `yard-mine` is registered at `construction-site`. The shared-world Garage now builds at `yard`, proves over `yard-deposit` and `deposit-site`, and recalls over the reverse live route.
- Browser DI registers `FabricationYardSession`, the legacy garage fixture, and `PlayerMineDutySession` as scoped services. The production garage receives the Yard instance and uses its authoritative `Simulation`.
- The Yard already has a second project-backed mine lane, `yard-mine-lane-2`. It is assigned to the scenario fixture `yard-service-hauler-2` through `AssignScenarioVehicle`; that is not a player-vehicle production path.
- Production `MineRoadSystem.AssignVehicle` is distinct from the internal scenario-fixture assignment method. Keep that boundary intact.
- The browser garage now assembles a `VehicleArchitectureResultant` from typed wheel, engine, controller, Drill, and CargoManipulator modules. Runtime `VehicleTool` flags are derived from the resultant's declared transactors; the legacy `VehicleAssemblyResultant` remains a separate regression fixture.
- The player mine-duty architecture fixture is designed at dry mass 58, payload capacity 4, and maximum gross mass 60. The live paved road remains 60 gross / 40 payload and cargo mass is 2 per unit, so gross mass limits the production load to one unit per cycle. No road limit is raised.

## Integration direction

1. **One scoped world — first composition step implemented.** Browser DI injects the scoped Yard into the Garage; the Garage uses the Yard's existing `Simulation` and track segments. The Garage's parameterless constructor remains only as an isolated proving-ground test fixture. No singleton, copied vehicle, or second browser topology is introduced. Keep the dependency one-way (Garage depends on Yard/world authority; Yard does not depend on Garage).
2. **One real proving route.** Use the Yard's existing track network and a route that ends at the mine node `construction-site`. The proving traversal must move the same registered player vehicle that is later commissioned and assigned. Preserve exact-build, world-bound receipt consumption.
3. **Use the architecture contract for work capability.** Prefer `VehicleArchitectureResultant.Transactors` over adding a parallel, weaker tool declaration to legacy `VehicleAssemblyResultant`. The selected Drill and CargoManipulator modules must be part of the architecture fingerprint. Derive the runtime `VehicleTool` flags from those declared transactors through an explicit, tested mapping; never hard-code tools onto a player vehicle.
4. **Respect the road envelope.** Build a vehicle whose actual architecture dry mass and declared mobility satisfy the selected lane's live road specification, or introduce a separately justified, project-backed road specification with deterministic construction/evidence. Do not falsify `RoadVehicleProfile.EmptyWeight`, increase limits merely to make a fixture pass, or treat a design-only corridor as constructed road.
5. **Use production admission.** Register the architecture-aware `RoadVehicleProfile` against the exact commissioned `VehicleArchitectureResultant`, then call public `AssignVehicle` on an available lane. Preserve the existing scenario vehicles and dual-lane regression path.
6. **Prove the complete duty cycle.** From the lane's required staging node, perform production assignment, start a delivery/extraction cycle, advance the physical round trip, and verify the delivery receipt and inventory/stock changes. The player-facing session should expose those real domain results, not synthesize a narrative-only success state.

## Required regression evidence

- Garage and Yard refer to the same Simulation instance; no cross-world vehicle transfer is possible or needed.
- The selected player build's resultant, fingerprint, transactors, runtime tools, mobility, dry mass, and road profile agree.
- A pre-commissioning production profile/assignment attempt fails closed and leaves lane assignment, mine stock, cargo, and event/receipt ledgers unchanged.
- A mismatched or stale architecture receipt cannot authorize the vehicle; only the exact vehicle/build receipt consumed in the shared world can.
- A build that exceeds the active road gross/payload envelope or lacks required Drill/CargoManipulator transactors is rejected before assignment and extraction.
- After valid commissioning and production assignment, the player vehicle completes a full extract/return/delivery cycle with deterministic quantities and receipt identity.
- Existing Yard scenario haulers, both mine lanes, and their current deterministic delivery assertions remain green.
- Browser acceptance verifies the same player vehicle and authoritative simulation state across garage, proving, mine assignment, and delivery.

## Presentation and ownership boundary

ConstructorBots owns assembly, commissioning, vehicle admission, road/load rules, extraction, delivery, and deterministic evidence. Physics owns physical feasibility evidence where required. StoryBuilder owns the visitor narrative and destination placement, not simulation mechanics or CI. The verified visitor sequence remains **select parts → inspect resultant → prove → commission**. Extend it to **assign → extract → deliver** only after the complete vertical slice passes Simulation and browser acceptance at the exact same source SHA.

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

Consequently, the missing work is not a new commissioning engine or a new mine-road admission engine. It is the **experience composition**: expose the Yard's authoritative Simulation and mine-road system to the Garage through a safe scoped-session boundary; let the browser assemble an actual `VehicleChassisArchitecture` from selected modules; map the resultant's declared transactors into the immutable runtime `Vehicle.Tools` flags; use the Yard's real mine endpoint and a valid route; and add end-to-end assertions proving the same player-owned vehicle flows through registration, architecture proving, exact receipt consumption, production profile registration, lane assignment, and delivery.

The existing `RegisterPlayerBuiltVehicle` and architecture traversal must not be treated as two independent registration steps that create two vehicles. Register once, then let the architecture traversal bind the build fingerprint to that existing player vehicle. The mine-road profile overload's `RegisterBuiltVehicle` call is lifecycle marking, not vehicle creation; preserve that idempotent commissioning enrollment behavior.


## Player architecture-to-mine-duty implementation candidate

`PlayerMineDutySession` now composes the existing domain contracts in one browser-facing path:

1. Assemble the selected wheel and powertrain with mandatory controller, Drill, and CargoManipulator mounts through `VehicleArchitecture.Assemble`.
2. Derive `VehicleTool.MiningDrill` and `VehicleTool.CargoHandling` from the exact resultant transactors; reject underpowered builds before registering a vehicle.
3. Register one player vehicle in the Yard Simulation and traverse the existing two-segment Yard proving route with `VehicleArchitectureCommissioningTraversal`.
4. Consume the exact world/vehicle/build-bound architecture receipt through `CommissionExistingArchitectureVehicle`.
5. Build the road profile from the actual architecture dry mass and selected wheel interface. Yard preflights the lane, fixture position, empty cargo, exact architecture commissioning, tools, mobility, mass, and one-unit live road load before releasing its idle scenario service hauler.
6. Use production `MineRoadSystem.RegisterVehicleProfile` and `AssignVehicle`, then execute repeatable production delivery cycles and safely release/recall the player vehicle.

The Yard's scenario fixture is never relabeled as the player vehicle. Handoff is permitted only when the first paved lane is operational, its scenario hauler is assigned but idle, and that fixture is at the mine endpoint with empty cargo. The player vehicle must already be commissioned at that same endpoint. Existing scenario and dual-lane paths remain separate.

**Candidate evidence required:** exact-source Simulation assertions for rejected underpowered builds, failed preconditions, derived tools, exact receipt consumption, fixture release, production admission, repeated delivery, and return; then Pages WebAssembly/Chromium acceptance at the same SHA. The source change does not itself establish CI success, a Pages artifact, or public deployment.
