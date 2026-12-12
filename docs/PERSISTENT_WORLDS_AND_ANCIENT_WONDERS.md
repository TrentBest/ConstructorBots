# Persistent Worlds, Ancient Constructors, and the Long War

**Status:** Owner-established game direction · map-session catalog partially implemented · durable world persistence and simulation-time pause remain unimplemented
**Domain owner:** ConstructorBots
**Narrative coordinator:** StoryBuilder
**Destination:** `constructorbots-execution`

This document records the owner's direction and design contracts for persistent multi-map play, map-specific ancient constructors, recoverable ancient wonders, and the continuing war between two factions. Its current-truth sections distinguish verified implementation slices from future work.

## 1. The long war is still happening

The lost age was not a peaceful civilization that simply disappeared. Two great factions have fought a war that has continued across millennia. Their machines, infrastructure, doctrines, and strategic wonders remain scattered throughout the worlds players explore. The war's history is ancient; its consequences are current.

The two factions must be distinct in shared history, visual language, engineering philosophy, and strategic behavior. Their identities, names, chronology, causes, and present-day forms are StoryBuilder canon decisions. ConstructorBots owns how factions affect map generation, opponents, discovery, restoration, combat, rewards, and simulation state.

Do not assume that every ruin belongs to one side, that all records are truthful, or that every map contains both factions in equal measure. Map-local evidence may contradict shared accounts until canon resolves it.

## 2. Persistent map worlds

A player may maintain progress on any number of available maps and switch between them.

- Each map is a distinct persistent world with a stable map identity and its own authoritative state.
- Switching away pauses that map. Its vehicles, ancient constructors, inventories, structures, projects, opponents, and discoveries remain where they were; they do not disappear, reset, transfer, or continue simulating while inactive.
- Returning resumes the saved world from its paused state under the applicable simulation/save version rules.
- Map-local resources, discoveries, ancient lineages, restoration state, construction projects, and opponent state remain attached to that map.
- A map's seed or generation identity, rules version, save schema, and progression identity must be recorded so a world can be reproduced or restored deterministically.
- The player's global profile may hold map availability, shared account progression, and explicitly global rewards. It must not become a hidden container that silently moves map-bound entities or resources between worlds.

**Pause means pause.** No offline production, resource extraction, combat, decay, upkeep, or opponent advancement should occur while a map is inactive unless a future, explicit, tested game rule says otherwise. Merely switching maps is not an in-world passage of time.

Map-local state and profile-wide state must be separate contracts. Save/restore, schema migration, interrupted switching, and recovery need tests before persistent multi-map play is advertised.

## 3. Map access and progression

The map catalogue may contain:
- Maps available from the beginning.
- Maps unlocked through demonstrated progression, achievements, discoveries, or other earned requirements.
- Optional maps available behind a small, clearly disclosed purchase.

Availability is a gate on entering a map, not a reason to erase, weaken, or confiscate progress on maps the player already owns. A purchased map should remain available to the purchasing account under the platform's entitlement rules. The game must not disguise a paid map as an earned unlock or imply that a small purchase is required to preserve an existing world.

The actual map count, unlock requirements, pricing, storefront/platform, refund behavior, and whether purchased maps grant any gameplay advantage remain open decisions. No monetization, payment, or entitlement implementation is claimed.

## 4. Ancient constructors belong to the world

Ancient constructor machines are a core part of the game world, not optional background dressing and not a generic global loot table.

- Ancient constructors are distributed across maps and discovered at world locations.
- Each map declares its own roster, discovery sites, lineage, condition, provenance, and restoration possibilities.
- Some constructors are unique to a specific map and are not portable or functional on other maps.
- Cross-map operation must never be assumed. A machine's compatibility scope is explicit: map-bound, map-archetype compatible, or genuinely portable only where designed and tested.
- A map-bound ancient remains with its world when the player switches maps. It pauses with that world and is present when the player returns.
- Restoration is a meaningful construction/logistics undertaking: survey and identify the machine, obtain compatible materials and parts, satisfy prerequisites, deliver machinery and crews, perform work, and record completion.
- A restored ancient constructor should expose its capabilities through ordinary inspectable game rules. It must not receive privileged transitions or generate unaccounted resources.

