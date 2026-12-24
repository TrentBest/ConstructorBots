# Construction Grammar and Scale Model

## Purpose

ConstructorBots is a construction game, not a conventional building-upgrade game. Its fictional technology descends from a humble modular construction toy: simple members and distinctive connection patterns that grow into the common construction language of a civilization. The toy-scale system is the beginning of the Golden Age of ConstructionBots.

The commercial toy is a historical/design inspiration, not the product identity. The game should establish its own fictional terminology, appearance, dimensions, and technology history.

## Player construction loop

The player physically assembles a design from available parts:
1. Select a component from a parts bucket or inventory.
2. Grab and hold it.
3. Grab another component with the other hand.
4. Rotate and align compatible connection keypoints.
5. Connect the keypoints, creating an explicit joint in the assembly graph.
6. Release either hand; the connected assembly remains held by the other hand.
7. Continue extending, modifying, inspecting, and testing the assembly.
8. Commit the design when satisfied.

MyVR hand interaction is the primary target: trigger-grab, two-hand manipulation, keypoint alignment, connection, and release. Desktop/browser hosts should provide equivalent development/accessibility interactions without redefining the construction semantics.

A connected assembly is not merely a visual grouping. It has explicit part identities, joint identities, keypoint relationships, transforms, and component properties.

## Construction vocabulary

### Struts

Straight structural members. The starter family includes a short member and a long member with a 1:2 length ratio. A useful initial dimensional reference is approximately 4 ft / 1.22 m and 8 ft / 2.44 m. These are proposed nominal dimensions, not yet a frozen engineering standard.

Struts can be extruded to a selected continuous length within the installed machine's capacity. Changing strut length does not require changing the connection pattern tooling.

### Patterns

Standardized connection nodes, visually recognizable as robust blue manufactured joints. A pattern defines:
- Connection keypoints and their local coordinate frames.
- Compatible member interfaces.
- Permitted orientations and connection relationships.
- Joint family and mechanical properties.
- Manufacturing/tooling identity.

Pattern tooling is installed in fabrication machinery. Producing another pattern family can require a physical tooling/pattern swap. Pattern availability is an actual production constraint.

### Other components

The vocabulary expands to articulated joints, axles, wheels, bearings, pulleys, cables, motors, transmissions, power systems, control systems, panels, and specialized equipment. Components should be added because they support construction and mechanical possibilities, not just to populate a catalog.

## Scale identity

One construction grammar spans explicit scale families:

1. **Toy / handheld / avatar wearable:** original member and pattern technology; hand-assembled and small enough to manipulate directly.
2. **Equipment / vehicle:** larger structural members and joints for forklifts, cranes, bots, and vehicles.
3. **Building / city:** building structures and infrastructure assembled from compatible larger-scale families.
4. **Planetary:** ports, industrial complexes, transportation networks, and major surface infrastructure.
5. **Orbital / space:** stations, ships, and structures whose construction and support requirements make them space-based.

A scale is an explicit design/manufacturing identity, not inferred only from the current geometry's dimensions. A small building and a small vehicle may have similar dimensions but belong to different construction contexts.

Each scale defines member profiles, pattern families, connection tolerances, materials, structural capacity, fabrication tooling, handling limits, and supported assembly processes. Scale transitions preserve the recognizable construction grammar but do not assume that strength or capacity scales linearly with dimensions.

The initial player capability is the toy / handheld scale. Higher scales require the fabrication yard and its equipment to be expanded. The player may need to change installed tooling, add machinery, enlarge handling paths, or construct a new facility.

## Maximum construction envelope

Every assembly is assigned a **maximum construction envelope**: a cube representing the maximum spatial extent that the assembly is permitted to occupy at its current scale.

This is deliberately not an ordinary bounding box around the current occupied geometry. It is a maximum permitted construction envelope. The occupied assembly can be smaller than the cube, but no part may extend beyond it.

