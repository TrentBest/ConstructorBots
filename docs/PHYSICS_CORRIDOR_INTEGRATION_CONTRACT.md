# Physics corridor integration contract — discovery and acceptance gate

**Status:** Physics provides revision-bound 2D elevation point queries and bounded static-AABB movement primitives. ConstructorBots now has a narrow first-person movement/support adapter over the AABB primitives, but no corridor-feasibility or vehicle-route traversal evidence integration.

**Owning consumer:** ConstructorBots  
**Authoritative producer:** TheSingularityWorkshop.Physics  
**Working branch:** `development`

## Why this boundary exists

`CorridorAlignment` preserves player-authored road/rail intent against an explicit `WorldSnapshotReference`. It does not establish whether the alignment fits the world. ConstructorBots must not infer terrain values, convert coordinate systems implicitly, or treat a visual preview as a survey.

## Physics capability inventory — verified on development

The current Physics development branch has a meaningful volumetric 3D foundation. Do not describe the ecosystem as having no 3D, and do not create a duplicate volume/mesh engine downstream.

- `Physics/Geology/TerrainHeightField2D.cs`: immutable cell-centred elevation samples; explicit width/height, cell spacing, origin, coordinate-frame ID, vertical datum, linear unit, and positive vertical direction; bilinear `TrySampleElevation`; surface-normal calculation; explicit out-of-grid sampling failure; plane, ramp, bowl, and radial-brush construction. It is a 2D height field and cannot represent caves, overhangs, or multiple surfaces.
- `Physics/Geology/GeologicalTerrainRevision2D.cs`: immutable terrain revision identity, parent revision identity, terrain snapshot, and applied geological event; candidate creation and optimistic in-memory revision commit.
- `Physics/Geology/GeologicalVoxelVolumeRevision3d.cs`: immutable sparse material-volume revision paired with provenance bound to the exact envelope; candidate and optimistic in-memory commit semantics.
- `Spatial/SparseVoxelVolume3d.cs`: sparse chunked binary solid occupancy with explicit origin, voxel size, chunk size, floor-based negative-coordinate addressing, and occupancy queries. This type alone is not a material catalogue or terrain-surface query.
- `Spatial/SparseMaterialVoxelVolume3d.cs`: sparse chunked material IDs, per-material occupancy accounting, validated edit batches, deterministic spherical subtraction using voxel-centre inclusion, and affected-surface-chunk invalidation.
- `Spatial/VoxelSurfaceMesh3d.cs`: immutable mesh output with shared vertices, triangle indices, per-triangle material IDs, and outward normals.
- `SparseMaterialVoxelVolume3d.ExtractBoundarySurface()`: deterministic exposed block-face mesh; shared occupied faces are omitted, and each exposed voxel face becomes two triangles. This is a discrete block-face surface, not a smoothed continuous isosurface.
- `SparseMaterialVoxelVolume3d.ExtractBoundarySurfaceIncremental()`: reuses cached per-chunk meshes and invalidates the edited chunk plus face-adjacent chunks. The aggregate mesh is recomposed on each call; this is not a zero-cost partial aggregate update.
- `Physics/Hydrodynamics/BathymetricShallowWaterBasin2D.cs`: bounded shallow-water solver with a fixed bed, wet/dry behavior, and water-volume accounting. It is not a connected river-network, shipping-route, vessel-draft, or navigation model.

