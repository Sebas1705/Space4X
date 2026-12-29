using System;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>A panel of glass with space behind it.</summary>
public partial class Glass : PanelContainer
{
    private readonly ShaderMaterial _m = Art.Shade("glass", ("seed", GD.Randf()));

    public Glass(Control inside, int margin, Color? accent = null, float dark = .80f, float radius = 12, Color? body = null)
    {
        var box = new StyleBoxEmpty(); box.SetContentMarginAll(margin); AddThemeStyleboxOverride("panel", box); Material = _m; AddChild(inside); _m.SetShaderParameter("dark", dark); _m.SetShaderParameter("radius", radius);
        _own = accent is not null; if (accent is { } a) _m.SetShaderParameter("accent", a); if (body is { } b) _m.SetShaderParameter("body", b); Resized += QueueRedraw;
    }

    private bool _own;
    public override void _EnterTree() { Skin.Changed += Dress; Dress(); }
    public override void _ExitTree() => Skin.Changed -= Dress;
    private void Dress() { _m.SetShaderParameter("motif", Skin.Species); if (!_own) _m.SetShaderParameter("accent", Skin.Accent); }

    public Color Body { set => _m.SetShaderParameter("body", value); }
    public Color Accent { set { _own = true; _m.SetShaderParameter("accent", value); } }
    public override void _Draw() { _m.SetShaderParameter("size", Size); DrawRect(new Rect2(Vector2.Zero, Size), Colors.White); }
}

/// <summary>A resource: its number runs to the new value, and its light tells whether it grows.</summary>
public partial class Counter : HBoxContainer
{
    private readonly TextureRect _icon = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(22, 22), MouseFilter = MouseFilterEnum.Ignore, PivotOffset = new Vector2(11, 11) };
    private readonly Label _value = new() { MouseFilter = MouseFilterEnum.Ignore }, _change = new() { MouseFilter = MouseFilterEnum.Ignore };
    private double _shown = double.NaN; private long _goal, _income; private bool _flow, _low; private float _pulse;

    public Counter() { AddThemeConstantOverride("separation", 6); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Stop; AddChild(_icon); AddChild(_value); AddChild(_change); foreach (var (l, s) in new[] { (_value, 22), (_change, 16) }) { l.AddThemeFontOverride("font", Skin.Head); l.AddThemeFontSizeOverride("font_size", s); } }

    /// <summary><paramref name="flow"/>: the resource is not stored, so only its income is shown.</summary>
    public void Set(string icon, long stock, long income, bool low, bool flow, string tip)
    {
        _icon.Texture = Icons.Of(icon); if (income != _income) _pulse = 1; _goal = flow ? income : stock; _income = income; _low = low; _flow = flow; TooltipText = tip; if (double.IsNaN(_shown)) _shown = _goal;
    }

    public override void _Process(double delta)
    {
        if (double.IsNaN(_shown)) return; double gap = _goal - _shown; _shown = Math.Abs(gap) < 600 ? _goal : _shown + gap * (1 - Math.Exp(-9 * delta)); string Sign(long v) => (v >= 0 ? "+" : "") + Texts.Short(v / 1000);
        string a = _flow ? Sign((long)_shown) : Texts.Short((long)_shown / 1000), b = _flow ? "" : Sign(_income); if (_value.Text != a) _value.Text = a; if (_change.Text != b) _change.Text = b; _change.Visible = !_flow;
        _pulse = Mathf.Max(0, _pulse - (float)delta * 1.8f); _icon.Scale = Vector2.One * (1 + .28f * _pulse); float beat = .5f + .5f * Mathf.Sin(Time.GetTicksMsec() * .006f);
        _value.Modulate = _low ? new Color(1, .55f, .48f).Lerp(Colors.White, beat * .5f) : Colors.White; _change.Modulate = (_income < 0 ? new Color(1, .6f, .54f) : new Color(.5f, .88f, .63f)).Lightened(_pulse * .5f);
    }
}

/// <summary>A bar with a current inside: how much of something there is.</summary>
public partial class Meter : Control
{
    private readonly ShaderMaterial _m = Art.Shade("meter"); private readonly Label _name = new(), _text = new() { HorizontalAlignment = HorizontalAlignment.Right }; private readonly ColorRect _bar = new() { MouseFilter = MouseFilterEnum.Ignore }; private float _goal, _now = -1; private Color _tint, _was;

