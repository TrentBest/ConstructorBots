# The Quiet Inheritance
## Background-story proposal for ConstructorBots — Execution

**Status:** Narrative proposal · pending StoryBuilder canon review  
**Experience owner:** ConstructorBots  
**Narrative authority/coordinator:** StoryBuilder  
**Mechanics authority:** ConstructorBots  
**Destination:** `constructorbots-execution`

This document proposes a background story for the visitor experience. It is not established Workshop canon and does not define simulation rules. A first map-scoped ancient-constructor discovery/restoration lifecycle now exists in the headless simulation; durable map persistence, ancient-wonder effects, active faction conflict, and a playable world are not implemented.

---

## The world was not empty

The first survey crews expected an untouched frontier.

Instead, they found a world that had already been measured, cut, connected, and partly built.

Across its surface ran the remains of an immense industrial order: roadbeds ending at empty transfer yards, rail alignments climbing toward bridges that no longer carried freight, excavations descending into sealed levels, and foundations laid out for structures whose purpose had been forgotten. Some deposits had been worked almost to exhaustion. Others remained untouched beneath layers of abandoned infrastructure. The ruins did not form a dead city. They formed the outline of a plan.

The builders were gone.

Their machines were not all destroyed. Some stood dormant beside unfinished work. Some were buried beneath later terrain. Others had been dismantled with care, their components removed and their sites left quiet. The surviving records disagree about the final years. There are no reliable accounts of a single last battle, no universal shutdown order, and no confirmed explanation for the silence.

The survey crews gave the interval a name: **the Quiet**.

They did not know what the builders had called themselves, or whether every ruin belonged to the same people. They only knew that the world had been organized by minds that understood construction as a planetary system: extraction, processing, transport, fabrication, power, maintenance, and expansion were parts of one continuous undertaking.

## The inheritance is a network

The new arrivals did not inherit the old world's working infrastructure. They inherited fragments.

A mine without a route is only a hole in the ground. A refinery without feedstock is a monument. A warehouse without deliveries is an empty room. A bridge is not a shortcut until its materials have been moved, its work completed, and its crossing opened. A construction site cannot progress because a machine is nearby in a ledger; the required equipment must be manufactured, supplied, and physically delivered.

The frontier therefore begins with a modest promise: make one dependable chain work.

A mining machine takes only what its tools and the deposit allow. A vehicle carries only what its storage and route permit. Transfer yards receive real cargo. Refineries change material according to declared processes. Warehouses hold what has actually arrived. Every extension consumes resources, work, energy, and time. When the network fails, the failure has a location and a cause.

From that first chain, a settlement can begin to become an industrial world.

The player is not a chosen hero who commands matter by decree. The player is the planner responsible for making intentions real: reserve the ground, draw the connections, establish the supply, manufacture the crew, deliver the machinery, and keep the work moving. A design may exist long before it can be built. A project may wait without losing its place. The plan can outlive the present shortage.

That is the central tension of ConstructorBots: **the future can be designed before the world can afford to build it.**

## The machines that remember

The ancient constructors are not treasure chests and should not be treated as generic loot.

Each map has its own machine lineages, shaped by the local builders, materials, terrain, and industrial purpose. Their silhouettes, construction marks, names, and discovery stories should make them recognizable as belonging to that world. One map might preserve immense stationary fabricators around a depleted equatorial basin; another might hide mobile survey-constructor families beneath a polar transport lattice; another might contain modular harbor machines distributed through drowned freight districts. These are candidate examples, not approved map canon.

A dormant constructor is evidence of a former capability. What it can do, what it needs, and whether it can be restored belong to the owning game's explicit mechanics. In the story, restoration is a negotiation with the past: survey the site, understand the machine, find compatible materials, rebuild missing systems, and decide what place—if any—it should have in the new network.

Special items and recovered components carry provenance. Their meaning depends on where they came from and what kind of machine or structure can host them. An old component should not grant an unexplained universal bonus. It should reveal a specific piece of the lost industrial language.

## The war that never ended

The lost age's machines were shaped by two great factions whose war did not end with the disappearance of the first builders. Millennia later, the conflict still reaches into the worlds the player explores. Ancient constructors and wonders are scattered through the maps: some are unmistakably tied to one faction, some bear evidence of capture or reuse, and some cannot yet be attributed with confidence.

The factions' names, identities, chronology, doctrines, and present-day forms are deliberately left for StoryBuilder canon review. The game direction is established, but the lore is not yet canon. The war is not only a story about the past; it is an ongoing strategic condition. How it appears in opponent behavior, contested sites, map control, or combat remains a ConstructorBots mechanics decision.

## Worlds that wait

