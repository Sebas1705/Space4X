# 29. Worlds with a nature

Accepted, 2026-12-28.

**Context.** The game drew nine kinds of world, but the kind was only a picture: it was chosen by the interface and no rule knew it. All colonies were built alike, with four facilities and the same reasons everywhere (row 23 of `docs/gaps.md`).

**Decision.**
- **The kind of a world is a fact.** Each planet has a `Ground`, decided when the galaxy is made and saved with it. The picture follows it.
- **Each nature rewards another shape, not another building.** There are still four facilities; what changes is how many of each.

| Nature | What it asks for |
| --- | --- |
| Cradle (the homes) | Nothing |
| Ocean | A mix: no kind above 40 % |
| Desert | One kind, up to 85 % |
| Ice | One reactor for every three other facilities |
| Jungle | At least 60 % of the ground left wild |
| Rock / lava / toxic / gas | 60 % mines / 80 % reactors and mines / 50 % institutes / 80 % reactors and institutes |

- **The accord** says from 0 to 100 % how well a colony fits. Its facilities make 85 % of the usual without accord and 125 % with all of it, or 110 % on harsh worlds. A colony with fewer than three facilities is not judged.
- **A jungle works in its own way.** Its facilities make what they make anywhere. People without one live off the wild ground: half bring food and half insight, without power.
- **A colony can change its shape.** The new order `ClearSite` takes a facility down. Nothing is paid back, and only whoever rules the colony by hand can do it.
- **Governors and rivals follow the same rule**, with the sixth power of the yield as weight, and stop building when only the wild part of a forest is left.
- **It is seen.** Eight models, one for each nature, stand on the globes. Their number and size grow with the accord, and lights travel between them. Harbours are placed on water and the rest on land, read from the painted map of the world.
- One rule file, `Grounds.cs`; the values are in `content/core.json`.

**Measured** with the new runner mode `natures`: 40 games of 80 years, 100 systems and 4 empires. It learns from half of the games what the colonies on each kind of world look like and guesses the worlds of the other half from the facilities alone. Chance is 25 %.

| | With natures | All worlds alike |
| --- | --- | --- |
| Gentle worlds told apart, first seeds | 73 % | 41 % |
| The same, seeds from 500 | 71 % | 42 % |

| Year 80, first seeds | Most common kind | Ground left free | Accord | Yield | Worth of a person, before |
| --- | --- | --- | --- | --- | --- |
| Ocean | 49 % | 1 % | 74 | 115 | 4.8, 4.2 |
| Jungle | 47 % | 55 % | 91 | 100 | 3.7, 4.3 |
| Desert | 72 % | 8 % | 67 | 112 | 6.0, 5.3 |
| Ice | 49 % | 14 % | 85 | 119 | 6.1, 5.1 |

**What we learnt.**
- The harsh worlds had to give less than the gentle ones. With 140 % of the usual the Velim, who alone live there, won 38 % of 100 games; with 110 % they win 27 and 33 %.
- The first places for the works came from two waves of the same length, so all of them stood on one circle. The self-check counted them and was content; only the pictures showed it.

**Consequences.** Saves of 0.23.0 cannot be opened.
- The mode asks for 70 % and for 30 points more than without natures. The first group passes; **the second misses the 30 points by one**.
- Young colonies do not differ much yet: in year 45 only 47 % can be told.
- A person in a jungle makes less than before. The forest is the quiet choice: it asks for little ore and no power.
- Two harsh worlds, rock and lava, are mostly too small a sample to judge: 24 to 57 colonies in 40 games.
