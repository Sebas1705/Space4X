using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Wars that leave a mark, on the screen: the question before a war, how near each side is, what the treaty says and what is left in the systems.</summary>
public partial class Main
{
    private static readonly Vector2I[] Screens = [new(1024, 600), new(1600, 900), new(2560, 1440)];
    private static bool Says(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text.Replace('\u00a0', ' ') == text);

    /// <summary>The same thing on three screens and in both languages, with a picture of each.</summary>
    private async Task Everywhere(string name, Control where, Func<bool> right, Func<string>? at = null)
    {
        var size = GetWindow().Size;
        foreach (var s in Screens) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); if (_find.Visible) WriteFind(); await Frames(10); var view = GetViewportRect().End; Expect(right(), $"{name} is told at {s.X} in {language}");
            Expect(All<Control>(where).Where(c => c.IsVisibleInTree()).All(c => c.GetGlobalRect().End is var end && end.X <= view.X + 1 && (where != _find || end.Y <= view.Y + 1)), $"{name} fits at {s.X} in {language}");
            if (at?.Invoke() is { } text && All<Label>(where).FirstOrDefault(l => l.IsVisibleInTree() && l.Text == text) is { } line) { _scroll.EnsureControlVisible(line); await Frames(3); } await Frames(20); await Picture($"{name}-{s.X}-{language}");
        }
        GetWindow().Size = size; Texts.Language = "es"; WriteTexts(); await Frames(6);
    }

    private async Task Quiet() { if (!_started || Now.Me is null) { StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60 && !_shade.Visible, "a game"); } _host.AutoPause = false; _host.Speed = 0; await Outside(); }

    private async Task Marked()
    {
        // Two neighbours in peace, with three systems of the other beside ours
        const int Foe = 1; await Quiet(); int home = Now.Me!.Capital; int[] lands = [];
        await Stage(w =>
        {
            w.Fleets.Clear(); var me = w.Empires[0]; int seat = w.SystemOf(w.Empires[Foe].Capital); foreach (var e in w.Empires) { Array.Clear(e.AtWar); Array.Clear(e.Pact); e.Goals.Clear(); } w.Treaties.Clear(); w.Day = Math.Max(w.Day, 40 * 360);
            lands = [.. Enumerable.Range(0, w.Systems.Count).Where(s => s != home && s != seat && w.Systems[s].Planets.All(p => w.Planets[p].Colony < 0) && w.Systems[s].Lanes.Exists(o => o == home || w.Systems[o].Lanes.Contains(home))).OrderBy(s => w.Systems[s].Lanes.Contains(home) ? 0 : 1).Take(3)];
            foreach (int s in lands) { w.Systems[s].Owner = Foe; me.Surveyed[s] = true; } me.Met[Foe] = w.Empires[Foe].Met[0] = true; for (int o = 0; o < w.Empires.Count; o++) { me.Since[o] = 0; w.Empires[o].Since[0] = 0; }
        });
        _host.Delegate(Duties.All, false); await Until(() => Now.Duties == 0, "we decide ourselves"); SetTab(Tab.Empires); int first = lands[0]; Choose(first); _host.Focus(first); await Until(() => Now.Empires[Foe].Want is { First: var f } && f == first + 1, "the chosen system is the first that would be asked for"); WriteTexts(); await Frames(10);
        OpenWar(Foe); await Frames(60); string About(Sim.Aim a) => WarTexts.About(C, a, Now.Seed, Now.Empires[Foe].Want.Systems);
        await Everywhere("declare", _find, () => Enum.GetValues<Sim.Aim>().All(a => Says(_find, About(a)))); Expect(Now.Empires[Foe].Want.Systems.Length == C.Aims[0].Systems, "a border war names two systems"); await Push(_find, Texts.Get("aim.not")); Expect(!_find.Visible && Now.Me!.Enemies.Length == 0, "nobody has to begin a war");

        // The war for the border, with some systems taken
        OpenWar(Foe); await Frames(10); await Push(_find, Texts.Get("war"), 0); await Until(() => Now.Me!.Wars.Any(x => x.With == Foe && x.Aim == Sim.Aim.Border), "a war for the border begins"); Expect(!_find.Visible, "and the question goes away"); WarView Mine() => Now.Me!.Wars.First(x => x.With == Foe); WarView Theirs() => Now.Empires[Foe].Wars.First(x => x.With == 0);
        Expect(Mine().Named.Contains(first) && Theirs().Aim == Sim.Aim.Tribute, "it names the chosen system, and the attacked wants to be paid"); SetTab(Tab.Empires); WriteTexts(); await Frames(10);
        await Everywhere("war", _page, () => Says(_page, WarTexts.Names(Now.Seed, Mine().Named)) && Says(_page, Texts.Get("war.taken", 0, Mine().Needs)), () => WarTexts.Names(Now.Seed, Mine().Named));
        int[] named = Mine().Named; await Stage(w => { foreach (int s in named[1..]) { w.Systems[s].Owner = 0; w.Systems[s].From = Foe; w.Systems[s].Fell = w.Day; w.Systems[s].Scar = 700; } Put(w, 0, named[0], 6, 8, 5); }); _host.AutoPause = true; _host.Alerts.Clear(); _host.Speed = 4;
        await Until(() => { if (_find.Visible) CloseFind(false); if (_alert.Visible && _alertText.Text.Contains(Texts.Get("al.won", Texts.Empire(Now, Foe)))) return !Now.Me!.Enemies.Contains(Foe); _alert.Visible = false; if (_host.Speed == 0) _host.Speed = 4; return false; }, "the war is won when the named systems are held", 60); _host.Speed = 0;
        Expect(Now.Me!.Treaties.Any(t => t.With == Foe && t.Won && t.Aim == Sim.Aim.Border && named.All(t.Systems.Contains)), "and a treaty signs them over"); Expect(Now.News.Any(n => n.Kind == EventKind.TreatySigned && n.Empire == 0), "it is news"); await Until(() => _alert.Visible, "the player is told"); await Frames(30); Expect(_alertText.Text.Contains(Texts.Get("al.won", Texts.Empire(Now, Foe))), "that the war is won"); await Picture("won"); _alert.Visible = false; _host.Alerts.Clear();
        TreatyView Paper() => Now.Me!.Treaties.First(t => t.With == Foe); SetTab(Tab.Empires); await Everywhere("treaty", _page, () => Says(_page, WarTexts.Terms(C, Paper())), () => WarTexts.Terms(C, Paper()));
        SetTab(Tab.System); Choose(first); WriteTexts(); await Frames(10); await Everywhere("signed", _page, () => Says(_page, Texts.Get("signed.mine", Texts.Empire(Now, Foe), WarTexts.Years(Now.Systems[first].SignedDays)))); OpenWar(Foe); await Frames(10); Expect(!_find.Visible || Says(_find, Texts.Get("aim.break", WarTexts.Years(Paper().DaysLeft))), "breaking it has a price that is told"); CloseFind(false);

        // The other treaties, as the one who won and as the one who lost
        foreach (var aim in new[] { Sim.Aim.Tribute, Sim.Aim.Silence }) foreach (bool won in new[] { true, false })
        {
            await Stage(w => { w.Treaties.Clear(); w.Treaties.Add(new Treaty { A = 0, B = Foe, Winner = won ? 0 : Foe, Aim = (int)aim, Since = w.Day, Until = w.Day + C.Aims[(int)aim].Days }); foreach (var e in w.Empires) Array.Clear(e.Since); }); SetTab(Tab.Empires); WriteTexts(); await Frames(6);
            foreach (string language in Texts.Languages) { Texts.Language = language; WriteTexts(); await Frames(3); Expect(Says(_page, WarTexts.Terms(C, Paper())), $"{aim} {(won ? "won" : "lost")} is explained in {language}"); } Texts.Language = "es"; WriteTexts();
            if (aim == Sim.Aim.Silence && !won) { Expect(Now.Can(new(CommandKind.DeclareWar, 0, Foe, (int)Sim.Aim.Tribute)) == Refusal.NotAllowed && Why(new(CommandKind.DeclareWar, 0, Foe, (int)Sim.Aim.Tribute), Refusal.NotAllowed) == Texts.Get("no.silent", WarTexts.Years(Now.Me!.SilentDays)), "who was silenced is told why it cannot begin a war"); }
        }

        // Giving in ends a war that is going badly
        await Stage(w => { w.Treaties.Clear(); foreach (var e in w.Empires) e.Goals.Clear(); Enemies(w, Foe); w.Empires[Foe].Goals.Add(new Goal { Against = 0, Aim = (int)Sim.Aim.Tribute }); }); SetTab(Tab.Empires); WriteTexts(); await Frames(6); await Push(_page, Texts.Get("peace.yield")); Expect(Now.Me!.Enemies.Contains(Foe), "one press on giving in only asks");
        await Push(_page, Texts.Get("peace.yield.sure")); await Until(() => !Now.Me!.Enemies.Contains(Foe), "the second one ends the war"); Expect(Now.Me!.Treaties.Any(t => t.With == Foe && !t.Won && t.Aim == Sim.Aim.Tribute), "and they get what they wanted"); _alert.Visible = false; _host.Alerts.Clear();
    }

    /// <summary>What is left: a field of wrecks that never goes away, and a world in ruins.</summary>
    private async Task Ruined()
    {
        await Quiet(); int home = Now.Me!.Capital;
        foreach (var (lost, old) in new[] { (1, 0), (12, 0), (90, 40) })
        {
            await Stage(w => { w.Fleets.RemoveAll(f => f.System == home); w.Day = Math.Max(w.Day, 60 * 360); w.Systems[home].Wrecks = lost; w.Systems[home].WreckDay = w.Day - old * 360; w.Systems[home].Scar = lost == 1 ? 0 : lost == 12 ? 450 : 1000; }); Choose(home); _map.VisitGraves(home); await Until(() => _map.Painter.Idle, "painted"); await Frames(140);
            var g = _map.Near.Graves; Expect(_map.Near.GravesAt is not null && g.Hulls >= 1 && g.Pieces > 0 && g.Burning == (old == 0), $"{lost} lost ships leave {g.Hulls} hulls and {g.Pieces} pieces, burning {g.Burning}"); await Picture($"wrecks-{lost}"); await Frames(60); await Picture($"wrecks-{lost}-later");
            _map.Follow(_map.Near.Main(Now)!.Planet); await Frames(140); await Picture($"ruins-{lost}");
        }
        int cost = Now.Systems[home].ScarCost; Expect(cost > 0, "ruins cost something"); SetTab(Tab.System); await Everywhere("ruins", _page, () => Says(_page, Texts.Get("scar.text", cost)) && Says(_page, Texts.Get("wrecks", 90, Now.Systems[home].WreckDay / 360 + 1)), () => Texts.Get("scar.text", cost));
        await Stage(w => { foreach (int s in w.Systems[home].Lanes) { w.Empires[0].Surveyed[s] = true; w.Systems[s].Wrecks = 30; w.Systems[s].WreckDay = w.Day; } }); await Outside(); _map.Centre(home); await Frames(40); Expect(_map.Far.Graveyards >= 2, $"the map shows {_map.Far.Graveyards} fields of wrecks"); _map.Closer(4); await Frames(60); await Picture("map");
    }
}