The player can move between any of the available maps while retaining progress in each. An inactive map pauses: its empire, structures, inventory, vehicles, projects, discoveries, ancient constructors, and local conflict remain exactly where they were. Switching maps does not move or erase map-bound machines, and inactive worlds do not quietly simulate production or war in the background.

Some maps may be available from the beginning, others earned through progression, and others offered behind a small optional purchase. Access rules are separate from the persistence of worlds already owned. A map-specific ancient constructor remains part of its map; it is not assumed to work elsewhere. Any wonder whose benefit reaches beyond its home map must declare that scope explicitly.

These are owner-established product rules and design direction, not implemented persistence, map entitlements, or runtime behavior. See [Persistent Worlds, Ancient Constructors, and the Long War](PERSISTENT_WORLDS_AND_ANCIENT_WONDERS.md) for the proposed contract and current gaps.

## The mystery remains open

The Quiet is deliberately unresolved.

Possible evidence may point toward a distributed evacuation, a network-wide failure, a deliberate withdrawal, a long transformation of the builders, or several events that later cultures compressed into one legend. Different maps may preserve incompatible accounts. Some records may be damaged, biased, ceremonial, or written for machines rather than people.

StoryBuilder should decide what is shared historical canon, what remains contested in-world, and what is unique to a map. ConstructorBots should not turn any proposed explanation into a mechanic or simulation constant without an explicit owner decision.

The mystery is not a substitute for the game's strategic loop. It gives the world depth while the logistics system supplies its immediate stakes.

---

## Visitor-facing opening transmission

> **FRONTIER SURVEY / ARCHIVE FRAGMENT**
>
> We were told there would be nothing here.
>
> The first scan found a road beneath the dust. The second found a transfer yard at its end. By the third day, we had mapped the outline of a network large enough to feed a continent—and quiet enough to make every working machine sound like a declaration.
>
> We found no living builders. We found their unfinished work.
>
> The old routes do not move our cargo. The old factories do not fill our stores. Their bridges remain closed, their depots empty, their constructors silent.
>
> So we begin with one mine, one vehicle, one route, and one delivery.
>
> We will not inherit the world by discovering what the old machines could do.
>
> We will inherit it by proving what we can build.

*This transmission is proposed fiction for the experience. It does not describe a verified in-game event or playable scenario.*

---

## Experience beats

1. **The Survey:** arrive above a world whose old infrastructure is visible as a pattern, not yet understood.
2. **The First Mine:** inspect a finite deposit and the limits on what can be extracted.
3. **The Broken Chain:** discover that raw material is useless until a vehicle can carry it to a receiver.
4. **The First Network:** connect extraction, transfer, processing, and storage; show the difference between a planned route and an operational one.
5. **The Worksite:** manufacture construction machinery, deliver it to a real site, and show why work waits for its complete manifest.
6. **The Silent Machine:** reveal a map-specific ancient constructor, discover it, and undertake a physically supplied restoration. The headless discovery/restoration lifecycle is now an initial implementation slice; a visitor-facing playable discovery sequence and wonder-derived empire benefit remain future work.
7. **The Open Horizon:** end on a planetary planning view and the question of what the new builders will choose to make.

## StoryBuilder decisions requested

- Establish or revise the name, chronology, and cultural identity of the lost age.
- Decide whether “the Quiet” is an accepted historical term, a local nickname, or a contested interpretation.
- Define the builders' shared industrial philosophy and recurring material/inscription grammar.
- Establish why the constructors were abandoned—or deliberately preserve competing explanations.
- Define how map-specific lineages differ while remaining part of a coherent shared history.
- Create stable narrative identities for individual ancient constructors only when a map roster is supplied.
- Establish provenance and certainty labels for inscriptions, machine records, eyewitness accounts, and later interpretations.
- Decide which parts of the visitor-facing transmission can become canon and what must remain provisional.

## Ownership and truth boundaries

| Concern | Authority |
|---|---|
| Lost-age canon, chronology, names, places, characters, inscriptions, narrative provenance and continuity | StoryBuilder |
| Map roster requirements, discovery/restoration mechanics, special-item data, costs, work, rewards and simulation events | ConstructorBots |
| Rendering, camera, sound and host presentation | Their owning repositories/hosts |
| Build/test/artifact/deployment evidence | ConstructorBots CI and governed publication workflow |

The initial simulation contract now supports a map-scoped roster, idempotent discovery, explicit material commitment, retained partial work, and one-time restoration completion/capability unlock. It does not yet persist the roster or restored state across process restarts, apply the unlocked capability as an empire modifier, or simulate faction conflict. No narrative link creates a runtime dependency. No Pages illustration proves that a machine, map, or playable world exists.
