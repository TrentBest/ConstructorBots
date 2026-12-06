# Implementation / Documentation Matrix

**Status:** Public candidate baseline · 2026-12-06  
**Source revision inspected:** `24a928edb19404b249294d5298809f85c95b61c2`  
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
| Public Foundry experience | `site/index.html`, `site/styles.css`, `site/app.js` | Browser interaction and responsive behavior not yet browser-tested | [Experience Brief](EXPERIENCE_BRIEF.md) | Source committed; successful artifact build not verified |
| Pages artifact workflow | `.github/workflows/pages-build.yml` | Observed Pages run #5 cancelled and run #4 queued; no successful artifact build verified | [Experience Brief](EXPERIENCE_BRIEF.md) | Push builds artifact; manual deploy gate is present on development only; dispatch availability not verified because default branch is master |
| Cross-repository integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row must identify source paths and public contracts.
- Every behavior claim must link to relevant tests or a reproducible consumer.
- Every test claim must identify command, exact source revision, and result.
- Every visual must be classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live route verification are separate evidence records.
- Update this matrix in the same change as the implementation/documentation it describes.

## Current site scope

The Foundry site is a public orientation and domain-discovery experience. It includes:
- a responsive, silent-first entry scene;
- a clear conceptual distinction between composition, construction, and execution;
- a keyboard-operable five-station conceptual inspector;
- reduced-motion styling and a skip-to-content link;
- an evidence section that states the current implementation gaps.

It does **not** include a constructor runtime, real construction request, real artifact, automated runtime tests, 3D simulation, autonomous agents, or a deployment workflow. The workflow uploads a Pages artifact on development pushes. A separate deployment job is gated behind manual workflow dispatch with `deploy: true`. The workflow currently exists only on development while the repository default branch is master, so dispatch availability is not yet verified. No deployment has been performed; no default-branch or master change was made.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match the exact workflow and artifact evidence.
