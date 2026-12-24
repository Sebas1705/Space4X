# 2. The simulation is deterministic and uses integers only

Accepted, 2026-12-24.

**Decision.** One step is one day. Amounts are integers in thousandths and overflow throws. Random numbers are a hash of seed, purpose, entity and day. Empires, colonies and fleets are processed in a fixed order. `BannedSymbols.txt` forbids clocks, `Random`, floating-point maths and culture-dependent parsing.

**Consequences.** A seed and a list of commands reproduce any game, which gives replays, bug reports and lockstep multiplayer. Adding a new roll does not change the others. A golden checksum in the tests fails whenever rules or content change; update it on purpose.
