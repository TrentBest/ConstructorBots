# Orthogonal corridor route evaluation

## What

`CorridorRouteGhostEvaluator.Evaluate` produces deterministic measurements for an existing `CorridorRouteGhost`:

- Total route length in the coordinate unit declared by its `WorldSnapshotReference`.
- Ordered straight-run lengths, split when the route changes axis or direction.
- Direction-change count, reported as turns.
- Provenance for the route ID/revision and the exact world, region, snapshot, coordinate frame, length unit, and world revision.

Length accumulation uses `BigInteger`. The complete signed 64-bit coordinate range can therefore be measured without overflowing a `long`.

## Why

The route preview needs to explain geometric tradeoffs without pretending that a coordinate unit is metres or that geometric distance alone predicts vehicle performance. Distance and turns are useful design evidence; they are not a movement model.

## How

Call `CorridorRouteGhostEvaluator.Evaluate(routeGhost)` after creating or editing a route ghost. The evaluator reads the immutable waypoint sequence, validates each span as nonzero and axis-aligned, measures each span, and groups adjacent spans with the same signed axis direction into a straight run.

The result carries the route and world provenance so a caller can identify exactly which design revision and world snapshot were measured. Repeated evaluation of the same immutable route produces the same measurements.

## See it

- Implementation: `src/ConstructorBots.Simulation/CorridorRouteGhostEvaluator.cs`
- Route geometry: `src/ConstructorBots.Simulation/CorridorRouteGhost.cs`
- Planner: `src/ConstructorBots.Simulation/CorridorRouteGhostPlanner.cs`
- Regression assertions: `tests/ConstructorBots.Simulation.Tests/CorridorRouteGhostEvaluatorAssertions.cs`
- Assertion registration: `tests/ConstructorBots.Simulation.Tests/Program.cs`

At exact source `8b8d2c13e088c62cc378e756c739161c90b6bfd0`, Simulation workflow [#1058](https://github.com/TrentBest/ConstructorBots/actions/runs/51486492323) passed on Ubuntu 24.04, Windows 2025, and macOS 15. CiAi repository-contract workflow [#420](https://github.com/TrentBest/ConstructorBots/actions/runs/51486492651) passed. Pages workflow [#1387](https://github.com/TrentBest/ConstructorBots/actions/runs/51486492636) is the exact-source browser/package acceptance run; its result is tracked separately from this headless Simulation verification.

## Next

**Verified:** deterministic orthogonal distance, ordered straight runs, turn count, declared-unit provenance, exact route/world revision provenance, repeatability, and overflow-safe length arithmetic.

**Not implemented by this evaluator:** diagonal topology, occupied-cell inspection, adaptor/receiver compatibility, route cost, movement speed, ETA, terrain or Physics feasibility, inventory reservation, construction authorization, or road creation. The evaluator does not reserve cells or mutate a route.

Diagonal routing remains gated on an authoritative, versioned world-cell identity and neighbour-orientation contract. Do not reinterpret generic `CorridorWaypoint` coordinates as grid-cell addresses, and do not weaken the route ghost's axis-aligned validation without attaching a typed topology proof. See [issue #50](https://github.com/TrentBest/ConstructorBots/issues/50). The end-to-end opening and route-planning journey remains [issue #49](https://github.com/TrentBest/ConstructorBots/issues/49).