Adding a part triggers envelope validation. The envelope is associated with the assembly's explicit scale and construction authorization. Expanding it requires an appropriate scale/fabrication capability rather than an arbitrary editor toggle.

Implementation must explicitly define the envelope's coordinate frame, anchor/centering convention, orientation policy, and whether its dimensions are fixed or selectable within scale limits. These details must not be guessed differently by individual hosts.

## Design commitment and production

A hand-assembled design is a proposal. Committing it requests production or deployment; it does not conjure free components.

Evaluate:
- Required component identities and quantities.
- Available inventory and material stock.
- Installed pattern tooling and strut extrusion capability.
- Assembly scale and maximum construction envelope.
- Handling, lifting, transport, and installation capability.
- Power, operating costs, and recurring resource consumption.
- Structural, mechanical, and functional requirements.
- Whether the player has chosen to fund and operate the result.

If requirements are satisfied, allocate parts and schedule the work. If not, explain the missing capability and viable ways to unblock it, including costs and tradeoffs. The player chooses investments and priorities. Buildings and equipment gain capability by physically adding components, machinery, and infrastructure—not by magic upgrade buttons.

## Starter Fabrication Yard

The first yard is a contained, modest compound that visibly explains the system. Its layout must be derived from the actual starter equipment and material flow, especially the initial extruder configuration.

Required spatial relationships:
- Perimeter, gate, circulation, and working clearances.
- Raw-material intake and processing.
- Extruder input, output, and maintenance access.
- Installed pattern tooling and physical tooling-swap space.
- Finished strut and pattern storage.
- Parts buckets / accessible player inventory.
- Worker handling routes between production and storage.
- Assembly and test space.
- Vehicle arrival, unloading, departure, and return routes.

The starter extruder's dimensions, orientation, input/output direction, handling requirements, storage interfaces, and clearances determine the yard arrangement. The yard should naturally become constrained as new pattern families, larger scales, additional production lines, and larger handling equipment are introduced. Expansion should be a spatial and operational consequence, not merely an upgrade menu.

Workers initially carry completed struts and patterns to storage. Better handling equipment is constructed or acquired as the player expands: forklifts, coordinated forklifts, exoskeletons, reinforced exoskeletons, and larger lifting systems. Length and load limits are distinct constraints.

## Resource intake and processing

The intake center has two inputs and can process any two accepted resource streams concurrently. It supports transient planned routing from processed output to construction sites.

Resource movement is visible and physical: delivery vehicles arrive, unload, depart, and return. Processing reduces, separates, and treats raw material into usable feedstock. Extrusion turns feedstock into struts; pattern tooling produces connection nodes. Finished products are moved to storage and later allocated to committed projects.

## 3D Fabrication Center

A later, separately unlocked 3D Fabrication Center produces custom parts and equipment. It complements, rather than replaces, the standard strut-and-pattern grammar.

It can manufacture custom controls, housings, specialized mechanisms, and player-designed reinforcement components. Complex equipment can be described by recipes or requirement sets, but there should be multiple valid ways to satisfy those requirements.

Example: a submarine is framed from structural members and panels, then fitted with propulsion, power, life support, navigation, control, and payload systems. A player may design a custom reinforcement layer around a missile compartment. That reinforcement is a designed/printed component with requirements and cost, not a mandatory prefab shape.

## Mechanical truth

Construction constrains physical behavior:
- Members and joints have load and failure properties.
- Connection geometry and joint compatibility matter.
- Motors, bearings, wheels, transmissions, power, and controls are actual functional components.
- Multiple motors can be used for torque, redundancy, independent drive, or other configurations; they are not merely a speed upgrade.
- Cranes derive operation from their frames, pivots, lifting mechanisms, cables/pulleys, counterweights, and stability.
- Vehicle performance emerges from its assembled components and physical configuration.

The Physics domain owns physical evaluation. The construction domain supplies the assembly and component properties; renderers do not invent mechanics.

