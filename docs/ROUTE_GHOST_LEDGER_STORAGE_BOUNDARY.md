# Route-ghost ledger storage boundary

**Status:** First host-side file adapter implemented on `development`; verification is in progress  
**Owner:** ConstructorBots  
**Date:** 2026-12-12

## Decision

Keep `CorridorRouteGhostLedgerCodec` as a pure serialization/reconstruction component in `ConstructorBots.Simulation`. Put durable storage behind a separate host-side adapter. The browser-hosted Simulation and Experience assemblies must not acquire a dependency on desktop filesystem APIs.

The codec owns the meaning and validation of a versioned ledger document. A storage adapter owns where bytes live, how replacement is coordinated, and what recovery evidence is returned. Neither layer owns Physics feasibility, construction approval, or live TrackNetwork mutation.

## Required host-side contract

The first storage adapter must make these operations explicit:

1. **Load:** return the reconstructed ledger plus storage metadata (document digest, schema version, and whether recovery was used). An absent document is distinct from a corrupt document.
2. **Create:** write only when no current document exists; never silently overwrite an existing ledger.
3. **Compare-and-save:** accept an expected current document digest. Reject a stale writer if the stored digest differs; do not use last-writer-wins.
4. **Atomic replacement:** write a complete candidate to a temporary file in the destination directory, flush the candidate, then replace the primary using the strongest atomic primitive supported by the host filesystem. Never expose a partially serialized primary as a successful save.
5. **Backup/recovery:** preserve one known-good prior document before replacement. On load, validate the primary through the codec; if invalid, validate the backup. Report recovery explicitly and preserve/quarantine corrupt bytes for diagnosis rather than silently discarding them.
6. **Failure semantics:** a failed save must report failure and must not report the candidate digest as committed. A recovered load must identify the recovered document and its digest so the caller can decide whether to restore it.
7. **Concurrency:** serialize writers within the adapter and perform the digest comparison while holding the same cross-process coordination primitive used for replacement. If a host cannot provide that guarantee, it must declare itself single-process/single-writer rather than imply cross-process safety.

## Deliberate non-goals for the first adapter

- Browser local storage, IndexedDB, cloud synchronization, multiplayer, distributed consensus, or multi-machine locking.
- Automatic merge of divergent route histories.
- Implicit creation of a new baseline after corruption.
- Silent fallback to an empty ledger.
- A claim of power-loss durability beyond the guarantees of the selected filesystem and platform APIs.
- Making the Simulation assembly depend on `System.IO` storage policy or a desktop host.

## Verification gates before calling this durable

- Round-trip a multi-revision ledger through the real adapter and compare the reconstructed current tip, full history, identity assignments, and receipts.
- Verify create-only behavior and stale-digest rejection.
- Inject failures before temp write, during write, after flush, during backup, and during replacement; prove the prior committed document remains recoverable.
- Corrupt the primary and prove explicit backup recovery; corrupt both and prove a hard failure with no empty-ledger substitution.
- Exercise two competing writers and prove exactly one compare-and-save succeeds.
- Run the adapter tests on each supported host OS; do not infer cross-platform atomicity from one environment.
- Keep browser acceptance green and verify the browser project has no reference to the host persistence assembly.

## Current evidence and status

The codec is verified at exact source `9c9fb97df2791379df2a2c259d1634798a1584ca`: Simulation [#461](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217481) and Pages [#742](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217810) passed. These runs validate deterministic serialization/reconstruction and the browser experience; they do **not** validate durable storage.

See [the codec verification record](CORRIDOR_ROUTE_GHOST_LEDGER_CODEC_VERIFICATION.md). This document is a design contract, not an implemented persistence feature.
