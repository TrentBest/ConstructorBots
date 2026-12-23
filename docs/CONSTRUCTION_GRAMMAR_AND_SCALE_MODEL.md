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