## Rewards and experimentation

Reward participation, iteration, and discovery as well as winning. Failed experiments should still provide experience, knowledge, some recoverable resources, and progress toward discovery. Successful projects provide greater rewards. A player should be encouraged to build an unusual machine, test it, learn why it failed, and try another configuration.

## Architecture boundaries

- Construction domain: parts, profiles, patterns, keypoints, joints, assembly graphs, scale identity, and maximum construction envelopes.
- Inventory / Economy: ownership, quantities, allocation, costs, and operating resources.
- Fabrication: recipes, tooling, material conversion, production capability, and work plans.
- Physics: structural and mechanical evaluation.
- Simulation: deliveries, routing, work orders, production operations, and logistics.
- FSM_API: lifecycle and state transitions.
- FSM_UserIO: semantic interaction contracts.
- Renderer / Visualize: manifestation of domain-owned state and geometry.
- MyVR: primary two-hand assembly experience; other hosts provide equivalent semantics appropriate to their input devices.

## Incremental implementation order

1. Define the construction vocabulary and explicit scale identity.
2. Implement/test keypoint compatibility, joint creation, assembly graph, and maximum construction envelope.
3. Establish starter toy-scale dimensional standards and initial inventory.
4. Design the starter yard from the real extruder, pattern tooling, intake, storage, and handling layout.
5. Specify host-neutral grab / align / connect / release semantics; implement the two-hand MyVR experience.
6. Implement design commitment, inventory allocation, feasibility, costs, and production.
7. Add observable processing, extrusion, pattern manufacture, storage, and worker handling.
8. Add custom 3D fabrication and higher scales after the foundational system works.

## Acceptance direction

A player can assemble an object from available parts, connect compatible keypoints, manipulate the connected rig, and commit the design. The committed design is evaluated against inventory, tooling, scale, envelope, handling, costs, and physical requirements. The starter yard visibly produces and stores the parts it uses. The same construction grammar can ultimately produce a vehicle, a building, a city, a submarine, or an orbital structure without separate magical construction systems.


## Civilization domains and construction progression

The scale progression is grounded in the physical domains through which civilization expands, rather than arbitrary size labels:

1. **Roads and wheels:** terrestrial equipment, wheeled vehicles, and road infrastructure.
2. **Rails and trains:** guided transport, rolling stock, rail networks, yards, and high-capacity freight movement.
3. **Water and ships:** marine vehicles, ports, docks, shipyards, and waterborne infrastructure.
4. **Air and aircraft:** flight-capable vehicles, airfields, lightweight structures, and advanced propulsion.
5. **Space:** spacecraft, orbital stations, orbital shipyards, and large space structures.
6. **Beyond:** future domains and larger construction contexts may be added without replacing the universal construction grammar.

These domains are progression milestones and operating environments, not a rule that every object must be physically larger than the previous one. Their construction demands differ in materials, loads, geometry, manufacturing, logistics, and environmental exposure. The same Struts-and-Patterns language remains recognizable throughout.

## Foundational material families and grades

The initial material economy is deliberately seeded with three families and three grades per family: nine foundational material definitions.

| Family | Civilian grade | Military grade | Heavy-armour grade |
|---|---|---|---|
| Metal | General-purpose structural metal | Higher-performance structural alloy | High-strength, heavily protected structural metal |
| Concrete | General construction mix | Reinforced / high-performance concrete | Specialized high-density / high-protection concrete |
| Plastic | General-purpose polymer | Engineered high-performance polymer | Heavy-duty protective / composite polymer |

These are fictional game material classes, not claims about real-world certified materials. Each grade must have a property profile, not merely a universal quality multiplier. Relevant properties include density, tensile/compressive strength, stiffness, toughness, fatigue, thermal and environmental resistance, corrosion/chemical resistance, manufacturability, cost, and availability. Which properties matter depends on the application.

