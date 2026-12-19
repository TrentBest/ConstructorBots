# Factory-fed vehicle manufacturing

## Domain boundary

Vehicle architecture remains authored and validated by `VehicleArchitecture`. A factory recipe binds one chassis and its mounted modules to finite material inputs, a work requirement, battery capacity, and output role. The manufacturing system does not invent module compatibility or treat a design preview as a build.

## Lifecycle

1. Register a `VehicleManufacturingFactory` at an existing Simulation network node with its finite `Inventory`. Registration rejects null stock, blank identity/node IDs, and nodes absent from the Simulation network. The public factory and recipe registries are exposed through read-only dictionary views, so callers cannot cast the public interfaces back to the mutable internal dictionaries and bypass registration validation.
2. Register a `VehicleManufacturingRecipe`. Registration rejects undefined vehicle roles and invalid work/battery/material values, validates the complete mounted architecture through `VehicleArchitecture.Assemble` once, retains that canonical resultant for each order, and copies the recipe's module and material collections, so later caller mutations cannot rewrite a registered design or its material manifest. Order progress and completion snapshots retain that exact resultant rather than recomputing the design.
3. Create an order with stable order, factory, vehicle, and recipe identities. The system checks the factory, recipe, output identity, and every material quantity before committing any stock. A shortage leaves the entire inventory unchanged.
4. Advance deterministic work using a stable operation ID. Replaying the same operation and work quantity returns the original snapshot without advancing again; reusing that ID with different work is rejected. A work grant is capped against the remaining requirement before addition, so even `int.MaxValue` completes a partially worked order without integer overflow.
5. On the final work operation, the Simulation registers the exact vehicle identity at the factory node. Runtime MiningDrill, CargoHandling, and HandCollection tools are derived from the architecture's Drill, CargoManipulator, and MechanicalHand transactors.

The produced vehicle is deliberately **uncommissioned**. Registration follows the validated chassis locomotion domain: Ground vehicles enter the track network, Flight architectures enter the air-waypoint domain, and Buoyancy/WaterPropulsion architectures enter the water-waypoint domain. Order creation rejects a factory whose node is not registered in the recipe's domain before consuming materials. Each output then enters the matching Simulation-backed proving and commissioning lifecycle; manufacturing is not an operational admission shortcut.

## Current implementation limits

- Factory stock is finite and committed when the order is created. This first slice does not yet model supplier purchase orders, inbound physical deliveries, staged reservations, or cancellation/refund policy.
- Work is deterministic and resumable within the live in-memory Simulation instance. It is not yet persisted across process/browser restart.
- The factory currently creates the vehicle at its own network node. A separate physical delivery order from factory to Garage/Yard is still required before a player-facing handoff.
- Recipe material costs are explicit owner-authored inputs; there is no automatic conversion from module mass or market price to resource quantities.
- The existing direct Garage architecture assembly route remains available and is not re-described as factory manufacturing.

## Verification

`VehicleManufacturingAssertions.Run` covers null-stock and unregistered-node factory rejection, undefined-role recipe rejection, shortage atomicity, finite material commitment, deterministic work progression, idempotent work replay, conflicting replay rejection, exact output registration, typed transactor-derived tools, rejection of both empty movement requests and valid road traversal before commissioning, the uncommissioned output boundary, overflow-safe completion from partial progress using an `int.MaxValue` work grant, canonical architecture identity across snapshots, rejection of external mutation attempts against the public factory and recipe registries, defensive-copy behavior when the caller mutates the original module array and material-cost dictionary after registration, and domain-correct Air/Water output registration that remains behind the commissioning gate, and rejection of a factory/domain mismatch before any recipe material is committed.

This is a Simulation-domain increment, not a claim that the full factory-to-Garage-to-proving-to-mine-duty loop is already playable.
