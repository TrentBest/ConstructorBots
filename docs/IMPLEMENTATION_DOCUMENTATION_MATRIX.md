# Implementation / Documentation Matrix

**Status:** Public candidate baseline · initial headless logistics slice source added · 2026-12-06

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction-and-logistics direction | Owner-established product direction; no runtime source yet | Owner direction recorded in domain issue #1 | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Direction accepted; detailed mechanics remain open |
| Track network and constrained route traversal | `TrackNetwork`, `TrackSegment` in `src/ConstructorBots.Simulation/Simulation.cs` | Scenario assertions for connected path traversal, closed bridge, and energy limit | [Architecture](ARCHITECTURE.md) | Initial named-segment traversal implemented; no route-finding algorithm or traffic control |
| Battery-powered vehicles and customization | `Vehicle` in `src/ConstructorBots.Simulation/Simulation.cs` | Scenario assertions for movement energy and capacity failure | [Domain Discovery](DOMAIN_DISCOVERY.md) | Battery and cargo limits implemented; chassis/module/tool customization remains open |
| Cargo, dumps, freight interchange, and transfer | `Inventory`, `Facility`, `Simulation.Load/Unload` | Scenario assertions for mine → dump → interchange → refinery → warehouse handoffs | [Domain Discovery](DOMAIN_DISCOVERY.md) | Typed quantities and co-located transfers implemented |
| Refinery processing and warehouse inventory | `Recipe`, `Simulation.Refine`, `Inventory` | Scenario assertion for input consumption and refined output delivery | [Architecture](ARCHITECTURE.md) | Fixture-defined batch conversion and inventory implemented |
| Bridges and elevated route crossings | `TrackSegment`, `Simulation.BuildBridge` | Scenario assertions for material cost, incomplete closure, completion, and activation | [Domain Discovery](DOMAIN_DISCOVERY.md) | Work-gated bridge segment implemented; spatial geometry/support rules remain open |
| Construction jobs, tooling, defenses, factories, war bots | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Broader RTS progression; not implemented |
| Headless logistics simulation / scenario | `src/ConstructorBots.Simulation/` | Dependency-free executable assertion harness in `tests/ConstructorBots.Simulation.Tests/`; exact-head .NET 10 workflow run [#4](https://github.com/TrentBest/ConstructorBots/actions/runs/47704720940) passed at `9c33245924f965bd3830f134898bc9890aff8861` (build: 0 warnings/errors; assertions: 12 passed) | README and domain guides | Initial deterministic fixture implemented; exact-head CI result pending |
| Experience-manifest authoring candidate | No ConstructorBots implementation; neighboring Experiences contracts are not an accepted game dependency | No ConstructorBots consumer test | [Architecture](ARCHITECTURE.md) | Not part of the first game slice |
| Public Execution visitor experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Five conceptual mine-to-warehouse stations; exact Pages artifact run [#30](https://github.com/TrentBest/ConstructorBots/actions/runs/47703953504) passed at source `a7f6f3a0ed59afecb3a7e9b3d818ea5360945b63` | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual orientation; not simulation evidence; deployment skipped |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Exact-head artifact run [#30](https://github.com/TrentBest/ConstructorBots/actions/runs/47703953504) passed assembly/upload at `a7f6f3a0ed59afecb3a7e9b3d818ea5360945b63` | [Experience Brief](EXPERIENCE_BRIEF.md) | Artifact build passed; deployment remains a separate owner-controlled gate |
| Branch policy | `AGENTS.md` and workflow publication gate | Latest inventory: exactly `development` and `master` | [AGENTS.md](../AGENTS.md) | Sith branch pair satisfied at last inspection |
| Cross-repository runtime integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row identifies source paths and public contracts.
- Every behavior claim links to tests or a reproducible consumer.
- Every test claim identifies command, exact source revision, and result.
- Simulation CI run #4 built the .NET 10 library with 0 warnings and 0 errors, then printed `PASS: 12 logistics, inventory, energy, bridge, and determinism assertions.`
- Every visual is classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live public-route verification are separate facts.
- Update this matrix in the same change as meaningful implementation/documentation changes.

## Current site scope

The Execution site is a public orientation and domain-discovery experience. It now presents the owner-established construction-and-logistics direction through five conceptual mine-to-warehouse stations: extraction, constrained routes and battery, transfer/freight, refining/storage, and bridge-enabled expansion. The evidence cards now disclose the verified headless simulation and exact .NET 10 test run. Exact-head Pages run [#32](https://github.com/TrentBest/ConstructorBots/actions/runs/47704993577) passed artifact assembly/upload at `960976e5b7430e6c7c16bd8112952f3448313b7d`; deployment was skipped. The site remains conceptual and must not be mistaken for a playable simulation.

The site does **not** include a playable simulation or source-backed live visualization. The repository now has a headless track-segment, battery/cargo, facility-transfer, refinery-recipe, and bridge-work runtime plus executable assertions; these are not yet connected to the browser. Route finding, traffic, constructor runtime, 3D simulation, and autonomous agents remain unimplemented. Browser interaction, deployment, and live public-route status are not established by a source edit alone.

## Review checklist

- [x] Initial source and executable scenario harness added; CI execution still pending.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match exact workflow and artifact evidence.
