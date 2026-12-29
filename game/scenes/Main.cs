using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The frame of the game: resources and time on top, warnings, the map, the side panel and the menu.</summary>
public partial class Main : Control
{
    private string _folder = null!; // the self-check uses one of its own and never touches the games of the player
    private string SavePath => System.IO.Path.Combine(_folder, "game.sav");
    private string AutosavePath => System.IO.Path.Combine(_folder, "autosave.sav");

    private SimHost _host = null!;
    private Snapshot? _shown;
    private SpaceView _map = null!;
    private readonly Counter[] _stock = new Counter[4];
    private Label _date = null!, _status = null!, _alertText = null!;
    private readonly YearDial _dial = new(); private readonly Hero _sign = new() { SizeFlagsHorizontal = SizeFlags.ShrinkBegin }; // the year, and who is played
    private ButtonRow _speeds = null!, _tabs = null!, _warnings = null!, _menuButton = null!;
    private ButtonRow _back = null!; private Control _bar = null!, _side = null!, _shade = null!; private Glass _alert = null!; private Hero _alertWho = null!; private ButtonRow _alertButtons = null!;
    private ScrollContainer _scroll = null!;
    private Page _page = null!;
    private Tree _tree = null!;
    private Menu _menu = null!;
    private Tab _tab = Tab.Help;
    private double _sinceText, _statusTime;
    private string? _error; private bool _title, _home; // the camera still has to go to the title or to the capital

    public override void _Ready()
    {
        bool check = OS.GetCmdlineUserArgs().Contains("--check"), demo = OS.GetCmdlineUserArgs().Contains("--demo"), tour = demo || OS.GetCmdlineUserArgs().Contains("--tour");
        _folder = check || tour ? System.IO.Directory.CreateTempSubdirectory("space4x-check").FullName : ProjectSettings.GlobalizePath("user://");
        Texts.Language = OS.GetLocaleLanguage() == "es" ? "es" : "en";
        _host = new SimHost(new Setup(1), autosave: AutosavePath);
        GetTree().AutoAcceptQuit = false; AddChild(_audio = new Audio(check || tour)); if (!check && !tour) Move(_folder); ReadSettings(); if (check || tour) { _guide = false; _quality = int.TryParse(Arg("--quality", "2"), out int q) ? q : 2; } else _watch = true; Theme = Skin.Make(); Build(); SetPicture(); if (_full) SetFull(true); FitScale(); GetWindow().SizeChanged += FitScale; OpenMenu(); StartUpdates(check || tour);
        if (check) _ = Check(); else if (demo) _ = Demo(); else if (tour) _ = Tour();
    }

    private bool _noQuit; private async void Quit(int code = 0) { if (_noQuit) return; await _audio.End(); GetTree().Quit(code); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Leave(); }

    public override void _ExitTree() { EndUpdates(); _host.Dispose(); }

    /// <summary>Text keeps its physical size on large screens, and the interface shrinks a little on very small ones.</summary>
    private void FitScale() { var s = GetWindow().Size; GetWindow().ContentScaleFactor = Mathf.Clamp(Mathf.Min(s.X / 1600f, s.Y / 900f), 0.85f, 3f); Graphics.Fit(GetViewport()); }

