# Quality and releases

A strategy game is hard to test by looking at it, so the project asks machines questions that can be answered with yes or no.

## Four kinds of proof

```mermaid
flowchart TB
    C[A change] --> T[<b>Unit tests</b><br/>rules, saves, texts,<br/>the same checksum]
    C --> R[<b>Runner</b><br/>hundreds of games between bots<br/>that answer one question]
    C --> S[<b>Self-check</b><br/>the real interface plays,<br/>checks and takes pictures]
    C --> P[<b>A person</b><br/>is it fun? is it clear?]
    T & R & S --> M[Numbers in docs/p0-results.md]
    P -.->|the part that is missing| M
```

Examples of what the runner asks:

| Mode | Question |
| --- | --- |
| `delegation` | Do governors reach 80 % of what direct orders make? |
| `species` | Does each species win 15 to 35 % of the games? |
| `wars` | Do less than 25 % of the systems taken go back? |
| `ends` | Is each way to win used in at least 20 % of the games? |
| `bench` | Is an average day at most 2 ms? |

The [README](https://github.com/Sebas1705/Space4X#measure) lists them all. Some are known to fail or to pass by little: the [measurements](https://github.com/Sebas1705/Space4X/blob/main/docs/p0-results.md) say which.

## Rounds

```mermaid
flowchart TB
    G[Compare with the genre] --> A[Open a gap,<br/>with a measure that closes it]
    A --> D[Decide: an ADR]
    D --> B[Build it]
    B --> M{Measured on games<br/>that were not used to tune it}
    M -->|no| B
    M -->|yes| W[Write the result,<br/>also what did not work]
    W --> G
```

## Continuous integration

Each pull request, and each change of `main`, runs the unit tests, 20 whole games and the build of the game on Windows and on Linux.

## From a change to your computer

```mermaid
flowchart TB
    PR[Pull request] --> CI{CI is green} --> Main[main]
    Main --> Tag[Tag vX.Y.Z]
    Tag --> Pack[Packages built on a PC:<br/>installer and zip]
    Pack --> Rel[GitHub Release<br/>with SHA-256]
    Rel --> Look[The game looks for<br/>a new version when it starts]
    Look --> Btn[One button: download, check,<br/>save, install and open again]
```

The game sends nothing about you or your games. The search can be turned off in the menu, and a copy from the zip gets a link and not a button. The steps are in [`RELEASE.md`](https://github.com/Sebas1705/Space4X/blob/main/docs/RELEASE.md).

---

[All pages](Home.md)
