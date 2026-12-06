# Implementation / Documentation Matrix

**Status:** Public candidate baseline · construction-and-logistics direction established · 2026-12-06

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction-and-logistics direction | Owner-established product direction; no runtime source yet | Owner direction recorded in domain issue #1 | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Direction accepted; detailed mechanics remain open |
| Track network and route planning | None | None | [Architecture](ARCHITECTURE.md) | Not implemented |
| Battery-powered vehicles and customization | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Direction accepted; chassis/modules/energy rules open |
| Cargo, dumps, freight interchange, and transfer | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented |
| Refinery processing and warehouse inventory | None | None | [Architecture](ARCHITECTURE.md) | Not implemented |
| Bridges and elevated route crossings | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Owner-established requirement; geometry/cost rules open |
| Construction jobs, tooling, defenses, factories, war bots | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Broader RTS progression; not implemented |
| Headless logistics simulation / scenario | None | No executable scenario or domain tests | README and domain guides | First slice specified in issue #1; not implemented |
| Experience-manifest authoring candidate | No ConstructorBots implementation; neighboring Experiences contracts are not an accepted game dependency | No ConstructorBots consumer test | [Architecture](ARCHITECTURE.md) | Not part of the first game slice |
| Public Execution visitor experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Static browser-side conceptual station explorer; not simulation evidence | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual orientation; logistics narrative update in progress |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Historical artifact runs exist; verify exact-head run for each new site revision | [Experience Brief](EXPERIENCE_BRIEF.md) | Artifact build and deployment are separate gates |
| Branch policy | `AGENTS.md` and workflow publication gate | Latest inventory: exactly `development` and `master` | [AGENTS.md](../AGENTS.md) | Sith branch pair satisfied at last inspection |
| Cross-repository runtime integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row identifies source paths and public contracts.
- Every behavior claim links to tests or a reproducible consumer.
- Every test claim identifies command, exact source revision, and result.
- Every visual is classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live public-route verification are separate facts.
- Update this matrix in the same change as meaningful implementation/documentation changes.

## Current site scope

The Execution site is a public orientation and domain-discovery experience. It currently presents the RTS construction direction through five conceptual stations. The new product story centers on mine-to-warehouse logistics, customizable battery-powered vehicles, constrained track routes, resource transfers, refining, storage, and bridge crossings. Until site source is updated and a new exact-head artifact is built, the current deployed artifact (if any) must not be assumed to contain this narrative update.

The site does **not** include a playable simulation, track network, route planner, moving vehicles, battery model, cargo economy, refinery, warehouse, bridge construction, constructor runtime, automated domain tests, 3D simulation, or autonomous agents. Browser interaction, deployment, and live public-route status are not established by a source edit alone.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match exact workflow and artifact evidence.
