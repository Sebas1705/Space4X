# The idea

A large empire usually means more clicks, not better decisions. Space4X tries the opposite: the empire grows, and what you decide grows with it, while the routine can be handed over.

## Five pillars

```mermaid
mindmap
  root((Space4X))
    Delegate for real
      Advisers play by your rules
      Governors with a policy and a budget
      Take any area back at any time
    A living world
      The galaxy is a 3D place
      What moves tells something true
    Decisions with memory
      Stories recall old answers
      Regions remember what you give
      Rivals have opinions
    A fair game
      Bots get no bonus
      Bots use the same orders
      Everything they weigh is public
    An end that is played
      The threat follows the leader
      Others can stop the winner
```

## The loop

```mermaid
flowchart LR
    A[Explore<br/>survey stars, study signals] --> B[Expand<br/>claim systems, settle worlds]
    B --> C[Develop<br/>facilities, research, people]
    C --> D[Deal<br/>bargains, pacts, votes, wars]
    D --> A
    C --> E[Trouble at home<br/>regions, quarrels, shortages]
    E --> C
    D --> F[The end<br/>duskwings, crown, Threshold]
```

Every step can be played by hand or handed over. The ten areas are independent of each other:

```mermaid
flowchart TB
    subgraph Hand["You can hand over"]
        direction LR
        R[Research]
        S[Surveys]
        X[Expansion]
        C[Colonies]
        Y[Shipyards]
        D[Diplomacy]
        F[Fleets]
        I[Finds]
        G[Regions]
        P[People]
    end
    Hand --> Bot[The bot plays only those areas,<br/>with the orders you would give]
    Bot --> Rules[(The same rules)]
    You([You]) -->|everything else| Rules
```

Hand over everything and you watch a bot play your empire. Hand over nothing and you play it all yourself.

## What a player decides

| Often | Now and then | A few times in a game |
| --- | --- | --- |
| What to do with a find | Who sits at your table | Species, past and state |
| Where to settle and what to build | A demand of a region | A school of technology, which closes its rival |
| What to research | A bargain or a vote | What a war is for |
| Where a banner goes | A chapter of a story | How to face the duskwings, and how to win |

## What it is not

- It is not a copy. The names, texts, numbers and art are its own.
- It is not finished. There is no multiplayer, although the simulation was built so that it could have it.

---

[All pages](Home.md) · Next: [How a game goes](How-a-Game-Goes.md)
