using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Sim;
using Side = Space4X.Sim.Side;

namespace Space4X.Game;

/// <summary>A button of a page. <paramref name="Tip"/> explains it, or why it is off. A <paramref name="Short"/> one shows its icon alone and its text when the mouse is on it.</summary>
/// <param name="Order">What the button orders, and <paramref name="Hand"/> the area it hands over: the guide finds its buttons by them.</param>
public sealed record Act(string Text, Action Do, bool Enabled = true, bool On = false, string? Tip = null, string? Icon = null, bool Short = false, Command? Order = null, Duties Hand = Duties.None);

/// <summary>
/// Content that is described again on every refresh and reuses its controls, so nothing flickers and a button is never replaced while it is being pressed.
/// </summary>
public partial class Page : VBoxContainer
{
    private int _at; private float _in = 1;

    public Page() { AddThemeConstantOverride("separation", 6); SizeFlagsHorizontal = SizeFlags.ExpandFill; }

    /// <summary>Whether everything on it has come in.</summary>
    public bool Settled => _in >= 1;
    public void Begin() => _at = 0;
    public void End() { while (GetChildCount() > _at) { var c = GetChild(_at); RemoveChild(c); c.QueueFree(); } }

    /// <summary>The content comes in again, one line after the other.</summary>
    public void Arrive() => _in = 0;

    public override void _Process(double delta)
    {
        if (_in >= 1) return; _in = Mathf.Min(1, _in + (float)delta * 2.6f); int n = 0; float all = Mathf.Min(14, GetChildCount());
        foreach (var c in GetChildren().OfType<CanvasItem>()) { float a = Mathf.Clamp(_in * 2 - Mathf.Min(n++, 14) / Mathf.Max(1, all), 0, 1); c.Modulate = new Color(1, 1, 1, _in >= 1 ? 1 : 1 - Mathf.Pow(1 - a, 3)); }
    }

    public void Slide(string name, float value, Action<float> set) => Next<Slide>().Set(name, value, set);

    /// <summary>The chapters of a story in a line.</summary>
    public void Thread((string Year, string Tip, bool Good)[] past, bool now, bool over) => Next<Thread>().Set(past, now, over);

    private T Next<T>() where T : Control, new()
    {
        if (_at < GetChildCount() && GetChild(_at) is T t && t.GetType() == typeof(T)) { _at++; return t; }
        t = new T(); AddChild(t); MoveChild(t, _at++); return t;
    }

    public void Text(string text, Color? color = null, int size = 15)
    {
        var l = Next<Label>(); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (l.Text != text) l.Text = text;
        if (size >= 17) { l.AddThemeFontOverride("font", Skin.Head); size = size * 6 / 5; } else l.RemoveThemeFontOverride("font"); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", color ?? Skin.Ivory);
    }

