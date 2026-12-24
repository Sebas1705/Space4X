# 1. Godot 4.8 with C# for the screen, plain .NET for the game

Accepted, 2026-12-24.

**Context.** The game needs thousands of moving marks, dense tables and long games that do not slow down. In a spike, Godot 4.8 drew 10,000 ships in about 2 ms; tables were the expensive part.

**Decision.** Godot 4.8 and .NET 10 for the client. The simulation is a plain .NET library that never references the engine.

**Consequences.** Games run headless, in tests and on servers. The engine can be replaced without touching the rules. Large tables must only create the rows that are visible.
