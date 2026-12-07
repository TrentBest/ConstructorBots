# Physics corridor integration contract — discovery and acceptance gate

**Status:** Integration discovery record; no Physics adapter or terrain-feasibility claim is implemented.

**Owning consumer:** ConstructorBots  
**Authoritative producer:** TheSingularityWorkshop.Physics  
**Working branch:** `development`

## Why this boundary exists

`CorridorAlignment` preserves player-authored road/rail intent against an explicit `WorldSnapshotReference`. It does not establish whether the alignment fits the world. ConstructorBots must not infer terrain values, convert coordinate systems implicitly, or treat a visual preview as a survey.

The Physics development branch was inspected at the time of this record. Relevant existing source includes:

- `Physics/Geology/TerrainHeightField2D.cs`: immutable cell-centred elevation samples; explicit width/height, cell spacing, origin, coordinate-frame ID, vertical datum, linear unit, and positive vertical direction; bilinear `TrySampleElevation`; surface-normal calculation; explicit out-of-grid sampling failure; plane, ramp, bowl, and radial-brush construction.
- `Physics/Geology/GeologicalTerrainRevision2D.cs`: immutable terrain revision identity, parent revision identity, terrain snapshot, and applied geological event; candidate creation and optimistic in-memory revision commit.
- `Physics/Geology/GeologicalVoxelVolumeRevision3d.cs`: immutable sparse material-volume revision paired with provenance bound to the exact envelope; candidate and optimistic in-memory commit semantics.
- `Spatial/SparseVoxelVolume3d.cs`: sparse chunked binary solid occupancy with explicit origin, voxel size, chunk size, floor-based negative-coordinate addressing, and occupancy queries. This type alone is not a material catalogue or terrain-surface query.

These are useful foundations, but the inspected types do not by themselves establish a single corridor-consumer contract that binds a requested corridor revision to a versioned world snapshot and returns explicit per-query coverage/outcome evidence. The height field is 2D and cannot represent caves, overhangs, or multiple surfaces. Binary occupancy must not be misrepresented as a complete geological/material answer.

## Required producer contract before feasibility work

Physics should own and publish a stable, versioned query/evidence contract. ConstructorBots should consume it through a narrow adapter, not reference Physics internals or duplicate physical calculations.

The contract needs to answer:

1. **Identity and freshness:** world, region, dataset/snapshot, immutable revision, and model/algorithm version. A response must identify the exact snapshot queried. A changed source revision invalidates prior evidence for a new evaluation.
2. **Spatial reference:** coordinate-frame identity, horizontal and vertical units, elevation datum, positive vertical direction, origin, resolution/spacing, and supported bounds. No silent reprojection or unit conversion.
3. **Query coverage:** distinguish complete coverage from partial/no coverage and identify the queried region or segment intervals. A single successful sample must not imply that an entire corridor was evaluated.
4. **Explicit outcomes:** at minimum distinguish `Supported`, `OutsideBounds`, and `Unsupported`. Invalid input and stale-snapshot rejection must remain distinguishable from a physical negative result.
5. **Measurement provenance:** state the source representation (height field, material volume, or another declared model), sampling/interpolation method, relevant tolerances, and any limitations. Unsupported geometry must not be converted into zero slope, empty material, or a pass.
6. **Corridor-relevant results:** provide enough ordered/profile evidence for the consumer to evaluate each corridor segment and its declared mode. Physics owns measured terrain quantities; ConstructorBots owns game-specific grade limits, vehicle/route policy, construction authorization, and project costs.
7. **Determinism and invalidation:** define repeatability for identical snapshot/query/model inputs, and explain which edits or model-version changes invalidate a result.

The producer should expose a small fixture and tests for in-bounds sampling, bounds rejection, unsupported representation, stale revision, partial coverage, and deterministic replay. The API shape should follow the actual Physics types and naming conventions rather than being prescribed from the consumer.

## Consumer acceptance criteria

ConstructorBots will add its adapter only after the producer contract is stable and testable. The adapter must:

- Bind evidence to the exact `CorridorAlignment.Id`, corridor revision, and `WorldSnapshotReference`.
- Reject mismatched world/region/snapshot/revision/frame/unit/datum/axis metadata.
- Preserve ordered segment identity and coverage; never silently drop unsupported segments.
- Fail closed when evidence is stale, partial where completeness is required, outside bounds, or unsupported.
- Keep physical measurement separate from game policy (maximum grade, vehicle eligibility, bridge requirements, material/work estimates, and approval).
- Make evaluation a distinct state from design intent and from construction authorization.
- Produce deterministic source-derived report data for the Execution Yard, with each status visibly labeled and traceable to exact evidence.

## Current implementation truth

Implemented in ConstructorBots: immutable player corridor intent, endpoint ports, road/rail mode, ordered waypoints, optimistic design revisions, explicit world snapshot reference, and a deterministic Pages design-intent fixture.

Not implemented: Physics sampling adapter, corridor feasibility, grade/clearance/obstacle evaluation, cut/fill quantities, bridge-support validation, route buildability, or terrain-backed construction estimates.

This document is an integration gate, not a claim that the cross-repository API already exists.
