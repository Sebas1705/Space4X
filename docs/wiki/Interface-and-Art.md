# Interface and art

The first rule of its look is that the world, the interface and the models are 3D and alive: what moves tells something true about the game.

## The screen

```mermaid
flowchart TB
    Host[SimHost] -->|Snapshot| Main
    Main[<b>Main</b><br/>pages, cards, menu, keys]
    Main --> SV[<b>SpaceView</b><br/>camera and picking]
    SV --> GS[<b>GalaxyStage</b><br/>map, borders, fleets, trade]
    SV --> SS[<b>SystemStage</b><br/>star, worlds, ports, battles]
    Main --> Pg[<b>Pages</b><br/>system, colonies, fleets, research,<br/>empires, council, news, help]
    Main --> Cards[<b>Cards</b><br/>finds, regions, bargains,<br/>the Moot, wars, meetings]
    Main --> Au[<b>Audio</b>]
    GS & SS --> Art[<b>Art</b><br/>models, shaders, bakes]
    Pg & Cards --> Skin[<b>Skin</b><br/>colours, fonts, frames]
    Pg & Cards --> Show[<b>Showcase</b><br/>a small live 3D scene in a card]
    Show --> Art
    Main -->|commands| Host
```

`Main` is one class in many files, one for each page or card.

## From a truth to a picture

| In the game | What you see |
| --- | --- |
| People in a colony | Lights of its cities |
| Trade between partners | Freighters on a golden way |
| The queue of a yard | A hull that grows in it |
| A siege | Fires on the world |
| Who is winning a battle | A front that moves, and a board |
| The light a star has lost | A crust with embers |
| A war that has passed | Ruins, wrecks and scrap |

## Models are made by programs

No model is drawn by hand. Change the program, never the `.glb`.

```mermaid
flowchart TB
    Py[Python programs<br/>tools/models] --> Bl[Blender<br/>without a window]
    Bl --> Glb[(.glb models)]
    Glb --> Im[Godot import]
    Im --> Game
    Sh[Shaders<br/>worlds, stars, skies, hulls] --> Game
    Game --> Pic[Pictures of the self-check]
    Pic -->|look and correct| Py
```

## Sound without audio files

```mermaid
flowchart LR
    Ev[Events and orders] --> He[Hearing<br/>what does the player hear?]
    He --> Cu[Cues<br/>makes each sound]
    St[State of the game] --> Co[Composer<br/>writes the music]
    Cu & Co --> Mix[Mix] --> Ear([You])
```

Every sound is computed, and the music is written while you play.

## Two languages

All texts are in English and Spanish and can be changed at any time. The texts of the rules are in `src/Space4X.Host`, and those of each story in its own file.

---

[All pages](Home.md) · Next: [Quality and releases](Quality-and-Releases.md)
