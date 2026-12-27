# 26. Stories that last the whole game

Accepted, 2026-12-27.

**Context.** The finds of ADR 9 were cards that stood alone. A second study measured that between the years 60 and 150 only 5 % of the cards were new, and that 97 % of what a second game shows was already known (row 20 of `docs/gaps.md`).

**Decision.**
- **A story has chapters, years apart.** A signal begins it, and an explorer has to study it. Each answer leads to another chapter, or to the end. An empire lives a few stories at the same time and never the same one twice.
- **It remembers.** An answer can leave a mark. A later chapter then adds a sentence about it, and offers answers that nobody else has. The card says why they are there: "You can because in year 60 you answered...".
- **A chapter is a find.** It is shown, decided, saved, delegated and guided like one, so bots and advisors need no new rule. Only the waiting, the marks and the other empire of the story are new (`Stories.cs`).
- **One file for each story** in `content/stories`, with its rules and its words in both languages. The loader refuses a story that goes back, that has a chapter to which nothing leads, or that asks for a mark that nothing leaves. The words are not part of the hash of the content: to correct a sentence does not spoil a save.
- **Other empires** can be in a story, and what they think of you changes.
- **No find comes twice, and not all come.** Each empire is dealt 11 of the 20 finds that stand alone and 11 of the 16 stories.
- **The page News keeps them.** Each story has a thread with a stud for every chapter, and can be read again from the beginning.

**Measured** with the runner mode `stories`, three groups of 90 games (seeds from 0, 50000 and 120000). The numbers of the deal were chosen with the first two; the third only confirms them:

| | 0.20.0 | 0.21.0 |
| --- | --- | --- |
| New cards by decade until year 120 | 5 % of the cards from year 60 to 150 were new | never less than 3.2 |
| Cards of a second game that were in the first | 97 % | 48, 49 and 48 % |
| Answers that needed something done before | none | about 3 in each game |

**What we learnt.** With 10 stories the decades nearly passed and two games were too alike (67 %). To deal fewer stories to each game made them differ, but the last decades went empty. Only more stories solved both: with 14 one group of games passed and the other failed by a little, with 16 the three pass, though with a small margin.

**Consequences.** Saves of 0.20.0 cannot be opened. A story costs about 13 KB of text. Whoever adds one should run `stories` again, because each new story also changes how often the others appear. On a low screen the answers stand side by side; the self-check opens every chapter with all it can remember.
