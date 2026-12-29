# The simulation

`Space4X.Sim` is a plain library: given a seed and a list of commands it always plays the same game. One call to `World.Step()` is one day.

## A day

```mermaid
flowchart TB
    S([Day + 1]) --> F[Fleets move and are supplied]
    F --> B[Battles]
    B --> D[Duskwings, then inhabitants]
    D --> G[Sieges and projects]
    G --> C[Colonies: queues every day,<br/>one review a month]
    C --> M[The Moot]
    M --> M1[Once a month: laws that share,<br/>first meetings, healing]
    M1 --> E[Each empire closes its month:<br/>stores, research, regions, people]
    E --> R[Banners fill and march]
    R --> V{Once a month:<br/>has somebody won?}
    V -->|no| S
    V -->|yes| W([Victory])
```

Colonies and empires do their monthly work on different days, so that no day costs much more than another.

## What it remembers

```mermaid
classDiagram
    class World {
        Seed
        Day
        Winner
        Submit(command)
        Step()
        Checksum()
    }
    class StarSystem {
        Owner
        Lanes
        Siege
        Scar and wrecks
    }
    class Planet {
        Size
        Habitability
        Ground
        Richness
    }
    class Colony {
        Owner
        Policy and budget
        Stability
        Facilities
    }
    class PopGroup {
        Species
        Leaning
        Amount
    }
    class Empire {
        Species, past, state
        Stock and income
        Techs
        Wars, pacts, regard
    }
    class Fleet {
        Ships
        Path
        Supply
    }
    World *-- StarSystem
    World *-- Planet
    World *-- Colony
    World *-- Empire
    World *-- Fleet
    World *-- Dweller
    World *-- Treaty
    World *-- Swarm
    World *-- Moot
    StarSystem o-- Planet : by number
    Planet o-- Colony : by number
    Colony *-- PopGroup
    Colony *-- Order
    Empire *-- Region
    Empire *-- Person
    Empire *-- Banner
    Empire *-- Find
    Empire *-- Tale
    Empire *-- Bargain
    Empire *-- Work : Threshold
```

Only the main fields are shown. People are groups with an amount and not individuals, so a month costs the same with a thousand people or a million.

## Why it always gives the same result

```mermaid
flowchart TB
    Seed[Seed] --> R
    Purpose[Purpose of the roll] --> R
    Who[Who rolls] --> R
    Day[Day] --> R
    R[Hash] --> N[A random number]
    N --> W[World]
    Cmd[Commands] --> W
    W --> K[Checksum]
    K --> T{Same as the golden one<br/>on Windows and Linux?}
```

- Only integers, in thousandths. An overflow is an error and not a wrong number.
- A random number depends on what it is for, so a new kind of roll does not change the others.
- Clocks, `Random` and floating-point maths are forbidden by an analyser, not by a promise.

## Saves

```mermaid
flowchart TB
    W[World] -->|Sync: one description<br/>of every field| B[Bytes]
    B --> H[Checksum]
    B --> Z[Compressed]
    Head[Header: format, hash of the rules,<br/>player and handed-over areas] --> File[(Save)]
    H --> File
    Z --> File
    File -->|written aside first,<br/>then renamed| Safe[The old save is never half written]
```

The same `Sync` writes, reads and hashes, so a forgotten field is caught by the tests. A save made with other rules or another format is refused: that is why saves may stop working from one version to the next.

## Content

| File | What it holds |
| --- | --- |
| `content/core.json` | Facilities, ships, species, technologies, finds, demands, creeds, states, pasts, war aims, motions, inhabitants and all values |
| `content/stories/*.json` | One story in each file, with rules and words |

The loader checks them before a game begins: a story that goes back, or a chapter to which nothing leads, is refused.

---

[All pages](Home.md) · Next: [Interface and art](Interface-and-Art.md)
