# 9. Finds ask for a decision and never stop

Accepted, 2026-12-26.

**Context.** Exploring was a button and 60 days of waiting, and nothing was left to discover after ten years. The reference of the genre lives from the opposite: what explorers find tells stories and asks for decisions for the whole game.

**Decision.**
- Finds are data (`finds` in `content/core.json`): the thing to show, 2 or 3 answers, and for each answer a cost, the odds and a good and a bad outcome. A new find needs data and texts, not code.
- The first empire that surveys a system finds something in one of three. Later, signals appear in and next to the space of each empire. An explorer must study a signal first, and surveys and studies share the same two explorers.
- An empire holds at most three finds, sees no kind twice before it has seen all that fit, and has a year to answer. The last answer is always free, and it is taken when the time is over. The host asks once more 30 days before.
- The luck of an answer comes from the place, so loading a game again does not change it.
- Costs and gains grow with the number of colonies. Percentages do not.
- The player sees costs, odds and results before choosing. Texts tell the story, never a hidden rule.
- Bots use the same commands, and value each answer by their situation. By default the player decides and the exploration advisor only surveys and studies.

**Consequences.** Everything is measured with the runner mode `finds`. Fixed large gains were tried first and made games 25 % shorter, because an early find was worth years of income. Answers change what an empire gets, but not yet who wins; that needs the later rounds (technology, peaceful play). The 20 finds that can appear by themselves last about 40 years before they repeat.
