using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Sim;
using Side = Space4X.Sim.Side;

namespace Space4X.Game;

/// <summary>Two scenes with several actors: the scales between two empires, and the Moot with everybody in it.</summary>
public partial class Showcase
{
    private Node3D? _scene; private Craft? _scales; private readonly Craft?[] _goods = new Craft?[2]; private readonly string[] _laid = ["", ""]; private readonly float[] _drop = [0, 0]; private float _lean;
    private sealed class Seat { public Craft Being = null!; public MeshInstance3D Ring = null!; public float X, Size; public int Vote; public bool Sure; }
    private readonly List<Seat> _seats = []; private Craft? _hall; private readonly List<MeshInstance3D> _laws = [];
    private static readonly Color[] Ballots = [new("7f8db0"), new("5fe08a"), new("ff7a5c")];

    private bool Clear(string key)
    {
        if (_key == key) return false; _key = key; Being = ""; _alive = false; _craft?.QueueFree(); _craft = null; _wing?.QueueFree(); _wing = null; _sign?.QueueFree(); _sign = null; _halo?.QueueFree(); _halo = null; _scene?.QueueFree(); _seats.Clear(); _laws.Clear(); _goods[0] = _goods[1] = null; _laid[0] = _laid[1] = "";
        _view.AddChild(_scene = new Node3D()); return true;
    }

    /// <summary>What lies on a side of the scales, as a model.</summary>
    public static string ModelOf(Side s) => s.Ware switch { Ware.Nothing => "", Ware.Power => "ware_power", Ware.Ore => "ware_ore", Ware.Food => "ware_food", Ware.Lesson => "ware_lesson", Ware.System => "ware_system", Ware.Truce => "ware_truce", Ware.Pact => "ware_pact", Ware.Peace => "ware_peace", Ware.War => "needle", _ => "ware_vote" };
    /// <summary>What lies on the scales now.</summary>
    public (string Left, string Right) Laid => (_laid[0], _laid[1]);
    /// <summary>How far the beam leans to the left, from -1 to 1.</summary>
    public float Lean => _lean;

    /// <summary>The scales between two empires. <paramref name="lean"/> above zero lowers the left side.</summary>
    /// <param name="much">For each side, how much of it there is, from 0 to 1: it only changes the size.</param>
    public void Balance((string Being, int Empire) left, (string Being, int Empire) right, Side give, Side ask, float lean, (float, float) much, (Feeling Left, Feeling Right) moods = default)
    {
        if (Clear($"scales{left}{right}"))
        {
            _scene!.AddChild(_scales = Art.Model("balance", left.Empire)); _lean = 0;
            for (int i = 0; i < 2; i++)
            {
                var (being, empire) = i == 0 ? left : right; var c = Art.Model(being, empire); c.Position = new Vector3(i == 0 ? -3.55f : 3.55f, -.10f, -.35f); c.Rotation = new Vector3(0, i == 0 ? .72f : -.72f, 0); c.Scale = Vector3.One * .92f; _scene.AddChild(c); Halo(_scene, new Vector3(c.Position.X, -1.70f, -.35f), .95f, Looks.Of(empire) * 1.3f); _seats.Add(new() { Being = c, X = c.Rotation.Y, Size = .92f });
            }
            _camera.Fov = 26; _camera.KeepAspect = Camera3D.KeepAspectEnum.Height; _camera.LookAtFromPosition(new Vector3(0, .85f, 9.4f), new Vector3(0, -.14f, 0));
        }
        _goal = Mathf.Clamp(lean, -1, 1); _seats[0].Being.Body?.Feel(moods.Left); _seats[1].Being.Body?.Feel(moods.Right); Load(0, give, left.Empire, much.Item1); Load(1, ask, right.Empire, much.Item2);
    }
    private float _goal;

    private void Load(int at, Side s, int empire, float much)
    {
        string model = ModelOf(s), key = model.Length == 0 ? "" : model + (s.IsStock ? "" : ":" + s.N); float size = (s.IsStock ? .46f + .24f * Mathf.Sqrt(Mathf.Clamp(much, 0, 1)) : model == "needle" ? .30f : .56f);
        if (_laid[at] != key) { _laid[at] = key; _goods[at]?.QueueFree(); _goods[at] = null; if (key.Length > 0) { var pan = Art.Find<Node3D>(_scales!).First(n => n.Name.ToString().StartsWith("turn_pan" + at)); pan.AddChild(_goods[at] = Art.Model(model, empire)); _drop[at] = 1; _goods[at]!.Thrust = .5f; } }
        if (_goods[at] is { } g) g.Scale = Vector3.One * size;
    }

