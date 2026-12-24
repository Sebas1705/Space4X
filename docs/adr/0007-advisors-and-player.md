# 7. The player and the advisors use the bot

Accepted, 2026-12-24.

**Context.** A player must be able to run every part of an empire by hand and to hand over the parts that are not fun.

**Decision.** The bot is split into seven duties. An advisor is the same bot with some of its duties, giving orders for the empire of the player through the same commands. Which duties are handed over belongs to the host, not to the simulation, and travels in a small header in front of the saved world. A button asks the simulation, with a dry run of the command, whether the order would be accepted.

**Consequences.** There is one set of rules and one artificial player to improve. A player who hands over everything plays the same game as a bot, and a test checks it. An advisor is only as good as the bot. The rules shown on screen cannot drift from the real ones.