    public void Title(string text, Color? color = null) => Next<Heading>().Set(text, color ?? Skin.Title);
    public void Note(string text) => Text(text, Skin.Mute, 14);
    public void Line() => Next<Rule>();
    public void Bar(string name, string text, double part, Color tint) => Next<Meter>().Set(name, text, (float)part, tint);
    public void Buttons(params Act[] acts) => Next<ButtonRow>().Set(acts);
    public void Hero(Sight sight, string title, string note, Color? color = null, int size = 64, int font = 17, Action? press = null, string? tip = null) => Next<Hero>().Set(sight, title, note, color ?? Colors.White, size, font, press, tip);
    /// <summary>A thing from space that turns slowly.</summary>
    public void Model(string name, int height, int empire = -1) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Set(name, empire, wide: true); }
    public void React(Color c) { foreach (var s in GetChildren().OfType<Showcase>()) s.React(c); }
    /// <summary>All technologies as a small sky.</summary>
    public void Techs(Space4X.Sim.Content c, Space4X.Host.EmpireView e, Space4X.Host.TermsView terms, int chosen, Action<int> choose) => Next<TechSky>().Set(c, e, terms, chosen, choose);
    /// <summary>Things to choose from, side by side: a model, its name, what it does and its buttons.</summary>
    public void Cards(int empire, params (string Model, string Name, string Note, Act[] Acts)[] cards) => Next<CardRow>().Set(empire, cards);
    /// <summary>The scales between two empires.</summary>
    public Showcase Balance((string, int) left, (string, int) right, Side give, Side ask, float lean, (float, float) much, int height, (Feeling, Feeling) moods = default) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Modulate = Colors.White; s.Balance(left, right, give, ask, lean, much, moods); return s; }
    public void Wares(WareTable.Half left, WareTable.Half right) => Next<WareTable>().Set(left, right);
    /// <summary>The hall of a region and those of the others, that hear what it was given.</summary>
    public void Rumour(int empire, float[] others, float loud, int height) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Modulate = Colors.White; s.Rumour(empire, others, loud); }
    /// <summary>The Moot with everybody in it.</summary>
    public void Gather((string, int, int, bool, float)[] all, int chair, int laws, int height) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Modulate = Colors.White; s.Gather(all, chair, laws); }
    public void Ballots(params (string Name, Color Ink, string Note, Color Vote, Act[] Acts)[] all) => Next<BallotRow>().Set(all);
    public void Person(Space4X.Host.PersonView who, int empire, string name, string note, string gives, string creed, Color ink) => Next<PersonRow>().Set(who, empire, name, note, gives, creed, ink);
    /// <summary>People to choose from, or two who quarrel.</summary>
    public void People(int empire, int height, params (Space4X.Host.PersonView Who, string Name, (string, Color)[] Lines, Act[] Acts)[] all) => Next<PeopleRow>().Set(empire, height, all);
    /// <summary>One living being, large.</summary>
    public void Being(string id, int empire, int height, Feeling mood = Feeling.Calm) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Meet(id, empire); s.Feel(mood); }
    /// <summary>All species side by side, alive; one of them is chosen.</summary>
    public void Beings((string Id, string Name)[] all, int chosen, Action<int> choose) => Next<BeingRow>().Set(all, chosen, choose);
    /// <summary>A fleet in formation, large.</summary>
    public void Wing(int[] have, int[] plan, int empire, int height) { var s = Next<Showcase>(); s.CustomMinimumSize = new Vector2(0, height); s.Modulate = Colors.White; s.Fly(have, plan, empire); }
    /// <summary>Formations to choose from.</summary>
    public void Wings(int empire, (int[] Plan, string Name)[] all, int chosen, Action<int> choose) => Next<WingRow>().Set(empire, all, chosen, choose);
    public void Choices(params (Act Act, string Note)[] all) => Next<ChoiceRow>().Set([.. all.Select(x => (x.Act, "", x.Note))]);
    /// <param name="all">Why says in gold what gave the right to it.</param>
    public void Choices((Act Act, string Why, string Note)[] all) => Next<ChoiceRow>().Set(all);
    public void Ships(int empire, params (string Model, string Name, string Role, Act[] Acts)[] ships) => Next<ShipRow>().Set(empire, ships);
}

/// <summary>Answers side by side, each a button with what it means under it.</summary>
public partial class ChoiceRow : HBoxContainer
{
    public ChoiceRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 16); }
    public void Set((Act Act, string Why, string Note)[] all)
    {
        while (GetChildCount() < all.Length) { var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 }; c.AddChild(new ButtonRow()); foreach (var ink in new[] { Skin.Title, Skin.Mute }) { var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(120, 0) }; l.AddThemeFontSizeOverride("font_size", 14); l.AddThemeColorOverride("font_color", ink); c.AddChild(l); } AddChild(c); }
        for (int i = 0; i < GetChildCount(); i++) { var c = (Control)GetChild(i); c.Visible = i < all.Length; if (!c.Visible) continue; c.GetChild<ButtonRow>(0).Set(all[i].Act); var why = c.GetChild<Label>(1); why.Text = all[i].Why; why.Visible = all[i].Why.Length > 0; c.GetChild<Label>(2).Text = all[i].Note; }
    }
}

/// <summary>Ships side by side, each with its name and buttons.</summary>
public partial class ShipRow : HBoxContainer
{
    public ShipRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 6); }

    public void Set(int empire, (string Model, string Name, string Role, Act[] Acts)[] ships)
    {
        while (GetChildCount() < ships.Length) { var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; c.AddChild(new Showcase()); c.AddChild(new Label { HorizontalAlignment = HorizontalAlignment.Center }); var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsVertical = SizeFlags.ExpandFill }; l.AddThemeFontSizeOverride("font_size", 13); l.AddThemeColorOverride("font_color", Skin.Mute); c.AddChild(l); c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center }); AddChild(c); }
        for (int i = 0; i < ships.Length; i++) { var c = GetChild(i); c.GetChild<Showcase>(0).Set(ships[i].Model, empire); c.GetChild<Label>(1).Text = ships[i].Name; c.GetChild<Label>(2).Text = ships[i].Role; c.GetChild<ButtonRow>(3).Set(ships[i].Acts); }
    }
}

