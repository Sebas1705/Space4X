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
            int kin = int.Parse(Arg("--species", only == "regions" ? "2" : "0")); if (Want("species")) { _menu.Pick(kin); await Settle(1.5); await Picture("menu-" + kin); }
            _host.AutoPause = false; StartGame(new Setup(ulong.Parse(Arg("--seed", "15")), FirstSpecies: kin), true); _host.Delegate(Duties.All, true); await Until(() => Now.Human == 0 && Now.Day < 100, "a game"); await Frames(3); _map.Enter(Now.Me!.Capital); _host.Speed = 2; if (Want("start")) { await Settle(3); await Picture("start"); }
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
            if (Want("research"))
            {
                int Of(EmpireView e) => Enumerable.Range(0, C.Techs.Length).Count(t => C.Techs[t].IsSchool && e.TechLevels[t] > 0);
                SetTab(Tab.Research); WriteTexts(); await Settle(2); await Picture("research-first"); _host.Delegate(Duties.Research, false); _map.Leave();
                int Fork() => Enumerable.Range(0, C.Techs.Length).Where(t => C.Techs[t].IsSchool).Where(t => Now.Can(new(CommandKind.Research, Now.Human, t)) == Refusal.None).Select(t => C.SchoolOf[t]).FirstOrDefault(-1);
                int Any() => Enumerable.Range(0, C.Techs.Length).Where(t => !C.Techs[t].IsSchool && Now.Can(new(CommandKind.Research, Now.Human, t)) == Refusal.None).FirstOrDefault(-1);
                _host.Speed = 4; await Until(() => { _alert.Visible = false; if (Now.Me!.Research < 0 && Fork() < 0 && Any() is >= 0 and var t) Order(CommandKind.Research, t); return Fork() >= 0; }, "a choice between two schools", 60);
                _host.Speed = 1; SetTab(Tab.News); SetTab(Tab.Research); _tech = Fork(); WriteTexts(); await Settle(2); await Picture("research-fork"); _scroll.ScrollVertical = 9999; await Settle(1); await Picture("research-choice"); _host.Delegate(Duties.Research, true); _host.Speed = 4;
                await Until(() => { _alert.Visible = false; return Of(Now.Me!) >= 4; }, "four schools", 90); _host.Speed = 1; int own = Enumerable.Range(0, C.Techs.Length).First(t => C.Techs[t].IsSchool && Now.Me!.TechLevels[t] > 0);
                _tech = C.SchoolOf[own]; WriteTexts(); await Visit(Now.Me!.Capital); await Settle(2); await Picture("research-taken"); _map.Follow(_map.Near.Main(Now)!.Planet); await Settle(2.5); await Picture("research-home"); GD.Print("schools here: " + string.Join(" ", _map.Near.Schools.Select(x => $"{x.Id} {x.At}")));
                foreach (int at in Enumerable.Range(0, Now.Systems.Length).Where(i => Now.Systems[i].Owner >= 0 && Now.Systems[i].Colonies == 0).ToArray()) { if (at != Now.Me!.Capital && Enumerable.Range(0, C.Techs.Length).Any(t => C.Techs[t].Effect == Effect.Harvest && C.Techs[t].IsSchool && Now.Empires[Now.Systems[at].Owner].TechLevels[t] > 0)) { await Visit(at); if (!_map.Near.Schools.Any()) continue; await Settle(1); await Picture("research-empty"); break; } }
                if (only == "research") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("schools"))
            {
                // Every machine, two at a time, as the page of the forks shows them.
                _host.Speed = 0; SetTab(Tab.Research); foreach (int t in Enumerable.Range(0, C.Techs.Length).Where(t => C.SchoolOf.Contains(t))) { _tech = t; WriteTexts(); await Frames(3); _scroll.ScrollVertical = 9999; await Settle(.8); await Picture("school-" + C.Techs[t].Id); }
                if (only == "schools") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("species"))
            {
                // What only this species has: its port, its rule on the page and its sign in space.
                _map.Leave(); _host.Speed = 4; await Until(() => { _alert.Visible = false; return Now.Day > 45 * 360; }, "forty five years", 40); _host.Speed = 1; int main = Now.Me!.Capital; string k = "-" + kin; SetTab(Tab.Empires); WriteTexts(); _map.Centre(main); _map.Closer(5); await Settle(2.5); await Picture("species-map" + k);
                await Visit(main); _map.Follow(_map.Near.Main(Now)!.Planet); await Settle(2.5); await Picture("species-port" + k);
                if (Now.Fleets.Where(f => f.Owner == 0 && f.From == f.To && Now.Systems[f.From].Owner == 0).OrderByDescending(f => f.Size).FirstOrDefault() is { } own) { _tab = Tab.Fleets; Choose(own.From); await Visit(own.From); _map.Approach(); await Settle(3); await Picture("species-fleet" + k); }
                if (only == "species") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("banners"))
            {
                // Raised at the start, half full, resting in space, and in a war.
                _host.Delegate(Duties.Fleets | Duties.Shipyards | Duties.Diplomacy, false); _map.Leave(); SetTab(Tab.Fleets); WriteTexts(); _map.Centre(Now.Me!.Capital); await Settle(2); await Picture("banners-none");
                Order(CommandKind.RaiseBanner, -1, 0, 40); Order(CommandKind.RaiseBanner, -1, 1, 40); Order(CommandKind.OrderBanner, 1, (int)Stance.Campaign, -1); Order(CommandKind.OrderBanner, 2, (int)Stance.Campaign, -1); _host.Speed = 4;
                await Until(() => { _alert.Visible = false; return Now.Me!.Banners.Length == 2 && Now.Me.Banners[0].With >= 14 || Now.Day > 60 * 360; }, "a first fleet", 40); _host.Speed = 1; _adjust = 1; _map.Closer(5); await Settle(2.5); await Picture("banners-half");
                _host.Speed = 4; await Until(() => { _alert.Visible = false; return Now.Me!.Banners.Sum(b => b.With) >= 60 && Now.Empires.Any(e => e.Id != 0 && Now.Can(new(CommandKind.DeclareWar, 0, e.Id)) == Refusal.None) || Now.Day > 80 * 360; }, "both nearly full", 60); _host.Speed = 1; _adjust = -1;
                int at = Now.Fleets.First(f => f.Id == Now.Me!.Banners[0].Fleet).From; await Visit(at); _map.Approach(); await Settle(3); await Picture("banners-home"); _map.Leave();
                var near = Enumerable.Range(0, Now.Systems.Length).Where(i => Now.Systems[i].Owner == 0).SelectMany(i => Now.Lanes.Where(l => l.Item1 == i || l.Item2 == i).Select(l => Now.Systems[l.Item1 == i ? l.Item2 : l.Item1].Owner)).Where(o => o > 0).GroupBy(o => o).OrderBy(g => Now.Empires[g.Key].Navy).Select(g => g.Key).ToArray();
                foreach (int o in near) Order(CommandKind.DeclareWar, o); _host.Speed = 2; bool Going() => Now.Me!.Banners.Any(b => Now.Fleets.Any(f => f.Id == b.Fleet && f.Path.Length > 1 && Now.Me.Enemies.Contains(Now.Systems[f.Path[^1]].Owner)));
                await Until(() => { _alert.Visible = false; return Going(); }, "a march", 40); _host.Speed = 1; var march = Now.Fleets.First(f => f.Owner == 0 && f.Banner > 0 && f.Path.Length > 1 && Now.Me!.Enemies.Contains(Now.Systems[f.Path[^1]].Owner)); _map.Centre(march.From); _map.Closer(4); await Settle(1.5); await Picture("banners-march");
                _host.Speed = 3; await Until(() => { _alert.Visible = false; return Now.Me!.Banners.Any(b => Now.Fleets.Any(f => f.Id == b.Fleet && f.Path.Length == 0 && Now.Systems[f.From].SiegeBy == 0)); }, "a siege", 60); _host.Speed = 1; int siege = Now.Fleets.First(f => Now.Me!.Banners.Any(b => b.Fleet == f.Id) && f.Path.Length == 0 && Now.Systems[f.From].SiegeBy == 0).From; await Visit(siege); _map.Approach(); await Settle(2.5); await Picture("banners-siege");
                if (only == "banners") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("roles"))
            {
                // The three jobs: aegis shelter a fleet in a battle and break a siege, needles fly through the lines, and arcs hit.
                int ours = Now.Me!.Capital; SetTab(Tab.Fleets);
                await Stage(w => { Enemies(w, 1); Put(w, 0, ours, 12, 7, 5); Put(w, 1, ours, 14, 8, 3); }); Say(""); await Visit(ours); _map.Approach(); _host.Speed = 1; await Settle(2.2); await Picture("roles-battle"); await Settle(1.2); await Picture("roles-battle2"); _host.Speed = 0;
                await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 1, ours, 8, 4, 6); w.Systems[ours].SiegeBy = 1; }); Say(""); await Visit(ours); _map.Approach(); _host.Speed = 1; await Settle(3.4); await Picture("roles-siege"); _host.Speed = 0;
                if (only == "roles") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
            }
            if (Want("regions"))
            {
                // Everything is refused, so that all of it happens: the asking, the last warning and the leaving.
                _host.Delegate(Duties.Regions, false); _host.AutoPause = true; _map.Leave(); var seen = new System.Collections.Generic.HashSet<Demand>(); bool warned = false, told = false; ulong end = Time.GetTicksMsec() + 80_000; _host.Speed = 4;
                while (Time.GetTicksMsec() < end && Now.Empires.All(e => e.Parent != 0))
                {
                    if (!_find.Visible) { if (_alert.Visible) { if (_host.Current.News.Any(n => n.Kind == EventKind.Seceded && n.B == 0)) break; _alert.Visible = false; } if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 4; await Frames(1); continue; }
                    if (_regionAt < 0) { CloseFind(false); continue; } if (_regionDone is not null) { if (!told) { told = true; await Settle(.8); await Picture("region-told"); } CloseFind(false); continue; }
                    int at = _regionAt; var r = RegionAt(at)!; bool first = seen.Add((Demand)r.Asks);
                    if (first) { await Settle(1); await Picture("region-" + (Demand)r.Asks); }
                    if (r.Warned && !warned)
                    {
                        warned = true; await Settle(1); await Picture("region-last"); _find.Visible = false; SetTab(Tab.Colonies); WriteTexts(); _map.ResetView(); await Settle(2.5); await Picture("region-galaxy"); _map.Centre(at); _map.Closer(4); await Settle(2.5); await Picture("region-closer");
                        VisitRegion(at); await Frames(30); await Settle(3); await Picture("region-hall"); _map.Leave(); await Settle(1); _find.Visible = true;
                    }
                    Order(CommandKind.AnswerRegion, at, C.Demands[r.Asks].Answers.Length - 1); await Until(() => RegionAt(at) is not { Asks: >= 0 }, "an answer"); await Frames(3);
                }
                GD.Print($"regions: alive {Now.Me?.Alive}, year {Now.Day / 360}, asked {string.Join(" ", seen)}, warned {warned}, free {Now.Empires.Count(e => e.Parent == 0)}");
                if (Now.Empires.FirstOrDefault(e => e.Parent == 0) is { } free) { ulong wait = Time.GetTicksMsec() + 3000; while (!_alert.Visible && Time.GetTicksMsec() < wait) await Frames(1); _host.Speed = 0; await Frames(10); await Picture("region-left"); _alert.Visible = false; SetTab(Tab.Empires); WriteTexts(); _map.Centre(free.Seat); _map.Closer(3); await Settle(3); await Picture("region-free"); }
                CloseFind(false); _host.AutoPause = false; _host.Delegate(Duties.All, true); if (only == "regions") { _host.Dispose(); System.IO.Directory.Delete(_folder, true); GetTree().Quit(); return; }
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
