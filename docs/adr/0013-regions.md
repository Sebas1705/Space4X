# 13. Regions that ask, bargain and leave

Accepted, 2026-12-26.

**Context.** Autonomists only lowered stability, so a wide empire had no trouble at home and nobody to talk to. This idea is our own and not a gap that the reference has filled.

**Decision.**
- Colonies four or more jumps from the capital gather around a seat. A region with two colonies speaks. Which region a system belongs to is computed and never stored, so it follows every conquest.
- **Tension** goes slowly, over about three years, to a goal made of what life there is like: stability, autonomists, distance and the weight of the region in the empire. The page tells the reasons and the goal.
- **It asks** from 40 on, for what it really lacks: work, a guard, a lighter levy or a voice. Each answer has a price of its own: ore, a promise with a date, a part of the output, a seat in the council, or a refusal that is remembered. Silence is a refusal.
- **A promise** is checked every month. To keep it calms the region; to break it is worse than to refuse.
- Above 40 its people hold back a part of what they make, so tension costs something long before the end.
- **At 75 it warns once, at 100 it leaves** with its worlds, its technologies, its share of the stores and a militia. It offers peace from the first day. The old empire may let it go, or win the whole region back.
- A new state is an ordinary empire, played by a bot, that can grow, sign pacts and win. There are at most 16 empires.
- Bots hear regions with the same command as a player, and an advisor can do it.
- It can be seen. The seat has a hall over its first world, lit by the mood of its people. On the map threads tie the region to its seat, and they redden, hurry and tear as the tension grows. Each demand comes with a model that shows it.

**Since 0.19.0**, see ADR 24: the runner measured what colonies produced and not what reached the capital, so what it said here about the price of generosity was not sound.

**Consequences.** In 280 games of the runner mode `regions`, 95 to 100 % had an inner crisis, the first one around year 45, and 56 % a secession. An empire that refuses everything makes 84 % of the output of one that bargains, and leads in 14 % of the games against 23 %. To grant everything costs nothing measurable, so there the choice is weaker than it should be. About 37 % of the new states are alive after twenty years. Regions slow the leader down, so the stages of the Threshold cost 62,000 of insight instead of 74,000. Saves of earlier versions cannot be opened.
