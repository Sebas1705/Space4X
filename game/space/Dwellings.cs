using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The inhabitants on the map of the galaxy: their homes beside their stars, and raiders on their way.</summary>
public partial class GalaxyStage
{
    private readonly Dictionary<int, Craft> _homes = []; private readonly Dictionary<int, Cloud> _bands = []; private MultiMeshInstance3D _raiders = null!; private int _homesOf = -1;
    /// <summary>One point for every raid on its way.</summary>
    public IEnumerable<(int Id, Vector3 At)> Raids => _bands.Select(b => (b.Key, b.Value.At));
    public IEnumerable<int> Homes => _homes.Keys;
    public Vector3 HomeAt(int which) => _homes[which].Position;

    /// <summary>Whether there is still something to see where they live.</summary>
    public static bool Stands(DwellerView d) => d.Known && (d.Stage == Dwelling.Free || DwellerTexts.Kind(d) == DwellerKind.Folk || d.Stage == Dwelling.Broken && DwellerTexts.Kind(d) == DwellerKind.Raiders);
    public static string LookOf(DwellerView d, Content c) => DwellerTexts.Kind(d) == DwellerKind.Raiders ? "lair" : c.Dwellers[d.Def].Id;

    private void Dwell(Snapshot v, Content c, float delta, bool snap)
    {
        if (_homesOf != v.Game) { foreach (var h in _homes.Values) h.QueueFree(); _homes.Clear(); _bands.Clear(); _homesOf = v.Game; } _raiders ??= this.Many(Art.Herd("raider_far"), new StandardMaterial3D { AlbedoColor = Game.Main.Ink(DwellerKind.Raiders), Metallic = .2f, Roughness = .5f, EmissionEnabled = true, Emission = Game.Main.Ink(DwellerKind.Raiders), EmissionEnergyMultiplier = .55f }, 60); var m = _raiders.Multimesh; int n = 0;
        for (int i = 0; i < v.Dwellers.Length; i++)
        {
            var d = v.Dwellers[i]; bool here = Stands(d); if (!here && _homes.Remove(i, out var gone)) gone.QueueFree();
            if (here)
            {
                if (!_homes.TryGetValue(i, out var home)) { AddChild(_homes[i] = home = Art.Model(LookOf(d, c), -1)); home.Thrust = 0; }
                home.Position = _at[d.System] + new Vector3(.27f, .16f, .14f) * Unit; home.Scale = Vector3.One * Unit * (d.Stage == Dwelling.Broken ? .050f : .092f); home.Rotation = new Vector3(.12f, (float)_time * .14f + i, 0);
            }
            if (d.Raid is not { } r) { if (_bands.Remove(i, out var lost) && d.Stage == Dwelling.Free) for (int k = 0; k < 5; k++) _sparks.Add((lost.At + new Vector3(GD.Randf() - .5f, GD.Randf() * .3f, GD.Randf() - .5f) * Unit * .3f, (float)_time, Unit * .10f * GD.Randf(), GD.Randf())); continue; }
            bool flying = r.At != r.To && r.Days > 0; Vector3 a = _at[r.At], b = _at[r.To]; if (!_bands.TryGetValue(i, out var band)) _bands[i] = band = new Cloud(); float turn = (float)_time * .7f + i; var out_ = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); var goal = flying ? a.Lerp(b, 1 - (float)r.DaysLeft / r.Days) + Vector3.Up * Unit * .10f : a + out_ * Unit * .26f + Vector3.Up * Unit * .08f;
            var way = flying ? (b - a).Normalized() : new Vector3(-out_.Z, 0, out_.X); band.Way = band.Fresh || snap ? way : band.Way.Slerp(way, 1 - Mathf.Exp(-4 * delta)).Normalized(); band.At = band.Fresh || snap ? goal : band.At.Lerp(goal, 1 - Mathf.Exp(-6 * delta)); band.Fresh = false; var side = band.Way.Cross(Vector3.Up).Normalized();
            for (int k = 0; k < 5 && n < m.InstanceCount; k++) { int row = (k + 1) / 2; var at = band.At + (side * (k % 2 == 0 ? 1 : -1) * row * .115f - band.Way * row * .13f + Vector3.Up * .02f * Mathf.Sin((float)_time * 1.7f + k * 2)) * Unit; m.SetInstanceTransform(n, new Transform3D(Basis.LookingAt(band.Way + side * .1f * Mathf.Sin((float)_time + k), Vector3.Up).Scaled(Vector3.One * Unit * .075f), at)); m.SetInstanceColor(n, Colors.White); m.SetInstanceCustomData(n++, new Color(k * .2f, 0, 0, 0)); }
        }
        m.VisibleInstanceCount = n;
    }

    /// <summary>Where fleets fight with somebody who has no empire.</summary>
    private static IEnumerable<int> Scuffles(Snapshot v) => v.Dwellers.SelectMany(d => new[] { d.Stage == Dwelling.Free && (d.Foe && v.Fleets.Any(f => f.Owner == v.Human && f.From == d.System && f.To == d.System) || DwellerTexts.Kind(d) == DwellerKind.Raiders && d.Safe == 0 && v.Fleets.Any(f => f.From == d.System && f.To == d.System)) ? d.System : -1, d.Raid is { Robbing: true } r && v.Fleets.Any(f => f.From == r.At && f.To == r.At) ? r.At : -1 }).Where(s => s >= 0);
}

