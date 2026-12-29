# 36. Peoples that are alive

Accepted, 2026-12-29.

**Context.** The bodies of the four peoples were stiff pieces that turned about their joints, and two of the faces could not be read. Nothing that happened in the game showed on them (row 29 of `docs/gaps.md`).

**Decision.**
- **One skin over bones.** `tools/models/bodies.py` makes each body as one surface and hangs it from a skeleton; up to four bones share each corner, so an elbow bends instead of opening. The arms of the Sedari are bent by their shader, because there are too many of them for bones.
- **Skin keeps its pattern.** `flesh.gdshader` reads where each point was at rest, so bark, rock and stripes do not slide when the body bends. Eyes have an iris, a pupil and two lids.
- **Four feelings**: calm, glad, angry and sad. The lids say the same in the four peoples; brows, mouth, ears, petals, posture and colour add to it. `game/space/Bodies.cs` holds the poses and also breathes, blinks and looks around.
- **A feeling always has a reason** that the game knows, and `Feelings.cs` is the only place that decides it: how much your people trust you, a quarrel, what an empire thinks of you, how good a bargain is for it, its vote, and its character at the first meeting.
- **Portraits of persons are nearer.** They show the face and the chest; the whole body was too small on the page of the advisors. The ring of their creed is behind them.
- **No two persons are the same**: head, eyes, jaw, ears, petals and hands have sizes of their own, beside the colours they already had.

**Results.** The self-check part `moods` draws portraits of 104 x 116 points, in grey and with the same mean and contrast. An eye that has seen 14 persons of a people looks only at the face of 14 others.

| 3 groups of persons | Calm or angry | Which of the four (chance is 25 %) |
| --- | --- | --- |
| Sedari | 168 of 168 | 98 % |
| Okhul | 168 of 168 | 98 % |
| Velim | 168 of 168 | 95 % |
| Tarrow | 164 of 168 | 85 % |

The part also checks that the main skin of each body is one piece from limb to limb, and that no corner of it follows different bones on its two sides. Moving a body takes about 0.02 ms a frame.

**Consequences.**
- The machine eye learns the pictures before it is asked; a person does not. **Whether a person reads the faces is not known yet.** The part leaves `quiz.png`, with 16 portraits without names, and the answers in `quiz.txt`.
- The mood also tints the skin. Hue does not reach the measure, because it is grey, but it helps a person.
- A new people needs a skeleton with the names that `Bodies.cs` uses, a pose for each feeling and a line in `moods`.
- The inhabitants of the galaxy (ADR 27) still have no bones.
