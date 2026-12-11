# Corridor segment identity and revision lineage

**Status:** Implemented identity/lineage data contract; not a route editor or execution system.

## Two identities, two jobs

A corridor segment has a revision-scoped geometry identity (CorridorDesignSegment.Id) and may be assigned a separate logical identity by CorridorSegmentIdentitySet.

- The revision-scoped ID identifies one exact span in one immutable corridor revision. Road instructions and future Physics evidence remain attached to this exact geometry.
- The logical ID identifies the continuing domain-level segment across revisions when the author explicitly declares that continuity.
- The identity set is complete and ordered: every segment in that revision has exactly one caller-supplied logical ID. Duplicate logical IDs are rejected within a revision.
- ConstructorBots does not infer identity from ordinal, coordinate equality, endpoint proximity, or shape similarity. A revision without an explicit identity set has no asserted cross-revision continuity.

## Split and merge lineage

CorridorSegmentLineage connects explicit identity sets for two increasing revisions of the same corridor. Each link names one source logical ID and one destination logical ID.

- One source with multiple destinations represents an explicit split.
- Multiple sources with one destination represents an explicit merge.
- One-to-one links represent explicit continuity.
- An identity omitted from all links is retired or newly introduced; absence is not silently interpreted as continuity.
- Links must reference identities present in the exact source and destination sets. Duplicate edges and cross-corridor/non-increasing revision pairs are rejected.

The lineage graph intentionally does not choose which child inherits a parent's identity during a split, nor which parent identity survives a merge. Those are domain decisions supplied by the route-authoring authority. The data contract also does not yet persist lineage, edit geometry, update a road network, or transfer old road instructions/Physics evidence.

## Evidence boundary

Deterministic assertions cover complete identity assignment, uniqueness, explicit split fan-out, explicit merge fan-in, exact revision references, and duplicate-edge rejection. Logical lineage is metadata only. RoadSegmentInstruction continues to bind the revision-scoped segment ID and exact endpoints; a logical ID never makes stale geometry evidence reusable.

Future route-editor commands should emit the new corridor revision, a complete identity assignment, and its explicit lineage as one atomic authored change. Renderer and StoryBuilder may visualize that evidence, but must not present the route editor, vehicle traversal, or Physics approval as implemented by this contract.
