# Implementation / Documentation Matrix

**Status:** Public candidate baseline · RTS construction domain direction established · 2026-12-06  
**Source revision inspected:** `281f363572b43e6cc7e098254562e0d5b91a4f79` (latest successful Pages artifact source inspected; later development changes require their own exact-head evidence)
**Purpose:** Prevent documentation from getting ahead of implementation or implementation from becoming invisible in the docs.

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction simulation direction | Owner-established RTS construction simulation: modifiable constructor bots, world jobs, tooling, defensive structures, factories, eventual war-bot production | No ConstructorBots domain implementation or tests yet | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | High-level direction accepted; detailed rules and first playable slice open |
| Experience authoring candidate | Experiences.Contracts `ExperienceManifest` v1, `ArtifactIdentity`, `SemanticInteractionRequirement`, `ExperienceManifestResolver`; published JSON Schema/example; MicroBundleRepository `ExperienceArtifact`/`RestExperiencePublisher` transport seam | Experiences manifest/ resolver tests and MicroBundleRepository publisher tests source-checked; both exact-head workflows pending at inspection; no ConstructorBots consumer test | [Domain Discovery](DOMAIN_DISCOVERY.md) | Strong candidate source contract; still requires owner confirmation of canonical bytes/hash and ontology-reference semantics; no dependency accepted |
| World/job/resource/constructor contracts | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md), [Architecture](ARCHITECTURE.md) | Not implemented; domain design open |
| Constructor customization and tooling eligibility | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented |
| Construction process / stages | None; five stations on the site are conceptual and do not represent gameplay implementation | No runtime tests | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual model only |
| Worksites, defensive structures, factories, combat bots | None | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Not implemented; progression direction only |
| Validation and failure semantics | None | None | To be assigned after contract exists | Not implemented |
| Consumer / minimal vertical slice | None | None | README and runnable recipe to be authored after implementation | Not implemented |
| Public Execution experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Static workflow checks cover Jazz Hands/StoryBuilder return, reduced motion, keyboard station controls, conceptual labeling, and provenance record; run #22 passed for source `9219b31d5d18327ee486689c0545a61c5dc70ace`; run #24 passed for source `281f363572b43e6cc7e098254562e0d5b91a4f79` | [Experience Brief](EXPERIENCE_BRIEF.md) | Candidate source updated; exact-head validation pending; browser interaction/responsive behavior not yet browser-tested |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Exact-head run [#22](https://github.com/TrentBest/ConstructorBots/actions/runs/47695522385) succeeded for `9219b31d5d18327ee486689c0545a61c5dc70ace`; newer run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47696151426) succeeded for `281f363572b43e6cc7e098254562e0d5b91a4f79`; build and artifact upload passed; deploy and Sith gate skipped on push | [Experience Brief](EXPERIENCE_BRIEF.md) | Push/PR artifact validation plus manual CiAi deployer + Sith pre-publication gate on development; no deployment; dispatch availability unverified while master is default |
| Cross-repository integration | None | No ConstructorBots consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row must identify source paths and public contracts.
- Every behavior claim must link to relevant tests or a reproducible consumer.
- Every test claim must identify command, exact source revision, and result.
- Every visual must be classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live route verification are separate evidence records.
- Update this matrix in the same change as the implementation/documentation it describes.

## Current site scope

The Execution site is a public orientation and domain-discovery experience. All tracked public-facing identity copy now uses `Execution`; StoryBuilder's roster and destination register use the same identity. It includes:
- a responsive, silent-first entry scene;
- a clear conceptual distinction between composition, construction, and execution;
- a keyboard-operable five-station conceptual inspector;
- reduced-motion styling, skip-to-content, replay-introduction, and the shared Jazz Hands return link to StoryBuilder;
- a build-provenance display that now loads on initial page load in source revision `9219b31d5d18327ee486689c0545a61c5dc70ace`;
- an evidence section that states the current implementation gaps.

It does **not** include a playable RTS simulation, constructor customization runtime, world jobs, economy, defensive structures, factories, war bots, automated domain tests, 3D simulation, or autonomous agents. The workflow stamps exact source/run provenance and uploads a Pages artifact; its separate deployment job calls CiAi's pinned deployer, requires the Sith branch-pair gate, and is gated behind manual dispatch with `deploy: true`. The workflow currently exists only on development while the repository default branch is master, so dispatch availability is not yet verified. No deployment has been performed; no default-branch or master change was made.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match the exact workflow and artifact evidence.
