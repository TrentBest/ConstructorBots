# ConstructorBots Repository Experience Brief

**Coordination state:** Candidate  
**Experience identity:** Execution / Fabrication Yard — RTS Construction Simulation  
**Owner:** ConstructorBots  
**Narrative coordinator:** StoryBuilder  
**Repository visibility:** Public  
**Pages state:** Build-only Pages run [#22](https://github.com/TrentBest/ConstructorBots/actions/runs/47695522385) succeeded for source `9219b31d5d18327ee486689c0545a61c5dc70ace`; newer run [#24](https://github.com/TrentBest/ConstructorBots/actions/runs/47696151426) succeeded for source `281f363572b43e6cc7e098254562e0d5b91a4f79`. Both assemble/upload static artifacts; deploy and Sith publication gates are skipped on ordinary pushes. No deployment performed.  
**Runtime state:** No constructor implementation or automated test suite verified

## 01 — What should a visitor encounter?

A visitor enters a kinetic construction yard in an RTS-style world: constructor bots are upgraded and equipped for jobs, work sites appear across the environment, and defensive structures protect the workforce while opponents expand in parallel. The central promise is an inspectable construction simulation—not a generic chatbot, workflow dashboard, or dark-themed README. Execution remains the repository identity for this construction domain, not a second general workflow executor.

The high-level RTS construction-simulation direction is now owner-established. Detailed rules and the first playable vertical slice remain to be designed, implemented, and tested.

The current [site](../site/index.html) is an orientation and discovery experience. Its construction stations are a conceptual model, not an implementation trace or live constructor simulation.

## 02 — Why this visual identity?

StoryBuilder's fabrication-yard visual language should now evolve into a living strategic world: visible job sites, constructor loadouts, tooling, worksite vulnerability, turret/launcher defense, and the horizon of factories and war-bot production. Keep this distinct from the Workshop Forge and FSM_COS Assembly Hall. The full world is a future direction, not current runtime evidence.

The visual metaphor must not be mistaken for a 3D renderer, physics simulation, GPU pipeline, or autonomous constructor fleet.

## 03 — How should the visitor explore?

The current page provides:
1. A silent-first Execution threshold with a clear repository identity.
2. A concise distinction between composition, construction, and execution.
3. An interactive five-station conceptual inspection model.
4. A visible evidence/status section that separates confirmed repository facts from unimplemented domain work.
5. A handoff to source, discovery, and StoryBuilder coordination, including the visible 👐 JAZZ HANDS return link to the StoryBuilder Archive and an explicitly non-integrated handoff to MicroBundleRepository for opaque artifact/Experience storage.

The intended future visitor journey becomes:
1. Inspect a constructor bot and its current tooling/loadout.
2. Discover a world job and its explicit capability requirements.
3. Equip and dispatch a suitable constructor.
4. Watch construction progress and inspect its state.
5. Respond to threats by constructing defensive structures.
6. See how the same rules shape an opponent's expansion.
7. Follow the progression toward factories and specialized war bots as those systems become real.

A deterministic teaching fixture is acceptable if it is driven by real contracts and tests and is labeled accurately.

## 04 — See it in a minute: opening cinematic and interaction

**Current:** a responsive static orientation experience with CSS fabrication-bay artwork and an interactive conceptual station explorer. It is silent-first, has no autoplay audio, provides skip-to-content and replay-introduction controls, keeps station controls keyboard-operable, respects reduced motion, and displays the shared 👐 JAZZ HANDS return link to StoryBuilder. The browser loads the Pages build record on initial page load and displays the exact source revision and workflow run when the artifact is available.

**Not implemented:** a timed cinematic, playable RTS simulation, constructor customization runtime, world jobs, resource economy, defensive structures, factories, combat bots, 3D scene, or automated domain tests.

The next iteration should evolve from the first deterministic construction-and-defense vertical slice: one tooling-gated job, one constructor, one threat, one defensive structure, and a minimal opposing side. Do not depict the broader tech progression as implemented before it exists. If a cinematic is later warranted, retain a purposeful 20–45 second introduction with five beats:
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
