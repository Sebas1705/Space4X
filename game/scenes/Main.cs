using System;
using System.Globalization;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The viewer: controls on top, the map, and a side panel with empires, the chosen system and news.</summary>
public partial class Main : Control
{
    private const string SavePath = "user://game.sav";
    private SimHost _host = null!;
    private Snapshot? _shown;
    private GalaxyMap _map = null!;
    private Label _date = null!, _status = null!, _system = null!, _news = null!, _titleEmpires = null!, _titleNews = null!, _titleSystem = null!;
    private GridContainer _table = null!;
    private Control _side = null!;
    private readonly Button[] _speeds = new Button[SimHost.Speeds.Length];
    private Button _new = null!, _save = null!, _load = null!, _language = null!;
    private double _sinceText;
    private string? _error;

    public override void _Ready()
    {
        Texts.Language = OS.GetLocaleLanguage() == "es" ? "es" : "en";
        _host = new SimHost(new Setup(1));
        Build(); FitScale(); GetWindow().SizeChanged += FitScale; Retext(); SetSpeed(2);
        if (OS.GetCmdlineUserArgs().Contains("--check")) _ = Check();
    }

    public override void _ExitTree() => _host.Dispose();

    /// <summary>Text keeps its physical size on large screens, and the interface shrinks a little on very small ones.</summary>
    private void FitScale() { var s = GetWindow().Size; GetWindow().ContentScaleFactor = Mathf.Clamp(Mathf.Min(s.X / 1600f, s.Y / 900f), 0.85f, 3f); }

