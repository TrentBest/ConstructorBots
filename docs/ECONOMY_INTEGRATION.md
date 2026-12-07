# Economy integration contract

**Status:** First source-level consumer implemented · Simulation #73 and Pages #154/#156 passed · follow-on supplier-settlement replay assertions at 0ef94 passed Pages #155; dedicated Simulation #74 passed the same exact source with a .NET 10 build (0 warnings/errors); Simulation #75 passed at exact source `b45ad722ab5d671553443872c933c7c546c204e6`, proving the report includes original and replayed funding/supplier receipts without increasing the five journal-entry count; Pages #156 validated and uploaded the refreshed six-station artifact; follow-on finance evidence-card validation is running as Pages #163 · process-local fictional treasury only  
**Owner:** ConstructorBots owns the game simulation; [TheSingularityWorkshop.Economy](https://github.com/TrentBest/TheSingularityWorkshop.Economy) owns reusable financial-domain primitives.

## What / why

ConstructorBots needs a finite, inspectable economic layer: starting capital, treasury balances, project funding, construction expenditure, and eventually marketplace exchange. Economy is the reusable financial domain for those concerns. This supersedes the earlier open question in [issue #2](https://github.com/TrentBest/ConstructorBots/issues/2).

The dependency must not turn Economy into the game engine. ConstructionBots remains authoritative for world state, game rules, physical resource quantities, factories, logistics, construction work, and fulfilment.

## Ownership contract

| Concern | Owner | Rule |
|---|---|---|
| Currency identity and typed amounts | Economy | Currency mismatch is rejected by the ledger |
| Treasury accounts and balances | Economy | Balances derive from journal entries |
| Issuance, transfer, retirement and operation receipts | Economy | Unique operation identity; exact replay is idempotent |
| Project budget/funding/cost/invoice/payment vocabulary | Economy | Records do not themselves grant game authorization |
| Spending authority and game rules | ConstructorBots | Economy approval references are not host authorization |
| Physical inventory and material ownership/location | ConstructorBots | Money movement never creates stock |
| Routes, vehicles, production and construction | ConstructorBots | A financial receipt never bypasses delivery or site requirements |
| Market policy and game-specific pricing | ConstructorBots, using future Economy primitives | No reusable dynamic market engine is claimed today |

## First vertical slice

The first consumer is a deterministic headless scenario with finite initial capital:

1. Define one fixture-owned fictional currency and one or more player/treasury accounts using Economy types.
2. Issue the fixture's starting capital once through Economy's ledger; do not create passive income.
3. Define a capital project and versioned budget baseline using Economy project-finance records.
4. Authorize an expenditure in ConstructorBots policy, then transfer value through Economy using a stable operation ID.
5. Record the ledger receipt and correlate it with a separate ConstructionBots order/material-delivery/consumption trace.
6. Require physical stock to exist and be delivered through the existing logistics network before construction can consume it.
7. Verify exact retry, conflicting operation-ID reuse, insufficient funds, currency mismatch, and balance conservation.
8. Verify that financial settlement cannot mint physical inventory and physical logistics cannot mint or destroy currency.

A successful transfer and a successful delivery are two different facts. If delivery is blocked, the scenario must retain that state explicitly; it must not silently roll back or rewrite the financial ledger. Any refund/compensation is a new, separately identified economic operation governed by scenario policy.

## Existing Economy capabilities

The current Economy development source provides:

- `SimulatedCurrency`, `SimulatedCurrencyId`, and `SimulatedAmount`;
- `EconomyEntityId` and `SimulationAccount`;
- process-local, thread-safe `SimulationLedger` with issuance, transfer, retirement, journal entries, derived balances, receipts, and exact-request idempotent replay;
- optional `CurrencyModelDefinition` / `CurrencyModelRuntime` policy for issuance authority, earning sources, sinks and peer transfers;
- project-finance records including `CapitalProject`, `ProjectBudgetLine`, `ProjectBudgetBaseline`, `ProjectFundingSource`, `ProjectFundingCommitment`, `ProjectCostRecord`, `ProjectInvoice`, and `ProjectPayment`.

These are process-local simulation primitives. They are not durable financial infrastructure, a bank, real-money custody, or a marketplace service.

## Known gaps before full project-finance use

The current project-finance types are independent records. They do not yet provide a coordinating book that aggregates funding commitments, cumulative recognized costs, partial invoice payments, outstanding payables, forecast-to-complete, budget variance, or closeout. A budget approval reference does not enforce ConstructorBots spending authority. `ProjectPayment` validates a supplied ledger transfer receipt but does not initiate or authorize payment.

The first reusable coordinator is tracked by [Economy #31](https://github.com/TrentBest/TheSingularityWorkshop.Economy/issues/31), with ConstructorBots as its first consumer in [Economy #37](https://github.com/TrentBest/TheSingularityWorkshop.Economy/issues/37).

## Dependency and release strategy

The Economy project currently declares package version `0.1.0-alpha.1`; that declaration is not proof the package exists on NuGet. No package publication is authorized or implied.

ConstructorBots now uses a Git submodule at `dependencies/TheSingularityWorkshop.Economy`. `.gitmodules` tracks the `development` branch, while the committed gitlink pins the exact source SHA used by each build. Local clones must initialize submodules; CI checks out submodules recursively. Update the dependency deliberately, review the new Economy commit, run both repositories' tests, and commit the changed gitlink. Do not substitute an unverified NuGet package or stale `master` source.

The integration is still incomplete until:
- both repositories can build reproducibly against the same exact Economy commit;
- local developer instructions and CI use the same dependency path;
- tests exercise actual Economy types, not copied stand-ins;
- both repositories' documentation and Pages evidence distinguish financial and physical facts.

## Explicit non-goals

This first integration does not add real-money payments, external banking, debt/liability modeling, a live supply/demand marketplace, multiplayer, durable persistence, distributed transactions, networking, or a public financial service.
