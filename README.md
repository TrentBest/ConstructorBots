# ConstructorBots — Execution

**Status:** Public · Candidate · initial headless logistics slice implemented; playable presentation not yet available

ConstructorBots is the Workshop's **Execution**: an RTS construction-and-logistics simulation in which players customize battery-powered vehicles, plan constrained transport networks, and move resources from mines through transfer points and freight lines to refineries and warehouses. Players build the tracks, bridges, facilities, and defenses that make industrial expansion possible.

The high-level game direction is owner-established. An initial headless simulation implements named track-segment traversal, battery use, typed cargo and facility inventory, vehicle tool eligibility, recipe conversion, bridge-work gating, and an inspectable event trace. This is a synchronous command-oriented domain core—not yet a per-tick, traffic-aware, or playable world simulation. The browser experience remains conceptual and is not connected to the runtime.

## 01 — The game

**Can you design a logistics network that keeps a growing industrial world supplied?**

A mining vehicle equipped with a mining drill extracts a load and follows its route to a resource dump. A transfer vehicle carries that cargo to a freight interchange. A freight carrier moves it to a refinery; refined materials travel to a warehouse. Those materials fund new vehicles, track, facilities, bridges, and defenses.

Tracks constrain movement. Batteries constrain range. Tool eligibility and cargo capacity constrain work. When routes cross, the upper route needs a bridge—built with additional resources before the bridge-gated segment can be used. Vehicle customization should turn the network into a planning puzzle: choose the right chassis, tools, modules, energy capacity, and cargo handling for each job.

The broader RTS progression includes world construction jobs, specialized tooling, defensive structures (including turrets and launchers), factories, and eventually war-bot production. Logistics is the first system to prove because it supplies the rest.

## 02 — Why is this its own domain?

- The Workshop Forge introduces artifact and capability composition.
- FSM_COS resolves and composes declared MicroBundle capabilities into a RuntimeAssembly.
- ConstructorBots owns construction/logistics simulation: transport networks, vehicles, cargo, facilities, energy, construction, and later economy/defense/industrial progression.
- FSM_Execution remains the general workflow execution authority where applicable; it is not the game simulation.
- StoryBuilder coordinates shared narrative continuity, not game mechanics.

These boundaries do not establish technical dependencies.

## 03 — Current headless proof

The initial simulation and executable harness are in `src/ConstructorBots.Simulation/` and `tests/ConstructorBots.Simulation.Tests/`. The fixture exercises a deterministic mine-to-warehouse chain:

1. A mining vehicle with a MiningDrill and CargoHandling tool extracts a fixture-defined raw resource at a mine.
2. It follows a constrained named-segment route to a resource dump.
3. A transfer vehicle carries cargo to a freight interchange.
4. A freight-role vehicle carries it to a refinery.
5. The refinery converts raw material and a delivery vehicle moves refined output to a warehouse.
6. A bridge-gated segment consumes fixture-defined materials/work and remains closed until construction completes.
7. Movement consumes fixture-defined battery energy; cargo handling checks tool eligibility, co-location, inventory, and capacity.

The current core is synchronous and command-oriented. It does not yet implement autonomous orders, pathfinding, traffic/occupancy, spatial elevation geometry, charging logistics, timed production, or multiplayer. Scenario quantities belong in fixtures, not universal balance constants.

## 04 — See it

The [Execution visitor experience](site/index.html) introduces the game direction through conceptual stations. It is an orientation experience, **not a playable simulation**. The headless core is not yet connected to the site. The visitor experience now uses five responsive, full-viewport screens with direct navigation, reduced-motion transitions, keyboard navigation, and no page-level scrolling. It remains a conceptual orientation, not a playable simulation.

## 05 — Evidence and next

The extended .NET 10 build and all 18 executable assertions passed in exact-source [Actions run #8](https://github.com/TrentBest/ConstructorBots/actions/runs/47719024372) at `e7622580bb3dfff97bf2ae03418deb9ba563b159`. The build completed with 0 warnings and 0 errors. The harness covers the complete mine-to-warehouse chain, tool eligibility, capacity/inventory/energy failures, bridge gating, failure atomicity, and full-scenario replay.

- [Issue #1 — First logistics-network vertical slice](https://github.com/TrentBest/ConstructorBots/issues/1)
- [Issue #2 — Planetary economy and symmetric engagements](https://github.com/TrentBest/ConstructorBots/issues/2)
- [Issue #3 — Ancient constructors and special items](https://github.com/TrentBest/ConstructorBots/issues/3)
- [Issue #4 — Multi-modal freight networks](https://github.com/TrentBest/ConstructorBots/issues/4)
- [StoryBuilder coordination](https://github.com/TrentBest/StoryBuilder/issues/30)
- [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md)

Run the dependency-free scenario harness:

```sh
dotnet run --project tests/ConstructorBots.Simulation.Tests/ConstructorBots.Simulation.Tests.csproj --configuration Release
```

**Evidence rule:** no feature, integration, test result, runtime, renderer, autonomous behavior, or deployment is claimed until its owning implementation and exact-revision evidence support it.
