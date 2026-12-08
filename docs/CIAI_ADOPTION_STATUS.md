# CiAi Adoption Status

**Status: not yet integrated as a ConstructorBots pipeline consumer.**

ConstructorBots currently owns and executes its validation through repository-local GitHub Actions workflows:

- `.github/workflows/simulation.yml` builds the .NET 10 simulation and runs deterministic domain assertions.
- `.github/workflows/pages-build.yml` validates the static Execution experience, runs the deterministic scenario projection, and packages the Pages artifact. Its deployment path is separately gated by explicit workflow input.

These workflows are authoritative for their respective build and artifact operations. Their successful completion is evidence that the native workflows ran; it is **not** evidence that CiAi planned, dispatched, evaluated, or deployed them.

## Current integration boundary

- No CiAi package/runtime dependency is declared by ConstructorBots.
- No ConstructorBots workflow currently invokes a CiAi observer or consumes a CiAi-generated plan.
- No CiAi exact-run evidence packet is currently produced for ConstructorBots.
- No CiAi Pages capability currently generates or validates the ConstructorBots Pages workflow as a consumer.
- StoryBuilder coordination is a separate narrative/experience handoff; it is not CiAi orchestration.

## Correct adoption sequence

1. **Keep native execution authoritative.** Do not replace the simulation or Pages build with a second executor.
2. **Add a separate read-only exact-run observer lane.** It must bind the exact ConstructorBots repository, full source SHA, workflow path, event/ref, run ID and attempt, required job identity, and evidence artifacts. Pin the CiAi observer to a full immutable CiAi commit SHA.
3. **Fail closed.** Missing, ambiguous, non-terminal, incomplete, unsuccessful, untrusted, or mismatched workflow evidence must not be reported as green or become actionable repair input.
4. **Retain provenance.** Store machine-readable and human-readable evidence with the exact source and provider identities. The observer receives read-only permissions and cannot merge, publish, release, deploy, or mutate branches.
5. **Run in shadow mode.** Compare CiAi's evidence verdict with the native workflow outcome on the same exact source revision before claiming adoption.
6. **Adopt CiAi Pages only after the reusable capability exists.** CiAi issue [#91](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/91) tracks the reusable Pages declaration, deterministic plan expansion, workflow adapter, validation, authorization boundary, and provider evidence. The proposed `WithPages()` API is illustrative until implemented and tested. Keep the current native Pages workflow authoritative until shadow parity and an explicitly approved migration.
7. **Coordinate external Experience evidence support.** CiAi issue [#70](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/70) tracks generalization of the exact-run observer for external Experience repositories; issue [#51](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/51) defines the minimal read-only evidence adoption lane.

## Ownership and safety

- ConstructorBots owns simulation, logistics, construction, project state, and its domain assertions.
- CiAi owns pipeline planning, policy/evidence evaluation, and controlled orchestration when an explicit consumer integration is implemented.
- GitHub Actions remains the bounded execution host; GitHub is authoritative for run, job, artifact, and deployment observations.
- StoryBuilder owns shared narrative continuity and cross-experience coordination, not simulation truth or CI orchestration.
- Physics remains authoritative for terrain/world measurements used by corridor feasibility.

No automatic merge, release, NuGet publication, deployment, canonical-branch mutation, or branch deletion is authorized by this document or by a successful validation result.
