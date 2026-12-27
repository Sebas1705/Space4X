using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Duskwings on the map of the galaxy: a few of each flock, their nest and the stars that they have dimmed.</summary>
public partial class GalaxyStage
{
    private sealed class Cloud { public Vector3 At, Way = Vector3.Forward; public bool Fresh = true; }
    private readonly Dictionary<int, Cloud> _clouds = []; private MultiMeshInstance3D _moths = null!; private MeshInstance3D? _nest; private static readonly Color Dusk = new("a98bff");
    /// <summary>One point for every flock.</summary>
    public IEnumerable<(int Id, Vector3 At)> Flocks => _clouds.Select(c => (c.Key, c.Value.At));

    private void Swarm(Snapshot v, float delta, bool snap)
    {
        _moths ??= this.Many(Art.Herd("duskwing_far"), null, 200); var m = _moths.Multimesh; int n = 0; var w = v.Swarm; bool nest = w is { Stage: SwarmStage.Stirring or SwarmStage.Awake };
        if (nest && _nest is null) _nest = this.Put(Art.Herd("chrysalis")); if (_nest is not null) { _nest.Visible = nest; if (nest) { _nest.Transform = new Transform3D(new Basis(Vector3.Up, (float)_time * .10f).Scaled(Vector3.One * Unit * (.085f + (w!.Stage == SwarmStage.Awake ? .035f : 0))), _at[w.Nest]); Life(w); } }
        foreach (int id in _clouds.Keys.Where(id => w?.Flocks.Any(f => f.Id == id) != true).ToArray()) { for (int i = 0; i < 9; i++) _sparks.Add((_clouds[id].At + new Vector3(GD.Randf() - .5f, GD.Randf() * .4f, GD.Randf() - .5f) * Unit * .5f, (float)_time, Unit * .14f * GD.Randf(), GD.Randf())); _clouds.Remove(id); }
        if (w is null) { m.VisibleInstanceCount = 0; return; }
        void Moth(Vector3 at, Vector3 way, float size, int seed, float fed, float rest) { if (n >= m.InstanceCount) return; m.SetInstanceTransform(n, new Transform3D(Basis.LookingAt(way, Vector3.Up).Scaled(Vector3.One * Unit * size), at)); m.SetInstanceColor(n, Colors.White); m.SetInstanceCustomData(n++, new Color(seed * .137f % 1, fed, 1.6f, rest)); }
        float most = w.Flocks.Length == 0 ? 1 : Mathf.Max(1, w.Flocks.Max(f => f.Worth));
        foreach (var f in w.Flocks)
        {
            if (!_clouds.TryGetValue(f.Id, out var c)) _clouds[f.Id] = c = new Cloud(); bool flying = f.From != f.To && f.Days > 0; Vector3 a = _at[f.From], b = _at[f.To], goal = flying ? a.Lerp(b, 1 - (float)f.DaysLeft / f.Days) + Vector3.Up * Unit * .13f : a;
            if (flying) c.Way = c.Way.Slerp((b - a).Normalized(), c.Fresh || snap ? 1 : 1 - Mathf.Exp(-4 * delta)).Normalized(); c.At = c.Fresh || snap ? goal : c.At.Lerp(goal, 1 - Mathf.Exp(-6 * delta)); c.Fresh = false;
            int all = 5 + (int)(6 * f.Worth / most); float fed = v.Systems[f.From].Dim / 100f; var side = c.Way.Cross(Vector3.Up).Normalized();
            for (int i = 0; i < all; i++)
            {
                float s = f.Id * 1.7f + i * 2.399f, t = (float)_time;
                if (flying) { int row = (i + 1) / 2; var at = c.At + (side * (i % 2 == 0 ? 1 : -1) * row * .13f - c.Way * row * .11f + Vector3.Up * .03f * Mathf.Sin(t * 1.3f + s)) * Unit; Moth(at, c.Way + side * .15f * Mathf.Sin(t + s), .052f, f.Id * 20 + i, fed, 0); }
                else
                { // around the star, turned to its light
                    float turn = s + t * (.22f + .05f * (i % 3)), high = .55f * Mathf.Sin(s * 1.9f + t * .3f), r = (.21f + .04f * Mathf.Sin(t * .7f + s * 3)) * Unit; var out_ = new Vector3(Mathf.Cos(turn) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Sin(turn) * Mathf.Cos(high)); var ahead = new Vector3(-out_.Z, 0, out_.X);
                    Moth(c.At + out_ * r, (ahead - out_ * .8f).Normalized(), .046f, f.Id * 20 + i, fed, .25f);
                }
            }
        }
        if (nest) for (int i = 0; i < (w.Stage == SwarmStage.Awake ? 4 + w.Life / 12 : 3); i++) { float t = (float)_time * .35f + i * 2.1f, r = Unit * (.26f + .03f * (i % 4)); var out_ = new Vector3(Mathf.Cos(t), .35f * Mathf.Sin(t * 1.7f + i), Mathf.Sin(t)); Moth(_at[w.Nest] + out_ * r, new Vector3(-out_.Z, .1f, out_.X).Normalized(), .038f, 900 + i, 1, 0); }
        m.VisibleInstanceCount = n;
    }

