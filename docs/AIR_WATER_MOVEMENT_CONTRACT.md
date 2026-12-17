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

**Registration trust-boundary hardening:** `AddAirVehicle`, `AddWaterVehicle`, manufactured Air/Water registration, and `RegisterPlayerBuiltVehicle` reject a component-restored `IsCommissioned = true` flag before registry or event mutation. Regression assertions cover restored aircraft, vessels, and player-built vehicles and verify rejected registration is side-effect free. The same invariant applies to Ground registration. Component restore never manufactures Simulation-issued commissioning evidence.

## See it

Regression coverage is in:

- `tests/ConstructorBots.Simulation.Tests/DomainRouteNetworkAssertions.cs` — directed route behavior and assembly-resultant Air/Water commissioning.
- `tests/ConstructorBots.Simulation.Tests/VehicleArchitectureAssertions.cs` — architecture-resultant Flight and WaterPropulsion commissioning.
- `tests/ConstructorBots.Simulation.Tests/VehicleMobilityAssertions.cs` — ground-only mobility boundaries remain distinct.

The verified baseline covers pre-commission dispatch rejection, successful domain proving, receipt consumption, and operational movement after commissioning for both build abstractions. Follow-up candidate `1f15f634d2fb67594f5452e4c014835d582e8703` adds insufficient-energy and discontinuous-route failure-atomicity assertions for both domains. Simulation [#49470223133](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223133) passed on Ubuntu 24.04, Windows 2025, and macOS 15; all three jobs completed the build and domain assertion steps successfully. Pages [#49470223482](https://github.com/TrentBest/ConstructorBots/actions/runs/49470223482) remains queued, so this follow-up has not yet produced a newly verified Pages artifact. The canonical deployment gate was skipped on `development`; no public deployment occurred.

## Next

The latest verified commissioning follow-up is at current `development` tree `68c76ddf472d9c6fc3059cba8fc67edba199045f`, with source-code candidate `e944e92c0547997a0ba425e6a70e9a34b3cfd040`. Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123) passed on Ubuntu 24.04, Windows 2025, and macOS 15. Pages [#49498180924](https://github.com/TrentBest/ConstructorBots/actions/runs/49498180924) passed source-derived validation, WebAssembly packaging, live Chromium acceptance, and uploaded artifact [16857709181](https://github.com/TrentBest/ConstructorBots/actions/runs/49498180924/artifacts/16857709181). The deployment gate and deploy job were skipped on `development`; this is not a public deployment.

The assertions exercise live course-load changes between checkpoints for Ground, Air, and Water under both assembly-resultant and architecture-resultant traversals. Course maximum test load, payload capacity, and gross-mass limits are independently exercised. Underpowered and discontinuous Air/Water setup attempts are rejected before enrollment without changing vehicle or event state. Blocked Ground bridge routes and energy-exhausted Air/Water routes fail enrolled traversals atomically; failed traversals cannot issue receipts, be retried in place, or authorize operational movement. State assertions cover expected vehicle position, energy, cargo, and event history. Forged matching-looking assembly and architecture receipts are rejected by their registries. Recovery requires a fresh route/traversal and consumption of its exact-build receipt. A mine-road regression proves that a generic commissioned flag from an unrelated assembly receipt cannot satisfy the exact architecture receipt registered for mine-road service.

Issue [#35](https://github.com/TrentBest/ConstructorBots/issues/35) is complete and closed; Simulation verification passed on all three platforms. The live-load failure intentionally records the route segment already traversed before detecting the violation; it blocks commissioning rather than pretending that physical movement was rolled back.

**Not a Physics certification:** altitude and depth are simulation-space constraints; energy costs are owner-defined game values. These tests do not establish aerodynamics, hydrodynamics, structural integrity, flightworthiness, or seaworthiness.


## Live-load failure and fresh-traversal recovery — 2026-12-15

Both `VehicleTestDriveTraversal` (assembly resultants) and `VehicleArchitectureCommissioningTraversal` (architecture resultants) have Air and Water live-load failure/recovery assertions. A vehicle may complete a domain movement segment, then fail its course when the newly observed cargo exceeds the course envelope. That movement's position, energy, and event record remain committed; the traversal becomes terminal and cannot issue a receipt, retry in place, or authorize operational movement. Reducing cargo does not rehabilitate the failed traversal. A new traversal over a fresh route must pass and issue the exact-build receipt before operational movement is admitted.

Underpowered and discontinuous Air/Water course setup is rejected before enrollment. Separately, insufficient-energy movement fails atomically without changing position, energy, cargo, or event history. Both build abstractions exercise these boundaries. Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123) passed on Ubuntu 24.04, Windows 2025, and macOS 15. Pages [#49497608163](https://github.com/TrentBest/ConstructorBots/actions/runs/49497608163) passed WebAssembly packaging and live Chromium acceptance; artifact [16858795938](https://github.com/TrentBest/ConstructorBots/actions/runs/49497608163/artifacts/16858795938) uploaded. Deployment was skipped. These are game-simulation contracts, not Physics certification.


## Air/Water commissioning enrollment and receipt-registry accounting — 2026-12-15

The final lifecycle hardening now verifies more than state snapshots. After underpowered or discontinuous Air/Water setup is rejected, a different valid build fingerprint can enroll the same vehicle, proving preflight rejection did not leave stale enrollment behind. After a live-load or energy-interrupted traversal fails, a different build fingerprint is rejected, preserving the original enrollment binding; only a fresh traversal of that exact build can recover. Matching-looking forged receipts are rejected without changing commissioned state or event history, and successful traversals reject duplicate receipt issuance. Both independent build abstractions exercise these checks in Air and Water.

Simulation [#49498891354](https://github.com/TrentBest/ConstructorBots/actions/runs/49498891354) passed the .NET 10 deterministic assertion harness on Ubuntu 24.04, Windows 2025, and macOS 15 at exact source `f818e841ef1d62e811e8df72a2f163a0083030a8`. Pages [#49498892031](https://github.com/TrentBest/ConstructorBots/actions/runs/49498892031) passed source-derived validation, WebAssembly packaging, and live Chromium acceptance; artifact [16859272579](https://github.com/TrentBest/ConstructorBots/actions/runs/49498892031/artifacts/16859272579) uploaded (21,329,053 bytes). The canonical branch gate and deploy job were skipped on `development`; no public deployment is claimed.

**Boundary:** the visitor-operated garage remains Ground-only. Air/Water are headless deterministic game-simulation capabilities, not playable flight/boat stations and not aerodynamics, hydrodynamics, flightworthiness, seaworthiness, or Physics certification.
