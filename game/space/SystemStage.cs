using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>One star system from close by. Everything that moves here shows something that is true in the game: people, trade, work, war.</summary>
public partial class SystemStage : Node3D
{
    public sealed class Globe
    {
        public int Planet; public Node3D Root = null!, Tilt = null!; public MeshInstance3D Ball = null!; public MeshInstance3D? Clouds, Path; public ShaderMaterial Paint = null!; public WorldKind Kind;
        public float Radius, Orbit, Angle, Speed, Spin, People, Fire, Scar, Shown; public Craft? Port, Yard; public Craft? Hull; public ShaderMaterial? Work; public int HullType = -1, HullDays; public Texture2D? Colour; public Vector3[]? Sites;
    }
    private sealed class Boat { public Craft Craft = null!; public Vector3 Goal, Way = Vector3.Forward; public bool Seen, Fresh = true; public int Owner, Type, Fleet; public float Shell, Hit = 1; public Vector3 Side = Vector3.Up; }
    private sealed class Trader { public Craft Craft = null!; public int From, To; public float T, Speed; }

    private const float First = 17, Step = 9.5f; public float Edge { get; private set; } = 60;
    private readonly Content _content; private readonly Baker _baker; private Snapshot? _view; private ulong _seed; private int _system = -1, _game = -1; private bool _known; private double _clock, _time;
    private readonly List<Globe> _globes = []; private readonly Dictionary<(int, int, int), Boat> _boats = []; private readonly List<Trader> _traders = []; private readonly Dictionary<int, Texture2D[]> _painted = []; private readonly List<int> _order = []; private int _opened;
    private readonly List<(int System, Vector3 Way, MeshInstance3D Ring)> _gates = []; private Node3D _all = null!; private Craft? _moot; private OmniLight3D? _torch; private Craft? _call; private float _heat; private bool _asking; private Craft? _scout, _settler, _post; private MeshInstance3D? _beam; private float _rate = 1;
    private Halo? _halo; private int _haloOwner; private Vector3 _front;
    /// <summary>Whether somebody builds a Threshold here.</summary>
    public bool HasRing => _halo is not null;
    private readonly Dictionary<string, (Craft Craft, float Born)> _schools = []; private int _schoolsOf = -1;
    /// <summary>The machines of the schools that stand here, and where.</summary>
    public IEnumerable<(string Id, Vector3 At)> Schools => _schools.Select(x => (x.Key, x.Value.Craft.Position));
    private Craft? _thing; private string? _look; private FindDef? _found; private Globe? _beside; private float _grown;
    /// <summary>Where something waits to be studied or decided, if there is such a thing here.</summary>
    public Vector3? Thing => _thing is null ? null : Place();
    /// <summary>The find, or null while it is only a signal.</summary>
    public string? ThingName => _found?.Id;
    private OmniLight3D _light = null!; private MultiMeshInstance3D _beams = null!, _flashes = null!, _shells = null!; private readonly List<(Boat From, Vector3 Start, Vector3 Off, float Born)> _bolts = []; private readonly List<(Vector3 A, Vector3 B, float Born, Color C)> _shots = []; private readonly List<(Vector3 At, float Born, float Size, float Life, float Kind, Color C)> _bursts = [];
    private static ArrayMesh? _rock; private static readonly SphereMesh Unit = Art.Ball(1, 128), Small = Art.Ball(1, 32);

    public SystemStage(Content content, Baker baker) { _content = content; _baker = baker; }
    public IReadOnlyList<Globe> Globes => _globes;
    public IEnumerable<(int System, Vector3 At)> Gates => _gates.Select(g => (g.System, g.Way * Edge));
    public Vector3 At(Globe g) => g.Root.Position;
    public int System => _system;
    /// <summary>One point for the fleets of each empire, for their names and for clicks.</summary>
    public IEnumerable<(Vector3 At, int Owner)> Navies => _boats.Values.GroupBy(b => b.Owner).Select(g => (g.Aggregate(Vector3.Zero, (a, b) => a + b.Craft.Position) / g.Count(), g.Key));

