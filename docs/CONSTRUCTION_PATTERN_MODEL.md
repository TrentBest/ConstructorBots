# Manufactured connection-pattern model

**Status:** first domain-model increment on `development`. It defines explicit connector pattern geometry and orientation at the Simulation boundary. It is not yet a complete pattern catalog, a Physics joint model, or a player-facing pattern fabrication workflow.

## Why this exists

A construction pattern is not merely a part with an interface string. It is a manufactured connection node with a stable family identity and an explicit set of connection ports. Each port has:

- a port identity within the pattern;
- a compatible interface identity;
- a position in pattern-local coordinates;
- an outward unit orientation vector.

The owning manufactured `ConstructionPartDefinition` must carry a `ConstructionPatternDefinition` when its kind is `Pattern`. The pattern definition's scale and complete port/interface set must match the part definition. Non-pattern parts cannot carry pattern definitions. A pattern cannot be represented as a generic untyped part.

## Physics boundary

The pattern definition may carry a Physics mechanical-profile identity and version, but the pair is optional until Physics defines and publishes a real compatible contract. Supplying only one of the two is invalid. An unresolved profile is explicit through `HasResolvedMechanicalProfile == false`; it must not be interpreted as a zero-stiffness or certified connection.

This increment does not invent connector stiffness, strength, moment capacity, failure behavior, or a structural solver. Physics remains the authority for mechanical properties, supports, loads, boundary conditions, response evidence, and unsupported outcomes. The current keypoint-connect operation still proves only interface compatibility and coincident assembly-space positions; it is not structural certification.

## Starter fixture

The existing blue starter pattern fixture now declares two ports in local coordinates with opposite outward orientations. The test verifies the definition is retained by the manufactured part, and that unresolved mechanical profile state is visible. This is a test fixture, not yet the full family of straight, angled, tee, cross, or multi-axis production patterns.

## Validation

The Simulation assertion suite covers:

- pattern definitions require at least two uniquely identified, non-null ports;
- port positions and orientations are finite;
- port orientations are unit direction vectors;
- pattern part scale and declared port/interface set must match its pattern definition;
- pattern parts cannot omit their definition;
- non-pattern parts cannot carry one;
- mechanical profile identity and version are either both present or both unresolved;
- the starter two-port pattern remains explicit while joint mechanics remain unresolved.

## Next work

1. Agree with Physics on a versioned mechanical-profile contract before adding numeric connector behavior.
2. Expand the pattern catalog from approved physical families and tooling constraints, preserving stable IDs.
3. Add explicit part-instance transforms so pattern-local port positions and orientations can be mapped into assembly space without duplicating geometry math.
4. Extend joint creation to verify transformed port orientation compatibility, not only interface string and coincident position.
5. Bind approved pattern identities to ProtocolAi only after the domain catalog and stable IDs are ready.
6. Add preview and physical authoring flows through the shared FSM_UserIO / MyVR interaction contract; do not create a parallel editor.

