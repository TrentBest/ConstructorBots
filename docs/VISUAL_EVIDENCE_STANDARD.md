# Visual evidence standard

**Status:** Owner-aligned presentation requirement for the pre-MVP Pages experience.  
**Owner:** ConstructorBots owns local assets, data projections, accessibility, and technical truth. StoryBuilder owns shared narrative grammar and continuity. Renderer/Visualize own their respective rendering and capture contracts.

## Principle

**Data is the evidence; imagery makes the system legible and memorable.** Major data exhibits must be accompanied by a relevant visual that helps a visitor understand what the numbers, states, routes, inventories, or decisions represent. A page that exposes rich JSON, metrics, tables, and status labels without showing the industrial world those facts describe is not an acceptable final visitor experience.

## Visual evidence classes

Every visual must be explicitly one of these classes:

1. **Source-derived capture or render — Verified:** generated from the same deterministic fixture or runtime state as the adjacent data. Preserve source revision, fixture identity, and rendering provenance. The image and data must describe the same state.
2. **Source-derived diagram — Verified:** a schematic, topology map, cutaway, route overlay, or process illustration generated from authoritative source data. Do not invent geometry, scale, terrain, or physical behavior that the source does not model.
3. **Conceptual art — Conceptual:** original authored illustration used to communicate atmosphere, intended world scale, or future-facing design. Label it clearly and never present it as a runtime screenshot or implemented capability.

Do not use unrelated stock imagery as decoration. Third-party or creator-supplied assets require provenance/rights review and the owning repository's explicit media workflow. Do not imply CreatorNetwork has authored or published an asset unless that workflow actually did so.

## Pairing requirements

- Pair every major visitor-facing data exhibit with a meaningful image, diagram, or visualized state in the same section or viewport. Do not make visitors infer an industrial scene from a table alone.
- Prioritize recognizable domain imagery: finite mine/deposit, extraction machine, loaded vehicle, route/corridor, transfer point, refinery/process, pallet/warehouse, bridge or junction, construction yard, and the before/after result of an upgrade.
- Show the relationship between the visual and the data: label the facility, route, vehicle, resource, state, and relevant quantity where those facts exist. Use callouts or overlays sparingly; the underlying image must remain readable.
- When a visual depicts an implemented scenario, derive its state from the same fixture/report as the adjacent metrics. Keep synthetic fixture values labeled as fixture values.
- When an image is conceptual, label it as conceptual in the caption and accessible description. Do not use it as proof.
- Prefer original, domain-specific scene illustrations and meaningful SVG/Canvas/rendered scenes over generic icon grids. Icons may support navigation but do not satisfy the imagery requirement by themselves.
- Preserve readable text data, keyboard/touch operation, responsive layouts, reduced-motion behavior, and descriptive alt text. Do not make essential facts available only through color, motion, or an image.
- Every major image needs a useful caption and a clear evidence class. Avoid decorative imagery that adds no understanding.

## Pre-MVP visual acceptance gate

The pre-MVP visitor experience is not visually ready until:

- The opening reveal shows a compelling, coherent industrial construction/logistics world rather than a CSS-only abstract motif.
- The canonical mine-to-receiver-to-upgrade story has a visual companion at each meaningful stage, including a clear before/after view of the operational change.
- The source-derived scenario data is visually connected to the corresponding mine, vehicle/cargo, route/transfer, and receiving/construction assets or diagrams.
- The visitor can distinguish source-derived visuals from conceptual art without guessing.
- Image assets and diagrams have provenance, captions, accessible descriptions, and responsive behavior.
- StoryBuilder has reviewed the narrative/art-direction handoff, while ConstructorBots retains final authority over technical claims.

This is a presentation acceptance gate, not permission to claim a playable 3D world. The current site remains an orientation and evidence experience until the player-controlled simulation loop is implemented and verified. A successful Pages artifact build does not authorize deployment.

## Current Pages baseline audit

