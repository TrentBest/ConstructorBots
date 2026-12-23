# GrammarAi-backed construction authoring contract

**Status:** GrammarAi consumer slice validated on `development` at `df80c99b16fee537aded932d84940d1d69965562`; the ProtocolAi snapshot resolver is now implemented on the current development line. Its exact-source CiAi build and tests have passed, and Linux Simulation assertions have passed. Windows/macOS Simulation and the refreshed Pages browser-acceptance pipeline are still running. This remains a deterministic proposal decoder and validation seam, not yet an LLM adapter or an executable construction workflow.

## Source pin and actual public surface

The inspected GrammarAi development source revision is:

`acb8d103dbd51217a7998353f6dfa0d05c028df6`

Relevant public source files at that revision:

- `GrammarStructureDefinition.cs`
- `GrammarStructureInstance.cs`
- `GrammarStructureProposalCodec.cs`
- `GrammarProtocolReference.cs`
- `GrammarSlotDefinition.cs`
- `GrammarSlotTarget.cs`

The consumer must pin this exact source revision for the first source integration. It must not consume a floating branch or assume the older published NuGet package contains these APIs. NuGet remains frozen.

## What GrammarAi actually validates

The typed structural model supports:

- Grammar-owned node-kind identities and contextual slot identities.
- Versioned structure definitions.
- Node instances and ordered typed relationships.
- Node-to-node relationships.
- External ProtocolAi category/member references through `GrammarProtocolReference`.
- Required/optional/repeated slot cardinality.
- A bounded deterministic JSON proposal codec with explicit wire, definition, and schema versions.
- A host-supplied `IGrammarExternalReferenceResolver` that resolves external references against the exact request catalog/capability snapshot. Only `ResolvedAndExposed` is accepted.

The codec API is:

```csharp
GrammarStructureProposalCodec.Deserialize(
    json,
    selectedDefinition,
    snapshotBoundResolver);
```

It rejects stale definition identity/version, unsupported wire version, malformed tuples, duplicate/unexpected properties, invalid graph relationships, cardinality violations, and unresolved/unexposed external references.

**Important capability gap:** the current structural graph has no arbitrary scalar/property payload. It does not directly carry a span length, clearance, load, material quantity, or coordinate. Do not pretend that these values are part of the GrammarAi graph or encode arbitrary values as invented ProtocolAi symbols.

## Implemented first consumer slice

The repository now pins GrammarAi as a source submodule at `dependencies/GrammarAi`, exact commit `acb8d103dbd51217a7998353f6dfa0d05c028df6`, and ProtocolAi at `dependencies/ProtocolAi`, exact commit `ba3eeda371f43b272d470181ed7268dde749b34c`. Both pins are Git submodule gitlinks, not floating branches and not NuGet dependencies.

The new `integrations/ConstructorBots.GrammarAi` project references that pinned source and defines:

- A versioned bridge graph schema with local GrammarAi node/slot identities for intent, bridge design, spans, supports, structural members, connections, material selections, and evaluation requests.
- A deterministic `ConstructionAuthoringProposal.Decode` boundary that uses the real GrammarAi proposal codec.
- A narrow typed sidecar for span length, deck width, member length, clearance, and uniform load, with explicit SI units, provenance, node-kind binding, finite positive ranges, and duplicate/unknown-field rejection.
- A required request-scoped snapshot identity on every decoded proposal.
- An immutable `ConstructionProtocolSnapshot` adapter over host-supplied ProtocolAi `ProtocolDefinition` instances and an explicit exposed-reference allowlist. It implements GrammarAi's real `IGrammarExternalReferenceResolver` and distinguishes `ResolvedAndExposed`, `UnknownProtocol`, `UnknownSymbol`, and `NotExposed` without allocating vocabulary identities.
- The proposal decoder accepts the request's ProtocolAi snapshot and rejects a snapshot-ID mismatch before decoding; the same resolver is passed into GrammarAi's codec for external-reference validation.

The deterministic Simulation test harness round-trips a bridge graph through GrammarAi and exercises stale schema, unknown node instance, duplicate field, wrong unit, non-finite value, wrong node-kind rejection, plus all four ProtocolAi resolution outcomes and external-reference codec validation.

**Deliberate limits of this slice:** the bridge fixture's production schema still uses grammar-owned structural node/slot IDs and does not yet attach construction material/connection categories to external ProtocolAi slots; the resolver itself is implemented and tested against a separate external-reference fixture. The host must supply the real ProtocolAi definitions and exposed references for each request. The snapshot identity is currently carried as an immutable proposal field and compared to the resolver's ID, not cryptographically authenticated. There is no LLM provider invocation, preview UI, Simulation inventory/cost evaluation, Physics solver call, approval token, or execution path yet. The proposal decoder does not mutate world state.

## Proposed exchange envelope

For the first consumer slice, use two explicitly separated pieces:

1. **GrammarAi graph proposal:** describes intent and relationships using the pinned typed schema and exposed ProtocolAi references.
2. **ConstructorBots typed value sidecar:** carries bounded domain values that GrammarAi does not represent.

The host-owned exchange envelope binds both pieces to one request:

- request/session identity;
- GrammarAi source revision, definition ID/version, and proposal wire version;
- exact ProtocolAi/catalog/capability snapshot identity;
- the GrammarAi proposal payload;
- typed sidecar values keyed by GrammarAi node-instance identity and a ConstructorBots-owned field identity;
- host-generated preview identity and a digest of the full proposal.

