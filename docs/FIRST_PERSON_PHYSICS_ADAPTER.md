# First-person Physics adapter

## Status

ConstructorBots now pins the Physics development source and exposes a narrow Experience-layer adapter over the existing swept-AABB movement and support-observation contracts. This is a tested consumer adapter, not yet a movement constraint wired into `FirstPersonPlayerSession` or the Browser host.

## Dependency and ownership

- ConstructorBots pins `TheSingularityWorkshop.Physics` as a source submodule at `a34299810088848492a43e4fae61b2ab6c2b0a2a`.
- `ConstructorBots.Experience` references the Physics project directly; Simulation remains independent of Physics.
- Physics owns `AxisAlignedBounds`, `StaticAabbObstacle`, `SweptAabbTangentialSlideResponse`, `SweptAabbSupportQuery`, their result/status types, and their declared limits.
- `FirstPersonPhysicsAdapter` composes those Physics contracts for a first-person host. It does not duplicate collision equations or decide whether a world revision is still current.

## Adapter contract

`FirstPersonPhysicsAdapter.Resolve(visitorBounds, requestedDisplacement, obstacles, maximumSupportSeparationMetres)`:

1. Copies the supplied obstacle enumeration once so movement and support queries observe the same in-memory snapshot.
2. Calls Physics `SweptAabbTangentialSlideResponse.Resolve` for clear movement, one unique impact plane, and at most one collision-free tangential continuation.
3. Translates the visitor bounds by exactly the displacement Physics reports as achieved, producing `ProposedBounds`.
4. Calls Physics `SweptAabbSupportQuery.Observe` at those proposed bounds using the caller's maximum vertical separation.
5. Returns the original Physics movement and support evidence without mutating the player session, world, or actor state.

The result deliberately separates:
- `IsMovementSupported`: the requested movement was resolved within the Physics model's declared scope.
- `HasGeometricSupportSurface`: a qualifying static AABB top face was observed under the proposed bounds. This is not a dynamic grounded-state claim.

Unsupported initial overlap, ambiguous first impact, and secondary tangential impact remain explicit. For a secondary impact, Physics may report only the safe first-contact segment as achieved; the host must inspect the unsupported status and apply its own snapshot/revision commit policy. It must not silently treat a partial result as full movement.

## Verified scope and exclusions

The deterministic assertion suite covers (Simulation [#50445711853](https://github.com/TrentBest/ConstructorBots/actions/runs/50445711853) passed on Ubuntu 24.04, macOS 15, and Windows 2025 at exact source `9695d286cdc31b94fcddce53346e67088cab02c4`):
- clear movement with no obstacles and explicit no-support status;
- one-wall tangential slide and a geometric floor observation;
- a secondary obstacle on the tangent leg, preserving the unsupported status and safe first-contact segment;
- initial overlap, which blocks movement and makes support observation explicitly unsupported.

This adapter does not provide a camera, world geometry, obstacle authoring, world revision ownership, depenetration, multi-plane/corner resolution, stairs, ramps, capsules, rotated boxes, meshes, dynamic obstacles, friction, forces, vertical velocity, gravity, or persistent grounded state. It is not yet called by the Browser input loop or `FirstPersonPlayerSession`.

## Next integration step

The Browser/Experience host must supply a coherent, immutable world-obstacle snapshot and its revision, derive the visitor AABB from the actual player representation, call this adapter for each requested movement step, and commit `ProposedBounds` only under an explicit supported-status and unchanged-revision policy. The same scene must then expose the relevant collision geometry through the Workshop presentation pipeline; a telemetry-only probe is not evidence of a playable physical world.
