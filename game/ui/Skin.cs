using System;
using Godot;

namespace Space4X.Game;

/// <summary>
/// The look of the interface: a star atlas in ink and brass. Every colour, letter and shape of it is here. Brass means chosen or valuable; the frame takes the colour and the
/// pattern of the species that is played.
/// </summary>
public static class Skin
{
    /// <summary>Body text, second text, headings and what is worth looking at. On the dark glass they have a contrast of 14, 8, 11 and 13 to 1.</summary>
    public static readonly Color Ivory = new("e9e6dc"), Mute = new("aeb3c4"), Title = new("f0d5a0"), Gold = new("ffd27a"), Brass = new("b08d57"), Ink = new("0a0d17");
    private static readonly Color[] Kin = [new("7f9bff"), new("ff9358"), new("86cf62"), new("58c6cc")]; // sedari, okhul, velim, tarrow

    public static int Species { get; private set; }
    public static Color Accent => Kin[Species];
    /// <summary>Another species is played: every frame changes its colour and pattern.</summary>
    public static event Action? Changed;
    public static void Wear(int species) { if (Species == species) return; Species = species; Changed?.Invoke(); }

    private static Font? _body, _head, _wide;
    public static Font Body => _body ??= Load("Inter-Variable", 500, 0);
    /// <summary>Headings, buttons and figures.</summary>
    public static Font Head => _head ??= Load("Rajdhani-SemiBold", 0, 0);
    /// <summary>The name of the game.</summary>
    public static Font Wide => _wide ??= Load("Rajdhani-SemiBold", 0, 9);

    private static Font Load(string file, int weight, int spread)
    {
        var tag = TextServerManager.GetPrimaryInterface(); var f = new FontVariation { BaseFont = GD.Load<FontFile>($"res://fonts/{file}.ttf"), Fallbacks = [ThemeDB.FallbackFont], SpacingGlyph = spread, OpentypeFeatures = new Godot.Collections.Dictionary { { tag.NameToTag("tnum"), 1 } } };
        if (weight > 0) f.VariationOpentype = new Godot.Collections.Dictionary { { tag.NameToTag("wght"), weight } }; return f;
    }

    /// <summary>A plate with two corners cut off, like the labels of an old instrument.</summary>
    public static StyleBoxFlat Plate(Color body, Color edge, int cut = 8, int side = 9, int top = 3) => new()
    {
        BgColor = body, BorderColor = edge, CornerRadiusTopLeft = cut, CornerRadiusBottomRight = cut, CornerDetail = 1, AntiAliasingSize = .7f,
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1, ContentMarginLeft = side, ContentMarginRight = side, ContentMarginTop = top, ContentMarginBottom = top,
    };

    public static Theme Make()
    {
        var t = new Theme { DefaultFont = Body, DefaultFontSize = 15 }; StyleBox none = new StyleBoxEmpty(); void Boxes(string type, StyleBox box, params string[] names) { foreach (string n in names) t.SetStylebox(n, type, box); }
        t.SetColor("font_color", "Label", Ivory); t.SetFont("font", "Button", Head); t.SetFontSize("font_size", "Button", 17);
        Boxes("TooltipPanel", Plate(new Color("10131f", .97f), Brass, 9, 12, 8), "panel"); t.SetColor("font_color", "TooltipLabel", Ivory); t.SetFontSize("font_size", "TooltipLabel", 14);
        foreach (string bar in new[] { "VScrollBar", "HScrollBar" })
        {
            StyleBoxFlat Grip(Color c) { var b = new StyleBoxFlat { BgColor = c, ContentMarginLeft = 3, ContentMarginRight = 3, ContentMarginTop = 3, ContentMarginBottom = 3 }; b.SetCornerRadiusAll(3); return b; }
            Boxes(bar, Grip(new Color(1, 1, 1, .05f)), "scroll", "scroll_focus"); Boxes(bar, Grip(new Color(Brass, .60f)), "grabber"); Boxes(bar, Grip(Gold), "grabber_highlight", "grabber_pressed");
        }
        StyleBoxFlat Rail(Color c) { var b = new StyleBoxFlat { BgColor = c, ContentMarginTop = 2, ContentMarginBottom = 2 }; b.SetCornerRadiusAll(2); return b; }
        Boxes("HSlider", Rail(new Color(1, 1, 1, .12f)), "slider"); Boxes("HSlider", Rail(Brass), "grabber_area"); Boxes("HSlider", Rail(Gold), "grabber_area_highlight");
        Boxes("LineEdit", Plate(new Color("0d111d", .9f), new Color(Brass, .55f), 7, 9), "normal"); Boxes("LineEdit", Plate(new Color("141a2b", .95f), Gold, 7, 9), "focus"); t.SetColor("font_color", "LineEdit", Ivory); Boxes("TextEdit", Plate(new Color("0d111d", .9f), new Color(Brass, .55f), 9, 10, 8), "normal"); Boxes("TextEdit", Plate(new Color("141a2b", .95f), Gold, 9, 10, 8), "focus");
        Boxes("Tree", none, "panel", "focus"); foreach (string k in new[] { "title_button_normal", "title_button_hover", "title_button_pressed" }) t.SetStylebox(k, "Tree", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = new Color(Brass, .6f), BorderWidthBottom = 1, ContentMarginBottom = 4, ContentMarginTop = 4 });
        t.SetFont("title_button_font", "Tree", Head); t.SetFontSize("title_button_font_size", "Tree", 16); t.SetColor("title_button_color", "Tree", Title); t.SetColor("font_color", "Tree", Ivory); Boxes("Tree", new StyleBoxFlat { BgColor = new Color(Brass, .28f) }, "selected", "selected_focus"); t.SetColor("guide_color", "Tree", new Color(1, 1, 1, .05f));
        return t;
    }
}

