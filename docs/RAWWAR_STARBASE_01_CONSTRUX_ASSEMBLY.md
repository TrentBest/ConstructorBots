# RawWar Starbase 01 — Construx Assembly

**Status:** Implemented source fixture; exact-source build and browser acceptance are pending for the current development revision.

## What

RawWar Starbase 01 is an editable reference assembly made from the canonical Construx shape catalog. It is not a monolithic station mesh. Its habitat frame, hull infill, service spine, radial trusses, docking berths, solar wings, hangar bulkheads, communications mast, and dish are separate catalogued pieces with stable IDs, metre dimensions, transforms, and a connection graph.

## Why

The construction experience is a digital modular toy at multiple scales. A player must be able to inspect, select, replace, rotate, move, and eventually physically connect the same individual parts that make up the large station. Large infill plates are first-class construction parts: the frame is not the whole design, and the voids between members are not left as empty decoration.

## How

The factory method `ConstruxAssemblyTemplates.CreateRawWarStarbase01()` builds the assembly through `ConstruxAssemblyDesign.Place` and `Connect`, using only `ConstruxShapeCatalog` definitions. The current fixture includes:

- An eight-member habitat-ring frame and four radial structural spokes.
- Eight independently addressable hull infill plates.
- A central service spine and hub.
- Four docking berth arms, collars, and deck plates.
- Port and starboard solar wings with large and smaller infill plates.
- A hangar floor, roof, and individual bulkheads.
- A communications mast, hub, and dish plate.

All parts use physical metre dimensions. Plates expose corner and edge connector locations. Their mounting interfaces can connect to sockets or structural members using the catalog's panel/rail-clamp compatibility rules. X/Y/Z orientation is retained in the serializable design model.

The Browser Worksite loads this assembly as its initial Construx scene and exposes a reload action. The existing Renderer → Visualize composer projects each part independently using the part's dimensions and three-axis transform. Stable piece and connector identities are used for rendered entities.

## See it

Open the [ConstructorBots Pages experience](https://trentbest.github.io/ConstructorBots/) and enter the Fabrication Yard's Worksite. In the Construx terminal, choose any Starbase component in the selected-piece list, then use the current rotate, move, remove, save, and resume controls. The `LOAD RAWWAR STARBASE 01` action restores the canonical fixture.

The current links are design-graph records, not yet physical connector snaps. The current editor still uses terminal selection and commands; direct mouse-hand acquisition, spatial alignment, and release-to-Workshop-Physics are tracked in [issue #52](https://github.com/TrentBest/ConstructorBots/issues/52). Do not interpret the visible assembly or type-compatible links as structural certification or dynamic Physics simulation.

## Next

1. Validate the exact source with .NET 10 build and deterministic assertions, then Chromium Pages acceptance.
2. Add visible family-specific material treatment and per-axis editor controls without changing the underlying part identities.
3. Implement left-hand grab, right-hand spatial connector alignment, connected-rig ownership, and release-to-Workshop-Physics under issue #52.
4. Expand the canonical part vocabulary and station subassemblies only after the current full-part assembly is browser-accepted.
