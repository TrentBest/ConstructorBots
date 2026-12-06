# Implementation / Documentation Matrix

**Status:** Initial baseline · 2026-12-06  
**Source revision:** `ef5fbec2a1f7faeb386086c38af6a2f13a2bf210` (initial development documentation baseline; later matrix updates supersede this snapshot)  
**Purpose:** Prevent documentation from getting ahead of implementation or implementation from becoming invisible in the docs.

| Domain area | Authoritative implementation | Tests / executable evidence | Documentation home | Current status |
|---|---|---|---|---|
| Construction subject | Not yet defined | None | [Domain Discovery](DOMAIN_DISCOVERY.md) | Open question |
| Request/specification contract | None | None | To be assigned after contract exists | Not implemented |
| Constructor contract | None | None | To be assigned after contract exists | Not implemented |
| Construction process / stages | None | None | To be assigned after contract exists | Not implemented |
| Intermediate artifacts and output | None | None | To be assigned after contract exists | Not implemented |
| Validation and failure semantics | None | None | To be assigned after contract exists | Not implemented |
| Consumer / minimal vertical slice | None | None | README and runnable recipe to be authored after implementation | Not implemented |
| Pages experience | None | No Pages workflow or artifact | [Experience Brief](EXPERIENCE_BRIEF.md) | Candidate / not built |
| Cross-repository integration | None | No consumer-backed contract | [Architecture](ARCHITECTURE.md) | No dependencies accepted |

## Evidence rules

- Every implemented row must identify source paths and public contracts.
- Every behavior claim must link to relevant tests or a reproducible consumer.
- Every test claim must identify command, exact source revision, and result.
- Every visual must be classified as conceptual, source-derived, or captured runtime evidence.
- Pages artifact build, deployment authorization, and live route verification are separate evidence records.
- Update this matrix in the same change as the implementation/documentation it describes.

## Review checklist

- [ ] Source and public contracts inspected.
- [ ] Tests cover success, invalid input, boundaries, and failure behavior.
- [ ] README and authoritative guides match the source.
- [ ] Theory and architecture claims are source-backed or clearly conceptual.
- [ ] Examples have exact prerequisites and expected output.
- [ ] Visuals have captions, text equivalents, provenance, and limitations.
- [ ] Pages claims match the exact workflow and artifact evidence.
