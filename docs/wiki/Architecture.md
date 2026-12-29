# Architecture

The rules know nothing about the screen, and the screen never touches the rules. Between them stands a host that runs the game on its own thread.

## Projects

```mermaid
flowchart BT
    Sim[<b>Space4X.Sim</b><br/>rules, integers only<br/>no engine, no clock]
    Ai[<b>Space4X.Ai</b><br/>bots and advisers] --> Sim
    Host[<b>Space4X.Host</b><br/>thread, snapshots, texts,<br/>guide, updates] --> Ai
    Sound[<b>Space4X.Sound</b><br/>makes sounds and music]
    Game[<b>game</b><br/>Godot: 3D, interface, audio] --> Host
    Game --> Sound
    Runner[<b>Space4X.Runner</b><br/>thousands of games<br/>without a screen] --> Ai
    Runner --> Host
    Runner --> Sound
    Tests[<b>Space4X.Tests</b>] --> Host
    Tests --> Runner
    Host --> Content[(content<br/>rules and stories<br/>as data)]
```

An arrow means "uses". It is written in C# on .NET 10, with Godot 4.8 for the game.

| Rule | Why |
| --- | --- |
| Every change is a `Command` that the simulation accepts or refuses | One place to check. What a bot can do, a player can do |
| The interface reads snapshots | It can be drawn at any speed without stopping the game |
| Rules are in `Space4X.Sim`, values in `content/core.json` | Balance changes need no code |
| `Snapshot.Can` says which buttons are on | The screen cannot invent a rule |

## The road of an order

```mermaid
sequenceDiagram
    actor Player
    participant UI as Interface (Godot thread)
    participant Host as SimHost (its own thread)
    participant World as World (rules)
    participant Bots
    Player->>UI: presses a button
    UI->>Host: Submit(command), into a queue
    Host->>World: Submit(command)
    alt refused
        World-->>Host: a reason, and nothing changes
        Host-->>UI: refused, with the reason
    else accepted
        World-->>Host: done, with events
    end
    loop each day that is due
        Host->>Bots: Act
        Bots->>World: Submit(their commands)
        Host->>World: Step, one day
    end
    Host->>Host: make a new Snapshot
    UI->>Host: read Current, every frame
    Host-->>UI: the last Snapshot
    UI-->>Player: world and pages, up to date
```

An order is answered at once, also while the clock stands.

## The thread of the host

```mermaid
flowchart TB
    A[Take what is in the queue:<br/>orders, speed, load, save] --> B{Days due?}
    B -->|yes, for at most 25 ms| C[Bots act, the world steps]
    C --> B
    B -->|no| D[Save by itself,<br/>every 20 seconds]
    D --> E{Did anything change?}
    E -->|yes| F[Publish a snapshot,<br/>then the alerts]
    E -->|no| G[Wait 8 ms]
    F --> P{Does an alert ask you?}
    P -->|yes| Q[Stop the clock] --> G
    P -->|no| G
    G --> A
```

At the highest speed it does not wait. If something fails, the clock stops and the game that was running stays.

## Advisers are bots

`Bot` plays one empire through ten **duties**. A rival has all of them; your adviser has only those you hand over. Which ones is known by the host and not by the rules, and it is stored in the header of the save. A bot keeps no memory of its own, so a loaded game goes on like the original.

---

[All pages](Home.md) · Next: [The simulation](The-Simulation.md)
