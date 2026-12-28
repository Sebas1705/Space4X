# 35. Ships of their own

Accepted, 2026-12-29.

**Context.** Four peoples that share nothing flew the same seven models. Only their ports differed (row 28 of `docs/gaps.md`).

**Decision.**
- **Each people has a fleet**: needle, arc, aegis, explorer, freighter and yard. The classes, their rules and their numbers stay the same.
  - *Sedari* ships float: bells, a parasol that gathers its charge between long fingers, and the great bell with its guard. Their arms sway.
  - *Okhul* ships are hewn: an axe, an old cannon, and a mountain with a furnace for a mouth. Rock, iron bands and chimneys.
  - *Velim* ships grow: a winged seed, a flower, and a cone of hard scales. The explorer is a dandelion, the freighter a pod.
  - *Tarrow* keep the plain hulls of plates, which suit a people that is born in ships.
- **They are made by `tools/models/fleets.py`** and named `<ship>_<people>`. Soft shapes moved to `soft.py`, which the bodies of the species use too.
- **The game asks for a ship by its class**, and `Art.Own` finds the model of the people of its empire. Nothing else knows about it.
- **What grew has no plates**: the hull shader draws it smooth. Civil ships are pearl or green; war ships keep the colour of their empire, as ADR 32 wants.
- **Nobody looks stronger than others.** Ships of a class cover about the same part of the picture; `Art.Girth` corrects their size.

**Results.** The self-check part `outlines` learns the twelve war ships from twelve sides as white shapes, and sees them again from 96 others, about as small as in a battle. In a battle they are seen from the side, up to 49 degrees off, and so are they here.

| | Before | Now |
| --- | --- | --- |
| People told by the outline | 26 % (chance is 25 %) | 96 %, and 94 % in the worst of four groups |
| Class told by the outline | 95 % | 99 % |
| Winning side read in 96 battles by the eye of ADR 32 | 80 | 85 |
| Mean frame of the huge battle | 6.5 ms | 6.0 to 6.4 ms |

The number of battles is too small to say that they read better: they do not read worse.

**What we learnt.**
- With 24 views the measure moved between 88 and 99 % from group to group, and one group failed. We changed the two pairs that were confused most (the Sedari needle and the Okhul fortress), then looked at 96 views instead. The limit is still 90 %.
- Every part that moves by itself is drawn by itself. With each arm on its own the huge battle took about 7 ms a frame; in three groups it takes what it took before.

**Consequences.**
- A new kind of ship needs four models now, and the self-check part `outlines` says whether they can be told apart.
- Broken hulls that drift after a battle are still the same for everybody, and so are the signs of the classes in the interface.
- No person has judged the fleets yet.
