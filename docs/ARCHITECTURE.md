# ConstructorBots Architecture

**Status:** Provisional game-domain architecture · no simulation runtime implemented  
**Authority:** ConstructorBots owns the simulation and its domain contracts.

## 01 — What

ConstructorBots is an RTS-style construction simulation centered on customizable constructor bots, world-spread construction jobs, specialized tooling, vulnerable worksites, defensive construction, opposing sides, and eventual industrial/war-bot production.

The architecture must make world state and game rules authoritative. Rendering and input observe and command the simulation; they do not define its truth.

## 02 — Why

The construction loop is the core strategic system. A constructor's loadout determines which jobs it can perform; jobs consume defined resources and time; worksites create assets; threats expose constructors and assets to loss; defenses protect the investment. Opponents must resolve through the same rules.

The repository must not become a generic workflow engine or duplicate neighboring Workshop responsibilities.

## 03 — Candidate domain boundaries

- **World state:** spatial identities, sides, jobs, resources, constructors, worksites, structures, threats, and match status.
- **Constructor:** identity, side, chassis/capabilities, installed tooling, orders, availability, and durability.
- **Job/blueprint:** requirements, prerequisites, costs, expected output, placement constraints, and completion/failure semantics.
- **Worksite:** assigned work, progress, consumed inputs, interruption state, and resulting structure.
- **Defense:** constructed asset with explicit placement, cost, target/protection behavior, and damage rules.
- **Opponent policy:** chooses actions; it does not receive privileged state-transition rules.
- **Simulation step:** deterministic command ordering and state transition contract, to be specified and tested.
- **Projections/hosts:** rendering, UI, input, audio, networking, persistence, and headless evaluation.

These are responsibilities to establish, not current public API names.

## 04 — First architecture slice

Build a deterministic headless scenario with one constructor per side, one tooling-gated job, a small configurable resource budget, one hostile threat, and one defensive structure. Make the scenario values explicit fixture data. Test command validation, eligibility, resource constraints, construction progress, damage/interruption, defense, and terminal outcomes.

Do not implement a full tech tree, large world, network protocol, 3D renderer, factories, or combat roster before the first loop is proven.

## 05 — Neighboring systems

- **FSM_COS:** capability composition; no dependency implied.
- **FSM_Execution:** general workflow execution authority; it is not the game simulation.
- **MicroBundleRepository / Experiences:** potential future artifact/experience handoff only if a real game contract requires it.
- **StoryBuilder:** shared narrative grammar and destination continuity; no runtime dependency.

Add a dependency only when an actual source-level consumer and tests establish the contract and lifecycle.

## 06 — See the conceptual boundary

```text
Player / Opponent Orders
          |
          v
  Command validation
          |
          v
 Authoritative world state
  ├─ constructors + loadouts
  ├─ jobs + worksites
  ├─ resources + structures
  ├─ threats + defense
  └─ match outcome
          |
          v
 Deterministic simulation step
          |
          +--> inspectable state / events
          |
          +--> render, UI, audio, network, headless host
```

This is a conceptual architecture sketch. No simulation implementation or public contracts are present yet.

## 07 — Next

Specify the first scenario's time/order contract, resource model, job requirements, constructor loadout, damage/defense semantics, and outcome. Keep scenario balance configurable. Implement and test the smallest complete loop before expanding the architecture.