    /// <summary>The nest beats like a heart, and weaker the less is left of it.</summary>
    public static void Life(SwarmView w) { foreach (var part in new[] { "husk", "web", "lamp" }) ((ShaderMaterial)Art.Metal(part, -1)).SetShaderParameter("life", w.Stage == SwarmStage.Stirring ? .35f : w.Life / 100f); }

    /// <summary>Where ships and duskwings fight.</summary>
    private static IEnumerable<int> Hunts(Snapshot v) => v.Swarm is not { } w ? [] : v.Fleets.Where(f => f.From == f.To).Select(f => f.From).Distinct().Where(s => (s == w.Nest && w.Stage == SwarmStage.Awake) || w.Flocks.Any(k => k.From == s && k.To == s));
}

/// <summary>Duskwings from close by. They drink from the star, fall upon whoever disturbs them and break like glass.</summary>
public partial class SystemStage
{
    private sealed class Moth { public Vector3 At, Way = Vector3.Forward; public int Flock, Number; public float Size; public bool Fresh = true; public Vector3 Goal, Look; public float Rest; }
    private readonly List<Moth> _moths = []; private MultiMeshInstance3D? _herd, _sips; private MeshInstance3D? _husk; private ShaderMaterial? _sun, _corona; private float _dim, _sunSize; private Color _tint;
    /// <summary>How many duskwings can be seen here, how many of them drink, and how dark the star is.</summary>
    public int Moths => _moths.Count;
    public int Drinking => _sips?.Multimesh.VisibleInstanceCount ?? 0;
    public float Dimness => _dim;
    public bool HasNest => _husk is not null;
    /// <summary>One point for the duskwings that are here.</summary>
    public Vector3? SwarmMiddle => _moths.Count == 0 ? null : _moths.Any(m => m.At.Length() < Edge * .5f) ? Vector3.Down * _sunSize * 1.9f : _moths.Aggregate(Vector3.Zero, (a, m) => a + m.At) / _moths.Count;

    private void Forget() { _moths.Clear(); _husk = null; }

    private bool Hunting(Snapshot v) => _moths.Count > 0 && v.Swarm is { } w && v.Fleets.Any(f => f.From == _system && f.To == _system) && ((w.Nest == _system && w.Stage == SwarmStage.Awake) || w.Flocks.Any(f => f.From == _system && f.To == _system));

    private static float Part(FlockView f) => f.From == f.To || f.Days == 0 ? -1 : 1 - (float)f.DaysLeft / f.Days;

