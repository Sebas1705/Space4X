# War and diplomacy

## Between two empires

```mermaid
stateDiagram-v2
    [*] --> Strangers
    Strangers --> Peace: borders meet, they say who they are
    Peace --> Pact: both want it, from year 5
    Pact --> Truce: somebody leaves
    Peace --> War: declared, for something
    War --> Truce: aim reached, given in or peace signed
    Truce --> Peace: 10 years, 5 for a Watch
```

- **Regard** is what an empire thinks of another, from −100 to 100. Bargains, gifts, pacts and votes raise it; wars and broken words lower it. Friends give better prices.
- **Partners** trade, open their borders and defend each other. Usually an empire has at most two.
- **Characters**: rivals are hunters, traders, oathkeepers, schemers, recluses or reckoners. It gives them no bonus, only another way to choose, and they tell you openly.

## A bargain

Each side puts one thing on the scales: power, ore, food, a lesson, a system, a truce, a pact, peace, a war against a common enemy or a vote. An empty side is a gift, or a demand.

```mermaid
sequenceDiagram
    actor You
    participant Scales
    participant Rival
    You->>Scales: put something on each side
    Scales->>Rival: what is it worth to you?
    Rival-->>Scales: its price, with its regard for you
    Scales-->>You: lean to one side
    You->>Rival: offer it
    alt they like it
        Rival-->>You: done, and regard grows
    else they do not
        Rival-->>You: refused
    end
```

You see the same number that the rival uses. "What is fair?" finds the least that it would take.

## The Moot

From year 25, while at least three empires are alive, all of them vote on laws that bind everybody, also those who voted against.

```mermaid
stateDiagram-v2
    [*] --> Resting: year 25
    Resting --> Calling: the chair passes to the next
    Calling --> Voting: the chair moves one of eight motions
    Voting --> Resting: passed or failed after a year
    Resting --> Closed: fewer than three empires left
```

The motions: open roads, shared archives, a common chest, dear ships, a long truce, a sanction, a dearer Threshold and a common shield against the duskwings. At most three laws are in force.

## Ships

```mermaid
flowchart LR
    N[<b>Needle</b><br/>gets there first] -->|beats| A[<b>Arc</b><br/>hits hardest]
    A -->|beats| G[<b>Aegis</b><br/>shelters and besieges]
    G -->|beats| N
```

| | Size | Attack | Hull | Speed | Siege | Ore |
| --- | --- | --- | --- | --- | --- | --- |
| Needle | 1 | 5 | 41 | 8 | 5 | 40 |
| Arc | 2 | 12 | 70 | 5 | 10 | 80 |
| Aegis | 3 | 11 | 130 | 4 | 18 | 120 |

An aegis covers three times its own size, and what it covers takes 25 % less damage. A mix of the three beats each of them alone.

**Banners** are fleets with a plan: a template, a size and an order (wait, guard or campaign). The yards fill them, and lost ships are built again.

## A war, from its cause to its scars

```mermaid
flowchart TB
    W[War for something] --> B[Their border<br/>hold two named systems]
    W --> T[Tribute<br/>take 15 % of what they held]
    W --> S[Silence<br/>take 25 %]
    B & T & S --> F[Fleets meet at a star]
    F --> C{Who holds it?}
    C -->|the attacker| Si[Siege] --> K[The system changes hands]
    C -->|the defender| F
    K --> G{Aim reached?}
    G -->|not yet| F
    G -->|yes, or the other gives in| P[Treaty]
    P --> P1[Systems signed over]
    P --> P2[15 % of power and ore for 15 years]
    P --> P3[No war for 20 years]
    K -.-> R[Ruins that are rebuilt in years,<br/>wrecks that stay for ever]
```

Whoever is attacked and wins is paid tribute. A war also ends when one side has lost too much. What was signed away can only be taken back, for 60 years, in a war for the border that names it.

---

[All pages](Home.md) · Next: [The end](The-End.md)
