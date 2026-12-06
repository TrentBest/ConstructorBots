# ConstructorBots Domain Discovery

**Status:** Owner-established RTS construction-and-logistics direction · initial headless logistics slice implemented  
**Authority:** ConstructorBots owns the game domain, simulation rules, implementation, tests, and technical claims.

## 01 — What

ConstructorBots is an RTS construction-and-logistics simulation built around customizable, battery-powered vehicles and player-planned constrained track networks. The player designs the material flow that makes expansion possible.

The owner-established logistics chain is:
1. A mining vehicle extracts a load and follows its constrained route from the mine to a resource dump.
2. A transfer vehicle collects cargo from the dump and carries it to a freight interchange.
3. A freight vehicle/train carries cargo along freight tracks to a refinery.
4. The refinery transforms raw resources into refined materials.
5. Refined materials travel onward to a warehouse, where they become available for construction and customization.
6. Players use delivered resources to extend tracks, construct facilities, modify vehicles, and build defensive infrastructure.
7. Routes may cross by occupying different vertical layers. Building an elevated crossing requires a bridge and additional construction resources; the upper route must not become usable before the bridge is complete.

The user's memory of a battery-powered toy moving balls between vehicles is a core design metaphor: resources should be tangible, countable, inspectable, and visibly transferred. This is a planning game about constrained routes, capacity, energy, transfer points, bottlenecks, and infrastructure investment.

This direction extends—not erases—the previously established RTS construction/defense progression: customizable constructors, distributed jobs, specialized tooling, reverse-tower-builder defenses such as turrets/launchers, factories, and war-bot production. Logistics is the enabling system and the first implementation proof.

## 02 — Why this domain is distinct

The network is the player's industrial plan. A mine is useful only when extraction, cargo capacity, battery range, route availability, transfer capacity, processing, and storage form a working chain. Every new facility or shortcut changes the network's throughput and constraints. A bridge is not merely scenery: it is a costly construction project that changes which routes can coexist.

Keep responsibilities distinct:
- ConstructorBots owns logistics, construction, vehicle customization, simulation state, and game rules.
- FSM_COS owns capability composition.
- FSM_Execution remains a general workflow execution authority; it is not the game simulation.
- StoryBuilder owns shared narrative continuity, not game mechanics.
- Rendering, input, audio, networking, and persistence are hosts/projections unless later contracts prove otherwise.

No package or runtime dependency is accepted by analogy or branding.

## 03 — Owner-established game systems

### Logistics network
- Constrained track routes connect facilities and transfer points.
- Vehicles follow routes rather than moving freely without infrastructure constraints.
- Mining, local transfer, and freight transport are distinct roles in the owner's example.
- Resource loads move between vehicles and facilities through explicit handoffs.
- Refinery processing changes resource form; warehouse inventory makes outputs available for later construction.

### Vehicle customization
- Vehicles are battery-powered.
- Players can customize vehicles; loadouts and modules should create meaningful trade-offs in role, tooling, cargo handling, energy, and route capability.
- The exact chassis/module/slot model remains open.

### Vertical infrastructure
- Tracks can cross by using different vertical layers.
- An elevated crossing requires a bridge.
- Bridge construction consumes additional resources and must complete before traffic uses the upper route.
- Exact geometry, clearance, support, and build rules remain open.

### Construction and strategic progression
- Constructors build tracks, bridges, facilities, and defenses.
- World-spread jobs and specialized tools remain part of the broader game.
- The reverse-tower-builder idea includes constructing defenses such as turrets and launchers.
- Later progression includes factories and production of war bots.
- Opponents ultimately use the same simulation rules; only their orders and policies differ.

## 04 — First playable vertical slice: mine to warehouse

Recommended proof: a deterministic, headless, inspectable scenario that completes one resource chain.

- One mine produces a fixture-defined raw resource.
- A mining vehicle has an explicit loadout, battery, cargo capacity, and constrained route to a resource dump.
- The dump has inspectable inventory and transfer rules.
- A second vehicle collects cargo and follows a separate route to a freight interchange.
- A freight vehicle/train carries cargo on freight tracks to a refinery.
- The refinery converts a fixture-defined input into a fixture-defined refined output.
- A final delivery route moves refined cargo to a warehouse.
- Include at least one constrained route-planning choice and one explicit elevated crossing. The bridge consumes fixture-defined materials and remains unavailable to traffic until construction completes.
- Expose commands, route state, vehicle energy, cargo ownership/location, transfers, processing, construction progress, and an inspectable event trace.
- Test route validity, vehicle capability/loadout, cargo capacity, inventory accounting, handoffs, battery/energy limits, refinery conversion, bridge prerequisites/cost/completion, and deterministic replay.

The first tiny fixture may focus on one player's network if a symmetric opponent would obscure the logistics proof. The domain architecture must nevertheless allow both sides to use the same state-transition rules.

Keep quantities, battery capacity/consumption, vehicle speed, cargo limits, recipes, work durations, bridge costs, and track geometry in named scenario fixtures. Do not elevate demo values into universal balance constants.

## 05 — Decisions still open

- Track topology: graph/node/segment model, junction behavior, one-way/two-way track, and route-planning algorithm.
- Route assignment: fixed path, route policy, timetable, or hybrid; route changes and reservations.
- Traffic: occupancy, collision, overtaking, blocking, deadlock, priority, and recovery.
- Energy: battery drain, charging facilities, recharge time, reserve policy, and recovery.
- Cargo: individual resource balls, typed batches, or both; loading/unloading timing and transfer interfaces.
- Vehicles: chassis, module slots, tool compatibility, power draw, cargo handling, speed, durability, and upgrades.
- Facilities: extraction rate, dump capacity, freight interchange throughput, refinery recipes/byproducts, warehouse capacity.
- Bridges: elevation/layer model, clearance, supports, crossing constraints, build prerequisites, and cost.
- Player agency: direct orders versus autonomous route-following and logistics behavior.
- Later systems: threats, defenses, factories, and war-bot production integration.

Do not silently settle these questions with arbitrary global rules. Use the smallest explicit fixture contract, record rationale, and test every chosen behavior.

## 06 — Evidence rules

- **Verified:** built/run/tested against an identified source revision, with exact command and result.
- **Source-checked:** relevant source and tests inspected, but behavior not executed in the stated environment.
- **Conceptual:** proposal, diagram, visual, or fixture that does not prove implementation.
- **Planned / Unverified:** intended work or a claim without evidence.

The current site stations are conceptual visitor aids, not gameplay systems. An initial headless track-segment, vehicle energy/cargo, facility inventory, refinery recipe, bridge-work, and event-trace runtime now exists in `src/ConstructorBots.Simulation/`. Its executable scenario assertions live in `tests/ConstructorBots.Simulation.Tests/`. It is not yet a complete playable world: route finding, traffic/occupancy, charging, role-specific tool enforcement, timed production, 3D rendering, and autonomous opponents remain unimplemented.

## 07 — Next

Strengthen the first headless slice with role/tool eligibility, explicit vertical crossing geometry, route planning, and traffic rules; extend tests with invalid transitions and fixture variations; then visualize actual scenario state on Pages. Keep the proof small enough that every material unit and vehicle movement can be inspected.
