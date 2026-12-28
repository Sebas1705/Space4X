using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The galaxy in 3D: burning stars, lanes with traffic, the space of each empire and fleets under way.</summary>
public partial class GalaxyStage : Node3D
{
    public const float Radius = 100;
    private const int MapSize = 384; private const float Half = 125;

    private sealed class Mark { public Vector3 At, Way = Vector3.Forward; public int Type, Owner, Count, Size; public bool Seen, Fresh = true; public int[] Fleets = []; public int Banner; public bool War; public Vector3 Goal, GoalWay; }

    private readonly Content _content; private Vector3[] _at = []; private int _game = -1, _owners; private Snapshot? _view; private double _time;
    private MultiMeshInstance3D _stars = null!, _marks = null!, _flashes = null!; private MeshInstance3D _routes = null!, _lanes = null!, _bonds = null!, _haze = null!, _area = null!;
    private readonly Dictionary<(int Type, int Owner), MultiMeshInstance3D> _ships = []; private readonly Dictionary<int, Mark> _fleets = [];
    private readonly List<(int System, int A, int B)> _battles = []; private readonly List<(Vector3 At, float Born, float Size, float Seed)> _sparks = [];
    private Task<byte[]>? _painting; private ShaderMaterial _areaPaint = null!; private Texture2D? _areaNow; private float _change = 1; private bool _again;

    /// <summary>Mean distance between stars: everything on the map is sized by it.</summary>
    public float Unit { get; private set; } = 17;
    public Vector3 At(int system) => _at[system];

    public override void _Ready()
    {
        _haze = this.Put(new PlaneMesh { Size = Vector2.One * 420, SubdivideWidth = 1 }, Art.Shade("haze"), new Vector3(0, -9, 0));
        _areaPaint = Art.Shade("territory"); _area = this.Put(new PlaneMesh { Size = Vector2.One * Half * 2 }, _areaPaint, new Vector3(0, -2.2f, 0));
        _lanes = this.Put(new ArrayMesh(), Art.Shade("lane"));
        _routes = this.Put(new ArrayMesh(), Art.Shade("route"));
        _bonds = this.Put(new ArrayMesh(), Art.Shade("bond")); _trails = this.Put(new ArrayMesh(), Art.Shade("trail")); _spokes = this.Put(new ArrayMesh(), Art.Shade("bond"));
        _stars = this.Many(new QuadMesh { Size = Vector2.One * 2 }, Art.Shade("sun_sprite"), 0);
        _marks = this.Many(new PlaneMesh { Size = Vector2.One * 2 }, Art.Shade("mark"), 160);
        _flashes = this.Many(new QuadMesh { Size = Vector2.One * 2 }, Art.Shade("flash"), 64);
        AddChild(new DirectionalLight3D { LightEnergy = 1.0f, LightColor = new Color(1, .95f, .88f), RotationDegrees = new Vector3(-48, 35, 0) });
        AddChild(new DirectionalLight3D { LightEnergy = .3f, LightColor = new Color(.5f, .65f, 1), RotationDegrees = new Vector3(20, 200, 0) });
    }

    private void Build(Snapshot v)
    {
        _game = v.Game; foreach (var m in _ships.Values) m.QueueFree(); _ships.Clear(); int n = v.Systems.Length; // other peoples fly other ships
        float far = v.Systems.Max(s => Mathf.Sqrt((float)s.X * s.X + (float)s.Y * s.Y)); Unit = 177 / Mathf.Sqrt(n);
        _at = [.. v.Systems.Select((s, i) => new Vector3(s.X * Radius / far, (Looks.Roll(v.Seed, i, 9) - .5f) * Unit * .35f, s.Y * Radius / far))];
        _stars.Multimesh.InstanceCount = n; _stars.Multimesh.VisibleInstanceCount = n; _fleets.Clear(); _sparks.Clear(); _owners = 0; _change = 1; _areaNow = null; _painting = null;
        _painter.Paint(Art.Shade("haze_bake", ("seed", Looks.Roll(v.Seed, 1) * 20)), new Vector2I(1024, 1024), t => ((ShaderMaterial)_haze.MaterialOverride).SetShaderParameter("mist", t), keep: true);
    }

