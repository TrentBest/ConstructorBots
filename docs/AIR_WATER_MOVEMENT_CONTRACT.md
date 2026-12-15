# Air and Water Movement and Commissioning Contract

## What

ConstructorBots now has separate, directed Air and Water movement domains:

- `AirRouteNetwork` owns Air waypoints, corridors, route discovery, route resolution, and altitude-envelope validation.
- `WaterRouteNetwork` owns Water waypoints, waterways, route discovery, route resolution, and minimum-depth validation.
- `Simulation.MoveAir` and `Simulation.MoveWater` execute domain-specific movement with deterministic energy cost, destination progression, and separate event traces.
- `VehicleTestDriveTraversal` and `VehicleArchitectureCommissioningTraversal` retain separate assembly-resultant and architecture-resultant contracts while selecting the correct domain movement path.

The movement implementation at `0703f62aa9ef689db9312103c8fd550c69066606` is verified: Simulation [#49469051749](https://github.com/TrentBest/ConstructorBots/actions/runs/49469051749) passed on macOS 15, Windows 2025, and Ubuntu 24.04; Pages [#49469052127](https://github.com/TrentBest/ConstructorBots/actions/runs/49469052127) passed source-derived projection, WebAssembly packaging, live Chromium Fabrication Yard acceptance, and artifact upload [16846751514](https://github.com/TrentBest/ConstructorBots/actions/runs/49469052127/artifacts/16846751514). Deployment was skipped on `development`.

The follow-up at exact source `1f15f634d2fb67594f5452e4c014835d582e8703` verifies failure atomicity for insufficient-energy and discontinuous Air/Water routes: position, energy, cargo, and event history remain unchanged on rejection. Simulation [#49470223133](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223133) passed on Ubuntu 24.04, Windows 2025, and macOS 15. Pages [#49470223482](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223482) passed live Chromium acceptance and uploaded artifact [16847528603](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223482/artifacts/16847528603). The canonical deployment gate was skipped; this is not a public deployment.

## Why

Air corridors and waterways are not ground roads. Reusing `TrackSegment`, ground `TrackNode` routing, or `Simulation.Move` would create false evidence about the vehicle's actual movement domain. Separate networks make route direction, altitude/depth constraints, energy cost, and event history explicit without claiming real-world physical fidelity.

## How

1. Register Air waypoints/corridors or Water waypoints/waterways on the owning `Simulation`.
2. Register an aircraft with `AddAirVehicle` or a vessel with `AddWaterVehicle`. These entry points place new vehicles in the commissioning-required lifecycle.
3. Construct the appropriate domain-matched `VehicleTestDriveCourse` and ordered route.
4. Use `VehicleTestDriveTraversal` for `VehicleAssemblyResultant`, or `VehicleArchitectureCommissioningTraversal` for `VehicleArchitectureResultant`.
5. Each checkpoint advances through `MoveAirForCommissioning` or `MoveWaterForCommissioning`, observes live cargo, and checks the build/course load envelope.
6. Consume the resulting exact-build, vehicle- and Simulation-bound receipt through the matching commissioning authority. Operational `MoveAir` / `MoveWater` remains blocked until this succeeds.

The two build abstractions retain distinct fingerprints, receipt types, and consumption authorities. Air/Water movement does not call ground `MoveForCommissioning`.

## See it

Regression coverage is in:

- `tests/ConstructorBots.Simulation.Tests/DomainRouteNetworkAssertions.cs` — directed route behavior and assembly-resultant Air/Water commissioning.
- `tests/ConstructorBots.Simulation.Tests/VehicleArchitectureAssertions.cs` — architecture-resultant Flight and WaterPropulsion commissioning.
- `tests/ConstructorBots.Simulation.Tests/VehicleMobilityAssertions.cs` — ground-only mobility boundaries remain distinct.

The verified baseline covers pre-commission dispatch rejection, successful domain proving, receipt consumption, and operational movement after commissioning for both build abstractions. Follow-up candidate `1f15f634d2fb67594f5452e4c014835d582e8703` adds insufficient-energy and discontinuous-route failure-atomicity assertions for both domains. Simulation [#49470223133](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223133) passed on Ubuntu 24.04, Windows 2025, and macOS 15; all three jobs completed the build and domain assertion steps successfully. Pages [#49470223482](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223482) remains queued, so this follow-up has not yet produced a newly verified Pages artifact. The canonical deployment gate was skipped on `development`; no public deployment occurred.

## Next

The latest verified commissioning follow-up is at exact source `7f6326fa86e48a44a0d05a1ce80d4edf1e11038b`. Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123), at code revision `e944e92c0547997a0ba425e6a70e9a34b3cfd040`, passed on Ubuntu 24.04 and Windows 2025; macOS 15 remains queued. Pages [#49496812364](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364) passed source-derived validation, WebAssembly packaging, live Chromium acceptance, and uploaded artifact [16857139672](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364/artifacts/16857139672). The deployment gate and deploy job were skipped on `development`; this is not a public deployment.

The assertions exercise live course-load changes between checkpoints for Ground, Air, and Water under both assembly-resultant and architecture-resultant traversals. Course maximum test load, payload capacity, and gross-mass limits are independently exercised. Underpowered and discontinuous Air/Water setup attempts are rejected before enrollment without changing vehicle or event state. Blocked Ground bridge routes and energy-exhausted Air/Water routes fail enrolled traversals atomically; failed traversals cannot issue receipts, be retried in place, or authorize operational movement. State assertions cover the expected vehicle position, energy, cargo, and event history. Forged matching-looking assembly and architecture receipts are rejected by their registries. Recovery requires a fresh route/traversal and consumption of its exact-build receipt. A separate mine-road regression proves that a generic commissioned flag from an unrelated assembly receipt cannot satisfy the exact architecture receipt registered for mine-road service.

Issue [#35](https://github.com/TrentBest/ConstructorBots/issues/35) now has its live-load, setup-rejection, recovery, and exact-build admission criteria covered by regression evidence. The remaining platform check is macOS 15. The live-load failure intentionally records the route segment already traversed before detecting the violation; it blocks commissioning rather than pretending that physical movement was rolled back.


- Complete receipt-registry/state accounting for every rejected setup and failed traversal.
- Finish the exact-head Simulation matrix when the macOS runner starts.
- Integrate domain-specific proving into the player-facing garage only after the simulation contract is verified.
- Keep the Fabrication Yard browser narrative grounded in currently executable behavior.
**Not a Physics certification:** altitude and depth are simulation-space constraints; energy costs are owner-defined game values. These tests do not establish aerodynamics, hydrodynamics, structural integrity, flightworthiness, or seaworthiness.


## Live-load failure and fresh-traversal recovery — 2026-12-15

Both `VehicleTestDriveTraversal` (assembly resultants) and `VehicleArchitectureCommissioningTraversal` (architecture resultants) now have Air and Water live-load failure/recovery assertions. The tests prove that a vehicle may complete a domain movement segment, then fail its course when the newly observed cargo exceeds the course envelope. That movement's position, energy, and event record remain committed; the traversal becomes terminal and cannot issue a receipt, retry in place, or authorize operational movement. Reducing cargo does not rehabilitate the failed traversal. A new traversal over a fresh route must pass and issue the exact-build receipt before operational movement is admitted.

Underpowered and discontinuous Air/Water course setup remains a pre-enrollment rejection. Separately, an insufficient-energy movement operation fails atomically without changing position, energy, cargo, or event history. Both build abstractions exercise these boundaries. Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123) has passed Ubuntu 24.04 and Windows 2025; macOS 15 remains queued. Pages [#49496812364](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364) passed WebAssembly packaging and live Chromium acceptance; artifact [16857139672](https://github.com/TrentBest/ConstructorBots/actions/runs/49496812364/artifacts/16857139672) uploaded. Deployment was skipped. These are game-simulation contracts, not Physics certification.
