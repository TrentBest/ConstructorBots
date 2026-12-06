# ConstructorBots Repository Instructions

## Branch policy — mandatory

The permanent branch model is exactly:

- `development` — active source of truth and next candidate.
- `master` — prior released baseline; before the first release it is pre-release scaffolding and may match development.

Work directly on `development`. Do not create persistent feature, experiment, or handoff branches. Do not merge, replace `master`, delete branches, publish packages, or deploy Pages without explicit owner authorization for that exact action. The owner performs branch deletion.

## Domain and architecture discipline

- ConstructorBots is greenfield. Do not reconstruct or claim an old Unity implementation.
- Treat “Construction Execution” and StoryBuilder's proposed constructor-workforce model as provisional until the owning domain has a source-backed contract.
- Do not invent product types, features, execution authority, autonomous behavior, renderer capability, or integrations to fill a narrative.
- Keep construction distinct from composition and general-purpose execution.
- Do not add FSM_API, FSM_COS, FSM_Execution, Hermit, Renderer, Visualize, or any other package until a concrete contract and tested consumer demonstrate the need.
- Keep host policy, credentials, approval, and execution authority explicit. A constructor is not automatically an autonomous agent.

## Documentation is part of the implementation

Follow the current [FSM_COS Workshop Documentation Standard](https://github.com/TrentBest/TheSingularityWorkshop.FSM_COS/blob/development/DOCUMENTATION_STANDARD.md), and re-check it as it evolves.

- Teach substantive guides through What / Why / How / See it / Next.
- Build modular, domain-specific theory only where the domain warrants it.
- Trace implementation claims to source, tests, and exact behavior.
- Classify evidence as Verified, Source-checked, or Conceptual.
- Distinguish implemented, partial, planned, illustrative, and unverified behavior.
- Keep [IMPLEMENTATION_DOCUMENTATION_MATRIX.md](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md) current with every meaningful contract change.
- Prefer one authoritative home for each fact; link to neighboring repositories for concepts they own.

## StoryBuilder and Pages

StoryBuilder owns shared narrative grammar, coordination, and cross-site continuity. ConstructorBots owns its domain, implementation, tests, technical claims, Pages source, and Pages workflow.

- Follow StoryBuilder's cinematic/navigation contract: skip/replay, silent-first, no autoplay audio, reduced motion, keyboard/touch access, responsive behavior, visible status/evidence, and a route back to the Workshop.
- A narrative link or shared visual metaphor is not technical integration.
- Label conceptual visuals and deterministic fixtures honestly.
- Pages build evidence, deployment authorization, and live public-route verification are separate facts.
- Do not deploy without explicit owner authorization.

## Before changing the system

1. Read [Domain Discovery](docs/DOMAIN_DISCOVERY.md), [Architecture](docs/ARCHITECTURE.md), and the implementation/documentation matrix.
2. Inspect the relevant source and tests before editing or documenting behavior.
3. Check current branch heads and exact-revision CI evidence.
4. Update tests and documentation with the implementation.
5. Report what changed, what was verified, what remains unverified, and any owner decision needed.
