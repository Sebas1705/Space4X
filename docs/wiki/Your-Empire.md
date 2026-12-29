# Your empire

## Who you are

```mermaid
flowchart LR
    E((Your empire))
    E --- Sp[Species<br/>one rule of its own]
    E --- Pa[Past<br/>another start, a rule for ever<br/>and a story]
    E --- St[State<br/>how it is ruled,<br/>can be changed in peace]
    E --- Pe[People<br/>five chairs around your table]
    E --- Re[Regions<br/>far colonies with a will]
```

| Species | Their rule |
| --- | --- |
| **Sedari**, one mind | Nobody turns autonomist and no region asks, but all feel each system lost |
| **Okhul**, ore eaters | They eat ore, not food |
| **Velim**, at home anywhere | They settle worlds where nobody else would |
| **Tarrow**, shipborn | Ships that rest inside the border bring ore |

| Past | What it changes |
| --- | --- |
| Those who stayed | A great home world that makes more; colonies grow slowly |
| Two cradles | Two home worlds; together they think faster, and losing one hurts |
| The long convoy | Cheap and quick colonies with more people; a small home |
| The second time | Three technologies at the start; empty systems keep teaching |
| The closed sky | Six ships at the start, cheaper to keep at home; a strong defence |

| State | Its rule | What it asks |
| --- | --- | --- |
| **Helm** | The talents at the table count more | Whoever leaves the table leaves a hole; distance weighs more |
| **Round** | Calmer regions, and room for a third partner | It never begins a war; less insight |
| **Ledger** | Stores of power and ore earn interest | Dearer ships |
| **Watch** | Conquest pays, and truces are short | A long peace makes it restless; less insight |

## The economy

```mermaid
flowchart TB
    Pop([People]) --> F[Farms] --> Food[(Food)]
    Pop --> M[Mines] --> Ore[(Ore)]
    Pop --> R[Reactors] --> Power[(Power)]
    Pop --> I[Institutes] --> Insight[(Insight)]
    Food --> Eat[Feeds the people]
    Ore --> Build[Pays for facilities, ships,<br/>claims and colonies]
    Power --> Up[Keeps facilities<br/>and fleets running]
    Insight --> Tech[Learns technologies,<br/>which improve all the rest]
```

A colony is ordered by hand or run by a **governor** with a policy (growth, industry or science) and a monthly budget, who always says why it acted or waited. Every world but your home has a **nature** that rewards one way to build: see [The galaxy](The-Galaxy.md).

## Technology

Twelve technologies have three levels each. Eight of them open into two **schools** at their second level, and following one closes the other for ever. A technology costs 35 % less while your empire lives through what it is about.

```mermaid
flowchart LR
    CE[Closed ecology] --> GC[Gene clinics]
    CE --> AS[Arcology shells]
    CE -.- s1{{Seed fleets or deep gardens}}
    DB[Deep boring] --> SF[Swarm foundries]
    DB --> LH[Layered hulls]
    DB -.- s2{{Roaming drills or core taps}}
    SF -.- s3{{Mass yards or master builders}}
    LH -.- s4{{Salvage crews or bastions}}
    PL[Plasma loops] --> FO[Focused optics]
    PL --> RD[Relay depots]
    PL -.- s5{{Beacon grid or lance batteries}}
    SA[Shared archives] --> CC[Civic charters]
    SA --> DD[Drift drives]
    SA -.- s6{{Open libraries or sealed vaults}}
    CC -.- s7{{Common voice or strong centre}}
    DD -.- s8{{Far scouts or war couriers}}
```

Solid arrows are requirements; dotted lines lead to the two schools of a technology.

## The people at your table

Five chairs open in years 2, 5, 8, 12 and 16: stores, routes, archive, voice and navy. Three people want each one.

```mermaid
stateDiagram-v2
    [*] --> Candidate
    Candidate --> Seated: you choose, or the first sits after a year
    Seated --> Seated: gains skill, trusts you more or less
    Seated --> Quarrel: two rivals at the table
    Quarrel --> Seated: you take a side, or offend both
    Seated --> Gone: old age, lost trust or dismissed
    Gone --> [*]
```

Trust decides how much of a talent reaches you: half with none, all of it in the middle, half as much again at the top. It moves with what you do, because each person has one of four **creeds** that like and hate different deeds.

## Regions

Colonies four or more jumps from the capital gather around a seat. Each region has a **tension** from 0 to 100, which moves slowly towards what life there is like.

```mermaid
stateDiagram-v2
    [*] --> Calm
    Calm --> Asks: tension reaches 40
    Asks --> Calm: you build, guard, lower the levy or give a voice
    Asks --> Promise: you promise work or a guard
    Promise --> Calm: kept
    Promise --> Asks: broken, worse than a refusal
    Asks --> Warns: tension reaches 75
    Warns --> Calm: it is heard in time
    Warns --> Leaves: tension reaches 100
    Leaves --> [*]: a new empire is born
```

A region that leaves takes its worlds, its share of the stores and a militia. The other regions watch what you give: whoever is always generous finds that all of them ask for more.

---

[All pages](Home.md) · Next: [The galaxy](The-Galaxy.md)
