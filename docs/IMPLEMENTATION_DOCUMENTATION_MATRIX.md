# Implementation / Documentation Matrix

**Status:** Public candidate baseline · 2026-12-06  
**Source revision inspected:** `009c5b1b4afd945184dc0b4c244b28e96bd68304` (current ConstructorBots development head; documentation-only discovery alignment)
**Purpose:** Prevent documentation from getting ahead of implementation or implementation from becoming invisible in the docs.

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction subject | Not yet selected | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Open owner/domain decision |
| Experience authoring candidate | Experiences.Contracts `ExperienceManifest` v1, `ArtifactIdentity`, `SemanticInteractionRequirement`, `ExperienceManifestResolver`; published JSON Schema/example; MicroBundleRepository `ExperienceArtifact`/`RestExperiencePublisher` transport seam | Experiences manifest/ resolver tests and MicroBundleRepository publisher tests source-checked; both exact-head workflows pending at inspection; no ConstructorBots consumer test | [Domain Discovery](DOMAIN_DISCOVERY.md) | Strong candidate source contract; still requires owner confirmation of canonical bytes/hash and ontology-reference semantics; no dependency accepted |
| Request/specification contract | None | None | To be assigned after contract exists | Not implemented |
| Constructor contract | None | None | To be assigned after contract exists | Not implemented |
| Construction process / stages | None; five stations on the site are conceptual | No runtime tests | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual model only |
| Intermediate artifacts and output | None | None | To be assigned after contract exists | Not implemented |
| Validation and failure semantics | None | None | To be assigned after contract exists | Not implemented |
| Consumer / minimal vertical slice | None | None | README and runnable recipe to be authored after implementation | Not implemented |
| Public Execution experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Static workflow checks cover Jazz Hands/StoryBuilder return, reduced motion, keyboard station controls, conceptual labeling, and provenance record; run #21 passed on prior source `939cd61c600679efeb2da44be1d154fa1d194070`; run #22 for current source `9219b31d5d18327ee486689c0545a61c5dc70ace` is queued | [Experience Brief](EXPERIENCE_BRIEF.md) | Candidate source updated; exact-head validation pending; browser interaction/responsive behavior not yet browser-tested |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Exact-head run [#21](https://github.com/TrentBest/ConstructorBots/actions/runs/47694549010) succeeded for `939cd61c600679efeb2da44be1d154fa1d194070`; current candidate run [#22](https://github.com/TrentBest/ConstructorBots/actions/runs/47695522385) is queued; build and artifact upload passed on #21; deploy and Sith gate skipped on push | [Experience Brief](EXPERIENCE_BRIEF.md) | Push/PR artifact validation plus manual CiAi deployer + Sith pre-publication gate on development; no deployment; dispatch availability unverified while master is default |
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

It does **not** include a constructor runtime, real construction request, real artifact, automated runtime tests, 3D simulation, or autonomous agents. The workflow stamps exact source/run provenance and uploads a Pages artifact; its separate deployment job calls CiAi's pinned deployer, requires the Sith branch-pair gate, and is gated behind manual dispatch with `deploy: true`. The workflow currently exists only on development while the repository default branch is master, so dispatch availability is not yet verified. No deployment has been performed; no default-branch or master change was made.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match the exact workflow and artifact evidence.
