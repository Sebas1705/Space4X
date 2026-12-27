# Working on Space4X

- Everything in the repository is in English, except the Spanish texts in `src/Space4X.Host/Texts.cs`, `FindTexts.cs`, `RegionTexts.cs`, `SpeciesTexts.cs`, `BannerTexts.cs`, `GuideTexts.cs`, `SwarmTexts.cs`, `PersonTexts.cs`, `TemperTexts.cs`, `StateTexts.cs`, `DwellerTexts.cs` and `WorkTexts.cs`, and the stories in `content/stories`. Every text needs both languages.
- The game is original. Do not copy names, texts, numbers, art or interface from other games.
- **The world, the interface and the models are 3D and alive.** Flat or still screens are a defect: see `docs/adr/0008-living-3d.md`.
- **Work in rounds against `docs/gaps.md`:** compare with the reference of the genre, close the first open gap, measure it, update the page.
- Rules live in `Space4X.Sim`, values in `content/core.json`. The simulation must stay deterministic: see `docs/adr/0002-deterministic-core.md`.
- A story is one file in `content/stories`, rules and words together: see ADR 26. Give each chapter something real, leave marks and use them years later, and let the last answer be free. `StoryTests` checks the lengths; runner mode `stories` and self-check part `stories` check the rest. Read it aloud in both languages.
- The inhabitants are `DwellerDef` in `content/core.json`, with their words in `DwellerTexts.cs` and their look in `tools/models/dwellers.py`: see ADR 27. After changing them: runner mode `dwellers` and self-check part `dwellers`.
- The end of the game is `Threshold.cs`, with its words in `WorkTexts.cs`, its card in `WorkCard.cs` and its look in `Ends.cs`: see ADR 28. After changing it: runner mode `ends --games 40` with two seeds, and the self-check parts `work` and `crown`.
- A new state field must be added to `Sync` of its class.
- After changing rules or content: `dotnet test -c Release`, then the runner modes `run --games 100`, `delegation`, `fleets`, `banners`, `ships`, `finds`, `peace`, `research --games 60` , `schools --games 40`, `regions --games 40`, `species --games 100`, `leaders --games 60`, `glow --games 100`, `people --games 100`, `states --games 80` (three seeds), `bargains --games 28`, `tempers --games 384`, `stories --games 90`, `dwellers --games 90` and `guide --games 120`. Always give `--games`: without it most modes play one game and prove nothing. Update the golden checksum only when the change was intended, and `docs/p0-results.md` when the numbers move.
- The interface reads snapshots and sends orders through `SimHost`. It never touches the simulation, and `Snapshot.Can` decides which buttons are on.
- After changing the interface: run its self-check, which must keep using its own temporary saves. On the owner's PC use `tools/run-hidden.py`, so that no window appears.
- Colours, fonts, boxes and frames come from `game/ui/Skin.cs`. Do not write a colour of the interface anywhere else without a reason.
- After changing looks: take pictures with `--tour` and look at them. Models come from `tools/models/build.py`; change the program, never the `.glb`.
- The guide (`src/Space4X.Host/Guide.cs`) must stay enough to play: after changing rules, orders or pages run the runner mode `guide` and the self-check parts `guide` and `guide-sizes`. It finds buttons by `Act.Order` and `Act.Hand`.
- Sounds and music are made by `src/Space4X.Sound`; add no audio files. A new order or event needs a cue in `Cues.cs` and an entry in `Hearing.cs`. After changing sounds: runner mode `sounds` with several seeds, and the self-check part `sound`. Tests on the owner's PC must be silent: `--audio-driver Dummy`.
- Commits: short imperative subject, conventional commits, no trailers.
