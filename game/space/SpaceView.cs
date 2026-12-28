using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>
/// The part of the screen where space is: camera, mouse and names. The scene itself fills the whole window, behind the panels, and its middle is the middle of this control.
/// It knows nothing about the rules.
/// </summary>
public partial class SpaceView : Control
{
    public Snapshot? View;
    public int Selected = -1;
    public readonly HashSet<int> Chosen = []; // fleets of the player
    public event Action<int>? Picked;
    /// <summary>A click on fleets of the player; true adds them to the ones already chosen.</summary>
    public event Action<int[], bool>? FleetPicked;
    /// <summary>A right click on a system.</summary>
    public event Action<int>? Ordered;
    /// <summary>The camera went into a system, or out of it (-1).</summary>
    public event Action<int>? Entered;
    /// <summary>The system the camera is in, or -1 on the map of the galaxy.</summary>
    public int Inside { get; private set; } = -1;
    /// <summary>No soft movements: for the self-check.</summary>
    public bool Instant;
    /// <summary>The current speed of the clock; space calms down when the game is paused.</summary>
    public int Speed;
    /// <summary>Names and numbers over space; the title screen has none.</summary>
    public bool Names;
    /// <summary>Whether names are written over space. The self-check hides them to see what space says by itself.</summary>
    public bool Written = true;
    /// <summary>The scene shows the game of the snapshot, and not the one before.</summary>
    public bool Knows => _game >= 0 && _game == View?.Game;
    public bool Settled => _game >= 0 && _game == View?.Game && _baker.Idle;
    private bool _admire; private int _then = -1;
    /// <summary>After going into the system, the camera goes on to this world.</summary>
    public void Then(int planet) { if (_next >= 0) _then = planet; else Follow(planet); }

    private sealed class Rig { public Vector3 Target; public float Yaw, Pitch, Distance; public Rig Copy() => (Rig)MemberwiseClone(); }
    private Rig _now = new(), _want = new(), _galaxy = new(); private int _game = -1, _hover = -1, _next = -2, _follow = -1, _escort = -1; private float _fade; private bool _drag, _turn; private float _dragged; private double _still;
    private Node3D _world = null!; private Camera3D _camera = null!; private GalaxyStage _stars = null!; private SystemStage _near = null!; private Baker _baker = null!; private readonly Content _content; private ShaderMaterial _sky = null!; private ColorRect _veil = null!;
    private const float Fov = 42; private Font _font = null!;

    public SpaceView(Content content) { _content = content; MouseFilter = MouseFilterEnum.Stop; }
    public Baker Painter => _baker;
    public SystemStage Near => _near;
    public GalaxyStage Far => _stars;

