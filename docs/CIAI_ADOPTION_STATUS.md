# CiAi Adoption Status

**Status: partial, explicit integration.** ConstructorBots now declares the canonical `ciai.repository.v1` manifest and invokes CiAi's reusable repository-contract workflow at immutable source commit `eca7324f38a760d60f3a63ecbe754e96af802a53`. The existing Pages publication handoff remains a separate CiAi reusable workflow pinned to `1f47f5b2a3e806ba0ab70fcc2d5ca53e48bdabdf`. These are two distinct integrations: repository conformance/build evidence and Pages deployment.

## Latest exact-source repository-contract verification — 2026-12-15

At exact `development` candidate `69797c3cfcbf1fc379d70cce8d95f6cb0a4e427b`, CiAi Repository Contract run [#49692676476](https://github.com/TrentBest/ConstructorBots/actions/runs/49692676476) passed manifest identity and canonical serialization, dependency restore, Release build, and the deterministic simulation assertion harness. It referenced the pinned reusable workflow at `eca7324f38a760d60f3a63ecbe754e96af802a53`. Exact-source evidence artifact [16951606475](https://github.com/TrentBest/ConstructorBots/actions/runs/49692676476/artifacts/16951606475) uploaded (2,107 bytes; SHA-256 `f55713f93d823690a40af95294f8d7a2ac862b862eb499f641be57dd5cb1c642`). The optional remote report endpoint is not configured; the evidence remains in the GitHub Actions artifact. This proves the repository-contract candidate check, not formal Participant admission or live autonomous execution.

## Follow-up exact-source validation — 2026-12-16

CiAi [#11](https://github.com/TrentBest/ConstructorBots/actions/runs/49716042169), triggered by the README update at `e12808e3a09cc5abe7d88d95b6e4ac1bc9968153`, completed successfully: immutable-input validation, exact candidate checkout, pinned CiAi tooling, manifest validation, restore, Release build, deterministic repository tests, exact-source evidence creation/upload, bounded report delivery, ADP status, and the build gate all passed. A later README evidence-refresh commit `f1b994e1e673375b14391324c62d1399e15f867f` triggered CiAi [#12](https://github.com/TrentBest/ConstructorBots/actions/runs/49716293018), which also passed all exact-source repository-contract steps. The subsequent README correction triggered CiAi [#13](https://github.com/TrentBest/ConstructorBots/actions/runs/49716588663), queued at the latest inspection. Neither run establishes formal Participant admission, CODE RED, or live autonomous execution.

## Repository contract and ADP candidate status

- `.ciai/repository.json` declares `TrentBest/ConstructorBots`, its direct Economy source dependency, no unsupported badge or relationship claims, zero autonomous repair attempts, and human approval for writes.
- `.github/workflows/ciai-repository-contract.yml` calls `TheSingularityWorkshop.CiAi/.github/workflows/ciai-repository.yml` at immutable CiAi commit `eca7324f38a760d60f3a63ecbe754e96af802a53`; its required `ciai-ref` input uses the identical SHA.
- The reusable contract checks out the exact event candidate SHA, validates the manifest against CiAi's current v1 contract and canonical serialization, restores/builds the simulation assertion project, runs the deterministic harness, and emits a bounded exact-source build-evidence artifact.
- The caller grants only `contents: read`. The contract does not authorize repository writes, repair, merge, publish, release, or deployment.
- This is a repository-contract/conformance integration and an ADP participant candidate. It is **not** proof of live autonomous development, CiAi exact-run observer admission, CODE RED, or a canonical ADP Participant badge. Classification remains pending the CiAi registry/evidence contract and its current admission checks.
- The manifest's `adp` values are conservative declarations only; they do not grant execution authority or enable autonomous repair.

## Current integration boundary

- `.github/workflows/pages-build.yml` calls `TrentBest/TheSingularityWorkshop.CiAi/.github/workflows/deploy-pages.yml@1f47f5b2a3e806ba0ab70fcc2d5ca53e48bdabdf` for the final Pages deployment.
- The reusable workflow delegates to the pinned GitHub `actions/deploy-pages` action. This is a real CiAi-owned deployment handoff, not merely a local job with a CiAi label.
- The simulation build, deterministic assertions, static experience validation, source-derived scenario projection, and Pages artifact packaging remain ConstructorBots-owned GitHub Actions jobs.
- CiAi does not currently generate the ConstructorBots build plan, dispatch the simulation, or independently evaluate its exact-run evidence. The reusable repository-contract workflow is a conformance/build check, not the planned read-only observer/adjudication lane.
- No CiAi exact-run observer evidence packet or CODE RED repair cycle is currently produced for ConstructorBots.
- No CiAi `WithPages()` capability currently generates or validates the ConstructorBots build workflow as a consumer. The reusable deploy workflow is narrower than the planned reusable Pages capability tracked by CiAi issue [#91](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/91).
- StoryBuilder coordination is a separate narrative/experience handoff; it is not CI orchestration.

## Execution and publication contract

1. ConstructorBots remains authoritative for simulation behavior, deterministic domain assertions, source-derived projections, and artifact validation.
2. The Pages workflow checks out the exact candidate SHA, runs the same .NET 10 deterministic harness, and packages the validated artifact.
3. The final deployment is delegated to the CiAi reusable Pages workflow at its immutable SHA above. Do not replace this with an unpinned branch reference.
4. The canonical branch pair remains exactly `development` and `master`; the publication gate checks this before deployment.
5. The existing owner authorization for autonomous GitHub Pages deployment from `development` is limited to this repository's Pages surface and its validated workflow.
6. This does not authorize NuGet/package publication, releases, merges, `master` promotion or mutation, branch deletion, credentials/secrets changes, or other repositories' deployments.

## Next CiAi adoption steps

1. **Keep native execution authoritative.** Do not create a second simulation executor or weaken the repository's domain assertions.
2. **Establish admission evidence.** Pass the pinned repository-contract workflow on the exact candidate SHA and retain its evidence artifact. Complete any additional canonical registry requirements before requesting Participant classification.
3. **Add a separate read-only exact-run observer lane.** It must bind the exact repository, full source SHA, workflow path, event/ref, run ID and attempt, required job identity, and evidence artifacts. Pin the observer to a full immutable CiAi commit SHA.
4. **Fail closed.** Missing, ambiguous, non-terminal, incomplete, unsuccessful, untrusted, or mismatched workflow evidence must not be reported as green or become actionable repair input.
5. **Retain provenance and run in shadow mode.** Compare CiAi's evidence verdict with the native workflow outcome on the same exact source revision before claiming full pipeline adoption.
6. **Adopt the broader CiAi Pages capability only after it exists.** Issue [#91](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/91) tracks reusable Pages declaration, deterministic plan expansion, workflow adapter, validation, authorization boundary, and provider evidence. The proposed `WithPages()` API remains illustrative until implemented and tested.
7. **Coordinate external Experience evidence support.** CiAi issue [#70](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/70) tracks generalization of the exact-run observer for external Experience repositories; issue [#51](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/issues/51) defines the minimal read-only evidence adoption lane.

## Ownership

- ConstructorBots owns simulation, logistics, construction, project state, and domain assertions.
- CiAi owns reusable pipeline capabilities, policy/evidence evaluation, and controlled orchestration when an explicit consumer integration exists.
- GitHub Actions is the bounded execution host; GitHub is authoritative for run, job, artifact, and deployment observations.
- StoryBuilder owns shared narrative continuity and cross-experience coordination, not simulation truth or CI orchestration.
- Physics remains authoritative for terrain/world measurements used by corridor feasibility.
