# Implementation / Documentation Matrix

**Status:** Public candidate baseline · logistics plus persistent design-plan contract added; design tests awaiting exact-head CI · 2026-12-07

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction-and-logistics direction | Owner-established product direction | Issue [#1](https://github.com/TrentBest/ConstructorBots/issues/1) | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Direction accepted; full game mechanics remain open |
| Persistent design intent | `DesignPlan`, `DesignElement`, `DesignConnection`, `DesignPlan.ToJson/FromJson`, `Simulation.Design` in `src/ConstructorBots.Simulation/Simulation.cs` | New harness assertions for arbitrary future archetypes, planned connectivity, footprint conflict retention, JSON round-trip, and invalid port/schema rejection; exact-head run pending | [Architecture](ARCHITECTURE.md), [Domain Discovery](DOMAIN_DISCOVERY.md) | Implemented source contract; placement is independent of constructability; overlaps are reported rather than rejected; not a complete world save or construction system |\n| Track network and constrained traversal | `TrackNode`, `TrackNetwork.FindRoute/ResolveRoute`, `TrackSegment` in `src/ConstructorBots.Simulation/Simulation.cs` | Registered-node placement, layer matching, crossing rejection, bridge gate, minimum-energy route, deterministic tie-break, closed-route exclusion, and movement-energy assertions | [Architecture](ARCHITECTURE.md) | Integer XY coordinates, discrete layers, straight edges, geometric crossing checks, deterministic lowest-energy path planner; no ramps, terrain, traffic, or occupancy |
| Battery vehicles and tools | `Vehicle`, `VehicleTool` | Mining-drill and cargo-handling eligibility; battery and capacity assertions | [Domain Discovery](DOMAIN_DISCOVERY.md) | Basic explicit tool flags implemented; chassis/module customization remains open |
| Cargo, facilities, transfers | `Inventory`, `Facility`, `Simulation.Load/Unload` | Mine → dump → interchange → refinery → warehouse; invalid quantity and stock checks | [Architecture](ARCHITECTURE.md) | Typed quantities, co-location, and prevalidated transfer mutations |
| Refinery processing | `Recipe`, `Simulation.Refine` | Input consumption and refined output delivery | [Architecture](ARCHITECTURE.md) | Fixture-defined synchronous batch conversion |
| Bridge construction gate | `TrackSegment`, `Simulation.BuildBridge`, `TrackNetwork.Add` | Upper-layer crossing must declare bridge; material cost, incomplete closure, completion, and activation | [Domain Discovery](DOMAIN_DISCOVERY.md) | Geometric overpass crossing with a work/material gate; no structural engineering, ramps, or clearance model |
| Economy and multiplayer | None | Issue [#2](https://github.com/TrentBest/ConstructorBots/issues/2) | Domain roadmap | Planned; treasury, market, persistence, and symmetric engagements not implemented |
| Ancient constructors and special items | None | Issue [#3](https://github.com/TrentBest/ConstructorBots/issues/3) and StoryBuilder coordination | Domain roadmap | Planned; no item/modifier or restoration runtime |
| Multi-modal transport | None beyond current generic segment traversal | Issue [#4](https://github.com/TrentBest/ConstructorBots/issues/4) | Domain roadmap | Roads, rail grades, shipping, and air freight not implemented |
| Construction jobs, defenses, factories, war bots | None | No runtime test | [Domain Discovery](DOMAIN_DISCOVERY.md) | Broader RTS progression; not implemented |
| Headless logistics simulation | `src/ConstructorBots.Simulation/` | Executable harness `tests/ConstructorBots.Simulation.Tests/`; Simulation run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47721856822) | README and domain guides | Exact-head run #24 passed at `749ae5e432e8f515c073343409bb675d2647adf5`: .NET 10 build, 0 warnings/errors, 27 assertions; Pages runs the same harness to emit scenario.json |
| Public Execution visitor experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Pages artifact run [#47](https://github.com/TrentBest/ConstructorBots/actions/runs/47720283654) validates the site and generates a source-stamped scenario projection at `a6858b9e1c630e18686b809cbab345322f470c3d` | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual stations plus source-derived read-only scenario snapshot including node coordinates, segment layers, and bridge state; not a playable simulation; topology-aware artifact validated in run #65; subsequent SVG map update awaits Pages validation |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Topology artifact run [#65](https://github.com/TrentBest/ConstructorBots/actions/runs/47721857274); SVG map/route run [#78](https://github.com/TrentBest/ConstructorBots/actions/runs/47722606430) succeeded | [Experience Brief](EXPERIENCE_BRIEF.md) | Run #65 uploaded the source-derived topology artifact; latest SVG-map artifact validation succeeded in run #78; deployment and live route remain separate owner-controlled gates |
| Branch policy | `AGENTS.md` and workflow publication gate | Latest inventory: exactly `development` and `master` | [AGENTS.md](../AGENTS.md) | Pair satisfied at latest inspection |
| Cross-repository runtime integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row identifies source paths and public contracts.
- Every behavior claim links to tests or a reproducible consumer.
- Every test claim identifies command, exact source revision, and result.
- The prior simulation CI run #4 built .NET 10 with 0 warnings/errors and printed `PASS: 12 logistics, inventory, energy, bridge, and determinism assertions.` That result applies only to its exact source SHA, not the later tool/atomicity changes.
- Extended simulation CI run #8 built the .NET 10 library with 0 warnings and 0 errors, then printed `PASS: 18 logistics, inventory, energy, tool-eligibility, bridge, atomicity, and full-replay assertions.` The tested source SHA is `f5dad5cec945fec16f86e9b7b9c841744a20d7fa`. Simulation run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47721856822) passed at exact source `749ae5e432e8f515c073343409bb675d2647adf5`: .NET 10, 0 warnings/errors, 27 assertions including T-junction and collinear-overlap rejection. Pages run [#65](https://github.com/TrentBest/ConstructorBots/actions/runs/47721857274) at the same SHA uploaded the topology-aware artifact with 8 nodes, 5 segments, 25 events, and 2 refined alloy at the warehouse. The later SVG map and planned-route highlight update passed Pages run [#78](https://github.com/TrentBest/ConstructorBots/actions/runs/47722606430) at exact source `55207a1dfc86a504743078bd34e096bb3e13051c`; artifact upload succeeded and deployment was skipped. Simulation run [#27](https://github.com/TrentBest/ConstructorBots/actions/runs/47722519568) passed the 31-assertion route-planning candidate at exact source `dd72aaadf22ef60f8173f44d161f5039c6498b2d` (.NET 10, 0 warnings/errors). The new design-plan assertions are awaiting their own exact-head CI result.
- Every visual is classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live public-route verification are separate facts. The Pages workflow also watches simulation source and tests so its projection rebuilds when authoritative behavior changes.
- Update this matrix in the same change as meaningful implementation/documentation changes.

## Current site scope

The Execution site is a five-screen full-viewport orientation experience. Its station explorer and industrial artwork are conceptual, while a separate read-only scenario panel is generated by running the authoritative .NET harness during Pages build. That JSON projection exposes node coordinates/layers, segment endpoints/layers/energy/bridge state, facility inventories, individual vehicle role/tool/node/energy/cargo state, and the complete event trace with the source SHA; it is not an interactive or real-time simulation. Pages run #65 validated the topology-aware report and uploaded the artifact at `749ae5e432e8f515c073343409bb675d2647adf5`; the SVG map and planned-route highlight passed Pages run #78; deployment was skipped. Deployment remains a separate owner-controlled action.

Construction projects/material realization, construction-bot production, finite physics-derived deposits, depletion/research recovery, road tiers, exclusive road-lane service, autonomous route assignment, traffic/occupancy, ramps, terrain, clearance/support engineering, full vehicle customization, economy, multi-modal transport, persistent planetary simulation, multiplayer, ancient constructors, 3D simulation, and autonomous agents remain unimplemented. Browser interaction, deployment, and live public-route status are not established by a source edit alone.

## Review checklist

- [x] Initial source and executable scenario harness added.
- [x] Extended exact-head CI evidence recorded.
- [x] Tests cover success, invalid input, boundaries, and failure atomicity for the implemented slice.
- [x] README and authoritative guides match current source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [x] Pages claims match exact workflow and artifact evidence.