/// <summary>The inhabitants from close by: a town over its world, a lair among rocks, a guardian and its light, and raiders over a colony.</summary>
public partial class SystemStage
{
    private sealed class Rogue { public Craft Craft = null!; public int Number; }
    private Craft? _dwelling; private OmniLight3D? _hearth; private int _whose = -1; private bool _ruined; private readonly List<Rogue> _rogues = []; private Globe? _town;
    public Vector3? DwellerAt => _dwelling is null ? null : Residence();
    public int DwellerHere => _dwelling is null ? -1 : _whose;
    public bool Ruined => _ruined;
    public int Rogues => _rogues.Count;
    public Vector3? RogueMiddle => _rogues.Count == 0 ? null : _rogues.Aggregate(Vector3.Zero, (a, r) => a + r.Craft.Position) / _rogues.Count;

    private void Vacate() { _dwelling = null; _hearth = null; _town = null; _whose = -1; _ruined = false; _rogues.Clear(); }

    private Vector3 Residence()
    {
        if (_town is { } g) { float q = (float)_clock * .045f + .6f; return g.Root.Position + new Vector3(Mathf.Cos(q), .42f, Mathf.Sin(q)) * (g.Radius + 2.7f); }
        float a = Looks.Roll(_view!.Seed, _system, 67) * Mathf.Tau + .9f; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Edge * .56f + Vector3.Up * 2.6f;
    }

