# 18. A guide that looks at the game

Accepted, 2026-12-27.

**Context.** A new player had one page of help with nine points. The owner wants living interfaces, and gap 12 asks that a new player ends a game without help.

**Decision.**
- **The guide has no script.** `Guide.Next` in `Space4X.Host` takes a `Snapshot` and says one thing to do next. It keeps no state, so nothing is added to the saves, a loaded game goes on where it was, and whoever plays ahead of it is never sent back.
- **It gives real orders.** A step carries the `Command` or the area to hand over, never only words. It gives only orders that the simulation would accept, so a machine can follow the guide and measure it.
- **First by hand, then by an adviser.** The player claims, settles, researches and raises a banner once. After that the guide offers the adviser for it. It ends at the Threshold, the way to win that needs the fewest wars.
- **Somebody of the player's own species says it**, alive on a card, and a light flows from them to the button or star that is meant and circles it. The light shows the way step by step: the page first, then the button. "Show me" opens the place, but the player presses the button.
- **It never forces anything.** Each step can wait two years, the whole guide can be hidden, and Help brings it back. While there is nothing to do it says what the empire is waiting for.
- Buttons know their order (`Act.Order`, `Act.Hand`), so the light finds them by what they do and not by their text or place. A new button that the guide needs must say its order.

**Measured.** The runner mode `guide` plays as somebody who knows nothing and does only what the guide says, one thing a month. In 240 games of four kinds of galaxy that player wins 26 %, a bot in the same place 22 %, and somebody who does nothing 0 %. 80 % are alive at the end. No order was refused. The parts `guide` and `guide-sizes` of the self-check play the beginning with the mouse alone and press only what the light surrounds.

**Consequences.** This proves that the guide is enough, not that a person understands it or enjoys it. Only a new player can tell.

What did not work: a neighbour could close every border before the third system, and then the guide never spoke of a fleet again. From year five it no longer waits for that system. On a small window the card could lie over the star it spoke about; now it moves away.
