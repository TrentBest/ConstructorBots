# ConstructorBots Architecture

**Status:** Initial headless logistics runtime implemented · domain and movement rules remain provisional  
**Authority:** ConstructorBots owns the simulation and its domain contracts.

## 01 — What

ConstructorBots is an RTS construction-and-logistics simulation. Players customize battery-powered vehicles and plan constrained transport networks that move resources from mines through dumps and freight interchanges to refineries and warehouses. Construction extends the network; elevated crossings require bridges and additional resources. The broader game includes distributed construction jobs, specialized tooling, defensive construction, factories, and eventually war-bot production.

The architecture makes network state and game rules authoritative. Rendering and input observe and command the simulation; they do not define its truth.

## 02 — Why

The strategic challenge is to make the whole material chain work. A mining vehicle must be equipped to extract, load cargo, and travel along a valid route within energy and capacity constraints. Other vehicles transfer cargo between facilities. Refineries transform resources; warehouses store outputs. New routes can relieve bottlenecks but may require costly bridges. Every facility and route changes network capacity, cost, and constraints.

This is not a free-roaming vehicle game with decorative rails, nor a generic workflow engine. Tracks constrain movement and logistics; cargo transfers and construction costs are explicit state transitions.

## 03 — Candidate domain boundaries

These are architectural responsibilities proposed for the full game, not a claim that all are implemented:

- **Transport network:** nodes, segments, junctions, direction, connectivity, layers/elevation, occupancy, and crossings.
- **Vehicle:** chassis, tools/modules, role, battery/energy, cargo capacity, route/order, and inspectable state.
- **Cargo/resource:** resource identity, quantity or discrete units, ownership, container/location, and transfer history.
- **Facility:** mine, dump/depot, freight interchange, refinery, warehouse, and optional charging/service facility.
- **Logistics order:** source, destination, resource type, vehicle, route, eligibility, capacity/energy feasibility, and outcome.
- **Construction project:** required materials, work units, prerequisites, progress, completion, and resulting infrastructure/facility.
- **Processing recipe:** accepted inputs, output resources, conversion quantities, throughput, and byproducts.
- **Economy/market:** treasury, pricing, supply/demand, settlement, and fulfilment; separate from physical local inventory.
- **Persistence:** versioned authoritative base/scenario state and deterministic restore.
- **Opponent policy:** chooses orders; it does not receive privileged state-transition rules.
- **Simulation:** deterministic command ordering, state transitions, and event publication.
- **Projections/hosts:** rendering, UI, input, audio, networking, persistence adapters, and headless evaluation.

## 04 — First architecture slice

The first proof is a deterministic, headless mine-to-warehouse logistics chain:

1. A mine contains or produces fixture-defined raw resources.
2. A configured mining vehicle extracts and carries cargo to a dump.
3. A transfer vehicle carries cargo to a freight interchange.
4. A freight carrier moves it to a refinery.
5. The refinery transforms the resource and a delivery vehicle moves output to a warehouse.
6. A bridge segment remains closed until explicit construction work and material costs are satisfied.

The current implementation is a synchronous command-oriented core, not a per-tick simulation. Scenario quantities remain caller/fixture supplied. Tests should cover route validity, tool eligibility, energy, capacity, inventory accounting, handoffs, processing, bridge construction, failure atomicity, and deterministic replay.

The first fixture may use one player's network; the architecture must not bake side-specific rules into transitions. Opponents later submit orders through the same command boundary.

## 05 — Neighboring systems

- **FSM_COS:** capability composition; no dependency implied.
- **FSM_Execution:** general workflow execution authority; it is not the game simulation.
- **MicroBundleRepository / Experiences:** potential future artifact/experience handoff only if a real game contract requires it.
- **StoryBuilder:** shared narrative grammar and destination continuity; no runtime dependency.

Add a dependency only when an actual source-level consumer and tests establish the contract and lifecycle.

## 06 — Implemented headless contract (current slice)

The source-backed implementation is in `src/ConstructorBots.Simulation/Simulation.cs`:

- `TrackNetwork` stores named undirected segments and resolves an ordered segment path from a vehicle's current node. Unknown, disconnected, or closed segments reject the route.
- `TrackSegment` has fixture-defined energy cost. A segment can require bridge work and remains closed until its work threshold is met. This is a logical gate, not yet spatial crossing geometry or elevation/clearance simulation.
- `Vehicle` carries role metadata, an explicit tool bitset, node, battery capacity/current energy, cargo capacity, and typed cargo. Mining requires a mining-drill tool; loading/unloading requires cargo-handling capability. Roles are not yet a full chassis/loadout compatibility system.
- `Facility` owns typed inventory. Loading/unloading require co-location and preserve quantities. Inventory/capacity checks are performed before mutation to avoid partial transfers.
- `Simulation` applies extraction, movement, loading/unloading, recipe conversion, and bridge work synchronously in caller-supplied order. Accepted transitions append stable human-readable events.
- `Recipe` and scenario quantities are supplied by the caller. No universal balance constants are embedded in the engine.
- Bridge work computes its next progress before consuming materials, preventing arithmetic failure from consuming stock without advancing construction.

The executable harness is `tests/ConstructorBots.Simulation.Tests/Program.cs`. It runs without third-party test packages and exercises the full mine-to-warehouse event trace, vehicle tool eligibility, capacity/inventory/energy failures, bridge gating, and repeatable full-scenario replay.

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
A bridge-gated segment cannot be traversed until its work threshold is met.
Battery, capacity, inventory, and facility throughput constrain the flow.
```

This is a conceptual domain flow. The current implementation covers a subset of these transitions; it does not yet model autonomous logistics orders, facility throughput, or timed production.

## 08 — Explicitly unimplemented contracts

- Spatial node coordinates, vertical layers, crossing geometry, clearance, and support rules.
- Route finding, route assignment, junction policy, occupancy, collision, blocking, deadlock, and traffic scheduling.
- Chassis/module slots, full loadout compatibility, tool upgrades, and role-specific movement constraints.
- Battery depletion over time, charging facilities, and recharge logistics.
- Cargo batch identity, ownership, provenance, and persistent transfer ledger.
- Facility production rates, throughput, storage limits, timed recipes, and byproducts.
- Construction jobs beyond the current bridge work gate.
- Economy, dynamic market, persistent base, generated planetary maps, and multiplayer.
- Opponent policies, combat, defenses, factories, war-bot production, and renderer integration.

Do not hide these rules in renderer code or scenario-specific magic numbers.

## 09 — Roadmap from the current slice

1. Extend vehicle capabilities and loadout compatibility behind tests.
2. Define spatial layers and crossing geometry; distinguish a logical bridge-gated segment from a physically valid overpass.
3. Introduce scenario serialization/projection so Pages can display source-derived simulation state.
4. Define explicit logistics orders and deterministic step/traffic semantics.
5. Add transport modes, economy, persistence, and strategic engagements in bounded issues.
6. Coordinate map-specific ancient constructors and lore with StoryBuilder without creating a runtime dependency.
