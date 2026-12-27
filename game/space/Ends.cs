using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>What the end of the game looks like: threads of light between a Threshold and its anchors, the light of the open way and the crown.</summary>
public static class Ends
{
    public static CylinderMesh Pillar(float low, float high, float tall) => new() { BottomRadius = low, TopRadius = high, Height = tall, RadialSegments = 48, Rings = 12, CapTop = false, CapBottom = false };

    /// <summary>A thread of two crossed ribbons, so that it is seen from everywhere.</summary>
    public static void Tether(SurfaceTool st, Vector3 a, Vector3 b, float wide, Color c, bool halt, float rise = 0, float fade = 1, int steps = 14)
    {
        var way = (b - a).Normalized(); var side = way.Cross(Vector3.Up).Normalized(); float l = a.DistanceTo(b);
        foreach (var across in new[] { side, side.Cross(way).Normalized() }) for (int k = 0; k < steps; k++)
        {
            float t = k / (float)steps, u = (k + 1) / (float)steps; Vector3 At(float x) => a.Lerp(b, x) + Vector3.Up * rise * 4 * x * (1 - x); Vector3 p = At(t), q = At(u), w = across * wide;
            foreach (var (at, x, y) in new[] { (p - w, 0, t), (p + w, 1, t), (q + w, 1, u), (p - w, 0, t), (q + w, 1, u), (q - w, 0, u) }) { st.SetColor(c); st.SetUV(new Vector2(x, y * l)); st.SetUV2(new Vector2(Mathf.Lerp(1, fade, y), halt ? 1 : 0)); st.AddVertex(at); }
        }
    }
}

/// <summary>The end of the game on the map of the galaxy.</summary>
public partial class GalaxyStage
{
    private MeshInstance3D? _tethers; private int _tethered; private readonly Dictionary<int, MeshInstance3D> _open = []; private readonly Dictionary<int, Craft> _crowns = []; private readonly Dictionary<int, Craft> _spindles = [];
    public int Crowns => _crowns.Count;
    public int Anchors => _spindles.Count;
    public int WaysOpen => _open.Count;

    private void Finish(Snapshot v, float delta)
    {
        var h = new HashCode(); h.Add(v.Game); foreach (var e in v.Empires) { h.Add(e.Work.At); h.Add(e.Work.Halt); foreach (int s in e.Work.Anchors) h.Add(s); } int key = h.ToHashCode();
        if (key != _tethered || _tethers is null)
        {
            _tethered = key; _tethers ??= this.Put(new ArrayMesh(), Art.Shade("tether")); var mesh = new ArrayMesh(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool any = false;
            foreach (var e in v.Empires) if (e.Work.At >= 0) foreach (int s in e.Work.Anchors) { any = true; Vector3 a = _at[s] + Vector3.Up * Unit * .26f, b = _at[e.Work.At]; var way = (b - a).Normalized() * Unit; Ends.Tether(st, a + way * .17f, b - way * .33f, Unit * .055f, Looks.Of(e.Id), e.Work.Halt != Halt.None, a.DistanceTo(b) * .10f); }
            if (any) st.Commit(mesh); _tethers.Mesh = mesh;
        }

        var stand = v.Empires.Where(e => e.Work.At >= 0).SelectMany(e => e.Work.Anchors.Select(s => (System: s, e.Id, Ring: e.Work.At))).ToArray(); foreach (int s in _spindles.Keys.ToArray()) if (!stand.Any(x => x.System == s && x.Id == (int)_spindles[s].GetMeta("owner"))) { _spindles[s].QueueFree(); _spindles.Remove(s); }
        foreach (var (s, id, ring) in stand)
        {
            if (!_spindles.TryGetValue(s, out var spindle)) { AddChild(_spindles[s] = spindle = Art.Model("anchor", id)); spindle.SetMeta("owner", id); }
            var to = (_at[ring] - _at[s]).Normalized(); spindle.Position = _at[s] + Vector3.Up * Unit * .26f; spindle.Basis = new Basis(new Quaternion(Vector3.Up, (to + Vector3.Up * .35f).Normalized())).Scaled(Vector3.One * Unit * .085f);
        }

        foreach (int id in _open.Keys.ToArray()) if (!v.Empires[id].Work.Open) { _open[id].QueueFree(); _open.Remove(id); }
        foreach (var e in v.Empires) if (e.Work.Open)
        {
            if (!_open.TryGetValue(e.Id, out var light)) _open[e.Id] = light = this.Put(Ends.Pillar(.16f, .62f, 2.6f), Art.Shade("way", ("tint", Looks.Of(e.Id))));
            light.Scale = Vector3.One * Unit; light.Position = _at[e.Work.At] + Vector3.Up * Unit * 1.3f; var paint = (ShaderMaterial)light.MaterialOverride; paint.SetShaderParameter("open", .35f + .65f * e.Work.Percent / 100f); paint.SetShaderParameter("power", e.Work.Halt == Halt.None ? 1.2f : .35f + .3f * GD.Randf());
        }

        foreach (int id in _crowns.Keys.ToArray()) if (v.Empires[id].Reign <= 0 || v.Winner >= 0 && v.Winner != id) { _crowns[id].QueueFree(); _crowns.Remove(id); }
        foreach (var e in v.Empires) if (e.Reign > 0 && (v.Winner < 0 || v.Winner == e.Id))
        {
            if (!_crowns.TryGetValue(e.Id, out var crown)) { AddChild(_crowns[e.Id] = crown = Art.Model("crown", e.Id)); crown.Thrust = 0; }
            crown.Scale = Vector3.One * Unit * (.16f + .06f * Mathf.Min(1, e.Reign / (float)_content.Rules.HoldDays)); crown.Position = _at[e.Capital] + Vector3.Up * Unit * (.44f + .02f * Mathf.Sin((float)_time * .8f)); crown.Rotation = new Vector3(.06f * Mathf.Sin((float)_time * .5f), 0, .05f * Mathf.Cos((float)_time * .4f));
        }
    }
}

/// <summary>The end of the game from close by.</summary>
public partial class SystemStage
{
    private Craft? _anchor, _crown; private MeshInstance3D? _ties; private int _tied; private Vector3 _pull;
    public Vector3? AnchorAt => _anchor?.Position;
    public bool HasCrown => _crown is not null;
    private void Unmoor() { _anchor = _crown = null; _ties = null; _tied = 0; }
    private static Vector3 Toward(Snapshot v, int from, int to) => new Vector3(v.Systems[to].X - v.Systems[from].X, 0, v.Systems[to].Y - v.Systems[from].Y).Normalized();