The current site has a CSS-built conceptual industrial hero, small inline SVG facility silhouettes in the pallet/warehouse progression plate, and source-derived SVG topology/route diagrams. These are useful foundations, but they do not yet provide a coherent, image-rich visual companion for every major data exhibit. In particular, the visitor should not have to infer the mine, extraction machine, loaded hauler, transfer operation, refinery, bridge/junction, or construction payoff from metrics and event lists alone. The visual acceptance gate above therefore remains **open** until the scene-illustration and data-pairing pass is implemented and verified. This audit is a source review, not a claim that the visuals have already been upgraded.


## Current visual increment — mine-road evidence

The scenario projection now includes a source-derived mine-road process schematic immediately beside the deterministic fixture metrics. It renders the registered finite mine, operational lane count and surface/capacity facts, assigned hauler location, completed delivery totals, travel-tick sum, and transfer-buffer inventory from the same \`report.mineRoads\` object used by the adjacent evidence. The figure is explicitly a process schematic rather than a spatial map; it does not invent terrain, vehicle coordinates, road geometry, or a live simulation capture.

This closes one visual pairing gap for the mine-road vertical slice only. The broader visual acceptance gate remains open: the main mine-to-refinery chain, extraction machinery, transfer operation, refinery, bridge/junction, and construction payoff still need their own relevant visual companions, and the before/after upgrade result must be shown from a verified fixture. The Blazor browser host now compiles and is packaged in the Pages artifact; actual browser runtime/accessibility review remains outstanding.


## Verified checkpoint replay — 2026-12-10

The Fabrication Yard exhibit now pairs the construction-payoff process diagram with an interactive seven-checkpoint navigator. The checkpoint data is captured inside ConstructionDeliveryOrderAssertions during the authoritative C# scenario run, then serialized into the Pages scenario report. The visitor can inspect project state, work completed, lane surface, site inventories, finite-source remaining stock, mine level, warehouse ore, and material commitment at each stage. Previous/next/restart controls and keyboard navigation change only which immutable snapshot is visible. Stage headings announce changes to assistive technology, and the progress animation respects reduced-motion preferences.

Simulation [#315](https://github.com/TrentBest/ConstructorBots/actions/runs/48440453828) passed at exact C# source 58eef8e4cf3ad2af7317d383940bda60d24a4d12; Pages [#535](https://github.com/TrentBest/ConstructorBots/actions/runs/48440466382) passed at site revision 5c2b1f44b321008a3f3e61f1f1cd552504f6d3da and uploaded artifact 16351072582. This is source-derived replay, not a live render, spatial map, player command surface, or saved session. It improves evidence navigation but does not close the visual pairing gate or player-control gate.

## Player-operated WebAssembly Fabrication Yard — 2026-12-10

The Pages artifact now includes a standalone .NET 10 Blazor WebAssembly app under the fabrication-yard subpath. This is a live, local C# Simulation session—not a screenshot or a JavaScript simulation. The schematic maps the authored yard/deposit/site/mine topology and reflects live vehicle node positions, road surface, source balances, mine level, and warehouse stock from FabricationYardSession snapshots. The command surface exposes dispatch, order advancement, construction work, service-hauler assignment, and mine delivery. It remains a coordinate schematic rather than a spatial survey; no terrain or unsupported road geometry is implied.

The app uses the C# Simulation and Experience assemblies in Webcil format and is built into the Pages artifact. Simulation [#335](https://github.com/TrentBest/ConstructorBots/actions/runs/48443972274) passed at exact code source 8a1d5ceb935917cdf3eb0af133ca13be0e32dfd3; Pages [#570](https://github.com/TrentBest/ConstructorBots/actions/runs/48444483644) passed at site revision 6903481e0a778911e963da8548c74a00a61b3ee9 and uploaded artifact 16354225649. The artifact validates the WebAssembly runtime plus Browser, Experience, and Simulation assemblies. The public Pages deployment remains gated and was skipped. The Pages workflow also ran a headless Chromium acceptance test against the packaged static site. It exercised both order lifecycles, the incomplete-manifest hold, crane-gated paving, service-hauler commissioning, and mine delivery; it reported no browser/runtime/network errors and captured the full-page smoke-preview.png in artifact 16354225649. The first visual pairing pass is still incomplete; this is a functional command surface, not a substitute for Renderer/Visualize scene captures or a cinematic narrative.
