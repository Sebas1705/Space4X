# Space4X (working title)

An original space strategy game: explore, claim, build and fight across a galaxy that keeps running fast and that you can really delegate.
Names, factions, rules, numbers and art are our own.

**State: 0.1.0, prototype P0.** Bots play complete games and a viewer shows them. There is no way to play an empire by hand yet.

## Run it

You need the .NET SDK in `global.json` and Godot 4.8 (.NET edition).

```sh
dotnet test -c Release                                             # rules, saves, determinism, host, texts
dotnet run -c Release --project tools/Space4X.Runner -- run --games 100
dotnet build game && godot --path game                             # viewer
godot --path game -- --check --out <folder>                        # viewer self-check with screenshots
```

On Windows, `python tools/run-hidden.py <godot> --path game -- --check` runs the check with no visible window.

Viewer: `Space` pauses, `1`–`4` choose the speed, drag moves the map, the wheel zooms, a click shows a system.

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
| `src/Space4X.Ai` | Bots, which use the same commands as a player |
| `src/Space4X.Host` | Runs a game on its own thread and publishes snapshots; texts (en, es) |
| `game` | Godot viewer |
| `tools` | Headless runner and hidden-desktop launcher |
| `docs` | [Measurements](docs/p0-results.md) and [decisions](docs/adr) |
