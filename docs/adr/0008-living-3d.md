# 8. A living 3D world, and an interface that belongs to it

Accepted, 2026-12-26. Rule set by the owner.

**Context.** 0.2.0 showed the galaxy as flat dots and the empire as plain text. The owner calls that a defect: the world, the interface and the models must be 3D and alive.

**Decision.**
- Space is a real 3D scene that fills the window. The panels are glass over it. There is no flat map to fall back to.
- What moves tells something true: city lights follow people, freighters follow trade, the hull in the yard follows the building queue, fires follow a siege, beams follow a battle.
- Looks come from the number of the galaxy and from the snapshot (`Looks` in `game/space/Art.cs`). They are never saved and the rules never read them.
- Models are original and made by a program, `tools/models/build.py`, so they can be made again. Worlds, stars and skies are painted by shaders, once per world.
- Still pictures are not enough proof. A change of looks is judged on the pictures of `--tour`, and its cost on `--check`.

**Consequences.** Saves and determinism did not change. The kind of a world is only a picture until a rule needs it; then it must move to the simulation. The game now needs a real graphics card, and it has only been measured on a fast one. Models made by a program are correct rather than memorable, and portraits will need an artist.
