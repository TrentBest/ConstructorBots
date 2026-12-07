# ConstructorBots Repository Instructions

## Branch policy — mandatory

The permanent branch model is exactly:
- `development` — active source of truth and next candidate.
- `master` — prior released baseline; before the first release it is pre-release scaffolding and may match development.

Work directly on `development`. Clone with `--recurse-submodules` or run `git submodule update --init --recursive` after checkout. Do not create persistent feature, experiment, or handoff branches. Do not merge, replace `master`, delete branches, publish packages, or deploy Pages without explicit owner authorization for that exact action. The owner performs branch deletion.

## Domain and architecture discipline

- ConstructorBots' repository identity is **Execution**; its owner-established domain is an RTS-style construction simulation.
- The game direction is accepted, but detailed mechanics and runtime contracts must be earned through explicit design, implementation, and tests.
- Do not reconstruct or claim an old Unity implementation.
- Keep construction distinct from FSM_COS composition and FSM_Execution's general workflow authority.
- Economy is an owner-directed required financial-domain dependency. It is pinned as a Git submodule at dependencies/TheSingularityWorkshop.Economy, tracking the development branch and a reviewed exact commit. Initialize with `git submodule update --init --recursive`; update deliberately with `git submodule update --remote dependencies/TheSingularityWorkshop.Economy`, review the new SHA, then commit the gitlink. Do not substitute a guessed NuGet version.
- Economy owns fictional currency, ledger balances/receipts/idempotency, and reusable project-finance primitives. ConstructorBots owns game authorization, physical inventory, production, logistics, construction, and fulfilment. Financial settlement must not mint or teleport physical resources.
- Do not add FSM_API, FSM_COS, FSM_Execution, Hermit, Renderer, Visualize, or any other package until a concrete contract and tested consumer demonstrate the need.
- Opponents use the same simulation rules; do not encode side-specific exceptions in core state transitions.
- Keep scenario-specific resource/cost/balance values in explicit fixture/configuration data until game-wide rules are established.
- A constructor is not automatically an unrestricted autonomous agent.

## Documentation is part of the implementation

Follow the current [FSM_COS Workshop Documentation Standard](https://github.com/TrentBest/TheSingularityWorkshop.FSM_COS/blob/development/DOCUMENTATION_STANDARD.md), and re-check it as it evolves.

- Teach substantive guides through What / Why / How / See it / Next.
- Trace implementation claims to source, tests, and exact behavior.
- Classify evidence as Verified, Source-checked, or Conceptual.
- Distinguish implemented, partial, planned, illustrative, and unverified behavior.
- Keep [IMPLEMENTATION_DOCUMENTATION_MATRIX.md](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md) current with every meaningful contract change.
- Prefer one authoritative home for each fact; link to neighboring repositories for concepts they own.

## StoryBuilder and Pages

StoryBuilder owns shared narrative grammar, coordination, and cross-site continuity. ConstructorBots owns its domain, implementation, tests, technical claims, Pages source, and Pages workflow.

- Preserve the Execution identity while evolving its visual language toward a strategic construction world.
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
