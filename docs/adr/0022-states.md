# 22. Each empire is ruled in one of four ways

Accepted, 2026-12-27.

**Context.** An empire was a species and nothing else. Gap 16 asks for a choice of how it is ruled, where every choice wins 15 to 35 % of the games and plays differently.

**Decision.**
- **Four states, and each one changes a rule.** They are not lists of percentages. In `content/core.json` a state has an amount, a price and a few small gifts.

| State | Its rule | What it asks |
| --- | --- | --- |
| Helm | Talents of the people at the table count 60 % more | 12 % of stability for two years when somebody leaves; distance hurts 20 % more |
| Round | Regions are 6 points calmer; a third partner | It can never begin a war; 8 % less insight |
| Ledger | Stores of power and ore earn 1 % a month | Ships are 20 % dearer |
| Watch | 100 of ore for each system it takes and for each colony there; truces of 5 years, not 10 | 10 % of stability after ten years of peace; 5 % less insight |

- **The player chooses in the menu**, beside the species. The others get theirs from the seed. A region that leaves never keeps the state of the empire it leaves.
- **It can be changed**, ten years after the last change and only in peace. For two years neither the old nor the new works, and stability falls by 15 %. Each state belongs to one of the four creeds: people of that creed trust the empire more, and their rivals less.
- **Bots do not change theirs.** When they did, almost all became Rounds as soon as a region warned them: there were half as many wars and hardly any region left.
- **It can be seen.** Four seats, one for each state, stand over the capital, in the menu and on the page Council. While an empire changes, its seat is only light.
- **The guide names the Round** when a region is about to leave, and says that things may also stay as they are.

**Measured.** The runner mode `states` plays every galaxy four times, so that each state starts once from each place. 240 games, 100 systems and 4 empires:

| State | Wins (three groups of 80) | By the Threshold | Wars begun in a century |
| --- | --- | --- | --- |
| Helm | 21 % (14, 26, 22) | 88 to 100 % | 4 |
| Round | 29 % (33, 29, 25) | 100 % | 0 |
| Ledger | 22 % (22, 22, 22) | 66 to 83 % | 4 |
| Watch | 27 % (29, 21, 30) | 47 to 54 % | 7 |

**Since 0.19.0** (ADR 24) the Round has 2 points of calm and 14 % less insight. 120 games: Helm 22 %, Round 26 %, Ledger 28 %, Watch 22 %.

**Consequences.**
- One group gave the Helm 14 %, so the mode fails in one of three groups. Judge it by all three together.
- The Velim won 36, 27 and 38 % of three groups of 100 games with the new rules. Their growth is now 104 and not 107, and their food 103 and not 105: 31, 32 and 25 %.
- Output hardly tells the states apart (24 to 27 % each in year 50). What differs is how they win and how often they fight.
- The tests of older rules use empires that are all ruled as Ledgers, or as the state that does not touch what they look at.
- No person has played with them yet.
- Saves of earlier versions cannot be opened.