The sidecar is not a second grammar or an alternate structural graph. It is a narrow host-owned typed-value channel. Its decoder must reject unknown fields, unknown node-instance IDs, duplicate field entries, invalid types, non-finite numbers, invalid units, out-of-range values, and values not exposed in the request context. Units are explicit; no silent unit inference.

If a future GrammarAi revision adds a typed scalar-value contract, evaluate replacing the sidecar only after a source/API review and compatibility decision. Do not fork or locally extend GrammarAi.

## Initial bridge-authoring schema (proposal)

Use grammar-owned nodes for structural roles, for example:

- ConstructionIntent
- BridgeDesign
- Span
- Support
- Member
- Connection
- MaterialSelection
- EvaluationRequest

Use contextual slots for relationships, for example:

- intent -> design
- design -> span (one or more)
- design -> support (one or more)
- span -> member (one or more)
- member -> connection (one or more)
- member -> material selection (exactly one)
- design -> evaluation request (exactly one)

The actual stable IDs must be allocated and reviewed in the ConstructorBots-owned schema definition. External category IDs and member IDs must come from ProtocolAi's actual catalog; never mint or guess them in this consumer. This schema is a candidate, not yet an approved ID registry.

Typed sidecar fields may initially include span length, deck width, clearance, member length, and requested load case. Each field has an explicit numeric type, SI unit, finite range, and provenance (player-entered, observed context, or model-proposed). A model-proposed value remains untrusted until domain validation and player review.

## Trust and execution pipeline

```text
player request + selected world/catalog snapshot
                    |
                    v
       host builds bounded model context
                    |
                    v
          LLM proposes envelope
                    |
                    v
 GrammarAi decodes and validates graph structure
                    |
                    v
 host resolves ProtocolAi refs against pinned snapshot
                    |
                    v
 host validates typed sidecar and node bindings
                    |
                    v
 ConstructorBots creates an immutable design proposal
                    |
                    v
 Simulation validates scale, envelope, parts, joints,
 inventory, tooling, production, handling and cost
                    |
                    v
 Physics evaluates supported cases or returns unsupported
                    |
                    v
 player reviews preview and explicit consequences
                    |
                    v
 host authorization + explicit confirmation
                    |
                    v
 revalidate current state, then execute permitted command
```

No model output directly mutates Simulation, Physics, inventory, world state, or workflow state. A preview is not a reservation. Approval must recheck the live state and reject stale previews, replay, duplicate submission, or changed inventory/capability.

## Ownership

- **ProtocolAi:** construction vocabulary identities and meanings.
- **GrammarAi:** versioned graph structure and structural validation only.
- **LLM adapter / HeadlessAi or host integration:** provider/model invocation, credentials, prompt context, transport, and response extraction.
- **ConstructorBots:** typed sidecar contract, construction intent semantics, immutable design proposal, domain validation, preview and cost/blocker reporting.
- **Physics:** physical properties, supported evaluation models, evidence and unsupported outcomes.
- **FSM_Execution / FSM_COS / host:** lifecycle, replay, trust, policy, approval, authorization and execution.
- **Renderer / Visualize / MyVR:** present proposals, differences, physical outcomes, and hands-on editing. They do not own another grammar or solver.

## First vertical proof and tests

The first proof is a bridge *proposal*, not autonomous construction:

1. Select a fixed, exposed catalog/capability snapshot.
2. Build the pinned GrammarAi schema and resolver from that snapshot.
3. Submit a natural-language request to an LLM adapter.
4. Decode the exact GrammarAi graph and typed sidecar.
5. Build a ConstructorBots design proposal without mutating the world.
6. Validate it against the current assembly graph, scale, envelope, part/joint catalog, inventory, tooling and cost.
7. Return a readable preview and explicit Physics evidence status.
8. Require player approval and revalidate before any mutation.

Negative tests must cover stale schema/wire versions, unknown or unexposed ProtocolAi references, malformed graph, invalid slot/cardinality/order, duplicate/unknown sidecar fields, invalid units/ranges, mismatched node IDs, wrong scale, envelope violation, unavailable inventory/tooling, unsupported Physics outcomes, duplicate/replayed approval, and live-state changes after preview.

## Explicit non-goals

- No new generic natural-language command language.
- No GrammarAi LLM/provider dependency.
- No invented ProtocolAi identifiers.
- No direct LLM-to-domain mutation.
- No replacement for the existing Construction graph or Physics solver.
- No package publication, NuGet update, release, master write, or third branch.
- No five-host compatibility claim until each host consumes the shared manifest/runtime contracts and has its own acceptance evidence.

## Related work

- [ConstructorBots #45 — construction grammar and scale model](https://github.com/TrentBest/ConstructorBots/issues/45)
- [ConstructorBots #46 — bridge proof](https://github.com/TrentBest/ConstructorBots/issues/46)
- [ConstructorBots #48 — GrammarAi consumer integration](https://github.com/TrentBest/ConstructorBots/issues/48)
- [Physics #88 — structural response evidence](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/88)
- [GrammarAi #20 — ecosystem coordination register](https://github.com/TrentBest/TheSingularityWorkshop.GrammarAi/issues/20)