A higher grade is not automatically superior for every design. Cost, mass, processing requirements, supply scarcity, and the actual operating environment create tradeoffs. A part's capabilities derive from its material grade, profile/geometry, manufacturing process, and connection details. Upgrading a grade requires producing a different material and part; it is never a free UI-level stat promotion.

Keep the nine definitions data-driven and extensible. They are the initial seed, not a hard-coded ceiling. Later material families, treatments, composites, and specialized products can be added through the same material/property/recipe model.

## Starter inventory and structural-joint production

The player lands with **100 starter structural joints**. This is a finite bootstrap reserve intended to let the player begin assembling useful equipment and facilities while learning the production system. It is not an infinite construction allowance and does not imply that the player already knows how to manufacture joints.

Struts and structural joints are deliberately separate production paths:

- **Strut extrusion:** accepted metal feedstock enters an extruder and becomes structural members. The player can select permitted member lengths within installed machine capacity.
- **Structural-joint fabrication:** accepted metal feedstock and installed pattern tooling enter a dedicated joint-fabrication facility. The facility produces a defined batch/product set of compatible structural joints.

The initial design favors a distinct joint-fabrication building rather than hiding this capability as an extruder upgrade. It creates a visible factory, a distinct production process, a meaningful yard-layout requirement, and an ongoing resource dependency. A later integrated or higher-throughput production line may be an alternative technology, but it must remain a real manufacturing capability with explicit inputs and outputs.

The starter 100 joints let the player bootstrap the first yard and its production facilities. The initial progression should require the player to extrude struts, construct or commission the joint-fabrication building using available starter stock, and then secure the inputs needed to keep joint production running. The exact starter inventory of metal feedstock, tooling, and other resources must be balanced so the opening is possible without granting a self-sustaining factory for free.

Every fabrication recipe declares:
- Accepted input material/product identities and grade constraints.
- Input quantities and any operating consumables.
- Required installed tooling and machine capability.
- Output product identity, grade, quantity, and batch size.
- Processing time, energy demand, throughput, waste/by-products, and operating cost where applicable.
- Scale and facility constraints.

A joint-fabrication building cannot produce every pattern merely because it exists. Its installed pattern tooling determines which joint families it can manufacture. Tooling changes, maintenance, power, feedstock, and logistics are operational dependencies. The player must secure the resources to sustain production and can choose which joint families and batches to prioritize.

## Material and product economy boundaries

Keep raw resources, processed feedstocks, material grades, manufactured parts, and installed tooling as distinct identities. For example, delivered ore is not already usable structural metal; processed metal feedstock is not yet a strut or joint; a manufactured joint is not the same thing as the tooling used to manufacture it.

Economy / Inventory owns quantities, ownership, storage, allocation, pricing, and recurring costs. Fabrication owns conversion recipes, machine/tooling requirements, batch production, yield, and waste. Simulation owns deliveries, work orders, routing, and facility operation. Construction owns part definitions and assembly compatibility. Physics evaluates the resulting physical properties. This separation allows the same material economy to serve vehicles, trains, ships, aircraft, bridges, buildings, and later orbital construction.


## Player-built facilities, storage, and production networks

Facilities are constructions, not prefab buttons. The player can select a completed storage yard and physically extend it with the same Struts-and-Patterns grammar used everywhere else. A simple rectangular bin can be built by joining short and long struts into a perimeter, closing the remaining edges, and adding repeated courses upward. The bin's actual dimensions, enclosure, structural support, access, handling interfaces, and operating state determine its capacity and usefulness.

Default industrial storage dimensions should be close to real-world shipping-container proportions. Treat these as explicit game standards with scale/profile variants, not an assumption that every container is identical or that the player is locked to one prefab. A player-created bin can be larger or smaller when its construction, site, and handling systems support it.

### Three storage layers

The initial storage taxonomy has three distinct layers:

