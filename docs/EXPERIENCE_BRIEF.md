# ConstructorBots Repository Experience Brief

**Coordination state:** Candidate  
**Experience identity:** Execution / Fabrication Yard  
**Owner:** ConstructorBots  
**Narrative coordinator:** StoryBuilder  
**Repository visibility:** Public  
**Pages state:** Exact-head Pages run [#21](https://github.com/TrentBest/ConstructorBots/actions/runs/47694549010) succeeded for source `939cd61c600679efeb2da44be1d154fa1d194070`; artifact assembled and uploaded. A follow-up source revision `9219b31d5d18327ee486689c0545a61c5dc70ace` is undergoing exact-head validation in [run #22](https://github.com/TrentBest/ConstructorBots/actions/runs/47695522385). The Sith gate and deploy jobs are skipped on ordinary pushes; no deployment performed.  
**Runtime state:** No constructor implementation or automated test suite verified

## 01 — What should a visitor encounter?

A visitor enters a fabrication space where a bounded specification can be followed as it becomes a structured artifact. The Execution identity refers to that bounded construction journey, not a second general workflow executor. The intended experience is about construction responsibilities and inspectable outcomes—not a generic chatbot, workflow dashboard, or dark-themed README.

The Execution identity remains provisional until the first construction vertical slice defines what is actually being built.

The current [site](../site/index.html) is an orientation and discovery experience. Its construction stations are a conceptual model, not an implementation trace or live constructor simulation.

## 02 — Why this visual identity?

StoryBuilder recommends a kinetic fabrication yard: gantries, modular workcells, suspended assemblies, material/part routing, and staged construction bays. This distinguishes ConstructorBots from the Workshop Forge and FSM_COS Assembly Hall.

The visual metaphor must not be mistaken for a 3D renderer, physics simulation, GPU pipeline, or autonomous constructor fleet.

## 03 — How should the visitor explore?

The current page provides:
1. A silent-first Execution threshold with a clear repository identity.
2. A concise distinction between composition, construction, and execution.
3. An interactive five-station conceptual inspection model.
4. A visible evidence/status section that separates confirmed repository facts from unimplemented domain work.
5. A handoff to source, discovery, and StoryBuilder coordination, including the visible 👐 JAZZ HANDS return link to the StoryBuilder Archive and an explicitly non-integrated handoff to MicroBundleRepository for opaque artifact/Experience storage.

The intended future visitor journey remains:
1. Select or inspect a bounded construction request.
2. Inspect declared inputs, constraints, and constructor responsibilities.
3. Follow the actual construction stages.
4. Inspect intermediate artifacts and validation outcomes.
5. Understand the final artifact and what remains outside the system's guarantees.

A deterministic teaching fixture is acceptable if it is driven by real contracts and tests and is labeled accurately.

## 04 — See it in a minute: opening cinematic and interaction

**Current:** a responsive static orientation experience with CSS fabrication-bay artwork and an interactive conceptual station explorer. It is silent-first, has no autoplay audio, provides skip-to-content and replay-introduction controls, keeps station controls keyboard-operable, respects reduced motion, and displays the shared 👐 JAZZ HANDS return link to StoryBuilder. The browser loads the Pages build record on initial page load and displays the exact source revision and workflow run when the artifact is available.

**Not implemented:** a timed cinematic, live construction sequence, 3D scene, runtime-driven artifact, or constructor interaction.

The next iteration should evolve from the first real vertical slice, not invent a visual sequence detached from the domain. If a cinematic is later warranted, retain a purposeful 20–45 second introduction with five beats:
- **Threshold:** enter the fabrication yard.
- **Reveal:** expose the request and its construction subject.
- **Demonstration:** show one real, bounded transformation.
- **Identity:** name ConstructorBots and state its verified responsibility.
- **Invitation:** hand control to the visitor.

The experience must support Skip and Replay, silent-first comprehension, no autoplay audio, reduced motion, keyboard and touch access, responsive layout, and a persistent route to status/evidence. The cinematic is not itself proof of the depicted capability.

## 05 — Evidence, continuity, and next step

The static site source and machine-readable destination declaration live in `site/`. The workflow at `.github/workflows/pages-build.yml` validates the StoryBuilder handshake/accessibility markers, stamps `build.json` and `sourceRevision`, and uploads a GitHub Pages artifact. Its separate manual deployment job calls CiAi's pinned reusable deployer and runs only when an owner dispatches with `deploy: true`; ordinary pushes and manual runs with the default `false` value do not publish.

The repository default branch remains `master`, while the workflow currently exists only on `development`. Manual-dispatch availability is therefore unverified until the workflow is available from the default branch or the default branch is changed. The branch inventory is exactly `development` and `master`. A successful artifact build, dispatch availability, explicit deployment dispatch, any configured GitHub Pages environment approval, and live public-route verification are separate facts. No deployment has been performed.

Suggested narrative handoffs (links only until technical contracts prove more):
- Workshop Forge — artifact/capability vocabulary.
- FSM_COS Assembly Hall — composition of declared capabilities.
- FSM_Execution Operations Deck — execution authority where delegated work is involved.
- A verified consumer / Experience — where a constructed artifact is used.
- StoryBuilder Workshop map — return and discovery.

StoryBuilder owns shared narrative grammar and roster coordination. ConstructorBots owns this experience's implementation, tests, Pages source/workflow, accessibility behavior, and technical claims.

**Publication gate:** build and artifact validation may be prepared and verified. Deployment and public-route verification require their own evidence; deployment remains an explicit owner-controlled action.
