using System.Collections.Concurrent;
using System.Diagnostics;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Host;

public sealed record SystemView(int X, int Y, int Owner, int SiegeBy, int SiegePercent, int Colonies, long Population);
public sealed record ColonyView(int System, int Owner, int Species, int Size, int Habitability, long Population, int Stability, int AutonomistPercent, int[] Facilities, Policy Policy, GovernorReason Reason);
public sealed record EmpireView(int Id, int Species, bool Alive, int Systems, int Colonies, long Population, int Techs, long Navy, long[] Stock, long[] Income, int Capital, int[] Enemies);
public sealed record FleetView(int Id, int Owner, int From, int To, int DaysLeft, int Days, int[] Ships, int Size, int Supply);

/// <summary>An immutable picture of the world. The screen only ever sees these, so it can never disturb or slow down the simulation.</summary>
public sealed record Snapshot(int Game, ulong Seed, int Day, int Winner, SystemView[] Systems, (int A, int B)[] Lanes, ColonyView[] Colonies, EmpireView[] Empires, FleetView[] Fleets, WorldEvent[] News);

/// <summary>Runs a game on its own thread. Orders go in through a queue; snapshots come out through one reference.</summary>
public sealed class SimHost : IDisposable
{
    public const int Year = 360, MaxNews = 60;
    /// <summary>Days per second for each speed; the last one has no limit.</summary>
    public static readonly int[] Speeds = [0, 15, 60, 360, int.MaxValue];

    public static Content LoadContent()
    {
        using var s = typeof(SimHost).Assembly.GetManifestResourceStream("core.json")!; using var r = new StreamReader(s);
        return Content.FromJson(r.ReadToEnd());
    }

    public Content Content { get; } = LoadContent();
    public Snapshot Current => _current;
    /// <summary>What ended the simulation or refused the last request, or null.</summary>
    public string? Error => _error;

    private readonly ConcurrentQueue<Action> _requests = new();
    private readonly List<WorldEvent> _news = [];
    private readonly Thread _thread;
    private volatile Snapshot _current;
    private volatile string? _error;
    private volatile int _speed;
    private volatile bool _stop;
    private World _world;
    private Bot[] _bots;
    private (int, int)[] _lanes = [];
    private int _game;

    public SimHost(Setup setup)
    {
        (_world, _bots) = Create(setup); Started(); _current = Take();
        _thread = new Thread(Loop) { IsBackground = true, Name = "Simulation" }; _thread.Start();
    }

    public int Speed { get => _speed; set => _speed = Math.Clamp(value, 0, Speeds.Length - 1); }
    public void NewGame(Setup setup) => _requests.Enqueue(() => { (_world, _bots) = Create(setup); Started(); });
    public void Submit(Command c) => _requests.Enqueue(() => _world.Submit(c));
    public void Save(string path) => _requests.Enqueue(() => SaveGame.Write(path, _world));
    public void Load(string path) => _requests.Enqueue(() => { var w = SaveGame.Read(path, Content); _world = w; _bots = Game.Bots(w.Empires.Count); Started(); });

    private (World, Bot[]) Create(Setup s) => (new World(Content, s), Game.Bots(s.Empires));

    private void Started()
    {
        _game++; _news.Clear();
        _lanes = _world.Systems.SelectMany((s, i) => s.Lanes.Where(v => v > i).Select(v => (i, v))).ToArray();
    }

    private void Loop()
    {
        double owed = 0; long last = Stopwatch.GetTimestamp();
        while (!_stop)
        {
            long now = Stopwatch.GetTimestamp(); double seconds = Math.Min(0.25, Stopwatch.GetElapsedTime(last, now).TotalSeconds); last = now;
            bool changed = false;
            while (_requests.TryDequeue(out var request))
            {
                changed = true;
                try { _error = null; request(); } catch (Exception e) { _error = e.Message; } // the game that was running goes on
            }
            int rate = Speeds[_speed]; owed = rate == 0 ? 0 : owed + seconds * Math.Min(rate, 1_000_000);
            try
            {
                while (owed >= 1 && !_stop && Stopwatch.GetElapsedTime(now).TotalMilliseconds < 25)
                {
                    foreach (var b in _bots) b.Act(_world);
                    _world.Step(); owed--; changed = true;
                    foreach (var e in _world.Events) if (e.Kind is not (EventKind.Battle or EventKind.Surveyed or EventKind.TechDone)) _news.Add(e);
                    if (_news.Count > MaxNews) _news.RemoveRange(0, _news.Count - MaxNews);
                    _world.Events.Clear(); _world.Log.Clear();
                }
                if (owed > 1000) owed = 1000; // a slow computer runs slower; it does not fall behind for ever
            }
            catch (Exception e) { _error = e.Message; _speed = 0; owed = 0; }
            if (changed) _current = Take();
            if (_speed < Speeds.Length - 1) Thread.Sleep(8);
        }
    }

    private Snapshot Take()
    {
        var w = _world;
        var systems = w.Systems.Select((s, i) =>
        {
            var c = s.Planets.Where(p => w.Planets[p].Colony >= 0).Select(p => w.Colonies[w.Planets[p].Colony]).ToArray();
            return new SystemView(s.X, s.Y, s.Owner, s.SiegeBy, s.Siege == 0 ? 0 : (int)(s.Siege * 100 / w.SiegeNeeded(i)), c.Length, c.Sum(x => x.Population));
        }).ToArray();
        var colonies = w.Colonies.Select(c =>
        {
            var p = w.Planets[c.Planet]; long all = c.Population;
            return new ColonyView(p.System, c.Owner, c.Pops.MaxBy(g => g.Amount)!.Species, p.Size, p.Habitability, all, c.Stability,
                (int)(c.Pops.Where(g => g.Leaning == (int)Leaning.Autonomist).Sum(g => g.Amount) * 100 / all), [.. c.Facilities], (Policy)c.Policy, (GovernorReason)c.LastReason);
        }).ToArray();
        var empires = w.Empires.Select((e, i) => new EmpireView(i, e.Species, e.Alive, systems.Count(s => s.Owner == i), colonies.Count(c => c.Owner == i),
            colonies.Where(c => c.Owner == i).Sum(c => c.Population), e.Techs.Sum(), Bot.Strength(w, i), [.. e.Stock], [.. e.Income], w.SystemOf(e.Capital),
            Enumerable.Range(0, w.Empires.Count).Where(o => e.AtWar[o]).ToArray())).ToArray();
        var fleets = w.Fleets.Select(f =>
        {
            int to = f.Moving && f.DaysToNext > 0 ? f.Path[0] : f.System;
            return new FleetView(f.Id, f.Owner, f.System, to, f.DaysToNext, to == f.System ? 0 : w.TravelDays(f, f.System, to), [.. f.Ships], w.FleetSize(f), f.Supply);
        }).ToArray();
        return new Snapshot(_game, w.Seed, w.Day, w.Winner, systems, _lanes, colonies, empires, fleets, [.. _news]);
    }

    public void Dispose() { _stop = true; _thread.Join(2000); }
}