    private void Build()
    {
        var root = new VBoxContainer(); root.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(root);
        var barBox = new PanelContainer(); root.AddChild(barBox);
        var bar = new HFlowContainer(); bar.AddThemeConstantOverride("h_separation", 6); barBox.AddChild(bar);
        for (int i = 0; i < _speeds.Length; i++) { int n = i; bar.AddChild(_speeds[i] = Button(() => SetSpeed(n))); _speeds[i].ToggleMode = true; }
        bar.AddChild(_date = new Label { CustomMinimumSize = new Vector2(230, 0), HorizontalAlignment = HorizontalAlignment.Center });
        bar.AddChild(_new = Button(NewGalaxy));
        bar.AddChild(_save = Button(() => { _host.Save(ProjectSettings.GlobalizePath(SavePath)); Say(Texts.Get("saved")); }));
        bar.AddChild(_load = Button(() => { _host.Load(ProjectSettings.GlobalizePath(SavePath)); Say(Texts.Get("loaded")); }));
        bar.AddChild(_language = Button(() => { Texts.Language = Texts.Language == "es" ? "en" : "es"; Retext(); }));
        bar.AddChild(_status = new Label());

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; root.AddChild(body);
        body.AddChild(_map = new GalaxyMap { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill });
        _map.Picked += s => { _map.Selected = s; WriteTexts(); };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(430, 0) }; body.AddChild(_side = panel);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; panel.AddChild(scroll);
        var side = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; side.AddThemeConstantOverride("separation", 8);
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; foreach (string m in new[] { "left", "top", "right", "bottom" }) margin.AddThemeConstantOverride("margin_" + m, 12);
        scroll.AddChild(margin); margin.AddChild(side);
        side.AddChild(_titleEmpires = Title()); side.AddChild(_table = new GridContainer { Columns = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill }); _table.AddThemeConstantOverride("h_separation", 10);
        side.AddChild(_titleSystem = Title()); side.AddChild(_system = Text());
        side.AddChild(_titleNews = Title()); side.AddChild(_news = Text());
    }

    private static Button Button(Action action) { var b = new Button { CustomMinimumSize = new Vector2(0, 34) }; b.Pressed += action; return b; }
    private static Label Title() { var l = new Label(); l.AddThemeFontSizeOverride("font_size", 19); l.AddThemeColorOverride("font_color", new Color("9fc7ff")); return l; }
    private static Label Text() { var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill }; l.AddThemeFontSizeOverride("font_size", 15); return l; }

    private void NewGalaxy() { _map.Selected = -1; _map.ResetView(); _host.NewGame(new Setup((ulong)(GD.Randi() % 1_000_000))); Say(""); }
    private void Say(string text) { _status.Text = text; _error = null; }
    private void SetSpeed(int n) { _host.Speed = n; for (int i = 0; i < _speeds.Length; i++) _speeds[i].SetPressedNoSignal(i == n); }

    private void Retext()
    {
        _speeds[0].Text = Texts.Get("pause"); for (int i = 1; i < _speeds.Length; i++) _speeds[i].Text = Texts.Get("speed." + i);
        _new.Text = Texts.Get("new"); _save.Text = Texts.Get("save"); _load.Text = Texts.Get("load"); _language.Text = Texts.Get("language");
        _titleEmpires.Text = Texts.Get("empires"); _titleNews.Text = Texts.Get("news"); _status.Text = ""; _error = null;
        if (_shown is not null) WriteTexts();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (k.Keycode == Key.Space) SetSpeed(_host.Speed == 0 ? 2 : 0);
        else if (k.Keycode is >= Key.Key1 and <= Key.Key4) SetSpeed((int)(k.Keycode - Key.Key0));
    }

    public override void _Process(double delta)
    {
        _sinceText += delta;
        if (_host.Error is { } error && error != _error) { _status.Text = Texts.Get("error", error); _error = error; }
        var now = _host.Current; bool other = _shown is null || now.Game != _shown.Game;
        if (other) _map.Selected = -1;
        bool news = !ReferenceEquals(now, _shown); _map.View = _shown = now;
        _map.QueueRedraw();
        // Nobody can read numbers that change sixty times a second.
        if (other || (news && _sinceText > 0.2)) WriteTexts();
    }

    private void WriteTexts()
    {
        var v = _shown!; _sinceText = 0; int d = v.Day;
        _date.Text = Texts.Get("date", d / 360 + 1, d % 360 / 30 + 1, d % 30 + 1);

        int cells = (v.Empires.Length + 1) * 5;
        while (_table.GetChildCount() < cells) { var l = new Label(); l.AddThemeFontSizeOverride("font_size", 14); if (_table.GetChildCount() % 5 == 0) { l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; } else l.HorizontalAlignment = HorizontalAlignment.Right; _table.AddChild(l); }
        string[] heads = ["col.empire", "col.systems", "col.pop", "col.navy", "col.tech"];
        for (int c = 0; c < 5; c++) Cell(0, c, Texts.Get(heads[c]), new Color("8f9ab3"));
        foreach (var e in v.Empires)
        {
            var color = e.Alive ? GalaxyMap.ColorOf(e.Id) : new Color("6c7489");
            string[] row = [$"{GalaxyMap.Mark(e.Id)} {Texts.Empire(v, e.Id)}", e.Alive ? e.Systems.ToString(CultureInfo.InvariantCulture) : "–", Texts.Short(e.Population), Texts.Short(e.Navy / 1000), e.Techs.ToString(CultureInfo.InvariantCulture)];
            if (!e.Alive) row[4] = Texts.Get("fallen");
            for (int c = 0; c < 5; c++) Cell(e.Id + 1, c, row[c], color);
        }
        for (int i = 0; i < _table.GetChildCount(); i++) _table.GetChild<Label>(i).Visible = i < cells;

        _titleSystem.Text = _map.Selected < 0 ? Texts.Get("system") : Texts.SystemName(v.Seed, _map.Selected);
        _system.Text = _map.Selected < 0 ? Texts.Get("hint") : Describe(v, _map.Selected);
        _news.Text = string.Join("\n", v.News.Reverse().Select(n => (n, text: Texts.News(v, n))).Where(x => x.text is not null).Take(14).Select(x => $"{x.n.Day / 360 + 1}: {x.text}"));
    }

    private void Cell(int row, int column, string text, Color color) { var l = _table.GetChild<Label>(row * 5 + column); l.Text = text; l.AddThemeColorOverride("font_color", color); }

    private static string Describe(Snapshot v, int id)
    {
        var s = v.Systems[id]; var lines = new System.Collections.Generic.List<string> { s.Owner < 0 ? Texts.Get("free") : Texts.Get("owner", Texts.Empire(v, s.Owner)) };
        if (s.Owner >= 0 && v.Empires[s.Owner] is var e && e.Capital == id)
        {
            lines.Add(Texts.Get("stock", Texts.Short(e.Stock[0] / 1000), Texts.Short(e.Stock[1] / 1000), Texts.Short(e.Stock[2] / 1000)));
            if (e.Enemies.Length > 0) lines.Add(Texts.Get("wars", string.Join(", ", e.Enemies.Select(x => Texts.Empire(v, x)))));
        }
        if (s.SiegePercent > 0 && s.SiegeBy >= 0) lines.Add(Texts.Get("siege", Texts.Empire(v, s.SiegeBy), s.SiegePercent));
        foreach (var c in v.Colonies.Where(c => c.System == id))
        {
            lines.Add(""); lines.Add(Texts.Get("colony", Texts.Short(c.Population), c.Size, c.Habitability)); lines.Add(Texts.Get("mood", c.Stability, c.AutonomistPercent));
            lines.Add(Texts.Get("facilities", c.Facilities[0], c.Facilities[1], c.Facilities[2], c.Facilities[3]));
            lines.Add(Texts.Get("governor", Texts.Get("policy." + (int)c.Policy), Texts.Get("reason." + (int)c.Reason)));
        }
        if (s.Colonies == 0) lines.Add(Texts.Get("nocolonies"));
        foreach (var f in v.Fleets.Where(f => f.From == id && f.To == id)) lines.Add(Texts.Get("fleet", Texts.Empire(v, f.Owner), f.Ships[0], f.Ships[1], f.Ships[2], f.Supply));
        return string.Join("\n", lines);
    }

    // ---- self-check: godot --path game -- --check [--out folder] ----------------------------------------------------------------

    private async System.Threading.Tasks.Task Check()
    {
        var args = OS.GetCmdlineUserArgs(); int at = Array.IndexOf(args, "--out"); string? folder = at >= 0 ? args[at + 1] : null; int bad = 0;
        async System.Threading.Tasks.Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        void Expect(bool ok, string what) { GD.Print($"{(ok ? "ok    " : "FAILED")} {what}"); if (!ok) bad++; }
        async System.Threading.Tasks.Task Click(Vector2 p)
        {
            foreach (bool down in new[] { true, false }) { GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = p, GlobalPosition = p }, true); await Frames(1); }
        }
        try
        {
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            SetSpeed(4); while (_host.Current.Day < 45 * 360) await Frames(1);
            Expect(true, $"year 45 reached with {_host.Current.Fleets.Length} fleets");
            ulong t0 = Time.GetTicksUsec(); await Frames(600); double ms = (Time.GetTicksUsec() - t0) / 600_000.0; Expect(ms < 16.6, FormattableString.Invariant($"at maximum speed a frame takes {ms:F2} ms on average"));
            _speeds[0].EmitSignal(BaseButton.SignalName.Pressed); await Frames(10); int day = _host.Current.Day; await Frames(120); Expect(day == _host.Current.Day, "the pause button stops the game");
            foreach (var size in new[] { new Vector2I(1024, 600), new Vector2I(1280, 720), new Vector2I(1920, 1080), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
            {
                GetWindow().Size = size; await Frames(4); Texts.Language = language; Retext();
                int capital = _host.Current.Empires.First(e => e.Alive).Capital; _map.Selected = -1; await Click(_map.GlobalPosition + _map.PositionOf(capital)); await Frames(3);
                Expect(_map.Selected == capital, $"{size.X}x{size.Y} {language}: a click chooses the capital");
                var screen = GetViewportRect(); Expect(screen.Encloses(_side.GetGlobalRect()) && screen.Encloses(_map.GetGlobalRect()) && _map.Size.X > screen.Size.X / 2, $"{size.X}x{size.Y} {language}: map and panel fit");
                var cut = _table.GetChildren().Concat(new Node[] { _date }).OfType<Label>().Where(l => l.Visible && l.GetThemeFont("font").GetStringSize(l.Text, fontSize: l.GetThemeFontSize("font_size")).X > l.Size.X + 1).Select(l => l.Text).ToArray();
                Expect(cut.Length == 0, $"{size.X}x{size.Y} {language}: no text is cut {string.Join(" | ", cut)}");
                if (folder is not null) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{folder}/{size.X}x{size.Y}-{language}.png"); }
            }
            string file = System.IO.Path.GetTempFileName(); int saved = _host.Current.Day; _host.Save(file); _host.NewGame(new Setup(77, 300, 8)); await Frames(30);
            Expect(_shown!.Seed == 77 && _shown.Empires.Length == 8 && _map.Selected == -1, "a new galaxy of 300 systems replaces the old one");
            SetSpeed(4); while (_host.Current.Day < 40 * 360) await Frames(1);
            t0 = Time.GetTicksUsec(); await Frames(600); ms = (Time.GetTicksUsec() - t0) / 600_000.0; Expect(ms < 16.6, FormattableString.Invariant($"300 systems and 8 empires at maximum speed: {ms:F2} ms"));
            SetSpeed(0); await Frames(20); if (folder is not null) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{folder}/300-systems.png"); }
            _host.Load(file); await Frames(30); Expect(_shown!.Day == saved && _host.Error is null, "loading brings the first galaxy back"); System.IO.File.Delete(file);
            _host.Load(file); await Frames(30); Expect(_host.Error is not null && _status.Text.Length > 0 && _shown!.Day == saved, "a missing file is reported and the game goes on");
        }
        catch (Exception e) { Expect(false, e.ToString()); }
        GD.Print(bad == 0 ? "CHECK PASSED" : $"CHECK FAILED: {bad}"); GetTree().Quit(bad == 0 ? 0 : 1);
    }
}