1. **Raw resource:** extracted or delivered source material.
2. **Processed resource / feedstock:** material after separation, refining, mixing, or other processing and ready for a downstream manufacturing recipe.
3. **Product:** a defined manufactured or assembled product identity, grade, and batch. A bin at this layer is configured for a particular product set; it is not a catch-all for arbitrary mixed goods.

This three-layer model is an initial organizing principle for storage and production, not three arbitrary capacity upgrades. Inventories remain typed. Compatibility, contamination, grade, capacity, geometry, loading/unloading equipment, and handling limits are explicit. The same pattern can be reused for component stores, assemblies, fuel/energy products, and spare parts.

Storage is physically connected to logistics. A road, rail siding, dock, or other transport interface delivers a typed product to a compatible receiving point. The vehicle arrives, positions, unloads within the facility's handling envelope, and leaves or returns to dispatch. No product teleports from producer to consumer.

## Templates and multi-stage manufacturing

Any completed valid construction can be designated as a reusable template. Templates are editable and versioned. Applying a template to a manufactury does not bypass construction or production: it specifies a repeatable design that the facility must be capable of producing.

Keep these stages distinct:

- **Fabrication** manufactures component parts from feedstocks using machines, tooling, recipes, and energy.
- **Assembly** consumes manufactured parts and creates a repeatable finished assembly as a product.
- **Storage / distribution** receives, stores, and transfers typed products.
- **Deployment** transports the finished product to the site where it is installed or commissioned.

A downstream manufactury may consume a product from an upstream manufactury's output warehouse as one of its declared inputs. Production chains therefore form a graph of facilities, inventories, and transport tasks. Components move through that graph as physical product flows. Vehicles load at a source, deliver and unload at a destination, then return to a dispatch/holding state for another assignment.

Prefer specialized facilities connected by visible transport over monolithic factories. A single building that magically extracts, refines, fabricates, assembles, stores, and distributes everything would erase the logistics and spatial planning that make the world interesting. Integrated lines may be designed later as explicit advanced constructions with real internal equipment and interfaces.

## Physics during construction: held versus released

Hands-held assembly is an explicit authoring/kinematic state. While the player is actively holding and manipulating a connected rig, ordinary world gravity, settling, and collapse do not fight the interaction. This is not a claim that the design is structurally sound; it is a deliberate editing affordance.

When the player releases or sets the assembly down, Physics evaluates it in the world. The assembly may settle, wobble, bend, tip, slide, or collapse before the player requests fabrication or construction. The player sees the physical consequence and can revise the design: add a centered support, shorten a cantilever, brace a frame, widen a base, choose a stronger member, or change material.

The simulation should make the cause legible without requiring engineering terminology. A tall unbraced frame can visibly wobble; a long cantilever can rotate down; a poorly supported structure can tip; an overloaded member or joint can fail. The same tactile modular construction language should be felt at every scale, while actual failure behavior emerges from mass, geometry, material properties, connection behavior, supports, constraints, and load cases.

Connectivity and envelope containment are necessary design checks, not structural certification. Physics owns physical evidence. A released design's failure should be a real simulation result, not a scripted "invalid design" animation or a UI-only penalty. Authoring holds, release transitions, and Physics evaluation must be explicit and deterministic enough to test.

## Vehicle and rail repair facilities

### Wheeled-vehicle repair bay

A starter vehicle repair bay is itself a player-built assembly. Its conceptual starter floor is a four-short-square footprint, with long vertical struts supporting an overhead repair-bot/gantry system. Those dimensions are an initial design motif, not a universal fixed prefab.

A vehicle drives into the bay under its own power. The overhead handling system engages declared structural lift points / an appropriate vehicle axis, lifts and rotates the vehicle for inspection, removes damaged components, installs serviceable replacements, lowers the vehicle, and releases it to drive out. Only after the bay resets can it accept the next vehicle.