Physics issue [#47 — sparse volumetric sculpture](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/47) owns volume edits and derived boundary geometry. Physics issue [#57 — volumetric-first terrain/world building](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/57) coordinates geological state, terrain, and consumer integration. New waterway evidence work is tracked in [Physics #71](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/71).

These are substantial foundations, not a complete 3D world workbench or complete physical-world query API. The current voxel surface is block-face geometry. The current terrain height field is 2D. Material IDs do not themselves provide material strength, density, excavability, or other physical properties. The fixed-bed basin does not establish waterway identity/connectivity or navigability.

## Required producer contract before feasibility work

Physics should own and publish a stable, versioned query/evidence contract. ConstructorBots should consume it through a narrow adapter, not reference Physics internals or duplicate physical calculations.

The contract needs to answer:

1. **Identity and freshness:** world, region, dataset/snapshot, immutable revision, and model/algorithm version. A response must identify the exact snapshot queried. A changed source revision invalidates prior evidence for a new evaluation.
2. **Spatial reference:** coordinate-frame identity, horizontal and vertical units, elevation datum, positive vertical direction, origin, resolution/spacing, and supported bounds. No silent reprojection or unit conversion.
3. **Query coverage:** distinguish complete coverage from partial/no coverage and identify the queried region or segment intervals. A single successful sample must not imply that an entire corridor was evaluated.
4. **Explicit outcomes:** at minimum distinguish `Supported`, `OutsideBounds`, and `Unsupported`. Invalid input and stale-snapshot rejection must remain distinguishable from a physical negative result.
5. **Measurement provenance:** state the source representation (height field, material volume, waterbody geometry, or another declared model), sampling/interpolation method, relevant tolerances, and any limitations. Unsupported geometry must not be converted into zero slope, empty material, or a pass.
6. **Corridor-relevant results:** provide enough ordered/profile evidence for the consumer to evaluate each corridor segment and its declared mode. Physics owns measured terrain quantities; ConstructorBots owns game-specific grade limits, vehicle/route policy, construction authorization, and project costs.
7. **Waterway evidence:** Physics #71 should establish stable waterbody identity/connectivity, bank/shoreline and bed/surface/depth evidence where supported, exact coordinate metadata, revision/provenance, coverage, and explicit unsupported outcomes. ConstructorBots owns vessel definitions/draft rules and whether a given vessel can use the supplied route.
8. **Determinism and invalidation:** define repeatability for identical snapshot/query/model inputs, and explain which edits or model-version changes invalidate a result.

The producer should expose small fixtures and tests for in-bounds sampling, bounds rejection, unsupported representation, stale revision, partial coverage, and deterministic replay. Waterway fixtures must clearly distinguish authored/synthetic fixture data from measured world data. API shapes should follow actual Physics types and naming conventions rather than being prescribed from the consumer.

## Consumer acceptance criteria

ConstructorBots will add its adapter only after the producer contract is stable and testable. The adapter must:

- Bind evidence to the exact `CorridorAlignment.Id`, corridor revision, and `WorldSnapshotReference`.
- Reject mismatched world/region/snapshot/revision/frame/unit/datum/axis metadata.
- Preserve ordered segment identity and coverage; never silently drop unsupported segments.
- Fail closed when evidence is stale, partial where completeness is required, outside bounds, or unsupported.
- Keep physical measurement separate from game policy (maximum grade, vehicle eligibility, vessel draft, bridge requirements, material/work estimates, and approval).
- Make evaluation a distinct state from design intent and from construction authorization.
- Produce deterministic source-derived report data for the Execution Yard, with each status visibly labeled and traceable to exact evidence.

For the shipping-crossing feature, Physics supplies waterway geometry and supported physical measurements. ConstructorBots decides whether a vessel can pass, which construction alternative to build, how much that option costs in the named scenario, when a lift bridge blocks traffic, and how queued bots resume. Structural load safety and bridge-support feasibility remain unknown unless a validated producer model supplies those facts.

## Current implementation truth

Implemented in ConstructorBots: immutable player corridor intent, endpoint ports, road/rail mode, ordered waypoints, optimistic design revisions, explicit world snapshot reference, and a deterministic Pages design-intent fixture. Physics now supplies a verified revision-bound 2D elevation point query, but ConstructorBots does not consume it yet.

Not implemented in ConstructorBots: Physics sampling adapter, ordered corridor-segment/profile query, corridor feasibility, grade/clearance/obstacle evaluation, cut/fill quantities, bridge-support validation, route buildability, waterway evidence adapter, vessel navigability evaluation, or terrain-backed construction estimates.

This document is an integration gate, not a claim that the cross-repository API already exists.


## Producer update — verified 2D elevation point query (2026-12-10)

Physics `development` now exposes `GeologicalTerrainRevision2D.QueryElevation(worldX, worldY)` and immutable `TerrainElevationQueryResult2D`. The result binds a point observation to the exact terrain revision and carries the requested coordinates, coordinate-frame ID, vertical datum, linear unit, and positive vertical direction. Its explicit outcomes are `Supported`, `OutsideBounds`, `InvalidInput`, and `NumericalFailure`; elevation is nullable and is populated only for `Supported`. The supported value comes from the existing cell-centred height field's bilinear interpolation. No missing/unsupported value becomes zero.

The producer's 2 × 2 analytical plane fixture (base 10 m, X slope 2, Y slope 3) verifies 12.5 m at (0.5 m, 0.5 m), along with bounds, non-finite-input, null-value, and metadata behavior. Physics Build and Tests [#47987576896](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/47987576896) passed at exact Physics source `ae1afeddcb4e7d535c4a318ef65515d8e5e9a98a`. Producer documentation: [TERRAIN_ELEVATION_QUERY_EVIDENCE_2D.md](https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/TERRAIN_ELEVATION_QUERY_EVIDENCE_2D.md).

This is a useful point-query contract, not a corridor profile contract. It does not establish continuous/complete coverage along an ordered segment, 3D caves/overhangs/multiple surfaces, obstacle intersections, material properties, cut/fill, waterway identity, or structural capacity. The 3D material/voxel query is separate and its absent samples remain unsupported without declared coverage bounds. ConstructorBots must not yet call a corridor buildable from one or more successful point samples. A consumer adapter remains gated on segment/profile coverage and representation-aware unsupported outcomes.


## Producer update — bounded static-world movement primitives and first-person consumer (2026-12-19)

A source audit of Physics `development` found additional collision/movement capabilities that materially refine the integration opportunity. They are real executable primitives, but they are not yet a vehicle-route traversal service:

- `Physics/Collision/SweptAabbCollisionQuery.cs` performs continuous linear translation queries for one AABB visitor proxy against caller-supplied, identified, static AABB obstacles. It reports `Clear`, `Impact`, or `InitialOverlap`, earliest normalized impact fraction, obstacle IDs, and approach normals. It does not move an actor or own a world revision.
- `Physics/Collision/SweptAabbMovementResponse.cs` composes the query with a stop-at-first-impact policy. A clear request achieves its full displacement; one unambiguous impact truncates displacement at first contact; initial overlap, ambiguous corner response, and multiple tied impacts are explicitly unsupported. The result retains requested and achieved displacement plus the collision query evidence.
- `Physics/Collision/SweptAabbTangentialSlideResponse.cs` adds a bounded single-plane tangential continuation. It is not iterative multi-contact/corner resolution.
- `Physics/Collision/SweptAabbSupportObservation.cs` reports bounded geometric top-face support proximity; it does not establish dynamic grounding or stability. A separate static support-polygon capability also exists, but neither is a moving vehicle stability model.
- Physics documentation `docs/INHABITED_WORLD_COLLISION_SOURCE_AUDIT.md` records these exact boundaries and the corresponding microbundle contracts (5204–5208). Browser exhibits are fixture replays; the ConstructorBots Browser route still does not call the new Physics adapter.

This is enough for a bounded first-person AABB movement adapter, now implemented as [FirstPersonPhysicsAdapter](FIRST_PERSON_PHYSICS_ADAPTER.md) in ConstructorBots.Experience. That adapter preserves Physics outcomes and returns proposed bounds without committing actor state. It is **not** a vehicle-route traversal service. The Physics results do not themselves carry a world/snapshot/revision identity, actor or commissioned-build identity, route/lane identity, logical step, persistent obstacle-set provenance, or a multi-segment traversal record. The caller/host must own snapshot consistency and commit. The current response also excludes dynamic obstacles, moving bodies, arbitrary meshes, slopes/ramps, rotation, general vehicle contact, and general multi-contact response.

### Consumer decision

For vehicle-route consumption, do not duplicate these solvers in ConstructorBots. Before adding a route/traversal adapter, establish a narrow, versioned boundary that:

1. Supplies a caller-owned immutable obstacle snapshot with exact world/snapshot/revision/frame/unit metadata and stable obstacle IDs.
2. Supplies a declared visitor proxy derived from a commissioned vehicle/build profile; do not substitute a generic AABB without recording that approximation and its supported envelope.
3. Issues one bounded segment movement request in the declared world frame and retains the exact Physics result (requested/achieved displacement, collision classification, impacts, and support observations where relevant).
4. Wraps that result with corridor/segment identity, direction, vehicle/task identity, lane assignment, logical step, Physics model/bundle version, and the exact obstacle-snapshot identity.
5. Rejects stale snapshots, unsupported response statuses, mismatched vehicle/build/task, discontinuous route mappings, and duplicate/out-of-order evidence before advancing any instruction cursor.
6. Treats the result as evidence only for the bounded linear movement model and supplied obstacle set; it does not certify traction, powertrain capability, load stability, road bearing capacity, bridge safety, terrain buildability, or arbitrary vehicle dynamics.

This movement seam is distinct from the terrain-height-field point query above. The point query cannot be promoted into corridor coverage; the AABB movement response cannot be promoted into a complete vehicle or world simulation. ConstructorBots still owns game-specific lane policy, route/task lifecycle, and deterministic evidence consumption; Physics owns the physical query/response calculations. ConstructorBots.Browser now references Physics transitively through Experience, but its navigation route does not call `FirstPersonPhysicsAdapter` or supply a revisioned obstacle snapshot. No live collision-constrained browser movement or vehicle-route traversal is claimed.
