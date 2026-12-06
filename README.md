# ConstructorBots — Execution

**Status:** Public · Candidate · domain discovery in progress

ConstructorBots is being explored as the Workshop's **Execution**: a domain for discovering how bounded intentions and specifications can become concrete, inspectable, validated artifacts through specialized construction responsibilities.

That role is provisional. The repository began empty by design; no Unity-era implementation is being reconstructed, and no historical behavior is implied.

## 01 — What is ConstructorBots?

The question this repository is setting out to answer is:

**How should a declared intention become a constructed thing whose inputs, constraints, steps, intermediate results, and final validity can all be inspected?**

Execution is a working identity for that investigation—not yet a final product contract.

## 02 — Why explore construction as its own domain?

Composition, execution, and construction are neighboring concerns, but they are not interchangeable:

- The Workshop Forge introduces artifact and capability composition.
- FSM_COS resolves and composes declared MicroBundle capabilities into a `RuntimeAssembly`.
- ConstructorBots is exploring the transformation from a bounded specification into a constructed artifact.
- FSM_Execution remains the execution authority where applicable; ConstructorBots must not silently become a second general-purpose executor.

These are narrative and architectural distinctions to investigate. They do not establish technical dependencies.

A potential artifact handoff is [MicroBundleRepository](https://github.com/TrentBest/TheSingularityWorkshop.MicroBundleRepository), which stores opaque MicroBundle and Experience bytes and exposes a typed Experience publisher. ConstructorBots may use that boundary once its own output format is defined; no technical integration or dependency exists yet.

## 03 — How will the domain be discovered?

The first implementation decision must follow source-backed domain discovery:

1. Define the construction subject and its authoritative inputs.
2. Identify the smallest useful construction vertical slice.
3. Specify constructor responsibilities, constraints, outputs, and failure behavior.
4. Decide whether construction is deterministic, staged, incremental, resumable, or coordinated only when evidence requires it.
5. Implement the smallest real contract and its tests.
6. Expand documentation from the behavior that actually exists.

See [Domain Discovery](docs/DOMAIN_DISCOVERY.md), [Architecture](docs/ARCHITECTURE.md), and the [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md).

## 04 — See it in a minute

**The public Execution experience is available in the [site source](site/index.html).** Its fabrication-bay artwork and five-stage inspection model are explicitly conceptual; they do not demonstrate a constructor runtime.

The Pages workflow validates the static experience, checks the shared 👐 JAZZ HANDS return link to StoryBuilder, stamps exact source/run provenance, and uploads an artifact on development pushes and PRs. A separate manual job calls CiAi's pinned Pages deployer only when explicitly dispatched with `deploy: true` and after the Sith branch-pair publication gate passes. Dispatch availability is not yet verified because the repository's default branch is `master` while the workflow currently exists only on `development`; no deployment has been performed. No runnable construction demo or runtime implementation is verified yet.

## 05 — Choose your next step

- Enter Execution: [site/index.html](site/index.html).
- Help define the domain: [Domain Discovery](docs/DOMAIN_DISCOVERY.md).
- Understand the planned system boundaries: [Architecture](docs/ARCHITECTURE.md).
- See what is implemented and what remains unverified: [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md).
- Review the visitor experience: [Experience Brief](docs/EXPERIENCE_BRIEF.md).
- Explore the potential artifact handoff: [MicroBundleRepository](https://github.com/TrentBest/TheSingularityWorkshop.MicroBundleRepository) (not yet integrated).
- Explore the wider Workshop narrative: [StoryBuilder coordination](https://github.com/TrentBest/StoryBuilder/issues/30).

---

**Evidence rule:** no feature, integration, test result, runtime, renderer, autonomous behavior, or deployment is claimed until its owning implementation and exact-revision evidence support the claim.
