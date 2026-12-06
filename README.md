# ConstructorBots — The Construction Foundry

**Status:** Candidate · private greenfield repository · domain discovery in progress

ConstructorBots is being explored as the Workshop's **Construction Foundry**: a domain for discovering how bounded intentions and specifications can become concrete, inspectable, validated artifacts through specialized construction responsibilities.

That role is provisional. The repository began empty by design; no Unity-era implementation is being reconstructed, and no historical behavior is implied.

## 01 — What is ConstructorBots?

The question this repository is setting out to answer is:

**How should a declared intention become a constructed thing whose inputs, constraints, steps, intermediate results, and final validity can all be inspected?**

The Construction Foundry is a working identity for that investigation—not yet a final product contract.

## 02 — Why explore construction as its own domain?

Composition, execution, and construction are neighboring concerns, but they are not interchangeable:

- The Workshop Forge introduces artifact and capability composition.
- FSM_COS resolves and composes declared MicroBundle capabilities into a `RuntimeAssembly`.
- ConstructorBots is exploring the transformation from a bounded specification into a constructed artifact.
- FSM_Execution remains the execution authority where applicable; ConstructorBots must not silently become a second general-purpose executor.

These are narrative and architectural distinctions to investigate. They do not establish technical dependencies.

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

**Candidate — no implementation verified.**

There is not yet a runnable construction demo. The first exhibit will be a bounded, reproducible request whose real inputs, construction stages, intermediate artifacts, validation, and final output can be inspected. Until that exists, any Foundry scene or animated assembly is conceptual artwork—not runtime evidence.

## 05 — Choose your next step

- Help define the domain: [Domain Discovery](docs/DOMAIN_DISCOVERY.md).
- Understand the planned system boundaries: [Architecture](docs/ARCHITECTURE.md).
- See what is implemented and what remains unverified: [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md).
- Review the proposed visitor experience: [Experience Brief](docs/EXPERIENCE_BRIEF.md).
- Explore the wider Workshop narrative: [StoryBuilder coordination](https://github.com/TrentBest/StoryBuilder/issues/30).

---

**Evidence rule:** no feature, integration, test result, runtime, renderer, autonomous behavior, or deployment is claimed until its owning implementation and exact-revision evidence support the claim.
