# Implementation / Documentation Matrix

**Status:** Public candidate baseline · RTS construction-simulation direction established · 2026-12-06  
**Documentation/site metadata revision inspected:** `9d609e6a3b727efc255f04ba045db28ded1ea69b` (Pages run #26 validates the earlier site source `3790b6457444f46f5ab9eb9db707374e3d97bf86`; the destination metadata update requires a new artifact build)

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| RTS construction-simulation direction | Owner-established product direction; no runtime source yet | Owner direction recorded in domain issue #1 | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Direction accepted; detailed mechanics remain open |
| World, sides, jobs, resources, constructors | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented |
| Constructor customization and tooling eligibility | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented |
| Worksite construction and progress | None; site stations are conceptual only | None | [Architecture](ARCHITECTURE.md) | Not implemented |
| Threats, damage, defensive structures | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented |
| Factories and combat-bot production | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Long-term direction only |
| Headless simulation / scenario | None | No executable scenario or domain tests | README and domain guides | Not implemented |
| Experience-manifest authoring candidate | No ConstructorBots implementation; neighboring Experiences contracts are not an accepted game dependency | No ConstructorBots consumer test | [Architecture](ARCHITECTURE.md) | Not part of the first game slice; revisit only if a real game use case requires it |
| Public Execution visitor experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Pages run #26 succeeded for exact source `3790b6457444f46f5ab9eb9db707374e3d97bf86`; the subsequent README/governance/docs commits have not yet received a new Pages run | [Experience Brief](EXPERIENCE_BRIEF.md) | Static conceptual orientation/inspector; not a playable RTS |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | [Run #26](https://github.com/TrentBest/ConstructorBots/actions/runs/47700806530) validated and uploaded artifact; deploy and Sith publication-gate jobs skipped on push | [Experience Brief](EXPERIENCE_BRIEF.md) | Exact-head artifact build verified; no deployment |
| Branch policy | `AGENTS.md` and workflow publication gate | Branch inventory at inspection: exactly `development` and `master` | [AGENTS.md](../AGENTS.md) | Sith branch pair currently satisfied |
| Cross-repository runtime integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row identifies source paths and public contracts.
- Every behavior claim links to tests or a reproducible consumer.
- Every test claim identifies command, exact source revision, and result.
- Every visual is classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live public-route verification are separate facts.
- Update this matrix in the same change as meaningful implementation/documentation changes.

## Current site scope

The Execution site is a public orientation and domain-discovery experience. It presents the RTS construction-simulation direction through five conceptual stations: constructor loadout, world job, tooling and dispatch, worksite construction, and defense/expansion. It includes a silent-first responsive entry, keyboard-operable station inspection, reduced-motion styling, skip/replay anchors, the shared Jazz Hands return link, and build provenance.

The Pages workflow validates the static site, StoryBuilder return link, accessibility markers, conceptual labeling, JavaScript syntax, and exact source/run provenance. Run #26 succeeded for development revision `3790b6457444f46f5ab9eb9db707374e3d97bf86`; artifact assembly and upload passed. The deployment and Sith publication-gate jobs were skipped because this was a push, not an explicitly authorized manual deployment.

The site does **not** include a playable RTS simulation, constructor runtime, world jobs, economy, tooling system, defensive structures, factories, war bots, automated domain tests, 3D simulation, or autonomous agents. Browser interaction, responsive behavior, deployment, and live public-route status are not established by the artifact build.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match exact workflow and artifact evidence.
