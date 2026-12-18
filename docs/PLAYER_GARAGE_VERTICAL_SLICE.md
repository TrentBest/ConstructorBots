# Player-operated architecture garage and mine-duty vertical slice

**Status: implemented on `development`; integrated two-cycle Yard-to-Garage browser acceptance passed at smoke candidate `35b4b05f014e31a865cbdd214c0090d4abc796b1`.**  
**Scope: one volatile, browser-local ground vehicle session connected to the shared Fabrication Yard Simulation.** This is a bounded deterministic game experience, not a persistent fleet garage or open-world RTS.

## What the visitor can do

The Garage is no longer only a legacy assembly/proving demonstration. It now builds a chassis-owned `VehicleArchitectureResultant`, derives the vehicle's operational tools from its mounted transactors, commissions that exact architecture, and hands the same player vehicle into the Yard's production mine-road system.

1. **Prepare the Yard.** The player first completes the Yard's project-bound BridgeKit and RawOre deliveries, advances the first road project to pavement, and assigns the Yard's scenario service hauler. The mine lane must be operational and staffed before the player vehicle can take it.
2. **Choose modules.** The player selects one of two wheel packages and one of two powertrains for the Yard Utility Hauler architecture. The Drill and CargoManipulator are explicit mounted transactor modules, not hidden vehicle flags.
3. **Inspect the architecture resultant.** `VehicleArchitecture.Assemble` calculates the chassis/module resultant, including dry mass, payload capacity, maximum gross mass, propulsion, locomotion, and transactor capabilities.
4. **Reject an underpowered build before registration.** The utility motor supplies propulsion 12, below the proving course minimum 15. The build is rejected before the vehicle is registered or enrolled for commissioning. The hauler motor supplies propulsion 24 and passes static preflight.
5. **Prove the exact player vehicle.** The registered vehicle advances two ordered Ground checkpoints through `VehicleArchitectureCommissioningTraversal` and authoritative Simulation movement. The traversal observes live cargo, validates the load envelope, and issues an immutable receipt only after both checkpoints complete safely.
6. **Consume the architecture-bound receipt.** The immutable receipt binds the exact vehicle, build fingerprint, proving domain, start and terminal nodes, ordered route segment IDs, and expected node sequence; its receipt identity includes the route-evidence fingerprint. `Simulation.CommissionExistingArchitectureVehicle` verifies that the vehicle remains at the proven terminal node and re-resolves that exact ordered route against the current Simulation topology before any receipt or commissioned-state mutation. Ground rechecks current route/junction eligibility; Air and Water recheck the exact directed waypoint/leg chain. It does not substitute a newly found route. The same locked consumption path also revalidates current cargo against the receipt's maximum observed load and the build payload/gross-mass envelope. A stale route, wrong endpoint, or excess live load is rejected without consuming the receipt or changing commissioned state/events. Where topology can be corrected, the unconsumed receipt can be retried against the corrected exact route. Only successful commissioning permits production mine duty.
7. **Take the production mine lane.** Admission checks the exact architecture commissioning state and the Yard's lane readiness. The Yard releases its idle scenario service hauler only when it is at the mine endpoint, empty, and has no active trip; then the commissioned player vehicle is assigned through production `MineRoadSystem` admission.
8. **Extract, deliver, and return.** The mounted Drill and CargoManipulator produce the runtime MiningDrill and CargoHandling tools. The player can execute mine extraction/delivery cycles, inspect mine stock and Yard RawOre balances, and recall the vehicle. Recall releases the player vehicle from mine duty at the mine endpoint and moves it back to the Yard on the shared live track network.

## Verified build envelope

The current authored architecture uses the following fixture values:

| Property | Verified value |
|---|---:|
| Chassis | Yard architecture hauler |
| Mobility choice | Standard or heavy wheels |
| Powertrain choice | Utility motor (rejected) or hauler motor |
| Proving minimum propulsion | 15 |
| Utility motor propulsion | 12 |
| Hauler motor propulsion | 24 |
| Architecture dry mass (heavy wheels + hauler motor) | 58 |
| Payload capacity | 4 |
| Maximum gross mass | 60 |
| Player vehicle battery capacity | 30 |
| Proving checkpoints | 2 Ground route checkpoints |
| Mounted work transactors | Drill + CargoManipulator |

The 58 dry-mass resultant and the 60 gross-mass ceiling are preserved as calculated architecture values. The current paved-road envelope permits one ore unit per delivery cycle; the player-duty assertions exercise two successive deliveries with the same commissioned player vehicle.

## Authority and failure boundaries

