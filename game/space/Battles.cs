using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>
/// A battle seen from close by. Each thing in it is a figure of the game: how many ships are drawn for each side, who shoots more, how far the front has moved and how many ships burn.
/// </summary>
public partial class SystemStage
{
    /// <summary>How a weapon looks. Needles throw short darts, arcs a long lance and aegis a slow ball, so a shot tells who fired it, and its colour for whom.</summary>
    private enum Gunnery { Dart, Lance, Ball }
    private sealed record Shot(Vector3 A, Boat? To, Vector3 End, float Born, float Life, Gunnery Kind, Color C, bool Held);
    private sealed record Wreckage(Craft Craft, Vector3 Way, Vector3 Turn, float Born, float Life);
    private readonly List<Shot> _fire = []; private readonly List<Wreckage> _dying = []; private BattleView? _clash; private int _most; private float _front2, _nextShot;
    private const int Shown = 26; private const float Apart = 3.2f;

    /// <summary>The battle that is on the screen, if there is one.</summary>
    public BattleView? Battle => _clash;
    /// <summary>The middle of the battle.</summary>
    public Vector3? BattleAt => _view is not { } v ? null : _clash is not null ? Field(v).Mid + Field(v).Across * _front2 * .8f + Vector3.Down * .7f : Besieged && Main(v) is { } g ? g.Root.Position + Field(v).Out * (g.Radius + 3) * .55f + Vector3.Up * .4f : null;
    private bool Besieged => _view is { } v && _system >= 0 && v.Systems[_system].SiegeBy >= 0;
    /// <summary>The direction from which the first camp stands on the left.</summary>
    public Vector3 BattleSide => _view is not { } v ? Vector3.Back : _clash is not null ? -Field(v).Out : (Field(v).Across - Field(v).Out * .5f).Normalized();
    public int Shots => _fire.Count;
    public int Dying => _dying.Count;
    public int ShipsOf(int empire) => _boats.Values.Count(b => b.Owner == empire);

    private void Muster(Snapshot v)
    {
        var was = _clash; _clash = v.Battles.FirstOrDefault(b => b.System == _system); if (_clash is null) { _most = 0; _front2 = 0; return; }
        if (was is null) { _most = 0; _front2 = _clash.Edge / 100f; } _most = Math.Max(_most, Math.Max(CampSize(0), CampSize(1)));
    }

    private int CampSize(int camp) => _clash!.Sides.Where(s => s.Camp == camp).Sum(s => s.Size);
    private int CampOf(int empire) => _clash?.Sides.FirstOrDefault(s => s.Empire == empire)?.Camp ?? 0;
    /// <summary>How many ships are drawn for a fleet: the larger navy of the day the battle began fills the field, and everybody else is measured by it.</summary>
    private int Drawn(FleetView f, int all, int room) => _clash is null || f.From != f.To ? Math.Min(Math.Min(all, 20), room) : Math.Min(Math.Min(all, Math.Max(1, Mathf.RoundToInt((float)Shown * f.Size / Math.Max(1, _most)))), room);

    /// <summary>A battle is fought above the main world, on the side that faces its star.</summary>
    private (Vector3 Mid, Vector3 Out, Vector3 Across) Field(Snapshot v)
    {
        var main = Main(v); var at = main is null ? new Vector3(11, 0, -13) : main.Root.Position; var outward = new Vector3(at.X, 0, at.Z).Normalized(); return (at + Vector3.Up * ((main?.Radius ?? 1) + (main?.Port is null ? 2.7f : 5.4f)), outward, outward.Cross(Vector3.Up));
    }

    /// <summary>The place of a ship in a battle: a wall on each side, and the front moves towards whoever is losing.</summary>
    private Vector3 Line(Snapshot v, FleetView f, int n, out Vector3 way)
    {
        var (mid, outward, across) = Field(v); int camp = CampOf(f.Owner); float s = camp == 0 ? -1 : 1; way = across * -s; // the first camp is on the left for whoever looks away from the star
        int before = 0; foreach (var o in v.Fleets) { if (o.Id == f.Id) break; if (o.From == _system && o.To == _system && CampOf(o.Owner) == camp) before += Drawn(o, o.Ships.Sum(), Shown); } n += before;
        int rank = n / 5, row = n % 5; float jitter = Looks.Roll(77, f.Id, n) - .5f, tall = (row - 2) * .95f + (rank % 2 - .5f) * .45f, deep = ((n * 7) % 5 - 2) * .62f + jitter;
        return mid + across * (s * (Apart + rank * 1.15f + jitter * .5f) + _front2 * 2.2f) + Vector3.Up * tall + outward * deep;
    }

