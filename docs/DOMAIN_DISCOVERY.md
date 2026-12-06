# ConstructorBots Domain Discovery

**Status:** Open investigation · Candidate  
**Authority:** ConstructorBots owns the eventual domain contract. StoryBuilder's Construction Foundry proposal is narrative guidance, not technical specification.

## 01 — What are we trying to discover?

The current question is whether ConstructorBots should model the transformation of a bounded intention or specification into an inspectable artifact through one or more specialized construction responsibilities.

The repository is intentionally empty. There is no legacy implementation to restore and no current source contract to preserve.

## 02 — Why is discovery required?

“Constructor,” “bot,” “builder,” “agent,” “workflow,” and “executor” can describe very different systems. Choosing one prematurely risks building a generic orchestration framework, duplicating FSM_Execution, or binding the repository to an unrelated artifact domain.

The first design must be grounded in the actual thing being constructed and the guarantees its consumers need.

## 03 — Earlier exploratory hypothesis: Building the Builders

An earlier design exploration used the phrase **“Building the Builders.”** It suggested a broader system in which constructors assemble and configure entities, bots may act autonomously, environments may support collaboration and resources, and construction/composition may be recursive.

This is a useful hypothesis to investigate, not an accepted user-approved contract. In particular:
- “Bot” does not automatically imply unrestricted autonomy.
- Recursive composition needs explicit termination, identity, ownership, and validation rules if the domain confirms it.
- Collaboration and resource allocation require concrete domain semantics before they become runtime services.
- The first vertical slice should reveal whether constructors build bots, configure entities, create environments, or operate across more than one of these levels.

## 04 — Discovery questions

### Construction subject
- What kinds of things are constructed: code, MicroBundles, application structures, scenes/worlds, data artifacts, physical plans, or another domain?
- What is the smallest meaningful artifact that demonstrates the domain?
- Who requests construction, and who consumes the result?

### Input and authority
- What is the authoritative request/specification format?
- Which fields are required, optional, versioned, or rejected?
- How are constraints, prerequisites, materials, capabilities, and resource limits represented?
- Which decisions are deterministic, and which require policy or human approval?

### Constructor responsibility
- Is a constructor a pure transformer, staged builder, specialist, coordinator, or another abstraction?
- What is its explicit input/output contract?
- Can constructors compose? If so, how are responsibility, ordering, ownership, and failure boundaries represented?
- Is work synchronous, incremental, resumable, or host-scheduled?

### Artifact and validation
- Are outputs immutable artifacts, mutable workspaces, or both?
- How are intermediate artifacts identified and inspected?
- What does validation prove, and what remains the consumer's responsibility?
- How are partial results, cancellation, retries, and failures represented?

### Execution boundary
- Does ConstructorBots perform construction itself or describe construction for a separate host?
- Which host owns scheduling, tools, credentials, external side effects, approval, and execution?
- What is the smallest real use case that proves any proposed dependency?

## 05 — First vertical slice acceptance

Do not choose a language, package dependency, runtime, renderer, or agent framework merely to make the Foundry story tangible. First write a source-backed contract for one small vertical slice.

A first slice is acceptable when it has:

1. A concrete request with validated required inputs.
2. A declared constructor responsibility and bounded constraints.
3. An observable sequence or transformation that is actually implemented.
4. An inspectable output and, where meaningful, intermediate artifacts.
5. Explicit success and failure outcomes.
6. Automated tests for valid, invalid, boundary, and failure cases.
7. A reproducible command or consumer example.
8. Documentation that identifies exact source and test evidence.

The demo may be deterministic and modest. It must be real.

## 06 — Evidence and next step

Use these labels consistently:

- **Verified:** built/run/tested against an identified source revision, with the exact command and result recorded.
- **Source-checked:** relevant source and tests inspected, but behavior not executed in the stated environment.
- **Conceptual:** a proposal, diagram, scene, fixture, or visual metaphor that does not prove implementation.
- **Planned / Unverified:** intended work or a claim whose evidence has not yet been obtained.

The next domain decision is to identify the actual construction subject and the first consumer-facing artifact. Until then, the system remains deliberately dependency-free.
