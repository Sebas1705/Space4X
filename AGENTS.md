# Working on Space4X

- Everything in the repository is in English, except the Spanish texts in `src/Space4X.Host/Texts.cs`. Every text needs both languages.
- The game is original. Do not copy names, texts, numbers, art or interface from other games.
- Rules live in `Space4X.Sim`, values in `content/core.json`. The simulation must stay deterministic: see `docs/adr/0002-deterministic-core.md`.
- A new state field must be added to `Sync` of its class.
- After changing rules or content: `dotnet test -c Release`, then the runner modes `run --games 100`, `delegation` and `fleets`. Update the golden checksum only when the change was intended, and `docs/p0-results.md` when the numbers move.
- The interface reads snapshots and sends orders through `SimHost`. It never touches the simulation, and `Snapshot.Can` decides which buttons are on.
- After changing the interface: run its self-check, which must keep using its own temporary saves. On the owner's PC use `tools/run-hidden.py`, so that no window appears.
- Commits: short imperative subject, conventional commits, no trailers.