    private static readonly StandardMaterial3D Soot = new() { AlbedoColor = new Color(.03f, .025f, .025f, .72f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

    /// <summary>How many shelters are drawn for an empire: enough to see them, never a wall of bubbles, and fewer for the smaller side.</summary>
    private int Bubbles(int empire) => _clash?.Sides.FirstOrDefault(s => s.Empire == empire) is { } s ? Math.Max(1, Mathf.RoundToInt(3f * s.Size / Math.Max(1, _most))) : 3;

    /// <summary>The part of a side that has already been lost, from 0 to 1.</summary>
    private float Hurt(int empire) => _clash?.Sides.FirstOrDefault(s => s.Empire == empire) is { } s ? s.Lost.Sum() / (float)Math.Max(1, s.Lost.Sum() + s.Ships.Sum()) : 0;

    /// <summary>A ship that is lost does not vanish: it falls out of the line, burns and breaks.</summary>
    private void Fall(Boat b)
    {
        if (_dying.Count >= 14) { Burst(b.Craft.Position, 1.6f, 1.1f, 0, Colors.White); b.Craft.QueueFree(); return; }
        var way = -b.Way.Normalized() * (.5f + GD.Randf() * .5f) + Vector3.Down * (.35f + .5f * GD.Randf()) + new Vector3(GD.Randf() - .5f, 0, GD.Randf() - .5f) * .5f; b.Craft.Thrust = 0; b.Craft.Aim = null;
        b.Craft.Thrust = 0; foreach (var m in Art.Find<MeshInstance3D>(b.Craft)) m.MaterialOverlay = Soot; // a wreck loses its colours: only those who still fight count for a side
        _dying.Add(new(b.Craft, way, new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * 2.4f, (float)_time, 1.8f + GD.Randf() * 1.4f)); Burst(b.Craft.Position, .5f, .5f, 0, Colors.White);
    }

    private void Break(float delta)
    {
        for (int i = _dying.Count - 1; i >= 0; i--)
        {
            var d = _dying[i]; float t = ((float)_time - d.Born) / d.Life; d.Craft.Position += d.Way * delta * (.4f + t); d.Craft.RotateObjectLocal(d.Turn.Normalized(), d.Turn.Length() * delta * (.3f + t)); if (GD.Randf() < delta * 9) Burst(d.Craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .5f, .12f + .18f * GD.Randf(), .5f, 0, Colors.White);
            if (t < 1) continue; Burst(d.Craft.Position, 1.15f, .9f, 0, Colors.White); Burst(d.Craft.Position, 1.3f, .7f, 2, new Color(.62f, .55f, .48f)); Sounded?.Invoke("space.blast", d.Craft.Position); d.Craft.QueueFree(); _dying.RemoveAt(i);
        }
    }

    private void Fight(Snapshot v, Boat[] boats, bool fight, float delta)
    {
        Break(delta); Land(); var s = v.Systems[_system]; _front2 = Mathf.MoveToward(_front2, (_clash?.Edge ?? 0) / 100f, delta * .25f); if (boats.Length == 0) return;
        if (fight && _clash is { } c)
        {
            foreach (var b in boats) if (b.Craft.Aim is null || GD.Randf() < delta * .4f) { var foes = boats.Where(o => v.Empires[b.Owner].Enemies.Contains(o.Owner)).ToArray(); if (foes.Length > 0) b.Craft.Aim = foes[GD.Randi() % foes.Length].Craft.Position; }
            foreach (var b in boats) if (Looks.Roll(5, b.Fleet, b.Type * 40 + b.Number) < Hurt(b.Owner) * .6f && GD.Randf() < delta * 3.5f) Burst(b.Craft.Position + b.Craft.Basis.Z * .8f, .08f + .10f * GD.Randf(), .7f, 0, Colors.White); // it burns
            _nextShot -= delta * Mathf.Min(1, _rate) * Mathf.Min(26, 8 + boats.Length * .5f); for (int k = 0; _nextShot <= 0 && k < 4; k++, _nextShot += 1)
            {
                // Whoever does more harm shoots more: the figures of the game, not the number of models
                float roll = GD.Randf() * c.Sides.Sum(x => Math.Max(1, x.Might)); var side = c.Sides[^1]; foreach (var x in c.Sides) if ((roll -= Math.Max(1, x.Might)) <= 0) { side = x; break; }
                var own = boats.Where(b => b.Owner == side.Empire).ToArray(); if (own.Length == 0) continue; var from = own[GD.Randi() % own.Length]; var enemies = boats.Where(o => v.Empires[from.Owner].Enemies.Contains(o.Owner)).ToArray(); if (enemies.Length == 0) continue;
                var to = enemies.OrderBy(e => e.Craft.Position.DistanceSquaredTo(from.Craft.Position) * (.6f + GD.Randf())).First(); from.Craft.Aim = to.Craft.Position; bool held = Stopped(v, boats, from.Craft.Position, to, out var skin); Shoot(from, to, held ? skin : to.Craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .35f, held);
            }
        }
        else
        {
            var siege = boats.Where(b => s.SiegeBy == b.Owner).ToArray(); if (siege.Length == 0) { foreach (var b in boats) b.Craft.Aim = null; return; }
            var main = Main(v); if (main is null || GD.Randf() > delta * 7 * Mathf.Min(1, _rate)) return; var from = siege[GD.Randi() % siege.Length]; if (GD.Randf() < .5f && siege.FirstOrDefault(b => b.Type == 2) is not null) { var heavy = siege.Where(b => b.Type == 2).ToArray(); from = heavy[GD.Randi() % heavy.Length]; }
            var at = main.Root.Position; from.Craft.Aim = at; var hit = at + ((from.Craft.Position - at).Normalized() + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .8f).Normalized() * main.Radius; if (from.Type == 2) { if (_bolts.Count < 24) { _bolts.Add((from, from.Craft.Position, hit - at, (float)_time)); Sounded?.Invoke("space.throw", from.Craft.Position); } return; } // an aegis does not shoot at a world: it throws
            Shoot(from, null, hit, false);
        }
    }

    private void Shoot(Boat from, Boat? to, Vector3 end, bool held)
    {
        if (_fire.Count >= 90) return; var kind = (Gunnery)from.Type; var a = from.Craft.Position - from.Craft.Basis.Z.Normalized() * .45f; float far = a.DistanceTo(end); var c = Looks.Deep(from.Owner); Sounded?.Invoke(Gun(from), from.Craft.Position); Burst(a, kind == Gunnery.Dart ? .16f : .3f, .22f, 2, c);
        for (int i = 0; i < (kind == Gunnery.Dart ? 3 : 1); i++) _fire.Add(new(a, to, end, (float)_time + i * .09f, kind switch { Gunnery.Dart => far / 17, Gunnery.Lance => .42f, _ => far / 7.5f }, kind, c, held));
    }

    /// <summary>What a shot does when it arrives.</summary>
    private void Land()
    {
        for (int i = _fire.Count - 1; i >= 0; i--)
        {
            var x = _fire[i]; if (_time - x.Born < (x.Kind == Gunnery.Lance ? .12f : x.Life)) continue;
            if (x.Kind != Gunnery.Lance || !_landed.Contains(x)) { float size = x.Kind switch { Gunnery.Dart => .16f, Gunnery.Lance => .36f, _ => .42f }; Burst(x.End, size, .45f, x.Held ? 1 : 2, x.C); if (x.Held) Sounded?.Invoke("space.skin", x.End); else if (x.Kind != Gunnery.Dart) Burst(x.End, size * .5f, .4f, 0, Colors.White); if (x.Kind == Gunnery.Lance) _landed.Add(x); }
            if (_time - x.Born >= x.Life) { _landed.Remove(x); _fire.RemoveAt(i); }
        }
    }
    private readonly HashSet<Shot> _landed = [];

    /// <summary>Writes the shots into the mesh of the beams and says how many there are.</summary>
    private int DrawFire(MultiMesh m, int n)
    {
        foreach (var x in _fire)
        {
            if (n >= Beams) break; float t = (float)(_time - x.Born) / x.Life; if (t < 0 || t > 1) continue; var way = x.End - x.A; float far = way.Length(); if (far < .05f) continue; way /= far;
            float long_ = x.Kind switch { Gunnery.Dart => .75f, Gunnery.Lance => far, _ => .55f }, wide = x.Kind switch { Gunnery.Dart => .030f, Gunnery.Lance => .050f * (1 - .5f * t), _ => .13f }, head = x.Kind == Gunnery.Lance ? far : far * t, tail = Mathf.Max(0, head - long_); if (head - tail < .02f) continue;
            m.SetInstanceTransform(n, new Transform3D(new Basis(new Quaternion(Vector3.Up, way)) * Basis.FromScale(new Vector3(wide, head - tail, wide)), x.A + way * (head + tail) / 2)); m.SetInstanceColor(n, x.C); m.SetInstanceCustomData(n++, new Color(x.Kind == Gunnery.Lance ? 1 - t : 1, 1 + (int)x.Kind, 0, 0));
        }
        return n;
    }
}