    public void Show(Snapshot v)
    {
        if (ReferenceEquals(v, _view)) return; bool other = v.Game != _game; if (other) Build(v); _view = v;
        var m = _stars.Multimesh; var me = v.Me;
        for (int i = 0; i < _at.Length; i++)
        {
            var s = v.Systems[i]; bool known = me is not { Alive: true } || me.Surveyed[i] || s.Owner >= 0; float size = Unit * (.62f + .16f * Looks.StarSize(v.Seed, i) + Mathf.Min(.16f, s.Population / 260_000f)) * (known ? 1 : .72f);
            m.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * size), _at[i])); m.SetInstanceColor(i, Looks.StarTint(v.Seed, i)); m.SetInstanceCustomData(i, new Color(Looks.Roll(v.Seed, i, 3), known ? 1 : 0, s.Dim / 100f, 0));
        }
        var h = new HashCode(); h.Add(v.Game); foreach (var s in v.Systems) h.Add(s.Owner); int key = h.ToHashCode(); if (key != _owners) { _owners = key; Lanes(v); _again = true; }

        var r = new HashCode(); r.Add(v.Game); foreach (var x in v.Routes) { r.Add(x.A); r.Add(x.B); foreach (int s in x.Way) r.Add(s); } int ways = r.ToHashCode(); if (ways != _ways) { _ways = ways; Routes(v); }

        var ties = new HashCode(); ties.Add(v.Game); foreach (var (e, x) in Voices(v)) { ties.Add(e.Id); ties.Add(x.Seat); ties.Add(x.Tension / 4); ties.Add(e.Precedent / 40); foreach (int s in x.Systems) ties.Add(s); } foreach (var (e, a, b, grief) in Minds(v)) { ties.Add(e); ties.Add(a); ties.Add(b); ties.Add(grief); } int bonds = ties.ToHashCode(); if (bonds != _tied) { _tied = bonds; Bonds(v); }

        var m0 = v.Moot; var talk = new HashCode(); talk.Add(v.Game); talk.Add(m0.Stage); talk.Add(m0.Seat); foreach (var e in v.Empires) { talk.Add(e.Alive); talk.Add(e.Capital); talk.Add(m0.Votes[e.Id]); } int said = talk.ToHashCode(); if (said != _said) { _said = said; Spokes(v); }

        var going = new HashCode(); going.Add(v.Game); foreach (var f in v.Fleets) if (f.Owner == v.Human && f.Path.Length > 0) { going.Add(f.From); foreach (int s in f.Path) { going.Add(s); going.Add(v.Me!.Enemies.Contains(v.Systems[s].Owner)); } } int gone = going.ToHashCode(); if (gone != _gone) { _gone = gone; Trails(v); }

        foreach (var f in _fleets.Values) f.Seen = false;
        foreach (var g in v.Fleets.GroupBy(f => (f.Owner, f.From, f.To, f.DaysLeft)))
        {
            var first = g.First(); if (!_fleets.TryGetValue(first.Id, out var k)) _fleets[first.Id] = k = new Mark();
            k.Seen = true; k.Owner = first.Owner; k.Size = g.Sum(f => f.Size); k.Fleets = [.. g.Select(f => f.Id)]; k.Banner = v.Empires[k.Owner].Banners.FirstOrDefault(b => k.Fleets.Contains(b.Fleet))?.Id ?? 0; k.War = v.Empires[k.Owner].Enemies.Length > 0 || v.Empires[k.Owner].Light.Hunted; k.Count = Mathf.Clamp(1 + k.Size / 30, 1, 5); int best = 0; for (int t = 1; t < 3; t++) if (g.Sum(f => f.Ships[t] * (t + 1)) > g.Sum(f => f.Ships[best] * (best + 1))) best = t; k.Type = best;
        }
        foreach (int id in _fleets.Where(x => !x.Value.Seen).Select(x => x.Key).ToArray()) _fleets.Remove(id);

        _battles.Clear(); foreach (var g in v.Fleets.Where(f => f.From == f.To).GroupBy(f => f.From)) { var who = g.Select(f => f.Owner).Distinct().ToArray(); if (who.Length > 1 && who.Any(a => v.Empires[a].Enemies.Intersect(who).Any())) _battles.Add((g.Key, who[0], who[1])); } foreach (int s in Hunts(v).Concat(Scuffles(v))) _battles.Add((s, -1, -1));
    }

    private void Lanes(Snapshot v)
    {
        var mesh = new ArrayMesh(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (a, b) in v.Lanes)
        {
            Vector3 p = _at[a], q = _at[b], way = (q - p).Normalized(), side = way.Cross(Vector3.Up).Normalized(); p += way * Unit * .11f; q -= way * Unit * .11f; float l = (q - p).Length();
            bool same = v.Systems[a].Owner >= 0 && v.Systems[a].Owner == v.Systems[b].Owner; var c = same ? new Color(Looks.Of(v.Systems[a].Owner), 1) : new Color(.45f, .55f, .8f, 0); side *= Unit * (same ? .035f : .022f);
            foreach (var (at, uv) in new[] { (p - side, new Vector2(0, 0)), (p + side, new Vector2(1, 0)), (q + side, new Vector2(1, l)), (p - side, new Vector2(0, 0)), (q + side, new Vector2(1, l)), (q - side, new Vector2(0, l)) }) { st.SetColor(c); st.SetUV(uv); st.AddVertex(at); }
        }
        st.Commit(mesh); _lanes.Mesh = mesh;
    }

    private int _said; private MeshInstance3D _spokes = null!; private Craft? _assembly;
    /// <summary>The hall of the Moot over its star, and light from every capital to it in the colour of how it votes.</summary>
    private void Spokes(Snapshot v)
    {
        var m = v.Moot; bool open = m.Seat >= 0 && m.Stage != Space4X.Sim.MootStage.Closed; var mesh = new ArrayMesh(); if (!open) { _assembly?.QueueFree(); _assembly = null; _spokes.Mesh = mesh; return; }
        if (_assembly is null) AddChild(_assembly = Art.Model("assembly", -1)); _assembly.Position = _at[m.Seat] + Vector3.Up * Unit * .50f; _assembly.Scale = Vector3.One * Unit * .16f; bool votes = m.Stage == Space4X.Sim.MootStage.Voting; _assembly.Work = votes ? 3 : 1;
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool any = false; const int steps = 18;
        foreach (var e in v.Empires.Where(e => e.Alive && e.Capital != m.Seat))
        {
            any = true; var tint = !votes ? Looks.Of(e.Id).Darkened(.35f) : m.Votes[e.Id] switch { 1 => new Color(.30f, 1, .50f), 2 => new Color(1, .36f, .22f), _ => new Color(.62f, .70f, .95f) }; var c = new Color(tint, votes ? .28f : .05f);
            Vector3 a = _assembly.Position, b = _at[e.Capital] + Vector3.Up * Unit * .05f, side = (b - a).Normalized().Cross(Vector3.Up).Normalized(); float l = a.DistanceTo(b); Vector3 Along(float t) => a.Lerp(b, t) + Vector3.Up * l * .16f * 4 * t * (1 - t);
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps, u = (k + 1) / (float)steps; Vector3 p = Along(t), q = Along(u), w = side * Unit * (votes ? .10f : .045f);
                foreach (var (at, uv) in new[] { (p - w, new Vector2(0, t * l)), (p + w, new Vector2(1, t * l)), (q + w, new Vector2(1, u * l)), (p - w, new Vector2(0, t * l)), (q + w, new Vector2(1, u * l)), (q - w, new Vector2(0, u * l)) }) { st.SetColor(c); st.SetUV(uv); st.AddVertex(at); }
            }
        }
        if (any) st.Commit(mesh); _spokes.Mesh = mesh;
    }
    /// <summary>Whether the hall of the Moot stands on the map.</summary>
    public bool HasAssembly => _assembly is not null;

    private int _tied, _gone; private MeshInstance3D _trails = null!; private readonly Dictionary<int, Standard> _standards = [];
    /// <summary>Where the fleets of the player are going: arrows that run along the lanes, and turn to fire when there is an enemy at the end.</summary>
    private void Trails(Snapshot v)
    {
        var mesh = new ArrayMesh(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool any = false; var foes = v.Me?.Enemies ?? [];
        foreach (var way in v.Fleets.Where(f => f.Owner == v.Human && f.Path.Length > 0).Select(f => (f.From, f.Path)).DistinctBy(x => x.From + ":" + string.Join(",", x.Path)))
        {
            var c = new Color(Looks.Of(v.Human), foes.Contains(v.Systems[way.Path[^1]].Owner) ? 1 : 0); int from = way.From; float run = 0;
            foreach (int to in way.Path)
            {
                any = true; Vector3 a = _at[from] + Vector3.Up * Unit * .03f, b = _at[to] + Vector3.Up * Unit * .03f, side = (b - a).Normalized().Cross(Vector3.Up).Normalized() * Unit * .075f; float l = a.DistanceTo(b) / Unit * 2;
                foreach (var (at, uv) in new[] { (a - side, new Vector2(0, run)), (a + side, new Vector2(1, run)), (b + side, new Vector2(1, run + l)), (a - side, new Vector2(0, run)), (b + side, new Vector2(1, run + l)), (b - side, new Vector2(0, run + l)) }) { st.SetColor(c); st.SetUV(uv); st.AddVertex(at); }
                run += l; from = to;
            }
        }
        if (any) st.Commit(mesh); _trails.Mesh = mesh;
    }

    /// <summary>A banner of light over each fleet that carries one.</summary>
    private void Fly(Snapshot v)
    {
        foreach (int id in _standards.Keys.Where(id => !_fleets.Any(f => f.Key == id && f.Value.Banner > 0)).ToArray()) { _standards[id].QueueFree(); _standards.Remove(id); }
        foreach (var (id, k) in _fleets)
        {
            if (k.Banner == 0) continue; if (_standards.TryGetValue(id, out var s) && s.Number != k.Banner) { s.QueueFree(); _standards.Remove(id); s = null; }
            if (s is null) AddChild(_standards[id] = s = new Standard(k.Banner, k.Owner, Unit * .30f)); s.Position = k.At + Vector3.Up * Unit * .10f; s.War = k.War;
        }
    }

    /// <summary>The regions that the player hears of: all of the own ones, and those of others once they are restless.</summary>
    private static IEnumerable<(EmpireView Empire, RegionView Region)> Voices(Snapshot v) => v.Empires.Where(e => e.Alive).SelectMany(e => e.Regions.Where(r => r.Systems.Length > 1 && (v.Human < 0 || e.Id == v.Human || r.Tension >= 40)).Select(r => (e, r)));

    /// <summary>One mind: every colony is tied to the nearest one that is closer to the capital. When a system is lost, all the threads hurt.</summary>
    private IEnumerable<(int Empire, int From, int To, bool Grief)> Minds(Snapshot v)
    {
        foreach (var e in v.Empires)
        {
            if (!e.Alive || (v.Human >= 0 && e.Id != v.Human) || _content.Species[e.Species] is not { Trait: Trait.OneMind } kin) continue;
            var home = _at[e.Capital]; bool grief = e.Boons.Any(b => b.Effect == Effect.Stability && b.Percent == -kin.Amount && b.DaysLeft > 0); var all = Enumerable.Range(0, v.Systems.Length).Where(s => v.Systems[s].Owner == e.Id && v.Systems[s].Colonies > 0).OrderBy(s => _at[s].DistanceSquaredTo(home)).ToArray();
            for (int i = 1; i < all.Length; i++) yield return (e.Id, all.Take(i).MinBy(o => _at[o].DistanceSquaredTo(_at[all[i]])), all[i], grief);
        }
    }

    /// <summary>What the regions of the player tell each other: golden threads between their seats, broader the more they have seen that asking works.</summary>
    private static IEnumerable<(int From, int To, Color Tint, float Wide)> Whispers(Snapshot v)
    {
        if (v.Me is not { Alive: true, Precedent: >= 40 } me) yield break; var seats = me.Regions.Where(r => r.Systems.Length > 1).Select(r => r.Seat).Take(6).ToArray();
        for (int i = 0; i < seats.Length; i++) for (int j = i + 1; j < seats.Length; j++) yield return (seats[i], seats[j], new Color(1, .78f, .30f, .28f), .05f + .16f * me.Precedent / 1000f);
    }

    /// <summary>A thread from the seat of each region to everything it speaks for, and those of one mind.</summary>
    private void Bonds(Snapshot v)
    {
        var mesh = new ArrayMesh(); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool any = false;
        var ties = Voices(v).SelectMany(x => x.Region.Systems.Where(s => s != x.Region.Seat).Select(s => (From: x.Region.Seat, To: s, Tint: new Color(Looks.Of(x.Empire.Id), x.Region.Tension / 100f), Wide: .06f))).Concat(Minds(v).Select(x => (x.From, x.To, Tint: new Color(Looks.Of(x.Empire).Lerp(new Color("b9a8ff"), .5f), x.Grief ? .85f : .28f), Wide: .06f))).Concat(Whispers(v));
        foreach (var (seat, s, c, wide) in ties)
        {
            {
                any = true; const int steps = 10; Vector3 a = _at[seat], b = _at[s], side = (b - a).Normalized().Cross(Vector3.Up).Normalized(); float l = a.DistanceTo(b), bend = l * .10f * (s % 2 == 0 ? 1 : -1);
                Vector3 Along(float t) => a.Lerp(b, .06f + .86f * t) + side * bend * 4 * t * (1 - t) + Vector3.Up * Unit * (.02f + .5f * t * (1 - t) * l / Unit * .25f);
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps, u = (k + 1) / (float)steps; Vector3 p = Along(t), q = Along(u), w = side * Unit * wide;
                    foreach (var (at, uv) in new[] { (p - w, new Vector2(0, t * l)), (p + w, new Vector2(1, t * l)), (q + w, new Vector2(1, u * l)), (p - w, new Vector2(0, t * l)), (q + w, new Vector2(1, u * l)), (q - w, new Vector2(0, u * l)) }) { st.SetColor(c); st.SetUV(uv); st.AddVertex(at); }
                }
            }
        }
        if (any) st.Commit(mesh); _bonds.Mesh = mesh;
    }

    private int _ways; private double _sail; private Vector3[][] _tracks = [];
    /// <summary>How fast the game runs: freighters wait while it is paused.</summary>
    public int Speed { get; set; }

    /// <summary>A ribbon over the lanes for every pair of partners that trade.</summary>
    private void Routes(Snapshot v)
    {
        _tracks = [.. v.Routes.Select((r, i) => r.Way.Select(s => _at[s] + Vector3.Up * Unit * (.05f + .02f * (i % 4))).ToArray())];
        var mesh = new ArrayMesh(); if (v.Routes.Length == 0) { _routes.Mesh = mesh; return; }
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < _tracks.Length; i++)
        {
            var way = _tracks[i]; Color a = Looks.Of(v.Routes[i].A), b = Looks.Of(v.Routes[i].B); float run = 0, all = way.Zip(way.Skip(1), (x, y) => x.DistanceTo(y)).Sum();
            for (int k = 0; k + 1 < way.Length; k++)
            {
                Vector3 p = way[k], q = way[k + 1], side = (q - p).Normalized().Cross(Vector3.Up).Normalized() * Unit * .075f; float l = p.DistanceTo(q); Color c = a.Lerp(b, run / all), d = a.Lerp(b, (run + l) / all);
                foreach (var (at, uv, tint) in new[] { (p - side, new Vector2(0, run), c), (p + side, new Vector2(1, run), c), (q + side, new Vector2(1, run + l), d), (p - side, new Vector2(0, run), c), (q + side, new Vector2(1, run + l), d), (q - side, new Vector2(0, run + l), d) }) { st.SetColor(tint); st.SetUV(uv); st.AddVertex(at); }
                run += l;
            }
        }
        st.Commit(mesh); _routes.Mesh = mesh;
    }

    /// <summary>Freighters of both partners sail the whole way. The more they trade, the more there are.</summary>
    private void Convoys(Snapshot v, float delta)
    {
        _sail += delta * (Speed == 0 ? .05f : .35f + .25f * Speed) * Unit;
        for (int i = 0; i < _tracks.Length && i < v.Routes.Length; i++)
        {
            var way = _tracks[i]; float all = way.Zip(way.Skip(1), (x, y) => x.DistanceTo(y)).Sum(); int each = Math.Clamp(1 + (int)(v.Routes[i].Trade / 6000), 1, 5);
            for (int n = 0; n < each * 2; n++)
            {
                bool back = n % 2 == 1; int owner = back ? v.Routes[i].B : v.Routes[i].A; float at = (float)((_sail * (.9 + .1 * (n % 3)) + all * (n / 2 + (back ? .5f : 0)) / each) % all); if (back) at = all - at;
                int k = 0; float left = at; for (; k + 2 < way.Length && left > way[k].DistanceTo(way[k + 1]); k++) left -= way[k].DistanceTo(way[k + 1]);
                Vector3 a = way[k], b = way[k + 1], ahead = (b - a).Normalized() * (back ? -1 : 1), side = ahead.Cross(Vector3.Up).Normalized() * Unit * .05f; if (!_ships.TryGetValue((Freighter, owner), out var m)) _ships[(Freighter, owner)] = m = this.Many(Art.FarMesh("freighter", owner), null, 128, custom: false);
                if (m.Multimesh.VisibleInstanceCount >= 128) continue; m.Multimesh.SetInstanceTransform(m.Multimesh.VisibleInstanceCount++, new Transform3D(Basis.LookingAt(ahead, Vector3.Up).Scaled(Vector3.One * Unit * .045f), a.Lerp(b, Mathf.Clamp(left / a.DistanceTo(b), 0, 1)) + side + Vector3.Up * Unit * .03f));
            }
        }
    }
    private MultiMeshInstance3D[]? _graves; private const int GraveFrom = 5;
    /// <summary>How many fields of wrecks can be seen.</summary>
    public int Graveyards { get; private set; }
    /// <summary>Broken hulls turn slowly under the stars where many ships were lost: the more, the more of them.</summary>
    private void Bones(Snapshot v)
    {
        _graves ??= [.. new[] { "hulk_stern", "hulk_bow" }.Select(x => this.Many(Art.Herd(x), null, 256, custom: false))]; int[] n = [0, 0]; Graveyards = 0;
        for (int i = 0; i < v.Systems.Length; i++)
        {
            int lost = v.Systems[i].Wrecks; if (lost < GraveFrom || v.Me is { } me && !me.Surveyed[i]) continue; Graveyards++; int many = Math.Min(7, 2 + lost / 12);
            for (int k = 0; k < many; k++)
            {
                int type = k % 2; if (n[type] >= 256) continue; float a = 2.4f + (k - many / 2f) * .30f + (float)_time * .012f, r = (.27f + .05f * (Looks.Roll(v.Seed, i, 6000 + k) - .5f)) * Unit, turn = Looks.Roll(v.Seed, i, 6100 + k) * Mathf.Tau;
                _graves[type].Multimesh.SetInstanceTransform(n[type]++, new Transform3D(new Basis(new Vector3(1, turn, .4f).Normalized(), turn * 3 + (float)_time * .16f).Scaled(Vector3.One * Unit * .030f), _at[i] + new Vector3(Mathf.Cos(a) * r, -.03f * Unit, Mathf.Sin(a) * r)));
            }
        }
        for (int k = 0; k < 2; k++) _graves[k].Multimesh.VisibleInstanceCount = n[k];
    }
    private const int Freighter = 9, Ring_ = 10; private double _spin;

    /// <summary>The Thresholds around their stars, as far as they have come.</summary>
    private void Works(Snapshot v, float delta)
    {
        _spin += delta * .12;
        foreach (var e in v.Empires)
        {
            if (e.Work.At < 0) continue; if (!_ships.TryGetValue((Ring_, e.Id), out var m)) _ships[(Ring_, e.Id)] = m = this.Many(Art.FarMesh("threshold", e.Id), null, Halo.Pieces, custom: false);
            int n = Math.Clamp((int)Halo.Built(e.Work, _stages), 1, Halo.Pieces); m.Multimesh.VisibleInstanceCount = n; var tilt = new Basis(Vector3.Right, .5f) * new Basis(Vector3.Up, (float)_spin);
            for (int i = 0; i < n; i++) m.Multimesh.SetInstanceTransform(i, new Transform3D((tilt * new Basis(Vector3.Up, (i + .5f) * Mathf.Tau / Halo.Pieces)).Scaled(Vector3.One * Unit * .030f), _at[e.Work.At]));
        }
    }
    private readonly int _stages;
    private readonly Baker _painter; public GalaxyStage(Content content, Baker painter) { _content = content; _painter = painter; _stages = content.Rules.WorkStages; } // next to the types of warships

    /// <summary>For every point, whose space it is and how far the nearest border is.</summary>
    private static byte[] PaintArea(Vector3[] at, int[] owner, float reach)
    {
        const int n = MapSize; var near = new float[n * n]; var other = new float[n * n]; var who = new int[n * n]; Array.Fill(near, 1e9f); Array.Fill(other, 1e9f); Array.Fill(who, -2); float cell = Half * 2 / n;
        for (int i = 0; i < at.Length; i++)
        {
            int cx = (int)((at[i].X + Half) / cell), cy = (int)((at[i].Z + Half) / cell), r = (int)(reach * 1.6f / cell) + 1;
            for (int y = Math.Max(0, cy - r); y < Math.Min(n, cy + r); y++) for (int x = Math.Max(0, cx - r); x < Math.Min(n, cx + r); x++)
            {
                float px = (x + .5f) * cell - Half, py = (y + .5f) * cell - Half, dx = px + 1.7f * MathF.Sin(py * .19f + px * .05f) + .8f * MathF.Sin(py * .47f) - at[i].X, dy = py + 1.7f * MathF.Sin(px * .21f - py * .04f) + .8f * MathF.Sin(px * .43f) - at[i].Z, d = MathF.Sqrt(dx * dx + dy * dy); int k = y * n + x, o = owner[i];
                if (o == who[k]) near[k] = Math.Min(near[k], d); else if (d < near[k]) { other[k] = near[k]; near[k] = d; who[k] = o; } else other[k] = Math.Min(other[k], d);
            }
        }
        var data = new byte[n * n * 4];
        for (int k = 0; k < n * n; k++)
        {
            if (who[k] < 0) continue; float f = Math.Min(reach - near[k], (other[k] - near[k]) / 2) / reach; if (f <= 0) continue; var c = Looks.Of(who[k]);
            data[k * 4] = (byte)c.R8; data[k * 4 + 1] = (byte)c.G8; data[k * 4 + 2] = (byte)c.B8; data[k * 4 + 3] = (byte)Math.Min(255, f * 255);
        }
        return data;
    }

    private void Area(float delta)
    {
        if (_change < 1) { _change = Mathf.Min(1, _change + delta * 2.5f); _areaPaint.SetShaderParameter("change", _change); }
        if (_painting is { IsCompleted: true } done && _change >= 1)
        {
            var next = ImageTexture.CreateFromImage(Image.CreateFromData(MapSize, MapSize, false, Image.Format.Rgba8, done.Result)); _painting = null;
            _areaPaint.SetShaderParameter("before", _areaNow ?? next); _areaPaint.SetShaderParameter("area", next); _change = _areaNow is null ? 1 : 0; _areaPaint.SetShaderParameter("change", _change); _areaNow = next;
        }
        if (_again && _painting is null) { _again = false; var at = _at; var own = _view!.Systems.Select(s => s.Owner).ToArray(); float reach = Unit * 1.06f; _areaPaint.SetShaderParameter("reach", reach); _painting = Task.Run(() => PaintArea(at, own, reach)); }
    }

    /// <summary>Moves everything that moves. <paramref name="snap"/> puts it in its place at once.</summary>
    public void Animate(float delta, int selected, int hover, IReadOnlySet<int> chosen, bool snap)
    {
        if (_view is not { } v) return; _time += delta; Area(delta);
        foreach (var (id, k) in _fleets)
        {
            var f = v.Fleets.First(x => x.Id == id); Goal(f, k); float s = snap || k.Fresh ? 1 : 1 - Mathf.Exp(-7 * delta); k.Fresh = false;
            k.At = k.At.Lerp(k.Goal, s); k.Way = k.Way.Slerp(k.GoalWay, snap ? 1 : 1 - Mathf.Exp(-5 * delta)).Normalized();
        }
        Fly(v); foreach (var m in _ships.Values) m.Multimesh.VisibleInstanceCount = 0;
        Convoys(v, delta);
        Works(v, delta); Finish(v, delta); Swarm(v, delta, snap); Dwell(v, _content, delta, snap); Bones(v);
        foreach (var k in _fleets.Values)
        {
            if (!_ships.TryGetValue((k.Type, k.Owner), out var m)) _ships[(k.Type, k.Owner)] = m = this.Many(Art.FarMesh(Art.Ships[k.Type], k.Owner), null, 512, custom: false);
            var basis = Basis.LookingAt(k.Way, Vector3.Up).Scaled(Vector3.One * Unit * .062f);
            for (int i = 0; i < k.Count && m.Multimesh.VisibleInstanceCount < 512; i++)
            {
                var wing = new Vector3((i + 1) / 2 * (i % 2 == 0 ? 1 : -1) * 3.4f, (i % 3 - 1) * .4f * Mathf.Sin((float)_time + i), (i + 1) / 2 * 3.2f); int at = m.Multimesh.VisibleInstanceCount++;
                m.Multimesh.SetInstanceTransform(at, new Transform3D(basis, k.At + basis * wing));
            }
        }

        var marks = _marks.Multimesh; int n = 0;
        void Ring(Vector3 at, float size, Color c, int kind, float progress = 0) { if (n >= marks.InstanceCount) return; marks.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * size * Unit), at)); marks.SetInstanceColor(n, c); marks.SetInstanceCustomData(n++, new Color(kind, progress, 0, 0)); }
        foreach (var e in v.Empires) if (e.Alive) Ring(_at[e.Capital], .55f, Looks.Of(e.Id), 0);
        foreach (var e in v.Empires) if (e.Work.At >= 0) Ring(_at[e.Work.At], .80f, Looks.Of(e.Id).Lightened(.2f), 6, Halo.Built(e.Work, _stages) / Halo.Pieces);
        foreach (var (e, x) in Voices(v)) { float t = x.Tension / 100f; Ring(_at[x.Seat], .74f, Looks.Of(e.Id).Lerp(new Color(1, .24f, .10f), Mathf.SmoothStep(.30f, .75f, t)), x.Asks >= 0 && e.Id == v.Human ? 8 : 7, t); }
        if (selected >= 0) Ring(_at[selected], .52f, new Color(.9f, .95f, 1), 1); if (hover >= 0 && hover != selected) Ring(_at[hover], .46f, new Color(.7f, .8f, 1), 2);
        if (v.Me is { Alive: true } me) foreach (var p in me.Projects)
        {
            float all = p.Kind switch { ProjectKind.Survey => 60, ProjectKind.Claim => 150, ProjectKind.Study => 90, _ => 300 }; Ring(_at[p.Kind == ProjectKind.Colonize ? v.Planets[p.Target].System : p.Target], .42f, p.Kind is ProjectKind.Survey or ProjectKind.Study ? new Color(.4f, .95f, 1) : new Color(1, 1, 1), 3, Mathf.Clamp(1 - p.DaysLeft / all, .02f, 1));
        }
        if (v.Me is { Alive: true } owner) foreach (var f in owner.Finds) Ring(_at[f.System], .62f, new Color(1, .80f, .42f), 5, f.Open ? 1 : 0);
        for (int i = 0; i < v.Systems.Length; i++) if (v.Systems[i] is { SiegePercent: > 0, SiegeBy: >= 0 } s) Ring(_at[i], .48f, Looks.Of(s.SiegeBy), 4, Mathf.Min(1, s.SiegePercent / 100f));
        foreach (var k in _fleets.Values) if (k.Fleets.Any(chosen.Contains)) Ring(k.At, .26f, new Color(1, 1, 1), 1);
        if (v.Swarm is { } w) { if (w.Stage != SwarmStage.Over) Ring(_at[w.Nest], .95f, Dusk, 9, 1); foreach (int s in w.Flocks.Where(f => f.Target >= 0).Select(f => f.Target).Distinct()) Ring(_at[s], .70f, new Color(1, .55f, .25f).Lerp(Dusk, .45f), 9, v.Systems[s].Dim / 100f); }
        foreach (var d in v.Dwellers) { if (d is { Known: true, Stage: Dwelling.Free }) Ring(_at[d.System], .58f, Main.Ink(DwellerTexts.Kind(d)).Darkened(.25f), 2); if (d.Raid is { Homeward: false } r) Ring(_at[r.Goal], .66f, Main.Ink(DwellerKind.Raiders), 9, .5f); }
        foreach (var b in _bands.Values) Ring(b.At, .34f, Main.Ink(DwellerKind.Raiders), 1);
        marks.VisibleInstanceCount = n;

        if (_battles.Count > 0 && GD.Randf() < delta * 10) { var b = _battles[(int)(GD.Randi() % (uint)_battles.Count)]; _sparks.Add((_at[b.System] + new Vector3(GD.Randf() - .5f, GD.Randf() * .3f, GD.Randf() - .5f) * Unit * .9f, (float)_time, Unit * (.05f + .12f * GD.Randf()), GD.Randf())); }
        _sparks.RemoveAll(x => _time - x.Born > .8 || x.Born > _time); var fl = _flashes.Multimesh; int c = Math.Min(64, _sparks.Count);
        for (int i = 0; i < c; i++) { var x = _sparks[i]; fl.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * x.Size), x.At)); fl.SetInstanceColor(i, new Color(1, 1, 1)); fl.SetInstanceCustomData(i, new Color((float)(_time - x.Born) / .8f, x.Seed, 0, 0)); }
        fl.VisibleInstanceCount = c;
    }

    private void Goal(FleetView f, Mark k)
    {
        if (f.From != f.To && f.Days > 0)
        {
            Vector3 a = _at[f.From], b = _at[f.To]; k.Goal = a.Lerp(b, 1 - (float)f.DaysLeft / f.Days) + Vector3.Up * Unit * .07f; k.GoalWay = (b - a).Normalized(); return;
        }
        float turn = f.Owner * 2.1f + (float)_time * .12f; var out_ = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); k.Goal = _at[f.From] + out_ * Unit * .33f + Vector3.Up * Unit * .05f; k.GoalWay = new Vector3(-out_.Z, 0, out_.X);
    }

    public Vector3 At(FleetView f) { foreach (var k in _fleets.Values) if (k.Fleets.Contains(f.Id)) return k.At; return _at[f.From]; }
    public IEnumerable<(Vector3 At, int Owner, int Size, int[] Fleets)> Fleets => _fleets.Values.Select(k => (k.At, k.Owner, k.Size, k.Fleets));
}
