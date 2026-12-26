# 17. The game makes its own sound

Accepted, 2026-12-26.

**Context.** The game was silent. The owner wants every order and event to be heard, original art only, and no asset that cannot be made again.

**Decision.**
- **Nothing is recorded.** `Space4X.Sound` makes every sound and all the music with sums and its own noise, while the game runs. There are no audio files in the repository.
- **The galaxy gives the key.** Its number chooses the key, the scale and a tune of five notes. All cues use notes of that scale, so they do not clash with the music. The species of the player chooses who plays the tune.
- **The music has four lines:** a bed, a tune, war and wonder. The game moves the volume of each one with the mood (title, peace, war, a Threshold), so a war is heard at once and not when the next phrase begins. A phrase takes eight seconds and rings into the next. It never repeats as a loop.
- **`Hearing` decides what the player hears.** It is a plain table that tests can read. Private events of rivals are silent. If an order brings an event at once, such as a war, the event is heard and not the order.
- **What matters most goes first.** Of the events that wait, the most important is played and old news is dropped, so nothing piles up at full speed. Great news makes the music step back.
- Battles are heard only inside their system, from the left or the right, louder when they are near, and not while the clock stands.
- Music and effects have a volume each in the menu, and `M` silences both. `settings.cfg`, beside the saves, keeps them and the language.

**Consequences.** Rules, saves and determinism do not know about sound. The runner mode `sounds` finds silence, clipping, clicks at a seam, an offset and sounds that lean to one ear, and writes WAV files to listen to. The part `sound` of the self-check records the mix of a real game. A machine can tell that a sound is clean. Only a person can tell whether it is pleasant.

What did not work: phrases that started exactly on time were up to 0.6 s late when a frame took long. Now each one begins with a second of silence that absorbs it. War drums at 45 Hz measured loud, but a small loudspeaker would hardly play them.
