using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>Somebody at the table: a living portrait beside a name and what they bring.</summary>
public partial class PersonRow : HBoxContainer
{
    private readonly Showcase _portrait = new() { CustomMinimumSize = new Vector2(104, 116), SizeFlagsHorizontal = SizeFlags.ShrinkBegin }; private readonly Label[] _lines = [.. Enumerable.Range(0, 4).Select(i => new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore })]; private static readonly int[] Sizes = [19, 14, 15, 14];
    public PersonView? Who { get; private set; }

    public PersonRow()
    {
        AddThemeConstantOverride("separation", 10); SizeFlagsHorizontal = SizeFlags.ExpandFill; AddChild(_portrait); var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; words.AddThemeConstantOverride("separation", 2); AddChild(words);
        for (int i = 0; i < 4; i++) { _lines[i].AddThemeFontSizeOverride("font_size", Sizes[i]); words.AddChild(_lines[i]); }
    }

    public void Set(PersonView who, int empire, string name, string note, string gives, string creed, Color ink)
    {
        if (Who is { } was && was.Face == who.Face && was.Skill < who.Skill) _portrait.React(Skin.Gold); Who = who; _portrait.Meet(who, empire); _portrait.Feel(Feelings.Of(who)); (string, Color)[] all = [(name, Colors.White), (note, Skin.Mute), (gives, new Color("8fe3a4")), (creed, ink)];
        for (int i = 0; i < 4; i++) { string t = all[i].Item1.Replace(" %", "\u00a0%"); if (_lines[i].Text != t) _lines[i].Text = t; _lines[i].AddThemeColorOverride("font_color", all[i].Item2); }
    }
}

/// <summary>People side by side to choose from: a portrait, a name, lines about them and buttons.</summary>
public partial class PeopleRow : HBoxContainer
{
    public PeopleRow() { SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 18); }

    public void Set(int empire, int height, (PersonView Who, string Name, (string Text, Color Ink)[] Lines, Act[] Acts)[] all)
    {
        while (GetChildCount() < all.Length)
        {
            var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1 }; c.AddThemeConstantOverride("separation", 3); AddChild(c); c.AddChild(new Showcase()); c.AddChild(Line(19)); var lines = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; lines.AddThemeConstantOverride("separation", 2); c.AddChild(lines); c.AddChild(new ButtonRow { Alignment = FlowContainer.AlignmentMode.Center });
        }
        for (int i = 0; i < GetChildCount(); i++)
        {
            var c = GetChild<Control>(i); c.Visible = i < all.Length; if (!c.Visible) continue; var x = all[i]; var s = c.GetChild<Showcase>(0); s.CustomMinimumSize = new Vector2(0, height); s.Meet(x.Who, empire, all.Length == 2 ? i == 0 ? 1 : -1 : 0); s.Feel(all.Length == 2 ? Feeling.Angry : Feelings.Of(x.Who)); c.GetChild<Label>(1).Text = x.Name; var lines = c.GetChild(2);
            while (lines.GetChildCount() < x.Lines.Length) lines.AddChild(Line(14)); for (int l = 0; l < lines.GetChildCount(); l++) { var at = lines.GetChild<Label>(l); at.Visible = l < x.Lines.Length; if (!at.Visible) continue; string t = x.Lines[l].Text.Replace(" %", "\u00a0%"); if (at.Text != t) at.Text = t; at.AddThemeColorOverride("font_color", x.Lines[l].Ink); }
            c.GetChild<ButtonRow>(3).Set(x.Acts);
        }
    }

    private static Label Line(int size) { var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(150, 0) }; l.AddThemeFontSizeOverride("font_size", size); return l; }
}