    private void Build()
    {
        var root = new VBoxContainer(); root.SetAnchorsPreset(LayoutPreset.FullRect); root.AddThemeConstantOverride("separation", 0); AddChild(root);
        var bar = new HFlowContainer(); bar.AddThemeConstantOverride("h_separation", 14); bar.AddThemeConstantOverride("v_separation", 4); root.AddChild(_bar = new Glass(bar, 7, radius: 0, dark: .74f));
        bar.AddChild(_sign); for (int i = 0; i < 4; i++) bar.AddChild(_stock[i] = new Counter());
        bar.AddChild(_dial); bar.AddChild(_date = new Label { SizeFlagsVertical = SizeFlags.ShrinkCenter }); _date.AddThemeFontOverride("font", Skin.Head); _date.AddThemeFontSizeOverride("font_size", 20); _date.AddThemeColorOverride("font_color", Skin.Title); bar.AddChild(_speeds = new ButtonRow { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(222, 0) });
        bar.AddChild(_menuButton = new ButtonRow { SizeFlagsHorizontal = SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(80, 0) });

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 0); root.AddChild(body);
        body.AddChild(_map = new SpaceView(_host.Content) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill });
        _warnings = new ButtonRow { Position = new Vector2(10, 10), MouseFilter = MouseFilterEnum.Ignore }; _map.AddChild(_warnings); _map.Resized += () => { _warnings.Size = new Vector2(_map.Size.X - 20, 0); };
        _map.AddChild(_back = new ButtonRow { Visible = false, MouseFilter = MouseFilterEnum.Ignore }); _back.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.Minsize, 10); _back.GrowVertical = GrowDirection.Begin; _back.GrowHorizontal = GrowDirection.End; _back.CustomMinimumSize = new Vector2(160, 32); _map.Entered += at => { if (_started) _audio.Press(at >= 0 ? "ui.dive" : "ui.rise"); if (_shown is not null) WriteTexts(); };
        // Messages lie over the map, so that nothing moves under the mouse when one appears.
        _status = new Label { Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, GrowVertical = GrowDirection.Begin, MouseFilter = MouseFilterEnum.Ignore };
        var under = Skin.Plate(new Color("10131f", .94f), Skin.Brass, 10, 12, 8); _status.AddThemeStyleboxOverride("normal", under); _status.AddThemeColorOverride("font_color", new Color("ffcf70"));
        _map.AddChild(_status); _status.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide, LayoutPresetMode.Minsize, 10); _status.OffsetLeft = 140; _status.OffsetRight = -140; // the way back to the map stays in sight
        _map.AddChild(_board = new ClashBoard()); _board.Pressed += () => _map.Approach();
        _map.Picked += Choose; _map.Sounded += _audio.Near; _map.FleetPicked += PickFleets; _map.Ordered += Send;
        var side = new VBoxContainer(); _side = new Glass(side, 12, radius: 0); _side.CustomMinimumSize = new Vector2(450, 0); body.AddChild(_side);
        side.AddChild(_tabs = new ButtonRow()); _tabs.AddThemeConstantOverride("h_separation", 3);
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; side.AddChild(_scroll);
        var inside = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; margin.AddThemeConstantOverride("margin_right", 10); margin.AddThemeConstantOverride("margin_bottom", 16);
        _scroll.AddChild(margin); margin.AddChild(inside); inside.AddChild(_page = new Page()); inside.AddChild(_tree = new Tree { Visible = false }); SetUpTree();

        var alert = new VBoxContainer(); alert.AddThemeConstantOverride("separation", 12); _alertWho = new Hero(); alert.AddChild(_alertWho); _alert = new Glass(alert, 20, new Color("ff8a6a"), .82f, body: new Color("2a1219")); _alert.Visible = false; AddChild(_alert);
        alert.AddChild(_alertText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(420, 0) }); alert.AddChild(_alertButtons = new ButtonRow());
        Resized += PlaceAlert; _alert.Resized += PlaceAlert; BuildFind(); BuildGuide();

        _shade = new ColorRect { Color = new Color(0, 0, 0.02f, 0.35f) }; _shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_shade);
        _menu = new Menu(_host.Content, _audio) { Quality = () => _quality, Full = () => _full }; _menu.Fine += SetQuality; _shade.AddChild(_guest); _shade.AddChild(_menu); _menu.Met += s => { Skin.Wear(s); _guest.Meet(C.Species[s].Id, 0); _guest.Feel(Feeling.Glad, 5); if (_met >= 0 && _met != s) _audio.Say("voice." + C.Species[s].Id); _met = s; }; _menu.Resettled += () => Callable.From(PlaceMenu).CallDeferred(); _menu.Started += StartGame; _menu.Chosen += MenuChoice;
        _shade.Resized += PlaceMenu; BuildOpinion(); BuildUpdate();
    }

    /// <summary>In the middle of the map, below the warnings.</summary>
    private void PlaceAlert() => _alert.Position = new Vector2(Mathf.Max(8, (_map.Size.X - _alert.Size.X) / 2), _map.GlobalPosition.Y + 56).Round();

    private int _met = -1;
    private readonly Showcase _guest = new() { Bare = true }; // the chosen species, as large as the window allows
    private void PlaceMenu() { _guest.Visible = !_started && _shade.Size.X >= 1250; float tall = _shade.Size.Y * .94f; _guest.Size = new Vector2(tall * .95f, tall); _guest.Position = new Vector2(Mathf.Min(_shade.Size.X - tall * .95f, _shade.Size.X * .05f + 620 + (_shade.Size.X * .95f - 620 - tall * .95f) * .35f), _shade.Size.Y * .05f).Round(); var s = new Vector2(Mathf.Min(620, _shade.Size.X - 20), Mathf.Min(_menu.Tall, _shade.Size.Y - 20)); _menu.Size = s; _menu.Position = _started || _shade.Size.X < 1250 ? ((_shade.Size - s) / 2).Round() : new Vector2(_shade.Size.X * .05f, (_shade.Size.Y - s.Y) / 2).Round(); }

    private static readonly string[] Res = ["power", "ore", "food", "insight"];

    // ---- menu ----------------------------------------------------------------------------------------------------------------

    private int _speedBefore = 2;

    private void OpenMenu(string message = "")
    {
        if (!_shade.Visible) _speedBefore = _host.Speed;
        _host.Speed = 0; _menu.Playing = _started; _menu.HasAutosave = System.IO.File.Exists(AutosavePath); _menu.HasSave = System.IO.File.Exists(SavePath); _menu.Message = message; _menu.Refresh(); _shade.Visible = true; Dress(); PlaceMenu();
    }

    private bool _started;
    /// <summary>Before the first game there is only the menu, with a living system behind it.</summary>
    private void Dress() { foreach (var c in new[] { _bar, _side }) c.Modulate = new Color(1, 1, 1, _started ? 1 : 0); _warnings.Visible = _map.Names = _started; ((ColorRect)_shade).Color = new Color(0, 0, .02f, _started ? .45f : 0); }

    private void StartGame(Setup setup, bool play)
    {
        _host.NewGame(setup, play ? 0 : -1, play ? Duties.Survey : Duties.None); _started = true; _shade.Visible = false; Dress(); _tab = play ? Tab.Help : Tab.Empires; _page.Arrive(); Say("");
        _host.Speed = play ? 0 : 3; // a player reads first and starts the clock when ready
    }

    private void MenuChoice(string what)
    {
        switch (what)
        {
            case "back": _shade.Visible = false; _host.Speed = _speedBefore; break;
            case "continue": Load(AutosavePath); break;
            case "load": Load(SavePath); break;
            case "save": _host.Save(SavePath); break;
            case "language": Texts.Language = Texts.Language == "es" ? "en" : "es"; _menu.Message = ""; KeepSettings(); _menu.Refresh(); _treeKey = ""; if (_shown is not null) WriteTexts(); break;
            case "sound": KeepSettings(); break;
            case "full": SetFull(!_full); KeepSettings(); _menu.Refresh(); break;
            case "quit": Leave(); break;
            case "say": OpenOpinion(); break;
        }
    }

    private bool _loading;

    /// <summary>The menu stays until the game is there: a file that cannot be read leaves everything as it was.</summary>
    private void Load(string path) { _loading = true; _host.Load(path); }

    private void Hear(SimHost.Notice what)
    {
        if (SavedFirst(what)) return; if (what == SimHost.Notice.LoadFailed) _loading = false;
        string text = Texts.Get(what switch { SimHost.Notice.Saved => "saved", SimHost.Notice.SaveFailed => "nosave", _ => "badsave" });
        _audio.Press(what == SimHost.Notice.Saved ? "ui.saved" : "ui.no"); if (_shade.Visible) OpenMenu(text); else Say(text);
    }

    // ---- choices on the map ----------------------------------------------------------------------------------------------------

    private void Choose(int system)
    {
        if (system != _map.Selected && _tab == Tab.System) _page.Arrive(); _audio.Press("ui.star"); _map.Selected = system; _host.Focus(system); if (system >= 0 && _map.Inside >= 0) _map.Enter(system); if (system < 0) _map.Chosen.Clear(); else if (_tab != Tab.Fleets || _adjust < 0) SetTab(Tab.System);
        if (_shown is not null) WriteTexts();
    }

    private void PickFleets(int[] fleets, bool add)
    {
        if (Has(Duties.Fleets) && !_shown!.Fleets.Any(f => fleets.Contains(f.Id) && f.Banner > 0)) { Say(Texts.Get("locked")); return; }
        if (!add) _map.Chosen.Clear(); _map.Chosen.UnionWith(fleets); SetTab(Tab.Fleets); _audio.Press("ui.fleet"); WriteTexts();
    }

    private void Send(int system)
    {
        if (_shown?.Me is not { Alive: true }) return;
        if (Has(Duties.Fleets) && _shown.Fleets.Any(f => _map.Chosen.Contains(f.Id) && f.Banner == 0)) { Say(Texts.Get("locked")); return; }
        if (_map.Chosen.Count == 0) { Say(Texts.Get("fleethint")); return; }
        foreach (int f in _map.Chosen) Order(CommandKind.Move, f, system);
    }

    private void SetTab(Tab t) { if (_tab == t) return; _audio.Press("ui.tab"); _tab = t; _askYield = _tech = -1; _scroll.ScrollVertical = 0; _page.Arrive(); }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (k.Keycode == Key.M) { _audio.Mute = !_audio.Mute; KeepSettings(); if (_shade.Visible) _menu.Refresh(); else Say(Texts.Get(_audio.Mute ? "sound.off" : "sound.on")); GetViewport().SetInputAsHandled(); return; }
        if (k.Keycode == Key.F11 || k is { Keycode: Key.Enter, AltPressed: true }) { MenuChoice("full"); GetViewport().SetInputAsHandled(); return; }
        if (_newShade.Visible) { if (k.Keycode == Key.Escape) CloseNew(); GetViewport().SetInputAsHandled(); return; }
        if (_opinion.Visible) { if (k.Keycode == Key.Escape && !_leaving) CloseOpinion(); GetViewport().SetInputAsHandled(); return; }
        if (_shade.Visible) { if (k.Keycode == Key.Escape && _started) MenuChoice("back"); return; }
        if (k.Keycode == Key.Space) _host.Speed = _host.Speed == 0 ? 2 : 0;
        else if (k.Keycode is >= Key.Key1 and <= Key.Key4) _host.Speed = (int)(k.Keycode - Key.Key0);
        else if (k.Keycode == Key.C && _shown?.Me is { } me) { _map.Centre(me.Capital); Choose(me.Capital); }
        else if (k.Keycode == Key.Escape && _map.Inside >= 0) _map.Leave();
        else if (k.Keycode == Key.Escape) OpenMenu();
        else return;
        GetViewport().SetInputAsHandled();
    }

    // ---- refresh -------------------------------------------------------------------------------------------------------------

    private void Say(string text) { _status.Text = text; _status.Visible = text.Length > 0; _statusTime = 6; }

    private ClashBoard _board = null!;
    /// <summary>What goes on where the camera is: a battle, or else a siege.</summary>
    private void WriteBoard(Snapshot v)
    {
        int at = _started ? _map.Inside : -1; var b = at < 0 ? null : Array.Find(v.Battles, x => x.System == at); if (at < 0 || b is null && v.Systems[at].SiegeBy < 0) { if (_board.Visible) _board.Close(); return; }
        string Name(int e) => Texts.Empire(v, e); if (b is not null) _board.Set(v, b, e => Emblem(v, e), Name); else _board.Siege(v, v.Systems[at], e => Emblem(v, e), Name);
        float wide = Math.Min(620, _map.Size.X - 24), low = _status.Visible ? _status.Size.Y + 18 : _map.Size.X < wide + 2 * 150 ? 52 : 10; _board.Size = new Vector2(wide, ClashBoard.Tall); _board.Position = new Vector2((_map.Size.X - wide) / 2, _map.Size.Y - low - ClashBoard.Tall);
    }

    public override void _Process(double delta)
    {
        WatchPace(delta); WatchNew(); _sinceText += delta; if (_statusTime > 0 && (_statusTime -= delta) <= 0) Say("");
        if (_host.Error != _error) { _error = _host.Error; if (_error is not null && _host.Notices.IsEmpty) Say(Texts.Get("error", _error)); }
        while (_host.Notices.TryDequeue(out var notice)) Hear(notice);
        while (_host.Refused.TryDequeue(out var no)) { _given = null; _audio.Press("ui.no"); Say(Why(no.Command, no.Refusal)); } while (_host.Heard.TryDequeue(out var cue)) _audio.Hear(cue);
        bool told = !_host.Alerts.IsEmpty; var now = _host.Current; bool other = _shown is null || now.Game != _shown.Game, news = !ReferenceEquals(now, _shown);
        if (other) Art.Peoples = [.. now.Empires.Select(e => C.Species[e.Species].Id)]; _map.View = _shown = now; WriteBoard(now); if (other && _started || _loading && other) _audio.Galaxy(now.Seed, now.Me?.Species ?? 0); _audio.Follow(now, _started, _map.Inside, _host.Speed);
        if (other && _loading) { _loading = false; _started = true; _shade.Visible = false; Dress(); _tab = Tab.System; Say(Texts.Get("loaded")); }
        if (other) { _map.Chosen.Clear(); _map.ResetView(); _map.Selected = now.Me?.Capital ?? -1; _title = !_started; _home = _started && now.Me is not null; _alert.Visible = false; CloseFind(false); _askYield = _askLeave = -1; _treeKey = ""; ForgetGuide(); }
        KeepDiary(delta, now, other);
        if (_map.Chosen.Count > 0) _map.Chosen.IntersectWith(now.Fleets.Where(f => f.Owner == now.Human).Select(f => f.Id));
        if (told && _find.Visible && _host.Alerts.TryPeek(out var answer) && answer.Kind == EventKind.Decided && answer.A == _findAt && _host.Alerts.TryDequeue(out _)) ShowDecided(answer);
        else if (told && _find.Visible && _host.Alerts.TryPeek(out answer) && answer.Kind == EventKind.RegionAnswered && answer.A == _regionAt && _host.Alerts.TryDequeue(out _)) ShowAnswered(answer);
        else if (told && _find.Visible && _deal >= 0 && _host.Alerts.TryPeek(out answer) && (answer.Kind == EventKind.BargainStruck && answer.A == _deal || answer.Kind == EventKind.BargainRefused && answer.Empire == _deal) && _host.Alerts.TryDequeue(out _)) ShowBargained(answer);
        else if (told && !_alert.Visible && !_find.Visible && !_shade.Visible && _host.Alerts.TryDequeue(out var alert)) ShowAlert(alert);
        if (_fit > 0) { _fit--; _alert.ResetSize(); PlaceAlert(); }
        if (_findFit > 0) { _findFit--; _find.ResetSize(); PlaceFind(); } // text in columns knows its height only once it knows its width
        _map.Speed = _host.Speed;
        if (_home && _map.Knows) { _home = false; _map.Enter(now.Me!.Capital); }
        if (_title && _map.Settled) { _title = false; int home = now.Empires[0].Capital; _map.Enter(home); _map.Admire(); }
        // Nobody can read numbers that change sixty times a second. While paused, an order shows its effect at once.
        if (other || (news && (_sinceText > 0.2 || _host.Speed == 0))) WriteTexts(); else WriteSpeeds(); PointGuide(delta);
    }

    private int _fit; // frames left in which the alert takes the height of its wrapped text
    private void ShowAlert(WorldEvent e)
    {
        if (e.Kind == EventKind.Decided) { ShowDecided(e); return; } if (e.Kind == EventKind.Found) { OpenFind(e.A); return; } if (e.Kind is EventKind.RegionAsked or EventKind.RegionWarned) { OpenRegion(e.A); return; } if (e.Kind == EventKind.RegionAnswered) { ShowAnswered(e); return; } if (e.Kind == EventKind.SeatOpen) { OpenSeat(e.A); return; } if (e.Kind == EventKind.Quarrelled) { OpenQuarrel(); return; } if (e.Kind is EventKind.SwarmStirred or EventKind.SwarmWoke or EventKind.SwarmEnded) { OpenSwarm(e.Kind == EventKind.SwarmEnded ? e : null); return; }
        if (DwellerTexts.About(e.Kind)) { OpenDweller(e.A, e); return; } if (e.Kind == EventKind.LeaveAsked) { OpenLeave(e.Empire); return; }
        if (e.Kind == EventKind.Met) { OpenMeeting(e.Empire == _shown!.Human ? e.A : e.Empire, e.B); return; }
        if (e.Kind == EventKind.BargainOffered) { if (_shown!.Offers.Any(o => o.With == e.Empire && !o.Mine)) OpenDeal(e.Empire); else _host.Resume(); return; } if (e.Kind is EventKind.BargainStruck or EventKind.BargainRefused) { Say(e.Kind == EventKind.BargainStruck ? Texts.Get("deal.done") : Texts.Get("deal.refused", Texts.Empire(_shown!, e.Empire))); _host.Resume(); return; }
        if (e.Kind is EventKind.MotionPassed or EventKind.MotionFailed or EventKind.MootOpened) { OpenMoot(e); return; } if (e.Kind is EventKind.ChairTaken or EventKind.MotionMoved) { if (Waits(_shown!)) OpenMoot(); else _host.Resume(); return; }
        var v = _shown!; int place = e.Kind switch { EventKind.SystemTaken or EventKind.StarDark or EventKind.WorkStage or EventKind.WorkLost or EventKind.AnchorLost or EventKind.WayOpening or EventKind.Seceded or EventKind.PromiseBroken => e.A, EventKind.CrownTaken => v.Empires[e.Empire].Capital, EventKind.Victory when e.B == 1 => v.Empires[e.Empire].Work.At, EventKind.WarDeclared or EventKind.PactOffered => v.Empires[e.Empire].Capital, EventKind.Joined or EventKind.TreatySigned => v.Empires[e.Empire == v.Human ? e.A : e.Empire].Capital, _ => -1 };
        _alertText.Text = e.Kind is EventKind.TreatySigned or EventKind.WarDeclared ? WarText(v, e) : e.Kind == EventKind.Joined ? e.Empire == v.Human ? Texts.Get("al.Joined.me", Texts.Empire(v, e.A), Texts.Empire(v, e.B)) : Texts.Get("al.Joined.them", Texts.Empire(v, e.Empire), Texts.Empire(v, e.B))
            : e.Kind is EventKind.AnchorLost or EventKind.WayOpening or EventKind.CrownTaken or EventKind.CrownLost ? EndText(v, e) : e.Kind == EventKind.StarDark ? Texts.Get("al.StarDark", Texts.SystemName(v.Seed, e.A), C.Rules.SwarmDark * v.Systems[e.A].Dim / 100) : e.Kind == EventKind.PactEnded ? Texts.Get("al.PactEnded", Texts.Empire(v, e.Empire), v.Me!.Rule.Truce / SimHost.Year) : e.Kind == EventKind.Victory ? e.Empire == v.Human ? Texts.Get(e.B == 1 ? "al.win.1" : "al.win") : Texts.Get(e.B == 1 ? "al.lose.1" : "al.lose", Texts.Empire(v, e.Empire)) : e.Kind is EventKind.WorkStage or EventKind.WorkLost ? Texts.Get("al." + e.Kind, Texts.Empire(v, e.Empire), Texts.SystemName(v.Seed, e.A), e.B, C.Rules.WorkStages) : Texts.Get("al." + e.Kind, Texts.Empire(v, e.Empire), e.Kind is EventKind.SystemTaken or EventKind.Seceded or EventKind.PromiseBroken ? Texts.SystemName(v.Seed, e.A) : "");
        int who = e.Kind is EventKind.Joined or EventKind.TreatySigned && e.Empire == v.Human ? e.A : e.Empire; bool kind = e.Kind == EventKind.PactOffered || e.Kind == EventKind.TreatySigned && (e.Empire == v.Human || e.B < 0) || e.Kind is EventKind.WayOpening or EventKind.CrownTaken && e.Empire == v.Human || (e.Kind == EventKind.Victory && e.Empire == v.Human);
        if (e.Kind is EventKind.WarDeclared or EventKind.PactOffered or EventKind.Joined) _audio.Say("voice." + C.Species[v.Empires[who].Species].Id, 1.1);
        if (e.Kind switch { EventKind.WarDeclared => TemperTexts.Moment.War, EventKind.PactOffered => TemperTexts.Moment.Pact, EventKind.PactEnded => TemperTexts.Moment.Leave, EventKind.Joined => TemperTexts.Moment.Help, _ => (TemperTexts.Moment?)null } is { } moment && who != v.Human && TemperTexts.Say(v.Empires[who], moment, v.Day) is { Length: > 0 } words) _alertText.Text = words + "\n\n" + _alertText.Text;
        _alertWho.Set(Emblem(v, who), Texts.Empire(v, who), who == v.Human || v.Empires[who].Temper == Temper.None ? "" : TemperTexts.Name(v.Empires[who].Temper), Looks.Of(who).Lightened(.15f), 54, 18, null, null); _alert.Accent = new Color(kind ? "ffd27a" : "ff8a6a"); _alert.Body = new Color(kind ? "14203a" : "2a1219");
        var ok = new Act(Texts.Get("ok"), () => _alert.Visible = false, On: true); _diary.Note(v.Day / SimHost.Year, _alertText.Text);
        if (e.Kind == EventKind.PactOffered)
        {
            if (!v.Empires[e.Empire].Offers.Contains(v.Human) || v.Can(new(CommandKind.OfferPact, v.Human, e.Empire)) != Refusal.None) { _host.Resume(); return; } // they have thought better of it, or there is no room for another partner
            ok = Try(Texts.Get("pact.accept"), CommandKind.OfferPact, e.Empire, tip: Texts.Get("pact.tip", v.Me!.Rule.PactRoom), icon: "pact") with { Do = () => { _alert.Visible = false; Order(CommandKind.OfferPact, e.Empire); _host.Resume(); }, On = true };
            _alertButtons.Set(ok, new Act(Texts.Get("not.now"), () => { _alert.Visible = false; _host.Resume(); }), new Act(Texts.Get("show"), () => { SetTab(Tab.Empires); WriteTexts(); _alert.Visible = false; Choose(place); _map.Centre(place); }));
        }
        else if (e.Kind == EventKind.Seceded)
        {
            if (v.Me is not { Alive: true } || !v.Me.Enemies.Contains(e.Empire)) { _host.Resume(); return; } // it is over already
            _alertButtons.Set(Try(Texts.Get("free.let"), CommandKind.OfferPeace, e.Empire, tip: Texts.Get("free.let.tip"), icon: "peace") with { Do = () => { _alert.Visible = false; Order(CommandKind.OfferPeace, e.Empire); _host.Resume(); }, On = true },
                new Act(Texts.Get("free.fight"), () => { _alert.Visible = false; _host.Resume(); }, Tip: Texts.Get("free.back"), Icon: "war"), new Act(Texts.Get("tab.System"), () => { _alert.Visible = false; Choose(place); _map.Centre(place); }));
        }
        else if (e.Kind == EventKind.Victory && v.Human >= 0 && place < 0 || v.Me is { Alive: false } && !_said && place < 0) _alertButtons.Set(ok, new Act(Texts.Get("say"), () => { _alert.Visible = false; OpenOpinion(); }));
        else _alertButtons.Set(place < 0 ? [ok] : [ok, .. e.Kind == EventKind.Victory && v.Human >= 0 || v.Me is { Alive: false } && !_said ? new[] { new Act(Texts.Get("say"), () => { _alert.Visible = false; OpenOpinion(); }) } : [], new Act(Texts.Get(e.Kind is EventKind.WorkStage or EventKind.Victory ? "work.see" : e.Kind is EventKind.WayOpening ? "work.see" : e.Kind is not (EventKind.SystemTaken or EventKind.PromiseBroken) ? "show" : "tab.System"), () => { _alert.Visible = false; if (e.Kind is EventKind.WorkStage or EventKind.Victory or EventKind.WayOpening) See(place); else { Choose(place); _map.Centre(place); } })]);
        _alert.Visible = true; _fit = 4; Callable.From(() => { _alert.ResetSize(); PlaceAlert(); }).CallDeferred();
    }

    private int _speedShown = -1;
    private void WriteSpeeds(bool force = false)
    {
        if (!force && _speedShown == _host.Speed) return; if (_speedShown >= 0 && _speedShown != _host.Speed && _started && !_shade.Visible) _audio.Press(_host.Speed == 0 ? "ui.pause" : _speedShown == 0 ? "ui.go" : "ui.faster"); _speedShown = _host.Speed; if (!force) WriteGuide();
        _speeds.Set([.. Enumerable.Range(0, SimHost.Speeds.Length).Select(i => new Act(Texts.Get(i == 0 ? "pause" : "speed." + i), () => { _host.Speed = i; WriteSpeeds(); }, On: _host.Speed == i, Icon: i == 0 ? "pause" : "speed" + i, Short: true))]);
    }

    private void WriteTexts()
    {
        var v = _shown!; _sinceText = 0; int d = v.Day; var me = v.Me;
        _date.Text = Texts.Get("date", d / 360 + 1, d % 360 / 30 + 1, d % 30 + 1); WriteSpeeds(true); _dial.Set(d, _host.Speed > 0); _sign.Visible = me is not null;
        if (me is not null) { Skin.Wear(me.Species); bool wide = Size.X >= 1280; _sign.CustomMinimumSize = new Vector2(wide ? 200 : 34, 0); _sign.Set(Emblem(v, me.Id), wide ? Texts.Empire(v, me.Id) : "", "", Looks.Of(me.Id).Lightened(.25f), 34, 17, () => { SetTab(Tab.Empires); WriteTexts(); }, Texts.Empire(v, me.Id)); }
        for (int i = 0; i < 4; i++)
        {
            _stock[i].Visible = me is not null; if (me is null) continue;
            bool low = me.Income[i] < 0 && me.Stock[i] < -me.Income[i] * 12;
            _stock[i].Set(Res[i], me.Stock[i], me.Income[i], low, i == 3, Texts.Get("res." + i) + ": " + Texts.Get("res.tip." + i) + "\n" + Texts.Get("res.store", Amount(me.Storage)));
        }
        _menuButton.Set(new Act(Texts.Get("menu"), () => OpenMenu(), Icon: "menu"));
        _tabs.Set([.. Enum.GetValues<Tab>().Where(t => v.Human >= 0 || t is not (Tab.Fleets or Tab.Research or Tab.Advisors)).Select(t => new Act(Texts.Get("tab." + t), () => { SetTab(t); WriteTexts(); }, On: _tab == t, Icon: t.ToString(), Short: _tab != t))]); foreach (var b in _tabs.GetChildren().OfType<Control>()) { b.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (b.CustomMinimumSize.X > 34) b.CustomMinimumSize = new Vector2(34, 34); }
        _warnings.Set([.. Warnings(v)]); _back.Visible = _map.Inside >= 0 && _started; _back.Set(new Act(Texts.Get("galaxy"), _map.Leave, Icon: "galaxy")); WritePage(); WriteFind(); WriteGuide();
    }

    private IEnumerable<Act> Warnings(Snapshot v)
    {
        if (v.Me is not { Alive: true } me) yield break;
        if (v.Swarm is { Stage: not SwarmStage.Over } swarm)
        {
            yield return new(Texts.Get("warn.swarm." + (int)swarm.Stage), () => OpenSwarm(), Icon: "swarm", Order: new(CommandKind.SetGlow, v.Human, 2)); var prey = swarm.Flocks.Where(f => f.Target >= 0 && v.Systems[f.Target].Owner == v.Human).OrderBy(f => f.From == f.Target ? 0 : 1).DistinctBy(f => f.Target).Take(3);
            foreach (var f in prey) yield return new(Texts.Get(f.From == f.Target && f.To == f.Target ? "warn.fed" : "warn.prey", Texts.SystemName(v.Seed, f.Target)), () => { Choose(f.Target); if (_map.Inside < 0) _map.Centre(f.Target); }, Icon: "warn");
        }
        for (int i = 0; i < v.Dwellers.Length; i++) if (v.Dwellers[i].Raid is { Homeward: false } raid && v.Systems[raid.Goal].Owner == v.Human)
        {
            int which = i; var order = new Command(CommandKind.Approach, v.Human, i, (int)Approach.Pay); if (v.Dwellers[i].Known) yield return new(Texts.Get(raid.Robbing ? "warn.robbed" : "warn.raid", Texts.SystemName(v.Seed, raid.Goal)), () => OpenDweller(which), Icon: "raid", Order: order); else yield return new(Texts.Get(raid.Robbing ? "warn.robbed" : "warn.raid", Texts.SystemName(v.Seed, raid.Goal)), () => { Choose(raid.Goal); if (_map.Inside < 0) _map.Centre(raid.Goal); }, Icon: "raid");
        }
        foreach (var f in me.Finds)
        {
            if (f.Open) yield return new(Texts.Get("warn.find", StoryTexts.Say(v, me, f.Def)), () => OpenFind(f.System), Icon: "find", Order: new(CommandKind.Decide, v.Human, f.System));
            else if (!me.Projects.Any(p => p.Kind == ProjectKind.Study && p.Target == f.System)) yield return new(Texts.Get("warn.signal", Texts.SystemName(v.Seed, f.System)), () => { Choose(f.System); if (_map.Inside < 0) _map.Centre(f.System); }, Icon: "find");
        }
        foreach (var r in me.Regions)
        {
            if (r.Asks >= 0 && !Has(Duties.Regions)) yield return new(Texts.Get(r.Warned ? "warn.region.last" : "warn.region", SystemNameOf(r.Seat)), () => OpenRegion(r.Seat), Icon: r.Warned ? "warn" : "region", Order: new(CommandKind.AnswerRegion, v.Human, r.Seat));
            if (r.Promise != Promise.None && r.PromiseDays < 360) yield return new(Texts.Get("warn.owed", SystemNameOf(r.Seat), r.PromiseDays), () => { SetTab(Tab.Colonies); WriteTexts(); }, Icon: "region");
        }
        if (!Has(Duties.People))
        {
            for (int s = 0; s < C.Seats.Length; s++) if (me.Council.Waits[s] >= 0) { int seat = s; yield return new(Texts.Get("warn.seat", PersonTexts.Office(s)), () => OpenSeat(seat), Icon: "Advisors", Order: new(CommandKind.Appoint, v.Human, seat)); }
            if (me.Council.A >= 0) yield return new(Texts.Get("warn.quarrel"), () => OpenQuarrel(), Icon: "warn", Order: new(CommandKind.TakeSide, v.Human));
            foreach (var p in me.Council.People) if (p.Trust < 15) yield return new(Texts.Get("warn.person", PersonTexts.Name(p)), () => { SetTab(Tab.Advisors); WriteTexts(); }, Icon: "warn");
        }
        if (!Has(Duties.Diplomacy))
        {
            foreach (var o in v.Offers) if (!o.Mine && o.No == Refusal.None) { int from = o.With; yield return new(Texts.Get("warn.deal", Texts.Empire(v, from)), () => OpenDeal(from), Icon: "deal", Order: new(CommandKind.AnswerBargain, v.Human, from)); }
            if (Waits(v)) yield return new(v.Moot.Stage == MootStage.Calling ? Texts.Get("warn.chair") : Texts.Get("warn.vote", DealTexts.Motion(v, v.Moot.Motion, v.Moot.Target)), () => OpenMoot(), Icon: "moot", Order: new(CommandKind.Vote, v.Human));
        }
        Act Open(string text, Tab t) => new(text, () => { SetTab(t); WriteTexts(); }, Icon: "warn");
        if (me.Research < 0 && Enumerable.Range(0, C.Techs.Length).Any(t => v.Can(new(CommandKind.Research, v.Human, t)) == Refusal.None)) yield return Open(Texts.Get("warn.research"), Tab.Research);
        if (me.Work is { At: >= 0 } ring && ring.Stage < C.Rules.WorkStages)
        {
            if (ring.Part >= WorkPart.Anchors && ring.Anchors.Length < C.Rules.WorkAnchors && (ring.Best < 0 || me.Stock[1] >= ring.Anchor)) yield return Open(Texts.Get("warn.anchor"), Tab.Research) with { Icon = "threshold" };
            else if (ring.Open) yield return new(Texts.Get("warn.open.me", WorkTexts.Years(ring.OpenDays)), () => See(ring.At), Icon: "threshold");
            else if (ring.Paid ? !ring.Active : v.Can(new(CommandKind.RaiseWork, v.Human)) == Refusal.None) yield return Open(Texts.Get("warn.work"), Tab.Research) with { Icon = "threshold" };
        }
        if (v.Winner < 0 && me.Reign > 0) yield return Open(Texts.Get("warn.open.me", WorkTexts.Years(C.Rules.HoldDays - me.Reign)), Tab.Empires) with { Icon = "star" };
        if (v.Winner < 0) foreach (var e in v.Empires) if (e.Id != v.Human)
        {
            if (e.Work.Asks(v.Human) && !Has(Duties.Diplomacy)) yield return new(Texts.Get("warn.leave", Texts.Empire(v, e.Id)), () => OpenLeave(e.Id), Icon: "threshold", Order: new(CommandKind.GiveLeave, v.Human, e.Id));
            if (e.Work.Open) yield return new(Texts.Get("warn.open", Texts.Empire(v, e.Id), WorkTexts.Years(e.Work.OpenDays)), () => See(e.Work.At), Icon: "warn"); else if (e.Work.At >= 0 && e.Work.Stage >= C.Rules.WorkStages - 1) yield return new(Texts.Get("warn.close", Texts.Empire(v, e.Id)), () => See(e.Work.At), Icon: "warn");
            if (e.Reign > 0) yield return Open(Texts.Get("warn.open", Texts.Empire(v, e.Id), WorkTexts.Years(C.Rules.HoldDays - e.Reign)), Tab.Empires);
        }
        foreach (int r in new[] { 0, 2 }) if (me.Income[r] < 0 && me.Stock[r] < -me.Income[r] * 12) yield return Open(Texts.Get(r == 0 ? "warn.power" : "warn.food"), Tab.Colonies);
        if (me.Life.EatsOre > 0 && me.Income[1] < 0 && me.Stock[1] < -me.Income[1] * 12) yield return Open(Texts.Get("warn.meals"), Tab.Colonies);
        if (me.Rule.Peace == 0) yield return Open(Texts.Get("warn.restless"), Tab.Advisors);
        if (me.Stock[1] >= me.Storage * 95 / 100) yield return Open(Texts.Get("warn.full"), Tab.Fleets);
        foreach (var e in v.Empires) if (e.OffersPeace && me.Enemies.Contains(e.Id)) yield return Open(Texts.Get("warn.peace", Texts.Empire(v, e.Id)), Tab.Empires);
        foreach (var e in v.Empires) if (e.Offers.Contains(v.Human) && me.Pacts.Length < me.Rule.PactRoom) yield return Open(Texts.Get("warn.pact", Texts.Empire(v, e.Id)), Tab.Empires) with { Icon = "pact" };
        for (int i = 0, n = 0; i < v.Systems.Length && n < 3; i++) if (v.Systems[i].Owner == v.Human && v.Systems[i].SiegePercent > 0) { int at = i; n++; yield return new(Texts.Get("warn.siege", Texts.SystemName(v.Seed, i)), () => { Choose(at); if (_map.Inside < 0) _map.Centre(at); }, Icon: "warn"); }
    }
}
