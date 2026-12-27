using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Self-check with real mouse and key events: godot --path game -- --check [--out folder] [--only sound,play,sizes,saves,defeat,speed]. It keeps its saves in a temporary folder.</summary>
public partial class Main
{
    private int _bad; private string? _out;

    private void Expect(bool ok, string what) { GD.Print($"{(ok ? "ok    " : "FAILED")} {what}"); if (!ok) _bad++; }
    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private async Task Until(Func<bool> ready, string what, double seconds = 20)
    {
        ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); while (!ready() && Time.GetTicksMsec() < end) await Frames(1); Expect(ready(), what);
    }

    private async Task Click(Vector2 p, MouseButton button = MouseButton.Left)
    {
        GetViewport().PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p }, true); await Frames(1);
        await Tap(p, button); await Frames(2);
    }

    private async Task Tap(Vector2 p, MouseButton button, bool twice = false)
    {
        foreach (bool down in new[] { true, false }) { GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = button, Pressed = down, DoubleClick = twice && down, Position = p, GlobalPosition = p }, true); await Frames(1); }
    }

    private async Task Press(Key key) { foreach (bool down in new[] { true, false }) GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = down }, true); await Frames(3); }

    private static System.Collections.Generic.IEnumerable<T> All<T>(Node at) where T : Node => at.GetChildren().SelectMany(c => All<T>(c).Concat(c is T t ? [t] : []));

    /// <summary>Finds a visible, enabled button by its text, scrolls to it and clicks it with the mouse.</summary>
    /// <summary>Closes a card about the inhabitants that a scene about something else does not wait for, and goes on at this speed.</summary>
    private void GoOn(int speed) { if (_find.Visible && _dweller >= 0) CloseFind(false); if (_host.Speed == 0 && !_find.Visible && !_alert.Visible) _host.Speed = speed; }

    private async Task Push(Node where, string text, int which = 0)
    {
        await Frames(3); var b = All<Button>(where).Where(x => x.IsVisibleInTree() && (x.Text == text || (x.Text == "" && x.TooltipText == text))).Skip(which).FirstOrDefault();
        if (b is null || b.Disabled) { Expect(false, $"button \"{text}\" is {(b is null ? "missing" : "off: " + b.TooltipText)}"); return; }
        for (Node? n = b.GetParent(); n is not null; n = n.GetParent()) if (n is ScrollContainer s) s.EnsureControlVisible(b);
        await Frames(2); await Click(b.GetGlobalRect().GetCenter());
    }

    private async Task Picture(string name)
    {
        if (_out is null) return; await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{_out}/{name}.png");
    }

    private async Task Outside() { await Frames(3); if (_map.Inside >= 0) await Press(Key.Escape); }

    private async Task ClickSystem(int id, MouseButton button = MouseButton.Left)
    {
        _map.Centre(id); await Frames(2); await Click(_map.GlobalPosition + _map.PositionOf(id), button);
    }

    private async Task Check()
    {
        var args = OS.GetCmdlineUserArgs(); int at = Array.IndexOf(args, "--out"); _out = at >= 0 ? args[at + 1] : null;
        try
        {
            await Frames(2); GD.Print(FormattableString.Invariant($"START {Time.GetTicksMsec() / 1000.0:F1} s until the menu")); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); _map.Instant = true; Texts.Language = "es"; await Frames(5);
            string only = Arg("--only", "sound,picture,opinion,tempers,guide,guide-sizes,roles,banners,species,play,finds,research,stories,pacts,deals,moot,regions,work,swarm,dwellers,people,states,sizes,saves,defeat,speed"); var parts = new (string, Func<Task>)[] { ("sound", Listen), ("guide", Guided), ("guide-sizes", GuidedElsewhere), ("roles", Roles), ("banners", Standing), ("species", Kinds), ("play", PlayGame), ("tempers", Tempered), ("stories", Tales), ("finds", Finds), ("research", Schools), ("pacts", Pacts), ("deals", Dealt), ("moot", Met), ("regions", Regions), ("work", Threshold), ("swarm", Swarmed), ("dwellers", Inhabited), ("people", Peopled), ("states", Ruled), ("sizes", Sizes), ("saves", SavesAndMenu), ("defeat", Defeat), ("speed", Speed), ("cost", Cost), ("picture", Pictures), ("opinion", Opinions) }; Expect(only.Split(',').All(o => parts.Any(x => x.Item1 == o)), "every part that was asked for exists");
            foreach (var (name, part) in parts) if (only.Split(',').Contains(name)) await part();
        }
        catch (Exception e) { Expect(false, e.ToString()); }
        GD.Print(_bad == 0 ? "CHECK PASSED" : $"CHECK FAILED: {_bad}"); _host.Dispose(); System.IO.Directory.Delete(_folder, true); Quit(_bad == 0 ? 0 : 1);
    }

    private Snapshot Now => _host.Current;

    private async Task PlayGame()
    {
        Expect(_shade.Visible && !_menu.HasAutosave, "the menu opens first and offers no game to continue"); await Picture("menu");
        await Push(_menu, Texts.Get("being.okhul")); await Push(_menu, "60"); All<LineEdit>(_menu).First().Text = "7"; await Push(_menu, Texts.Get("start"));
        await Until(() => Now.Human == 0 && Now.Seed == 7, "a game starts from the menu"); await Frames(3);
        Expect(Now.Me!.Species == 1 && Now.Systems.Length == 60 && Now.Empires.Length == 4 && _host.Speed == 0, "with the chosen empire, size and rivals, and paused");
        await Until(() => _map.Inside == Now.Me!.Capital, "the player begins at home"); await Until(() => _map.Painter.Idle, "with its worlds painted"); _host.Delegate(Duties.Finds, true); // they have a check of their own
        await Picture("help"); await Space();

        await Push(_warnings, Texts.Get("warn.research")); Expect(_tab == Tab.Research, "the warning about research opens its page");
        await Touch(1); await Push(_page, Texts.Get("research", Amount(Now.Terms!.Techs[1]))); await Until(() => Now.Me!.Research >= 0, "research starts while paused"); await Picture("research");

        int home = Now.Me!.Capital, next = Now.Lanes.Select(l => l.A == home ? l.B : l.B == home ? l.A : -1).First(x => x >= 0);
        await ClickSystem(next); Expect(_map.Selected == next && _tab == Tab.System, "a click opens a neighbouring system");
        await Push(_page, Texts.Get("do.claim", C.Rules.ClaimCost / 1000, C.Rules.ClaimDays)); await Until(() => Now.Me!.Projects.Any(p => p.Kind == ProjectKind.Claim), "it can be claimed");
        await Press(Key.C); Expect(_map.Selected == home, "C goes to the capital");
        await Push(_page, Texts.Get("fac.reactor")); await Until(() => Now.Colonies[0].Queue.Length == 1, "the capital builds a reactor");
        await Push(_page, Texts.Get("ship.needle")); await Until(() => Now.Colonies[0].Queue.Length == 2, "and a ship"); await Picture("capital");
        await Push(_page, Texts.Get("policy.2")); await Until(() => Now.Colonies[0].Policy == Policy.Industry, "a governor can be appointed");
        await Push(_page, "40"); await Until(() => Now.Colonies[0].Budget == 40_000, "with a budget");

        await Press(Key.Space); Expect(_host.Speed == 2, "space starts the clock"); await Push(_speeds, Texts.Get("speed.3")); Expect(_host.Speed == 3, "the speed buttons work");
        await Until(() => { return Now.Systems[next].Owner == 0; }, "the claimed system becomes ours"); await Press(Key.Space); Expect(_host.Speed == 0, "space stops it");
        await Until(() => Now.Me!.Surveyed.Count(x => x) >= 3, "the exploration advisor works alone");

        // Run the clock until there is a navy, then command it by hand.
        await Push(_tabs, Texts.Get("tab.Fleets")); _host.Speed = 3;
        ulong end = Time.GetTicksMsec() + 20_000; while (Now.Fleets.Where(f => f.Owner == 0).Sum(f => f.Size) < 3 && Time.GetTicksMsec() < end) { if (Now.Colonies[0].Queue.Count(q => q.Ship) < 2 && Now.Me!.Stock[1] > 60_000) _host.OrderShips(0, 1); await Frames(5); _alert.Visible = false; GoOn(3); _host.Speed = 3; }
        _host.Speed = 0; _host.Alerts.Clear(); await Frames(10); CloseFind(false); var fleet = Now.Fleets.First(f => f.Owner == 0); await Push(_page, Texts.Get("select")); Expect(_map.Chosen.Count == 1, "a fleet can be chosen from the list");
        _map.Chosen.Clear(); _map.Centre(fleet.From); await Frames(2); await Click(_map.GlobalPosition + _map.PositionOf(Now.Fleets.First(f => f.Id == fleet.Id))); Expect(_map.Chosen.Contains(fleet.Id), "and with a click on the map");
        int to = Now.Systems.Select((s, i) => (s, i)).First(x => x.s.Owner == 0 && x.i != fleet.From).i; await ClickSystem(to, MouseButton.Right); await Until(() => Now.Fleets.First(f => f.Id == fleet.Id).Path.LastOrDefault(-1) == to, "a right click sends it"); await Picture("fleets");
        int far = Now.Empires[1].Capital; await ClickSystem(far, MouseButton.Right); await Until(() => _status.Text == Texts.Get("no.reach.Move"), "a closed border is explained");

        int wars = Now.Me!.Enemies.Length; await Push(_tabs, Texts.Get("tab.Empires")); await Push(_page, Texts.Get("war")); Expect(Now.Me!.Enemies.Length == wars, "one press on war only asks"); await Push(_page, Texts.Get("war.sure")); await Until(() => Now.Me!.Enemies.Length == wars + 1, "the second one declares it"); await Picture("empires");
        await Push(_page, Texts.Get("peace")); await Frames(10); Expect(_host.Refused.IsEmpty && _host.Error is null, "peace can be offered");
        await Push(_tabs, Texts.Get("tab.Colonies")); await Push(_page, Texts.Get("policy.1")); await Until(() => Now.Colonies.Where(c => c.Owner == 0).All(c => c.Policy == Policy.Growth), "one press governs all colonies"); await Picture("colonies");
        await Push(_tabs, Texts.Get("tab.Advisors")); foreach (var d in new[] { Duties.Research, Duties.Expand, Duties.Colonies, Duties.Regions, Duties.Shipyards, Duties.Fleets, Duties.Diplomacy, Duties.People }) await Push(_page, Texts.Get("duty." + d));
        await Until(() => Now.Duties == Duties.All, "every area can be handed over"); await Picture("advisors");
        await Push(_page, "✓ " + Texts.Get("duty.Fleets")); await Until(() => (Now.Duties & Duties.Fleets) == 0, "and taken back"); await Push(_page, Texts.Get("duty.Fleets"));
        _host.Speed = 4; end = Time.GetTicksMsec() + 20_000; while (Now.Day < 45 * 360 && Now.Me!.Alive && Time.GetTicksMsec() < end) { _alert.Visible = false; _host.Speed = 4; await Frames(5); }
        _host.Speed = 0; await Frames(10); Expect(Now.Day >= 45 * 360 || !Now.Me!.Alive, $"the game goes on to year {Now.Day / 360} with {Now.Me!.Systems} systems"); _alert.Visible = false;
    }

    /// <summary>In and out of systems with the mouse and the keys.</summary>
    private async Task Space()
    {
        int home = Now.Me!.Capital; await Press(Key.Escape); Expect(_map.Inside < 0 && !_shade.Visible, "Esc goes out to the galaxy");
        _map.Centre(home); await Frames(2); var p = _map.GlobalPosition + _map.PositionOf(home); Expect(p.DistanceTo(_map.GetGlobalRect().GetCenter()) < 60, "the middle of the map is the middle of the free space");
        await Tap(p, MouseButton.Left, twice: true); await Frames(3); Expect(_map.Inside == home && _map.Selected == home, "two clicks go into a system");
        var world = _map.Near.Globes[0]; var at = _map.GlobalPosition + _map.PositionOf(world); await Click(at); await Frames(3); Expect(_map.Following == world.Planet && (_map.GlobalPosition + _map.PositionOf(world)).DistanceTo(_map.GetGlobalRect().GetCenter()) < 30, "a click on a world brings the camera to it"); await Picture("world");
        await Push(_back, Texts.Get("galaxy")); Expect(_map.Inside < 0, "the button goes back to the galaxy");
        p = _map.GlobalPosition + _map.PositionOf(home); for (int i = 0; i < 40 && _map.Inside < 0; i++) { await Tap(p, MouseButton.WheelUp); }
        Expect(_map.Inside == home, "the wheel goes in too"); p = _map.GetGlobalRect().GetCenter(); for (int i = 0; i < 40 && _map.Inside >= 0; i++) { await Tap(p, MouseButton.WheelDown); }
        Expect(_map.Inside < 0, "and out"); await Push(_tabs, Texts.Get("tab.System")); await Picture("before-enter"); await Push(_page, Texts.Get("enter")); Expect(_map.Inside == home, "and so does the button of the page"); await Outside();
    }

    /// <summary>A pact from the offer to the farewell.</summary>
    private async Task Pacts()
    {
        _host.AutoPause = true; StartGame(new Setup(15, 100, 4, 0), true); await Until(() => Now.Human == 0 && Now.Seed == 15 && Now.Day < 30, "a game to look for partners"); _host.Delegate(Duties.All & ~Duties.Diplomacy, true); await Outside();
        await Push(_tabs, Texts.Get("tab.Empires")); Expect(Now.Can(new(CommandKind.OfferPact, 0, 1)) == Refusal.NotAllowed, "nobody signs pacts in the first years");
        ulong end = Time.GetTicksMsec() + 40_000; int asks = -1; string accept = Texts.Get("pact.accept");
        while (Time.GetTicksMsec() < end && Now.Me!.Alive) { if (_alert.Visible && All<Button>(_alert).Any(b => b.Text == accept)) { asks = Now.Empires.First(e => _alertText.Text.EndsWith(Texts.Get("al.PactOffered", Texts.Empire(Now, e.Id)))).Id; break; } _alert.Visible = false; if (_find.Visible) CloseFind(false); if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 4; await Frames(2); }
        Expect(asks > 0, "an empire that is afraid offers a pact"); if (asks < 0) return; Expect(_host.Speed == 0, "and the game waits"); await Picture("pact-offer");
        int day = Now.Day; await Push(_alert, accept); await Until(() => Now.Me!.Pacts.Any(p => p.With == asks), "one press signs it"); _host.AutoPause = false; _host.Alerts.Clear(); _alert.Visible = false; _host.Speed = 3;
        await Until(() => Now.Day > day + 90, "three months pass"); _host.Speed = 0; await Frames(10); var pact = Now.Me!.Pacts.FirstOrDefault(p => p.With == asks); Expect(pact is not null, "they are still partners"); if (pact is null) return;
        Expect(pact.Trust >= C.Rules.TrustStart && (pact.Trade > 0) == Now.Routes.Any(r => r.A == 0 && r.B == asks), "partners trade while the way is open"); await Picture("pact");
        Expect(Now.Can(new(CommandKind.DeclareWar, 0, asks)) == Refusal.NotAllowed, "nobody attacks a partner"); await Push(_page, Texts.Get("pact.leave")); Expect(Now.Me!.Pacts.Any(p => p.With == asks), "one press on leaving only asks");
        await Push(_page, Texts.Get("pact.leave.sure")); await Until(() => Now.Me!.Pacts.All(p => p.With != asks), "the second one leaves"); Expect(Now.Can(new(CommandKind.DeclareWar, 0, asks)) == Refusal.NotAllowed, "and a truce begins"); _host.Alerts.Clear(); _alert.Visible = false; _host.Delegate(Duties.All, true);
    }

    /// <summary>A press on a technology in its sky.</summary>
    private async Task Touch(int tech) { _scroll.ScrollVertical = 0; await Frames(3); var sky = All<TechSky>(_page).First(x => x.IsVisibleInTree()); await Click(sky.GlobalPosition + sky.Spot(tech)); await Frames(2); }

    /// <summary>The sky of technologies, the choice between two schools and what is seen of it in the world.</summary>
    private async Task Schools()
    {
        _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Seed == 15 && Now.Human == 0 && Now.Day < 60, "a game of a scholar"); _host.Delegate(Duties.All & ~Duties.Research, true); await Outside(); await Push(_tabs, Texts.Get("tab.Research"));
        bool Reads(string text) => All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == text);
        var plain = Enumerable.Range(0, C.Techs.Length).Where(t => !C.Techs[t].IsSchool).ToArray();
        foreach (string language in new[] { "en", "es" }) { Texts.Language = language; foreach (int t in plain) { await Touch(t); Expect(Reads(Texts.Get("tech." + C.Techs[t].Id)), $"a press shows {C.Techs[t].Id} in {language}"); foreach (int s in Enumerable.Range(0, C.Techs.Length).Where(s => C.SchoolOf[s] == t)) Expect(Reads(Texts.About(C, s).Replace(" %", "\u00a0%")), $"with what {C.Techs[s].Id} does"); } }
        int root = plain.First(t => C.SchoolOf.Contains(t) && C.TechRequires[t].Length == 0), first = Array.IndexOf(C.SchoolOf, root), other = C.Rival[first]; await Touch(root); string cost = Texts.Get("research", Amount(Now.Terms!.Techs[root])); await Push(_page, cost); await Until(() => Now.Me!.Research == root, "a press on its button begins it");
        Expect(Now.Can(new(CommandKind.Research, 0, first)) != Refusal.None && !All<Button>(_page).Any(b => b.IsVisibleInTree() && b.Text.StartsWith(Texts.Get("school.take", "").TrimEnd(')'))), "no school is open yet");
        ulong end = Time.GetTicksMsec() + 60_000; while (Now.Me!.TechLevels[root] < C.Rules.SchoolLevel && Time.GetTicksMsec() < end) { if (Now.Me.Research < 0) Order(CommandKind.Research, root); _alert.Visible = false; _host.Speed = 4; await Frames(1); } _host.Speed = 0; await Frames(6);
        Expect(Now.Me!.TechLevels[root] >= C.Rules.SchoolLevel, $"the technology reaches level {C.Rules.SchoolLevel} in year {Now.Day / 360}"); if (Now.Me.Research >= 0) await Until(() => _page.IsVisibleInTree(), "the page waits"); await Touch(root); Expect(Reads(Texts.Get("school.two")), "the page asks for a school"); await Picture("choice");
        await Push(_page, Texts.Get("school.take", Amount(Now.Terms!.Techs[first]))); await Until(() => Now.Me!.Research == first, "one press follows it");
        end = Time.GetTicksMsec() + 60_000; while (Now.Me!.TechLevels[first] == 0 && Time.GetTicksMsec() < end) { _alert.Visible = false; _host.Speed = 4; await Frames(1); } _host.Speed = 0; await Frames(6); Expect(Now.Me!.TechLevels[first] == 1, "the school is ours"); Expect(Now.Can(new(CommandKind.Research, 0, other)) != Refusal.None, "and the other one is closed");
        await Touch(root); Expect(Reads(Texts.Get("school.closed", Texts.Get("tech." + C.Techs[other].Id))), "the page says so"); _map.Enter(Now.Me!.Capital); await Until(() => _map.Inside == Now.Me!.Capital && _map.Near.Schools.Any(x => x.Id == C.Techs[first].Id), "its machine flies at the capital"); _map.Follow(_map.Near.Main(Now)!.Planet); await Until(() => _map.Painter.Idle, "with the worlds painted"); await Picture("machine");
        await Push(_warnings, Texts.Get("warn.research")); Expect(_tab == Tab.Research, "the warning asks for the next one"); await Outside();
    }

    /// <summary>What explorers find: the pause, the question, the answer and the signals that come later.</summary>
    private async Task Finds()
    {
        _host.AutoPause = true; StartGame(new Setup(15), true); await Until(() => Now.Seed == 15 && Now.Human == 0 && Now.Day == 0, "a game of an explorer"); await Until(() => _map.Inside == Now.Me!.Capital, "that begins at home"); await Outside(); _host.Speed = 3; await Until(() => _find.Visible, "a find opens its card"); await Frames(3);
        int at = _findAt, day = Now.Day; var def = C.Finds[FindAt(at)!.Def]; Expect(_host.Speed == 0, "and the game waits"); await Picture("card");
        await Push(_findPage, Texts.Get("find.later")); Expect(_findAt != at, "it can wait"); // another one may have been found on the same day
        for (int i = 0; i < 3 && _find.Visible; i++) { await Push(_findPage, Texts.Get("find.later")); await Frames(3); }
        await Until(() => Now.Day > day, "and the clock goes on by itself"); _host.Speed = 0; await Frames(6); _host.Alerts.Clear(); if (_find.Visible) CloseFind(false); await Push(_warnings, Texts.Get("warn.find", Texts.Get("find." + def.Id))); Expect(_find.Visible && _findAt == at, "the button over the map brings it back");
        await Push(_findPage, Texts.Get("find.look")); await Frames(5); Expect(!_find.Visible && _map.Inside == at && _map.Selected == at && (_map.GlobalPosition + _map.PositionOf(_map.Near.Thing!.Value)).DistanceTo(_map.GetGlobalRect().GetCenter()) < 30, "one press goes to the thing itself"); await Picture("there");
        await Push(_page, Texts.Get("find.decide")); Expect(_find.Visible, "its system asks as well"); var c = def.Choices[^1]; await Push(_findPage, Texts.Get($"find.{def.Id}.{c.Id}")); await Until(() => _findDone is not null, "an answer is told at once, while paused"); await Picture("told");
        Expect(FindAt(at) is null && Now.News.Any(n => n.Kind == EventKind.Decided && n.A == at), "it is over and in the news"); await Push(_findPage, Texts.Get("ok")); Expect(!_find.Visible, "and the card closes"); await Outside();
        _host.AutoPause = false; _host.Delegate(Duties.Survey, false); _host.Delegate(Duties.All & ~Duties.Survey & ~Duties.Finds, true); for (int i = 0; i < 8 && (i == 0 || Now.Me!.Finds.All(f => f.Open)); i++) { _host.Speed = 4; await Until(() => { _alert.Visible = false; if (_find.Visible) CloseFind(false); _host.Alerts.Clear(); if (!Now.Me!.Finds.Any(f => !f.Open && f.DaysLeft > 120) || World.MaxSurveys <= Now.Me.Projects.Count(p => p.Kind is ProjectKind.Survey or ProjectKind.Study)) return false; _host.Speed = 0; return true; }, "years later a signal comes", 30); await Frames(10); } // at full speed a signal can fade before the clock stops
        if (Now.Me!.Finds.FirstOrDefault(f => !f.Open) is not { } signal) { Expect(false, "the signal is gone"); return; }
        await Push(_warnings, Texts.Get("warn.signal", Texts.SystemName(Now.Seed, signal.System))); Expect(_map.Selected == signal.System, "its button shows where"); await Push(_page, Texts.Get("do.study", Now.Terms!.StudyDays)); await Until(() => Now.Me!.Projects.Any(p => p.Kind == ProjectKind.Study), "an explorer goes there");
        _map.VisitFind(signal.System); await Until(() => _map.Painter.Idle, "with its worlds painted"); await Frames(20); await Picture("study"); _host.AutoPause = true; _host.Speed = 3; await Until(() => { if (_find.Visible) { if (_findAt == signal.System) return true; CloseFind(false); } _alert.Visible = false; if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 3; return false; }, "and finds out what it is", 30); // other news may stop the game before await Picture("signal"); CloseFind(false); _host.Speed = 0; await Outside();
    }

    /// <summary>A region from its first question to its own flag.</summary>
    /// <summary>Changes the game that is being played, through a save: to set a scene that would take years to happen.</summary>
    private async Task Stage(Action<World> change)
    {
        const int Header = 24; string file = System.IO.Path.Combine(_folder, "stage.sav"); System.IO.File.Delete(file); _host.Speed = 0; _host.Save(file); await Until(() => System.IO.File.Exists(file), "a scene is saved"); byte[] all = await System.IO.File.ReadAllBytesAsync(file);
        World w; using (var from = new System.IO.MemoryStream(all, Header, all.Length - Header)) w = SaveGame.Read(from, C); change(w); using (var to = System.IO.File.Create(file)) { to.Write(all, 0, Header); SaveGame.Write(to, w); }
        int game = Now.Game; _host.Load(file); await Until(() => Now.Game > game && _shown == Now, "and set"); await Frames(6);
    }

    private static void Enemies(World w, int other) { foreach (var (a, b) in new[] { (0, other), (other, 0) }) { var e = w.Empires[a]; e.AtWar[b] = true; e.Since[b] = w.Day; e.Lost[b] = 0; e.Stake[b] = w.Holds(a); } }
    private static Fleet Put(World w, int owner, int system, params int[] ships) { var f = new Fleet { Id = w.NextFleet++, Owner = owner, System = system, Supply = w.Content.Rules.SupplyDays, Ships = ships, Damage = new long[ships.Length] }; w.Fleets.Add(f); return f; }

    /// <summary>Each ship has a job, and it is told and seen.</summary>
    private async Task Roles()
    {
        bool Reads(string text) => All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == text); SystemStage Stand() => All<SystemStage>(_map).First();
        _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); _host.Delegate(Duties.Fleets, false); await Until(() => (Now.Duties & Duties.Fleets) == 0, "fleets are ours"); SetTab(Tab.Fleets); int home = Now.Me!.Capital;
        foreach (string language in new[] { "en", "es" }) { Texts.Language = language; WriteTexts(); await Frames(3); Expect(C.Ships.All(s => Reads(Texts.Get("ship." + s.Id + ".role"))), $"the job of each ship is told in {language}"); Expect(ShipTip(2).Contains(Texts.Get("ship.cover", 3, C.Rules.CoverPercent)) && !ShipTip(0).Contains(Texts.Get("ship.cover", 3, C.Rules.CoverPercent)), "and only the aegis shelters"); }
        await Stage(w => { w.Fleets.Clear(); Put(w, 0, home, 12, 7, 5); Put(w, 0, home, 9, 0, 1); Put(w, 0, home, 4, 0, 0); }); WriteTexts(); await Frames(4); Expect(Reads(Texts.Get("shelter.part", 100)) && Reads(Texts.Get("shelter.part", 75)) && Reads(Texts.Get("shelter.none")), "a fleet tells how much of it is sheltered");
        await Visit(home); Expect(Stand().Sheltering == 0, "in peace the shelters are closed");
        await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 0, home, 24, 14, 10); Put(w, 1, home, 24, 14, 0); }); await Visit(home); _host.Speed = 1; await Until(() => Stand().Sheltering == 3, "in a battle three of them open", 10); await Picture("battle"); _host.Speed = 0;
        await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 1, home, 8, 4, 6); w.Systems[home].SiegeBy = 1; }); await Visit(home); _host.Speed = 1; await Until(() => Stand().Falling > 0, "besieging aegis throw at the world", 15); await Until(() => Now.Systems[home].SiegePercent > 0 || Now.Systems[home].Owner != 0, "and the siege goes on", 15); await Picture("siege"); _host.Speed = 0;
        await Stage(w => { w.Fleets.Clear(); }); await Visit(home); Expect(Stand().Sheltering == 0, "nothing is left behind"); _map.Leave();
    }

    /// <summary>A navy led by banners: raised, adjusted, sent and retired with the mouse, and seen on the map.</summary>
    private async Task Standing()
    {
        bool Reads(string text) => All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == text); BannerView? First() => Now.Me!.Banners.FirstOrDefault();
        _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); _host.Delegate(Duties.All & ~(Duties.Fleets | Duties.Shipyards | Duties.Diplomacy), true); SetTab(Tab.Fleets); WriteTexts(); await Frames(4);
        foreach (string language in new[] { "en", "es" }) { Texts.Language = language; WriteTexts(); await Frames(3); foreach (var t in C.Templates) { await Push(_page, Texts.Get("template." + t.Id)); await Frames(3); Expect(Reads(Texts.Get("template." + t.Id + ".text")), $"{t.Id} is explained in {language}"); } }
        await Push(_page, Texts.Get("template.swarm")); await Frames(3); await Push(_page, Texts.Get("banners.raise", 20)); await Until(() => First() is { Template: 1, Size: 20, Stance: Stance.Guard }, "a banner is raised with two clicks"); await Frames(4); Expect(Reads(BannerTexts.Name(1)) && Reads(Texts.Get("doing.none")), "and tells that its ships are being built"); await Picture("raised");
        await Push(_page, Texts.Get("stance.Campaign")); await Until(() => First()!.Stance == Stance.Campaign, "it takes an order"); await Push(_page, Texts.Get("banner.adjust")); await Frames(4); await Push(_page, Texts.Get("banner.more") + " +10"); await Until(() => First()!.Size == 30, "it grows"); await Push(_page, Texts.Get("banner.less") + " −10"); await Until(() => First()!.Size == 20, "and shrinks");
        Choose(Now.Me!.Capital); await Frames(3); await Push(_page, Texts.Get("banner.base.here", Texts.SystemName(Now.Seed, Now.Me.Capital))); await Until(() => First()!.Base == Now.Me!.Capital, "it gets a post"); await Frames(4); await Push(_page, Texts.Get("banner.base.free")); await Until(() => First()!.Base < 0, "and loses it");
        _host.Delegate(Duties.Expand | Duties.Colonies, false); await Stage(w => { w.Empires[0].Stock[1] = w.Storage(0); w.Systems[w.Systems[w.SystemOf(w.Empires[0].Capital)].Lanes[0]].Owner = 0; foreach (var e in w.Empires) if (e != w.Empires[0]) e.Since[0] = w.Empires[0].Since[Array.IndexOf([.. w.Empires], e)] = w.Day; }); // enough ore, a second system, and nobody attacks before they are built
        _host.Speed = 4; await Until(() => { _alert.Visible = false; if (_find.Visible) CloseFind(false); if (_host.Speed == 0) _host.Speed = 4; return First() is { With: >= 10 }; }, "the yards fill it without another order", 60); _host.Speed = 0; await Frames(4); int id = First()!.Fleet; Expect(Now.Fleets.First(f => f.Id == id).Banner == 1 && Reads(BannerTexts.Doing(Now, First()!)), "its fleet carries it and the page tells what it does");
        _map.Leave(); _map.Centre(Now.Fleets.First(f => f.Id == id).From); await Frames(20); Expect(All<Standard>(_map).Any(s => s.Number == 1 && s.IsVisibleInTree()), "a banner of light flies over it on the map"); await Picture("map");
        var at = Now.Fleets.First(f => f.Id == id); if (at.From == at.To) { await Visit(at.From); await Frames(20); Expect(All<Standard>(_map).Any(s => s.IsVisibleInTree()), "and in its system"); await Picture("system"); _map.Leave(); }
        await Push(_page, Texts.Get("select")); await Frames(3); Expect(_map.Chosen.Contains(id), "it can be chosen"); int own = Enumerable.Range(0, Now.Systems.Length).First(s => Now.Systems[s].Owner == 0 && s != Now.Fleets.First(f => f.Id == id).From); Send(own); await Until(() => First()!.Base == own, "and sent to a new post by hand");
        _host.Delegate(Duties.Fleets, true); await Until(() => (Now.Duties & Duties.Fleets) != 0, "an advisor leads the rest"); await Frames(3); Expect(Reads(Texts.Get("banners.advisor")), "and the page explains who leads what"); _host.Delegate(Duties.Fleets, false); await Until(() => (Now.Duties & Duties.Fleets) == 0, "back");
        string file = System.IO.Path.Combine(_folder, "banner.sav"); int size = First()!.With; _host.Save(file); await Until(() => System.IO.File.Exists(file), "saved"); Order(CommandKind.DropBanner, 1); await Until(() => First() is null, "gone"); _host.Load(file); await Until(() => First() is { Template: 1 } b && b.With == size && b.Base == own, "a save keeps it");
        await Frames(4); if (_adjust != 1) await Push(_page, Texts.Get("banner.adjust")); await Frames(3); await Push(_page, Texts.Get("banner.drop")); await Frames(3); Expect(First() is not null, "one click does not retire it"); await Push(_page, Texts.Get("banner.drop.sure")); await Until(() => First() is null, "two do"); await Frames(6); Expect(Now.Fleets.Any(f => f.Id == id && f.Banner == 0) && !All<Standard>(_map).Any(s => s.IsVisibleInTree()), "its ships stay without a sign");
        int largest = Now.Fleets.Where(f => f.Owner == 0 && f.Banner == 0).OrderByDescending(f => f.Size).ThenBy(f => f.Id).First().Id; await Push(_page, Texts.Get("banner.give")); await Until(() => First() is { } b && b.Fleet == largest, "and the largest fleet can get a new one");
    }

    /// <summary>Every species can be met in the menu, and what only it does can be read and seen in a game.</summary>
    private async Task Kinds()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text);
        foreach (string language in new[] { "en", "es" })
        {
            Texts.Language = language; _menu.Refresh(); await Frames(3);
            for (int k = C.Species.Length - 1; k >= 0; k--)
            {
                await Push(_menu, Texts.Get("being." + C.Species[k].Id)); await Frames(3); Expect(_menu.Species == k && Reads(_menu, SpeciesTexts.Rule(C, k)) && Reads(_menu, Texts.Get("rule." + C.Species[k].Trait)), $"{C.Species[k].Id} tells its rule in {language}");
                Expect(_guest.Visible && _guest.Being == C.Species[k].Id && _menu.GetGlobalRect().End.Y <= GetViewportRect().Size.Y && !_menu.GetGlobalRect().Intersects(_guest.GetGlobalRect().Grow(-60)), "and stands beside the menu");
            }
        }
        for (int k = 0; k < C.Species.Length; k++)
        {
            _host.AutoPause = false; StartGame(new Setup(15, FirstSpecies: k), true); await Until(() => Now.Human == 0 && Now.Me!.Species == k && Now.Day < 60, "a game of " + C.Species[k].Id); _host.Delegate(Duties.All, true); await Until(() => Now.Duties == Duties.All, "with advisors"); _host.Speed = 4;
            bool Shows() { var life = Now.Me!.Life; return C.Species[k].Trait switch { Trait.OreEaters => life.EatsOre > 0 && life.EatsFood == 0, Trait.AnyWorld => Now.Colonies.Any(c => c.Owner == 0 && Now.Planets[c.Planet].Habitability < C.Rules.MinHabitability), Trait.Shipborn => life is { Working: > 0, CrewOre: > 0 }, _ => Now.Me!.Regions.All(r => r.Asks < 0) && Now.Colonies.Where(c => c.Owner == 0).All(c => c.AutonomistPercent == 0) && Now.Day > 20 * SimHost.Year }; }
            await Until(Shows, "its rule works", 30); _host.Speed = 0; _alert.Visible = false; await Frames(6); SetTab(Tab.Empires); WriteTexts(); await Frames(4); Expect(Reads(_page, SpeciesTexts.Rule(C, k)) && All<Showcase>(_page).Any(s => s.Being == C.Species[k].Id), "and is on the page of empires, with a living being"); await Picture("page" + k);
            int home = Now.Me!.Capital; _map.Enter(home); await Until(() => _map.Inside == home && _map.Near.Main(Now) is { Port: not null }, "its capital has a port"); Expect((string)_map.Near.Main(Now)!.Port!.GetMeta("model") == "port_" + C.Species[k].Id, "of its own kind"); await Picture("port" + k); _map.Leave();
        }
    }

    private async Task Regions()
    {
        _host.AutoPause = true; ulong seed = ulong.Parse(Arg("--seed", "23")); StartGame(new Setup(seed, FirstSpecies: 2), true); await Until(() => Now.Human == 0 && Now.Seed == seed && Now.Day < 60, "a game that will grow too wide"); _host.Delegate(Duties.All & ~Duties.Regions, true); await Outside();
        async Task Next(Func<bool> ready, double seconds, string what) { ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); while (!ready() && Time.GetTicksMsec() < end) { if (_find.Visible) CloseFind(true); /* the duskwings also stop the game */ if (!_find.Visible) { _alert.Visible = false; if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 4; } await Frames(1); } Expect(ready(), what); }
        await Next(() => _find.Visible && _regionAt >= 0, 45, "a region asks for something"); if (_regionAt < 0) return; await Frames(3); int at = _regionAt; var r = RegionAt(at)!; string name = SystemNameOf(at); var def = C.Demands[r.Asks]; Expect(_host.Speed == 0 && r.Tension >= C.Rules.RegionAsk && r.DaysLeft > C.Rules.RegionDays - 40, "and the game waits for the answer");
        foreach (string language in new[] { "en", "es" }) { Texts.Language = language; WriteTexts(); await Frames(4); foreach (var a in def.Answers) Expect(All<Button>(_findPage).Any(b => b.IsVisibleInTree() && b.Text == Texts.Get($"demand.{def.Id}.{a.Id}")), $"it can be answered with {a.Id} in {language}"); Expect(_find.GetGlobalRect().End.Y <= GetViewportRect().Size.Y, "and the card fits"); }
        await Push(_findPage, Texts.Get("find.later")); Expect(!_find.Visible || _regionAt != at, "it can wait"); _host.Speed = 0; await Frames(4); _host.Alerts.Clear(); CloseFind(false); /* another one may have asked meanwhile */ await Push(_warnings, Texts.Get("warn.region", name)); Expect(_find.Visible && _regionAt == at, "the button over the map brings it back");
        await Push(_findPage, Texts.Get("region.see")); await Frames(5); Expect(!_find.Visible && _map.Inside == at && _map.Near.HallAt is { } hall && (_map.GlobalPosition + _map.PositionOf(hall)).DistanceTo(_map.GetGlobalRect().GetCenter()) < 40, "one press goes to its hall"); await Picture("hall");
        await Push(_page, Texts.Get("region.listen")); int before = RegionAt(at)!.Tension; await Push(_findPage, Texts.Get($"demand.{def.Id}.{def.Answers[^1].Id}")); await Until(() => _regionDone is not null, "the answer is told at once, while paused"); Expect(RegionAt(at) is { Asks: < 0 } now && now.Tension == before - def.Answers[^1].Relief, "and the tension moved as the card had said"); await Picture("told"); await Push(_findPage, Texts.Get("ok")); Expect(!_find.Visible, "the card closes"); await Outside();
        await Push(_tabs, Texts.Get("tab.Colonies")); Expect(All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("region", name)), "the page of colonies lists it"); await Picture("page");
        // Generosity: the others hear it, and it costs something in the whole empire.
        await Stage(w => { var e = w.Empires[0]; e.Precedent = 0; e.Stock[1] = w.Storage(0); foreach (int far in Enumerable.Range(0, w.Systems.Count).Where(s => w.JumpsFromCapital(0, s) >= C.Rules.RegionJumps && w.Systems[s].Owner == 0 && e.Regions.All(o => o.Seat != s)).Take(2)) e.Regions.Add(new Region { Seat = far, Since = w.Day, Answered = w.Day, Tension = 550 }); foreach (var x in e.Regions) if (x.Seat == at) { x.Asks = (int)Demand.Levy; x.Until = w.Day + 300; x.Share = 0; } }); _host.Alerts.Clear(); CloseFind(false); await Outside();
        OpenRegion(at); await Frames(4); foreach (string language in new[] { "en", "es" }) foreach (var size in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900) }) { GetWindow().Size = size; Texts.Language = language; WriteTexts(); await Frames(6); Expect(All<Label>(_findPage).Any(l => l.IsVisibleInTree() && l.Text == RegionTexts.Precedent(C, 0)) && All<Label>(_findPage).Any(l => l.Text.Contains(Texts.Get("ans.precedent", C.Demands[(int)Demand.Levy].Answers[0].Precedent))), $"the card tells the price of giving in {language}"); Expect(GetViewportRect().Encloses(_find.GetGlobalRect()), $"and fits {size}: {_find.GetGlobalRect()}"); await Picture($"price-{size.X}-{language}"); }
        await Push(_findPage, Texts.Get("demand.Levy.lighter")); await Until(() => _regionDone is not null, "it is granted"); await Frames(110); int paid = C.Demands[(int)Demand.Levy].Answers[0].Precedent; Expect(Now.Me!.Precedent == paid * 10 && All<Label>(_findPage).Any(l => l.Text == Texts.Get("precedent.now", 0, paid)), "the precedent grows and the card tells it"); int voices = Now.Me.Regions.Count(o => o.Seat != at && o.Systems.Length > 1); Expect(voices == 0 || All<Showcase>(_findPage).Any(s => s.News > 0), $"and the news flies to the {voices} others"); await Picture("news"); await Push(_findPage, Texts.Get("ok"));
        await Push(_tabs, Texts.Get("tab.Colonies")); Expect(All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == RegionTexts.Precedent(C, Now.Me.Precedent)), "and so does the page of colonies"); await Picture("precedent"); _map.Leave(); _map.Centre(at); await Frames(20); await Picture("whispers"); await Outside();
        // From here on everything is refused. It is close to its last word already: otherwise the end of the game can come first, and that depends on the clock of this computer.
        Task Anger() => Stage(w => { foreach (var x in w.Empires[0].Regions) { /* all of them: a war may have taken the first one */ x.Tension = Math.Max(x.Tension, x.Warned ? 2000 : /* enough for this month */ C.Rules.RegionLast * 10 - 5); if (!x.Warned) x.Answered = w.Day - C.Rules.RegionPause; } }); await Anger(); _host.Alerts.Clear(); CloseFind(false); await Outside();
        bool warned = false; ulong stop = Time.GetTicksMsec() + 60_000; bool Left() => Now.Empires.Any(e => e.Parent == 0);
        while (!Left() && Time.GetTicksMsec() < stop) { await Next(() => Left() || (_find.Visible && _regionAt >= 0), 45, "the next question"); if (Left()) break; if (_regionDone is not null) { CloseFind(false); continue; } if (RegionAt(_regionAt) is not { Asks: >= 0 } x) { CloseFind(false); continue; } if (x.Warned && !warned) { warned = true; await Picture("last"); } int seat = _regionAt; Order(CommandKind.AnswerRegion, seat, C.Demands[x.Asks].Answers.Length - 1); await Until(() => RegionAt(seat) is not { Asks: >= 0 }, "a refusal"); await Frames(3); CloseFind(false); if (!Left()) await Anger(); }
        Expect(warned && Left(), $"a region that is never heard warns ({warned}) and then leaves ({Left()}, year {Now.Day / 360}, {Now.Me!.Systems} systems, winner {Now.Winner}, tension {string.Join("/", Now.Me.Regions.Select(r => r.Tension))})"); if (!Left()) return; var free = Now.Empires.First(e => e.Parent == 0); for (int i = 0; i < 200 && !_alert.Visible; i++) { if (_meeting >= 0) CloseFind(true); await Frames(1); } Expect(_alert.Visible && _host.Speed == 0, "the game stops to tell it"); await Picture("left");
        Expect(Texts.Empire(Now, free.Id) == Texts.Get("empire.free", SystemNameOf(free.Seat)) && Now.Me!.Enemies.Contains(free.Id), "it has the name of its seat and is an enemy"); await Push(_alert, Texts.Get("free.let")); await Until(() => !Now.Me!.Enemies.Contains(free.Id), "one press lets it go"); _host.Speed = 0; _host.Alerts.Clear(); _alert.Visible = false; if (_find.Visible) CloseFind(false); await Outside();
        await Push(_tabs, Texts.Get("tab.Empires")); Expect(All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("free.was", Texts.Empire(Now, 0))), "the page of empires tells where it came from"); _host.AutoPause = false; _host.Delegate(Duties.All, true);
    }

    /// <summary>The Threshold from the first stone to the end of the game.</summary>
    private async Task Threshold()
    {
        _host.AutoPause = false; StartGame(new Setup(337), true); await Until(() => Now.Human == 0 && Now.Seed == 337 && Now.Day < 60, "a game with a great work"); await Outside(); int home = Now.Me!.Capital; var begin = new Command(CommandKind.BeginWork, 0, home);
        Expect(Now.Can(begin) == Refusal.NotAllowed, "nobody can begin the Threshold at once"); await Push(_tabs, Texts.Get("tab.Research")); Expect(All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("work.need", C.Rules.WorkTechs, Now.Me.Techs)), "and the page tells what it needs"); _host.Delegate(Duties.All, true);
        async Task Run(Func<bool> until, string what, double seconds) { ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); while (!until() && Time.GetTicksMsec() < end && Now.Me!.Alive) { _alert.Visible = false; _host.Speed = 4; await Frames(1); } _host.Speed = 0; await Frames(6); Expect(until(), $"{what} (year {Now.Day / 360})"); }
        await Run(() => Now.Me!.Techs >= C.Rules.WorkTechs - 4, "the empire learns", 40); _host.Delegate(Duties.Research, false); await Until(() => (Now.Duties & Duties.Research) == 0, "the player takes science back");
        for (int i = 0; i < 12 && Now.Me!.Techs < C.Rules.WorkTechs; i++) { if (Now.Me.Research < 0) { int t = Enumerable.Range(0, C.Techs.Length).First(x => Now.Can(new(CommandKind.Research, 0, x)) == Refusal.None); Order(CommandKind.Research, t); await Until(() => Now.Me!.Research == t, "one more is chosen"); } await Run(() => Now.Me!.Research < 0 || Now.Me.Techs >= C.Rules.WorkTechs, "a last technology", 20); }
        const Duties buyers = Duties.Expand | Duties.Colonies | Duties.Shipyards | Duties.Finds; _host.Delegate(buyers, false); await Until(() => (Now.Duties & buyers) == 0, "and stops spending");
        await Run(() => Now.Me!.Stock[1] >= Now.Me.Work.Ore + 50_000, "there is ore for the first stage", 20); SetTab(Tab.Research); WriteTexts(); await Push(_page, Texts.Get("work.begin", Amount(Now.Me!.Work.Ore))); await Until(() => Now.Me!.Work is { Paid: true, Stage: 0 } w && w.At == home, "one press begins it");
        await Push(_warnings, Texts.Get("warn.work")); await Push(_page, Texts.Get("work.on")); await Until(() => Now.Me!.Work.Active && Now.Me.Research == C.Techs.Length, "another one gives it the insight"); await Push(_page, Texts.Get("work.see")); await Frames(5); Expect(_map.Inside == home && _map.Near.HasRing && _tab == Tab.System, "the ring stands around the star"); await Until(() => _map.Painter.Idle, "with its worlds painted"); await Picture("work-begun"); await Outside();
        await Stage(w => { foreach (var e in w.Empires) Array.Clear(e.AtWar); foreach (var x in w.Systems) x.SiegeBy = -1; w.Moot.Laws.Add(new Law { Motion = (int)Motion.LongTruce, Target = -1, Until = w.Day + 7200 }); }); // in some games a rival took the capital first
        await Run(() => Now.Me!.Work.Stage == 1 || Now.Me.Work.At < 0, "a stage ends", 25); Expect(Now.Me!.Work is { Stage: 1, Paid: false } && Now.News.Any(n => n.Kind == EventKind.WorkStage && n.Empire == 0 && n.B == 1), "and it is in the news"); SetTab(Tab.Research); WriteTexts();
        if (Now.Can(new(CommandKind.RaiseWork, 0, 0)) != Refusal.None) await Run(() => Now.Me!.Stock[1] >= Now.Me.Work.Ore + 50_000, "there is ore for the next one", 20); WriteTexts(); await Push(_page, Texts.Get("work.raise", 2, Amount(Now.Me!.Work.Ore))); await Until(() => Now.Me!.Work.Paid, "the next one is paid");
        _host.Delegate(Duties.All, true); _host.Alerts.Clear(); _host.AutoPause = true; int warned = 0; bool over = false; ulong stop = Time.GetTicksMsec() + 45_000; // rivals warn, and somebody wins
        while (!over && Time.GetTicksMsec() < stop)
        {
            if (_find.Visible) CloseFind(true);
            if (_alert.Visible) { string text = _alertText.Text; over = Now.Winner >= 0 && text is var x && (x == Texts.Get("al.win") || x == Texts.Get("al.win.1") || x == Texts.Get("al.lose", Texts.Empire(Now, Now.Winner)) || x == Texts.Get("al.lose.1", Texts.Empire(Now, Now.Winner))); if (over) { await Picture("work-over"); break; } if (Now.Empires.Any(e => e.Work.At >= 0 && text == Texts.Get("al.WorkStage", Texts.Empire(Now, e.Id), Texts.SystemName(Now.Seed, e.Work.At), C.Rules.WorkStages - 2, C.Rules.WorkStages)) && warned++ == 0) await Picture("work-warning"); _alert.Visible = false; _host.Resume(); }
            if (_host.Speed == 0 && _host.Alerts.IsEmpty && !_alert.Visible || _host.Speed is > 0 and < 4) _host.Speed = 4; await Frames(2);
        }
        Expect(over, $"somebody wins in year {Now.Day / 360}: {Now.WonBy}, {warned} warnings, systems {string.Join("/", Now.Empires.Select(e => e.Systems))}, winner {Now.Winner}"); if (over && Now.WonBy == Victory.Threshold) { await Push(_alertButtons, Texts.Get("work.see")); await Frames(5); Expect(_map.Inside == Now.Empires[Now.Winner].Work.At, "one press shows the open way"); await Until(() => _map.Painter.Idle, "with its worlds"); await Frames(200); await Picture("work-open"); }
        _host.Speed = 0; await Frames(5); _alert.Visible = false; _host.Alerts.Clear(); // the other end, whoever has won
        if (Now.Empires.FirstOrDefault(e => e.Work.At >= 0) is { } maker) { _host.Alerts.Enqueue(new WorldEvent(Now.Day, EventKind.Victory, maker.Id, -1, (int)Victory.Threshold)); await Frames(4); Expect(_alert.Visible && _alertText.Text == (maker.Id == 0 ? Texts.Get("al.win.1") : Texts.Get("al.lose.1", Texts.Empire(Now, maker.Id))), "a victory by the Threshold is told as such"); await Picture("work-lost"); await Push(_alertButtons, Texts.Get("work.see")); await Frames(3); Expect(_map.Inside == maker.Work.At && !_alert.Visible, "and leads to the star"); }
        foreach (var tab in Enum.GetValues<Tab>()) { SetTab(tab); WriteTexts(); await Frames(2); } _alert.Visible = false; _host.Speed = 0; _host.AutoPause = false; await Outside();
    }

    private async Task Sizes()
    {
        // A rich empire, so that every page is full.
        _host.AutoPause = false; StartGame(new Setup(323), true); _host.NewGame(new Setup(323), 0, Duties.All); await Until(() => Now.Seed == 323, "a game that goes well"); _host.Speed = 4;
        await Until(() => Now.Day > 60 * 360, "sixty years later"); _host.Speed = 0; await Frames(10); _host.Alerts.Clear(); _alert.Visible = false; if (_find.Visible) CloseFind(false); _host.Speed = 0; Expect(Now.Me!.Colonies >= 15 && Now.Fleets.Count(f => f.Owner == 0) >= 2, $"with {Now.Me.Colonies} colonies and {Now.Fleets.Count(f => f.Owner == 0)} fleets");
        int home = Now.Me!.Capital; foreach (var size in new[] { new Vector2I(1024, 600), new Vector2I(1280, 720), new Vector2I(1920, 1080), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = size; await Frames(4); Texts.Language = language; WriteTexts(); string name = $"{size.X}x{size.Y}-{language}"; var screen = GetViewportRect(); int failed = _bad;
            foreach (var tab in Enum.GetValues<Tab>())
            {
                if (tab == Tab.System) Choose(home); SetTab(tab); WriteTexts(); await Frames(3);
                bool fits = screen.Grow(1).Encloses(_side.GetGlobalRect()) && screen.Grow(1).Encloses(_map.GetGlobalRect()) && _map.Size.X > screen.Size.X / 2 && _map.Size.Y > screen.Size.Y * 0.7f; if (!fits) Expect(false, $"{name} {tab}: map {_map.GetGlobalRect()} panel {_side.GetGlobalRect()} screen {screen}");
                var wide = All<Button>(_side).Where(b => b.IsVisibleInTree() && b.GetGlobalRect().End.X > _side.GetGlobalRect().End.X + 1).Select(b => b.Text).ToArray(); if (wide.Length > 0) Expect(false, $"{name} {tab}: buttons leave the panel: {string.Join(" | ", wide)}");
                if (tab == Tab.System || size.X == 1280) await Picture($"{name}-{tab}");
            }
            _host.Alerts.Enqueue(new WorldEvent(0, EventKind.Joined, 1, 0, 2)); await Frames(4); if (!_alert.Visible || !screen.Encloses(_alert.GetGlobalRect())) Expect(false, $"{name}: the alert is at {_alert.GetGlobalRect()}"); if (size.X == 1024) await Picture(name + "-alert"); await Push(_alertButtons, Texts.Get("ok")); if (_alert.Visible) Expect(false, $"{name}: the alert does not close");
            for (int i = 0; i < C.Finds.Length; i++)
            {
                _sample = new FindView(home, i, true, 300); OpenFind(home); await Frames(size.X == 1024 ? 4 : 2); var box = _find.GetGlobalRect(); if (!screen.Encloses(box)) Expect(false, $"{name}: the card of {C.Finds[i].Id} is at {box}"); if (size.X == 1024 && i == 5) await Picture(name + "-find");
                _sample = null; CloseFind(false); if (size.X > 1024 && i > 5) break;
            }
            OpenMenu(); await Frames(3); if (!screen.Encloses(_menu.GetGlobalRect())) Expect(false, $"{name}: the menu does not fit"); if (size.X == 1024) await Picture(name + "-menu"); MenuChoice("back"); _host.Speed = 0;
            Expect(_bad == failed, $"{name}: every page and the menu fit");
        }
        GetWindow().Size = new Vector2I(1600, 900); Texts.Language = "es"; _host.AutoPause = true; await Frames(4);
    }

    private async Task SavesAndMenu()
    {
        if (!_started) { StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && _map.Inside >= 0, "a game to save"); _host.Delegate(Duties.All, true); await Until(() => Now.Duties == Duties.All, "with its advisors"); }
        int day = Now.Day; await Outside(); await Press(Key.Escape); Expect(_shade.Visible, "Esc opens the menu"); await Push(_menu, Texts.Get("save")); await Until(() => System.IO.File.Exists(SavePath), "the game is saved"); await Until(() => _menu.Message == Texts.Get("saved"), "and the menu says so");
        await Push(_menu, "100"); await Push(_menu, Texts.Get("watch")); await Until(() => Now.Human < 0, "bots can be watched"); await Until(() => Now.Day > 30, "and they play at once"); await Picture("watch");
        await Outside(); await Press(Key.Escape); await Push(_menu, Texts.Get("load")); await Until(() => Now.Human == 0 && Now.Day == day && Now.Duties == Duties.All, "loading brings back the game with its advisors");
        await Until(() => !_shade.Visible && _status.Text == Texts.Get("loaded"), "and says so");
        System.IO.File.WriteAllText(SavePath, "broken"); await Outside(); await Press(Key.Escape);
        for (int i = 1; i <= 2; i++) { _menu.Message = ""; await Push(_menu, Texts.Get("load")); await Until(() => _menu.Message == Texts.Get("badsave"), $"a broken save is reported in the menu, time {i}"); }
        await Picture("badsave"); System.IO.File.Delete(SavePath); System.IO.Directory.CreateDirectory(SavePath); await Push(_menu, Texts.Get("save")); await Until(() => _menu.Message == Texts.Get("nosave"), "a save that fails is not called saved"); System.IO.Directory.Delete(SavePath);
        await Push(_menu, Texts.Get("back")); Expect(!_shade.Visible && Now.Day == day && Now.Human == 0, "and the game stays"); _host.Speed = 0;
    }

    private async Task Defeat()
    {
        if (!_started) StartGame(new Setup(2), true); _host.NewGame(new Setup(2, 60, 4), 0); await Until(() => Now.Seed == 2 && Now.Human == 0, "a game where the player does nothing"); bool war = false; ulong end = Time.GetTicksMsec() + 25_000; await Frames(3);
        while (Now.Me!.Alive && Now.Day < 150 * 360 && Time.GetTicksMsec() < end)
        {
            if (_alert.Visible) { if (_alertButtons.GetChildren().OfType<Button>().Any(b => b.Text == Texts.Get("pact.accept"))) { await Push(_alertButtons, Texts.Get("not.now")); continue; } if (!war) { war = true; Expect(_host.Speed == 0, "a declaration of war pauses the game and tells the player"); await Picture("alert"); } await Push(_alertButtons, Texts.Get("ok")); }
            if (_find.Visible) CloseFind(true); // an empty chair
            // The host queues an alert before it pauses, so a stopped clock without an alert is one that may start again.
            if (_host.Speed == 0 && _host.Alerts.IsEmpty && !_alert.Visible) _host.Speed = 4; await Frames(4);
        }
        Expect(war, "the neighbours notice"); Expect(!Now.Me.Alive, $"and the empire falls in year {Now.Day / 360}"); await Frames(10); for (int i = 0; i < 5 && _alert.Visible; i++) { await Picture("defeat"); await Push(_alertButtons, Texts.Get("ok")); await Frames(5); }
        foreach (var tab in Enum.GetValues<Tab>()) { SetTab(tab); WriteTexts(); await Frames(2); } Expect(true, "every page still opens after the defeat");
    }

    private async Task Speed()
    {
        if (!_started) StartGame(new Setup(1), true); Engine.MaxFps = 0; var wide = Arg("--size", "2560x1440").Split('x').Select(int.Parse).ToArray(); GetWindow().Size = new Vector2I(wide[0], wide[1]); SetGuide(Arg("--guide", "on") == "on");
        foreach (var (seed, systems, empires) in new[] { (15, 100, 4), (6, 300, 8) })
        {
            _host.AutoPause = false; _host.NewGame(new Setup((ulong)seed, systems, empires), 0, Duties.All); await Until(() => Now.Systems.Length == systems, $"{systems} systems and {empires} empires"); await Frames(3); _host.Speed = 4;
            ulong end = Time.GetTicksMsec() + 20_000; while (Now.Day < 40 * 360 && Time.GetTicksMsec() < end) await Frames(1);
            foreach (var (tab, inside) in new[] { (Tab.System, false), (Tab.Colonies, false), (Tab.Fleets, false), (Tab.System, true), (Tab.Fleets, true) })
            {
                if (inside) { int busy = Now.Fleets.Where(f => f.From == f.To).GroupBy(f => f.From).OrderByDescending(g => g.Sum(f => f.Size)).First().Key; _map.Enter(busy); await Until(() => _map.Inside == busy && _map.Painter.Idle, "a system with many ships", 5); } else if (tab == Tab.System) { _map.Leave(); await Frames(3); Choose(Now.Me!.Capital); } SetTab(tab); _alert.Visible = false; _host.Alerts.Clear(); _host.Speed = 4; await Frames(5); var ms = new double[400]; ulong last = Time.GetTicksUsec();
                for (int i = 0; i < ms.Length; i++) { await Frames(1); ulong now = Time.GetTicksUsec(); ms[i] = (now - last) / 1000.0; last = now; }
                Array.Sort(ms); double mean = ms.Average(); Expect(mean < 16.6, FormattableString.Invariant($"{systems} systems, {tab}{(inside ? " inside a system" : "")}: {mean:F1} ms a frame, p99 {ms[395]:F1} ms ({Now.Me!.Colonies} own colonies, year {Now.Day / 360})"));
            }
            await Picture($"{systems}-systems"); _map.Leave(); await Frames(20); await Picture($"{systems}-galaxy");
        }
    }
}