    private static MeshInstance3D Halo(Node3D parent, Vector3 at, float r, Color c) { var m = parent.Put(new TorusMesh { InnerRadius = r - .045f, OuterRadius = r, Rings = 72, RingSegments = 8 }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c }, at); return m; }

    /// <summary>The hall of the Moot with the people of every empire before it. Whoever votes stands in the colour of the vote, larger the more it counts.</summary>
    /// <param name="vote">0 undecided, 1 for, 2 against; a <c>Sure</c> one has been given, the others are only what they think today.</param>
    /// <param name="chair">Who has the word, or -1.</param>
    public void Gather((string Being, int Empire, int Vote, bool Sure, float Weight)[] all, int chair, int laws)
    {
        if (Clear("moot" + string.Join(",", all.Select(a => a.Being + a.Empire))))
        {
            _scene!.AddChild(_hall = Art.Model("assembly", -1)); _hall.Position = new Vector3(0, .35f, -5.2f); _hall.Scale = Vector3.One * 1.05f;
            for (int i = 0; i < all.Length; i++)
            {
                float x = i - (all.Length - 1) / 2f; var c = Art.Model(all[i].Being, all[i].Empire); c.Position = new Vector3(x, -.95f, 0); c.Rotation = new Vector3(0, -x * .16f, 0); _scene.AddChild(c); _seats.Add(new() { Being = c, X = x, Ring = Halo(_scene, new Vector3(x, -1.72f, 0), .62f, Ballots[0]) });
            }
            _camera.Fov = 28; _camera.KeepAspect = Camera3D.KeepAspectEnum.Height; _camera.LookAtFromPosition(new Vector3(0, 1.0f, 9.6f), new Vector3(0, .05f, 0));
        }
        for (int i = 0; i < all.Length; i++) { var s = _seats[i]; if (s.Vote != all[i].Vote && all[i].Sure && s.Size > 0) React(Ballots[all[i].Vote]); s.Vote = all[i].Vote; s.Being.Body?.Feel(Feelings.Vote(s.Vote)); s.Sure = all[i].Sure; s.Size = (all.Length > 5 ? .40f : .50f) + .16f * Mathf.Clamp(all[i].Weight, 0, 1); s.X = all[i].Empire == chair ? 1 : 0; }
        while (_laws.Count > laws) { _laws[^1].QueueFree(); _laws.RemoveAt(_laws.Count - 1); } while (_laws.Count < laws) _laws.Add(Halo(_hall!, new Vector3(0, 1.75f + .34f * _laws.Count, 0), 1.15f - .22f * _laws.Count, new Color(1.7f, 1.35f, .75f)));
    }
    /// <summary>How each of those in the hall votes, in the order they stand.</summary>
    public int[] Votes => [.. _seats.Select(s => s.Vote)];

    private readonly List<MeshInstance3D> _news = []; private float _loud;
    /// <summary>How many sparks carry the news now.</summary>
    public int News => _scene is null ? 0 : _news.Count;
    /// <summary>The hall of one region before those of the others. What it was given flies to them as sparks: the more it was, the more of them.</summary>
    /// <param name="others">The tension of each of the others, from 0 to 1.</param>
    /// <param name="loud">From 0 to 1; below zero it was refused and nothing flies.</param>
    public void Rumour(int empire, float[] others, float loud)
    {
        int n = Mathf.Min(6, others.Length); if (Clear($"rumour{empire}:{n}:{loud}"))
        {
            _news.Clear(); _loud = Mathf.Clamp(loud, 0, 1);
            for (int i = -1; i < n; i++)
            {
                float a = n == 1 ? .75f : Mathf.Lerp(-1.05f, 1.05f, i / Mathf.Max(1f, n - 1f)); var at = i < 0 ? new Vector3(0, -.72f, 1.8f) : new Vector3(5.4f * Mathf.Sin(a), .45f, 1.2f - 4.6f * Mathf.Cos(a)); var c = Art.Model("moot", empire); c.Position = at; c.Scale = Vector3.One * (i < 0 ? .95f : .72f); _scene!.AddChild(c);
                _seats.Add(new() { Being = c, X = i, Size = i < 0 ? 0 : others[i], Ring = Halo(_scene, at + Vector3.Down * .62f, i < 0 ? 1.05f : .82f, Ballots[0]) });
            }
            for (int i = 0; i < n * Mathf.RoundToInt(_loud * 14); i++) _news.Add(_scene!.Put(new SphereMesh { Radius = .055f, Height = .11f, RadialSegments = 10, Rings = 5 }, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1.9f, .95f, .16f) }));
            _camera.Fov = 26; _camera.KeepAspect = Camera3D.KeepAspectEnum.Height; _camera.LookAtFromPosition(new Vector3(0, 2.6f, 9.8f), new Vector3(0, -.25f, 0));
        }
        for (int i = 0; i < n; i++) _seats[i + 1].Size = others[i];
    }

    private void Tell()
    {
        for (int i = 0; i < _seats.Count; i++)
        {
            var s = _seats[i]; s.Being.Rotation = new Vector3(0, _time * .15f + i, 0); s.Being.Work = i == 0 ? 2 : .6f + 4 * s.Size * s.Size; float beat = 1 + .3f * Mathf.Sin(_time * (1.5f + 4 * s.Size) + i);
            ((StandardMaterial3D)s.Ring.MaterialOverride).AlbedoColor = (i == 0 ? _loud > 0 ? new Color(1.6f, 1.2f, .5f) : new Color(.45f, .6f, 1) : Ballots[1].Lerp(Ballots[2], Mathf.Clamp(s.Size * 1.5f, 0, 1))) * beat;
        }
        int n = _seats.Count - 1; for (int k = 0; k < _news.Count; k++)
        {
            float t = Mathf.PosMod(_time * .42f + k * .618f, 1); Vector3 a = _seats[0].Being.Position + Vector3.Up * .7f, b = _seats[1 + k % n].Being.Position + Vector3.Up * .5f; _news[k].Position = a.Lerp(b, t) + new Vector3(.12f * Mathf.Sin(k * 2.4f), 2.2f * t * (1 - t) + .12f * Mathf.Cos(k * 1.7f), 0); _news[k].Scale = Vector3.One * (.35f + 1.3f * Mathf.Sin(Mathf.Pi * t));
        }
    }

    /// <summary>Moves the actors. True while there is such a scene.</summary>
    private bool Play(float delta)
    {
        if (_scene is null) return false; if (_craft is not null || _wing is not null) { _scene.QueueFree(); _scene = null; _seats.Clear(); _laws.Clear(); _scales = _hall = null; _goods[0] = _goods[1] = null; _laid[0] = _laid[1] = ""; return false; }
        if (_key.StartsWith("rumour")) { Tell(); return true; }
        if (_key.StartsWith("scales"))
        {
            _lean = Mathf.Lerp(_lean, _goal, 1 - Mathf.Exp(-2.6f * delta)); _scales!.Tilt = .30f * _lean + .018f * Mathf.Sin(_time * 1.3f) + .05f * (_drop[0] - _drop[1]) * Mathf.Sin(_time * 9);
            for (int i = 0; i < 2; i++) { _drop[i] = Mathf.Max(0, _drop[i] - delta * 1.5f); if (_goods[i] is { } g) { g.Position = new Vector3(0, -.74f + 1.5f * _drop[i] * _drop[i], 0); g.Rotation = new Vector3(0, _time * .5f + i, 0); } var s = _seats[i]; s.Being.Rotation = new Vector3(0, s.X + .12f * Mathf.Sin(_time * .5f + i * 2), 0); if (s.Being.Body is { } b) b.Look = new Vector2(-s.X * (.75f + .55f * Mathf.Sin(_time * .43f + i * 2)), 0); /* now at the scales, now at you */ s.Being.Position = s.Being.Position with { Y = -.10f + .03f * Mathf.Sin(_time * .8f + i) }; }
            return true;
        }
        float wide = 2 * 9.6f * Mathf.Tan(Mathf.DegToRad(14)) * Size.X / Mathf.Max(1, Size.Y) / Mathf.Max(1, _seats.Count); // each stands over its own name
        _hall!.Rotation = new Vector3(.10f, _time * .10f, 0); for (int i = 0; i < _laws.Count; i++) _laws[i].Rotation = new Vector3(.12f * Mathf.Sin(_time * .5f + i), 0, .12f * Mathf.Cos(_time * .4f + i));
        for (int i = 0; i < _seats.Count; i++)
        {
            var s = _seats[i]; float size = Mathf.Lerp(s.Being.Scale.X, s.Size, 1 - Mathf.Exp(-3 * delta)); s.Being.Scale = Vector3.One * size; float x = (i - (_seats.Count - 1) / 2f) * wide; s.Being.Position = new Vector3(x, -1.66f + 1.62f * size + .03f * Mathf.Sin(_time * .9f + i * 1.7f), Mathf.Lerp(s.Being.Position.Z, s.X * .9f, 1 - Mathf.Exp(-3 * delta)));
            s.Ring.Position = s.Ring.Position with { X = x, Z = s.Being.Position.Z }; float beat = s.Sure ? 1.5f : .75f + .25f * Mathf.Sin(_time * 2 + i); ((StandardMaterial3D)s.Ring.MaterialOverride).AlbedoColor = Ballots[s.Vote] * beat; s.Ring.Scale = Vector3.One * (size * 1.5f);
        }
        return true;
    }
}

