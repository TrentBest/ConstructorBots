# ConstructorBots — Execution

**Status:** Public · Candidate · construction/logistics simulation implementation not yet started

ConstructorBots is the Workshop's **Execution**: an RTS construction-and-logistics simulation in which players customize battery-powered vehicles, plan constrained track networks, and move resources from mines through transfer points and freight lines to refineries and warehouses. Players build the tracks, bridges, facilities, and defenses that make industrial expansion possible.

The high-level game direction is owner-established. Detailed rules and a playable implementation are not yet present. This is a greenfield repository; no Unity-era implementation is being reconstructed.

## 01 — The game

**Can you design a logistics network that keeps a growing industrial world supplied?**

A mining vehicle extracts a load and follows its route to a resource dump. A transfer vehicle carries that cargo to a freight interchange. A freight vehicle/train moves it to a refinery; refined materials travel to a warehouse. Those materials fund new vehicles, track, facilities, bridges, and defenses.

Tracks constrain movement. Batteries constrain range. Cargo capacity and facility throughput constrain flow. When routes cross, the upper route needs a bridge—built with additional resources before it can carry traffic. Vehicle customization turns the network into a planning puzzle: choose the right chassis, tools, modules, energy capacity, and cargo handling for each job.

The broader RTS progression includes world construction jobs, specialized tooling, defensive structures (including turrets and launchers), factories, and eventually war-bot production. Logistics is the first system to prove because it supplies the rest.

## 02 — Why is this its own domain?

- The Workshop Forge introduces artifact and capability composition.
- FSM_COS resolves and composes declared MicroBundle capabilities into a `RuntimeAssembly`.
- ConstructorBots owns the construction/logistics simulation: track networks, vehicles, cargo, facilities, energy, route planning, construction, and later defenses/industrial production.
- FSM_Execution remains the general workflow execution authority where applicable; it is not the game simulation.
- StoryBuilder coordinates shared narrative continuity, not game mechanics.

These boundaries do not establish technical dependencies.

## 03 — The first playable proof

The recommended first slice is a deterministic, headless, inspectable mine-to-warehouse scenario:

1. A mine produces a fixture-defined raw resource.
2. A configured mining vehicle follows constrained tracks to a resource dump.
3. A second vehicle transfers cargo to a freight interchange.
4. A freight vehicle/train carries it to a refinery.
5. The refinery converts raw material and a delivery route moves refined output to a warehouse.
6. At least one route crossing requires an elevated bridge, consumes fixture-defined resources, and remains unavailable until construction completes.
7. Battery use, cargo capacity, route occupancy, inventory, handoffs, processing, and construction are inspectable and tested.

Scenario quantities belong in fixture/configuration data, not universal balance constants. See [Domain Discovery](docs/DOMAIN_DISCOVERY.md) and [Architecture](docs/ARCHITECTURE.md).

## 04 — See it

The [Execution visitor experience](site/index.html) currently introduces the game direction through conceptual stations. It is an orientation experience, **not a playable simulation**. The visitor story now follows route planning, resource transfers, battery-powered vehicle customization, and vertical infrastructure through five conceptual stations.

## 05 — Evidence and next

- Read [Domain Discovery](docs/DOMAIN_DISCOVERY.md) for owner-established direction and open rules.
- Review [Architecture](docs/ARCHITECTURE.md) for provisional boundaries.
- Check the [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md) for verified versus conceptual work.
- Follow [issue #1](https://github.com/TrentBest/ConstructorBots/issues/1) for the first logistics-network vertical slice.
- Explore the [StoryBuilder coordination thread](https://github.com/TrentBest/StoryBuilder/issues/30).

**Evidence rule:** no feature, integration, test result, runtime, renderer, autonomous behavior, or deployment is claimed until its owning implementation and exact-revision evidence support it.