The facility's actual floor geometry, entry clearance, overhead reach, lift capacity, rotation envelope, structural capacity, tool compatibility, spare-parts inventory, energy, staffing, and cycle time determine what it can service. The first bay is deliberately limited to a declared wheeled-vehicle class. A vehicle that is too long, wide, tall, heavy, or otherwise incompatible cannot be serviced. That mismatch creates a visible reason to construct the next facility scale rather than silently stretching the existing one.

### Rail repair and turntables

Trains require rail-aligned repair infrastructure, not a stretched wheeled-vehicle garage. Service tracks, pits, gantries, lifting systems, clearances, power, spares, and rail interfaces must be constructed for rolling stock.

A turntable can connect one approach track to N radial service tracks. Its actual dimensions and track layout determine the number of bays that can be reached, the spacing between them, and the maximum vehicle length/turning envelope. Turntable length/diameter constrains what can be rotated; service-track length and repair equipment constrain what can be serviced. The player can add bays, but must extend the physical facility, provide rail connections, and support it with energy, parts, staffing, and logistics.

This establishes a reusable pattern for later shipyards and aircraft maintenance: a vehicle domain has distinct service geometry and equipment, while the same construction grammar and Physics-derived capacity rules remain underneath.

## Population, households, and operational workforce

The player builds the city, housing, workplaces, utilities, and civic services, but does not micromanage every resident or assign every family to a particular tower. Simulation populates the city according to housing capacity and quality, available jobs, wages, services, access, and broader world conditions. Workers have households and support needs; they are not an infinitely available abstract labour counter.

Facilities require appropriate staffing, skills, shifts, maintenance, and support teams. Workforce availability depends on the population and the ecosystem that sustains it. A large military vessel does not become operational merely because its hull is complete: a carrier-scale force needs thousands of sailors and additional aviation, maintenance, medical, logistics, command, and shore-support personnel. The 5,000+ sailor example is a scale signal; exact staffing is class- and role-specific balance data, not a universal hard-coded constant.

Housing, family growth, community services, and workforce development should emerge from a functioning city. If the player expands industry faster than housing, utilities, transport, and services can support it, labour shortages and operating constraints become visible. The player shapes the conditions; the simulation owns the residents' lives.

## Fuel and energy as physical product flows

Fuel and energy must become first-class operating dependencies. Generation, storage, distribution, conversion, and consumption are distinct facilities and product flows. Do not treat energy as a free global boolean or an inexhaustible number attached to the player.

The initial energy model should eventually use three coherent tiers/levels of service or product, analogous to the three-grade material seed, but the exact taxonomy and recipes require a dedicated design pass. Facilities declare their energy/fuel demands, operating costs, and supported inputs. Fabrication, transport, repair, housing, and civic systems all depend on reliable supply.

Production continuity therefore depends on resource inflow, typed inventory, storage capacity, energy, tooling, staffing, maintenance, and transport. If an upstream supplier stops, downstream production should slow or stop for an observable reason.

## Cross-domain progression and deliberate capability mismatch

A facility is not upgraded merely because the player has reached a new technology level. Its actual construction and equipment define its service envelope. A vehicle too large for the current repair bay, a locomotive too long for a turntable, or a load too heavy for a handling rig must be rejected by physical capability checks. The player then has a concrete motivation to design, build, and supply a larger facility.

The same idea applies across the domain progression: roads and wheeled vehicles, rail and trains, ships and marine infrastructure, aircraft and airfields, and orbital structures each introduce different handling, environmental, structural, and logistical constraints. The grammar remains familiar; the challenge changes because the world and the equipment impose different physical demands.


## Opening scenario: land, deploy, survey, plan

The initial world is dormant: a quiet, undeveloped frontier with no pre-existing operating campus, busy workers, or running production lines. The player arrives by heavy-lift shuttle. The first processing facility is transported as a payload sized to fit the shuttle's declared heavy-lift envelope, then landed and physically deployed. The facility is the bootstrap foothold; it is not a magically pre-existing industrial city.

