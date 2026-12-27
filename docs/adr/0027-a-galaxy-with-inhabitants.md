# 27. A galaxy with inhabitants

Accepted, 2026-12-27.

**Context.** Between the empires there was nothing but stars: until the duskwings woke, only another empire could help or hurt anybody (row 21 of `docs/gaps.md`).

**Decision.** Three kinds of inhabitants live in the galaxy from the first day, off the main roads and never next to each other. An explorer has to reach them before an empire knows them, and nobody can claim an inhabited star.
- **Peoples without ships**, one for each empire. They trust whoever sends gifts or teachers, and each people values one thing twice as much as the rest: gifts, lessons, a fleet that guards them, or quiet. Their best friend gets a bonus. A friend with a border and enough trust can welcome them: they join with their star. They can also be taken by force. Then half of the people are left, most of them want to leave, and every empire that knows it thinks worse of the conqueror.
- **Raiders**, two bands. From year 8 they rob colonies that are near, rich and badly guarded. A fleet at home stops them, ore keeps them away for five years, and whoever pays more can send them against a rival, although they may tell. A fleet at their lair ends them.
- **Guardians**, two, each at a place that gives its owner a bonus. An explorer who listens three times understands them, and they let that empire claim the place. They can be killed, but then the place gives half.
- **One command for all**, `Approach`, with what is done and to whom. One rule file, `Dwellers.cs`; the values are in `content/core.json`.
- **Fleets need no new order.** The admiral that all fleets share meets raids, and attacks lairs and whoever has been defied, when it is strong enough.
- **They can be seen**: nine sights of their own (ten models), homes beside their stars on the map, and raiders that fly, rob and fight in the system.

**Measured** with the runner mode `dwellers`: in each group one empire of four treats them in another way than the rest, in the same galaxies. 90 games each.

| Before year 50 | Seeds from 1 | Seeds from 50000 |
| --- | --- | --- |
| Empires that do something about them | 100 % | 100 % |
| Empires that gain or lose something real: a friend, a people, a guarded place, a theft, a raid beaten, a lair broken | 98 % | 98 % |
| Games where that happens to somebody | 100 % | 100 % |

The first line is easy, because one gift is enough. The second is the one that counts.

| One empire that | Output of year 100, seeds from 1 | Seeds from 50000 |
| --- | --- | --- |
| does what its character says | 25.8 % | 27.9 % |
| ignores them | 23.9 % | 23.3 % |
| never uses force | 25.2 % | 26.6 % |
| always uses force | 25.6 % | 27.4 % |

**What we learnt.** The best friend of a people changed 36 times a game when a few points of trust were enough. Now a rival needs 25 points more, and it changes about 8 times. Raiders first chose the empire with the fullest store and took 20 % of it, which seemed to punish whoever played best. Now they look first for who is badly guarded and take 15 %. That is a fairer rule, but we could not show that it changes the balance. Good people for the council make 10 % more than people chosen by chance, on average over the same three groups of 100 games (0 to 19 %). With the first rule it was 9 %, and in 0.21.0 15 %. The groups differ so much from each other that these averages say little, but the council probably matters a bit less than before. A button that asks the simulation with another number than the list of options is always on: the self-check found it.

**Consequences.** Saves of 0.21.0 cannot be opened. Three things are weaker than they should be. The lairs fall around year 22, so nobody is robbed in the second half of a game. Bots listen to the guardians long before they could kill them, so nearly all are understood and only the player will kill one. And no way of treating them is clearly better than the others: only to ignore them costs something.

**The guide (0.22.1).** In 0.22.0 whoever followed the guide won less than before. It asked for presents until a people trusted the player 40 %, but a friend needs 50 %, and it went on giving to peoples who had another friend. The rivals also send teachers, so they always came first. Now the guide asks for a teacher first, because that costs no ore, then for presents once there is enough of it, and only for one people that is still free. It also shows the welcome and the guardians, and asks to pay raiders only when they would take more than they ask for and the navy cannot stop them. In 640 games with seeds that were not used to choose the rule, whoever follows it wins 37 % and makes 31 % of the output of year 100; with the old advice 26 % and 26 %, and in 0.21.0 30 % of the games. The light of the guide did not lead to the inhabitants, and the gaps in its explanations were shown empty, as `{0}`. Both are mended, and the self-check looks at them.
