# ConstructorBots Domain Discovery

**Status:** Owner-established RTS construction-simulation direction · first playable slice in design  
**Authority:** ConstructorBots owns the game domain, simulation rules, implementation, tests, and technical claims.

## 01 — What

ConstructorBots is an RTS-style construction simulation. Players modify and equip constructor bots, assign them to jobs distributed through a world, and protect vulnerable constructors and worksites by building defensive structures. Opponents operate under the same broad construction and defense rules. The envisioned long-term progression reaches factories and production of purpose-built war bots.

This is accepted product direction. It is not a claim that the runtime, mechanics, balance, or playable game already exist.

## 02 — Why this domain is distinct

Construction is the strategic engine of the game: constructors convert resources, tooling, time, and exposure into durable world assets. Defense protects that investment. Industrial production expands what a side can build.

Keep responsibilities distinct:
- ConstructorBots owns simulation state and game rules.
- FSM_COS owns capability composition.
- FSM_Execution remains a general workflow execution authority where a host delegates workflow work.
- StoryBuilder owns shared narrative continuity, not game mechanics.
- Rendering, input, audio, and networking are hosts/projections unless later contracts prove otherwise.

No package or runtime dependency is accepted by analogy or branding.

## 03 — Owner-established progression

1. **Constructor workforce:** acquire, deploy, upgrade, and modify constructor bots.
2. **World jobs:** discover and undertake construction jobs distributed through the environment.
3. **Tooling specialization:** equip constructors with tools/modules required by different job classes.
4. **Defensive construction:** build defenses—owner-named examples include turrets and launchers—to protect constructors and worksites. The owner calls this a “reverse tower builder” capability; exact placement, targeting, and combat rules remain open.
5. **Industrial expansion:** establish factories and production infrastructure.
6. **War production:** eventually manufacture purpose-built combat bots and contest opposing sides.

Candidate loop: `Scout → choose job → prepare/equip constructor → travel/deploy → construct → defend → secure outcome → upgrade/expand`.

The loop is a design hypothesis to validate, not an implemented sequence.

## 04 — First playable vertical slice

Recommended proof: a deterministic, headless, tiny two-sided scenario.

- One constructor per side with inspectable loadouts.
- One world job with explicit tooling/capability requirements.
- A configurable scenario fixture defining starting resources and job/defense costs.
- Equip/modify, assign, dispatch, and progress construction.
- One hostile threat and one defensive structure type.
- Explicit damage, interruption, defense, completion/failure, and terminal outcome.
- Both sides use the same domain resolution rules.
- Automated tests cover accepted/rejected commands, eligibility, resource boundaries, progress, damage, defense, and outcomes.

Keep scenario-specific quantities in fixture/configuration data. Do not accidentally turn first-demo balance values into universal game laws.

## 05 — Decisions still open

- Spatial model: grid, continuous coordinates, graph, or renderer-independent abstraction?
- Time model: fixed tick, event step, or another deterministic contract? What is command ordering?
- Resources: which initial resources, acquisition, costs, scarcity, and transfer rules?
- Constructor model: chassis, slots, capability requirements, upgrade effects, movement, durability, and repair?
- Job/blueprint model: prerequisites, outputs, work units, placement, interruption, resume, abandonment, capture?
- Threat/defense: targeting, range, damage, cooldown, line of sight, and protection semantics?
- Opponent: which decisions are strategic policy versus shared simulation rules?
- Match outcome: what constitutes victory, defeat, stalemate, or scenario completion?
- Player agency: which orders are direct commands and which behaviors are autonomous?

Do not silently settle these questions through arbitrary constants in the first implementation. Record decisions with rationale and tests.

## 06 — Evidence rules

- **Verified:** built/run/tested against an identified source revision, with exact command and result.
- **Source-checked:** relevant source and tests inspected, but behavior not executed in the stated environment.
- **Conceptual:** proposal, diagram, visual, or fixture that does not prove implementation.
- **Planned / Unverified:** intended work or a claim without evidence.

The site’s five stations are conceptual visitor aids, not gameplay systems. No constructor API, simulation runtime, economy, playable world, 3D renderer, networking, factories, or combat roster is verified yet.

## 07 — Next

Define a minimal, explicit scenario contract; implement it headlessly; test both sides against identical rules; provide a reproducible run command; then update the experience from actual simulation state. Keep the first proof small enough that every state transition can be inspected and tested.