/// <summary>A heading with a brass mark before it and a line that runs to the edge.</summary>
public partial class Heading : Label
{
    public Heading() { MouseFilter = MouseFilterEnum.Ignore; AutowrapMode = TextServer.AutowrapMode.WordSmart; SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeFontOverride("font", Skin.Head); AddThemeFontSizeOverride("font_size", 25); AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = 19 }); }
    public void Set(string text, Color color) { if (Text != text) Text = text; AddThemeColorOverride("font_color", color); }
    public override void _Draw()
    {
        float y = 17, w = 19 + Skin.Head.GetStringSize(Text, fontSize: 25).X + 12; var c = Skin.Brass; DrawColoredPolygon([new(0, y), new(5, y - 7), new(10, y), new(5, y + 7)], c); DrawColoredPolygon([new(3, y), new(5, y - 3), new(7, y), new(5, y + 3)], Skin.Ink);
        if (w > Size.X - 24) return; var no = new Color(c, 0); DrawPolygon([new(w, y), new(Size.X, y), new(Size.X, y + 1), new(w, y + 1)], [c, no, no, c]); for (int i = 0; i < 5; i++) DrawLine(new(w + i * 7, y - (i == 0 ? 5 : 3)), new(w + i * 7, y), new Color(c, .8f - .15f * i));
    }
}

/// <summary>The year as an orbit: a small world goes round once, and leaves the months behind it.</summary>
public partial class YearDial : Control
{
    private float _goal, _now, _time; private bool _runs;
    public YearDial() { CustomMinimumSize = new Vector2(34, 34); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public void Set(int day, bool runs) { _goal = day / 360f; _runs = runs; }
    public override void _Process(double delta) { _time += (float)delta; _now = Mathf.Abs(_goal - _now) > 3 ? _goal : Mathf.Lerp(_now, _goal, 1 - Mathf.Exp(-9 * (float)delta)); if (IsVisibleInTree()) QueueRedraw(); }
    public override void _Draw()
    {
        var m = Size / 2; float r = 14, a = (_now % 1) * Mathf.Tau - Mathf.Pi / 2; for (int i = 0; i < 12; i++) { var d = Vector2.FromAngle(i * Mathf.Tau / 12 - Mathf.Pi / 2); DrawLine(m + d * (r - (i % 3 == 0 ? 4 : 2)), m + d * r, new Color(Skin.Brass, i / 12f <= _now % 1 ? 1 : .4f), 1, true); }
        DrawArc(m, r + 1.5f, 0, Mathf.Tau, 48, new Color(Skin.Brass, .55f), 1, true); DrawArc(m, r + 1.5f, -Mathf.Pi / 2, a, 48, Skin.Gold, 1.8f, true);
        float beat = _runs ? .5f + .5f * Mathf.Sin(_time * 3) : .2f; DrawCircle(m, 5.5f + beat, new Color(Skin.Gold, .18f), true, -1, true); DrawCircle(m, 3.2f, Skin.Gold, true, -1, true); var at = m + Vector2.FromAngle(a) * (r + 1.5f); DrawCircle(at, 3.4f, Skin.Ink, true, -1, true); DrawCircle(at, 2.5f, Skin.Accent.Lightened(.35f), true, -1, true);
    }
}
