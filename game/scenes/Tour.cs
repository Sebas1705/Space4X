using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Pictures of a real game for people to judge how it looks: godot --path game -- --tour --out folder [--size 1600x900] [--seed 15] [--only name].</summary>
public partial class Main
{
    private static string Arg(string name, string other) { var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : other; }

    private async Task Settle(double seconds) { ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); while (Time.GetTicksMsec() < end || !_map.Painter.Idle) { _alert.Visible = false; await Frames(1); } }

    private async Task Visit(int system) { _map.Enter(system); await Frames(30); await Settle(1.5); }

    private async Task Tour()
    {
        _out = Arg("--out", "."); string only = Arg("--only", ""); bool Want(string name) => only == "" || only.Split(',').Contains(name); var size = Arg("--size", "1600x900").Split('x').Select(int.Parse).ToArray(); GetWindow().Size = new Vector2I(size[0], size[1]);
        try
        {
            Texts.Language = Arg("--language", "es"); await Frames(5); if (Want("menu")) { await Settle(1.5); await Picture("menu"); }
            _host.AutoPause = false; StartGame(new Setup(ulong.Parse(Arg("--seed", "15"))), true); _host.Delegate(Duties.All, true); await Until(() => Now.Human == 0 && Now.Day < 100, "a game"); await Frames(3); _map.Enter(Now.Me!.Capital); _host.Speed = 2; if (Want("start")) { await Settle(3); await Picture("start"); }
            if (Want("finds"))
            {
                var seen = new System.Collections.Generic.HashSet<string>(); _host.Delegate(Duties.Finds, false); _host.AutoPause = true; int asked = 0, told = 0; ulong end = Time.GetTicksMsec() + 60_000; _tab = Tab.System;
                while (seen.Count < 6 && Time.GetTicksMsec() < end)
                {
                    if (!seen.Contains("signal") && Now.Me!.Projects.FirstOrDefault(p => p.Kind == ProjectKind.Study) is { } study) { _host.Speed = 0; seen.Add("signal"); VisitFind(study.Target); await Frames(30); await Settle(2.5); if (_find.Visible) seen.Remove("signal"); else await Picture("find-signal"); _map.Leave(); }
                    if (!_find.Visible) { _host.Speed = 4; await Frames(1); _alert.Visible = false; continue; }
                    int at = _findAt; bool done = _findDone is not null; if (done) { if (told++ < 2) { await Settle(.5); await Picture("find-result" + told); } CloseFind(true); continue; }
                    var def = C.Finds[FindAt(at)!.Def]; if (seen.Add(def.Look)) { if (asked++ < 3) { await Settle(1.2); await Picture("find-card" + asked); } var later = _host.Alerts.ToArray(); _host.Alerts.Clear(); _find.Visible = false; VisitFind(at); await Frames(30); await Settle(2.5); await Picture("find-" + def.Look); _map.Leave(); foreach (var x in later) _host.Alerts.Enqueue(x); _find.Visible = true; }
                    Order(CommandKind.Decide, at, def.Choices.Length - 1); await Until(() => FindAt(at) is null, "an answer"); await Frames(3);
                }
                CloseFind(false); _host.AutoPause = false; _host.Delegate(Duties.Finds, true); if (only == "finds") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("work"))
            {
                async Task At(string name, Func<EmpireView, bool> when) { _map.Leave(); _host.Speed = 4; await Until(() => { _alert.Visible = false; if (!Now.Empires.Any(when)) return false; _host.Speed = 1; return true; }, name, 55); await Frames(4); if (Now.Empires.FirstOrDefault(when) is not { } e) return; GD.Print($"{name}: year {Now.Day / 360}, empire {e.Id}, stage {e.Work.Stage} {e.Work.Percent} %, {Engine.GetFramesPerSecond()} fps"); _tab = Tab.System; Choose(e.Work.At); await Visit(e.Work.At); await Settle(1.5); GD.Print($"inside {Engine.GetFramesPerSecond()} fps"); await Picture(name); }
                await At("work-half", e => e.Work.Stage == 2 && e.Work.Percent > 30); _map.Closer(2.4f); await Settle(2); await Picture("work-near"); _map.Leave(); _map.ResetView(); await Settle(2.5); await Picture("work-galaxy"); _map.Centre(Now.Empires.First(e => e.Work.At >= 0).Work.At); _map.Closer(5); await Settle(2); await Picture("work-closer");
                foreach (var tab in new[] { Tab.Research, Tab.Empires }) { SetTab(tab); WriteTexts(); await Settle(1); await Picture("work-" + tab); }
                await At("work-open", e => e.Work.Stage >= C.Rules.WorkStages); await Settle(4); await Picture("work-open"); if (only == "work") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            _map.Leave(); _host.Speed = 4; await Until(() => Now.Day > 70 * 360, "seventy years", 60); _host.Speed = 1; _tab = Tab.Empires; int home = Now.Me!.Capital;
            if (Want("galaxy")) { _map.ResetView(); await Settle(3); await Picture("galaxy"); }
            if (Want("closer")) { _map.Centre(home); _map.Closer(5); await Settle(2.5); await Picture("closer"); }
            if (Want("pact")) { int with = Now.Me!.Pacts.OrderByDescending(p => p.Trade).Select(p => p.With).FirstOrDefault(-1); GD.Print($"pacts {string.Join(" ", Now.Empires.Select(e => e.Id + ":" + string.Join(",", e.Pacts.Select(p => $"{p.With}/{p.Trust}%/{p.Trade}"))))}"); if (Now.Routes.Length > 0) { var way = Now.Routes.OrderByDescending(r => r.Trade).First().Way; _map.Centre(way[way.Length / 2]); _map.Closer(6); await Settle(2.5); await Picture("pact"); } }
            if (Want("home")) { _tab = Tab.System; Choose(home); await Visit(home); await Picture("home"); }
            if (Want("world")) { await Visit(home); _map.Follow(_map.Near.Main(Now)!.Planet); await Settle(2.5); await Picture("world"); }
            if (Want("fleet")) { int at = Now.Fleets.Where(f => f.From == f.To).GroupBy(f => f.From).OrderByDescending(g => g.Sum(f => f.Size)).First().Key; Choose(at); _tab = Tab.Fleets; await Visit(at); _map.Approach(); await Settle(2); await Picture("fleet"); }
            if (Want("battle"))
            {
                int Battle() { foreach (var g in Now.Fleets.Where(f => f.From == f.To).GroupBy(f => f.From)) { var who = g.Select(f => f.Owner).Distinct().ToArray(); if (g.Sum(f => f.Size) > 25 && who.Any(a => Now.Empires[a].Enemies.Intersect(who).Any())) return g.Key; } return -1; }
                _map.Leave(); _host.Speed = 4; await Until(() => { _alert.Visible = false; if (Battle() < 0) return false; _host.Speed = 0; return true; }, "a battle", 40); await Frames(4); int at = Battle(); if (at >= 0) { Choose(at); await Visit(at); _map.Approach(); await Settle(2.5); await Picture("battle"); }
            }
            if (Want("siege")) { _map.Leave(); _host.Speed = 4; await Until(() => { _alert.Visible = false; if (!Now.Systems.Any(s => s.SiegePercent > 40 && s.Population > 1000)) return false; _host.Speed = 0; return true; }, "a siege", 40); await Frames(4); int at = Array.FindIndex(Now.Systems, s => s.SiegePercent > 40 && s.Population > 1000); if (at >= 0) { Choose(at); await Visit(at); if (_map.Near.Main(Now) is { } g) _map.Follow(g.Planet); await Settle(2.5); await Picture("siege"); } }
            if (Want("worlds"))
            {
                var seen = new System.Collections.Generic.HashSet<WorldKind>(); _host.Speed = 0;
                for (int i = 0; i < Now.Planets.Length && seen.Count < 9; i++) { var p = Now.Planets[i]; var kind = Looks.Kind(Now.Seed, i, p); if (!Now.Me!.Surveyed[p.System] || !seen.Add(kind)) continue; await Visit(p.System); _map.Follow(i); await Settle(2); await Picture("world-" + kind); }
            }
            foreach (var tab in Enum.GetValues<Tab>()) if (Want("tabs")) { SetTab(tab); WriteTexts(); await Settle(.6); await Picture("tab-" + tab); }
        }
        catch (Exception e) { Expect(false, e.ToString()); }
        _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit();
    }
}