    public override void _Ready()
    {
        AddChild(_light = new OmniLight3D { OmniRange = 260, OmniAttenuation = 0, LightEnergy = 2.1f, LightSpecular = .8f });
        _beams = this.Many(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 8, Rings = 1, CapTop = false, CapBottom = false }, Art.Shade("beam"), 96);
        _shells = this.Many(Art.Ball(1, 48), Art.Shade("shell"), 48);
        _flashes = this.Many(new QuadMesh { Size = Vector2.One * 2 }, Art.Shade("flash"), 96);
    }

    // ---- building ------------------------------------------------------------------------------------------------------------

    public void Open(Snapshot v, int system)
    {
        _opened++; _baker.Forget(); _all?.QueueFree(); AddChild(_all = new Node3D()); _globes.Clear(); _tilled.Clear(); _boats.Clear(); _signs.Clear(); _traders.Clear(); _gates.Clear(); _schools.Clear(); _reign = ""; _shots.Clear(); _bolts.Clear(); _bursts.Clear(); _lode = null; _halo = null; _old = _scout = _settler = _post = _thing = _moot = _call = _assembly = null; _lawRings.Clear(); _torch = null; _look = null; _found = null; _beside = null; _beam = null;
        if (_game != v.Game) { _painted.Clear(); _order.Clear(); _game = v.Game; } _system = system; _seed = v.Seed; _known = Known(v); var s = v.Systems[system];
        var tint = Looks.StarTint(v.Seed, system); float size = 5.2f * Looks.StarSize(v.Seed, system); _light.LightColor = tint.Lerp(Colors.White, .55f);
        _tint = tint; _sunSize = size; _dim = s.Dim / 100f; Forget(); Vacate(); Unmoor(); Bury(); _all.Put(Unit, _sun = Art.Shade("star", ("tint", tint), ("dim", _dim))).Scale = Vector3.One * size; _all.Put(new QuadMesh { Size = Vector2.One * 2 }, _corona = Art.Shade("corona", ("tint", tint), ("core", .19f), ("dim", _dim))).Scale = Vector3.One * size / .19f;
        float edge = First + 4;
        if (_known) for (int i = 0; i < s.Planets.Length; i++) edge = Add(v, s.Planets[i], i, edge); Edge = Mathf.Max(46, edge + 9);
        foreach (var (a, b) in v.Lanes) if (a == system || b == system)
        {
            int to = a == system ? b : a; var way = new Vector3(v.Systems[to].X - s.X, 0, v.Systems[to].Y - s.Y).Normalized();
            var ring = _all.Put(new TorusMesh { InnerRadius = 1.5f, OuterRadius = 1.66f, Rings = 48, RingSegments = 12 }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, way * Edge); ring.Basis = new Basis(new Quaternion(Vector3.Up, way)); _gates.Add((to, way, ring));
        }
        if (_known && (s.Planets.Length < 2 || Looks.Roll(v.Seed, system, 21) < .45f)) Belt(v, system); _view = null; Show(v);
    }

    private bool Known(Snapshot v) => v.Me is not { } me || me.Surveyed[_system];

    private float Add(Snapshot v, int id, int index, float orbit)
    {
        var p = v.Planets[id]; var kind = Looks.Kind(v.Seed, id, p); bool gas = Looks.IsGas(kind); float r = (.95f + p.Size * .062f) * (gas ? 1.75f : 1); orbit += r + (index == 0 ? 0 : 4.2f);
        var g = new Globe { Planet = id, Kind = kind, Radius = r, Orbit = orbit, Angle = Looks.Roll(v.Seed, id, 11) * Mathf.Tau, Speed = .32f / Mathf.Sqrt(orbit), Spin = .05f + .08f * Looks.Roll(v.Seed, id, 12), Root = new Node3D() }; _all.AddChild(g.Root); _globes.Add(g);
        var tilt = new Node3D { Rotation = new Vector3(.45f * Looks.Roll(v.Seed, id, 13), 0, .5f * (Looks.Roll(v.Seed, id, 14) - .5f)) }; g.Root.AddChild(g.Tilt = tilt);
        g.Paint = Art.Shade("planet", ("plain", Looks.Plain[(int)kind]), ("ready", 0f), ("gas", gas ? 1f : 0f), ("lava", kind == WorldKind.Lava ? 1f : 0f)); g.Ball = tilt.Put(Unit, g.Paint); g.Ball.Scale = Vector3.One * r;
        if (kind is not (WorldKind.Barren or WorldKind.Gas or WorldKind.ColdGas)) { g.Clouds = tilt.Put(Unit, Art.Shade("clouds", ("tint", kind == WorldKind.Toxic ? new Color("d8c070") : kind == WorldKind.Lava ? new Color("4a3a36") : new Color("d6dbe2")))); g.Clouds.Scale = Vector3.One * r * 1.014f; }
        if (kind != WorldKind.Barren) { var air = g.Root.Put(Small, Art.Shade("air", ("inner", r), ("outer", r * 1.10f), ("tint", Looks.Air[(int)kind]))); air.Scale = Vector3.One * r * 1.10f; }
        if (gas && Looks.Roll(v.Seed, id, 15) < .6f) { var disc = new PlaneMesh { Size = Vector2.One * r * 5 }; tilt.Put(disc, Art.Shade("rings", ("inner", r * 1.35f), ("outer", r * 2.4f), ("planet", r), ("seed", Looks.Roll(v.Seed, id, 16) * 40), ("tint", Looks.Plain[(int)kind].Lerp(Colors.White, .4f)))); orbit += r * 1.2f; g.Orbit = orbit; }
        g.Path = _all.Put(new TorusMesh { InnerRadius = g.Orbit - .035f, OuterRadius = g.Orbit + .035f, Rings = 160, RingSegments = 4 }, Art.Shade("orbit"));
        int moons = (int)(Looks.Roll(v.Seed, id, 17) * (gas ? 3.9f : 1.7f));
        for (int m = 0; m < moons; m++)
        {
            var pivot = new Node3D { Name = "moon", Rotation = new Vector3(.3f * (m - 1), Looks.Roll(v.Seed, id, 30 + m) * 6, 0) }; pivot.SetMeta("speed", .25f / (m + 1)); g.Root.AddChild(pivot); var paint = Art.Shade("planet", ("plain", new Color("7a746c")), ("ready", 0f));
            pivot.Put(Small, paint, new Vector3(r * (gas ? 2.7f : 2.1f) + m * 1.3f, 0, 0)).Scale = Vector3.One * r * (gas ? .11f : .2f) * (.8f + .5f * Looks.Roll(v.Seed, id, 40 + m)); Dress(-1, WorldKind.Barren, new Vector3(4, 8, 2), .5f, paint, null, null);
        }
        var (seed, sea) = Looks.Terrain(v.Seed, id, kind); Dress(id, kind, seed, sea, g.Paint, g.Clouds, g);
        g.Root.Position = new Vector3(Mathf.Cos(Turn(g)), 0, Mathf.Sin(Turn(g))) * g.Orbit; return g.Orbit + r;
    }

    /// <summary>Gives a world its painted maps, now if they exist or as soon as they are done.</summary>
    private void Dress(int id, WorldKind kind, Vector3 seed, float sea, ShaderMaterial paint, MeshInstance3D? clouds, Globe? globe)
    {
        var veil = clouds?.MaterialOverride as ShaderMaterial; int opened = _opened; // materials outlive their meshes when the player leaves in the meantime
        void Put(Texture2D[] t)
        {
            if (opened != _opened) return;
            paint.SetShaderParameter("colour", t[0]); paint.SetShaderParameter("detail", t[1]); veil?.SetShaderParameter("colour", t[0]); if (globe is not null) { globe.Colour = t[0]; globe.Sites = SitesOn(globe, t[1]); if (_view is { } v) Till(globe, v, false); }
            if (globe is null) paint.SetShaderParameter("ready", 1f); else globe.Shown = .01f;
        }
        if (_painted.TryGetValue(id, out var ready)) { Keep(id, ready); Put(ready); if (globe is not null) globe.Shown = 1; return; }
        var maps = new Texture2D[2]; var size = id < 0 ? new Vector2I(768, 384) : new Vector2I(1536, 768); int game = _game;
        ShaderMaterial Pass(bool detail) => Art.Shade("planet_bake", ("kind", (int)kind), ("seed", seed), ("sea", sea), ("detail", detail));
        _baker.Paint(Pass(false), size, t => maps[0] = t); _baker.Paint(Pass(true), size, t => { maps[1] = t; if (game == _game) Keep(id, maps); Put(maps); });
    }

    /// <summary>The maps of a world take 12 MB, so only the last worlds are kept.</summary>
    private void Keep(int id, Texture2D[] maps) { _painted[id] = maps; _order.Remove(id); _order.Add(id); while (_order.Count > 28) { _painted.Remove(_order[0]); _order.RemoveAt(0); } }

    private void Belt(Snapshot v, int system)
    {
        _rock ??= Rock(); var belt = new Node3D { Name = "belt" }; _all.AddChild(belt); var m = belt.Many(_rock, new StandardMaterial3D { AlbedoColor = new Color("6b6259"), Roughness = 1 }, 700, custom: false); m.Multimesh.VisibleInstanceCount = 700; float r = Edge - 5.5f;
        for (int i = 0; i < 700; i++) { float a = Looks.Roll(v.Seed, system, 100 + i) * Mathf.Tau, d = r + (Looks.Roll(v.Seed, system, 900 + i) - .5f) * 4.5f, s = .05f + .34f * Mathf.Pow(Looks.Roll(v.Seed, system, 1700 + i), 5); m.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(new Vector3(1, i % 7, i % 3).Normalized(), i).Scaled(Vector3.One * s), new Vector3(Mathf.Cos(a) * d, (Looks.Roll(v.Seed, system, 2500 + i) - .5f) * 1.6f, Mathf.Sin(a) * d))); }
    }

    private static ArrayMesh Rock()
    {
        var a = Art.Ball(1, 20).GetMeshArrays(); var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var noise = new FastNoiseLite { Frequency = .9f, Seed = 5 };
        for (int i = 0; i < p.Length; i++) p[i] *= new Vector3(1, .7f, .85f) * (1 + .75f * noise.GetNoise3Dv(p[i]));
        a[(int)Mesh.ArrayType.Vertex] = p; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); var st = new SurfaceTool(); st.CreateFrom(m, 0); st.GenerateNormals(); return st.Commit();
    }

    // ---- what the snapshot says ----------------------------------------------------------------------------------------------

    public void Show(Snapshot v)
    {
        if (ReferenceEquals(v, _view)) return; if (v.Game != _game || Known(v) != _known) { Open(v, _system); return; } bool fresh = _view is null; _view = v; var s = v.Systems[_system]; int unrest = s.Owner < 0 ? 0 : v.Empires[s.Owner].Regions.FirstOrDefault(r => r.Systems.Contains(_system))?.Tension ?? 0;
        foreach (var g in _globes)
        {
            var w = v.Planets[g.Planet]; var c = w.Colony >= 0 ? v.Colonies[w.Colony] : null; g.People = c is null ? 0 : Looks.Lights(c.Population);
            g.Scar = c is null ? 0 : s.Scar / 100f; g.Fire = c is null ? 0 : Mathf.Max(s.SiegeBy >= 0 ? s.SiegePercent / 100f : 0, Mathf.Max(c.Stability < 40 ? (40 - c.Stability) / 60f : 0, unrest > 60 ? (unrest - 60) / 110f : 0));
            Keep(ref g.Port, c is { Population: > 2500 }, c is null ? "" : "port_" + _content.Species[v.Empires[s.Owner].Capital == _system ? v.Empires[s.Owner].Species : c.Species].Id, s.Owner, (.24f + (c is null ? 0 : Mathf.Min(.2f, c.Population / 120_000f))) * (w.Habitability < _content.Rules.MinHabitability ? 1.4f : 1), g.Root); // on a harsh world the port is the better home
            Till(g, v, fresh);
            var q = c?.Queue.FirstOrDefault(o => o.Ship); Keep(ref g.Yard, q is not null || c?.Facilities.Sum() >= 8, "yard", s.Owner, .2f, g.Root);
            if (q is null || g.Yard is null) { g.Hull?.QueueFree(); g.Hull = null; g.HullType = -1; }
            else
            {
                if (g.HullType != q.Def || g.Hull is null || q.DaysLeft > g.HullDays) { g.Hull?.QueueFree(); g.HullType = q.Def; g.Work = Art.Shade("build", ("from", -.72f), ("to", .82f)); g.Hull = Art.Model(Art.Ships[q.Def], s.Owner); g.Hull.Thrust = 0; foreach (var part in Art.Find<MeshInstance3D>(g.Hull)) part.MaterialOverride ??= g.Work; g.Yard.AddChild(g.Hull); g.Hull.Scale = Vector3.One * .85f; g.HullDays = Math.Max(q.DaysLeft, 1); }
                g.HullDays = Math.Max(g.HullDays, q.DaysLeft); g.Work!.SetShaderParameter("done", 1 - q.DaysLeft / (float)Math.Max(g.HullDays, _content.Ships[q.Def].Days / 2));
            }
        }
        foreach (var gate in _gates) ((StandardMaterial3D)gate.Ring.MaterialOverride).AlbedoColor = Looks.Of(v.Systems[gate.System].Owner) * 1.5f;
        Work(v, s, size: 5.2f * Looks.StarSize(v.Seed, _system)); Moor(v, s); Keep(ref _post, _halo is null && s.Owner >= 0 && _globes.All(g => g.Port is null), s.Owner < 0 ? "" : "port_" + _content.Species[v.Empires[s.Owner].Species].Id, s.Owner, .34f, _all); if (_post is not null) _post.Position = new Vector3(8.5f, 1.5f, 8.5f);
        Roost(v); House(v); Navy(v); Trade(v, s); Find(v, fresh); Projects(v); Follow(v, s, fresh); Hall(v, s); Assembly(v); Remember(v, s); Mourn(v, s);
    }

    /// <summary>What an empire believes in can be seen: every school has its machine at the capital, forts guard every system and drills work where nobody lives.</summary>
    private void Follow(Snapshot v, SystemView s, bool fresh)
    {
        if (_schoolsOf != s.Owner) { foreach (var x in _schools.Values) x.Craft.QueueFree(); _schools.Clear(); _reign = ""; _schoolsOf = s.Owner; fresh = true; } if (s.Owner < 0 || !_known) return;
        var e = v.Empires[s.Owner]; bool capital = e.Capital == _system, empty = s.Colonies == 0;
        Reign(e, s.Owner, capital, fresh);
        for (int t = 0; t < _content.Techs.Length; t++)
        {
            var def = _content.Techs[t]; if (!def.IsSchool || _schools.ContainsKey(def.Id) || e.TechLevels[t] == 0 || !(capital || def.Effect == Effect.Bastion || (def.Effect == Effect.Harvest && empty))) continue;
            var c = Art.Model(def.Id, s.Owner); c.Scale = Vector3.One * .01f; c.Thrust = .25f; _all.AddChild(c); _schools[def.Id] = (c, fresh ? -10 : (float)_time);
        }
    }

    /// <summary>From where the empire is ruled: it stands over the capital, and while the empire changes it is only light.</summary>
    private void Reign(EmpireView e, int owner, bool capital, bool fresh)
    {
        string want = capital ? States.Model(e.Rule.State) + (e.Rule.Change > 0 ? "~" : "") : ""; if (_reign == want) return; _reign = want;
        foreach (var old in _schools.Keys.Where(k => k.Contains("_seat")).ToArray()) { _schools[old].Craft.QueueFree(); _schools.Remove(old); } if (want.Length == 0) return;
        var c = Art.Model(want.TrimEnd('~'), owner); c.Scale = Vector3.One * .01f; if (e.Rule.Change > 0) foreach (var m in Art.Find<MeshInstance3D>(c)) m.MaterialOverride = Art.Shade("ghost", ("tint", Looks.Of(owner).Darkened(.45f)));
        _all.AddChild(c); _schools[want] = (c, fresh ? -10 : (float)_time);
    }
    private string _reign = "";

    private Craft? _old; private float _oldSize; private Past? _from;
    /// <summary>What a people brings from before: it goes round both cradles, or the capital, and in the empty systems of those who were here once it lies in pieces.</summary>
    private void Remember(Snapshot v, SystemView s)
    {
        var e = s.Owner < 0 || !_known ? null : v.Empires[s.Owner]; _from = e?.Past.From; bool home = e is not null && (e.Capital == _system || (e.Past.Twin >= 0 && v.Planets[e.Past.Twin].System == _system)), echo = e is not null && _from == Past.Ember && s.Colonies == 0;
        _oldSize = home ? .62f + (e!.Past.Room > 0 ? .0018f * e.Past.Room : 0) : .9f; Keep(ref _old, _from is not null && (home || echo), _from is { } p ? Pasts.Model(p) : "", s.Owner, _oldSize, _all); if (_old is not null) _old.Work = home ? 1 : .35f;
    }

    /// <summary>What a past has left here, and where it is.</summary>
    public (string Model, Vector3 At)? PastAt => _old is null || !IsInstanceValid(_old) ? null : ((string)_old.GetMeta("model"), _old.Position);

    private void TurnPast(Snapshot v, float delta)
    {
        if (_old is null) return; var main = Main(v) is { } g && v.Planets[g.Planet].Colony >= 0 ? g : null; float a = (float)_clock * .022f + 1.1f, r = main is null ? 10.5f : main.Radius * 1.9f + 4.6f;
        _old.Position = (main?.Root.Position ?? Vector3.Zero) + new Vector3(Mathf.Cos(a) * r, (main is null ? 2.2f : .9f) + .1f * Mathf.Sin((float)_time * .35f), Mathf.Sin(a) * r); _old.Rotation = new Vector3(.05f, -a * .5f + (float)_time * .03f, main is null ? .35f : .04f); _old.Scale = Vector3.One * _oldSize;
        if (_from == Past.Hearth && GD.Randf() < delta * 1.6f) Burst(_old.Position + Vector3.Up * 2.3f * _oldSize, .16f, 1.6f, 0, new Color(1, .55f, .25f)); else if (_from == Past.Ember && GD.Randf() < delta * .7f) Burst(_old.Position + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * 1.6f, .14f, 1.2f, 0, new Color(1, .4f, .1f));
    }

    /// <summary>The seat of a region has a hall over its first world. Its light tells how its people feel, and it calls when they ask for something.</summary>
    private void Hall(Snapshot v, SystemView s)
    {
        var r = s.Owner < 0 || !_known ? null : v.Empires[s.Owner].Regions.FirstOrDefault(x => x.Seat == _system); Keep(ref _moot, r is not null, "moot", s.Owner, .5f, _all); if (_moot is null || r is null) { _torch = null; _call = null; return; }
        _heat = r.Tension / 100f; _asking = r.Asks >= 0; if (!IsInstanceValid(_torch) || _torch!.GetParent() != _moot) { _torch = new OmniLight3D { Position = new Vector3(0, 1.1f, 0), OmniRange = 5, OmniAttenuation = .8f }; _moot.AddChild(_torch); _call = Art.Model("signal", -1); _call.Position = new Vector3(0, 1.8f, 0); _moot.AddChild(_call); }
        _call!.Visible = _asking && s.Owner == v.Human; _moot.Work = .6f + 4 * _heat * _heat;
    }

    private Craft? _assembly; private readonly List<MeshInstance3D> _lawRings = [];
    /// <summary>The hall of the Moot, with a ring of light over it for every law in force. While it votes, the ship of every empire waits at its gates.</summary>
    private void Assembly(Snapshot v)
    {
        var m = v.Moot; Keep(ref _assembly, m.Seat == _system && m.Stage != MootStage.Closed, "assembly", -1, 1.5f, _all); if (_assembly is null) { _lawRings.Clear(); return; }
        while (_lawRings.Count > m.Laws.Length) { _lawRings[^1].QueueFree(); _lawRings.RemoveAt(_lawRings.Count - 1); }
        while (_lawRings.Count < m.Laws.Length) { float r = 1.15f - .22f * _lawRings.Count; _lawRings.Add(_assembly.Put(new TorusMesh { InnerRadius = r - .03f, OuterRadius = r, Rings = 80, RingSegments = 8 }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1.9f, 1.5f, .8f) }, new Vector3(0, 1.75f + .34f * _lawRings.Count, 0))); }
        _assembly.Work = m.Stage == MootStage.Voting ? 3 : 1; string want = string.Join(",", v.Empires.Where(e => e.Alive).Select(e => e.Id)); if (_guests == want && _assembly.GetNodeOrNull("guests") is not null) return; _guests = want; _assembly.GetNodeOrNull("guests")?.Free(); var all = new Node3D { Name = "guests" }; _assembly.AddChild(all);
        int i = 0; foreach (var e in v.Empires.Where(e => e.Alive).Take(8)) { float a = Mathf.Tau * i++ / 8; var c = Art.Model("explorer", e.Id); c.Scale = Vector3.One * .22f; c.Position = new Vector3(Mathf.Cos(a) * 2.75f, -.12f, Mathf.Sin(a) * 2.75f); c.Rotation = new Vector3(0, -a + Mathf.Pi / 2, 0); c.Thrust = .05f; all.AddChild(c); }
    }
    private string _guests = "";
    public Vector3? AssemblyAt => _assembly is null ? null : _assembly.Position;
    /// <summary>How many laws and guests are to be seen at the hall of the Moot.</summary>
    public (int Laws, int Guests) AtAssembly => (_lawRings.Count, _assembly?.GetNodeOrNull("guests")?.GetChildCount() ?? 0);
    private void TurnAssembly() { if (_assembly is null) return; float a = (float)_clock * .02f + 2.2f, r = Mathf.Max(13, Edge * .30f); _assembly.Position = new Vector3(Mathf.Cos(a) * r, 5.2f + .15f * Mathf.Sin((float)_time * .3f), Mathf.Sin(a) * r); _assembly.Rotation = new Vector3(.08f, (float)_time * .05f, .04f); for (int i = 0; i < _lawRings.Count; i++) _lawRings[i].Rotation = new Vector3(.12f * Mathf.Sin((float)_time * .5f + i), 0, .12f * Mathf.Cos((float)_time * .4f + i)); }

    /// <summary>Where the hall of the region is, if its seat is here.</summary>
    public Vector3? HallAt => _moot is null ? null : _moot.Position;

    private void Gather(Snapshot v)
    {
        if (_moot is null || _torch is null) return; var main = Main(v) is { } g && v.Planets[g.Planet].Colony >= 0 ? g : null; float a = (float)_clock * .05f + 4.2f, r = main is null ? 11 : main.Radius + 1.9f; _moot.Position = (main?.Root.Position ?? Vector3.Zero) + new Vector3(Mathf.Cos(a) * r, .75f + .1f * Mathf.Sin((float)_time * .4f), Mathf.Sin(a) * r);
        _moot.Rotation = new Vector3(.16f, -a, .05f); _torch.LightColor = new Color(.55f, .78f, 1).Lerp(new Color(1, .28f, .12f), Mathf.SmoothStep(.35f, .8f, _heat)); _torch.LightEnergy = 1.6f + _heat * 3 * (.6f + .4f * Mathf.Sin((float)_time * (1 + 7 * _heat)));
        if (_heat > .7f && GD.Randf() < .03f) Burst(_moot.Position + new Vector3(GD.Randf() - .5f, .2f, GD.Randf() - .5f), .35f, .7f, 0, new Color(1, .45f, .2f));
    }

    /// <summary>The machines share one wide circle around the main world, or around the star where there is none.</summary>
    private void Orbit(Snapshot v)
    {
        if (_schools.Count == 0) return; var main = Main(v) is { } g && v.Planets[g.Planet].Colony >= 0 ? g : null; int n = 0, all = _schools.Keys.Count(k => k != _reign);
        foreach (var (id, (craft, born)) in _schools)
        {
            float grown = Mathf.Clamp(((float)_time - born) * .5f, .02f, 1);
            if (id == _reign)
            {
                float big = main is null ? 1 : main.Radius * .36f; craft.Position = (main?.Root.Position ?? Vector3.Zero) + Vector3.Up * ((main?.Radius ?? 5) * 1.06f + big * 2 + .06f * Mathf.Sin((float)_time * .5f)); // over the pole, where nothing else flies
                craft.Rotation = new Vector3(.05f * Mathf.Sin((float)_time * .3f), (float)_time * .06f, 0); craft.Scale = Vector3.One * big * Mathf.SmoothStep(0, 1, grown); if (grown < 1 && GD.Randf() < .06f) Burst(craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() * 2 - 1, GD.Randf() - .5f) * big * 2.4f, big * .3f, .35f, 0, Skin.Gold); continue;
            }
            float a = (float)_clock * .035f + Mathf.Tau * n++ / all, r = main is null ? 12.5f : main.Radius * 1.75f + 2.6f; var at = (main?.Root.Position ?? Vector3.Zero) + new Vector3(Mathf.Cos(a) * r, 1.1f + .9f * Mathf.Sin(a * 2 + n), Mathf.Sin(a) * r);
            if (grown < 1 && GD.Randf() < .12f) Burst(at, .8f, .6f, 0, Skin.Gold); craft.Position = at; craft.Rotation = new Vector3(.12f * Mathf.Sin((float)_time * .3f + n), -a, .06f); craft.Scale = Vector3.One * (main is null ? .85f : .4f) * Mathf.SmoothStep(0, 1, grown);
        }
    }

    private void Work(Snapshot v, SystemView s, float size)
    {
        var e = v.Empires.FirstOrDefault(x => x.Work.At == _system); if (_halo is not null && (e is null || e.Id != _haloOwner)) { _halo.QueueFree(); _halo = null; } if (e is null) return;
        if (_halo is null) { _all.AddChild(_halo = new Halo(e.Id, Mathf.Min(size, 9))); _halo.Rotation = new Vector3(.13f, 0, .05f); _haloOwner = e.Id; } _halo.Set(Halo.Built(e.Work, _content.Rules.WorkStages), e.Work.Paid && e.Work.Halt == Halt.None, s.SiegeBy >= 0 || e.Work.Halt != Halt.None && e.Work.Part >= WorkPart.Light, e.Work.Open ? .25f + .6f * e.Work.Percent / 100f : 0);
    }

    /// <summary>What an explorer has found here: a pulse at first, the thing itself once it is known, and a flash when it is gone.</summary>
    private void Find(Snapshot v, bool fresh)
    {
        var f = !_known ? null : v.Empires.Where(e => e.Alive && (v.Human < 0 || e.Id == v.Human)).SelectMany(e => e.Finds).FirstOrDefault(f => f.System == _system); var def = f is null ? null : _content.Finds[f.Def]; string? look = f is null ? null : f.Open ? def!.Look : "signal";
        if (look == _look) return; if (_thing is not null) { Burst(Place(), look is null ? 7 : 4, 1.4f, look is null ? 0 : 1, Skin.Gold); _thing.QueueFree(); _thing = null; } _look = look; _found = f is { Open: true } ? def : null; if (look is null) return;
        _beside = def!.World ? _globes.MaxBy(g => v.Planets[g.Planet].Habitability) : null; _all.AddChild(_thing = Art.Model(look, -1)); _grown = fresh ? 1 : 0;
    }

    private Vector3 Place()
    {
        if (_beside is { } g) { float q = (float)_clock * .05f + 2; return g.Root.Position + new Vector3(Mathf.Cos(q), .55f, Mathf.Sin(q)) * (g.Radius + 2.2f); }
        float a = Looks.Roll(_view!.Seed, _system, 61) * Mathf.Tau; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Edge * .72f + Vector3.Up * 3.2f;
    }

    private void Keep(ref Craft? c, bool wanted, string model, int owner, float scale, Node3D parent)
    {
        if (c is not null && (!wanted || (int)c.GetMeta("owner") != owner || (string)c.GetMeta("model") != model)) { c.QueueFree(); c = null; }
        if (!wanted) return; if (c is null) { c = Art.Model(model, owner); c.SetMeta("owner", owner); c.SetMeta("model", model); parent.AddChild(c); } c.Scale = Vector3.One * scale;
    }

    private readonly Dictionary<int, Standard> _signs = []; // a banner of light over the first ship of its fleet
    private void Navy(Snapshot v)
    {
        foreach (var b in _boats.Values) b.Seen = false; int room = 72;
        foreach (var f in v.Fleets.Where(f => f.From == _system || f.To == _system).OrderBy(f => f.Owner == v.Human ? 0 : 1).ThenBy(f => f.Id))
        {
            float t = f.From == f.To || f.Days == 0 ? -1 : 1 - (float)f.DaysLeft / f.Days; if ((t >= 0 && f.To == _system && t < .5f) || (t >= .5f && f.From == _system && f.To != _system)) continue; // out in the lane
            int all = f.Ships.Sum(), show = Math.Min(Math.Min(all, 20), room), n = 0;
            for (int type = 2; type >= 0; type--) for (int i = 0; i < (f.Ships[type] * show + all - 1) / Math.Max(1, all) && n < show; i++, n++)
            {
                room--; if (!_boats.TryGetValue((f.Id, type, i), out var b)) { _boats[(f.Id, type, i)] = b = new Boat { Craft = Art.Model(Art.Ships[type], f.Owner), Owner = f.Owner, Type = type, Fleet = f.Id }; b.Craft.Scale = Vector3.One * (.13f + .035f * type); _all.AddChild(b.Craft); }
                b.Seen = true; Vector3 way; b.Goal = Slot(v, f, n, t, out way); b.Way = way;
            }
        }
        var signs = v.Empires.SelectMany(e => e.Banners.Select(b => (e.Id, Banner: b, Enemy: e.Enemies.Length > 0 || e.Light.Hunted))).Where(x => _boats.Any(b => b.Key.Item1 == x.Banner.Fleet && b.Value.Seen)).ToArray();
        foreach (int id in _signs.Keys.Where(id => !signs.Any(x => x.Banner.Fleet == id && x.Banner.Id == _signs[id].Number)).ToArray()) { _signs[id].QueueFree(); _signs.Remove(id); }
        foreach (var (owner, b, enemy) in signs) { if (!_signs.TryGetValue(b.Fleet, out var s)) _all.AddChild(_signs[b.Fleet] = s = new Standard(b.Id, owner, .85f)); s.War = enemy; }
        foreach (var k in _boats.Where(x => !x.Value.Seen).Select(x => x.Key).ToArray()) { var c = _boats[k].Craft; if (Fighting(v) || Hunting(v)) { Burst(c.Position, 1.6f, 1.1f, 0, Colors.White); Sounded?.Invoke("space.blast", c.Position); } c.QueueFree(); _boats.Remove(k); }
    }

    /// <summary>What was thrown at the world and has not landed yet.</summary>
    public int Falling => _bolts.Count;

    private int[] Sides(Snapshot v) => [.. v.Fleets.Where(f => f.From == _system && f.To == _system).Select(f => f.Owner).Distinct().Order()];
    private bool Fighting(Snapshot v) { var who = Sides(v); return who.Any(a => v.Empires[a].Enemies.Intersect(who).Any()); }

    /// <summary>The place of a ship: in formation near the main world, or on its side of the battle.</summary>
    private Vector3 Slot(Snapshot v, FleetView f, int n, float t, out Vector3 way)
    {
        int row = 0, left = n; while (left > row) { left -= row + 1; row++; } var wedge = new Vector3((left - row / 2f) * 1.35f, (n % 3 - 1) * .3f, row * 1.5f); // 1, 2, 3 ships in each row
        if (t >= 0)
        {
            var g = _gates.First(x => x.System == (f.From == _system ? f.To : f.From)).Way; bool leaving = f.From == _system; way = leaving ? g : -g; float d = leaving ? Mathf.Lerp(14, Edge, t * 2) : Mathf.Lerp(Edge, 14, t * 2 - 1);
            return g * d + Basis.LookingAt(way, Vector3.Up) * wedge + Vector3.Up * 1.6f;
        }
        var main = Main(v); var at = main is null ? new Vector3(11, 0, -13) : main.Root.Position; var who = Sides(v); int side = Array.IndexOf(who, f.Owner), order = v.Fleets.Where(x => x.Owner == f.Owner && x.From == _system && x.To == _system).TakeWhile(x => x.Id != f.Id).Count();
        var outward = at.Normalized(); var across = outward.Cross(Vector3.Up); float far = (main?.Radius ?? 1) + 3.4f; bool fight = Fighting(v);
        if (fight) { float s = side % 2 == 0 ? 1 : -1; way = -across * s; at += outward * far + across * s * (3.6f + side / 2 * 3) + Vector3.Up * (1.2f + order * 1.6f); }
        else { way = across; at += outward * (far + side * 3.5f) + Vector3.Up * (1 + order * 1.5f) + across * (side * 1.5f - 2); }
        return at + Basis.LookingAt(way, Vector3.Up) * wedge;
    }

    /// <summary>The world with most people, or the first one.</summary>
    public Globe? Main(Snapshot v) => _globes.OrderByDescending(g => v.Planets[g.Planet].Colony is var c && c >= 0 ? v.Colonies[c].Population : -1).FirstOrDefault();

    private int Stops => _globes.Count + _gates.Count + (_halo?.Front is null ? 0 : 2); // twice, because the site needs the most
    private Vector3 Stop(int i) => i < _globes.Count ? _globes[i].Root.Position + new Vector3(0, .5f, _globes[i].Radius + 1.2f) : i < _globes.Count + _gates.Count ? _gates[i - _globes.Count].Way * Edge : _front;

    private string _mix = "";
    private void Trade(Snapshot v, SystemView s)
    {
        int want = s.Owner < 0 || s.Population == 0 || s.SiegeBy >= 0 ? 0 : Math.Min(12, 2 + (int)(s.Population / 5000)); while (_traders.Count > want) { _traders[^1].Craft.QueueFree(); _traders.RemoveAt(_traders.Count - 1); }
        var towns = Enumerable.Range(0, _globes.Count).Where(i => v.Planets[_globes[i].Planet].Colony >= 0).ToArray(); if (towns.Length == 0) return;
        var guests = v.Routes.Where(r => r.Way.Contains(_system)).SelectMany(r => new[] { r.A, r.B }).Where(o => o != s.Owner).ToArray(); // freighters of partners that pass here
        string mix = s.Owner + ":" + string.Join(",", guests); if (mix != _mix) { _mix = mix; foreach (var t in _traders) t.Craft.QueueFree(); _traders.Clear(); }
        while (_traders.Count < want) { var c = Art.Model("freighter", guests.Length > 0 && _traders.Count % 2 == 1 ? guests[_traders.Count / 2 % guests.Length] : s.Owner); c.Scale = Vector3.One * (.07f + .04f * GD.Randf()); _all.AddChild(c); _traders.Add(new Trader { Craft = c, From = towns[GD.Randi() % towns.Length], To = (int)(GD.Randi() % Stops), T = GD.Randf(), Speed = .8f + GD.Randf() * .6f }); }
    }

    private bool _visits; // the explorer is with the inhabitants
    private void Projects(Snapshot v)
    {
        var all = v.Empires.Where(e => e.Alive && (v.Human < 0 || e.Id == v.Human)).SelectMany(e => e.Projects.Select(p => (e.Id, p))).ToArray(); var look = all.FirstOrDefault(x => x.p.Kind != ProjectKind.Colonize && x.p.Target == _system); var settle = all.FirstOrDefault(x => x.p.Kind == ProjectKind.Colonize && v.Planets[x.p.Target].System == _system);
        Keep(ref _scout, look.p is not null, look.p?.Kind == ProjectKind.Claim ? "yard" : "explorer", look.Id, look.p?.Kind == ProjectKind.Claim ? .3f : .32f, _all); if (_scout is null) { _visits = false; _beam?.QueueFree(); _beam = null; }
        else { _visits = look.p!.Kind is ProjectKind.Teach or ProjectKind.Listen && _dwelling is not null; _scout.SetMeta("claim", look.p.Kind == ProjectKind.Claim); if (look.p.Kind != ProjectKind.Claim && _beam is null) _beam = _all.Put(new CylinderMesh { TopRadius = .05f, BottomRadius = 1, Height = 1, CapTop = false, CapBottom = false, Rings = 1 }, Art.Shade("scan")); if (look.p.Kind == ProjectKind.Claim) { _beam?.QueueFree(); _beam = null; } }
        Keep(ref _settler, settle.p is not null, "freighter", settle.Id, .16f, _all); if (settle.p is not null) { _settler!.SetMeta("planet", settle.p.Target); _settler.SetMeta("way", 1 - settle.p.DaysLeft / (float)Math.Max(1, settle.p.Days)); }
    }

    // ---- motion --------------------------------------------------------------------------------------------------------------

    private float Turn(Globe g) => g.Angle + (float)_clock * g.Speed * .12f;
    /// <summary>Something here can be heard, and where.</summary>
    public event Action<string, Vector3>? Sounded;
    private static string Gun(Boat b) => b.Type == 0 ? "space.needle" : "space.arc";
    private void Burst(Vector3 at, float size, float life, float kind, Color c) { if (_bursts.Count < 96) _bursts.Add((at, (float)_time, size, life, kind, c)); }

    public void Animate(float delta, int speed, bool snap)
    {
        if (_view is not { } v) return; float want = speed == 0 ? .12f : .7f + .5f * speed; _rate = Mathf.Lerp(_rate, want, 1 - Mathf.Exp(-3 * delta)); _clock += delta * _rate; _time += delta; Sway();
        foreach (var g in _globes)
        {
            float a = Turn(g); g.Root.Position = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * g.Orbit; g.Ball.Rotation = new Vector3(0, (float)_clock * g.Spin, 0); ((ShaderMaterial)g.Path!.MaterialOverride).SetShaderParameter("lead", a / Mathf.Tau);
            if (g.Clouds is not null) { g.Clouds.Rotation = new Vector3(0, (float)_clock * g.Spin * 1.25f, 0); g.Paint.SetShaderParameter("clouds_at", (float)_clock * g.Spin * .25f / Mathf.Tau); }
            if (g.Shown is > 0 and <= 1) { g.Shown = Mathf.Min(1, g.Shown + delta * 1.6f); g.Paint.SetShaderParameter("ready", g.Shown); if (g.Shown >= 1) g.Shown = 2; }
            float s = snap ? 1 : 1 - Mathf.Exp(-1.5f * delta); g.Paint.SetShaderParameter("people", g.People * .999f); g.Paint.SetShaderParameter("fire", g.Fire); g.Paint.SetShaderParameter("scar", g.Scar);
            foreach (var n in g.Root.GetChildren()) if (n is Node3D m && m.HasMeta("speed")) m.RotateObjectLocal(Vector3.Up, delta * _rate * (float)m.GetMeta("speed"));
            if (g.Port is not null) { float q = (float)_clock * .16f + g.Angle; g.Port.Position = new Vector3(Mathf.Cos(q), .22f, Mathf.Sin(q)) * g.Radius * 1.75f; g.Port.Rotation = new Vector3(.2f, 0, .15f); }
            if (g.Yard is not null)
            {
                float q = (float)_clock * .16f + g.Angle + 1.3f; g.Yard.Position = new Vector3(Mathf.Cos(q), .1f, Mathf.Sin(q)) * g.Radius * 1.75f; g.Yard.Rotation = new Vector3(0, -q, 0);
                if (g.Work is not null && g.Hull is not null) { var b = g.Hull.GlobalTransform; g.Work.SetShaderParameter("origin", b.Origin); g.Work.SetShaderParameter("nose", -b.Basis.Z.Normalized()); g.Work.SetShaderParameter("base", new Color(.34f, .36f, .39f)); }
            }
        }
        TurnWorks(delta, snap);
        foreach (var (fleet, sign) in _signs) { Craft? lead = null; for (int type = 2; type >= 0 && lead is null; type--) if (_boats.TryGetValue((fleet, type, 0), out var b)) lead = b.Craft; sign.Visible = lead is not null; if (lead is not null) sign.Position = lead.Position + Vector3.Up * .35f; }
        foreach (var n in _all.GetChildren()) if (n.Name == "belt") ((Node3D)n).RotateY(delta * _rate * .006f);
        foreach (var g in _gates) g.Ring.RotateObjectLocal(Vector3.Up, delta * .4f);
        if (_halo is not null)
        {
            _halo.RotateObjectLocal(Vector3.Up, delta * _rate * .012f);
            if (_halo.Front is { } front) { var at = _all.ToLocal(front); _front = at * 1.16f + Vector3.Up * .5f; if (v.Systems[_system].SiegeBy < 0 && GD.Randf() < delta * 9 * Mathf.Min(1, _rate)) Burst(at + new Vector3(GD.Randf() - .5f, (GD.Randf() - .5f) * .8f, GD.Randf() - .5f) * 1.1f, .10f + .22f * GD.Randf(), .35f, 0, new Color("ffcf8a")); }
        }
        foreach (var t in _traders)
        {
            t.T += delta * _rate * t.Speed * 1.6f / Mathf.Max(6, Stop(t.From % Stops).DistanceTo(Stop(t.To % Stops))); if (t.T >= 1 || t.From == t.To) { t.From = t.To % Stops; t.To = (int)(GD.Randi() % Stops); t.T = 0; continue; }
            Vector3 a = Stop(t.From % Stops), b = Stop(t.To % Stops), way = (b - a).Normalized(), side = way.Cross(Vector3.Up); float e = Mathf.SmoothStep(0, 1, t.T), bow = Mathf.Sin(t.T * Mathf.Pi); var mid = (a + b) / 2; float clear = Mathf.Max(0, 12 - mid.Length()); // go round the star
            var at = a.Lerp(b, e) + (side * (clear + 1.5f) + Vector3.Up * 1.4f) * bow; if (at.DistanceSquaredTo(t.Craft.Position) > 1e-6f) Face(t.Craft, at - t.Craft.Position, delta * 2); t.Craft.Position = at; t.Craft.Thrust = Mathf.Clamp(bow * 1.2f, .05f, 1); t.Craft.Visible = t.T is > .02f and < .98f;
        }
        bool war = Fighting(v), hunt = Hunting(v), fight = war || hunt; var boats = _boats.Values.ToArray();
        foreach (var b in boats)
        {
            float s = snap || b.Fresh ? 1 : 1 - Mathf.Exp(-1.6f * delta); var sway = new Vector3(Mathf.Sin((float)_time * .5f + b.Goal.X), Mathf.Sin((float)_time * .37f + b.Goal.Z), Mathf.Cos((float)_time * .43f + b.Goal.Y)) * (fight ? .35f : .07f); if (fight) sway = b.Type switch { 0 => Weave(b), 2 => sway * .3f, _ => sway }; var before = b.Craft.Position;
            b.Craft.Position = b.Craft.Position.Lerp(b.Goal + sway, s); float moved = b.Craft.Position.DistanceTo(before) / Mathf.Max(delta, .001f); if (b.Fresh) { b.Craft.Basis = Basis.LookingAt(b.Way, Vector3.Up).Scaled(b.Craft.Scale); b.Fresh = false; } else Face(b.Craft, b.Way, delta * 1.5f); b.Craft.Thrust = Mathf.Clamp(.25f + moved * .3f, 0, 1.2f);
        }
        Shells(v, boats, fight, delta); Fight(v, boats, war, delta); Flutter(v, boats, delta, snap); Prowl(v, boats, delta, snap); Mine(v, boats, delta); Errands(v, delta, snap); Orbit(v); Gather(v); TurnAssembly(); TurnPast(v, delta); TurnGraves(delta); Draw();
    }

    private MeshInstance3D? _lode; private float _cut;
    /// <summary>The shipborn never only wait: while their ships rest at home they cut a rock.</summary>
    private void Mine(Snapshot v, Boat[] boats, float delta)
    {
        var s = v.Systems[_system]; bool work = s.Owner >= 0 && s.SiegeBy < 0 && v.Empires[s.Owner].Life.Working > 0 && v.Fleets.Any(f => f.Owner == s.Owner && f.From == _system && f.To == _system);
        if (!work) { if (_lode is not null) { _lode.QueueFree(); _lode = null; } return; }
        var crew = boats.Where(b => b.Owner == s.Owner).ToArray(); if (crew.Length == 0) return;
        if (_lode is null) { _rock ??= Rock(); _lode = _all.Put(_rock, Art.Metal("stone", 0)); _lode.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; _lode.Scale = Vector3.One * .55f; }
        var mid = crew.Aggregate(Vector3.Zero, (a, b) => a + b.Goal) / crew.Length; var way = crew[0].Way.Normalized(); float reach = crew.Max(b => (b.Goal - mid).Dot(way)); _lode.Position = mid + way * (reach + 2.1f) + Vector3.Down * .25f; _lode.Rotation = new Vector3((float)_time * .07f, (float)_time * .11f, 0);
        _cut -= delta * Mathf.Min(1, _rate) * Mathf.Min(16, 4 + crew.Length * 2); if (_cut > 0) return; _cut = 1; var from = crew[GD.Randi() % crew.Length]; var off = new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f).Normalized(); if (off.Dot(way) > 0) off -= 2 * off.Dot(way) * way;
        var hit = _lode.Position + off * .48f; from.Craft.Aim = _lode.Position; _shots.Add((from.Craft.Position + from.Craft.Basis.Z * -.6f, hit, (float)_time, new Color(1, .74f, .34f))); Burst(hit, .22f + .25f * GD.Randf(), .6f, 0, new Color("ffb65a"));
    }

    private static void Face(Node3D n, Vector3 way, float s) { var k = n.Scale; var to = Basis.LookingAt(way.Normalized(), Vector3.Up).GetRotationQuaternion(); n.Basis = new Basis(n.Basis.GetRotationQuaternion().Slerp(to, Mathf.Clamp(s, 0, 1))).Scaled(k); }

    /// <summary>Needles never hold still in a battle: they fly loops through it.</summary>
    private Vector3 Weave(Boat b) { float s = b.Goal.X * 3.1f + b.Goal.Z * 1.7f, t = (float)_time * 1.15f + s; var way = b.Way.Normalized(); return way * (1.3f + 1.7f * Mathf.Sin(t)) + way.Cross(Vector3.Up) * 1.1f * Mathf.Sin(t * 2 + s) + Vector3.Up * .8f * Mathf.Cos(t * 1.4f); }

    /// <summary>Whether there is somebody here to fear.</summary>
    private bool Alarm(Snapshot v, int owner) => v.Systems[_system].SiegeBy == owner || v.Fleets.Any(f => (f.From == _system || f.To == _system) && v.Empires[owner].Enemies.Contains(f.Owner));

    /// <summary>The aegis open their shelter when there is danger, and close it after.</summary>
    private void Shells(Snapshot v, Boat[] boats, bool fight, float delta)
    {
        var alarm = boats.Select(b => b.Owner).Distinct().ToDictionary(o => o, o => fight || Alarm(v, o));
        foreach (var (key, b) in _boats) if (b.Type == 2) { b.Shell = Mathf.MoveToward(b.Shell, alarm[b.Owner] && key.Item3 < 3 ? 1 : 0, delta * .8f); b.Hit = Mathf.Min(1, b.Hit + delta * 1.3f); } // three of each fleet: enough to see, and never a wall of bubbles
    }

    private const float ShellWide = 1.55f;
    /// <summary>How many shelters can be seen.</summary>
    public int Sheltering => _shells.Multimesh.VisibleInstanceCount;

    /// <summary>A shot stops at the shelter of the nearest aegis, if the fleet has one that covers it.</summary>
    private bool Stopped(Snapshot v, Boat[] boats, Vector3 from, Boat to, out Vector3 at)
    {
        at = default; var f = v.Fleets.FirstOrDefault(x => x.Id == to.Fleet); if (f is null || GD.Randf() * 1000 > _content.Sheltered(f.Size, f.Ships)) return false;
        var by = boats.Where(b => b.Type == 2 && b.Owner == to.Owner && b.Shell > .5f).MinBy(b => b.Craft.Position.DistanceSquaredTo(to.Craft.Position)); if (by is null) return false;
        var mid = by.Craft.Position; var side = ((from - mid).Normalized() + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .9f).Normalized(); at = mid + side * new Vector3(ShellWide, ShellWide * .62f, ShellWide);
        by.Side = by.Craft.Basis.Orthonormalized().Inverse() * side; by.Hit = 0; return true;
    }

    private void Fight(Snapshot v, Boat[] boats, bool fight, float delta)
    {
        var s = v.Systems[_system]; if (boats.Length == 0) return;
        if (fight)
        {
            foreach (var b in boats) if (b.Craft.Aim is null || GD.Randf() < delta * .4f) { var foes = boats.Where(o => v.Empires[b.Owner].Enemies.Contains(o.Owner)).ToArray(); if (foes.Length > 0) b.Craft.Aim = foes[GD.Randi() % foes.Length].Craft.Position; }
            if (GD.Randf() > delta * Mathf.Min(22, 4 + boats.Length) * Mathf.Min(1, _rate)) return; var from = boats[GD.Randi() % boats.Length]; var enemies = boats.Where(o => v.Empires[from.Owner].Enemies.Contains(o.Owner)).ToArray(); if (enemies.Length == 0) return; var to = enemies[GD.Randi() % enemies.Length];
            var hit = to.Craft.Position + new Vector3(GD.Randf() - .5f, GD.Randf() * .3f - .1f, GD.Randf() - .5f) * .6f; if (Stopped(v, boats, from.Craft.Position, to, out var skin)) { _shots.Add((from.Craft.Position, skin, (float)_time, Looks.Of(from.Owner))); Burst(skin, .28f, .4f, 1, Looks.Of(to.Owner).Lightened(.4f)); Sounded?.Invoke(Gun(from), from.Craft.Position); Sounded?.Invoke("space.skin", skin); return; }
            Sounded?.Invoke(Gun(from), from.Craft.Position); _shots.Add((from.Craft.Position, hit, (float)_time, Looks.Of(from.Owner))); if (GD.Randf() < .5f) Burst(hit, .5f, .5f, 1, Looks.Of(to.Owner)); else Burst(hit, .35f + .5f * GD.Randf(), .7f, 0, Colors.White);
        }
        else
        {
            var siege = boats.Where(b => s.SiegeBy == b.Owner).ToArray(); if (siege.Length == 0) { foreach (var b in boats) b.Craft.Aim = null; return; }
            var main = Main(v); if (main is null || GD.Randf() > delta * 5 * Mathf.Min(1, _rate)) return; var from = siege[GD.Randi() % siege.Length]; if (GD.Randf() < .5f && siege.FirstOrDefault(b => b.Type == 2) is not null) { var heavy = siege.Where(b => b.Type == 2).ToArray(); from = heavy[GD.Randi() % heavy.Length]; }
            var at = main.Root.Position; from.Craft.Aim = at; var hit = at + ((from.Craft.Position - at).Normalized() + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .8f).Normalized() * main.Radius; if (from.Type == 2) { if (_bolts.Count < 24) { _bolts.Add((from, from.Craft.Position, hit - at, (float)_time)); Sounded?.Invoke("space.throw", from.Craft.Position); } return; } // an aegis does not shoot at a world: it throws
            Sounded?.Invoke(Gun(from), from.Craft.Position); _shots.Add((from.Craft.Position, hit, (float)_time, Looks.Of(from.Owner))); Burst(hit, .5f, .9f, 0, Colors.White);
        }
    }

    private void Errands(Snapshot v, float delta, bool snap)
    {
        if (_thing is not null)
        {
            _grown = snap ? 1 : Mathf.Min(1, _grown + delta * .8f); float size = _look switch { "rift" => 3.2f, "signal" => 2.2f, _ => .62f } * (_beside is null ? 1 : .62f); _thing.Position = Place(); _thing.Rotation = new Vector3(.25f * Mathf.Sin((float)_time * .21f), (float)_time * .12f, .18f * Mathf.Sin((float)_time * .17f)); _thing.Scale = Vector3.One * size * Mathf.Max(.01f, Mathf.SmoothStep(0, 1, _grown));
        }
        if (_scout is not null)
        {
            if ((bool)_scout.GetMeta("claim")) _scout.Position = new Vector3(8.5f, 1.5f, 8.5f);
            else
            {
                float t = (float)_time * .11f; bool study = _visits || _thing is not null; var spot = _visits && _dwelling is not null ? Residence() : study ? Place() : Vector3.Zero; var at = study ? spot + new Vector3(Mathf.Cos(t * 4), .3f, Mathf.Sin(t * 4)) * (_visits ? 4.2f : 2.9f) : _known && _globes.Count > 0 ? _globes[(int)t % _globes.Count].Root.Position + new Vector3(Mathf.Cos(t * 6), .35f, Mathf.Sin(t * 6)) * (_globes[(int)t % _globes.Count].Radius + 2.4f) : new Vector3(Mathf.Cos(t * 1.2f), .12f, Mathf.Sin(t * 1.2f)) * 17;
                var target = study ? spot : _known && _globes.Count > 0 ? _globes[(int)t % _globes.Count].Root.Position : at * 1.7f + new Vector3(Mathf.Sin(t * 9), Mathf.Cos(t * 7), 0) * 3; var before = _scout.Position; _scout.Position = snap ? at : _scout.Position.Lerp(at, 1 - Mathf.Exp(-1.2f * delta)); var way = _scout.Position - before; if (way.LengthSquared() > 1e-7f) Face(_scout, way, delta * 2); _scout.Thrust = .6f;
                if (_beam is not null) { var to = target - _scout.Position; float l = to.Length(); if (l > .1f) _beam.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Down, to / l)).Scaled(Vector3.One) * Basis.FromScale(new Vector3(l * .2f, l, l * .2f)), _scout.Position + to / 2); }
            }
        }
        if (_settler is not null && _globes.FirstOrDefault(g => g.Planet == (int)_settler.GetMeta("planet")) is { } home)
        {
            float t = (float)_settler.GetMeta("way"); var from = _gates.Count > 0 ? _gates[0].Way * Edge : Vector3.Back * Edge; var at = from.Lerp(home.Root.Position + Vector3.Up * (home.Radius + .8f), Mathf.SmoothStep(0, 1, t)) + Vector3.Up * 4 * Mathf.Sin(t * Mathf.Pi);
            var before = _settler.Position; _settler.Position = snap || before == Vector3.Zero ? at : before.Lerp(at, 1 - Mathf.Exp(-2 * delta)); Face(_settler, home.Root.Position - _settler.Position, delta * 2);
        }
    }

    private void Draw()
    {
        _shots.RemoveAll(x => _time - x.Born > .28); _bursts.RemoveAll(x => _time - x.Born > x.Life); var m = _beams.Multimesh; int n = Math.Min(96, _shots.Count);
        for (int i = 0; i < n; i++) { var x = _shots[i]; var to = x.B - x.A; float l = Mathf.Max(.01f, to.Length()), w = .012f; m.SetInstanceTransform(i, new Transform3D(new Basis(new Quaternion(Vector3.Up, to / l)) * Basis.FromScale(new Vector3(w, l, w)), (x.A + x.B) / 2)); m.SetInstanceColor(i, x.C); m.SetInstanceCustomData(i, new Color(1 - (float)(_time - x.Born) / .28f, 0, 0, 0)); }
        const float Fall = 1.5f; var main = _bolts.Count > 0 && _view is { } v ? Main(v) : null; if (main is null) _bolts.Clear();
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            var x = _bolts[i]; float t = (float)(_time - x.Born) / Fall; var end = main!.Root.Position + x.Off; if (t >= 1) { Burst(end, 1.15f, 1.3f, 0, Colors.White); Sounded?.Invoke("space.land", end); _bolts.RemoveAt(i); continue; } if (n >= 96) continue;
            Vector3 Way(float k) => x.Start.Lerp(end, k * k) + (x.Off.Normalized() + Vector3.Up * .5f) * 1.5f * Mathf.Sin(k * Mathf.Pi); Vector3 a = Way(Mathf.Max(0, t - .07f)), b = Way(t), to = b - a; float l = to.Length(); if (l < .01f) continue; // only just thrown
            m.SetInstanceTransform(n, new Transform3D(new Basis(new Quaternion(Vector3.Up, to / l)) * Basis.FromScale(new Vector3(.016f, l, .016f)), (a + b) / 2)); m.SetInstanceColor(n, new Color(1, .30f, .06f)); m.SetInstanceCustomData(n++, new Color(.75f, 0, 0, 0)); if (_bursts.Count < 80 && GD.Randf() < .5f) Burst(a, .10f + .08f * GD.Randf(), .45f, 0, Colors.White); // it leaves sparks behind
        }
        m.VisibleInstanceCount = n; m = _shells.Multimesh; n = 0;
        foreach (var b in _boats.Values.Where(b => b.Shell > 0))
        {
            if (n >= 48) break; float s = Mathf.SmoothStep(0, 1, b.Shell) * ShellWide; m.SetInstanceTransform(n, new Transform3D(b.Craft.Basis.Orthonormalized() * Basis.FromScale(new Vector3(s, s * .62f, s)), b.Craft.Position));
            m.SetInstanceColor(n, new Color(Looks.Of(b.Owner), b.Shell)); m.SetInstanceCustomData(n++, new Color(b.Side.X, b.Side.Y, b.Side.Z, b.Hit));
        }
        m.VisibleInstanceCount = n; m = _flashes.Multimesh; n = Math.Min(96, _bursts.Count);
        for (int i = 0; i < n; i++) { var x = _bursts[i]; m.SetInstanceTransform(i, new Transform3D(Basis.FromScale(Vector3.One * x.Size), x.At)); m.SetInstanceColor(i, x.C); m.SetInstanceCustomData(i, new Color((float)(_time - x.Born) / x.Life, x.Born % 1, x.Kind, 0)); }
        m.VisibleInstanceCount = n;
    }
}