    public override void _Ready()
    {
        _font = GetThemeDefaultFont(); ClipContents = false; FocusMode = FocusModeEnum.None; AddChild(_world = new Node3D()); _world.AddChild(_baker = new Baker());
        _sky = Art.Shade("sky"); var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _sky, RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Incremental }, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.30f, .42f, .66f), AmbientLightEnergy = .55f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.2f, GlowEnabled = true, GlowIntensity = .5f, GlowBloom = .02f, GlowHdrThreshold = 1.05f,
        };
        _world.AddChild(new WorldEnvironment { Environment = env }); _world.AddChild(Twinkles()); _world.AddChild(_camera = new Camera3D { Current = true, Far = 1500 }); _world.AddChild(_stars = new GalaxyStage(_content, _baker)); _world.AddChild(_near = new SystemStage(_content, _baker) { Visible = false }); _near.Sounded += Pass;
        var under = new CanvasLayer { Layer = -1 }; AddChild(under); under.AddChild(_veil = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore, Visible = false });
        MouseExited += () => _hover = -1;
    }

    /// <summary>The far stars. They are points and not part of the sky, because working them out for every pixel took 8 ms on a small graphics card.</summary>
    private static MultiMeshInstance3D Twinkles()
    {
        const int All = 6000; var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One * 2 }, InstanceCount = All };
        for (int i = 0; i < All; i++)
        {
            float y = Looks.Roll(77, i, 1) * 2 - 1, a = Looks.Roll(77, i, 2) * Mathf.Tau, r = Mathf.Sqrt(1 - y * y), bright = Mathf.Pow(Looks.Roll(77, i, 3), 6), warm = Looks.Roll(77, i, 4);
            m.SetInstanceTransform(i, new Transform3D(Basis.Identity, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r))); m.SetInstanceColor(i, new Color(1, .72f, .5f).Lerp(new Color(.65f, .8f, 1), warm)); m.SetInstanceCustomData(i, new Color(bright, Looks.Roll(77, i, 5), 0, 0));
        }
        return new MultiMeshInstance3D { Multimesh = m, MaterialOverride = Art.Shade("twinkle"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(Vector3.One * -8000, Vector3.One * 16000) };
    }

    // ---- going around --------------------------------------------------------------------------------------------------------

    private float Tan => Mathf.Tan(Mathf.DegToRad(Fov / 2));
    private float FitGalaxy => GalaxyStage.Radius * 1.18f / (Tan * Mathf.Min(1f, Mathf.Min(Size.X, Size.Y * 1.2f) / Mathf.Max(1, GetViewportRect().Size.Y)));

    /// <summary>A sound near the camera: its name, from the left (-1) to the right (1), and how loud. Far away or behind it is faint.</summary>
    public event Action<string, float, float>? Sounded;
    private void Pass(string cue, Vector3 at) { if (Inside < 0 || Speed == 0) return; /* who stops the clock wants to think */ var p = Screen(at); bool seen = new Rect2(Vector2.Zero, Size).HasPoint(p); Sounded?.Invoke(cue, p.X < -9000 ? 0 : Mathf.Clamp(p.X / Mathf.Max(1, Size.X) * 2 - 1, -1, 1), Mathf.Clamp(34 / Mathf.Max(1, _camera.Position.DistanceTo(at)), .10f, 1) * (seen ? 1 : .45f)); }

    public void ResetView() { _want = new Rig { Pitch = 1.02f, Distance = FitGalaxy, Target = new Vector3(0, 0, 9) }; Snap(); }
    private void Snap() => _now = _want.Copy();

    /// <summary>Shows a system in the middle of the map of the galaxy.</summary>
    public void Centre(int system) { if (Inside >= 0) Leave(); (Inside >= 0 ? _galaxy : _want).Target = Flat(_stars.At(system)); if (Instant) Snap(); }
    private static Vector3 Flat(Vector3 p) => new(p.X, 0, p.Z);

    public void Enter(int system) { if (system < 0) return; if (system == Inside) { _next = -2; return; } if (Inside < 0) { _galaxy = _want.Copy(); _want.Target = _stars.At(system); _want.Distance = _stars.Unit * 1.1f; } _next = system; if (Instant) Switch(); }
    public void Leave() { if (Inside < 0) { if (_next >= 0) { _next = -2; _want = _galaxy.Copy(); } return; } _next = -1; _want.Distance *= 1.5f; if (Instant) Switch(); }

    private void Switch()
    {
        int to = _next; _next = -2; _follow = _escort = -1; if (to == Inside || View is null) return; Inside = to; _stars.Visible = to < 0; _near.Visible = to >= 0; _hover = -1;
        if (to >= 0) { _near.Open(View, to); _want = new Rig { Pitch = .46f, Yaw = _now.Yaw + .35f, Distance = Mathf.Clamp(_near.Edge * 1.9f, 80, 230) }; _now = _want.Copy(); _now.Distance *= 1.45f; _now.Pitch += .25f; }
        else { _want = _galaxy.Copy(); _now = _want.Copy(); _now.Distance *= .6f; }
        if (_admire && to >= 0 && _near.Main(View) is { } main) { Follow(main.Planet); _want.Distance = main.Radius * 6.2f; _want.Pitch = .16f; } _admire = false; if (_then >= 0) { Follow(_then); _then = -1; } if (_wings) { _wings = false; if (to >= 0) FollowSwarm(); } if (_moor) { _moor = false; if (to >= 0) FollowAnchor(); } if (_grave) { _grave = false; if (to >= 0) FollowGraves(); } if (_lodge) { _lodge = false; if (to >= 0) FollowDweller(); } if (_visit) { _visit = false; if (to >= 0) FollowFind(); } if (_call) { _call = false; if (to >= 0) FollowHall(); } if (_meet) { _meet = false; if (to >= 0) FollowMoot(); } if (Instant) Snap(); Entered?.Invoke(to);
        if (to >= 0 && _follow == -1 && _escort < 0 && _near.BattleAt is not null) { FollowBattle(); if (Instant) Snap(); } // whoever goes where there is a battle goes to see it
    }

    /// <summary>The camera follows a world.</summary>
    public void Follow(int planet) { if (Inside < 0) return; _follow = planet; _escort = -1; if (_near.Globes.FirstOrDefault(g => g.Planet == planet) is { } g) { _want.Distance = g.Radius * 7.5f; _want.Pitch = Mathf.Min(_want.Pitch, .35f); Sunny(_near.At(g)); } }

    /// <summary>The camera goes to what was found in a system.</summary>
    public void VisitFind(int system) { if (Inside == system) FollowFind(); else { _visit = true; Enter(system); } }
    private void FollowFind() { if (_near.Thing is not { } at) return; _follow = Found; _escort = -1; _want.Distance = 11; _want.Pitch = .28f; Sunny(at); }
    /// <summary>The camera goes to the nest of the duskwings, near enough to see them drink.</summary>
    public void VisitSwarm(int system) { if (Inside == system) FollowSwarm(); else { _wings = true; Enter(system); } }
    private void FollowSwarm() { _follow = _escort = -1; _want.Distance = 44; _want.Pitch = .20f; } private bool _wings;
    /// <summary>The camera goes to the hall of the Moot.</summary>
    public void VisitMoot(int system) { if (Inside == system) FollowMoot(); else { _meet = true; Enter(system); } }
    private void FollowMoot() { if (_near.AssemblyAt is not { } at) return; _follow = Assembly; _escort = -1; _want.Distance = 13; _want.Pitch = .34f; Sunny(at); } private bool _meet; private const int Assembly = -5;
    /// <summary>The camera goes to a battle and sees both lines from the side, the first camp on the left.</summary>
    public void VisitBattle(int system) { if (Inside == system) FollowBattle(); else Enter(system); }
    private void FollowBattle() { if (_near.BattleAt is null) return; _follow = Clash; _escort = -1; _want.Distance = Mathf.Clamp(8.4f * GetViewportRect().Size.Y / (Tan * Mathf.Max(1, Size.X)), 14, 27); _want.Pitch = .13f; var side = _near.BattleSide; float to = Mathf.Atan2(side.X, side.Z) + .16f; _want.Yaw = _now.Yaw + Mathf.AngleDifference(_now.Yaw, to); }
    private const int Clash = -8;
    /// <summary>The camera goes to whoever lives in a system.</summary>
    /// <summary>Goes to the wrecks of a system.</summary>
    public void VisitGraves(int system) { if (Inside == system) FollowGraves(); else { _grave = true; Enter(system); } }
    private void FollowGraves() { if (_near.GravesAt is not { } at) return; _follow = Grave; _escort = -1; _want.Distance = 12; _want.Pitch = .20f; Sunny(at); } private bool _grave; private const int Grave = -7;
    public void VisitDweller(int system) { if (Inside == system) FollowDweller(); else { _lodge = true; Enter(system); } }
    private void FollowDweller() { if (_near.DwellerAt is not { } at) return; _follow = Lodge; _escort = -1; _want.Distance = 10; _want.Pitch = .24f; Sunny(at); } private bool _lodge; private const int Lodge = -6;
    private const int Found = -3, Hall = -4; private bool _visit, _call;
    /// <summary>The camera goes to the hall of a region.</summary>
    public void VisitHall(int system) { if (Inside == system) FollowHall(); else { _call = true; Enter(system); } }
    private void FollowHall() { if (_near.HallAt is not { } at) return; _follow = Hall; _escort = -1; _want.Distance = 6.5f; _want.Pitch = .42f; Sunny(at); }

    /// <summary>A slow look at the main world, for the title.</summary>
    public void Admire() => _admire = true;

    /// <summary>Turns the camera to the side where it is day.</summary>
    private void Sunny(Vector3 at) { float to = Mathf.Atan2(-at.X, -at.Z) + .95f; _want.Yaw = _now.Yaw + Mathf.AngleDifference(_now.Yaw, to); }

    /// <summary>Turns the camera around what it looks at.</summary>
    public void Turn(float angle) => _want.Yaw += angle;
    public void Closer(float times) => _want.Distance /= times;
    /// <summary>The camera goes near the ships, or the main world if there are none.</summary>
    public void Approach() { if (Inside >= 0 && _near.BattleAt is not null) { FollowBattle(); return; } if (Inside >= 0 && View is not null && _near.Main(View) is { } g) { _escort = _near.Navies.Select(n => n.Owner).DefaultIfEmpty(-1).First(); _follow = _escort < 0 ? g.Planet : -1; _want.Distance = 13; _want.Pitch = .30f; Sunny(_near.At(g)); } }

    // ---- where things are ----------------------------------------------------------------------------------------------------

    private Vector2 Screen(Vector3 p) => _camera.IsPositionBehind(p) ? new Vector2(-9999, -9999) : _camera.UnprojectPosition(p) - GlobalPosition;
    /// <summary>Where a system is on the map, in local pixels.</summary>
    public Vector2 PositionOf(int system) => Screen(_stars.At(system));
    public Vector2 PositionOf(SystemStage.Globe g) => Screen(_near.At(g));
    /// <summary>The world that the camera follows, or -1.</summary>
    public int Following => _follow;
    public Vector2 PositionOf(Vector3 inSpace) => Screen(inSpace);
    public Vector2 PositionOf(FleetView f) => Screen(_stars.At(f));

    /// <summary>The point of the plane of the galaxy under a pixel.</summary>
    private Vector3 Ground(Vector2 p)
    {
        var view = GetViewportRect().Size; var q = (p - Size / 2) / view.Y * 2 * Tan; var way = _camera.GlobalBasis * new Vector3(q.X, -q.Y, -1); var from = _camera.GlobalPosition; if (way.Y > -.02f) way.Y = -.02f; return from - way * (from.Y / way.Y);
    }

    private int Nearest(Vector2 p)
    {
        if (View is null) return -1; int best = -1; float d = 26;
        if (Inside >= 0) { foreach (var (s, at) in _near.Gates) if (Screen(at).DistanceTo(p) is var x && x < d) { d = x; best = s; } return best; }
        for (int i = 0; i < View.Systems.Length; i++) if (PositionOf(i).DistanceTo(p) is var x && x < d) { d = x; best = i; }
        return best;
    }

    private int NearestWorld(Vector2 p) { int best = -1; float d = float.MaxValue; foreach (var g in _near.Globes) { var c = Screen(_near.At(g)); float r = Mathf.Max(20, g.Radius / Tan / Mathf.Max(1, _camera.GlobalPosition.DistanceTo(_near.At(g))) * GetViewportRect().Size.Y / 2 * 1.15f), x = c.DistanceTo(p); if (x < r && x < d) { d = x; best = g.Planet; } } return best; }

    // ---- mouse ---------------------------------------------------------------------------------------------------------------

    public override void _GuiInput(InputEvent e)
    {
        if (View is null || _next != -2) return;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } w: Zoom(w.ButtonIndex == MouseButton.WheelUp, w.Position); AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                if (b.DoubleClick && Inside < 0 && Nearest(b.Position) is var into && into >= 0) { _drag = false; Picked?.Invoke(into); Enter(into); }
                else if (b.Pressed) { _drag = true; _dragged = 0; } else { bool was = _drag; _drag = false; if (was && _dragged < 6) Click(b.Position, b.ShiftPressed); }
                AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } b: _turn = b.Pressed; AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } b: if (Nearest(b.Position) is var to && to >= 0) Ordered?.Invoke(to); AcceptEvent(); break;
            case InputEventMouseMotion m:
                if (_turn || (_drag && Inside >= 0)) { _dragged += m.Relative.Length(); if (_turn || _dragged >= 6) { _want.Yaw -= m.Relative.X * .005f; _want.Pitch = Mathf.Clamp(_want.Pitch + m.Relative.Y * .004f, Inside >= 0 ? -.25f : .35f, 1.5f); _still = 0; } }
                else if (_drag) { _dragged += m.Relative.Length(); var move = Ground(m.Position - m.Relative) - Ground(m.Position); _want.Target += move; _now.Target += move; Bound(); }
                else _hover = Nearest(m.Position);
                break;
        }
    }

    private void Bound() { if (_want.Target.Length() > GalaxyStage.Radius * 1.15f) _want.Target = _want.Target.Normalized() * GalaxyStage.Radius * 1.15f; }

    private void Zoom(bool closer, Vector2 at)
    {
        float k = closer ? 1 / 1.18f : 1.18f;
        if (Inside >= 0) { _want.Distance = Mathf.Max(_follow != -1 || _escort >= 0 ? 3.2f : 12, _want.Distance * k); if (_want.Distance > _near.Edge * 3.1f) Leave(); return; }
        float next = Mathf.Min(_want.Distance * k, FitGalaxy * 1.35f); if (closer) { var p = Ground(at); _want.Target = p + (_want.Target - p) * (next / _want.Distance); Bound(); } _want.Distance = next;
        if (closer && next < _stars.Unit * 1.7f) { _want.Distance = _stars.Unit * 1.7f; int s = Nearest(at) is var n && n >= 0 ? n : Enumerable.Range(0, View!.Systems.Length).MinBy(i => _stars.At(i).DistanceSquaredTo(_want.Target)); Picked?.Invoke(s); Enter(s); } // close enough to go in
    }

    private void Click(Vector2 p, bool add)
    {
        var v = View!;
        if (Inside >= 0)
        {
            if (_near.Navies.Any(n => n.Owner == v.Human && Screen(n.At).DistanceTo(p) < 34)) { FleetPicked?.Invoke([.. v.Fleets.Where(f => f.Owner == v.Human && f.From == Inside).Select(f => f.Id)], add); return; }
            int gate = Nearest(p); if (gate >= 0) { Picked?.Invoke(gate); Enter(gate); return; }
            int world = NearestWorld(p); if (world >= 0) Follow(world); else _follow = _escort = -1; return;
        }
        var mine = _stars.Fleets.Where(f => f.Owner == v.Human && Screen(f.At).DistanceTo(p) < 13).OrderBy(f => Screen(f.At).DistanceTo(p)).FirstOrDefault().Fleets;
        if (mine is not null && Nearest(p) is var s && (s < 0 || PositionOf(s).DistanceTo(p) > 7)) FleetPicked?.Invoke(mine, add); else Picked?.Invoke(Nearest(p));
    }

    // ---- every frame ---------------------------------------------------------------------------------------------------------

    public override void _Process(double delta)
    {
        if (View is not { } v) return; float dt = (float)Math.Min(delta, .1), real = (float)Math.Min(delta, .5);
        if (v.Game != _game)
        {
            _game = v.Game; _next = -2; if (Inside >= 0) { Inside = -1; _near.Visible = false; _stars.Visible = true; Entered?.Invoke(-1); } _stars.Show(v); ResetView(); _fade = 1;
            var r = new Vector3(Looks.Roll(v.Seed, 1), Looks.Roll(v.Seed, 2), Looks.Roll(v.Seed, 3)); float hue = r.X; var a = Color.FromHsv(.56f + .16f * hue, .6f, .36f); var b = Color.FromHsv((.80f + .3f * r.Y) % 1, .55f, .32f);
            _baker.Paint(Art.Shade("sky_bake", ("seed", r * 30), ("one", new Vector3(a.R, a.G, a.B)), ("two", new Vector3(b.R, b.G, b.B))), new Vector2I(2048, 1024), t => _sky.SetShaderParameter("nebula", t), keep: true); _sky.SetShaderParameter("strength", .5f);
        }
        if (Inside < 0) _stars.Show(v); else _near.Show(v);
        if (_next != -2) { _fade = Mathf.Min(1, _fade + real * 3.4f); if (_fade >= 1) Switch(); } else _fade = Mathf.Max(0, _fade - real * 1.8f);
        var view = GetViewportRect().Size; _veil.Size = view; _veil.Position = Vector2.Zero; _veil.Color = new Color(0, 0, 0, _fade); _veil.Visible = _fade > 0;
        _still += dt; if (_still > 5 && !Instant && Inside >= 0) _want.Yaw += dt * .012f; // space drifts by when nobody touches it
        if (Inside >= 0 && _next == -2) _want.Target = _follow == Clash ? _near.BattleAt ?? _want.Target : _follow == Grave ? _near.GravesAt ?? Vector3.Zero : _follow == Lodge ? _near.DwellerAt ?? Vector3.Zero : _follow == Moored ? _near.AnchorAt ?? Vector3.Zero : _follow == Assembly ? _near.AssemblyAt ?? Vector3.Zero : _follow == Hall ? _near.HallAt ?? Vector3.Zero : _follow == Found ? _near.Thing ?? Vector3.Zero : _near.Globes.FirstOrDefault(g => g.Planet == _follow) is { } g ? _near.At(g) : _escort >= 0 && _near.Navies.Any() ? _near.Navies.Aggregate(Vector3.Zero, (a, n) => a + n.At) / _near.Navies.Count() : Vector3.Zero;
        float s = Instant ? 1 : 1 - Mathf.Exp(-6 * dt); _now.Target = _now.Target.Lerp(_want.Target, s); _now.Yaw = Mathf.Lerp(_now.Yaw, _want.Yaw, s); _now.Pitch = Mathf.Lerp(_now.Pitch, _want.Pitch, s); _now.Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_now.Distance), Mathf.Log(_want.Distance), s));
        var way = new Vector3(Mathf.Sin(_now.Yaw) * Mathf.Cos(_now.Pitch), Mathf.Sin(_now.Pitch), Mathf.Cos(_now.Yaw) * Mathf.Cos(_now.Pitch)); _camera.LookAtFromPosition(_now.Target + way * _now.Distance, _now.Target, Mathf.Abs(_now.Pitch) > 1.55f ? Vector3.Forward : Vector3.Up);
        float near = Inside >= 0 ? .15f : .5f, tall = 2 * near * Tan; var middle = Names ? GlobalPosition + Size / 2 : view * new Vector2(view.X < 1250 ? .5f : .70f, .5f); var off = (middle - view / 2) / view.Y * tall; _camera.SetFrustum(tall, new Vector2(-off.X, off.Y), near, 1500);
        _stars.Speed = Speed; if (Inside < 0) _stars.Animate(dt, Selected, _hover, Chosen, Instant); else _near.Animate(dt, Speed, Instant); QueueRedraw();
    }

    public override void _Draw()
    {
        if (View is not { } v || _fade > .6f || !Names || !Written) return;
        if (Inside >= 0) { DrawNear(v); return; }
        var chosen = v.Fleets.Where(f => Chosen.Contains(f.Id)).ToArray();
        foreach (var f in chosen.Take(40)) { var from = PositionOf(f); foreach (int next in f.Path) { var to = PositionOf(next); DrawDashedLine(from, to, new Color(1, 1, 1, .7f), 1.8f, 7); from = to; } }
        foreach (var f in _stars.Fleets) if (f.Size >= 12) Label(Screen(f.At) + new Vector2(12, -6), f.Size.ToString(System.Globalization.CultureInfo.InvariantCulture), 12, Looks.Of(f.Owner).Lightened(.35f));
        foreach (var b in v.Battles)
        {
            // A small tug of war over the star: who has more of it is winning
            var p = (PositionOf(b.System) + new Vector2(-26, -34)).Round(); float cut = 52 * Mathf.Clamp(b.Might(0) / 100f, .06f, .94f); DrawRect(new Rect2(p - Vector2.One * 2, 56, 10), new Color(.02f, .03f, .06f, .9f)); DrawRect(new Rect2(p, cut, 6), Looks.Of(b.Sides[0].Empire)); DrawRect(new Rect2(p + new Vector2(cut, 0), 52 - cut, 6), Looks.Of(b.Sides[^1].Empire)); DrawRect(new Rect2(p + new Vector2(cut - 1, -3), 2, 12), Colors.White);
        }
        bool all = _now.Distance < _stars.Unit * 7; if (v.Swarm is { Stage: not Space4X.Sim.SwarmStage.Over } swarm) Label(PositionOf(swarm.Nest) + new Vector2(0, -30), Texts.Get("swarm.nest"), 13, new Color("c9b6ff"), true);
        foreach (var d in v.Dwellers) if (d is { Known: true, Stage: Space4X.Sim.Dwelling.Free }) Label(PositionOf(d.System) + new Vector2(0, -26), DwellerTexts.Name(d), 12, Main.Ink(DwellerTexts.Kind(d)), true);
        foreach (var (id, at) in _stars.Raids) if (v.Dwellers[id].Raid is { Homeward: false }) Label(Screen(at) + new Vector2(0, -16), Texts.Get("dw.raid.label"), 13, Main.Ink(Space4X.Sim.DwellerKind.Raiders), true);
        foreach (var e in v.Empires)
        {
            if (e.Work.Open) Label(Screen(_stars.At(e.Work.At) + Vector3.Forward * _stars.Unit * .62f), Texts.Get("warn.open", Texts.Empire(v, e.Id), WorkTexts.Years(e.Work.OpenDays)), 15, new Color("8fd8ff"), true);
            if (e.Reign > 0 && v.Winner < 0) Label(Screen(_stars.At(e.Capital) + new Vector3(0, .8f, -.42f) * _stars.Unit), Texts.Get("crown.label", WorkTexts.Years(_content.Rules.HoldDays - e.Reign)), 14, Skin.Gold, true);
        }
        if (v.Moot is { Seat: >= 0, Stage: not Space4X.Sim.MootStage.Closed } moot) Label(PositionOf(moot.Seat) + new Vector2(0, -58), Texts.Get("moot"), 14, Skin.Gold, true);
        for (int i = 0; i < v.Systems.Length; i++)
        {
            int o = v.Systems[i].Owner; bool capital = o >= 0 && v.Empires[o].Capital == i; var voice = o >= 0 && o == v.Human ? v.Empires[o].Regions.FirstOrDefault(r => r.Seat == i && r.Systems.Length > 1) : null; if (!capital && voice is null && !all && i != Selected && i != _hover) continue; var p = PositionOf(i); if (p.X < -50 || p.X > Size.X + 50 || p.Y < -50 || p.Y > Size.Y + 50) continue;
            float down = _stars.Unit * .5f / Tan / _now.Distance * GetViewportRect().Size.Y / 2 * .30f; string name = Texts.SystemName(v.Seed, i); Label(p + new Vector2(0, down + 14), capital ? $"{Looks.Mark(o)} {name}" : name, capital ? 15 : 13, capital ? Colors.White : new Color("c3cbdd"), true);
            if (voice is not null) Label(p + new Vector2(0, down + 30), $"{voice.Tension} %", 13, Main.Heat(voice.Tension), true);
        }
    }

    private static readonly string[] Roman = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"];
    public static string WorldName(Snapshot v, int planet) { var p = v.Planets[planet]; int i = Array.IndexOf(v.Systems[p.System].Planets, planet); return $"{Texts.SystemName(v.Seed, p.System)} {Roman[Math.Min(i, 11)]}"; }

    private void DrawNear(Snapshot v)
    {
        foreach (var g in _near.Globes)
        {
            var at = _near.At(g); var p = Screen(at); float r = g.Radius / Tan / Mathf.Max(1, _camera.GlobalPosition.DistanceTo(at)) * GetViewportRect().Size.Y / 2; if (r > Size.Y * .4f) continue; var w = v.Planets[g.Planet]; int o = v.Systems[Inside].Owner;
            Label(p + new Vector2(0, r + 18), WorldName(v, g.Planet), 14, w.Colony >= 0 ? Looks.Of(o).Lightened(.4f) : new Color("aab4ca"), true); if (w.Colony >= 0) Label(p + new Vector2(0, r + 34), Texts.Short(v.Colonies[w.Colony].Population), 12, new Color("98a2ba"), true);
        }
        if (_near.Thing is { } thing) Label(Screen(thing) + new Vector2(0, 40), _near.ThingName is { } id ? Texts.Get("find." + id) : Texts.Get("signal"), 14, Skin.Gold, true);
        if (_near.DwellerAt is { } home && _near.DwellerHere < v.Dwellers.Length) Label(Screen(home) + new Vector2(0, 16 + 2.4f / Tan / _camera.GlobalPosition.DistanceTo(home) * GetViewportRect().Size.Y / 2), DwellerTexts.Name(v.Dwellers[_near.DwellerHere]), 15, Main.Ink(DwellerTexts.Kind(v.Dwellers[_near.DwellerHere])), true);
        if (_near.RogueMiddle is { } band && v.Dwellers.Any(d => d.Raid is { } r && (r.At == Inside || r.To == Inside))) Label(Screen(band) + new Vector2(0, -28), Texts.Get("dw.raid.label"), 14, Main.Ink(Space4X.Sim.DwellerKind.Raiders), true);
        if (_near.HallAt is { } hall) Label(Screen(hall) + new Vector2(0, 14 + .5f * 2 / Tan / _camera.GlobalPosition.DistanceTo(hall) * GetViewportRect().Size.Y / 2), Texts.Get("region", Texts.SystemName(v.Seed, Inside)), 13, Skin.Gold, true);
        if (_near.AssemblyAt is { } moot) Label(Screen(moot) + new Vector2(0, 16 + 2.6f / Tan / _camera.GlobalPosition.DistanceTo(moot) * GetViewportRect().Size.Y / 2), Texts.Get("moot"), 15, Skin.Gold, true);
        if (_near.HasRing && v.Empires.FirstOrDefault(e => e.Work.At == Inside) is { } maker) Label(Screen(new Vector3(Mathf.Sin(_now.Yaw), 0, Mathf.Cos(_now.Yaw)) * Halo.Radius) + new Vector2(0, 14 + 1.9f / Tan / _now.Distance * GetViewportRect().Size.Y / 2), Texts.Get("work.label", maker.Work.Stage, _content.Rules.WorkStages), 15, Looks.Of(maker.Id).Lightened(.45f), true);
        if (_near.AnchorAt is { } tie) Label(Screen(tie) + new Vector2(0, 18 + 2.3f / Tan / _camera.GlobalPosition.DistanceTo(tie) * GetViewportRect().Size.Y / 2), Texts.Get("work.anchor.label"), 14, Skin.Gold, true);
        foreach (var (s, at) in _near.Gates) Label(Screen(at) + new Vector2(0, 26), "→ " + Texts.SystemName(v.Seed, s), s == _hover ? 14 : 12, Looks.Of(v.Systems[s].Owner).Lightened(s == _hover ? .6f : .25f), true);
        if (v.Swarm is { } swarm && _near.SwarmMiddle is { } moths) Label(_near.HasNest ? Screen(new Vector3(0, -15, 0)) : Screen(moths) + new Vector2(0, 40), Texts.Get(_near.HasNest ? "swarm.nest" : "swarm.flock"), 14, new Color("c9b6ff"), true);
        foreach (var (at, owner) in _near.Navies) Label(Screen(at) + new Vector2(0, -26), $"{Looks.Mark(owner)} {v.Fleets.Where(f => f.Owner == owner && (f.From == Inside || f.To == Inside)).Sum(f => f.Size)}", 13, Looks.Of(owner).Lightened(.35f), true);
    }

    private void Label(Vector2 p, string text, int size, Color color, bool centred = false)
    {
        if (centred) p.X -= _font.GetStringSize(text, fontSize: size).X / 2; p = p.Round(); DrawStringOutline(_font, p, text, fontSize: size, size: 5, modulate: new Color(.02f, .03f, .06f, .8f)); DrawString(_font, p, text, fontSize: size, modulate: color);
    }
}