public partial class CardRow : HBoxContainer
{
    public CardRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 14); }

    public void Set(int empire, (string Model, string Name, string Note, Act[] Acts)[] cards)
    {
        while (GetChildCount() < cards.Length)
        {
            var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 }; AddChild(c); c.AddChild(new Showcase { CustomMinimumSize = new Vector2(0, 130) });
            Label Line(int size, string color) { var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(120, 0) }; l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", new Color(color)); c.AddChild(l); return l; }
            Line(16, "ffffff"); Line(14, "a7b2ca").SizeFlagsVertical = SizeFlags.ExpandFill; c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center });
        }
        for (int i = 0; i < cards.Length; i++) { var c = GetChild(i); c.GetChild<Showcase>(0).Set(cards[i].Model, empire, far: cards[i].Model is "ware_ore" or "ware_truce" ? 2.1f : 1.35f); c.GetChild<Label>(1).Text = cards[i].Name; c.GetChild<Label>(2).Text = cards[i].Note.Replace(" %", "\u00a0%"); c.GetChild<ButtonRow>(3).Set(cards[i].Acts); }
    }
}

/// <summary>The species that can be played. A click on a being or on its name chooses it.</summary>
public partial class BeingRow : HBoxContainer
{
    private Action<int>? _choose;
    public BeingRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 6); }

    public void Set((string Id, string Name)[] all, int chosen, Action<int> choose)
    {
        _choose = choose;
        while (GetChildCount() < all.Length)
        {
            int i = GetChildCount(); var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseDefaultCursorShape = CursorShape.PointingHand }; AddChild(c); c.AddChild(new Showcase { CustomMinimumSize = new Vector2(0, 150) }); c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center });
            c.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _choose?.Invoke(i); };
        }
        for (int i = 0; i < all.Length; i++) { int at = i; var c = GetChild(i); c.GetChild<Showcase>(0).Meet(all[i].Id, i == chosen ? 0 : -1, i == chosen); c.GetChild<Showcase>(0).Feel(i == chosen ? Feeling.Glad : Feeling.Calm); c.GetChild<ButtonRow>(1).Set(new Act(all[i].Name, () => _choose?.Invoke(at), On: i == chosen)); }
    }
}

/// <summary>The plans a banner can follow, as they fly. A click on one or on its name chooses it.</summary>
public partial class WingRow : HBoxContainer
{
    private Action<int>? _choose;
    public WingRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 4); }

    public void Set(int empire, (int[] Plan, string Name)[] all, int chosen, Action<int> choose)
    {
        _choose = choose;
        while (GetChildCount() < all.Length)
        {
            int i = GetChildCount(); var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseDefaultCursorShape = CursorShape.PointingHand }; AddChild(c); c.AddChild(new Showcase { CustomMinimumSize = new Vector2(0, 96) }); c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center });
            c.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _choose?.Invoke(i); };
        }
        for (int i = 0; i < all.Length; i++) { int at = i; var c = GetChild(i); var s = c.GetChild<Showcase>(0); s.Fly(all[i].Plan, all[i].Plan, empire, narrow: true); s.Modulate = new Color(1, 1, 1, i == chosen ? 1 : .55f); c.GetChild<ButtonRow>(1).Set(new Act(all[i].Name, () => _choose?.Invoke(at), On: i == chosen)); }
    }
}

/// <summary>A thin line that fades at its ends.</summary>
public partial class Rule : Control
{
    public Rule() { CustomMinimumSize = new Vector2(0, 11); MouseFilter = MouseFilterEnum.Ignore; Resized += QueueRedraw; }
    public override void _Draw() { var c = new Color(Skin.Brass, .75f); var no = new Color(c, 0); float m = Size.X / 2; foreach (int s in new[] { -1, 1 }) DrawPolygon([new(m + s * 9, 5), new(m + s * m, 5), new(m + s * m, 6), new(m + s * 9, 6)], [c, no, no, c]); DrawColoredPolygon([new(m - 5, 5.5f), new(m, 1.5f), new(m + 5, 5.5f), new(m, 9.5f)], c); }
}

public partial class ButtonRow : HFlowContainer
{
    public ButtonRow() { AddThemeConstantOverride("h_separation", 5); AddThemeConstantOverride("v_separation", 5); SizeFlagsHorizontal = SizeFlags.ExpandFill; }

