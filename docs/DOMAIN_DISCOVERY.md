# ConstructorBots Domain Discovery

**Status:** Open investigation · Candidate  
**Authority:** ConstructorBots owns the eventual domain contract. StoryBuilder's Execution proposal is narrative guidance, not technical specification.

## 01 — What are we trying to discover?

The current question is whether ConstructorBots should model the transformation of a bounded intention or specification into an inspectable artifact through one or more specialized construction responsibilities.

The repository is intentionally greenfield. There is no legacy implementation to restore and no current source contract to preserve.

## 02 — Why is discovery required?

“Constructor,” “bot,” “builder,” “agent,” “workflow,” and “executor” can describe very different systems. Choosing one prematurely risks building a generic orchestration framework, duplicating FSM_Execution, or binding the repository to an unrelated artifact domain.

The first design must be grounded in the actual thing being constructed and the guarantees its consumers need.

## 03 — Earlier exploratory hypothesis: Building the Builders

An earlier design exploration used the phrase **“Building the Builders.”** It suggested a broader system in which constructors assemble and configure entities, bots may act autonomously, environments may support collaboration and resources, and construction/composition may be recursive.

This is a useful hypothesis to investigate, not an accepted user-approved contract. In particular:
- “Bot” does not automatically imply unrestricted autonomy.
- Recursive composition needs explicit termination, identity, ownership, and validation rules if the domain confirms it.
- Collaboration and resource allocation require concrete domain semantics before they become runtime services.
- The first vertical slice should reveal whether constructors build bots, configure entities, create environments, author Experiences, or operate across more than one of these levels.

## 04 — Discovery questions

### Construction subject
- What kinds of things are constructed: code, MicroBundles, Experience definitions/manifests, application structures, scenes/worlds, data artifacts, physical plans, or another domain?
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

Do not choose a language, package dependency, runtime, renderer, or agent framework merely to make the Execution story tangible. First write a source-backed contract for one small vertical slice.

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

## 06 — Candidate consumer path: Experience artifacts

A concrete neighboring contract has now been source-checked. This is a promising candidate to investigate, not an approved ConstructorBots domain or dependency.

### What exists in the Workshop today

- The MicroBundleRepository Core IExperienceRepository contract stores and retrieves immutable Experience bytes by a complete ExperienceArtifactAddress.
- ExperienceArtifact recomputes SHA-256 from the supplied bytes and rejects content that does not match the declared hash.
- IExperienceCatalog manages the mutable publication pointer separately from immutable artifact storage.
- RestExperienceClient retrieves a publication address and immutable artifact bytes. It does not parse Experience manifests, publish, unpublish, or compose MicroBundles.
- **A typed producer now exists in MicroBundleRepository development:** RestExperiencePublisher accepts the existing ExperienceArtifact and ExperiencePublication contracts, uploads opaque bytes using the existing Workshop publisher-key header, verifies exact artifact readback, moves and verifies the publication pointer, and confirms unpublish without deleting immutable bytes. Its focused tests cover the write lifecycle and fail-closed cases. Source is present at repository head 0e3c2235f55528988776d4ec06e0419d1818a639; exact-head Build/Test, Package, and CiAi Observation were queued when inspected. This is **source-checked, not yet CI-verified**.
- The Local repository mode has filesystem-backed Experience artifact and catalog adapters; the repository's domain map reports host tests for upload → publish → lookup → exact-byte retrieval → unpublish → retained bytes.
- WebPage exposes an IExperience runtime contract with identity, name, version, ontology, MicroBundle IDs, capabilities, sensory systems, and processing groups. It also exposes an ExperienceManifest with Startup, Transitioning, Running, and RequiredCapabilities lists.

### What this does not establish

