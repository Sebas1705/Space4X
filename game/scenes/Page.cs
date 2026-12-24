using System;
using System.Linq;
using Godot;

namespace Space4X.Game;

/// <summary>A button of a page. <paramref name="Tip"/> explains it, or why it is off.</summary>
public sealed record Act(string Text, Action Do, bool Enabled = true, bool On = false, string? Tip = null);

/// <summary>
/// Content that is described again on every refresh and reuses its controls, so nothing flickers and a button is never replaced while it is being pressed.
/// </summary>
public partial class Page : VBoxContainer
{
    private int _at;

    public Page() { AddThemeConstantOverride("separation", 6); SizeFlagsHorizontal = SizeFlags.ExpandFill; }

    public void Begin() => _at = 0;
    public void End() { while (GetChildCount() > _at) { var c = GetChild(_at); RemoveChild(c); c.QueueFree(); } }

    private T Next<T>() where T : Control, new()
    {
        if (_at < GetChildCount() && GetChild(_at) is T t) { _at++; return t; }
        t = new T(); AddChild(t); MoveChild(t, _at++); return t;
    }

    public void Text(string text, Color? color = null, int size = 15)
    {
        var l = Next<Label>(); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (l.Text != text) l.Text = text;
        l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", color ?? new Color("dfe4ef"));
    }

    public void Title(string text, Color? color = null) => Text(text, color ?? new Color("9fc7ff"), 19);
    public void Note(string text) => Text(text, new Color("98a2ba"), 14);
    public void Line() => Next<HSeparator>();
    public void Bar(double percent) { var b = Next<ProgressBar>(); b.Value = percent; b.CustomMinimumSize = new Vector2(0, 18); }
    public void Buttons(params Act[] acts) => Next<ButtonRow>().Set(acts);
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
    private Action? _do, _held;

    public ActButton()
    {
        ToggleMode = true; FocusMode = FocusModeEnum.None; // the space bar belongs to the pause
        CustomMinimumSize = new Vector2(0, 32);
        AddThemeFontSizeOverride("font_size", 14);
        foreach (var (state, colour) in new[] { ("normal", "222a3d"), ("hover", "31405f"), ("pressed", "2f6db3"), ("hover_pressed", "3a7dc6"), ("disabled", "171b27") })
        {
            var box = new StyleBoxFlat { BgColor = new Color(colour), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 4 };
            box.SetCornerRadiusAll(5); AddThemeStyleboxOverride(state, box);
        }
        // The action is the one on the button when the mouse went down, even if the page changes before it goes up.
        ButtonDown += () => _held = _do; Pressed += () => { SetPressedNoSignal(!ButtonPressed); _held?.Invoke(); };
    }

    public void Set(Act a)
    {
        _do = a.Do; if (Text != a.Text) Text = a.Text; if (Disabled == a.Enabled) Disabled = !a.Enabled;
        TooltipText = a.Tip ?? ""; if (ButtonPressed != a.On) SetPressedNoSignal(a.On);
    }
}
