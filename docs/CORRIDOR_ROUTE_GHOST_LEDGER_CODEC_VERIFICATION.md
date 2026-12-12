# Route-ghost ledger codec: latest verification

**Verified 2026-12-12 at exact development source** `9c9fb97df2791379df2a2c259d1634798a1584ca`.

- Simulation [#461](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217481) passed: .NET 10 build and deterministic domain assertions, including exact JSON stability after deserialize/serialize and continuity of geometry and identity assignments between adjacent revisions.
- Pages [#742](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217810) passed static experience assembly, deterministic scenario projection, .NET WebAssembly Fabrication Yard packaging, live Chromium acceptance, and artifact upload.
- Pages artifact: [16632309075](https://github.com/TrentBest/ConstructorBots/actions/runs/49012217810#artifacts), 20,548,154 bytes, SHA-256 `d2c4b7292629da87297fc74c1c85644dc684f13bbcd30c4531434bb6f61c7dff`.
- The deployment guard and deploy job were skipped on `development`. This is a validated Pages artifact, not a live publication.

The additional regression checks establish that the codec's serialized representation is deterministic and that the reconstructed revision chain is contiguous at the geometry and identity layers—not merely at its revision number and receipt count.

**Scope remains deliberately bounded:** the codec serializes and deterministically reconstructs the in-memory, single-writer ledger. It does not provide durable storage, file I/O, atomic replacement, backup/restore, crash recovery, locking, or multi-writer coordination. Those require a separate host-side persistence boundary; the browser-hosted Simulation must not acquire a desktop-filesystem dependency.