An ancient constructor may be a mobile construction machine, stationary fabrication system, specialist facility, or another explicitly typed world entity. Those categories should emerge from concrete roster entries and tested use cases, not a premature generic framework.

## 5. Ancient wonders and empire improvement

The player can discover and restore ancient wonders. These are consequential strategic inheritances that typically improve identifiable aspects of the player's empire.

A wonder's effect must be explicit and inspectable. Examples of possible effect domains—not approved balance values or implemented features—include:
- More efficient or capable construction in a declared scope.
- Improved logistics throughput, storage, routing, or transfer capability.
- New or improved production processes.
- Better research, surveying, or access to a defined class of technology.
- Defensive, repair, or resilience capabilities.
- New specialist constructor capabilities or compatible ancient modules.

Every wonder must declare:
- Stable identity, map provenance, ancient faction/lineage attribution where known, and discovery state.
- Restoration prerequisites, material manifests, work, risks, and completion record.
- The host or empire subsystem it affects.
- Whether its effect is map-local, shared across the player's empire, or account-wide.
- Exact modifier/effect data, stacking and conflict rules, upkeep/energy/durability where applicable, and removal or loss behavior.
- Whether opponents can discover, contest, capture, disable, or restore it.

A map-local wonder must not silently grant a universal bonus on unrelated maps. A global empire benefit must be explicitly designed, represented in profile-level progression, and tested across map switching. Restoring a wonder must not duplicate rewards when a save is replayed or restored.

## 6. Factions, conflict, and ancient inheritance

The two factions' war is a continuing strategic condition, not merely a historical cutscene. Their surviving installations, constructor lineages, doctrines, contested sites, and active forces shape the worlds. The player may encounter the consequences of the war while building an empire.

The simulation owner must decide how faction presence is represented: map control, hostile forces, rival construction, contested restoration sites, faction-specific machines, or other explicit mechanics. Both factions must obey the same underlying simulation rules; asymmetry belongs in declared capabilities, orders, starting conditions, and objectives rather than privileged state transitions.

StoryBuilder owns the names, shared chronology, cultural distinctions, contested historical records, and narrative continuity. ConstructorBots owns faction state, opponent policy, map distribution, restoration outcomes, and all mechanics.

## 7. Implementation sequence

1. Define stable map identity, map catalogue, profile/map state boundary, and explicit pause/resume semantics.
2. Add deterministic map save/restore with schema identity and round-trip/recovery tests before promising persistence.
3. Define faction and ancient-lineage records as map data; begin with a small named fixture.
4. Define one concrete ancient constructor entry with map-bound compatibility and a discovery record.
5. Implement one restoration project using existing physical inventory, cargo, construction, and work contracts.
6. Implement one ancient wonder with a typed, inspectable effect and a declared map-local or empire-wide scope.
7. Test map switching: inactive map state is unchanged; map-specific ancient entities remain in place; no offline simulation occurs; return restores the exact state.
8. Add faction/opponent contest behavior using ordinary simulation rules and deterministic scenarios.
9. Expand rosters and wonder families only after the data and effect contracts prove extensible.
10. Present only source-derived state in Pages; keep concept art, lore fragments, and planned mechanics explicitly labeled.

## 8. Current truth

