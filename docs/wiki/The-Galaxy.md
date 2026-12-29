# The galaxy

A galaxy has 60 to 300 systems joined by lanes. Fleets move along the lanes, and each system has from none to three worlds, apart from the homes.

## From a star to a colony

```mermaid
flowchart TB
    U[Unknown star] -->|survey, about 60 days| K[Known system]
    K -->|one in three| F[A find to decide]
    K -->|claim, ore and about 150 days| O[Your system]
    K -->|somebody lives there| D[Speak with them]
    O -->|colonise, ore and about 300 days| C[Colony]
    C -->|far from the capital| R[Part of a region]
```

These are the base times; technologies, people and pasts change them.

## Natures of the worlds

| World | What it asks for |
| --- | --- |
| Cradle, the homes | Nothing |
| Ocean | A mix: no kind of facility above 40 % |
| Desert | One kind, up to 85 % |
| Ice | One reactor for every three other facilities |
| Jungle | At least 60 % of the ground left wild |
| Rock | 60 % mines |
| Lava | 80 % reactors and mines |
| Toxic | 50 % institutes |
| Gas | 80 % reactors and institutes |

How well a colony fits is its **accord**. Without it, facilities make 85 % of the usual; with all of it, 125 %, or 110 % on harsh worlds. A jungle works in its own way: people live off the wild ground.

## Finds

```mermaid
stateDiagram-v2
    [*] --> Signal: later in the game
    [*] --> Found: a first survey
    Signal --> Found: an explorer studies it
    Found --> Decided: you answer
    Found --> Decided: after a year, the last answer is taken
    Decided --> [*]: a gain, a loss or something that lasts
    Decided --> Signal: some lead to another
```

You see the cost, the odds and the results before choosing. The last answer is always free.

## Stories

There are 21 stories: 16 that can be dealt to anybody, 11 to each empire, and one for each of the five pasts. An empire lives at most three at once.

```mermaid
flowchart TB
    S((Signal)) --> C1[Chapter 1]
    C1 -->|answer A| C2[Chapter 2<br/>years later]
    C1 -->|answer B| C3[Another chapter]
    C1 -->|leave it| X([The end])
    C2 --> C4[Last chapter<br/>decades later]
    C3 --> C4
    C1 -. leaves a mark .-> M[(What you did)]
    M -. opens an answer that nobody else has .-> C4
```

This is the shape of a story, not one of them. Each is a file in [`content/stories`](https://github.com/Sebas1705/Space4X/tree/main/content/stories) with its rules and its words in both languages.

## Who lives there

| | Peoples without ships | Raiders | Guardians |
| --- | --- | --- | --- |
| **How many** | One for each empire at the start | Two bands | Two |
| **What they do** | Trust whoever treats them well | From year 8, rob whoever is near, rich and badly guarded | Keep a place that gives a bonus |
| **In peace** | Gifts, teachers, a guard or quiet | Pay them, or hire them against a rival | Listen three times |
| **By force** | Half of them die, and everybody who knows thinks worse of you | A fleet breaks their lair | The place gives half |
| **In the end** | They may join you with their star | They stop | They let you claim the place |

```mermaid
flowchart TB
    M[An explorer meets them] --> A{Approach}
    A -->|gift, teach, wait| T[Trust grows]
    T --> Fr[You are their best friend:<br/>a bonus]
    Fr -->|a border and enough trust| J[They join you]
    A -->|defy| W[Your fleet attacks]
    W --> B[Broken:<br/>less is left]
```

---

[All pages](Home.md) · Next: [War and diplomacy](War-and-Diplomacy.md)