- `VehicleArchitecture` owns the chassis/module resultant. Runtime tools are derived from the resultant's mounted transactors.
- `Simulation.RegisterPlayerBuiltVehicle` registers the player vehicle into the Yard's shared Simulation and marks it as requiring commissioning.
- `VehicleArchitectureCommissioningTraversal` owns ordered proving progress and the exact architecture receipt. A passing receipt is not caller-authored input.
- `Simulation.CommissionExistingArchitectureVehicle` enforces the vehicle/build/Simulation binding and one-shot receipt consumption.
- `FabricationYardSession` coordinates the browser experience with the existing ConstructionSystem and MineRoadSystem; it does not replace their production rules.
- Mine duty is denied until the Yard lane is paved, operational, staffed, and idle at its mine endpoint. A failed admission does not fabricate a lane assignment or move the player vehicle.
- Mine duty uses the same player vehicle that was built and proved. The scenario service hauler is handed off only after its safe-release conditions pass.
- The session is volatile and browser-local. Reset creates a fresh Yard and garage session; no persistent save, autonomous world simulation, or long-lived fleet is claimed.

This is deterministic game-simulation acceptance. It is not Physics certification, terrain/traction measurement, structural validation, real-world mining feasibility, or a claim that the broader world is persistent or unrestricted. Air and Water remain headless simulation domains, not player-operated visitor stations in this Garage.

## Verification

- Domain/experience assertions: `tests/ConstructorBots.Simulation.Tests/PlayerMineDutySessionAssertions.cs`. These cover Yard readiness, underpowered preflight rejection before registration, architecture resultant values, exact receipt-backed commissioning, refusal to take an unpaved/unassigned lane, guarded scenario-hauler handoff, two successive production mine delivery cycles, stock accounting, and safe recall.
- Browser acceptance: `site/smoke-tests/fabrication-yard-smoke.cjs`. Chromium exercises the visitor's Yard preparation, rejects the underpowered motor, assembles the 58-mass architecture, advances both proving checkpoints, checks transactor-derived tools, admits the commissioned player vehicle to the staffed production lane, completes two consecutive production ore deliveries with the same vehicle, verifies mine/Yard stock deltas, and recalls that vehicle. It also checks the Yard's corridor authoring/revision, construction/material gates, mine expansion, lift-bridge traffic, mobile layout, reset, and browser errors.
- Pages run [#1011](https://github.com/TrentBest/ConstructorBots/actions/runs/49715459288) passed source-derived scenario projection, .NET WebAssembly packaging, live Chromium acceptance, and upload of artifact [16962235805](https://github.com/TrentBest/ConstructorBots/actions/runs/49715459288/artifacts/16962235805) (22,779,730 bytes; SHA-256 `66d33b2a6bb94893053f2821fb6a7d6473a8bd10ddcfb9b0c372eda5678cef79`). At exact smoke candidate `35b4b05f014e31a865cbdd214c0090d4abc796b1`, the browser path enters Garage from the already-operational Yard without resetting the scoped Simulation, performs the guarded scenario-hauler handoff, completes two consecutive player production deliveries, checks mine/Yard stock deltas, and recalls the same vehicle. The canonical branch-pair gate and deploy job were skipped on `development`; this is a verified artifact, not a public Pages deployment.

## Player-facing vehicle bay and proving visualization

The Blazor Garage now opens with a live side-elevation projection of the selected Yard hauler configuration. The view exposes the selected mobility package and powertrain, distinguishes an unregistered design preview from a registered architecture, and shows the exact proving-checkpoint count. The rig advances between the Yard, deposit, and mine-site markers only as the Garage session reports accepted checkpoints from the authoritative Simulation traversal. A rejected underpowered build remains a preview and never appears as a registered vehicle.

The vehicle drawing is deliberately a readable schematic, not a photorealistic model, measured geometry, or Physics output. It is a presentation projection of the existing `PlayerMineDutySession` architecture resultant and proving state; it does not introduce a second vehicle authority or simulate assembly work. The underlying player loop remains: configure typed modules → calculate/validate architecture → register the exact vehicle → traverse the two-checkpoint Ground route → consume the route-bound commissioning receipt → assign production mine duty → deliver ore → recall to Yard.

Chromium acceptance now asserts the preview/registered distinction, the visible vehicle projection, and its `0 / 2` → `1 / 2` → `2 / 2` progression. It captures separate built and commissioned Garage screenshots in the Pages artifact. The vehicle itself is still assembled by the architecture adapter as a single validated operation; a material-fed, work-stepped vehicle manufacturing project is a distinct remaining domain increment and must not be described as implemented.

## Next integration work

- Expand the visitor's module choices while preserving architecture validation, exact-build commissioning, and the road's actual mass/mobility envelope.
- Extend the visitor's mine-duty interaction beyond the verified two-cycle acceptance with additional meaningful cargo/stock progression, while preserving the road's current one-unit-per-trip envelope.
- Connect additional construction, manufacturing, and logistics capabilities only through their owning domain authorities.
- Add a clearly classified source-derived evidence layer for what is live, what is fixture-authored, and what remains roadmap.
- StoryBuilder owns visitor narrative, continuity, destination placement, and cross-experience links. ConstructorBots owns these mechanics, browser integration, tests, and technical claims.
