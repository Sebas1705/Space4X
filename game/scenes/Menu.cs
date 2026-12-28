using System;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Start and pause menu.</summary>
public partial class Menu : Glass
{
    public event Action<Setup, bool>? Started; // true to play, false to watch
    public event Action<string>? Chosen;       // continue, back, save, load, language, quit
    /// <summary>Another quality of the picture: -1 lets the game choose.</summary>
    public event Action<int>? Fine; public Func<int> Quality = () => -1; public Func<bool> Full = () => false;
    public bool Playing, HasAutosave, HasSave;
    public string Message = "";
    /// <summary>What Main writes near the top, and among the settings.</summary>
    public Action<Page>? Notice, Settings;

    private readonly Page _page = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = new Vector2(150, 32), MaxLength = 18 };
    private readonly Content _content;
    /// <summary>The species that is chosen has changed.</summary>
    public event Action<int>? Met;
    public int Species => _species;
    private int _species, _state, _past, _systems = 100, _rivals = 3;

    private readonly Audio _audio;
    public Menu(Content content, Audio audio) : base(new VBoxContainer(), 24, dark: .70f)
    {
        _content = content; _audio = audio; _seed.Text = (GD.Randi() % 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var frame = GetChild<VBoxContainer>(0); frame.AddThemeConstantOverride("separation", 10); var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; frame.AddChild(scroll);
        var all = _all = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; all.MinimumSizeChanged += () => Resettled?.Invoke(); scroll.AddChild(all); all.AddChild(_page);
        var line = new HBoxContainer(); all.AddChild(line); line.AddChild(_seedLabel); line.AddChild(_seed); frame.AddChild(_bottom); // the way to begin is always in sight
    }

    public event Action? Resettled;
    /// <summary>The height that shows everything.</summary>
    public float Tall => _all.GetCombinedMinimumSize().Y + _bottom.GetCombinedMinimumSize().Y + 60;
    private readonly VBoxContainer _all;
    private readonly Label _seedLabel = new();
    private readonly Page _bottom = new();

    public void Refresh()
    {
        var p = _page; p.Begin(); p.Hero(new Sight("emblem", "sign" + _species, [("shape", _species)], [("tint", Looks.Of(0))]), Texts.Get("title"), Texts.Get("empire." + _species), size: 74, font: 34);
        var go = new System.Collections.Generic.List<Act>();
        if (Playing) go.Add(new(Texts.Get("back"), () => Chosen?.Invoke("back"))); else if (HasAutosave) go.Add(new(Texts.Get("continue"), () => Chosen?.Invoke("continue")));
        if (Playing) go.Add(new(Texts.Get("save"), () => Chosen?.Invoke("save")));
        go.Add(new(Texts.Get("load"), () => Chosen?.Invoke("load"), HasSave)); go.Add(new(Texts.Get("language"), () => Chosen?.Invoke("language"))); go.Add(new(Texts.Get("say"), () => Chosen?.Invoke("say"))); go.Add(new(Texts.Get("quit"), () => Chosen?.Invoke("quit")));
        p.Buttons([.. go]); if (Message.Length > 0) p.Text(Message, new Color("ffcf70")); Notice?.Invoke(p);
        p.Slide(Texts.Get("music"), _audio.Mute ? 0 : _audio.Music, v => { Hear(); _audio.Music = v; Chosen?.Invoke("sound"); }); p.Slide(Texts.Get("effects"), _audio.Mute ? 0 : _audio.Effects, v => { Hear(); _audio.Effects = v; _audio.Press("ui.star"); Chosen?.Invoke("sound"); });
        p.Text(Texts.Get("picture")); p.Buttons([.. new[] { -1, 0, 1, 2 }.Select(n => new Act(Texts.Get("picture." + n), () => Fine?.Invoke(n), On: Quality() == n, Tip: Texts.Get(n < 0 ? "picture.auto" : "picture.tip"))), new Act(Texts.Get("full"), () => Chosen?.Invoke("full"), On: Full(), Tip: "F11")]); Settings?.Invoke(p); p.Line();
        p.Title(Texts.Get("choose"));
        p.Beings([.. _content.Species.Select(x => (x.Id, Texts.Get("being." + x.Id)))], _species, i => { _species = i; Refresh(); });
        var s = _content.Species[_species]; static string Sign(int v) => (v - 100).ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture) + " %";
        p.Text(Texts.Get("rule." + s.Trait), Skin.Gold, 17); p.Note(Texts.Get($"being.{s.Id}.text")); p.Text(SpeciesTexts.Rule(_content, _species));
        p.Note(Texts.Get("traits", Sign(s.Growth), Sign(s.Food), Sign(s.Ore), Sign(s.Power), Sign(s.Insight)));
        p.Title(Texts.Get("state.choose")); p.Cards(0, [.. _content.States.Select((x, i) => (States.Model(x.Id), StateTexts.Name(x.Id), Texts.Get($"state.{x.Id}.text"), new[] { new Act(Texts.Get("state.take"), () => { _state = i; Refresh(); }, On: _state == i) }))]);
        p.Text(StateTexts.Rule(_content, (State)_state)); p.Note(StateTexts.Also(_content, (State)_state));
        var from = (Past)_past; p.Title(Texts.Get("past.choose")); p.Cards(0, [.. _content.Pasts.Select((x, i) => (Pasts.Model(x.Id), PastTexts.Name(x.Id), PastTexts.About(x.Id), new[] { new Act(Texts.Get("past.take"), () => { _past = i; Refresh(); }, On: _past == i) }))]);
        p.Text(PastTexts.Rule(_content, from)); if (PastTexts.Also(_content, from) is { Length: > 0 } also) p.Note(also); p.Note(PastTexts.Story(_content, from));
        p.Text(Texts.Get("size")); p.Buttons([.. new[] { 60, 100, 200, 300 }.Select(n => new Act(n.ToString(System.Globalization.CultureInfo.InvariantCulture), () => { _systems = n; Refresh(); }, On: _systems == n))]);
        p.Text(Texts.Get("rivals")); p.Buttons([.. new[] { 1, 2, 3, 5, 7 }.Select(n => new Act(n.ToString(System.Globalization.CultureInfo.InvariantCulture), () => { _rivals = n; Refresh(); }, On: _rivals == n))]);
        p.End(); Met?.Invoke(_species); _seedLabel.Text = Texts.Get("seed.label");
        var b = _bottom; b.Begin(); b.Buttons(new Act(Texts.Get("start"), () => Go(true), On: true), new Act(Texts.Get("watch"), () => Go(false))); b.Note(Texts.Get("autosaved")); b.End();
    }

    /// <summary>Whoever moves a volume wants to hear it.</summary>
    private void Hear() { if (!_audio.Mute) return; _audio.Mute = false; Callable.From(Refresh).CallDeferred(); }

    public void Pick(int species) { _species = species; Refresh(); }

    /// <summary>Any text works as a galaxy number, so a typing mistake never stops the player.</summary>
    private void Go(bool play)
    {
        string text = _seed.Text.Trim(); ulong seed = ulong.TryParse(text, out ulong n) ? n : IntMath.Hash(System.Text.Encoding.UTF8.GetBytes(text));
        Started?.Invoke(new Setup(seed, _systems, _rivals + 1, play ? _species : 0, play ? _state : 0, FirstPast: play ? _past : Setup.AnyPast), play);
        _seed.Text = (GD.Randi() % 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
