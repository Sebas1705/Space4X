# Study of the models

2026-12-28, on 0.2.0. Of the 89 models that are not light copies for the map, all but the threshold were looked at as the cards show them (self-check part `gallery`), and in battles and systems. The judgement is of the one who made them, from pictures: no person has given an opinion.

## What works

- Silhouettes with an idea behind them: the bell, the chrysalis, the loom, the living tree, the duskwing, the Okhul and the Sedari.
- Everything is original, comes from a program and can be made again. Dark corners are baked into every model.
- Ships have the colour of their empire, and battles can be read.

## What fails

| | Defect | Evidence |
| --- | --- | --- |
| A | **All peoples fly the same ships.** One needle, arc, aegis, explorer, freighter, yard and station for four species. Only ports differ | Seven models shared by everybody; jellyfish and stone giants build the same cruiser |
| B | **Metal looks like grey clay.** One panel texture of soft spots covers every hull, with one grey for all. No edges worn bright, no large marks, no difference between armour, pipes and tanks | Every model with `hull`; none has textures or coordinates of its own |
| C | **Nothing casts a shadow**, and the metal of the cards has nothing to mirror | No light of the game has shadows; the cards have no sky |
| D | **Lamps are white holes.** Engines, beacons and eyes lose their colour and their shape in the cards | Flat white patches all over the gallery: needle, freighter, core taps, power, peace |
| E | **Two of the four peoples look like toys.** The Velim has no face that can be read and the Tarrow is a set of joined tubes. Skin is one spotted colour from head to foot | Limbs are stiff pieces that turn; no skeleton, so nothing bends |
| F | **Detail is where nobody sees it.** An aegis has 136,000 triangles and is about 100 pixels long in a battle; a raider has 8,000 and the scrap 148 | Counts of the files |
| G | **War ships do little with their bodies.** Turrets aim, but no hatch opens and research changes nothing on the hull | Only turrets, rings and flames move |
| H | Some symbols are too plain for the size they are shown at: scrap, truce, vote, vaults, bastions | Gallery |

## A try with light

Branch `feat/lit-models`, not finished: shadows, something to mirror, more metal and lamps that keep their colour.

- In cards it helps: bodies gain weight, lamps gain shape. The metal still looks like clay, so light alone does not close B.
- In space shadows can hardly be seen, and the huge battle of `crowd` went from 5.1 and 5.6 ms a frame to 5.9 and 7.2 (two runs each, so only a hint). Not worth it as it is.
- The new lamps lose their halo in space, because they are too dark for the bloom. They need two strengths.

## Order

1. **Light and matter** (B, C, D). Short, and it lifts every model at once. It goes first so that new ships are judged with it.
2. **Ships of their own for each people** (A, F, G). The largest gap with the reference, where each kind of people has its own fleet, and what is on screen the most.
3. **Peoples that are alive** (E). Bodies that bend, faces that can be read, skin with patterns.
4. **The plain ones** (H).

A program can reach good ships and materials. Faces that are remembered may still need an artist, as ADR 8 says.
