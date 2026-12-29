# Space4X, explained

Space4X is an original space strategy game for one player: you explore, claim, build, bargain and fight across a living 3D galaxy, against empires that follow the same rules as you. What sets it apart is that **you can really delegate**: any part of your empire can be handed to an adviser and taken back at any time.

This wiki explains the idea, how a game goes and how it is built, with diagrams. It describes version 0.2.0. How to install and play is in the [README](https://github.com/Sebas1705/Space4X#readme).

```mermaid
flowchart TB
    You([You]) -->|orders| Empire
    You -->|hand over areas| Advisers
    Advisers -->|the same orders| Empire
    Empire <-->|pacts, bargains, wars| Rivals[Other empires]
    Empire <-->|gifts, raids, lessons| Folk[Inhabitants of the galaxy]
    Empire <-->|demands and answers| Regions[Its own regions]
    Dusk[Duskwings] -->|fly to whoever shines most| Empire
    Empire --> End{Win}
    End --> Crown[Hold 55 % of the systems<br/>for six years]
    End --> Threshold[Complete the Threshold,<br/>a way out of the galaxy]
```

## Pages

| The game | |
| --- | --- |
| [The idea](The-Idea.md) | What the game wants to be, and what you do in it |
| [How a game goes](How-a-Game-Goes.md) | From the menu to the end: setup, timeline and ways to win |
| [Your empire](Your-Empire.md) | Species, pasts, states, people, economy, technology and regions |
| [The galaxy](The-Galaxy.md) | Worlds, finds, stories and those who live there |
| [War and diplomacy](War-and-Diplomacy.md) | Fleets, battles, war aims, bargains, pacts and the Moot |
| [The end](The-End.md) | Duskwings, the crown and the Threshold |

| How it is built | |
| --- | --- |
| [Architecture](Architecture.md) | Projects, threads, and how an order travels |
| [The simulation](The-Simulation.md) | What happens in a day, the data, determinism and saves |
| [Interface and art](Interface-and-Art.md) | Pages, 3D stages, models made by programs, sound |
| [Quality and releases](Quality-and-Releases.md) | Tests, the runner, the self-check, packages and updates |

## Where it stands

It is an early public base. Bots have played thousands of games to balance it, but hardly any person has, and it was only measured on one fast PC. What is still missing is in [`gaps.md`](https://github.com/Sebas1705/Space4X/blob/main/docs/gaps.md), and the reason behind each decision in the [decision records](https://github.com/Sebas1705/Space4X/tree/main/docs/adr).

> When this wiki and the code disagree, the code is right. All values come from [`content/core.json`](https://github.com/Sebas1705/Space4X/blob/main/content/core.json).
