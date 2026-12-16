# Player-built mine duty vertical slice

**Status: implementation target / not yet implemented.** This document records the source-derived integration contract for issue [#30](https://github.com/TrentBest/ConstructorBots/issues/30). It is not evidence of a working player mine-duty loop or a Pages deployment.

## Current verified boundaries

- `PlayerGarageSession` owns a private `Simulation` created by `CreateProvingGround()`. Its topology is `garage → quarry → mine`.
- `FabricationYardSession` owns the authoritative live topology `yard → deposit → construction-site`, and the mine `yard-mine` is registered at `construction-site`. The shared-world Garage now builds at `yard`, proves over `yard-deposit` and `deposit-site`, and recalls over the reverse live route.
- Browser DI registers both experience sessions as scoped services, but scoped lifetime does not make their independently constructed worlds shared.
- The Yard already has a second project-backed mine lane, `yard-mine-lane-2`. It is assigned to the scenario fixture `yard-service-hauler-2` through `AssignScenarioVehicle`; that is not a player-vehicle production path.
- Production `MineRoadSystem.AssignVehicle` is distinct from the internal scenario-fixture assignment method. Keep that boundary intact.
- The current garage's legacy `VehicleAssemblyResultant` is not the same contract as `VehicleArchitectureResultant`. The latter already declares `Transactors`, including `Drill` and `CargoManipulator`, and its commissioning path is the one accepted by the mine-road architecture-aware profile registration overload.
- The current legacy garage build has dry mass 73, while the Yard's paved road is configured for 60 maximum gross mass and 40 maximum payload. Its constructed `Vehicle` currently receives `CargoHandling` only. These values do not satisfy mine duty and must not be papered over.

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