    public Meter()
    {
        CustomMinimumSize = new Vector2(0, 31); SizeFlagsHorizontal = SizeFlags.ExpandFill; _bar.Material = _m; AddChild(_bar); AddChild(_name); AddChild(_text); foreach (var l in new[] { _name, _text }) { l.AddThemeFontSizeOverride("font_size", 14); l.MouseFilter = MouseFilterEnum.Ignore; } _name.AddThemeColorOverride("font_color", Skin.Mute);
        Resized += Place;
    }

    private void Place() { _bar.Position = new Vector2(0, 21); _bar.Size = new Vector2(Size.X, 8); _name.Size = _text.Size = new Vector2(Size.X, 20); _m.SetShaderParameter("size", _bar.Size); }

    public void Set(string name, string text, float value, Color tint) { if (_name.Text != name) _name.Text = name; if (_text.Text != text) _text.Text = text; _goal = Mathf.Clamp(value, 0, 1); _tint = tint; if (_now < 0) _now = 0; }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return; if (Mathf.Abs(_goal - _now) > .0005f) { _now = Mathf.Lerp(_now, _goal, 1 - Mathf.Exp(-6 * (float)delta)); _m.SetShaderParameter("value", _now); } if (_was != _tint) { _was = _tint; _m.SetShaderParameter("tint", _tint); }
    }
}

/// <summary>Something small and alive beside a text: a world, a star or the sign of an empire.</summary>
public sealed record Sight(string Shader, string Key, (string, Variant)[] Fixed, (string, Variant)[] Now);

/// <summary>A row with a live picture, a title, a note and maybe something to do when it is pressed.</summary>
public partial class Hero : HBoxContainer
{
    private readonly ColorRect _picture = new() { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter }; private readonly Label _title = new() { MouseFilter = MouseFilterEnum.Ignore }, _note = new() { MouseFilter = MouseFilterEnum.Ignore }; private string _key = ""; private Action? _do; private float _hover;
    private readonly VBoxContainer _text = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

    public Hero()
    {
        AddThemeConstantOverride("separation", 12); SizeFlagsHorizontal = SizeFlags.ExpandFill; AddChild(_picture); AddChild(_text); _text.AddThemeConstantOverride("separation", 0); _text.AddChild(_title); _text.AddChild(_note);
        _title.AutowrapMode = _note.AutowrapMode = TextServer.AutowrapMode.WordSmart; _note.AddThemeFontSizeOverride("font_size", 14); _note.AddThemeColorOverride("font_color", Skin.Mute);
    }

    public void Set(Sight s, string title, string note, Color color, int size, int font, Action? press, string? tip)
    {
        if (_key != s.Key) { _key = s.Key; _picture.Material = Art.Shade(s.Shader, s.Fixed); } foreach (var (k, v) in s.Now) ((ShaderMaterial)_picture.Material).SetShaderParameter(k, v);
        _picture.CustomMinimumSize = new Vector2(size, size); _picture.PivotOffset = new Vector2(size / 2f, size / 2f); if (_title.Text != title) _title.Text = title; note = note.Replace(" %", "\u00a0%"); if (_note.Text != note) _note.Text = note; _note.Visible = note.Length > 0; if (font >= 17) { _title.AddThemeFontOverride("font", font >= 34 ? Skin.Wide : Skin.Head); font = font * 5 / 4; } _title.AddThemeFontSizeOverride("font_size", font); _title.AddThemeColorOverride("font_color", color);
        _do = press; MouseDefaultCursorShape = press is null ? CursorShape.Arrow : CursorShape.PointingHand; TooltipText = tip ?? "";
    }

    public override void _GuiInput(InputEvent e) { if (_do is not null && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { _do(); AcceptEvent(); } }
    public override void _Process(double delta) { if (!IsVisibleInTree()) return; bool on = _do is not null && GetGlobalRect().HasPoint(GetGlobalMousePosition()); _hover = Mathf.Lerp(_hover, on ? 1 : 0, 1 - Mathf.Exp(-12 * (float)delta)); _picture.Scale = Vector2.One * (1 + .10f * _hover); }
}

/// <summary>A ship of the player that turns slowly, as it will be built.</summary>
public partial class Showcase : SubViewportContainer
{
    private readonly SubViewport _view = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible }; private Craft? _craft; private Vector2I _drawn; private string _key = ""; private readonly Camera3D _camera = new() { Fov = 28, KeepAspect = Camera3D.KeepAspectEnum.Width };

