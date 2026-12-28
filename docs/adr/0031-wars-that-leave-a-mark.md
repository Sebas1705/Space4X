# 31. Wars that leave a mark

Accepted, 2026-12-28.

**Context.** A war was declared for nothing in particular, ended when somebody was tired and left no trace. About a third of the systems that changed hands went back to a former owner (row 25 of `docs/gaps.md`).

**Decision.**
- **A war is for something.** Whoever begins it says what, and it ends the day that is reached. Whoever is attacked and wins is paid tribute.

| Aim | Won by | Brings |
| --- | --- | --- |
| Their border | Holding two named systems | They are signed over. The loser hands over any that is still missing |
| Tribute | Taking 15 % of what the loser held | 15 % of its power and ore for 15 years |
| Silence | Taking 25 % | It begins no war, against anybody, for 20 years |

- **A treaty is written.** What was signed away can be taken back for 60 years only in a war for the border that names it. Two exceptions: whoever wears the crown, and systems where a Threshold or an anchor stands. Otherwise a signature would protect whoever is about to win.
- **Breaking a treaty costs the regard of everybody**, except when it stops somebody who is about to win.
- **Giving in** is an order: the other side gets what it asked for and the war ends that day.
- **Systems carry the marks.** Battles and conquests leave ruins that take up to 30 % of the output and are rebuilt in years. The wrecks stay for ever.
- **What is given away in a bargain is signed too**, so it cannot be bought back.
- **It is seen.** Broken hulls and scrap drift in the system and on the map; the wrecks of the last three years still burn. A world in ruins is black, with embers in its cracks and its cities dark.
- One rule file, `Wars.cs`; the values are in `content/core.json`.

**Measured** with the new runner mode `wars`: three groups of 60 games of 100 systems and 4 empires, until somebody wins. The bar was set in the study: less than 25 % go back.

| | Seeds from 1 | From 5001 | From 9001 |
| --- | --- | --- | --- |
| Go back to a former owner, 0.25.0 | 31 % | 35 % | 32 % |
| Go back, now | 14 % | 20 % | 15 % |
| The same, only by conquest | 15 % | 21 % | 15 % |
| Systems that change hands in a game | 58 | 64 | 53 |
| Wars for the border, begun and won | 18.1 / 4.6 | 20.2 / 6.1 | 16.5 / 4.1 |
| For tribute | 6.8 / 5.1 | 6.5 / 4.2 | 5.4 / 3.6 |
| For silence | 5.7 / 2.5 | 5.3 / 1.9 | 5.0 / 2.4 |
| Treaties broken | 2.9 | 2.6 | 1.6 |
| Systems with ten wrecks or more at the end | 43 | 44 | 39 |

**What we learnt.**
- 95 % of the returns went to the owner just before, so a signature between two empires was enough. No new kind of protection was needed.
- About 20 of the moves in a game were bots selling each other the same system back and forth.
- Most wars ended without a winner until bots could give in.
- A first exemption for whoever is about to win covered all of its systems, and was much too wide.

**Consequences.** Saves of 0.25.0 cannot be opened.
- Empires live longer: a peaceful one is alive in 85 % of the games in year 200 (72 % before), and the Threshold wins 83 % of 200 games (77 % before).
- Regions leave less often: 7 % of the games instead of 20 %. An inner crisis still comes in 97 %.
- Velim win 33 and 37 % of two groups of 100 games (31 and 30 % before), and hunters 38 % of 192. Both are over the 35 % we allow.
- Whoever is attacked almost never wins: at most once in ten games.
- Between 42 and 46 % of the wars still change nothing.
