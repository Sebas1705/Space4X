# 15. Fleets that follow a plan

Accepted, 2026-12-26.

**Context.** A war took about 58 orders to ships in each year: build, join, send, split, bring home. It was work and not a decision, and the bots could do it better than a tired player. Handing everything to an advisor left nothing to decide.

**Decision.**
- A **banner** is a fleet with a plan: a template, a size, an order and, if the player wants, a place to rest. There are at most eight.
- **Templates** share out the size among the kinds of ship. One of them, the answer, looks at the ships of the enemies and builds what beats the most common one.
- **The yards fill it** every ten days, first the banner that is nearest to its size. In peace they leave a reserve of ore. The page says what is missing: ore, power or a yard.
- New ships find their own way, and a fleet that is lost is built again.
- **Three orders.** Wait does nothing by itself. Guard frees besieged systems. Campaign also takes systems from the enemy. No order ever begins a war.
- A fleet sent by hand keeps its plan. Inside the border the place becomes its post, and outside it is an errand.
- In a war banners that meet lend each other ships. In peace the one with too many gives them back.
- **One admiral.** The way bots led their fleets moved into the simulation (`Admiral.cs`). Bots give its orders as commands and banners carry them out themselves, so there is one logic to tune. Bots play exactly as before.
- An advisor for fleets leads only the ships without a banner.
- It can be seen. The page shows each banner as a formation, with the light of the ships that it still lacks. A cloth of light with its number flies over it on the map and in the system, and arrows run along its way.

**Consequences.** The runner mode `banners` plays the same war between an empire that gives every order by hand and one that leads with banners. In 320 wars banners won 122 of the 253 that were decided (48 %), with 0.8 orders in a year of war against 58, and 0.5 against 4 in a year of peace. The hand here is a bot. A person may do better or worse.

What did not work, so that nobody tries it again:
- Calling a fleet home until 70 % of its ships were back lost three of four wars.
- Filling all banners evenly gave many weak fleets that were beaten one by one.
- Ships that ran after a moving fleet spent the whole war on the way.