    public void Set(params Act[] acts)
    {
        while (GetChildCount() < acts.Length) AddChild(new ActButton());
        while (GetChildCount() > acts.Length) { var c = GetChild(GetChildCount() - 1); RemoveChild(c); c.QueueFree(); }
        for (int i = 0; i < acts.Length; i++) GetChild<ActButton>(i).Set(acts[i]);
    }
}

public partial class ActButton : Button
{
    public Act? Act { get; private set; }
    private Action? _do, _held; private float _hover, _press; private string? _icon;
    private static readonly System.Collections.Generic.Dictionary<string, StyleBoxFlat> Boxes = new[] { ("normal", "1b2030", .72f, "6d5c40"), ("hover", "2b3046", .88f, "d8b26c"), ("pressed", "4a3714", .92f, "ffd27a"), ("hover_pressed", "5c4519", .95f, "ffe2a8"), ("disabled", "12151f", .50f, "2e2c2c") }
        .ToDictionary(x => x.Item1, x => Skin.Plate(new Color(x.Item2, x.Item3), new Color(x.Item4)));

    public ActButton()
    {
        ToggleMode = true; FocusMode = FocusModeEnum.None; // the space bar belongs to the pause
        CustomMinimumSize = new Vector2(0, 32); AddThemeFontSizeOverride("font_size", 17); foreach (string c in new[] { "font_color", "font_hover_color" }) AddThemeColorOverride(c, Skin.Ivory); foreach (string c in new[] { "font_pressed_color", "font_hover_pressed_color" }) AddThemeColorOverride(c, new Color("ffe2a8")); AddThemeConstantOverride("icon_max_width", 18); AddThemeConstantOverride("h_separation", 7); foreach (var (state, box) in Boxes) AddThemeStyleboxOverride(state, box);
        AddThemeColorOverride("icon_disabled_color", new Color(1, 1, 1, .35f));
        // The action is the one on the button when the mouse went down, even if the page changes before it goes up.
        ButtonDown += () => { _held = _do; _press = 1; Audio.Now?.Press("ui.click"); }; Pressed += () => { SetPressedNoSignal(!ButtonPressed); _held?.Invoke(); };
    }

    public void Set(Act a)
    {
        Act = a; _do = a.Do; string text = a.Short ? "" : a.Text; if (Text != text) Text = text; IconAlignment = a.Short ? HorizontalAlignment.Center : HorizontalAlignment.Left; CustomMinimumSize = new Vector2(a.Short ? 40 : 0, 32); if (Disabled == a.Enabled) Disabled = !a.Enabled; if (_icon != a.Icon) { _icon = a.Icon; Icon = Icons.Of(a.Icon); }
        TooltipText = a.Tip ?? (a.Short ? a.Text : ""); if (ButtonPressed != a.On) SetPressedNoSignal(a.On);
    }

    public override void _Process(double delta)
    {
        float goal = !Disabled && IsHovered() ? 1 : 0; if (goal == 0 && _hover < .01f && _press < .01f && !ButtonPressed) { if (_hover + _press > 0) { _hover = _press = 0; QueueRedraw(); } return; }
        if (!IsVisibleInTree()) return; _hover = Mathf.Lerp(_hover, goal, 1 - Mathf.Exp(-14 * (float)delta)); _press = Mathf.Max(0, _press - (float)delta * 3.2f); QueueRedraw();
    }

    /// <summary>A light under the button that opens when the mouse comes, and a flash when it is pressed.</summary>
    public override void _Draw()
    {
        float on = Mathf.Max(_hover, ButtonPressed ? .75f + .12f * Mathf.Sin(Time.GetTicksMsec() * .003f) : 0); if (on > .01f)
        {
            float w = (Size.X - 12) * .5f * on, y = Size.Y - 2, m = Size.X / 2; var c = new Color(1, .84f, .52f, .95f * on); var no = new Color(c, 0); DrawPolygon([new(m - w, y), new(m, y), new(m + w, y), new(m + w, y + 2), new(m, y + 2), new(m - w, y + 2)], [no, c, no, no, c, no]);
            DrawPolygon([new(m - w, y), new(m + w, y), new(m + w * .7f, y - 12), new(m - w * .7f, y - 12)], [new Color(c, .20f * on), new Color(c, .20f * on), no, no]);
        }
        if (_press > .01f) DrawRect(new Rect2(1, 1, Size.X - 2, Size.Y - 2), new Color(.8f, .92f, 1, .35f * _press));
    }
}
