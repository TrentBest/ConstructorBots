# Player-built mine duty vertical slice

**Status: implementation target / not yet implemented.** This document records the source-derived integration contract for issue [#30](https://github.com/TrentBest/ConstructorBots/issues/30). It is not evidence of a working player mine-duty loop or a Pages deployment.

## Current verified boundaries

- `PlayerGarageSession` owns a private `Simulation` created by `CreateProvingGround()`. Its topology is `garage → quarry → mine`.
- `FabricationYardSession` independently owns another `Simulation`. Its live topology is `yard → deposit → construction-site`, and the mine `yard-mine` is registered at `construction-site`.
- Browser DI registers both experience sessions as scoped services, but scoped lifetime does not make their independently constructed worlds shared.
- The Yard already has a second project-backed mine lane, `yard-mine-lane-2`. It is assigned to the scenario fixture `yard-service-hauler-2` through `AssignScenarioVehicle`; that is not a player-vehicle production path.
- Production `MineRoadSystem.AssignVehicle` is distinct from the internal scenario-fixture assignment method. Keep that boundary intact.
- The current garage's legacy `VehicleAssemblyResultant` is not the same contract as `VehicleArchitectureResultant`. The latter already declares `Transactors`, including `Drill` and `CargoManipulator`, and its commissioning path is the one accepted by the mine-road architecture-aware profile registration overload.
- The current legacy garage build has dry mass 73, while the Yard's paved road is configured for 60 maximum gross mass and 40 maximum payload. Its constructed `Vehicle` currently receives `CargoHandling` only. These values do not satisfy mine duty and must not be papered over.

## Integration direction

1. **One scoped world.** Make the Garage operate on the Yard's authoritative scoped `Simulation`; do not copy vehicles between worlds or create a second topology. Avoid a singleton/global world. Keep the dependency one-way (Garage may depend on Yard/world authority; Yard must not depend on Garage).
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