    private void Roost(Snapshot v)
    {
        var w = v.Swarm; bool nest = w is { Stage: SwarmStage.Stirring or SwarmStage.Awake } && w.Nest == _system; if (nest && _husk is null) _husk = _all.Put(Art.Herd("chrysalis")); if (!nest && _husk is not null) { for (int i = 0; i < 26; i++) Burst(new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f).Normalized() * _sunSize * 1.7f, 1 + 3 * GD.Randf(), 1 + GD.Randf(), 0, Colors.White); _husk.QueueFree(); _husk = null; }
        if (nest) GalaxyStage.Life(w!); var want = new Dictionary<int, int>(); if (nest) want[0] = w!.Stage == SwarmStage.Awake ? 10 + w.Life * 26 / 100 : 5;
        if (w is not null) { float most = w.Flocks.Length == 0 ? 1 : Mathf.Max(1, w.Flocks.Max(f => f.Worth)); foreach (var f in w.Flocks) { float t = Part(f); if (f.From != _system && f.To != _system || (t >= 0 && f.To == _system && f.From != _system && t < .5f) || (t >= .5f && f.From == _system && f.To != _system)) continue; want[f.Id] = 14 + (int)(26 * f.Worth / most); } }
        bool fight = Hunting(v) || v.Fleets.Any(f => f.From == _system && f.To == _system);
        for (int i = _moths.Count - 1; i >= 0; i--)
        {
            var m = _moths[i]; if (want.TryGetValue(m.Flock, out int n) && m.Number < n) continue;
            if (fight) { Burst(m.At, m.Size * 3.2f, .9f, 0, Colors.White); Burst(m.At, m.Size * 2.4f, .7f, 1, new Color("b9a0ff")); if (i % 5 == 0) Sounded?.Invoke("space.skin", m.At); } _moths.RemoveAt(i);
        }
        foreach (var (id, n) in want) for (int i = 0; i < n; i++) if (!_moths.Any(m => m.Flock == id && m.Number == i)) _moths.Add(new Moth { Flock = id, Number = i, Size = (id == 0 ? .26f : .34f) * (.75f + .55f * Looks.Roll(v.Seed, id, 500 + i)) });
    }

    private void Flutter(Snapshot v, Boat[] boats, float delta, bool snap)
    {
        var w = v.Swarm; float want = Mathf.Max(v.Systems[_system].Dim / 100f, w is { Stage: SwarmStage.Stirring } && w.Nest == _system ? .7f : 0); _dim = snap ? want : Mathf.MoveToward(_dim, want, delta * .5f); float left = 1 - _dim;
        _sun?.SetShaderParameter("dim", _dim); _corona?.SetShaderParameter("dim", _dim); _light.LightEnergy = 2.1f * Mathf.Lerp(.16f, 1, left); _light.LightColor = _tint.Lerp(Colors.White, .55f).Lerp(new Color(1, .42f, .22f), _dim * .8f);
        if (_husk is not null) { _husk.Scale = Vector3.One * _sunSize * (w!.Stage == SwarmStage.Awake ? 1.02f : .86f) * (1 + .012f * Mathf.Sin((float)_time * 1.2f)); _husk.Rotation = new Vector3(.10f, (float)_time * .035f, .07f); }
        if (_moths.Count == 0 || w is null) { if (_herd is not null) _herd.Multimesh.VisibleInstanceCount = 0; if (_sips is not null) _sips.Multimesh.VisibleInstanceCount = 0; return; }
        _herd ??= this.Many(Art.Herd("duskwing"), null, 220); _sips ??= this.Many(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 7, Rings = 14, CapTop = false, CapBottom = false }, Art.Shade("sip"), 90);
        bool hunt = Hunting(v) && boats.Length > 0; float t = (float)_time; var flocks = w.Flocks.ToDictionary(f => f.Id); var herd = _herd.Multimesh; var sips = _sips.Multimesh; int n = 0, k = 0;
        foreach (var m in _moths)
        {
            var f = flocks.GetValueOrDefault(m.Flock); float part = f is null ? -1 : Part(f), s = m.Flock * 3.7f + m.Number * 2.399f; bool drinks = false;
            if (part >= 0 && f!.From != f.To)
            { // on the way in or out, in a long loose cloud
                bool leaving = f.From == _system; var way = _gates.FirstOrDefault(g => g.System == (leaving ? f.To : f.From)).Way; if (way == Vector3.Zero) way = Vector3.Forward; float d = leaving ? Mathf.Lerp(_sunSize * 1.8f, Edge, part * 2) : Mathf.Lerp(Edge, _sunSize * 1.8f, part * 2 - 1); if (leaving is false) way = -way; var side = way.Cross(Vector3.Up);
                m.Goal = (leaving ? way : -way) * d + side * (3.4f * Mathf.Sin(s * 2.3f) + .8f * Mathf.Sin(t * .8f + s)) + Vector3.Up * (2 + 2.2f * Mathf.Sin(s * 1.1f) + .5f * Mathf.Sin(t + s)) - way * 4 * Mathf.Sin(s * .9f); m.Look = way; m.Rest = 0;
            }
            else if (hunt && m.Number % 3 != 2)
            { // they fall upon the ships, turn over them and come back
                var prey = boats[(m.Number * 7 + m.Flock) % boats.Length].Craft.Position; float q = t * (.75f + .06f * (m.Number % 5)) + s; var swing = new Vector3(Mathf.Sin(q), .55f + .45f * Mathf.Cos(q * 1.3f), Mathf.Cos(q * .9f + s)) * (1.2f + 2.6f * (.5f + .5f * Mathf.Sin(q * .53f))); m.Goal = prey + swing; m.Look = Vector3.Zero; m.Rest = 0;
            }
            else
            { // around the star or the nest, turned to the light; now and then one of them flies a round
                float round = Mathf.SmoothStep(.75f, .98f, Mathf.Sin(t * .13f + s * 5)), turn = s + t * (.035f + .02f * (m.Number % 4)) * (m.Number % 2 == 0 ? 1 : -1) + round * 1.4f, high = .95f * Mathf.Sin(s * 1.93f + t * .05f), r = _sunSize * ((_husk is null ? 1.42f : 2.15f) + .30f * Mathf.Sin(s * 3.1f) + .06f * Mathf.Sin(t * .9f + s) + round * .9f);
                var out_ = new Vector3(Mathf.Cos(turn) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Sin(turn) * Mathf.Cos(high)); m.Goal = out_ * r; m.Look = round > .1f ? Vector3.Zero : -out_ + Vector3.Up * .25f; m.Rest = round > .1f ? 0 : .28f; drinks = m.Flock > 0 && round < .1f && f!.Target == _system && _dim < .99f && !Hunting(v);
            }
            var before = m.At; m.At = m.Fresh || snap ? m.Goal : m.At.Lerp(m.Goal, 1 - Mathf.Exp(-(hunt ? 2.2f : 1.4f) * delta)); var moved = m.At - before; var look = m.Look != Vector3.Zero ? m.Look.Normalized() : moved.LengthSquared() > 1e-6f ? moved.Normalized() : m.Way; m.Way = m.Fresh || snap ? look : m.Way.Slerp(look, 1 - Mathf.Exp(-2.6f * delta)).Normalized(); m.Fresh = false; if (m.Way.LengthSquared() < .5f) m.Way = Vector3.Forward;
            if (n < herd.InstanceCount) { herd.SetInstanceTransform(n, new Transform3D(Basis.LookingAt(m.Way, Mathf.Abs(m.Way.Y) > .98f ? Vector3.Forward : Vector3.Up).Scaled(Vector3.One * m.Size), m.At)); herd.SetInstanceColor(n, Colors.White); herd.SetInstanceCustomData(n++, new Color(s * .137f % 1, m.Flock == 0 ? 1 : .2f + .8f * _dim, hunt ? 2.4f : 1, m.Rest)); }
            if (drinks && k < sips.InstanceCount) { var from = m.At.Normalized() * _sunSize * .97f; var to = m.At + m.Way * m.Size * .5f; var line = to - from; float l = Mathf.Max(.05f, line.Length()), wide = .035f; sips.SetInstanceTransform(k, new Transform3D(new Basis(new Quaternion(Vector3.Up, line / l)) * Basis.FromScale(new Vector3(wide, l, wide)), (from + to) / 2)); sips.SetInstanceColor(k, _tint); sips.SetInstanceCustomData(k++, new Color(.35f + .65f * left, s * .173f % 1, 0, 0)); }
        }
        herd.VisibleInstanceCount = n; sips.VisibleInstanceCount = k; if (!hunt || GD.Randf() > delta * Mathf.Min(24, 6 + boats.Length) * Mathf.Min(1, _rate)) return;
        var ship = boats[GD.Randi() % boats.Length]; var hit = _moths.OrderBy(m => m.At.DistanceSquaredTo(ship.Craft.Position) * (.4f + GD.Randf())).First(); ship.Craft.Aim = hit.At;
        if (GD.Randf() < .72f) { Sounded?.Invoke(Gun(ship), ship.Craft.Position); _shots.Add((ship.Craft.Position, hit.At, (float)_time, Looks.Of(ship.Owner))); Burst(hit.At, .5f + .5f * GD.Randf(), .5f, 1, new Color("b9a0ff")); }
        else { Sounded?.Invoke("space.wing", hit.At); Burst(ship.Craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() - .3f, GD.Randf() - .5f) * .5f, .45f + .5f * GD.Randf(), .7f, 0, Colors.White); }
    }
}