- The existence of a manifest contract does not yet establish that Experience authoring is the correct first ConstructorBots domain or that ConstructorBots should own any part of the manifest model.
- The manifest's numeric `ExperienceId` is a stable Experience identity; it must not be confused with repository-local storage handles or platform-local FSM_COS runtime slots.
- `ExperienceManifest.ToCanonicalJson()` produces deterministic compact JSON by sorting artifact and requirement collections, but its source documentation explicitly does **not** claim a cross-language canonical-JSON or cryptographic signing standard. The authoritative UTF-8 byte and SHA-256 boundary for a published Experience payload still needs owner confirmation.
- The typed `RestExperiencePublisher` transports an existing `ExperienceArtifact` and `ExperiencePublication`; it does not define the manifest schema, serialization, constructor behavior, or parent-Workshop publication authority.
- `ExperienceManifestResolver` resolves semantic providers and immutable artifact dependency closure without IO, loading executable code, or selecting a host. It is not FSM_COS runtime composition or activation.
- A repository publication pointer is not authorization to publish into the parent Workshop ecosystem. Experiences #77 owns that parent publication authority model.

### Source-checked Experience manifest contract

At Experiences `development` revision `f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf`, the following portable contract already exists:

- [ExperienceManifest.cs](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/src/Contracts/ExperienceManifest.cs) defines schema version 1, stable Experience identity/key/version/title, immutable artifact roots, and semantic interaction requirements.
- [SemanticRequirements.cs](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/src/Contracts/SemanticRequirements.cs) defines artifact identity as bundle ID + exact version + SHA-256, semantic capability requirements, version ranges, provider declarations, dependency descriptors, and deterministic provider/dependency resolution.
- [experience-manifest.schema.json](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/docs/contracts/experience-manifest.schema.json) is the published JSON Schema; [the example](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/docs/contracts/experience-manifest.example.json) demonstrates its shape.
- [ExperienceManifestTests.cs](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/tests/Contracts.Tests/ExperienceManifestTests.cs) covers stable canonical output across input ordering, strict parse/round-trip, unsupported schema versions, invalid hashes, duplicate identities/requirements, invalid identity fields, checked-in example parsing, and unknown-property rejection.
- [ExperienceManifestResolverTests.cs](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/f0702a4b6e2e5bd46f80bc54cde5a7a4507ce2cf/tests/Contracts.Tests/ExperienceManifestResolverTests.cs) covers dependency-first closure, missing required providers, optional requirements, missing artifacts, ambiguous providers, invalid manifests, and input-order independence.
- The source is inspected; the exact-head Experiences Build, Sith, and Pages workflows were queued/pending when checked. These tests are source evidence, not a current CI-pass claim.

### Candidate vertical slice to validate with the owner

A credible first ConstructorBots slice is now narrower and more concrete: take an authoring specification, produce a validated Experiences-owned `ExperienceManifest` v1, and expose its canonical JSON as an inspectable result. A later publisher adapter could turn the owner-approved canonical bytes into the repository's immutable `ExperienceArtifact` and use `RestExperiencePublisher`.

Before implementing that handoff, the Experiences owner must confirm the exact serialized-byte/hash contract, the mapping between authored artifact roots and canonical ontology identities, and how source-manuscript provenance is represented. Do not invent a second manifest, hash policy, or dependency-reference format in ConstructorBots. The first ConstructorBots tests should prove request validation and deterministic manifest production; repository publication remains a separate integration test after the byte contract is authoritative.

This is a candidate to accept or reject—not an approved dependency or product contract. ConstructorBots must not become another FSM_COS composition engine or take over host activation.

**Evidence classification:** Experiences manifest source/schema/tests and MicroBundleRepository publisher source/tests are source-checked; their exact-head CI was pending at last inspection; no ConstructorBots implementation or end-to-end consumer proof.
## 07 — Evidence and next step

Use these labels consistently:

- **Verified:** built/run/tested against an identified source revision, with the exact command and result recorded.
- **Source-checked:** relevant source and tests inspected, but behavior not executed in the stated environment.
- **Conceptual:** a proposal, diagram, scene, fixture, or visual metaphor that does not prove implementation.
- **Planned / Unverified:** intended work or a claim whose evidence has not yet been obtained.

The next domain decision is to confirm or reject Experience authoring as the first construction subject, or name the actual artifact ConstructorBots should construct. Until then, ConstructorBots remains dependency-free and the Execution experience's five stations remain conceptual.
