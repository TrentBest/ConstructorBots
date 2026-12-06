# ConstructorBots — Execution

**Status:** Public · Candidate · RTS construction-simulation implementation not yet started

ConstructorBots is the Workshop's **Execution**: an RTS-style construction simulation in which players modify and equip constructor bots, send them to world-spread construction jobs, protect vulnerable constructors and worksites with defensive structures, and expand toward factories and war-bot production.

The high-level game direction is owner-established. Detailed rules and playable implementation are not yet present. This is a greenfield repository; no Unity-era implementation is being reconstructed.

## 01 — What is ConstructorBots?

**How does a player build, equip, dispatch, and defend a constructor workforce as it expands a contested world?**

The strategic loop is construction: constructors turn tooling, resources, and time into world assets; defensive infrastructure protects that investment; opponents pursue the same progression. The owner's “reverse tower builder” metaphor describes constructing defenses such as turrets and launchers. Exact mechanics remain to be specified.

## 02 — Why is construction its own domain?

- The Workshop Forge introduces artifact and capability composition.
- FSM_COS resolves and composes declared MicroBundle capabilities into a `RuntimeAssembly`.
- ConstructorBots owns the construction simulation: constructor customization, job/tooling eligibility, worksite progress, defensive construction, and eventually industrial and combat production.
- FSM_Execution remains the general workflow execution authority where applicable; it is not the game simulation.

These boundaries do not establish technical dependencies.

## 03 — How will the first playable proof work?

The recommended first slice is a deterministic, headless, tiny two-sided scenario:

1. One constructor per side with inspectable loadouts.
2. One tooling-gated world job and explicit scenario resources.
3. Equip, assign, dispatch, and advance worksite construction.
4. One hostile threat and one defensive structure type.
5. Explicit damage, interruption, defense, completion/failure, and terminal outcome.
6. Automated tests proving both sides use the same rules.

Scenario quantities belong in fixture/configuration data, not universal balance constants. See [Domain Discovery](docs/DOMAIN_DISCOVERY.md) and [Architecture](docs/ARCHITECTURE.md).

## 04 — See it

The [Execution visitor experience](site/index.html) introduces the game direction through five conceptual stations: constructor loadout, world job, tooling and dispatch, worksite construction, and defense/expansion. It is an orientation experience, **not a playable simulation**.

The Pages workflow validates and packages the static experience. Run [#26](https://github.com/TrentBest/ConstructorBots/actions/runs/47700806530) succeeded for source `3790b6457444f46f5ab9eb9db707374e3d97bf86`. Artifact build evidence is separate from deployment and live-route verification; no deployment has been performed.

## 05 — Next

- Inspect the [Domain Discovery](docs/DOMAIN_DISCOVERY.md) decisions still open.
- Review the [Architecture](docs/ARCHITECTURE.md) boundaries.
- Check the [Implementation/Documentation Matrix](docs/IMPLEMENTATION_DOCUMENTATION_MATRIX.md) for verified versus conceptual work.
- Explore the [StoryBuilder coordination thread](https://github.com/TrentBest/StoryBuilder/issues/30).

**Evidence rule:** no feature, integration, test result, runtime, renderer, autonomous behavior, or deployment is claimed until its owning implementation and exact-revision evidence support it.
