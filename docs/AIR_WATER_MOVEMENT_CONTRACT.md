# Air and Water Movement and Commissioning Contract

## What

ConstructorBots now has separate, directed Air and Water movement domains:

- `AirRouteNetwork` owns Air waypoints, corridors, route discovery, route resolution, and altitude-envelope validation.
- `WaterRouteNetwork` owns Water waypoints, waterways, route discovery, route resolution, and minimum-depth validation.
- `Simulation.MoveAir` and `Simulation.MoveWater` execute domain-specific movement with deterministic energy cost, destination progression, and separate event traces.
- `VehicleTestDriveTraversal` and `VehicleArchitectureCommissioningTraversal` retain separate assembly-resultant and architecture-resultant contracts while selecting the correct domain movement path.

The implementation candidate is source-checked at `0703f62aa9ef689db9312103c8fd550c69066606`; exact-head CI is pending.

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

The candidate includes tests for pre-commission dispatch rejection, successful domain proving, receipt consumption, and operational movement after commissioning. Exact-head Simulation and Pages workflows are pending; do not label this candidate Verified until both finish successfully.

## Next

- Expand fail-closed regression coverage for insufficient energy, blocked/invalid routes, and unchanged state/event history on rejected movement.
- Audit every production assignment and dispatch entry point for exact-build commissioning admission.
- Integrate domain-specific proving into the player-facing garage only after the simulation contract is verified.
- Keep the Fabrication Yard browser narrative grounded in currently executable behavior.

**Not a Physics certification:** altitude and depth are simulation-space constraints; energy costs are owner-defined game values. These tests do not establish aerodynamics, hydrodynamics, structural integrity, flightworthiness, or seaworthiness.
