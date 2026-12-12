# Route-ghost ledger storage boundary

**Status:** Host-side file adapter, failure injection, independent-process writer contention, and CI execution qualified on Ubuntu 24.04, macOS 15, and Windows 2025. Filesystem-specific crash and power-loss guarantees remain unqualified.  
**Owner:** ConstructorBots  
**Date:** 2026-12-12

## Decision

Keep `CorridorRouteGhostLedgerCodec` as a pure serialization/reconstruction component in `ConstructorBots.Simulation`. Put host-file persistence behind the separate `ConstructorBots.Persistence` assembly. The browser-hosted Simulation and Experience assemblies must not depend on desktop filesystem APIs.

The codec owns the meaning and validation of a versioned ledger document. The storage adapter owns byte placement, replacement coordination, and recovery evidence. Neither layer owns Physics feasibility, construction approval, or live TrackNetwork mutation.

## Implemented host-side adapter

`FileCorridorRouteGhostLedgerStore` accepts a primary file path and uses sibling `.bak` and `.lock` files.

1. **Load:** `Load()` reports a missing document explicitly when neither primary nor backup exists. Otherwise it validates the primary through the codec, or falls back to the backup and sets `RecoveredFromBackup`. The snapshot includes the SHA-256 digest of the exact UTF-8 document bytes and the codec schema version.
2. **Create:** `Create(ledger)` writes only when neither primary nor backup exists. Existing state is never silently overwritten.
3. **Compare-and-save:** `CompareAndSave(ledger, expectedCurrentDigest)` validates the current document and compares its digest while holding the coordination lock. A stale writer is rejected; there is no last-writer-wins path.
4. **Replacement:** candidate bytes are written to a unique temporary file in the destination directory, flushed with `Flush(true)`, and moved over the destination. Same-directory replacement avoids exposing a partially written destination, but exact atomicity and crash behavior remain filesystem/platform dependent.
5. **Backup/recovery:** when the primary is valid, its exact bytes are written to the backup before replacing the primary. If a load recovered from backup, a subsequent save preserves that known-good backup rather than copying corrupt primary bytes over it. Corrupt primary bytes remain untouched for diagnosis.
6. **Coordination:** a named OS mutex derived from the canonical primary path provides same-host cross-process exclusion. A sibling `.lock` file is also opened while the mutex is held as an inspectable coordination artifact; it is not the exclusion primitive. Waits are bounded and fail closed.
7. **Failure semantics:** save methods return the candidate digest only after replacement completes. I/O exceptions propagate; a failed operation is not reported as committed.

The adapter is local host-file persistence for the route-ghost ledger only. It is not general world/session save-load, cloud synchronization, distributed consensus, multiplayer storage, or automatic repair of damaged primary files.

## Verified qualification

At exact development source `099331f17b0d65fba52c32c0811f371b855a1667`, Simulation [#473](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636061) passed the expanded .NET 10 assertions on Ubuntu 24.04, macOS 15, and Windows 2025. The suite injects failures before temporary-file creation, during partial write, after flush, during backup replacement, and during primary replacement; it verifies preservation of committed data and backup recovery. Two independent .NET writer processes compete with the same expected digest and distinct candidates; exactly one commits and the other receives an explicit stale-digest rejection. Pages [#752](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329) passed static validation, source-derived scenario projection, WebAssembly publishing, and live Chromium acceptance. Artifact [16637323938](https://github.com/TrentBest/ConstructorBots/actions/runs/49023636329#artifacts) uploaded (20,551,399 bytes; SHA-256 `f41aeb867bf7d3aea71646c80e994307bb5831a9d8482269f7556f81ff6388b7`). Deployment was skipped; public Pages was not changed.

The tests exercise multi-revision round-trip reconstruction, create-only refusal, stale-digest rejection, corrupt-primary backup recovery with damaged bytes preserved, both-corrupt fail-closed behavior, and competing independent writer processes. Fault injection covers failure before temporary-file creation, partial write, after flush, backup replacement, and primary replacement. The cross-platform CI matrix establishes that these assertions execute successfully on the listed CI hosts; it does not prove identical filesystem semantics on every filesystem or deployment environment.

## Remaining limits and next boundary

- No claim of power-loss durability, filesystem-independent atomic replacement, or crash consistency beyond the behavior established by the selected host filesystem and APIs.
- No network-filesystem, cross-machine, cloud, or distributed locking guarantee.
- No automatic restore/repair operation; recovery is reported and corrupt primary bytes are preserved.
- No general world save/load, simulation-session persistence, or persistence of construction projects, inventory, vehicles, or economy state.
- No browser storage dependency; the Pages artifact excludes the host persistence assembly.

Before making broader durability claims, qualify the exact supported filesystem/platform combinations and their documented replacement/flush semantics. Treat any new restore operation as a separate contract with explicit recovery and audit behavior.

## Architecture boundary

The Browser project does not reference `ConstructorBots.Persistence`; Persistence references Simulation only. The Pages experience demonstrates the in-browser Simulation separately from the host-side route-ledger persistence adapter. Authored corridor intent, preview/commit history, host-file persistence, and physical construction/Physics evaluation are distinct capabilities. Saving a route ledger does not make its geometry feasible or construct a road.
