# 19. Duskwings, a late crisis that flies to the light

Accepted, 2026-12-27. Since ADR 28 nobody can begin a Threshold before they stir.

**Context.** Late games had little left to fear. Gap 13 asks that the leader of year 50 wins less than half of the games, without punishing somebody at random.

**Decision.**
- **The threat grows with the lead.** Duskwings, moths of glass that live on starlight, fly to whoever shines most. Light is what colonies make, plus the ring of a Threshold.
- **They stir late, or early where there is too much light.** Between years 90 and 110, or from year 60 on when an empire holds 45 % of the systems or its Threshold has two stages. Everybody is warned four years before.
- **They dim, they do not conquer.** A flock drinks a star until it is dark, which costs its colonies up to 80 % of their output, and flies on. Stars heal slowly by themselves. A fleet that waits at the star stops the feeding.
- **Each empire chooses its light** (`SetGlow`), at most once a year. *Veiled*: less output and much less to see. *Beacon*: more to see, but its fleets hit them harder and pass and find supplies everywhere, and when all beacons together are strong enough they go for the nest.
- **It ends.** Every flock that falls weakens the nest. Whoever does a fair part of the work shares the prize. After 20 years they leave by themselves, with no prize for anybody.
- **It is seen, not told.** The star grows a crust with embers, the herd circles it and drinks threads of light, falls upon the ships that come and breaks like glass. Each flock is a `MultiMesh` whose wings beat in the shader.

**Measured** (`leaders`, 60 games each, 15 of the largest):

| Galaxy | Leader of year 50 wins, before | Now | Leader of year 100, before | Now |
| --- | --- | --- | --- | --- |
| 100 systems, 4 empires | 41 % | 26 % | 49 % | 43 % |
| 60 systems, 3 empires | 63 % | 51 % | 73 % | 61 % |
| 60 systems, 5 empires | 50 % | 39 % | 74 % | 56 % |
| 200 systems, 6 empires | 16 % | 20 % | 12 % | 26 % |

They wake in every long game. The nest is put out in 129 of 179 games, usually after 7 to 14 years. In `glow` (100 games) an empire that chooses by itself wins 33 %, always steady 28 %, always veiled 28 % and always a beacon 22 %.

**Consequences.**
- The goal is met in three of the four kinds of galaxy. With three empires in a small one it stays at 51 %: many of those games end before the duskwings wake.
- The old figure of 86 % no longer held before this change. Pacts, regions and the Threshold had already lowered it.
- Always carrying a beacon does not pay for the one who does it. It is the generous choice, and the prize does not make up for it.
- Sixty games move a figure by about 6 points, and 15 games by about 12, so the rise in the largest galaxy says little.
- The format of the simulation in the saves changed, so older saves do not open.