**Implemented initial slice:** map-scoped ancient constructor roster registration, faction/lineage provenance fields, idempotent discovery, explicit restoration material commitment, retained partial work, and one-time restoration completion/capability-ID publication. Simulation run [#92](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328454) passed at exact source `a845988c33b3b6fdda2ece8bcc1b703bb28ba194`; Pages run [#202](https://github.com/TrentBest/ConstructorBots/actions/runs/47761328837) validated the same source, ran the scenario, and uploaded the artifact. Deployment was skipped.

**Partially implemented:** WorldMapCatalog provides stable map identities, independent in-memory Simulation instances, active-map selection, starting/progression/optional-purchase access modes, progression and externally verified entitlement recording, and command rejection for inactive maps. Switching retains each map's in-process state.

**Not implemented:** durable multi-map saves, process-restart persistence, a general simulation clock and offline pause/resume, active faction-war simulation, ancient-wonder effect resolution, empire modifiers from wonders, and durable cross-map compatibility enforcement.

The existing simulation does provide reusable foundations—typed inventory, physical cargo receipts, constrained transport, construction machinery delivery, project material/work gates, deterministic events, and finite mine-road service. Those are candidate building blocks, not proof that the ancient-world systems exist.

## 9. Decisions for owner and StoryBuilder

StoryBuilder should propose the two factions' identities and shared history, how their millennia-long war persists, their visual/material/engineering grammar, and how map-local records distinguish fact from propaganda or uncertainty. It should help establish naming grammar for ancient constructors and wonders without assigning game balance.

The owner still needs to decide map catalogue scale, map unlock rules, optional paid-map policy, whether worlds are fully paused or have any explicitly opted-in offline systems, which wonder effects can be empire-wide, how faction control works, and whether ancient entities can be captured or destroyed.

No runtime dependency on StoryBuilder is implied.


## 10. Current implementation boundary — map sessions

`WorldMapCatalog` in `src/ConstructorBots.Simulation/WorldMaps.cs` is the first executable map-session boundary. It registers stable map IDs with independent `Simulation` instances, distinguishes starting/progression/optional-purchase access modes, records explicit progression or externally verified entitlement evidence, and selects one active map. Gameplay commands submitted through `RunActive` or the map-addressed `RunMap` API are routed only to the active map; an explicitly addressed inactive map is rejected before its simulation is exposed. Switching maps changes the selected simulation without replacing the inactive map's in-memory object, so its current assets and inventory remain available when selected again.

This is **session-level in-memory retention**, not a durable save system. The current catalog does not serialize the full simulation, persist map assets across process restarts, provide a background simulation clock, or integrate with a payment provider. Its command boundary prevents catalog-mediated off-map commands; callers must not retain and mutate a `Simulation` reference outside that boundary. Purchase entitlement recording accepts an already-verified receipt identifier and performs no payment processing.

The automated map-catalog assertions cover independent map inventories, active-map routing, explicit inactive-map rejection, locked-map rejection, progression unlock validation/idempotency, optional-purchase entitlement validation/idempotency, and preservation across switching. The map-session slice passed Simulation #97 and Pages #209 at exact source `9f1ba48683f9a5b7e41217be8ac078fdf6a323cf`. Simulation #101 then passed at exact source `1c5812b28b6cbf9e5b52a909ada910f6142f0c7a`; Pages #218 passed at exact source `fd4a496cf5effe9b6e061686dd39a444a9d364c3`, validated a deterministic three-map projection (starting, progression-unlocked, and optional-purchase access with retained inventories), and uploaded the `github-pages` artifact. Deployment was skipped. The projection is a test fixture, not a live player world or durable save. These tests do not prove disk persistence or offline pause/resume.


## Existing named map-catalog fixture — continuity note

The earlier source-derived three-map access fixture used **Ashen Basin** (Starting/Available), **Glass Reach** (Progression/Active), and **Starfall Archive** (Optional purchase/Available). These names are preserved as existing fixture/candidate identities; they are not a finalized canonical campaign roster and do not establish that the original game had only three worlds. The new owner direction calls for at least ten authored world identities at the campaign front door and a deterministic search network initially targeting 100 candidate worlds, with room to scale to several hundred. Do not replace the three existing identities when expanding the catalogue, and do not treat them as the complete ten-world set.
