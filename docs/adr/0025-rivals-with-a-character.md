# 25. Rivals with a character, and an interface of ink and brass

Accepted, 2026-12-27.

**Context.** The second study against the reference of the genre found that every rival decided in the same way (row 19 of `docs/gaps.md`). The interface was clean but could have belonged to any program.

**Decision.**
- **Six characters**: hunters, traders, oathkeepers, schemers, recluses and reckoners. The galaxy deals them, and nobody shares one until all are taken. The player has none. They give no bonus: the simulation only stores the character, and `Nature.cs` turns it into the numbers with which a bot chooses its wars, partners, bargains, votes and navy.
- **They say who they are.** When two borders touch for the first time, the game stops and shows them: a large living being, a sentence and what to expect. They also speak when they begin a war, offer or leave a pact, help, or propose a bargain. We tell the character openly: a player can only plan with what they know.
- **Character has limits.** Whoever is two stages from the end of the Threshold is attacked by everybody but recluses, with the same advantage as before this version. Whoever runs out of something talks business, however shy. Hunters, schemers and reckoners are never ruled by the Round, which forbids them to begin a war.
- **The interface is an atlas of ink and brass** (`game/ui/Skin.cs`): cut corners, engraved scales, its own two fonts (Inter and Rajdhani, SIL Open Font License), a dial where a planet goes round once a year, and a stage of turning circles behind every living being. The frame takes the colour and the pattern of your species.

**Measured** with `tempers`: each character plays from each place. With the final values, three groups of 384 games:

| | Wins | Wars begun in a century |
|---|---|---|
| Hunters | 17 to 19 % | 6.1 to 6.2 |
| Traders | 32 to 35 % | 1.7 to 1.8 |
| Oathkeepers | 29 to 30 % | 1.8 to 1.9 |
| Schemers | 16 to 20 % | 4.8 to 5.3 |
| Recluses | 25 to 28 % | 0 |
| Reckoners | 20 to 23 % | 4.1 to 4.3 |

Hunters and schemers leave nine times more pacts than those who leave fewest, and traders strike twice as many bargains as recluses.

**What did not work.** Characters that never sign a pact won 5 to 9 %. Traders that only asked for a larger advantage still began five wars in a century: they now need a grievance, as oathkeepers do.

**Consequences.**
- Peace pays more than before. An empire that never attacks wins 37 % of 200 games, above the 35 that we allow; in 0.19.0 it was 28 %. The mode `peace` fails until row 22 or 25 changes how games end.
- The Threshold still ends more than 80 % of the games.
- The last values were chosen with two of these three groups, so only the third is a clean test: there the extremes are 16 and 35 %, on the edge of what we allow. No person has played it yet. Saves of earlier versions cannot be opened.
