# Resource delivery order contract

**Status:** implementation contract; not yet implemented.
**Owner:** ConstructorBots owns the order lifecycle and physical logistics policy. Existing simulation subsystems remain authoritative for movement, controlled intersections, finite acquisition, inventory, cargo handoffs, and construction. This document defines the composition boundary; it does not claim that a dispatcher exists.

## Purpose

A delivery order is the missing player-facing transaction between the read-only ResourceDeliveryTripPlan and the existing mutation APIs. It must turn one accepted plan into a bounded, observable, retry-safe physical delivery and return trip without creating parallel authorities for routes, traffic, inventory, or work.

The first implementation should remain deliberately narrow: one vehicle, one finite source, one resource kind, one receiver, one planned quantity, and one return node. Multi-vehicle dispatch, simultaneous execution, persistent recovery, and generalized production scheduling are later capabilities.

## Immutable order request

An accepted order captures:
- Stable caller-supplied OrderId (nonblank and unique within the simulation session).
- Vehicle, source, receiver, resource kind, positive planned quantity, and original return node.
- A plan snapshot identifying route legs, route actions, energy budget, and controlled-junction passages.
- The vehicle/source/receiver facts used for acceptance, so execution can reject stale assumptions instead of silently substituting a different route or quantity.

Acceptance must reject an infeasible plan, an incomplete/unstaged intersection passage plan, insufficient source stock, insufficient receiver capacity, insufficient cargo capacity, missing tools, and insufficient full-circuit energy. Acceptance is not a reservation unless the relevant subsystem actually supports one; the first slice must revalidate immediately before each mutation and fail closed if state has changed.

## Lifecycle

The order has an explicit monotonic state machine:
1. Accepted — immutable request and plan snapshot recorded.
2. Outbound — route actions to the source are being executed.
3. Acquiring — a quantity-bounded source job is active at the source.
4. Delivering — exact planned manifest is being handed to the receiver.
5. Returning — the vehicle is executing the planned return leg.
6. Completed — delivery receipt and return-to-origin are both recorded.
7. Blocked — progress cannot safely continue; reason and last completed operation are inspectable.
8. Cancelled — allowed only before the first irreversible physical mutation, unless a later compensation contract is designed.

Blocked is recoverable: a later AdvanceOrder may retry the same pending operation after its preconditions become true. It must not silently skip an operation or move the order backward. Terminal states are Completed and Cancelled.

## Operation identity and replay

Every mutating step is keyed by (OrderId, StepOrdinal) and has a recorded outcome. Repeating the same step with the same arguments returns the original outcome without repeating the mutation. Reusing the key with different arguments is a conflict and must fail.

Required operation boundaries include each ordinary movement chunk; each controlled-intersection request and clearance; each acquisition advancement / capture result; source-to-vehicle physical handoff when applicable; vehicle-to-receiver unload; and each return movement / intersection passage.

The operation journal is in-memory for the initial slice and scoped to one Simulation instance. Do not describe it as durable, crash-safe, or process-restart recovery. A future persistence design must atomically persist world mutation and operation outcome together.

## Resource and cargo invariants

- The acquisition job maximum is the order's remaining requested quantity, not the vehicle's entire free cargo capacity.
- Captured quantity never exceeds requested quantity, available source stock, or cargo capacity.
- A partial final work cycle may complete the requested quantity without requiring a full extra cycle.
- A blocked capture cycle can be retried without another work tick and without duplicate capture.
- Delivery quantity equals the amount actually acquired; partial delivery requires an explicit policy. The first MVP should prefer exact requested quantity or fail/block before accepting.
- Receiver credit and vehicle cargo debit are one atomic handoff. A failed receiver-capacity check changes neither inventory.
- Across source, vehicle cargo, and receiver, each resource unit exists in exactly one location at every committed boundary. No retry may mint, destroy, or duplicate units.
- Financial receipts are not physical inventory receipts. Economy balances cannot stand in for cargo.

## Route and traffic invariants

- The accepted plan is a snapshot, not authority to bypass current route state.
- Ordinary movement must use Simulation.Move or a future idempotent wrapper; it may not enter a controlled junction.
- Controlled junctions must use RequestIntersectionPassage / AdvanceTrafficTick. No direct teleport through a junction and no direct mutation of vehicle position.
- Each movement step validates current position, exact next segment list, segment openness, and sufficient energy before mutation.
- Energy is charged once per committed movement step. Replays return the original movement outcome.
- The first order executor is sequential and single-vehicle. It must not imply network-wide traffic arbitration or simultaneous movement.

## Construction payoff

The first complete creator-facing scenario should route delivered resource into an already-approved construction project with a real manifest. Project-owned material consumption, crew/equipment reservation, and work progression remain the ConstructionSystem authority. The order may report project state, but it must not duplicate inventory or construction lifecycle. A lane changes operational state only when its owning upgrade contract reaches its actual completion condition.

## Required verification

Tests must cover stable order identity, duplicate ID rejection, immutable request, stale plan rejection; full outbound/acquisition/delivery/return success; missing tool, depleted source, full cargo/receiver, insufficient energy, closed route, unstageable junction; junction waiting/grant/occupancy/clearance/interruption; retries after every step boundary including commit-before-observation; same-key replay and different-argument conflict; partial final acquisition; cargo conservation; atomic receiver handoff and no duplicate receipt; cancellation boundaries; construction approval/material/equipment contention and measurable before/after state; deterministic event order and same-fixture Pages projection.

## Current implementation boundary

The repository currently has the read-only ResourceDeliveryTripPlan and route-action compiler, finite ResourceAcquisitionJob with a quantity ceiling, direct Simulation.AcquireResource integration that creates the default unbounded job, movement that charges energy without an operation key, controlled-junction reservations, and typed cargo handoff receipts with sequence IDs. Those primitives are useful but do not yet provide order-level replay identity or an executable delivery transaction.

The next implementation step is to add a simulation-scoped order journal and idempotent mutation wrappers at the existing authorities, then implement the sequential order state machine on top. Do not start by adding a second route graph, traffic manager, inventory ledger, or generic autonomous scheduler.