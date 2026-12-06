# Implementation / Documentation Matrix

**Status:** Public candidate baseline · 2026-12-06  
**Source revision inspected:** `939cd61c600679efeb2da44be1d154fa1d194070` (latest Execution site candidate)  
**Purpose:** Prevent documentation from getting ahead of implementation or implementation from becoming invisible in the docs.

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction subject | Not yet selected | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Open owner/domain decision |
| Experience authoring candidate | Neighboring contracts only: MicroBundleRepository Experience artifact/catalog interfaces; WebPage IExperience and ExperienceManifest | Neighboring repository source inspected; no ConstructorBots consumer test | [Domain Discovery](DOMAIN_DISCOVERY.md) | Candidate path only; no dependency or schema accepted |
| Request/specification contract | None | None | To be assigned after contract exists | Not implemented |
| Constructor contract | None | None | To be assigned after contract exists | Not implemented |
| Construction process / stages | None; five stations on the site are conceptual | No runtime tests | [Experience Brief](EXPERIENCE_BRIEF.md) | Conceptual model only |
| Intermediate artifacts and output | None | None | To be assigned after contract exists | Not implemented |
| Validation and failure semantics | None | None | To be assigned after contract exists | Not implemented |
| Consumer / minimal vertical slice | None | None | README and runnable recipe to be authored after implementation | Not implemented |
| Public Execution experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Static workflow checks Jazz Hands/StoryBuilder return, reduced motion, keyboard station controls, conceptual labeling, and provenance record; browser interaction/responsive behavior not yet browser-tested | [Experience Brief](EXPERIENCE_BRIEF.md) | Execution site source and artifact validation passed; public route remains unverified |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Exact-head Pages run [#21](https://github.com/TrentBest/ConstructorBots/actions/runs/47694549010) succeeded for `939cd61c600679efeb2da44be1d154fa1d194070`; build and artifact upload passed; deploy and Sith gate were skipped on push | [Experience Brief](EXPERIENCE_BRIEF.md) | Push/PR artifact validation plus manual CiAi deployer + Sith pre-publication gate on development; no deployment; dispatch availability unverified while master is default |
| Cross-repository integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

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
