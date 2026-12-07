# Implementation / Documentation Matrix

**Status:** Public candidate baseline · initial headless logistics runtime extended · 2026-12-06

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction-and-logistics direction | Owner-established product direction | Issue [#1](https://github.com/TrentBest/ConstructorBots/issues/1) | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Direction accepted; full game mechanics remain open |
| Track network and constrained traversal | `TrackNetwork`, `TrackSegment` in `src/ConstructorBots.Simulation/Simulation.cs` | Ordered route, disconnected path, closed bridge, and energy assertions | [Architecture](ARCHITECTURE.md) | Named undirected segment traversal; no pathfinding or traffic |
| Battery vehicles and tools | `Vehicle`, `VehicleTool` | Mining-drill and cargo-handling eligibility; battery and capacity assertions | [Domain Discovery](DOMAIN_DISCOVERY.md) | Basic explicit tool flags implemented; chassis/module customization remains open |
| Cargo, facilities, transfers | `Inventory`, `Facility`, `Simulation.Load/Unload` | Mine → dump → interchange → refinery → warehouse; invalid quantity and stock checks | [Architecture](ARCHITECTURE.md) | Typed quantities, co-location, and prevalidated transfer mutations |
| Refinery processing | `Recipe`, `Simulation.Refine` | Input consumption and refined output delivery | [Architecture](ARCHITECTURE.md) | Fixture-defined synchronous batch conversion |
| Bridge construction gate | `TrackSegment`, `Simulation.BuildBridge` | Material cost, incomplete closure, completion, and activation | [Domain Discovery](DOMAIN_DISCOVERY.md) | Work-gated logical segment; no spatial crossing geometry |
| Economy and multiplayer | None | Issue [#2](https://github.com/TrentBest/ConstructorBots/issues/2) | Domain roadmap | Planned; treasury, market, persistence, and symmetric engagements not implemented |
| Ancient constructors and special items | None | Issue [#3](https://github.com/TrentBest/ConstructorBots/issues/3) and StoryBuilder coordination | Domain roadmap | Planned; no item/modifier or restoration runtime |
| Multi-modal transport | None beyond current generic segment traversal | Issue [#4](https://github.com/TrentBest/ConstructorBots/issues/4) | Domain roadmap | Roads, rail grades, shipping, and air freight not implemented |
| Construction jobs, defenses, factories, war bots | None | No runtime test | [Domain Discovery](DOMAIN_DISCOVERY.md) | Broader RTS progression; not implemented |
| Headless logistics simulation | `src/ConstructorBots.Simulation/` | Executable harness `tests/ConstructorBots.Simulation.Tests/`; prior exact-source run [#4](https://github.com/TrentBest/ConstructorBots/actions/runs/47704720940) passed 12 assertions at `9c33245924f965bd3830f134898bc9890aff8861`; extended run [#8](https://github.com/TrentBest/ConstructorBots/actions/runs/47719024372) passed at `e7622580bb3dfff97bf2ae03418deb9ba563b159` with 18 assertions | README and domain guides | Exact-head run #8 passed at `e7622580bb3dfff97bf2ae03418deb9ba563b159`: .NET 10 build 0 warnings/errors; 18 assertions passed; Pages consumes the same harness to emit scenario.json |
| Public Execution visitor experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Pages artifact run [#42](https://github.com/TrentBest/ConstructorBots/actions/runs/47719489255) validates the site and generates a source-stamped scenario projection at `2ab0212085dff1ee9550bc4280887e62982200a6` | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual orientation; not connected to simulation; deployment skipped |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Exact-head artifact run [#32](https://github.com/TrentBest/ConstructorBots/actions/runs/47704993577) | [Experience Brief](EXPERIENCE_BRIEF.md) | Artifact assembly/upload passed; deployment and live route remain separate owner-controlled gates |
| Branch policy | `AGENTS.md` and workflow publication gate | Latest inventory: exactly `development` and `master` | [AGENTS.md](../AGENTS.md) | Pair satisfied at latest inspection |
| Cross-repository runtime integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row identifies source paths and public contracts.
- Every behavior claim links to tests or a reproducible consumer.
- Every test claim identifies command, exact source revision, and result.
- The prior simulation CI run #4 built .NET 10 with 0 warnings/errors and printed `PASS: 12 logistics, inventory, energy, bridge, and determinism assertions.` That result applies only to its exact source SHA, not the later tool/atomicity changes.
- Extended simulation CI run #8 built the .NET 10 library with 0 warnings and 0 errors, then printed `PASS: 18 logistics, inventory, energy, tool-eligibility, bridge, atomicity, and full-replay assertions.` The tested source SHA is `e7622580bb3dfff97bf2ae03418deb9ba563b159`.
- Every visual is classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live public-route verification are separate facts.
- Update this matrix in the same change as meaningful implementation/documentation changes.

## Current site scope

The Execution site is a five-screen full-viewport orientation experience. Its station explorer and industrial artwork are conceptual, while a separate read-only scenario panel is generated by running the authoritative .NET harness during Pages build. That JSON projection exposes final facility inventory, vehicle state, and the complete event trace with the source SHA; it is not an interactive or real-time simulation. Pages run #42 performs the site validation and source-derived projection generation; deployment remains a separate owner-controlled action.

Route finding, traffic, spatial crossing geometry, full vehicle customization, economy, multi-modal transport, persistent planetary bases, multiplayer, ancient constructors, 3D simulation, and autonomous agents remain unimplemented. Browser interaction, deployment, and live public-route status are not established by a source edit alone.

## Review checklist

- [x] Initial source and executable scenario harness added.
- [x] Extended exact-head CI evidence recorded.
- [x] Tests cover success, invalid input, boundaries, and failure atomicity for the implemented slice.
- [ ] README and authoritative guides match current source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match exact workflow and artifact evidence.
