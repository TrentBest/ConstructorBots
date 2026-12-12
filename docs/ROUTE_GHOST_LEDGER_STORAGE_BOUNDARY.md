# Route-ghost ledger storage boundary

**Status:** Host-side file adapter and injectable failure tests qualified on Ubuntu 24.04, macOS 15, and Windows 2025; filesystem crash guarantees remain unqualified  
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
6. **Coordination:** the adapter acquires a named OS mutex derived from the canonical primary path, then opens a sibling `.lock` file while holding the mutex. The mutex provides same-host cross-process exclusion; the file is an inspectable coordination artifact, not the exclusion primitive. Waits are bounded and fail closed. Digest comparison, backup rotation, and primary replacement occur while the mutex is held.
7. **Failure semantics:** save methods return the candidate digest only after replacement completes. I/O exceptions propagate; a failed operation is not reported as committed.

The adapter is local host-file persistence for the route-ghost ledger only. It is not general world save/load, durable simulation sessions, cloud synchronization, distributed consensus, or a multiplayer storage service.

## Remaining qualification before broader durability claims

The expanded adapter suite, including fault injection and independent-process competing writers, passed on Ubuntu 24.04, macOS 15, and Windows 2025 at exact source `748181d00be658835639513cc7c9bc34331fb3ff`. The first cross-process test attempt used byte-identical replacement documents; both saves were valid under digest-based compare-and-save. The corrected child writer submits a distinct one-revision candidate. The named OS mutex is retained as the same-host coordination primitive. The adapter is still not qualified as a general durable storage service. Remaining work:

- The adapter exposes an injectable `ICorridorRouteGhostLedgerFileOperations` boundary. Assertions inject failure before temporary-file creation, during a partial write, after flush but before rename, during backup replacement, and during primary replacement. They verify the last committed primary remains readable, failed saves do not produce a digest, temporary files are cleaned up, and backup recovery preserves both the good backup and corrupt primary.
- A separate-process test launches two independent .NET writer processes with the same expected digest but a different candidate document, and requires exactly one commit and one stale-writer rejection. This tests cooperating processes on the CI host; it does not establish behavior on network filesystems or across machines.
- Multi-OS CI now verifies the expanded adapter assertions on Ubuntu 24.04, macOS 15, and Windows 2025. This does not establish filesystem-specific atomicity or crash guarantees.
- Document the actual atomic-replacement and flush guarantees for each supported filesystem/platform; do not claim power-loss durability beyond those guarantees.
- Add an explicit restore operation only if callers need automatic repair after a recovered load. Current behavior reports the backup and preserves corrupt primary bytes rather than repairing automatically.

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
- Inject failures before temp write, during write, after flush, during backup, and during replacement; the current candidate contains these cases, pending CI confirmation on the supported hosts.
- Corrupt the primary and prove explicit backup recovery; corrupt both and prove a hard failure with no empty-ledger substitution.
- Exercise two competing writers and prove exactly one compare-and-save succeeds.
- Run the expanded adapter tests on each supported host OS; do not infer cross-platform atomicity from one environment.
- Keep browser acceptance green and verify the browser project has no reference to the host persistence assembly.

## Current qualification candidate

At exact source `099331f17b0d65fba52c32c0811f371b855a1667`, Simulation [#473](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636061) passed the .NET 10 build and expanded assertion suite on Ubuntu 24.04, macOS 15, and Windows 2025. The independent-process assertion requires one successful writer and one process whose error explicitly contains the stale-digest rejection; all fault-injection and recovery-preservation cases passed. Pages [#752](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329) passed static validation, source-derived scenario projection, WebAssembly publishing, and live Chromium acceptance; artifact [16637323938](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329#artifacts) uploaded (20,551,399 bytes; SHA-256 `f41aeb867bf7d3aea71646c80e994307bb5831a9d8482269f7556f81ff6388b7`). The deployment gate and deploy job were skipped on `development`; public Pages was not changed. These results do not prove power-loss durability or filesystem-specific crash semantics.

## Verification evidence

At exact development source `235d4153bc3c22ad51164fe051be0ca1f15c3a4c`, Simulation [#49014194191](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194191) passed the .NET 10 build and deterministic assertions, including multi-revision file round-trip, create-only refusal, stale-digest rejection, corrupt-primary backup recovery, both-corrupt fail-closed behavior, and competing in-process writers. The unchanged assertion suite then passed on all three CI hosts at exact development source `f22c5dca9f0add5e9f821413a76c82218a8cc10b`: Simulation [#465](https://github.com/TrentBest/ConstructorBots/actions/runs/49015777563), with Ubuntu 24.04, macOS 15, and Windows 2025 jobs all successful. Pages [#49014194414](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194414) passed static experience validation, source-derived scenario projection, WebAssembly Fabrication Yard packaging, live Chromium acceptance, and artifact upload [16634011233](https://github.com/TrentBest/ConstructorBots/actions/runs/49014194414#artifacts) (20,554,885 bytes; SHA-256 `c14eccdf8be5879588ac831022907f833ebd2b47b1d73babce78b489e8a8910e`). Deployment was skipped on `development`.

The Browser project does not reference ConstructorBots.Persistence; Persistence references Simulation only. The Pages artifact contains Browser/Experience/Simulation, not the host adapter. Cross-process tests, injected I/O failure tests, and filesystem-specific power-loss guarantees remain open. Multi-OS execution of the existing deterministic suite is now verified, but it does not establish platform-specific atomic replacement or power-loss guarantees. See [the codec verification record](CORRIDOR_ROUTE_GHOST_LEDGER_CODEC_VERIFICATION.md) for the earlier codec-only validation.
