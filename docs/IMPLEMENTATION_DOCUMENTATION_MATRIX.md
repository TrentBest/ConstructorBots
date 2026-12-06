# Implementation / Documentation Matrix

**Status:** Public candidate baseline · 2026-12-06  
**Source revision inspected:** `23b00384c65a76eeb768609739e49e4bd9a34042` (Execution identity source candidate)  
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
| Public Execution experience | `site/index.html`, `site/styles.css`, `site/app.js`, `site/destination.json` | Static workflow checks Jazz Hands/StoryBuilder return, reduced motion, keyboard station controls, conceptual labeling, and provenance record; browser interaction/responsive behavior not yet browser-tested | [Experience Brief](EXPERIENCE_BRIEF.md) | Execution rename committed; final artifact not yet verified |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Rename-triggered Pages run [#19](https://github.com/TrentBest/ConstructorBots/actions/runs/47694445588) was cancelled; no successful artifact build for the final Execution identity revision is verified | [Experience Brief](EXPERIENCE_BRIEF.md) | Push/PR build plus manual CiAi deploy gate on development; dispatch availability unverified while master is default |
| Cross-repository integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row must identify source paths and public contracts.
- Every behavior claim must link to relevant tests or a reproducible consumer.
- Every test claim must identify command, exact source revision, and result.
- Every visual must be classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live route verification are separate evidence records.
- Update this matrix in the same change as the implementation/documentation it describes.

## Current site scope

The Execution site is a public orientation and domain-discovery experience. The former Foundry label has been removed from the tracked repository guidance, site, destination declaration, and workflow copy; StoryBuilder's roster and destination register now use `Execution`. It includes:
- a responsive, silent-first entry scene;
- a clear conceptual distinction between composition, construction, and execution;
- a keyboard-operable five-station conceptual inspector;
- reduced-motion styling, skip-to-content, replay-introduction, and the shared Jazz Hands return link to StoryBuilder;
- an evidence section that states the current implementation gaps.

It does **not** include a constructor runtime, real construction request, real artifact, automated runtime tests, 3D simulation, or autonomous agents. The workflow stamps exact source/run provenance and uploads a Pages artifact; its separate deployment job calls CiAi's pinned deployer and is gated behind manual dispatch with `deploy: true`. The workflow currently exists only on development while the repository default branch is master, so dispatch availability is not yet verified. No deployment has been performed; no default-branch or master change was made.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match the exact workflow and artifact evidence.
