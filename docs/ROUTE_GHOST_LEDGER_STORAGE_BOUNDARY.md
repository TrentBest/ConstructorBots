# Route-ghost ledger storage boundary

**Status:** First host-side file adapter implemented and CI-verified on `development`  
**Owner:** ConstructorBots  
**Date:** 2026-12-12

## Decision

Keep `CorridorRouteGhostLedgerCodec` as a pure serialization/reconstruction component in `ConstructorBots.Simulation`. Put durable storage behind a separate host-side adapter. The browser-hosted Simulation and Experience assemblies must not acquire a dependency on desktop filesystem APIs.

The codec owns the meaning and validation of a versioned ledger document. A storage adapter owns where bytes live, how replacement is coordinated, and what recovery evidence is returned. Neither layer owns Physics feasibility, construction approval, or live TrackNetwork mutation.

## Implemented host-side adapter

`FileCorridorRouteGhostLedgerStore` accepts a primary file path and uses sibling `.bak` and `.lock` files.

1. **Load:** `Load()` returns an explicit missing result when neither document exists. Otherwise it validates the primary through the codec, or falls back to the backup and sets `RecoveredFromBackup`. The result includes the SHA-256 digest of the exact UTF-8 document bytes and the codec schema version.
2. **Create:** `Create(ledger)` writes only when neither primary nor backup exists. Existing state is never silently overwritten.
3. **Compare-and-save:** `CompareAndSave(ledger, expectedCurrentDigest)` validates the current document and compares its digest while holding the coordination lock. A stale writer is rejected; there is no last-writer-wins path.
4. **Replacement:** candidate bytes are written to a unique temporary file in the destination directory, flushed with `Flush(true)`, and moved over the destination. Same-directory replacement avoids exposing a partially written destination; exact atomicity and crash behavior remain filesystem/platform dependent.
5. **Backup/recovery:** when the primary is valid, its exact bytes are atomically written to the backup before replacing the primary. If a load recovered from backup, a subsequent save preserves that known-good backup rather than copying corrupt primary bytes over it. Corrupt primary bytes are left untouched during recovery for diagnosis.
6. **Coordination:** the adapter opens a sibling lock file with `FileShare.None`, retrying briefly on contention before failing closed. Digest comparison, backup rotation, and primary replacement occur while the lock is held.
7. **Failure semantics:** save methods return the candidate digest only after replacement completes. I/O exceptions propagate; a failed operation is not reported as committed.

The adapter is local host-file persistence for the route-ghost ledger only. It is not general world save/load, durable simulation sessions, cloud synchronization, distributed consensus, or a multiplayer storage service.

## Original contract requirements (qualification still open):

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

## Verification evidence

At exact development source `235d4153bc3c22ad51164fe051be0ca1f15c3a4c`, Simulation [#49014194191](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194191) passed the .NET 10 build and deterministic assertions, including multi-revision file round-trip, create-only refusal, stale-digest rejection, corrupt-primary backup recovery, both-corrupt fail-closed behavior, and competing in-process writers. Pages [#49014194414](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194414) passed static experience validation, source-derived scenario projection, WebAssembly Fabrication Yard packaging, live Chromium acceptance, and artifact upload [16634011233](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194414#artifacts) (20,554,885 bytes; SHA-256 `c14eccdf8be5879588ac831022907f833ebd2b47b1d73babce78b489e8a8910e`). Deployment was skipped on `development`.

The Browser project does not reference ConstructorBots.Persistence; Persistence references Simulation only. The Pages artifact contains Browser/Experience/Simulation, not the host adapter. Cross-process tests, multi-OS qualification, injected I/O failure tests, and filesystem-specific power-loss guarantees remain open. See [the codec verification record](CORRIDOR_ROUTE_GHOST_LEDGER_CODEC_VERIFICATION.md) for the earlier codec-only validation.
