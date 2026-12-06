# ConstructorBots Architecture

**Status:** Provisional architecture questions · no implementation verified

This document records boundaries to preserve while the domain is discovered. It is not a claim that the components below already exist.

## 01 — What is the proposed system boundary?

The current working model separates five concerns:

1. **Request/specification:** expresses what should be constructed and the constraints that apply.
2. **Constructor responsibility:** defines one bounded transformation or construction role.
3. **Construction process:** makes the actual steps and intermediate results inspectable.
4. **Artifact and validation:** identifies the output and the evidence supporting its validity.
5. **Host/authority:** owns scheduling, external tools, credentials, approval, and side effects unless a tested contract assigns a narrower responsibility elsewhere.

These are conceptual responsibility areas, not accepted public types.

## 02 — Why keep the boundaries distinct?

Construction is not automatically composition, execution, rendering, or autonomous decision-making.

- FSM_COS owns declared MicroBundle composition and returns a RuntimeAssembly to its host.
- FSM_Execution owns workflow execution authority where applicable.
- ConstructorBots must define the construction contract without duplicating those systems.
- Renderer and Visualize may become relevant to a visitor experience, but an Execution experience does not justify runtime dependencies.
- StoryBuilder owns narrative continuity, not ConstructorBots technical truth.

## 03 — How will architecture be accepted?

A proposed component or dependency must answer:

- Which real use case requires it?
- What exact input/output contract does it add?
- Which repository owns that contract?
- What source-level consumer demonstrates the relationship?
- Which automated test fails if the relationship is broken?
- What lifecycle, failure, and authority boundary does it introduce?

No package dependency is accepted by analogy, branding, or a Pages link.

## 04 — See the current model

The following is a conceptual boundary sketch only:

```text
Request / Specification
          |
          v
  Constructor responsibility
          |
          v
 Inspectable construction steps
          |
          v
 Artifact + validation evidence
          |
          v
 Consumer / host-owned next action
```

It does not assert a scheduler, autonomous fleet, 3D scene, GPU execution, or production artifact pipeline.

## 05 — Next

Use [Domain Discovery](DOMAIN_DISCOVERY.md) to settle the construction subject and first vertical slice. Update this architecture only when source contracts and tests establish the actual system.
