# 32. Battles that can be read

Accepted, 2026-12-28.

**Context.** Hulls were grey, shots were white bars and at most 20 ships were drawn for each fleet, so 80 ships looked like 25. Nothing said who was winning (row 26 of `docs/gaps.md`).

**Decision.**
- **Colour means side.** In battle and out of it, the hulls of ships are painted in the colour of their empire. Shots, shelters, sparks and siege fire have the colour of whoever fires. Only the heart of a shot is white.
- **Size means strength.** 26 ships are drawn for the larger side and the others in proportion.
- **Sides have a place.** The camp of the player is on the left; without the player, the owner of the system. Enemies of the same enemy stand together. The front moves towards whoever is losing.
- **Each ship has its own weapon**: needles throw darts, arcs burn with lances and aegis fire heavy balls.
- **Losses are seen.** Ships that were hit burn. A wreck turns black, tumbles and blows up without colour, so only those who still fight count for a side.
- **A board says it in words**: both sides as a tug of war, ships left and lost, who is winning and when it ends. A siege has its own. On the map a small bar over the star says the same.
- **The forecast is the simulation's**: `World.Foresee` fights the battle without luck, with the same exchange of fire as the real one. `World.Clashes` counts the losses. Neither changes the game, is saved or enters the checksum.
- The eighth empire is violet instead of grey, because grey cannot be told from a hull.

**Measured** with the self-check part `battles`. An eye that knows only colours watches 48 battles for five seconds, without names or board, and says that whoever fills more of the picture is winning.

| | Right | With clear odds (1.4 or more) |
| --- | --- | --- |
| Look of 0.26.0 | 22 of 48 | 17 of 36 |
| Painted hulls and coloured shots | 33 of 48 | 23 of 36 |
| Fuller colours, fewer shelters | 43 of 48 | 35 of 36 |
| The same look on new battles | 39 of 48 | 29 of 31 |
| Wrecks without colour, on new battles again | 44 of 48 | 32 of 32 |

- The four misses of the last row had odds between 1.15 and 1.25.
- The forecast names the winner in 97 % of the battles or more, and the day it ends in 90 %. A test holds both.
- 665 ships of four empires at 2560x1440: 5.0 ms a frame on average, 9.7 ms for the slowest in a hundred, on a fast graphics card.

**What we learnt.**
- Explosions in the colour of the dead made the loser look larger. Losing has to take colour away.
- Measuring twice on the same battles flatters. The look that gave 43 of 48 gave 39 on new ones.

**Consequences.** No rule changed: 100 games of `run` give the same results as 0.26.0, and three of its saves open and go on exactly as they would there.
- 48 battles are few: 44 right leaves room for anything between 80 and 98 %.
- The eye only knows colours. Whoever cannot tell two of them apart has the letters, the places and the board, and nobody has tried that.
- The slowest single frame takes about 45 ms, when a battle is entered or many ships fall at once.
- No person has judged any of this yet.
