# 37. Things instead of symbols

Accepted, 2026-12-29.

**Context.** Scrap, truce, vote, vaults and bastions looked like signs: a bent plate, two crossed sticks, a bowl, a ball and a hexagon (row 30 of `docs/gaps.md`). Peace, pact and the far scouts were of the same kind.

**Decision.**
- **Each of the eight is a thing that somebody made and used.** The truce is two spears driven into a stone, tied together, with the shields laid down, an hourglass and the terms carved in a slab. The vote is an urn with the tokens already given. The vaults have a door on each side with bolts and a wheel, and six guards on a rail. The bastions are a star fort with towers, battlements and guns. The scrap is a corner of a deck with its bulkhead, ribs, pipe and wires. The pact joins a riveted ring and a braided one. Peace is a flame in a lantern between two branches. The dishes of the scouts are made of leaves that fold.
- **How plain a model is can be measured.** The self-check part `gallery` turns each card to the same six sides and packs a small picture of each; `DETAIL` prints the mean size in kB. The eight must have at least a third of their page below them.
- **Scrap stays light**, because up to 240 pieces drift together: 1,378 triangles.

**Results.**

| Model | Before, kB | Now, kB | Plainer models on its page of 20, before and now |
| --- | --- | --- | --- |
| Truce | 7.4 | 18.7 | 0, 7 or 8 |
| Scrap | 12.7 | 15.9 | 4, 7 or 8 |
| Vote | 18.6 | 20.2 | 7, 11 |
| Bastions | 20.8 | 23.2 | 16, 16 |
| Vaults | 21.3 | 20.3 | 17, 16 |
| Pact | 19.2 | 22.4 | 11, 14 |
| Peace | 20.2 | 20.9 | 13, 12 |
| Far scouts | 10.6 | 15.9 | 3, 13 |

**Consequences.**
- Only the truce was the plainest of its page. The measure sees detail, not meaning: the old vaults score a little more than the new ones, because large plates carry more of the texture. Whether they stopped looking like symbols is for a person to say.
- The part mixed units of the interface with pixels until now, so on the lower rows it looked at pieces of other cards. This also affected its search for white holes, and with it the count of models in ADR 34. With the right cards, all models pass that search.
- Corners are darkened point by point. A large bare face with something on each corner turns dark as a whole: divide it first.
- The plainest models of the gallery are now the raider, the probe and `ground_ice`.
