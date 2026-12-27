using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The duskwings on the screen: the warning, the choice, the nest, a star that goes dark and a battle.</summary>
public partial class Main
{
    private async Task Swarmed()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text); SystemStage Near() => All<SystemStage>(_map).First(); string Nest() => SystemNameOf(Now.Swarm!.Nest); var size = GetWindow().Size;
        _host.AutoPause = false; StartGame(new Setup(323), true); _host.Delegate(Duties.All, true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); _host.Speed = 4; await Until(() => Now.Day > 45 * 360, "forty-five years later", 40); _host.Speed = 0; _host.Delegate(Duties.Diplomacy, false); await Until(() => (Now.Duties & Duties.Diplomacy) == 0 && Now.Me!.Alive, "diplomacy is ours, and the empire is well"); await Frames(6); _host.Alerts.Clear(); _alert.Visible = false; CloseFind(false); int home = Now.Me!.Capital;
        int Far(World w) => Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Lanes.Count > 0 && !w.Systems[s].Planets.Exists(p => w.Planets[p].Colony >= 0)).MaxBy(s => w.JumpsFromCapital(0, s));

        // They stir: the button over the map opens the card
        await Stage(w => { w.Swarm.Stage = (int)SwarmStage.Stirring; w.Swarm.Nest = Far(w); w.Swarm.Since = w.Day; }); _host.Alerts.Clear(); await Push(_warnings, Texts.Get("warn.swarm.1")); Expect(_find.Visible && _swarm, "a button over the map tells of them"); await Until(() => Now.Can(new(CommandKind.SetGlow, 0, 1)) == Refusal.None && Now.Options.ContainsKey(new(CommandKind.SetGlow, 0, 2)), "and the light can be chosen already");
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(6); var card = _find.GetGlobalRect(); Expect(GetViewportRect().Grow(1).Encloses(card), $"the card fits {s.X}x{s.Y} in {language}: {card.Size}"); Expect(Reads(_findPage, Texts.Get("swarm.1", Nest())) && Enumerable.Range(0, 3).All(g => All<Button>(_findPage).Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("glow." + g))), "it tells where, and offers three lights"); await Frames(40); await Picture($"stir-{s.X}-{language}");
        }
        GetWindow().Size = size; await Frames(6); await Push(_findPage, Texts.Get("swarm.see")); await Frames(60); Expect(!_find.Visible && _map.Inside == Now.Swarm!.Nest && Near().HasNest && Near().Dimness > .3f, "one press goes to the nest"); await Picture("nest-stirs");

        // They fly: the game stops and tells it
        _host.AutoPause = true; await Stage(w => w.Swarm.Since = w.Day - C.Rules.SwarmWarn + 4); _host.Speed = 1; await Until(() => _find.Visible && _swarm && Now.Swarm?.Stage == SwarmStage.Awake, "the day they fly the game tells it"); Expect(_host.Speed == 0 && Reads(_findPage, Texts.Get("swarm.2", "")), "and waits");
        foreach (var s in new[] { new Vector2I(1024, 600), size }) foreach (string language in Texts.Languages) { GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(6); Expect(GetViewportRect().Grow(1).Encloses(_find.GetGlobalRect()), $"the full card fits {s.X} in {language}: {_find.GetGlobalRect().Size}"); await Frames(30); await Picture($"fly-{s.X}-{language}"); }
        await Push(_findPage, Texts.Get("glow.2")); await Until(() => Now.Me!.Light.Glow == Glow.Beacon, "one press lights a beacon"); await Frames(6); Expect(Reads(_findPage, Texts.Get("glow.wait", Now.Me!.Light.DaysLeft)) && All<Button>(_findPage).First(b => b.Text == Texts.Get("glow.1")).Disabled, "and it cannot be changed at once"); await Picture("beacon"); await Push(_findPage, Texts.Get("swarm.see")); await Frames(60); Expect(Near().Moths > 20, $"{Near().Moths} duskwings fly around the nest"); await Picture("nest");

        // On the map
        _host.AutoPause = false; int prey = Enumerable.Range(0, Now.Systems.Length).Where(i => Now.Systems[i].Owner == 0 && i != home && Now.Systems[i].Colonies > 0).MaxBy(i => Now.Systems[i].Population);
        await Stage(w => { long life = w.Swarm.Flocks[0].Life; w.Swarm.Flocks.Clear(); w.Swarm.Flocks.Add(new Flock { Id = 41, System = prey, Target = prey, Life = life }); int by = w.Systems[prey].Lanes[0]; w.Swarm.Flocks.Add(new Flock { Id = 42, System = by, Target = home, Life = life / 2, Path = [prey == home ? by : prey], DaysToNext = w.FlockDays(by, prey) / 2 }); w.Swarm.NextFlock = 43; w.Systems[prey].Dim = 450; w.Fleets.RemoveAll(f => f.System == prey || f.System == home); });
        _host.Alerts.Clear(); CloseFind(false); _map.Leave(); await Frames(5); WriteTexts(); await Frames(3); Expect(_warnings.GetChildren().OfType<Button>().Any(b => b.Text == Texts.Get("warn.fed", SystemNameOf(prey))) && _warnings.GetChildren().OfType<Button>().Any(b => b.Text == Texts.Get("warn.prey", SystemNameOf(home))), "the warnings say where they drink and where they fly"); await Frames(30); await Picture("galaxy"); _map.Centre(prey); _map.Closer(2.6f); await Frames(30); await Picture("galaxy-near");

        // From close by
        Choose(prey); await Until(() => _tab == Tab.System && Now.Systems[prey].Dim > 0, "the system is chosen"); _map.VisitSwarm(prey); await Frames(8); await Until(() => _map.Painter.Idle, "it is painted"); await Frames(40); WriteTexts(); await Frames(3); Expect(Near().Moths > 10 && Near().Drinking > 5, $"{Near().Moths} are here and {Near().Drinking} drink"); Expect(Reads(_page, Texts.Get("dim.fed")), "the page tells what can be done"); await Picture("drink");
        int before = Now.Systems[prey].Dim; _host.Speed = 2; await Until(() => { GoOn(2); return Now.Systems[prey].Dim >= before + 5; }, "the star grows darker"); _host.Speed = 0;
        await Stage(w => { Put(w, 0, prey, 12, 8, 4); Put(w, 0, prey, 6, 4, 3); }); _map.Enter(prey); await Frames(4); _map.Approach(); _host.Speed = 1; await Frames(110); Expect(Near().Navies.Any(), "ships come to fight them"); await Picture("battle"); await Frames(30); await Picture("battle2"); var ms = new double[300]; ulong last = Time.GetTicksUsec(); for (int i = 0; i < 300; i++) { await Frames(1); ulong now = Time.GetTicksUsec(); ms[i] = (now - last) / 1000.0; last = now; } Expect(ms.Average() < 16.6, FormattableString.Invariant($"a battle takes {ms.Average():F1} ms a frame"));
        _host.Speed = 4; await Until(() => !Now.Swarm!.Flocks.Any(f => f.Id == 41) || !Now.Fleets.Any(f => f.From == prey), "somebody wins", 30); _host.Speed = 0;
        await Stage(w => { w.Systems[prey].Dim = 1000; w.Swarm.Flocks.RemoveAll(f => f.System == prey); w.Fleets.RemoveAll(f => f.System == prey); }); _map.VisitSwarm(prey); await Until(() => Near().Dimness > .98f, "a dark star is dark", 5); await Picture("dark");

        // The end, both ways
        _host.Delegate(Duties.Fleets, false); /* so that nobody sends the fleet away */ _host.AutoPause = true; await Stage(w => { w.Swarm.Brood = 1; w.Swarm.Flocks.Clear(); w.Fleets.Clear(); Put(w, 0, w.Swarm.Nest, 30, 20, 10); foreach (var e in w.Empires) e.Deed = 0; }); _host.Alerts.Clear(); CloseFind(false); _host.Speed = 1; await Until(() => _swarmDone is { Empire: 0 }, "who puts out the nest is told so"); await Frames(6); Expect(Reads(_findPage, Texts.Get("swarm.won.me")) && Reads(_findPage, Texts.Get("swarm.shared", C.Rules.SwarmGlass, C.Rules.SwarmGlassDays / 360)), "with its part"); Expect(_host.Speed == 0, "the game waits"); await Frames(30); await Picture("won"); await Push(_findPage, Texts.Get("ok")); Expect(Now.Swarm is null, "and they are gone");
        await Stage(w => { w.Swarm.Stage = (int)SwarmStage.Awake; w.Swarm.Brood = w.Swarm.BroodFull; w.Swarm.Since = w.Day - C.Rules.SwarmYears * 360 + 3; w.Fleets.Clear(); }); _host.Alerts.Clear(); CloseFind(false); _host.Speed = 1; await Until(() => _swarmDone is { Empire: < 0 }, "after many years they leave by themselves"); await Frames(6); Expect(Reads(_findPage, Texts.Get("swarm.left.text")), "and that is told too"); await Picture("left"); CloseFind(false); _host.Speed = 0; Texts.Language = "es"; _host.AutoPause = false; _host.Delegate(Duties.All, true);
    }
}
