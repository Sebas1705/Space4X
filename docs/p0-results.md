# P0 results

Measured on 2026-12-24 on a Ryzen 9 7950X with an RTX 4080 SUPER, Windows 11, .NET 10, Godot 4.8. No modest computer has been tried.

| Criterion | Target | Result |
| --- | --- | --- |
| Bot games of 200 years without errors, broken state or blocked economies | 100 of 100 | 200 of 200 (seeds 5000–5199); 200 of 200 with 0.8.0 (seeds 5000–5199) |
| Same seed, same checksum | Windows and Linux | Windows yes; **Linux not run yet** (the CI workflow does it) |
| Save, load and continue equals never saving | equal | equal at 4 different days |
| Output of governors against direct orders | ≥ 80 % | 102 % on average, 96 % at worst (20 seeds, 0.8.0) |
| Balanced wars won by a single pile | ≤ 60 % | 14 % (14 decided wars of 20, 0.8.0) |
| Average day / p99 / 200 years, 100 systems and 4 empires | 2 ms / 10 ms / 3 min | 0.03 ms / 0.20 ms / 2.4 s (0.8.0) |
| The same with 300 systems and 8 empires | 2 ms / 10 ms / 3 min | 0.15 ms / 0.60 ms / 11.0 s (0.8.0) |
| 3D view at maximum speed, 2560x1440, 100 / 300 systems (0.3.0, 2026-12-26) | 16.6 ms | 2.7–3.8 / 2.4–5.1 ms on average; p99 up to 19 / 18 ms |

## Read these with care

