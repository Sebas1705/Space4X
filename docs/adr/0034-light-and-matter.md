# 34. Light and matter

Accepted, 2026-12-29.

**Context.** Every hull was the same soft grey, stone and skin shared one noise, nothing in a card cast a shadow and lamps burnt to flat white (row 27 of `docs/gaps.md`, [study](../models-study.md)). A try with light alone showed that metal still looked like clay.

**Decision.**
- **The model says what each corner is.** `tools/models/build.py` writes three numbers in the colours of the corners: how open the corner is, whether it lies on the ridge of a bevel, and which separate piece it belongs to. No texture is painted for any model.
- **`hull.gdshader` turns them into matter.** Whole pieces are left as bare metal, paint wears off the ridges, dirt gathers where little light comes in, and plates differ a little from each other.
- **`rock.gdshader`** gives stone and basalt layers, cracks and dust on what looks up.
- **`lamp.gdshader`** has two strengths. In space a lamp is strong enough for its halo; in a card, where there is no halo, it is pale in the middle and keeps its colour at the edges.
- **Cards have a studio**: one shadow, and a sky that is mirrored but never seen.
- **War ships stay painted all over.** The colour of a side matters more than bare metal: ADR 32.
- **No shadows in space.** They could hardly be seen and seemed to cost time.

**Measured.**

| | 0.2.0 | Now |
| --- | --- | --- |
| Models of the gallery with 25 burnt white pixels or more | 46 of 84 | 3 of 84, the worst with 45 |
| Battles that the eye of ADR 32 reads right, on the same 96 | 81 | 81 |
| Huge battle of `crowd`, mean of 4 and 8 runs | 6.4 ms a frame | 5.9 ms a frame |

- The difference in time is noise: single runs go from 4.8 to 6.9 ms. What it says is that the new matter costs nothing that can be seen here.
- The first version of the war ships, with more wear and dirt, read 37 of 48 where the old look read 41. They carry about a third of the wear now, and glow a little more.
- The 44 of 48 of ADR 32 was a lucky sample: the same look reads about 84 % on these 96. The same battles read twice differ by one.
- That metals can be told apart is the judgement of the one who made them, from pictures.

**What we learnt.**
- Bare metal chosen plate by plate looks like camouflage. Chosen piece by piece it looks built.
- The engine reads the colour of a plain material as sRGB, also above 1: a lamp of 5.5 was really about 45. Copying the number to a shader lost all halos.

**Consequences.**
- The colours of the corners of `hull`, `dark` and `paint` are numbers now, not shades. Whoever draws them with a plain material gets red and green ships. Light copies for the map (`_far`) keep plain shades.
- Skin is still one spotted colour: that is row 29. Four peoples still share their ships: row 28.
- No person has judged this yet, and it was only measured on a fast graphics card.