    private void Moor(Snapshot v, SystemView s)
    {
        var holds = v.Empires.FirstOrDefault(e => e.Work.At >= 0 && e.Work.Anchors.Contains(_system)); var here = v.Empires.FirstOrDefault(e => e.Work.At == _system);
        Keep(ref _anchor, holds is not null, "anchor", holds?.Id ?? -1, 1.35f, _all); if (holds is not null && _anchor is not null) { _pull = (Toward(v, _system, holds.Work.At) + Vector3.Up * .16f).Normalized(); _anchor.Position = Berth(); _anchor.Basis = new Basis(new Quaternion(Vector3.Up, _pull)).Scaled(Vector3.One * 1.35f); _anchor.Work = holds.Work.Halt == Halt.None ? 1 : .15f; }
        var ruler = s.Owner >= 0 && v.Empires[s.Owner] is { Reign: > 0 } r && r.Capital == _system ? r : null; Keep(ref _crown, ruler is not null, "crown", ruler?.Id ?? -1, _sunSize * .42f, _all);
        var h = new HashCode(); h.Add(holds?.Id); h.Add(holds?.Work.Halt); h.Add(here?.Id); h.Add(here?.Work.Halt); foreach (int a in here?.Work.Anchors ?? []) h.Add(a); int key = h.ToHashCode(); if (_ties is not null && key == _tied) return;
        _tied = key; _ties ??= _all.Put(new ArrayMesh(), Art.Shade("tether")); var mesh = new ArrayMesh(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool any = false;
        if (holds is not null) { any = true; Ends.Tether(st, Berth() + _pull * 2.9f, Berth() + _pull * (Edge * 1.8f), .5f, Looks.Of(holds.Id), holds.Work.Halt != Halt.None, fade: 0, steps: 24); }
        if (here is not null) foreach (int a in here.Work.Anchors) { any = true; var way = (Toward(v, _system, a) + Vector3.Up * .10f).Normalized(); Ends.Tether(st, way * Edge * 2, way * 11.7f, .42f, Looks.Of(here.Id), here.Work.Halt != Halt.None, steps: 24); }
        if (any) st.Commit(mesh); _ties.Mesh = mesh;
    }

    private Vector3 Berth() => new Vector3(_pull.X, 0, _pull.Z).Normalized() * Mathf.Min(24, Edge * .5f) + Vector3.Up * 6.5f;
    private void Sway() { if (_crown is not null) { _crown.Position = Vector3.Up * _sunSize * (1.72f + .03f * Mathf.Sin((float)_time * .7f)); _crown.Rotation = new Vector3(.05f * Mathf.Sin((float)_time * .4f), 0, .04f * Mathf.Cos((float)_time * .33f)); } if (_anchor is not null) _anchor.Position = Berth() + Vector3.Up * .12f * Mathf.Sin((float)_time * .5f); }
}

public partial class SpaceView
{
    private bool _moor; private const int Moored = -7;
    /// <summary>The camera goes to an anchor of a Threshold.</summary>
    public void VisitAnchor(int system) { if (Inside == system) FollowAnchor(); else { _moor = true; Enter(system); } }
    private void FollowAnchor() { if (_near.AnchorAt is not { } at) return; _follow = Moored; _escort = -1; _want.Distance = 17; _want.Pitch = .16f; Sunny(at); _want.Yaw += .75f; }
}
