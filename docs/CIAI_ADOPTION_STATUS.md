# CiAi Adoption Status

**Status: partial, explicit integration.** ConstructorBots delegates the final GitHub Pages deployment to a CiAi-owned reusable workflow pinned to immutable source commit `1f47f5b2a3e806ba0ab70fcc2d5ca53e48bdabdf`. The simulation build, deterministic assertions, static experience validation, source-derived scenario projection, and Pages artifact packaging remain repository-owned GitHub Actions jobs.

## Current integration boundary

- `.github/workflows/pages-build.yml` calls `TrentBest/TheSingularityWorkshop.CiAi/.github/workflows/deploy-pages.yml@1f47f5b2a3e806ba0ab70fcc2d5ca53e48bdabdf` for the final Pages deployment.
- The reusable workflow delegates to the pinned GitHub `actions/deploy-pages` action. This is a real CiAi-owned deployment handoff, not merely a local job with a CiAi label.
- The build and validation workflow is still authored and executed by ConstructorBots. CiAi does not currently generate its plan, dispatch the simulation, or independently evaluate its exact-run evidence.
- No CiAi exact-run evidence packet is currently produced for ConstructorBots.
- No CiAi `WithPages()` capability currently generates or validates the ConstructorBots build workflow as a consumer. The reusable deploy workflow is narrower than the planned reusable Pages capability tracked by CiAi issue [#91](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/91).
- StoryBuilder coordination is a separate narrative/experience handoff; it is not CI orchestration.

## Execution and publication contract

1. ConstructorBots remains authoritative for simulation behavior, deterministic domain assertions, source-derived projections, and artifact validation.
2. The Pages workflow checks out the exact candidate SHA, runs the same .NET 10 deterministic harness, and packages the validated artifact.
3. The final deployment is delegated to the CiAi reusable workflow at the immutable SHA above. Do not replace this with an unpinned branch reference.
4. The canonical branch pair remains exactly `development` and `master`; the publication gate checks this before deployment.
5. The owner has authorized autonomous GitHub Pages deployment from `development` after successful validation. The workflow may publish the validated artifact without another per-deployment approval. This authorization is limited to this repository's Pages surface.
6. This does not authorize NuGet/package publication, releases, merges, `master` promotion or mutation, branch deletion, credentials/secrets changes, or other repositories' deployments.

## Next CiAi adoption steps

1. **Keep native execution authoritative.** Do not create a second simulation executor or weaken the repository's domain assertions.
2. **Add a separate read-only exact-run observer lane.** It must bind the exact repository, full source SHA, workflow path, event/ref, run ID and attempt, required job identity, and evidence artifacts. Pin the observer to a full immutable CiAi commit SHA.
3. **Fail closed.** Missing, ambiguous, non-terminal, incomplete, unsuccessful, untrusted, or mismatched workflow evidence must not be reported as green or become actionable repair input.
4. **Retain provenance.** Store machine-readable and human-readable evidence with exact source and provider identities. The observer receives read-only permissions and cannot merge, publish, release, deploy, or mutate branches.
5. **Run in shadow mode.** Compare CiAi's evidence verdict with the native workflow outcome on the same exact source revision before claiming full pipeline adoption.
6. **Adopt the broader CiAi Pages capability only after it exists.** Issue [#91](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/91) tracks reusable Pages declaration, deterministic plan expansion, workflow adapter, validation, authorization boundary, and provider evidence. The proposed `WithPages()` API remains illustrative until implemented and tested.
7. **Coordinate external Experience evidence support.** CiAi issue [#70](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/70) tracks generalization of the exact-run observer for external Experience repositories; issue [#51](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/51) defines the minimal read-only evidence adoption lane.

## Ownership

- ConstructorBots owns simulation, logistics, construction, project state, and domain assertions.
- CiAi owns reusable pipeline capabilities, policy/evidence evaluation, and controlled orchestration when an explicit consumer integration exists.
- GitHub Actions is the bounded execution host; GitHub is authoritative for run, job, artifact, and deployment observations.
- StoryBuilder owns shared narrative continuity and cross-experience coordination, not simulation truth or CI orchestration.
- Physics remains authoritative for terrain/world measurements used by corridor feasibility.
