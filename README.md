# Space4X (working title)

An original space strategy game: explore, claim, build and fight across a galaxy that keeps running fast and that you can really delegate.
Names, factions, rules, numbers and art are our own.

**State: 0.2.0, playable prototype.** You run one empire against bots, by hand or with advisors, or you watch the bots. It has no sound, no events and no tutorial beyond the help page, and people have not balanced it yet.

## Run it

You need the .NET SDK in `global.json` and Godot 4.8 (.NET edition).

```sh
dotnet test -c Release                                             # rules, saves, determinism, host, texts
dotnet run -c Release --project tools/Space4X.Runner -- run --games 100
dotnet build game && godot --path game                             # play
godot --path game -- --check --out <folder>                        # interface self-check with screenshots
```

On Windows, `python tools/run-hidden.py <godot> --path game -- --check` runs the check with no visible window.

## Play

- You win when you hold 60 % of the systems. The game starts paused: read the help page, then press `Space`.
- `Space` pauses, `1`–`4` choose the speed, `C` goes to your capital, `Esc` opens the menu. Drag moves the map and the wheel zooms.
- A click shows a system or chooses one of your fleets (`Shift` adds more). A right click sends the chosen fleets.
- A button that is off says why when the mouse rests on it.
- **Advisors** take over exploration, science, expansion, colonies, shipyards, the navy or diplomacy, and you can take each one back at any time.
- The game saves itself every 20 seconds while it runs and when you quit. **Continue** opens that game; **Save** and **Load** use a second file of your own.

## Measure

| Runner mode | Question it answers (exit code 1 when the answer is no) |
| --- | --- |
| `run` | Do games end without errors, broken state or blocked economies? |
| `delegation` | Do governors reach 80 % of what direct orders produce? |
| `fleets` | Does one big pile win at most 60 % of balanced wars? |
| `bench` | Is an average day at most 2 ms, p99 at most 10 ms and the game at most 3 minutes? |

## Layout

| Path | What it is |
| --- | --- |
| `content/core.json` | All rules and values as data |
| `src/Space4X.Sim` | The simulation: integers only, no engine, no clock, no I/O except saves |
| `src/Space4X.Ai` | Bots and advisors, which use the same commands as a player |
| `src/Space4X.Host` | Runs a game on its own thread and publishes snapshots; texts (en, es) |
| `game` | Godot game: map, pages, menu and self-check |
| `tools` | Headless runner and hidden-desktop launcher |
| `docs` | [Measurements](docs/p0-results.md) and [decisions](docs/adr) |
