# Space4X

[![CI](https://github.com/Sebas1705/Space4X/actions/workflows/ci.yml/badge.svg)](https://github.com/Sebas1705/Space4X/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/Sebas1705/Space4X?include_prereleases)](https://github.com/Sebas1705/Space4X/releases) [![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

An original space strategy game (the name is provisional): explore, claim, build and fight across a galaxy that keeps running fast and that you can really delegate.
Names, factions, rules, numbers and art are our own. In English and Spanish.

![A battle at a star, with a board that says who is winning](docs/images/battle.jpg)

| ![The galaxy with its empires](docs/images/galaxy.jpg) | ![A desert world and what it asks for](docs/images/world.jpg) |
| --- | --- |

## Download

Get it for Windows 10 or later (64 bits) from the [latest release](https://github.com/Sebas1705/Space4X/releases/latest):

- `Space4X-…-windows-setup.exe` installs it for you alone, without an administrator.
- `Space4X-…-windows.zip` needs no installation: unpack it and open `Space4X.exe`.

The files are not signed, so Windows may warn you: "More info" and "Run anyway". `SHA256SUMS` lets you check the download. Your saves are in `%APPDATA%\Space4X`.

The game tells you when there is a newer version, and an installed one updates with a button. For that it asks GitHub when it starts, and sends nothing about you or your games. You can turn it off in the menu.

## State

**0.2.0, an early public base.** The galaxy and its systems are a living 3D world. You choose where your people come from, and run one empire against bots, by hand or with those you appoint, or you watch the bots. They have talents, creeds and quarrels of their own. Explorers find things that ask for a decision, and some of them begin stories that go on for the whole game. Peoples without ships, raiders and guardians live between the empires. Far regions ask, bargain and leave. Empires bargain with each other, and a Moot votes on laws that bind them all. Around year 100 the duskwings wake, fly to whoever shines most and show that there is a way out of the galaxy: then the end begins. A guide shows new players what to do next. A card in the game asks players what bored them.

Bots have played thousands of games to balance it, but hardly any person has, and it was only measured on one fast PC. Saves may stop working from one version to the next.

## Build it

You need the .NET SDK in `global.json` and Godot 4.8 (.NET edition).

```sh
dotnet test -c Release                                             # rules, saves, determinism, host, texts
dotnet run -c Release --project tools/Space4X.Runner -- run --games 100
dotnet build game && godot --headless --path game --import         # once, and after changing models
godot --path game                                                  # play
python tools/package.py --godot <godot>                             # zip and installer in artifacts/ (see docs/RELEASE.md)
godot --path game -- --check --out <folder>                        # interface self-check with screenshots
godot --path game -- --tour --out <folder>                         # pictures of a real game
blender -b --factory-startup -P tools/models/build.py -- game/models  # make the models again (Blender 5.3)
```

On Windows, `python tools/run-hidden.py <godot> --audio-driver Dummy --path game -- --check` runs the check with no visible window and no sound.

## Play

- You win when you hold 55 % of the systems for six years, or when you complete the **Threshold**, a ring around one of your stars. It begins in **Research** once you have 34 technology levels and the duskwings have shown the way. Its five stages ask for ore, three anchors in other systems, the leave of the other empires, power, and six years with the way open. A siege of the ring or of an anchor stops it. The game starts paused: read the help page, then press `Space`.
- `Space` pauses, `1`–`4` choose the speed, `C` goes to your capital, `M` silences the game, `Esc` leaves a system or opens the menu. Drag moves the map, the wheel zooms and the middle button turns it.
- Two clicks on a system, or the wheel, take you inside. There a click on a world brings the camera to it.
- A click shows a system or chooses one of your fleets (`Shift` adds more). A right click sends the chosen fleets.
- A button that is off says why when the mouse rests on it.
- Explorers find something in about one of three systems, and signals appear for the whole game. Each find asks what to do with it; if you never answer, its last answer is taken.
- Some finds begin a **story**. Its next chapter comes years later and remembers what you did: some answers are only there because of something you chose decades before. **News** keeps every story, to read it again from the beginning.
- Somebody may live at a star. Peoples without ships give a bonus to their best friend and may join you, raiders rob whoever is rich and unguarded, and guardians let you in once you have listened to them. Speak with them from the page of their system.
- A technology costs less while your empire lives through what it is about. Eight of them let you follow one of two schools at their second level, and the other one closes for ever.
- Every world but your home has a **nature** and rewards one way to build: a sea wants a mix, a desert one single work, ice a reactor for every three others, a forest to be left standing. The page of its system says what it asks for, before you settle and after, and each button to build or take down says what the world would think of it. Great works grow on the worlds that agree with you.
- Choose one of four species in the menu. Each one has a rule of its own, which the page **Empires** explains.
- Choose how your empire is ruled in the menu too. The page **Council** says what that does today, and lets you change it when you are at peace.
- Colonies four or more jumps from your capital form regions. Listen to them in the card that opens or in **Colonies**: a region that is refused too often warns once and then leaves with all its worlds. The others hear what you give: the **precedent** makes all of them want more and the whole empire pay less, until they forget.
- You need not fight: offer pacts in **Empires**. Partners trade with you and join your side when somebody attacks you, and you join theirs.
- **Bargain** in **Empires**: put one thing on each side of the scales, and see at once what the other thinks of it. Friends give better prices.
- From year 25 the **Moot** votes on laws that bind everybody. Vote in the card that opens, buy votes, and move your own motion when the chair is yours.
- When the **duskwings** come, choose your light in the card that opens: veil your worlds, or light a beacon and fight them with others. A fleet at a star keeps them from it.
- Raise **banners** in **Fleets**: fleets with a template, a size and an order. The yards fill them, and they guard or fight on their own.
- **Advisors** take over exploration, finds, science, expansion, colonies, regions, shipyards, the navy or diplomacy, and you can take each one back at any time.
- The game saves itself every 20 seconds while it runs and when you quit. **Continue** opens that game; **Save** and **Load** use a second file of your own.

## Measure

| Runner mode | Question it answers (exit code 1 when the answer is no) |
| --- | --- |
| `run` | Do games end without errors, broken state or blocked economies? |
| `delegation` | Do governors reach 80 % of what direct orders produce? |
| `fleets` | Does one big pile win at most 60 % of balanced wars? |
| `finds` | Is there a find in 25–41 % of the systems, and do they still appear in years 30–40? It also shows how bots answer |
| `stories` | Do at least 3 new cards appear in every decade until year 120, and are less than half of the cards of a second game known? |
| `dwellers` | Do at least 80 % of the empires do something about the inhabitants before year 50, and gain or lose something real? Does it cost to ignore them? |
| `ends` | Does each way to win take at least 20 % of the games in 60 and in 100 systems, and do less than 60 years pass from the first stone to the end? |
| `natures` | Can you tell the kind of a gentle world from its facilities alone, in at least 70 % of the colonies and 30 points more often than with worlds that are all alike? |
| `pasts` | Can you tell where an empire comes from by its figures alone in year 80, in at least 60 % of the cases (chance is 20 %), and does each past win 15 to 35 % of its games? |
| `wars` | When systems change hands, do less than 25 % go back to a former owner? What are wars fought for, and who wins them? |
| `peace` | Does an empire that never attacks win about its share of the games (15–35 % of 100, with 4 empires)? |
| `research` | Is random research clearly worse than a good choice in year 50? |
| `schools` | Are both schools of every pair chosen in at least 15 % of the cases? |
| `regions` | Do at least 90 % of long games have an inner crisis? Is it worth more to listen and choose than to grant everything or nothing? |
| `banners` | Are banners as good in a war as orders by hand, with fewer than 10 orders a year? |
| `ships` | Is every type of ship worth building, and who beats whom? |
| `species` | Does each species win 15 to 35 % of the games when all start from the same places? Does its rule show? |
| `guide` | Is following the guide enough to play? It compares that player with a bot and with somebody who does nothing. `--without folk,teach` leaves out some of its advice |
| `leaders` | How often does the leader of years 50, 75, 100 and 125 win, and what do the duskwings do? |
| `glow` | Which light pays for an empire: its own choice, steady, veiled or a beacon? |
| `people` | Does whom you appoint change the output of year 100 by 10 % or more? |
| `states` | Does each way to rule win 15 to 35 % of the games when all start from the same places? Do they play differently? |
| `bargains` | Do empires bargain and vote on their own, is every kind of motion moved, and does it pay to take part? |
| `sounds` | Is every sound clean, centred and as loud as asked? `--out <folder>` writes them, and some music, as WAV files |
| `bench` | Is an average day at most 2 ms, p99 at most 10 ms and the game at most 3 minutes? |

## Layout

| Path | What it is |
| --- | --- |
| `content/core.json` | All rules and values as data |
| `src/Space4X.Sim` | The simulation: integers only, no engine, no clock, no I/O except saves |
| `src/Space4X.Ai` | Bots and advisors, which use the same commands as a player |
| `src/Space4X.Host` | Runs a game on its own thread and publishes snapshots; texts (en, es) |
| `src/Space4X.Sound` | Makes every sound and writes the music; no engine and no audio files |
| `game` | Godot game: `space` (3D views), `sound` (player and mixer), `ui` (widgets), `scenes` (pages, menu, self-check), `shaders`, `models` |
| `tools` | Headless runner, model builder and hidden-desktop launcher |
| `docs` | [The game explained with diagrams](docs/wiki/Home.md), [measurements](docs/p0-results.md), [what is missing](docs/gaps.md), [decisions](docs/adr) and [how to release](docs/RELEASE.md). Versions in them up to 0.27.0 are those of the prototype |

## License

[MIT](LICENSE). The fonts Inter and Rajdhani are under the SIL Open Font License, and the packages list the licences of everything inside.