    private void House(Snapshot v)
    {
        int who = Array.FindIndex(v.Dwellers, d => d.System == _system && GalaxyStage.Stands(d)); if (who != _whose || _dwelling is null != who < 0)
        {
            if (_dwelling is not null) { for (int i = 0; i < 18; i++) Burst(Residence() + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * 3, 1 + 2 * GD.Randf(), 1 + GD.Randf(), 0, Colors.White); _dwelling.QueueFree(); } _dwelling = null; _whose = who; _ruined = false;
            if (who >= 0) { var d = v.Dwellers[who]; _town = DwellerTexts.Kind(d) == DwellerKind.Folk ? _globes.FirstOrDefault() : null; _all.AddChild(_dwelling = Art.Model(GalaxyStage.LookOf(d, _content), -1)); _dwelling.Thrust = 0; _dwelling.AddChild(_hearth = new OmniLight3D { LightColor = Game.Main.Ink(DwellerTexts.Kind(d)), OmniRange = 9, OmniAttenuation = 1.2f, LightEnergy = .8f, Position = new Vector3(0, 1.6f, 2.2f) }); }
        }
        if (who >= 0) { bool ruin = v.Dwellers[who] is { Stage: Dwelling.Broken } x && DwellerTexts.Kind(x) == DwellerKind.Raiders; if (ruin && !_ruined) foreach (var m in Art.Find<MeshInstance3D>(_dwelling!)) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) if (m.Mesh.SurfaceGetMaterial(i).ResourceName.Split('.')[0] is "glow" or "lamp" or "ember") m.SetSurfaceOverrideMaterial(i, new StandardMaterial3D { AlbedoColor = new Color(.03f, .03f, .035f), Roughness = .95f }); _ruined = ruin; if (_hearth is not null) _hearth.Visible = !ruin; }
        bool raid = v.Dwellers.Any(d => d.Raid is { } r && (r.At == _system && (r.To == _system || r.DaysLeft * 2 > r.Days) || r.To == _system && r.DaysLeft * 2 <= r.Days)); int want = raid ? 7 : who >= 0 && _known && v.Dwellers[who] is { Stage: Dwelling.Free } h && DwellerTexts.Kind(h) == DwellerKind.Raiders ? 1 + h.Life / 25 : 0; bool fight = v.Fleets.Any(f => f.From == _system && f.To == _system);
        while (_rogues.Count > want) { var r = _rogues[^1]; if (fight) { Burst(r.Craft.Position, 1.5f, 1, 0, Colors.White); Sounded?.Invoke("space.blast", r.Craft.Position); } r.Craft.QueueFree(); _rogues.RemoveAt(_rogues.Count - 1); }
        while (_rogues.Count < want) { var c = Art.Model("raider", -1); c.Scale = Vector3.One * .42f; _all.AddChild(c); _rogues.Add(new Rogue { Craft = c, Number = _rogues.Count }); c.Position = Vector3.Up * 900; }
    }

    private void Prowl(Snapshot v, Boat[] boats, float delta, bool snap)
    {
        float t = (float)_time; if (_dwelling is not null)
        {
            var kind = _whose < v.Dwellers.Length ? DwellerTexts.Kind(v.Dwellers[_whose]) : DwellerKind.Folk; _dwelling.Position = Residence(); _dwelling.Scale = Vector3.One * (kind switch { DwellerKind.Folk => .62f, DwellerKind.Raiders => 1.05f, _ => 1.25f }); _dwelling.Rotation = new Vector3(.05f * Mathf.Sin(t * .23f), t * (_ruined ? .015f : .05f), _ruined ? .5f : .05f * Mathf.Sin(t * .19f)); if (_hearth is not null) _hearth.LightEnergy = .8f + .25f * Mathf.Sin(t * 1.3f);
        }
        if (_rogues.Count == 0 && (_dwelling is null || _whose < 0)) return; var band = v.Dwellers.FirstOrDefault(d => d.Raid is { } r && (r.At == _system || r.To == _system)); var main = Main(v); var raid = band?.Raid; bool robs = raid is { Robbing: true } && raid.At == _system; var foes = boats;
        foreach (var r in _rogues)
        {
            float s = r.Number * 2.399f; Vector3 goal, look = Vector3.Zero;
            if (raid is not null && raid.At != raid.To)
            { // through a gate, in a ragged line
                bool leaving = raid.At == _system; float part = 1 - (float)raid.DaysLeft / Math.Max(1, raid.Days); var way = _gates.FirstOrDefault(g => g.System == (leaving ? raid.To : raid.At)).Way; if (way == Vector3.Zero) way = Vector3.Forward; float far = leaving ? Mathf.Lerp(16, Edge, part * 2) : Mathf.Lerp(Edge, 16, part * 2 - 1); look = leaving ? way : -way; goal = way * far + way.Cross(Vector3.Up) * 1.5f * Mathf.Sin(s * 2) - look * r.Number * 1.1f + Vector3.Up * (1.2f + .7f * Mathf.Sin(s + t * .6f));
            }
            else
            {
                Vector3 mid = robs && main is not null ? main.Root.Position : _dwelling is not null ? Residence() : Vector3.Zero; float wide = robs && main is not null ? main.Radius + 1.4f : _dwelling is not null ? 3.4f : 14, q = t * (.28f + .05f * (r.Number % 3)) + s; goal = mid + new Vector3(Mathf.Cos(q), .35f * Mathf.Sin(q * 1.4f + s), Mathf.Sin(q)) * (wide + .5f * Mathf.Sin(s * 3 + t * .4f));
                if (robs && foes.Length > 0) { var prey = foes[r.Number % foes.Length].Craft.Position; goal = goal.Lerp(prey + new Vector3(Mathf.Sin(q * 2), .6f, Mathf.Cos(q * 1.7f)) * 1.8f, .6f); }
            }
            var before = r.Craft.Position; bool fresh = before.Y > 500; r.Craft.Position = fresh || snap ? goal : before.Lerp(goal, 1 - Mathf.Exp(-1.8f * delta)); var moved = look != Vector3.Zero ? look : r.Craft.Position - before; if (moved.LengthSquared() > 1e-7f && !fresh) Face(r.Craft, moved, delta * 3); r.Craft.Thrust = .7f;
        }
        bool fight = foes.Length > 0 && (robs || _whose >= 0 && _whose < v.Dwellers.Length && v.Dwellers[_whose] is { Stage: Dwelling.Free } d && (d.Foe && foes.Any(b => b.Owner == v.Human) || DwellerTexts.Kind(d) == DwellerKind.Raiders && d.Safe == 0)); if (!fight || GD.Randf() > delta * Mathf.Min(16, 5 + foes.Length) * Mathf.Min(1, _rate)) return;
        var ship = foes[GD.Randi() % foes.Length]; var rogue = _rogues.Count == 0 ? null : _rogues[(int)(GD.Randi() % (uint)_rogues.Count)]; bool home = !robs && _dwelling is not null && (rogue is null || GD.Randf() < .6f); var mark = (home ? Residence() : rogue!.Craft.Position) + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * (home ? 2 : .4f); ship.Craft.Aim = mark;
        if (GD.Randf() < .6f) { Sounded?.Invoke(Gun(ship), ship.Craft.Position); _shots.Add((ship.Craft.Position, mark, t, Looks.Of(ship.Owner))); Burst(mark, .5f + .5f * GD.Randf(), .6f, GD.Randf() < .5f ? 0 : 1, Looks.Of(ship.Owner).Lightened(.3f)); }
        else { var hit = ship.Craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() - .3f, GD.Randf() - .5f) * .5f; Sounded?.Invoke("space.needle", mark); _shots.Add((mark, hit, t, new Color("ff6a3c"))); Burst(hit, .4f + .4f * GD.Randf(), .6f, 0, Colors.White); }
    }
}