- **3D view**: the average is far below the target, but at maximum speed the slowest frame in a hundred goes over it. Only a fast graphics card has been measured.
- **Delegation**: governors and the "direct" bot share the rule that picks the next facility, so 102 % shows that delegating costs nothing against *this* bot. It does not show how a good human compares.
- **Single pile**: the criterion only has an upper limit. At 14 %, piling up is clearly the worse plan, more so than in 0.6.0 (28 %); the interesting range is probably 35–50 %.
- **Finds (0.4.0)** make games shorter: half of the victories come before year 89, and before year 106 without finds. Bots hardly ever choose 3 of the 58 answers.
- **Pacts (0.5.0)** make games longer: 33 of 100 have a winner after 200 years, and half of those come after year 146. In groups of 100 games the peaceful empire led between 19 and 30 % while the rules were tuned, so differences of five points mean nothing.
- **Threshold (0.6.0)** gives every game a winner, half of them by about year 157. The runner mode `peace` now judges how often the peaceful empire wins (26 %), because after a victory the others go on fighting and it often falls.
- **Technology (0.7.0)**: random research had 78, 89 and 77 % of the output of the best choice in three groups of 60 games, so one group alone says little. By year 200 the difference is gone. Of 200 games 196 have a winner, 31 % by domination and 67 % by the Threshold. The peaceful empire wins 18 % of 100 games, less than before (26 %) but inside the range.
- **Regions (0.8.0)**: seven groups of 40 games. An empire that refuses everything made between 54 and 114 % of the output of one that bargains, 84 % on average, so one group alone proves nothing. Of 200 games 192 have a winner, 30 % of all by domination and 67 % by the Threshold. The peaceful empire wins 31 % of 100. **One check got worse:** in year 50 random research has a median of 93, 92 and 78 % of the output of the best choice in three groups of 60 games (88, 88 and 82 % on average). The mode `research` wants at most 90 %, so it failed in two of the three. The likely cause, not proven, is that regions slow down whoever grows fastest.
- **Species (0.9.0)**: in groups of 100 games one species won between 18 and 30 % with the final rules; over both groups (seeds 12000 and 12500) 21 to 26 %. `run` finished 100 of 100 games (seeds 12000–12099), 21 % by domination and 75 % by the Threshold. The peaceful empire wins 31 % of 60 games and delegation gives 103 % on average, 95 % at worst (seeds 14000). Before the last change of the bots one of 20 games gave only 79 % with delegation. `research` passes again: the median of random research is 88 and 85 % in two groups of 24. A secession happens in 42 % of 40 games, less than before, because the Sedari never split. A day takes 0.037 ms on average and 0.22 ms at p99.
- **Banners (0.10.0)**: eight groups of 40 wars (seeds 11000 to 18000). Banners won between 32 and 53 % of the decided ones, 48 % in all, so one group alone proves little. Bots play exactly as in 0.9.0: `run`, `peace` and `species` gave the same results in the same galaxies. Small groups mislead: with 60 galaxies `species` failed (13 to 35 %) and with 40 `peace` failed (45 %), and both passed with 100 and 60. A day takes 0.042 ms on average and 0.24 ms at p99.
- **Ship roles (0.11.0)**: `ships` over 480 games is in ADR 16; its single groups move between 16 and 32 %, so one group can fail by luck. Fresh seeds (41000 on): species win 22 to 28 % of 300 games, banners 46 % of 131 decided wars, delegation 99 % (worst 90 %), 100 of 100 games of `run` finish. The peaceful empire wins 26 % of 180 games (24 % with 0.10.0 on the same galaxies) and is alive in 58 % in year 200 (62 %): less than the 75 % that was measured in 0.5.0. A day takes 0.041 ms on average with 100 systems and 0.14 ms with 300.
- **Sound (0.12.0)**: 73 sounds take about 0.1 s and a phrase of eight seconds 0.18 s, both on other threads. Clean in all 12 keys. The recorded mix of a real game is between -21 and -26 LUFS with peaks of -5 dB at the usual volume, and has no silent gaps. Over two runs a frame took 1.7 to 5.8 ms on average, p99 up to 19 ms; the most before was 5.1 and 19 ms. The machine measured this; nobody has listened yet.
- **Guide (0.13.0)**: `guide`, 60 games each: 4 empires (seeds from 1000) win 20 % against 20 % of a bot in the same place, 3 empires (2000) 41 against 35, 60 systems (3000) 25 against 16, 6 empires (4000) 18 against 16. It takes 86 to 119 presses a game, 21 to 27 of them in the first ten years, and the longest time without anything to do is 8 to 9 years. Raising the first banner before or after handing over expansion, and budgets of 10 or 20, made no difference that 80 games can show. The guide adds about 0.5 ms a frame with 300 systems. All frame times were higher that day than in 0.12.0 (3.7 to 9.1 ms, p99 up to 42 ms once), and 0.12.0 measured again was as slow, so the PC was busier.
- **Late crisis (0.14.0)**: `leaders` and `glow` are in ADR 19. The rest of the runner on the same build: 24 of 24 games of `run` finish without problems, 62 % won by the Threshold and 25 % by domination; delegation 100 % (worst 96 %, 20 games); one pile wins 15 % of 163 decided wars; banners win 45 % of 157; ships 16 to 29 % of 100 games; species 20 to 30 % of 160; random research has 78 % of the best output in year 50 (median of 60); an inner crisis in 20 of 20 games; who follows the guide wins 29 % of 24 games, like a bot. The peaceful empire wins 23 % of 60 games and is alive in 91 % in year 100 and 65 % in year 200. An average day takes 0.05 ms, p99 0.22 ms. A battle with duskwings stays under 16.6 ms a frame on average at 1600x900.
- **Packaged game (0.15.0)**: frame times on integrated graphics and on a large card are in ADR 20. The rules did not change, so the runner was not repeated. The check of regions failed in 2 of 4 runs because its game could end first; it now begins with a region close to leaving, and 6 of 6 runs passed.
- **Bots against bots** says that the systems work together. It does not say that the game is fun.
- **1,000 systems and 16 empires** take 134 s for 200 years and slow down 35 times by the end, when there are more than 800 fleets: supply, combat and bot orders compare fleets with each other. Index fleets by system before raising the size of the galaxy.
- In about 1 of 4 games one empire ends with everything, and it has no opposition left.

## What the prototype taught

- An empire reduced to one colony without mines could never build again. Every colony now gathers a little ore.
- Without a limit on stores the economy grew for ever and wars stopped by year 60. Stores are now limited.
- Cheap sieges let one empire take the galaxy before year 80. Raising the cost of a siege five times spread victories over years 40–200.
