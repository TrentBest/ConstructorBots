# ConstructorBots Architecture

**Status:** First headless logistics runtime implemented · fixture and movement rules remain provisional  
**Authority:** ConstructorBots owns the simulation and its domain contracts.

## 01 — What

ConstructorBots is an RTS construction-and-logistics simulation. Players customize battery-powered vehicles and plan constrained track networks that move resources from mines through dumps and freight interchanges to refineries and warehouses. Construction extends the network; elevated crossings require bridges and additional resources. The broader game includes distributed construction jobs, specialized tooling, defensive construction, factories, and eventually war-bot production.

The architecture must make network state and game rules authoritative. Rendering and input observe and command the simulation; they do not define its truth.

## 02 — Why

The strategic challenge is to make the whole material chain work. A mining vehicle must reach a mine, extract cargo, and return along a valid route within its energy and capacity constraints. Other vehicles and freight trains move cargo between transfer points. Refineries transform resources; warehouses store outputs. A new track can create a shortcut but may require a bridge where routes cross. Every facility and route changes the network's capacity, cost, and bottlenecks.

This is not a free-roaming vehicle game with decorative rails, nor a generic workflow engine. Tracks constrain movement and logistics orders; cargo transfers and construction costs must be explicit state transitions.

## 03 — Candidate domain boundaries

- **Track network:** nodes, segments, junctions, route direction, connectivity, vertical layer/elevation, occupancy, and bridge crossings.
- **Vehicle:** chassis, modules/tools, role capabilities, battery/energy, cargo capacity, current route/segment, order, and inspectable state.
- **Cargo/resource:** resource identity, quantity or discrete units, owner, current container/location, and transfer history.
- **Facility:** mine, resource dump, freight interchange, refinery, warehouse, and optional charging/service facility.
- **Logistics order:** source, destination, resource type, selected vehicle, route, eligibility, capacity/energy feasibility, and delivery outcome.
- **Work/construction project:** required materials, work units, prerequisites, progress, completion, and the resulting track/facility/bridge.
- **Processing recipe:** accepted inputs, output resources, conversion quantities, throughput, and byproducts.
- **Opponent policy:** chooses orders; it does not receive privileged state-transition rules.
- **Simulation step:** deterministic command ordering, movement, transfer, processing, construction, and event publication.
- **Projections/hosts:** rendering, UI, input, audio, networking, persistence, and headless evaluation.

These are responsibilities represented by the initial implementation; APIs are intentionally small and provisional.

## 04 — First architecture slice

Build a deterministic headless mine-to-warehouse scenario:
1. Mine produces a fixture-defined raw resource.
2. A configured mining vehicle follows a constrained route to a resource dump.
3. A transfer vehicle carries cargo to a freight interchange.
4. A freight vehicle/train carries it to a refinery.
5. The refinery transforms the resource and a delivery route moves output to a warehouse.
6. An elevated crossing requires a constructed bridge, with scenario-defined material cost and completion state.

Expose a deterministic step contract and an event/state trace. Test route validity, vehicle eligibility, energy, capacity, cargo accounting, handoffs, processing, bridge construction, and repeatable execution. Scenario values remain fixture data.

The first fixture may use a single player's network to prove logistics; the domain model must not bake side-specific rules into transitions. Opponents later submit orders through the same command boundary.

## 05 — Neighboring systems

- **FSM_COS:** capability composition; no dependency implied.
- **FSM_Execution:** general workflow execution authority; it is not the game simulation.
- **MicroBundleRepository / Experiences:** potential future artifact/experience handoff only if a real game contract requires it.
- **StoryBuilder:** shared narrative grammar and destination continuity; no runtime dependency.

Add a dependency only when an actual source-level consumer and tests establish the contract and lifecycle.

## 06 — Implemented headless contract (initial slice)

The first source-backed implementation lives in `src/ConstructorBots.Simulation/Simulation.cs`:

- `TrackNetwork` stores named, undirected segments and resolves an ordered segment path from a vehicle's current node. A route is rejected if a segment is unknown, disconnected, or closed.
- `TrackSegment` has fixture-defined energy cost. Elevated segments can require bridge work; they remain closed until the configured work threshold is met.
- `Vehicle` carries a role, node, battery capacity/current energy, cargo capacity, and typed inventory. The initial implementation uses role metadata but does not yet enforce role-specific tool capabilities.
- `Facility` owns typed inventory. Loading and unloading require co-location and preserve explicit quantities; capacity and available-stock checks fail closed.
- `Simulation` applies extraction, movement, loading/unloading, recipe conversion, and bridge work synchronously in caller-supplied order. Each accepted transition appends a stable, human-readable event record.
- `Recipe` and all scenario quantities are supplied by the caller. No universal balance constants are embedded in the engine.

The first implementation deliberately does not claim collision/occupancy resolution, route finding, traffic scheduling, charging facilities, timed production, per-tick simulation, multiplayer, opponent policy, or renderer integration. The scenario test harness is `tests/ConstructorBots.Simulation.Tests/Program.cs` and runs without third-party test packages.

## 07 — Conceptual data flow

```text
Mine → Mining Vehicle → Resource Dump
                         |
                         v
                Transfer Vehicle
                         |
                         v
                 Freight Interchange
                         |
                         v
               Freight Vehicle / Train
                         |
                         v
                     Refinery
                         |
                         v
                    Warehouse
                         |
                         v
              Construction / Upgrades

Track network constrains every vehicle leg.
Crossing an occupied route at another layer requires a constructed bridge.
Battery, capacity, inventory, and facility throughput constrain the flow.
```

This is a conceptual architecture sketch. No simulation implementation or public contracts are present yet.

## 08 — Rules that need explicit contracts

- Deterministic step size and command ordering.
- Track topology, route validity, junctions, direction, and layer.
- Occupancy, collision, blocking, deadlock, and traffic resolution.
- Battery drain and charging.
- Cargo loading, unloading, transfer, ownership, and capacity.
- Facility production, processing, throughput, and storage.
- Construction prerequisites, material consumption, work progress, and activation.
- Vehicle customization and capability eligibility.

Do not hide these rules in renderer code or scenario-specific magic numbers.

## 09 — Next

Expand the first slice with role/tool eligibility, explicit vertical layers and crossing geometry, cargo batch identity, and a proper per-step command/event model. Then add charging and traffic rules behind tests before adding combat, large worlds, networking, or 3D presentation.
