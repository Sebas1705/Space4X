# 3. Every change goes through a validated command

Accepted, 2026-12-24.

**Decision.** `World.Submit` checks and applies a `Command`, or refuses it with a reason and changes nothing. Bots use the same commands as players and get no bonus.

**Consequences.** One place to validate, log and send over a network. What a bot can do, a player can do.
