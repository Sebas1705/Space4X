# 30. A past of your own

Accepted, 2026-12-28.

**Context.** Every empire began alike: one world of size 18 and 12,000 people. Species and form of state changed the rest a little, and in year 80 all empires had the same levels and nearly the same fleets (row 24 of `docs/gaps.md`).

**Decision.**
- **Five pasts.** Each is another start, a rule for ever and a story that nobody else lives. The player chooses; the others are dealt by chance.

| Past | Start | Rule |
| --- | --- | --- |
| Those who stayed | One world with 27 sites, 15,000 people | Its facilities make 15 % more; it finds room and work for 2 % more people each year; colonies grow slowly |
| Two cradles | Two worlds of size 13 in neighbouring systems | Both grow 2 % a year. Insight +6 % while both are held, stability −15 % while one is lost |
| The long convoy | A world of size 15, 16,000 people | Colonies cost half the ore, are ready sooner and get more settlers; more housing and cheaper facilities |
| The second time | 3 technologies and a known neighbourhood, 11,000 people | Each owned system without colonies teaches insight, more each year |
| The closed sky | Six needles | Ships cost 60 % less power in systems of their own; stronger defence at home |

- **Rules grow with the years**, up to a century. A gift at the start fades; a rule that deepens does not.
- **The story begins in the third year**, at the capital. It does not take the place of the stories that are dealt to all.
- **A region that leaves has no past.** It has only just become a people.
- **It is seen.** Each past has a great thing that goes round the capital, both cradles, or lies in pieces in the empty systems of those who were here before.
- One rule file, `Pasts.cs`; the values are in `content/core.json`. The setup can ask for no past at all, which most tests do.

**Measured** with the new runner mode `pasts`: three groups of 130 games of 80 years, 100 systems and 4 empires. It learns the figures of the empires in half of the galaxies and guesses the past of those in the other half. It never sees the past, only shares, sizes and stocks. Chance is 20 %. The bar was set before the first measure: 60 % in year 80, and 15 to 35 % of the starts won by each past.

| | Seeds from 1 | From 5001 | From 9001 |
| --- | --- | --- | --- |
| Guessed right in year 80 | 69 % | 71 % | 75 % |
| The same with the names mixed up | 17 % | 19 % | 20 % |
| Those who stayed, wins | 25 % | 24 % | 25 % |
| Two cradles | 28 % | 23 % | 25 % |
| The long convoy | 21 % | 21 % | 16 % |
| The second time | 27 % | 35 % | 32 % |
| The closed sky | 22 % | 21 % | 26 % |

**What we learnt.**
- The first version only changed the start. In year 80 it could be guessed in 40 %.
- Room without work leaves people idle: the rule that adds housing has to add jobs as well.

**Consequences.** Saves of 0.24.0 cannot be opened.
- The convoy is the hardest start and the second time the easiest; both are inside the range but near its edges.
- In year 50 only 57 % can be told, less than in year 20 (65 to 69 %): the start has faded and the rules have not grown yet.
- All empires still reach the same number of technologies in year 80. The difference is in where people live, what the insight comes from and how large the navy is.
