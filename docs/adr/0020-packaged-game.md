# 20. A packaged game that fits a modest PC and asks what bored you

Accepted, 2026-12-27.

**Context.** Bots and checks were the only players, because the game ran from its source with Godot. Gap 14 asks for a package that starts with two clicks, holds 16.6 ms a frame on a modest PC, and lets a new player say what bored them.

**Decision.**
- **One folder, nothing to install.** `tools/package.py` exports a Windows build with the .NET runtime inside, a short readme in both languages, and a zip. It uploads nothing. The export needs a solution of its own, `tools/godot/Space4X.Game.sln`.
- **Saves move to `%APPDATA%\Space4X`.** Games of earlier versions are copied there once, and the old folder is left as it was.
- **Make it cheaper before making it uglier.** The sky moved, so Godot rebuilt all its reflections in every frame; now the sky is still and its stars are 6,000 points that twinkle. The mist of the galaxy is painted once.
- **Three levels of picture, and one that chooses.** The lower ones draw space with fewer lines (540 or 1000), coarser distant models, and at the lowest plain glass and small models that take turns. Nothing stops moving at any level. Automatic begins low on integrated graphics, goes down after eight slow seconds and never goes up by itself.
- **The way to begin is always in sight**, at the foot of the menu and outside the part that scrolls.
- **The opinion stays on the computer.** A card asks how it was, what bored the player, and for their own words. It is offered in the menu, at the end of a game, and once to whoever quits after ten minutes. It writes a text file with a diary: time at each speed and page, orders by decade, the longest time without an order, and what happened. No names or paths, and nothing is sent.

**Measured** on the integrated graphics of a Ryzen 9 7950X (two compute units), 1920x1080, lowest level, maximum speed, with the packaged game:

| | Mean | p99 |
| --- | --- | --- |
| 100 systems, five views | 7.1 to 15.7 ms | 12 to 46 ms |
| 300 systems, five views | 9.7 to 15.6 ms | 17 to 33 ms |

Before, the same graphics took about 95 ms at 2560x1440, the only size measured then. At 1920x1080 and full quality the changes to sky and mist alone took the galaxy from 52 to about 23 ms on the GPU. On an RTX 4080 SUPER at 2560x1440 and the highest level the mean is 4.2 to 7.4 ms, p99 up to 39 ms. The menu appears after 3 to 5 seconds. The folder takes 214 MB and the zip 96 MB.

**Consequences.**
- That graphics part is weaker than most laptops of today, but its processor is much faster. No real modest PC has been tried.
- Single slow frames remain at maximum speed (p99 above). They come with the pages that write a lot of text.
- The program is not signed, so Windows warns the first time. It is Windows only.
- Before it is published for everybody, the notices of the libraries inside Godot have to go with it as well.
- Row 14 is not closed: that a new player finishes a game and says what bored them needs a person.
