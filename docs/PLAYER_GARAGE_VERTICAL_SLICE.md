# Player-operated modular garage vertical slice

**Status: implemented and exact-source verified on `development`; latest browser acceptance at experience tree `68c76ddf472d9c6fc3059cba8fc67edba199045f`.**  
**Scope: ground-only player garage.** Air and Water remain headless simulation domains; this page does not expose flight or vessel proving.

## What the visitor can do

1. Select one of two typed ground mobility packages and one of two powertrains for the Yard Utility Hauler chassis.
2. Ask the authoritative `VehicleAssembly.Assemble` contract to calculate dry mass, payload capacity, gross-mass ceiling, propulsion, and mobility interfaces.
3. Attempt a build. A powertrain below the proving course's minimum propulsion is rejected before a vehicle is registered or enrolled.
4. Register a valid player-built vehicle through `Simulation.RegisterPlayerBuiltVehicle`, which rejects unknown track nodes, duplicate IDs, and controlled-transit/intersection conflicts, then marks the vehicle as requiring commissioning.
5. Advance the two ordered ground checkpoints individually through `VehicleTestDriveTraversal`. The traversal uses the Simulation's restricted commissioning movement, observes the live vehicle, and issues the receipt only after the course is complete.
6. Consume the exact traversal-issued receipt through `Simulation.AddCommissionedVehicle`. Only then does the UI unlock ordinary operational movement, demonstrated by recalling the vehicle along the route to the yard.

## Why the boundary matters

The garage does not fabricate a successful test result from visitor input. It composes existing domain authorities: typed parts, resultant calculation, vehicle registration, route traversal, exact-build receipt issuance, one-shot commissioning, and ordinary movement. The low-propulsion configuration demonstrates fail-closed preflight without stranding a vehicle.

The page is a bounded, deterministic, browser-local ground proving course. It is not a persistent fleet garage, a general-purpose editor, an open-world RTS, or Physics certification. Air/Water route and movement systems are not represented as playable visitor stations here. No aerodynamics, hydrodynamics, flightworthiness, seaworthiness, structural feasibility, or Physics certification is implied.

## Verification

- Experience assertions: `tests/ConstructorBots.Simulation.Tests/PlayerGarageSessionAssertions.cs`.
- Browser acceptance: `site/smoke-tests/fabrication-yard-smoke.cjs` checks underpowered rejection, valid assembly/resultant values, checkpoint-by-checkpoint proving, receipt-backed commissioning, and post-commissioning operational movement.
- Simulation [#49496807123](https://github.com/TrentBest/ConstructorBots/actions/runs/49496807123) passed on Ubuntu 24.04, Windows 2025, and macOS 15. Pages [#49498180924](https://github.com/TrentBest/ConstructorBots/actions/runs/49498180924) passed static validation, source-derived scenario projection, WebAssembly packaging, and live Chromium acceptance of the Fabrication Yard plus nested `/fabrication-yard/garage/` route; artifact [16857709181](https://github.com/TrentBest/ConstructorBots/actions/runs/49498180924/artifacts/16857709181) uploaded (21,327,052 bytes; SHA-256 `b5f4719909794270b3ed001e4f42ab25461fef771e153e7850a075716f6fe31b`). The deployment gate was skipped on `development`; this is a verified artifact, not a public deployment.

## Next playable-demo work

- Add meaningful part/loadout choices without bypassing the authoritative assembly and commissioning contracts.
- Connect the garage to the actual Fabrication Yard logistics and mine work loop rather than leaving it as a separate proving-ground fixture.
- Let a commissioned player-built vehicle take a real, player-selected delivery or construction duty.
- Add browser-level failure/recovery interaction for interrupted proving and stale build revisions.
- Pair the interactive garage with source-derived, clearly classified visual evidence. StoryBuilder owns visitor narrative and destination placement; ConstructorBots owns mechanics, browser host, tests, and technical claims.
