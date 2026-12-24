using System;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Start and pause menu.</summary>
public partial class Menu : PanelContainer
{
    public event Action<Setup, bool>? Started; // true to play, false to watch
    public event Action<string>? Chosen;       // continue, back, save, load, language, quit
    public bool Playing, HasAutosave, HasSave;
    public string Message = "";

    private readonly Page _page = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = new Vector2(150, 32), MaxLength = 18 };
    private readonly Content _content;
    private int _species, _systems = 100, _rivals = 3;

    public Menu(Content content)
    {
        _content = content; _seed.Text = (GD.Randi() % 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var box = new StyleBoxFlat { BgColor = new Color("10141f"), BorderColor = new Color("33415f") }; box.SetBorderWidthAll(1); box.SetCornerRadiusAll(10); box.SetContentMarginAll(20); AddThemeStyleboxOverride("panel", box);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; AddChild(scroll);
        var all = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; scroll.AddChild(all); all.AddChild(_page);
        var line = new HBoxContainer(); all.AddChild(line); line.AddChild(_seedLabel); line.AddChild(_seed); all.AddChild(_bottom);
    }

    private readonly Label _seedLabel = new();
    private readonly Page _bottom = new();

    public void Refresh()
    {
        var p = _page; p.Begin(); p.Text(Texts.Get("title"), Colors.White, 30);
        var go = new System.Collections.Generic.List<Act>();
        if (Playing) go.Add(new(Texts.Get("back"), () => Chosen?.Invoke("back"))); else if (HasAutosave) go.Add(new(Texts.Get("continue"), () => Chosen?.Invoke("continue")));
        if (Playing) go.Add(new(Texts.Get("save"), () => Chosen?.Invoke("save")));
        go.Add(new(Texts.Get("load"), () => Chosen?.Invoke("load"), HasSave)); go.Add(new(Texts.Get("language"), () => Chosen?.Invoke("language"))); go.Add(new(Texts.Get("quit"), () => Chosen?.Invoke("quit")));
        p.Buttons([.. go]); if (Message.Length > 0) p.Text(Message, new Color("ffcf70")); p.Line();
        p.Title(Texts.Get("choose"));
        p.Buttons([.. Enumerable.Range(0, _content.Species.Length).Select(i => new Act(Texts.Get("empire." + i), () => { _species = i; Refresh(); }, On: _species == i))]);
        var s = _content.Species[_species]; static string Sign(int v) => (v - 100).ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture) + " %";
        p.Note(Texts.Get("traits", Sign(s.Growth), Sign(s.Food), Sign(s.Ore), Sign(s.Power), Sign(s.Insight)));
        p.Text(Texts.Get("size")); p.Buttons([.. new[] { 60, 100, 200, 300 }.Select(n => new Act(n.ToString(System.Globalization.CultureInfo.InvariantCulture), () => { _systems = n; Refresh(); }, On: _systems == n))]);
        p.Text(Texts.Get("rivals")); p.Buttons([.. new[] { 1, 2, 3, 5, 7 }.Select(n => new Act(n.ToString(System.Globalization.CultureInfo.InvariantCulture), () => { _rivals = n; Refresh(); }, On: _rivals == n))]);
        p.End(); _seedLabel.Text = Texts.Get("seed.label");
        var b = _bottom; b.Begin(); b.Buttons(new Act(Texts.Get("start"), () => Go(true), On: true), new Act(Texts.Get("watch"), () => Go(false))); b.Note(Texts.Get("autosaved")); b.End();
    }

    /// <summary>Any text works as a galaxy number, so a typing mistake never stops the player.</summary>
    private void Go(bool play)
    {
        string text = _seed.Text.Trim(); ulong seed = ulong.TryParse(text, out ulong n) ? n : IntMath.Hash(System.Text.Encoding.UTF8.GetBytes(text));
        Started?.Invoke(new Setup(seed, _systems, _rivals + 1, play ? _species : 0), play);
        _seed.Text = (GD.Randi() % 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
