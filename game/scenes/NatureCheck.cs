using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The nature of the worlds on the screen: what each asks for, what answers when it gets it, and how a colony is given another shape.</summary>
public partial class Main
{
    private async Task Natures()
    {
        bool Reads(string text) => All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text == text); SystemStage Near() => All<SystemStage>(_map).First(); var size = GetWindow().Size; string language = Texts.Language;
        async Task Page() { CloseFind(false); _alert.Visible = false; SetTab(Tab.System); WriteTexts(); await Frames(6); }
        async Task Down(string text) { foreach (var pane in All<ScrollContainer>(_side).Where(x => x.IsAncestorOf(_page))) if (All<Label>(_page).FirstOrDefault(l => l.IsVisibleInTree() && l.Text == text) is { } l) pane.EnsureControlVisible(l); await Frames(12); }
        _host.AutoPause = false; StartGame(new Setup(337), true); await Until(() => Now.Human == 0 && Now.Seed == 337 && Now.Day < 60, "a game with many worlds"); await Outside();
        var home = Now.Colonies.First(c => c.Owner == 0); Choose(home.System); await Page(); Expect(Now.Planets[home.Planet].Ground == Ground.Cradle && Reads(Texts.Get("ground.Cradle.text")), "the home world asks for nothing");
        _host.Delegate(Duties.All, true); _host.Speed = 4; await Until(() => { GoOn(4); return Now.Day > 45 * 360; }, "years later", 45); _host.Speed = 0; _host.Delegate(Duties.All, false); await Until(() => Now.Duties == 0, "the player takes everything back");

        // One colony of the player on every kind of world, built the way that its world likes
        var kinds = Enum.GetValues<Ground>().Where(g => g != Ground.Cradle).ToArray(); int[][] likes = [[3, 3, 2, 2], [2, 1, 0, 1], [0, 10, 0, 0], [3, 3, 3, 1], [2, 6, 1, 1], [1, 5, 4, 0], [2, 2, 1, 5], [1, 1, 4, 4]]; var on = new int[kinds.Length];
        await Stage(w =>
        {
            var free = w.Colonies.Select((c, i) => (c, i)).Where(x => x.c.Planet != w.Colonies[home.Id].Planet).OrderBy(x => x.c.Owner == 0 ? 0 : 1).DistinctBy(x => w.Planets[x.c.Planet].System).Take(kinds.Length).ToArray();
            for (int i = 0; i < kinds.Length; i++) { var (c, id) = free[i]; on[i] = id; var p = w.Planets[c.Planet]; p.Ground = (int)kinds[i]; p.Size = 14; w.Systems[p.System].Owner = 0; foreach (int q in w.Systems[p.System].Planets) if (w.Planets[q].Colony is >= 0 and var o) w.Colonies[o].Owner = 0; w.Empires[0].Surveyed[p.System] = true; c.Queue.Clear(); c.Policy = (int)Policy.Direct; c.Pops[0].Amount = 16_000; for (int f = 0; f < 4; f++) c.Facilities[f] = likes[i][f]; }
            foreach (var x in w.Systems) x.SiegeBy = -1; foreach (var e in w.Empires) Array.Clear(e.AtWar);
        });
        for (int i = 0; i < kinds.Length; i++)
        {
            var c = Now.Colonies[on[i]]; string name = kinds[i].ToString(); Expect(c.Ground.Kind == kinds[i] && c.Ground.Accord >= 95 && (kinds[i] == Ground.Jungle ? c.Ground is { Yield: 100, Wild: > 0 } : c.Ground.Yield > 105), $"{name}: accord {c.Ground.Accord}, yield {c.Ground.Yield}, off the forest {c.Ground.Wild}");
            Texts.Language = Texts.Languages[i % 2]; WriteTexts(); Choose(c.System); _map.Enter(c.System); await Frames(10); _map.Follow(c.Planet); await Page(); await Until(() => _map.Painter.Idle, "its worlds are painted"); await Frames(140); int works = Near().WorksOn(c.Planet); Expect(works >= 8, $"{works} works stand on it");
            Expect(Reads(Texts.Get("ground." + name)) && Reads(GroundTexts.Text(kinds[i], C.Rules)), "and the page says what it asks for"); await Picture($"nature-{name.ToLowerInvariant()}");
        }
        Texts.Language = language; WriteTexts();

        // What stands is taken down, and the world answers
        var desert = Now.Colonies[on[2]]; await Stage(w => { var f = w.Colonies[desert.Id].Facilities; f[1] = 6; f[0] = 4; }); desert = Now.Colonies[desert.Id]; Expect(desert.Ground.Accord < 60 && desert.Ground.Less[0] > desert.Ground.Accord && desert.Ground.More[0] < desert.Ground.Accord, "the page knows what would be better");
        Choose(desert.System); _map.Enter(desert.System); await Frames(10); _map.Follow(desert.Planet); await Page(); await Until(() => _map.Painter.Idle, "the desert"); await Frames(160); int few = Near().WorksOn(desert.Planet); Expect(few is > 0 and < 8, $"with less accord only {few} works stand"); await Picture("nature-less");
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) }) foreach (string l in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = l; await Frames(4); WriteTexts(); await Frames(8); await Down(Texts.Get("ground.clear")); float wide = _page.GetGlobalRect().End.X; Expect(All<Control>(_page).Where(x => x.IsVisibleInTree()).All(x => x.GetGlobalRect().End.X <= wide + 1), $"everything fits {s.X}x{s.Y} in {l}"); await Picture($"nature-page-{s.X}-{l}");
        }
        GetWindow().Size = size; Texts.Language = language; WriteTexts(); await Frames(8); string farm = "− " + Texts.Get("fac." + C.Facilities[0].Id); int before = desert.Ground.Accord;
        for (int n = 3; n >= 0; n--) { int left = n; await Push(_page, farm); await Until(() => Now.Colonies[desert.Id].Facilities[0] == left, $"one press takes a farm down, {left} are left"); }
        Expect(Now.Colonies[desert.Id].Ground.Accord == 100 && before < 100, "and the desert answers"); await Frames(200); Expect(Near().WorksOn(desert.Planet) == 9, "all its works stand"); Expect(!All<Button>(_page).Any(b => b.IsVisibleInTree() && b.Text == farm), "nothing is left to take down there");
        await Stage(w => { Array.Clear(w.Colonies[desert.Id].Facilities); w.Colonies[desert.Id].Facilities[1] = 1; }); Choose(desert.System); await Frames(10); await Page(); Expect(Reads(Texts.Get("ground.young", World.Shaped)) && Now.Can(new(CommandKind.ClearSite, 0, desert.Id, 1)) == Refusal.NotAllowed && Now.Colonies[desert.Id].Ground.Yield == 100, "a young colony is not judged, and keeps its last facility");
        await Frames(160); Expect(Near().WorksOn(desert.Planet) == 0, "and no work stands there");
    }
}
