# Road instruction execution boundary

## Purpose

This note records the exact boundary between player-authored road intent and operational mine-road logistics. It is an integration design constraint, not a claim that vehicles currently follow authored corridor geometry.

## Implemented contracts

- `CorridorAlignment` is immutable, revisioned design geometry. It owns ordered waypoint spans and revision-scoped segment identities. Its world reference names the coordinate frame, length unit, elevation datum, vertical-axis convention, and source snapshot.
- `RoadSegmentInstructionSet` binds one complete ordered list of Straight/Curve and signed grade declarations to the exact road-corridor revision and endpoint coordinates.
- `RoadSegmentInstructionExecution` is a deterministic acknowledgement cursor. It returns the current instruction idempotently, advances only when the active segment ID is acknowledged, rejects out-of-order completion, and rejects a mismatched active corridor revision.
- `MineRoadSystem` owns operational mine lanes. A lane has mine and transfer network-node identities, a configured road class and travel duration, an assigned vehicle, and an optional active delivery trip. Assignment checks vehicle staging and mobility compatibility. Beginning a delivery checks tools, load envelope, mine stock, receiver throughput, and destination requirements. Advancing the trip transfers cargo at the receiver and returns the vehicle to the mine endpoint.
- `TrackNetwork` is an existing undirected abstract gameplay topology: each `TrackSegment` joins endpoint node IDs `A` and `B`, with an integer energy cost, layer, and optional bridge-open state. `ResolveRouteTopology` validates an ordered sequence's endpoint continuity without requiring a bridge to be open; `ResolveRoute` additionally requires every segment to be open. This is useful topology evidence, but it does not supply physical distance, a world-snapshot binding, a mapping from authored corridor geometry to edges, or physical traversal evidence.

## The missing join

These are currently separate models; there is no authoritative route-to-lane binding:

1. Corridor endpoint ports and route-ghost endpoint slots are design-side identities. Mine-road lanes refer to mine/transfer facilities and network node IDs. No shared typed endpoint contract currently proves that a selected corridor connects a particular lane's two nodes.
2. Corridor waypoints use a declared world coordinate frame and unit. Mine-road travel uses scenario-authored abstract ticks between endpoint nodes. `TrackNetwork` can validate a caller-supplied ordered edge sequence between node IDs, but no binding maps each authored span to one edge, ties the graph to the corridor's `WorldSnapshotReference`, or establishes physical distance.
3. The instruction cursor accepts caller-supplied completion acknowledgements. The mine-road scheduler advances by ticks and emits endpoint arrival/return events; those events do not prove that any particular geometric segment was traversed.
4. There is no operational reservation/occupancy, obstruction, destroyed-road, safe-stop, reroute, or recovery protocol joining the two models.

Consequently, neither an elapsed tick nor a mine/receiver arrival may be used as evidence to acknowledge a geometric corridor segment. A wrapper that merely forwards those events into the cursor would create a false physical claim.

## Required integration contract before joining them

A future adapter must not infer identity or geometry. It must require and validate:

- A stable route/lane binding that names the exact corridor ID and revision, route identity/revision, lane ID, mine endpoint node, transfer endpoint node, and world snapshot reference.
- An explicit ordered mapping from every authored segment identity to an operational `TrackSegment` identity (or a separately defined geometric traversal primitive). Validate continuity with `TrackNetwork.ResolveRouteTopology` from the declared start node, and separately require operational/open topology where appropriate. Because edges are undirected, reverse travel must be resolved from the opposite endpoint in explicit reverse order; do not silently reuse outbound order.
- A vehicle/task execution identity bound to the commissioned vehicle build and the lane's current assignment. Reassignment, route edits, world-snapshot changes, or lane reconfiguration must invalidate the active binding.
- A completion-evidence contract emitted by the owning traversal system. Evidence must identify the vehicle/task, route and corridor revisions, segment, direction, and authoritative traversal result. Acknowledgements must be idempotent and ordered, and stale or duplicated evidence must not advance a different task.
- Explicit policies for lane occupancy, conflicts, blocked/destroyed spans, stop/yield, retry, return travel, and recovery. Physics must own physical feasibility and collision/traction/stability evidence; ConstructorBots must consume that evidence rather than impersonate it.

## Visitor-experience truth

The current Fabrication Yard can truthfully demonstrate corridor authoring, ordered per-span instructions, revision invalidation, and the acknowledgement cursor as a protocol exhibit. The operational mine-road system can truthfully demonstrate a commissioned vehicle assigned to a lane and a bounded abstract-tick mine-to-receiver delivery cycle. These are two real capabilities, but they are not yet one continuous geometric drive.

StoryBuilder may present them as paired stations or as an engineering handoff with the missing integration boundary clearly stated. Do not animate a vehicle traversing the authored corridor, claim segment-level traversal, or describe the cursor as a live vehicle FSM until the required binding and traversal evidence exist.

## Next implementation sequence

1. Define the typed endpoint and world-snapshot binding between corridor design and mine-road network ownership.
2. Define the route-to-network-edge mapping and validate ordered continuity in both travel directions.
3. Define the vehicle/task identity and evidence protocol, including stale revision and reassignment invalidation.
4. Integrate only with an authoritative traversal source; keep Physics feasibility and Renderer/Visualize telemetry in their owning domains.
5. Add deterministic tests for valid bindings, endpoint mismatch, discontinuity, stale route/world/lane revisions, wrong vehicle/task evidence, duplicate/out-of-order acknowledgements, blocked spans, and return travel.
6. Expose the joined workflow in the Fabrication Yard only after those assertions pass; add Chromium acceptance for the same source-derived behavior.

## Current verification

At exact source `89b54e2f4b91b03bb85c1bcf9fe8ee371472abc`, Simulation [#503](https://github.com/TrentBest/ConstructorBots/actions/runs/49043638163) passed the .NET 10 build and deterministic assertions on Ubuntu 24.04, macOS 15, and Windows 2025. Pages [#785](https://github.com/TrentBest/ConstructorBots/actions/runs/49043638514) passed static experience assembly, deterministic scenario projection, WebAssembly packaging, live Chromium acceptance, and artifact upload. Artifact [16646282738](https://github.com/TrentBest/ConstructorBots/actions/runs/49043638514#artifacts) is 20,810,215 bytes with SHA-256 `1bc9afb56ed51b1f60a84400b6995771fb7a82b72fe67ba351ff03d4de71284b`. The canonical-branch-pair deployment gate and deploy job were skipped; public Pages was not changed.
