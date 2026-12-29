# How a game goes

## Before the first day

```mermaid
flowchart TB
    M[Menu] --> G[Size of the galaxy<br/>60, 100, 200 or 300 systems]
    G --> S[Species<br/>one of 4]
    S --> P[Past<br/>one of 5]
    P --> T[State<br/>one of 4]
    T --> N[Seed]
    N --> W[(A new galaxy)]
    W --> D[Everybody starts at home,<br/>and the clock is stopped]
```

The same seed and choices always make the same galaxy. Rivals are dealt a past, a state and a character.

## The clock

One step is one day, a month has 30 days and a year 360. The clock can be stopped, or run at 5, 15 or 60 days a second or as fast as the computer can. It stops by itself when something needs you, and you can give orders while it stands.

## The years

```mermaid
timeline
    title A long game, by years
    Beginning : Year 0, your home world and the first surveys
              : Years 2 to 16, five chairs open one after another
              : Year 3, the story of your past begins
              : Year 5, pacts can be offered
              : From year 6, other stories begin
    Growth : From year 8, raiders look for rich colonies
           : Year 25, the Moot meets for the first time
           : About year 45, first trouble with a region
    Weight : Schools of technology
           : Wars with an aim, laws for all
           : Regions may leave
    End : Years 90 to 110, the duskwings stir, or from 60 if somebody shines too much
        : From then on, the Threshold can be built
        : 4 years later, they fly
        : 6 years to hold the crown or the open way
```

These are the usual moments. "About 45" was measured between bots; the others are rules.

## Phases

```mermaid
stateDiagram-v2
    [*] --> Opening
    Opening --> Expansion: neighbours known, first colonies
    Expansion --> Balance: borders meet
    Balance --> Balance: wars, pacts, laws, regions that leave
    Balance --> Dusk: the duskwings stir
    Dusk --> Race: somebody builds the Threshold or wears the crown
    Balance --> Race: somebody holds 55 % of the systems
    Race --> Dusk: the others stop them
    Race --> [*]: victory
```

The phases are a way to read the game: no rule switches them.

## Ways to win

```mermaid
flowchart TB
    Q{How?}
    Q -->|By weight| D[Hold 55 % of the systems]
    D --> D1[Wear the crown for six years<br/>it does not count while the duskwings fly]
    Q -->|By work| T[34 technology levels,<br/>and the duskwings have stirred]
    T --> T1[Raise the five stages of the Threshold]
    T1 --> T2[Keep the way open for six years]
    Q -->|By being the last| L[No other empire is alive]
    D1 --> V([Victory])
    T2 --> V
    L --> V
```

See [The end](The-End.md) for the details. Between bots, the last measured games ended by the crown in 75 to 80 % of the galaxies of 60 systems, and by the Threshold in 65 % of those of 100 ([ADR 28](https://github.com/Sebas1705/Space4X/blob/main/docs/adr/0028-an-end-that-is-played.md)).

## Help on the way

A guide of your own species looks at your game and says one thing to do next, with the real button lit. It has no script, so it never sends you back, and it can be hidden.

---

[All pages](Home.md) · Next: [Your empire](Your-Empire.md)