Once deployed, the player receives an overview perspective that reveals the nearest raw-resource deposit required by the initial processing chain. The first tutorial teaches infrastructure planning rather than immediate production: select an empty connection cell on the edge of the processing facility and drag toward a compatible receiving edge on the resource.

### Ghosted road route

The default route generator creates a deterministic orthogonal proposal. Starting at the selected facility cell, it extends straight along that cell's axis as far as useful, until it reaches the resource's line on that axis; it then turns 90 degrees onto the perpendicular axis and continues to the selected or first compatible resource edge. The route retains explicit start and receiver cell identities, direction, and geometry. It is a ghost proposal, not constructed road.

The player can select and adjust the ghost route before committing. The route preview should make its geometry and operational tradeoffs legible, including length, turns, speed implications, and required connection/adaptor cells.

Diagonal routing is permitted but is not an unconstrained line-drawing shortcut. A diagonal requires a diagonal adaptor and a receiver, coordinated with the three neighbouring/adjacent cells required by the diagonal connection topology. The implementation must encode and validate that 3-cell-to-1 arrangement and its interfaces. A diagonal is preferred to a zig-zag when the topology is valid because repeated turns prevent vehicles from reaching full speed; route scoring must make that reason visible rather than treating all equal-length paths as equivalent.

The player has two distinct outcomes:
- **Build now:** validate the route against cell topology, terrain/physical constraints, inventory, and construction capability, then create the actual road and consume required resources.
- **Keep as plan:** persist the editable route intent without building road or consuming materials. The player can plan far beyond the currently developed area, return later, adjust the route, and commit it when ready.

Planning ahead is a central strategic skill. The strongest player anticipates future resource chains, reserves useful facility interfaces, and builds adaptable infrastructure. Creative construction and logistics design—not simply reaction speed—should decide who succeeds.

The first vertical slice should remain deliberately bounded: one landed starter facility, one nearest required resource deposit, one road connection, and one persistent unbuilt plan. ConstructorBots owns route intent, cell compatibility, ghost preview, player edits, and plan/build transitions; Simulation owns resource and logistics truth, route operational costs, and inventory consumption; Physics owns physical constraints/evidence; Renderer/Visualize manifest the shuttle, deployment, overview, cells, and ghost route; FSM_UserIO carries semantic interactions; StoryBuilder owns the canonical opening/tutorial beats. Coordinate with ConstructorBots #29 (bootstrap lander), #25 (transport/production/distribution), #45 (construction grammar), #47 (operational facilities), #49 (opening and route planning), and StoryBuilder #47 (visitor journey).

## Implemented first orthogonal route-ghost proposal

The initial deterministic route proposal now has a small Simulation-owned implementation in
`CorridorRouteGhostPlanner.CreateOrthogonal`. It consumes the exact world snapshot and
two owner-declared endpoint slots; it does not discover or reserve endpoints itself.

- The start must be an available headquarters entrance slot and the target an available
  resource edge slot.
- The proposal extends from the start along its declared cardinal outward axis to the
  target's coordinate on that axis, then makes at most one perpendicular turn to the
  exact target slot. Aligned endpoints produce one straight span without a zero-length bend.
- The existing `CorridorRouteGhost` validates endpoint orientation and axis-aligned,
  nonzero spans. Its segment identities remain scoped to the supplied ghost revision.
- Repeating the same inputs produces the same waypoint geometry and segment identities.

This is a bounded design-intent increment, not the complete opening scenario. It does not
discover the nearest resource, select a first compatible receiving slot, inspect occupied
cells, generate or validate diagonal adaptor topology, calculate distance or speed tradeoffs,
persist a plan, consume inventory, build a road, or establish Physics feasibility. Those
responsibilities remain separate follow-on work under ConstructorBots #49 and the existing
Simulation / Physics ownership boundaries.
