# The end

A long game should not end with somebody who won an hour ago and still has to finish. Here the threat follows the leader, and both ways to win can be seen and stopped by the others.

## The duskwings

Moths of glass that live on starlight. They fly to whoever shines most, so the danger grows with the lead and not with bad luck.

```mermaid
stateDiagram-v2
    [*] --> Asleep
    Asleep --> Stirring: years 90 to 110, or from 60 with too much light
    Stirring --> Awake: after four years of warning
    Awake --> Awake: drink a star, fly on, come back stronger
    Awake --> Over: their nest is put out, with a prize
    Awake --> Over: after 20 years they leave, with no prize
    Over --> [*]
```

```mermaid
flowchart LR
    You{Your light} --> S[Steady<br/>as you are]
    You --> V[Veiled<br/>make less, be seen much less]
    You --> B[Beacon<br/>be seen more, your fleets hit harder<br/>and find open doors everywhere]
    B --> N[Enough beacons together<br/>go for the nest]
```

They dim, they do not conquer: a dark star costs its colonies up to 80 % of their output and heals slowly. A fleet that waits there stops them.

## The Threshold

A ring around one of your stars that opens a way out of the galaxy. It needs 34 technology levels, and nobody can begin before the duskwings stir.

```mermaid
flowchart LR
    A[1 Foundation<br/>ore] --> B[2 Anchors<br/>three other systems of yours]
    B --> C[3 Leave<br/>every empire says yes or no]
    C --> D[4 Light<br/>power]
    D --> E[5 Opening<br/>six years open]
    E --> F([Victory])
```

The first four stages also take the insight of your empire instead of its research.

```mermaid
flowchart TB
    Ring[The work goes on] --> Q{What can stop it?}
    Q -->|a siege of the ring or of an anchor| H[It stands still]
    Q -->|an anchor is lost| H
    Q -->|a flock drinks at the ring| H
    Q -->|the ring is taken| L[The conqueror keeps it,<br/>two stages behind and without anchors]
    H -->|it is over| Ring
```

Whoever says yes to the ring makes it faster and learns something meanwhile. Whoever says no makes it dearer, and no truce holds between the two any more. While the way is open, no truce protects its builder.

## The crown

Whoever holds 55 % of the systems wears the crown and wins after six years with it. The count stands still while the duskwings are awake, starts again if the crown is lost, and no truce protects whoever wears it.

---

[All pages](Home.md) · Next: [Architecture](Architecture.md)