    private readonly OmniLight3D _flash = new() { OmniRange = 60, OmniAttenuation = 0, LightEnergy = 0 }; private float _react, _time = GD.Randf() * 20;
    /// <summary>Shows this side of it now; from there it turns on.</summary>
    public void Side(float angle) { if (_craft is not null && !_alive) _craft.Rotation = new Vector3(0, angle, 0); }

    /// <summary>Something has happened to it.</summary>
    public void React(Color c) { _flash.LightColor = c; _react = 1; }

    private static readonly Sky Studio = new() { SkyMaterial = Art.Shade("studio"), RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Quality };
    /// <summary>Lamps are weaker here than in space, because a card has no halo around them.</summary>
    private static void Calm(Node3D what) { foreach (var m in Art.Find<MeshInstance3D>(what)) m.SetInstanceShaderParameter("calm", 1f); }

    public Showcase()
    {
        Stretch = true; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new Vector2(0, 104); SizeFlagsHorizontal = SizeFlags.ExpandFill; _niche.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_niche); AddChild(_view); _view.AddChild(_camera); _camera.AddChild(_flash);
        _view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.45f, .6f, .9f), AmbientLightEnergy = .5f, TonemapMode = Godot.Environment.ToneMapper.Agx, Sky = Studio, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky } });
        _view.AddChild(new DirectionalLight3D { LightEnergy = 2.4f, LightColor = new Color(1, .93f, .82f), RotationDegrees = new Vector3(-35, 40, 0), ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 40, ShadowBlur = 1.2f, ShadowBias = .06f, ShadowNormalBias = 2.5f }); _view.AddChild(new DirectionalLight3D { LightEnergy = 1.1f, LightColor = new Color(.4f, .6f, 1), RotationDegrees = new Vector3(10, 215, 0) });
    }

    private bool _alive; private readonly ColorRect _niche = new() { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore, Material = Art.Shade("niche"), Visible = false };
    /// <summary>Stands in space itself, with nothing behind.</summary>
    public bool Bare;
    /// <summary>The living being that is shown.</summary>
    public string Being { get; private set; } = "";
    /// <summary>A living being: it looks at whoever looks at it.</summary>
    public void Meet(string being, int empire, bool shown = true)
    {
        _alive = true; Being = being; ((ShaderMaterial)_niche.Material).SetShaderParameter("tint", Looks.Of(empire)); Modulate = new Color(1, 1, 1, shown ? 1 : .6f); if (_key == being + empire) return; _key = being + empire; _sign?.QueueFree(); _sign = null; _halo?.QueueFree(); _halo = null; _calm = 1; _craft?.QueueFree(); _view.AddChild(_craft = Art.Model(being, empire)); Calm(_craft);
        _camera.Fov = 26; _camera.KeepAspect = Camera3D.KeepAspectEnum.Height; _camera.LookAtFromPosition(new Vector3(0, .55f, 9.6f), new Vector3(0, -.04f, 0));
    }

    /// <summary>Shows what the being feels.</summary>
    /// <param name="seconds">For a while only; 0 for as long as nothing changes.</param>
    public void Feel(Feeling mood, float seconds = 0) { if (seconds > 0) { _passing = mood; _pass = seconds; } else _lasting = mood; }
    /// <summary>The picture as it is drawn, and where the face is in it, in pixels.</summary>
    public (Image Picture, Vector2 Face) Shot() => (_view.GetTexture().GetImage(), _camera.UnprojectPosition(_craft!.GlobalTransform * _craft.Body!.Face));
    private Feeling _lasting, _passing; private float _pass;
    /// <summary>What it shows now.</summary>
    public Feeling Feeling => _pass > 0 ? _passing : _lasting;

    private Vector3 _bust; private Craft? _sign; private MeshInstance3D? _halo; private static readonly Color[] Creeds = [new("ff6a45"), new("ffc044"), new("5fb8ff"), new("5fdc74")]; private float _calm = 1, _facing; private static readonly string[] Signs = ["crystal", "probe", "relic", "moot", "needle"];
    /// <summary>One person and no other: a skin, a build and an age of their own, with a sign of what they do, and behind them a ring in the colour of what they believe. The old move slowly.</summary>
    /// <param name="facing">1 to look to the right, -1 to the left.</param>
    public void Meet(Space4X.Host.PersonView who, int empire, int facing = 0)
    {
        int age = who.Age / 6; string being = Species[who.Species]; _facing = facing * .55f; _calm = 1 - Mathf.Clamp((who.Age - 30) / 90f, 0, .5f); string key = $"{being}{empire}:{who.Face}:{who.Seat}:{age}"; if (_key == key) return;
        Meet(being, empire); _key = key; Art.Personal(_craft!, who.Face, who.Age); _time = who.Face % 97; _view.AddChild(_sign = Art.Model(Signs[who.Seat], empire)); Calm(_sign); float r = Art.Find<MeshInstance3D>(_sign).Max(m => m.GetAabb().Size.Length()) / 2; _sign.Scale = Vector3.One * (.62f / Mathf.Max(.1f, r)); _sign.Thrust = .5f; var face = _craft!.Body!.FaceAtRest * _craft.Scale; _bust = new Vector3(0, face.Y - .34f, 0); _camera.LookAtFromPosition(_bust + new Vector3(0, .22f, 6.3f), _bust); _sign.Scale *= .62f;
        _view.AddChild(_halo = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 1.36f, OuterRadius = 1.41f, Rings = 72, RingSegments = 8 }, Position = _bust + new Vector3(0, .30f, -1.1f), RotationDegrees = new Vector3(90, 0, 0), MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Creeds[(int)who.Creed] * 1.5f }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    private static readonly string[] Species = ["sedari", "okhul", "velim", "tarrow"];

    public void Set(string model, int empire, bool wide = false, float far = 1)
    {
        _alive = false; Being = ""; string key = Art.Own(model, empire) + empire; if (_key == key) return; _key = key; _craft?.QueueFree(); _view.AddChild(_craft = Art.Model(model, empire)); Calm(_craft); _craft.Thrust = .7f; float r = 0, h = 0, low = 0, top = 0; foreach (var m in Art.Find<MeshInstance3D>(_craft)) { var own = m.Transform; for (var up = m.GetParent(); up is Node3D n && up != _craft; up = up.GetParent()) own = n.Transform * own; var box = own * m.GetAabb(); low = Mathf.Min(low, box.Position.Y); top = Mathf.Max(top, box.End.Y); var b = m.GetAabb(); h = Mathf.Max(h, Mathf.Max(-b.Position.Y, b.End.Y)); r = Mathf.Max(r, Mathf.Max(b.Position.Length(), b.End.Length())); } if (far > 1) far *= Mathf.Max(1, 1.5f * h / r); float mid = wide ? (low + top) / 2 : 0; if (wide) r = Mathf.Max(r, .82f * (top - low)); _camera.LookAtFromPosition(new Vector3(0, r * .72f * far + mid, r * (wide ? 2.8f : 2.55f) * far), new Vector3(0, mid - r * .05f, 0)); _camera.Fov = 26; _camera.KeepAspect = wide ? Camera3D.KeepAspectEnum.Height : Camera3D.KeepAspectEnum.Width;
    }

    private Node3D? _wing; private Vector3[] _rest = [];
    /// <summary>A fleet in formation: the ships it has, and the light of those it still lacks.</summary>
    public void Fly(int[] have, int[] plan, int empire, bool narrow = false)
    {
        string key = "wing" + empire + ":" + string.Join(",", have) + "/" + string.Join(",", plan); if (_key == key) return; _key = key; Being = ""; _alive = false; _craft?.QueueFree(); _craft = null; _wing?.QueueFree(); _view.AddChild(_wing = new Node3D()); var rest = new List<Vector3>(); int n = 0;
        var line = new List<(int Type, bool Here)>(); for (int t = 2; t >= 0; t--) for (int i = 0; i < Mathf.Max(have[t], plan[t]); i++) line.Add((t, i < have[t])); var spare = new Queue<(int Type, bool Here)>(line.OrderByDescending(x => x.Here ? 1 : 0).ThenByDescending(x => x.Type));
        while (spare.TryDequeue(out var s))
        {
            int row = 0, left = n++; while (left > row * 2) { left -= row * 2 + 1; row++; } var c = Art.Model(Art.Ships[s.Type], empire); Calm(c); c.Scale = Vector3.One * (.42f + .06f * s.Type); c.Thrust = s.Here ? .8f : 0;
            if (!s.Here) foreach (var m in Art.Find<MeshInstance3D>(c)) { if (m.MaterialOverride is null) m.MaterialOverride = Art.Shade("ghost", ("tint", Looks.Of(Mathf.Max(0, empire)).Lightened(.35f))); }
            var at = new Vector3((left - row) * 2.9f, .16f * ((n % 3) - 1), row * 2.6f); rest.Add(at); c.Position = at; _wing.AddChild(c); if (s.Type == 2 && s.Here) { var shell = c.Put(Art.Ball(1, 32), Art.Shade("shell", ("tint", Looks.Of(Mathf.Max(0, empire)).Lightened(.3f)), ("alone", true), ("power", 1.3f))); shell.Scale = new Vector3(3.4f, 2.1f, 3.4f); }
        }
        float deep = rest.Max(r => r.Z) / 2, wide = rest.Max(r => Mathf.Abs(r.X)); _rest = [.. rest.Select(r => r - new Vector3(0, 0, deep))]; _camera.Fov = 26; _camera.KeepAspect = narrow ? Camera3D.KeepAspectEnum.Width : Camera3D.KeepAspectEnum.Height;
        float reach = narrow ? Mathf.Max(wide, deep) * .95f + 1.5f : deep * .50f + wide * .16f + .80f; _camera.LookAtFromPosition(new Vector3(-.50f, .42f, -.76f).Normalized() * reach / Mathf.Tan(Mathf.DegToRad(13)), Vector3.Zero);
    }

    private void Wing(float delta)
    {
        if (_wing is null || !IsInstanceValid(_wing)) return; if (_craft is not null) { _wing.QueueFree(); _wing = null; return; }
        _wing.Rotation = new Vector3(.05f * Mathf.Sin(_time * .5f), .16f * Mathf.Sin(_time * .27f), .10f * Mathf.Sin(_time * .41f));
        for (int i = 0; i < _rest.Length && i < _wing.GetChildCount(); i++) { var c = (Node3D)_wing.GetChild(i); float s = i * 1.7f; c.Position = _rest[i] + new Vector3(.10f * Mathf.Sin(_time * .8f + s), .14f * Mathf.Sin(_time * 1.1f + s * 2), .18f * Mathf.Sin(_time * .6f + s)); c.Rotation = new Vector3(0, 0, .09f * Mathf.Sin(_time * .9f + s)); }
    }

    public override void _Process(double delta) { var life = IsVisibleInTree() ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled; if (_view.ProcessMode != life) _view.ProcessMode = life; if (_view.Msaa3D != Graphics.Edges) _view.Msaa3D = Graphics.Edges;
        if (Graphics.Turns == 1) { if (_view.RenderTargetUpdateMode != SubViewport.UpdateMode.WhenVisible) _view.RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible; } else if (IsVisibleInTree() && (_view.Size != _drawn || (Engine.GetProcessFrames() + GetInstanceId() / 7) % Graphics.Turns == 0)) { _drawn = _view.Size; _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; }
        if (_niche.Visible != (_alive && !Bare)) _niche.Visible = _alive && !Bare; if (_niche.Visible) ((ShaderMaterial)_niche.Material).SetShaderParameter("size", Size);
        _time += (float)delta * _calm; if (_sign is not null && IsVisibleInTree()) { _halo!.Scale = Vector3.One * (1 + .03f * Mathf.Sin(_time * .9f)); _halo.Rotation = new Vector3(Mathf.Pi / 2 + .05f * Mathf.Sin(_time * .5f), 0, .05f * Mathf.Cos(_time * .4f)); _sign.Rotation = new Vector3(.25f, _time * .6f, 0); _sign.Position = _bust + new Vector3(.88f, -.92f + .04f * Mathf.Sin(_time * 1.1f), 1.0f); } if (IsVisibleInTree() && Play((float)delta * _calm)) { } else if (IsVisibleInTree()) Wing((float)delta); if (_craft is not null && _alive) { _craft.Rotation = new Vector3(0, _facing + (_facing == 0 ? .5f : .22f) * Mathf.Sin(_time * .33f), 0); if (_craft.Body is { } b) { b.Look = new Vector2(-_craft.Rotation.Y + _facing * .6f, 0); b.Pace = _calm; if (_pass > 0) _pass -= (float)delta; if (b.Feeling != Feeling) b.Feel(Feeling); } } else if (_craft is not null && IsVisibleInTree()) _craft.Rotation = new Vector3(0, _craft.Rotation.Y + (float)delta * (.45f + 5 * _react), 0); if (_react > 0) { _react = Mathf.Max(0, _react - (float)delta * .7f); _flash.LightEnergy = 7 * _react * _react; } }
}
