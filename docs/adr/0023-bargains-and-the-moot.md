# 23. Empires bargain, and a Moot binds them all

Accepted, 2026-12-27.

**Context.** Diplomacy was one kind of pact, taken or refused. Gap 17 asks for offers with something in return, and for votes that bind everybody.

**Decision.**
- **One thing for one thing.** Each side of a bargain puts one ware on the scales: power, ore, food, a lesson (one level of a technology), a system without colonies, a truce, a pact, peace, a war against a common enemy, or a vote. Nobody sells people. Either side may stay empty: that is a gift, or a demand.
- **Everybody weighs in the same way.** `Haggle` says what each ware is worth to an empire, from public facts only. Bots decide by it, and the player sees the same number as scales that lean. The button "What is fair?" finds the least that the other accepts. The other answers at once, also while the game is paused.
- **Regard.** Each empire has an opinion of each other one, from -100 to 100. Bargains, gifts, pacts and votes raise it; wars, broken pacts and votes against lower it, and it fades. Friends give better prices.
- **Limits against abuse.** Two empires strike one bargain a year. A learner needs 20 years between two lessons. A store counts for less the fuller it is, so nobody sells to a full store.
- **The Moot** meets in year 25, when at least three empires are alive, in the middle of the galaxy. The chair goes round and may move one of eight motions; then there is a year to vote, and to buy votes. A big empire has a louder voice, but never louder than half of all the others together. At most three laws are in force, and what failed or ended rests for ten years.
- **A law changes a rule for all**, also for those who voted against it: open borders, shared archives, a common chest, dear ships, no new wars, a sanction, a dearer Threshold, a shield against the duskwings.
- **It can be seen.** The scales stand between the two peoples and lean while the player moves the amount. The Moot has a hall in space, on the map and near, with a ring of light for each law, and light in the colour of each vote runs from every capital to it.
- **The player is asked, not flooded.** A bot offers something to the player at most once in five years, and nobody does more than once a year. Whoever has handed over diplomacy is never asked.

**Measured** with `bargains` (28 games) and the rest of the runner on the same rules:
- In a century a game has 138 offers, 97 bargains, 41 refusals and 15 wars. The Moot votes on 16 motions, passes 79 % and has 1.7 laws in force. Every kind of motion is used, from 0.3 (dear ships) to 4 times a century (no new wars).
- The empire under study wins 46 % when it takes part in everything, 14 % when it never bargains, 46 % when it never votes, and 32 % when nobody does either. Bargaining matters a great deal; a single vote is not yet shown to matter.
- An empire that never begins a war wins 28 to 33 % of its games, inside the 15 to 35 % that we want.
- Random research has 97 % of the best output in year 50 with a lesson every 5 years, 87 % with one every 20, and 84 % with none (median of 120 games).

**Consequences.**
- With a lesson every five years, whoever researched at random was as good as whoever chose well: lessons filled its gaps. That is why it takes 20 years.
- In the first version everybody sold pacts to everybody. Bots now put a price on a pact, and do not sell what both want.
- Regions are calmer: an inner crisis in 84 % of 160 games, against 92 % in 0.17.0, and below the 90 % that the runner asks for. Games end some 15 years earlier. A higher base tension (10 or 11 instead of 9) gave 85 and 87 %, and an earlier last warning 87 %, all within the noise, so nothing was changed.
- No person has played with it yet.
- Saves of earlier versions cannot be opened.