/// <summary>Two sides of a bargain, each with what can be put there.</summary>
public partial class WareTable : HBoxContainer
{
    public sealed record Half(string Name, Act[] Kinds, Act[] Which, string Tip, int Amount, int Most, Action<int> Set);
    private sealed class Column { public Label Name = null!, Tip = null!, Much = null!; public ButtonRow Kinds = null!, Which = null!; public HBoxContainer Line = null!; public HSlider Bar = null!; public Action<int>? Set; public int Most; }
    private readonly Column[] _sides = new Column[2];
    public HSlider[] Bars => [.. _sides.Select(s => s.Bar)];

    public WareTable()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 26);
        for (int i = 0; i < 2; i++)
        {
            var c = new Column(); var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 }; box.AddThemeConstantOverride("separation", 5); AddChild(box);
            Label Words(int size, string ink) { var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(200, 0) }; l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", new Color(ink)); return l; }
            box.AddChild(c.Name = Words(17, "ffffff")); box.AddChild(c.Kinds = new ButtonRow()); box.AddChild(c.Which = new ButtonRow());
            box.AddChild(c.Line = new HBoxContainer()); c.Line.AddChild(c.Bar = new HSlider { MinValue = 0, MaxValue = 100, Step = 1, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(120, 24) }); c.Line.AddChild(c.Much = new Label { CustomMinimumSize = new Vector2(64, 0), HorizontalAlignment = HorizontalAlignment.Right });
            c.Bar.ValueChanged += v => { int n = Of(v, c.Most); c.Much.Text = Space4X.Host.Texts.Short(n); c.Set?.Invoke(n); }; box.AddChild(c.Tip = Words(13, "a7b2ca")); _sides[i] = c;
        }
    }

    /// <summary>The slider is fine where amounts are small.</summary>
    private static int Of(double v, int most) { int n = (int)Math.Round(most * v * v / 10_000); return Math.Clamp(n >= 100 ? n / 10 * 10 : n, 1, Math.Max(1, most)); }

    public void Set(Half left, Half right)
    {
        for (int i = 0; i < 2; i++)
        {
            var c = _sides[i]; var h = i == 0 ? left : right; c.Name.Text = h.Name; c.Kinds.Set(h.Kinds); c.Which.Set(h.Which); c.Which.Visible = h.Which.Length > 0; c.Tip.Text = h.Tip; c.Tip.Visible = h.Tip.Length > 0; c.Line.Visible = h.Most > 0; if (h.Most == 0) continue;
            c.Set = null; c.Most = h.Most; double at = Math.Sqrt(h.Amount / (double)h.Most) * 100; if (Of(c.Bar.Value, h.Most) != h.Amount) c.Bar.SetValueNoSignal(at); c.Much.Text = Space4X.Host.Texts.Short(h.Amount); c.Set = h.Set;
        }
    }
}

/// <summary>Under each of those who stand in the hall: the name, how much its vote counts and what it says.</summary>
public partial class BallotRow : HBoxContainer
{
    public BallotRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 0); }

    public void Set((string Name, Color Ink, string Note, Color Vote, Act[] Acts)[] all)
    {
        while (GetChildCount() < all.Length)
        {
            var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 }; c.AddThemeConstantOverride("separation", 1); AddChild(c);
            foreach (int size in new[] { 14, 13 }) { var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(80, 0) }; l.AddThemeFontSizeOverride("font_size", size); c.AddChild(l); }
            c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center });
        }
        for (int i = 0; i < GetChildCount(); i++)
        {
            var c = GetChild<Control>(i); c.Visible = i < all.Length; if (!c.Visible) continue; var x = all[i]; var name = c.GetChild<Label>(0); var note = c.GetChild<Label>(1); name.Text = x.Name; name.AddThemeColorOverride("font_color", x.Ink); note.Text = x.Note; note.AddThemeColorOverride("font_color", x.Vote); var b = c.GetChild<ButtonRow>(2); b.Set(x.Acts); b.Visible = x.Acts.Length > 0;
        }
    }
}
