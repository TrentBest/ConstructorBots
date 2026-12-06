# ConstructorBots Architecture

**Status:** Provisional construction-and-logistics architecture · no simulation runtime implemented  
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

These are responsibilities to establish, not current public API names.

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

## 06 — Conceptual data flow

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

## 07 — Rules that need explicit contracts

- Deterministic step size and command ordering.
- Track topology, route validity, junctions, direction, and layer.
- Occupancy, collision, blocking, deadlock, and traffic resolution.
- Battery drain and charging.
- Cargo loading, unloading, transfer, ownership, and capacity.
- Facility production, processing, throughput, and storage.
- Construction prerequisites, material consumption, work progress, and activation.
- Vehicle customization and capability eligibility.

Do not hide these rules in renderer code or scenario-specific magic numbers.

## 08 — Next

Specify the first fixture's track, vehicle, cargo, battery, facility, recipe, and bridge contracts. Implement and test the smallest complete logistics chain before adding combat, large worlds, networking, or 3D presentation.
