# 28. An end that is played

Accepted, 2026-12-27. Changes ADR 11 (the Threshold) and the end of ADR 19 (the duskwings).

**Context.** Whoever was going to win began the Threshold about a hundred years before the end, and from then on only paid and waited. In 100 systems few games ended by domination (row 22 of `docs/gaps.md`). An end should be short, ask for decisions, and give the others something to do about it.

**Decision.**
- **It begins late.** Nobody can begin the Threshold before the duskwings stir: they show that there is a way out. It also needs 34 technology levels, as before.
- **Each of its five stages asks for something else.**
  1. *Foundation*: ore.
  2. *Anchors*: three, each in another system of the same empire, two jumps or more from the ring.
  3. *Leave*: every other empire is asked and says yes or no within a year. Whoever says yes makes the work 8 % faster, learns 5 % more while it lasts and is better liked. Whoever says no makes the stage dearer, and no truce between the two holds any more. The answer is final.
  4. *Light*: power instead of ore.
  5. *Opening*: the way opens and has to stay open for six years.
- **It can be stopped from several places.** The work stands still while the ring or an anchor is under siege, while an anchor is missing, or while a flock drinks at the ring. While the way is open no truce protects its builder. Whoever takes the ring keeps it two stages behind, without anchors, and has to ask for leave again.
- **Domination is held too.** Whoever has 55 % of the systems wears the crown, and wins after six years with it. The count stands still while the duskwings are awake. No truce protects the crown.
- **Both ends are seen.** The anchors are machines that pull at the ring with threads of light, on the map and in their systems. The open way is a light that rises from the star and grows year by year. The crown turns over the capital. The game stops to ask for your leave and to tell you that somebody is about to win.
- One rule file, `Threshold.cs`; the values are in `content/core.json`.

**Measured** with the new runner mode `ends`: 40 games for each of 3, 4 and 6 empires, in 60 and in 100 systems. The last two columns are seeds that were not used to choose the rules.

| | 0.22.1, two groups | 0.23.0, seeds from 400000 | Seeds from 500000 |
| --- | --- | --- | --- |
| 60 systems: domination / Threshold | 71 / 23 and 53 / 34 % | 80 / 20 % | 75 / 25 % |
| 100 systems: domination / Threshold | 27 / 71 and 25 / 72 % | 35 / 65 % | 35 / 65 % |
| Years from the winner's first stone to the end, 60 systems | 103 to 158 | 50 | 52 |
| The same, 100 systems | 88 | 40 | 38 |
| Games without a winner | some | none | none |

In a game about 2.5 anchors are lost, 1.2 works are lost, 0.8 crowns are taken and 0.3 fall. Of the answers, 38 % are yes. A stage takes 6 to 13 years.

**What we learnt.** Moving the start did most of the work: a shorter Threshold that could begin early only ended the games earlier. The peaceful empire, which won too often since 0.20.0, is back at its share (27 % of 200 games, 42 % before), because now somebody has to be stopped or beaten. Who takes a ring must not inherit the yes that was given to somebody else. The first self-check found that the interface took "no duskwings now" for "nobody has ever seen them", so that the button to begin was hidden once they were gone.

**Consequences.** Saves of 0.22.1 cannot be opened. The targets are met over the sizes together, not in each of them:
- With 6 empires in 60 systems the Threshold wins 5 and 22 % of 40 games.
- With 4 empires in 100 systems domination wins 37 and 30 %, but 17 % of the 100 games of `run`.
- About a tenth of the games of 3 empires in 60 systems end by domination before year 60, long before anything of this matters.
- **Whoever leads when the duskwings wake wins more often than before: 60 % of 60 games, 37 % in 0.22.1.** The end is shorter, so there is less time to catch up.

Bots give or refuse leave by what they think of the builder and by how close it is. No person has played this end yet.
