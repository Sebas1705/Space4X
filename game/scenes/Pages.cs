using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

public enum Tab { System, Colonies, Fleets, Research, Empires, Advisors, News, Help }

/// <summary>What each tab of the side panel shows. Every page only reads the snapshot and sends orders.</summary>
public partial class Main
{
    private static readonly Color Good = new("7fe0a0"), Bad = new("ff9a8a");
    private static readonly RulesDef Rules = SimHost.LoadContent().Rules;
    private int _askLeave = -1; // the same for the button that leaves a pact
    private int _askWar = -1; // the empire whose war button waits for a second press

    private static string T(string key, params object[] args) => Texts.Get(key, args); // Godot objects have a Get of their own
    private static string Amount(long thousandths) => Short(thousandths / 1000);
    private static string Signed(long v) => (v >= 0 ? "+" : "") + Amount(v);
    private Content C => _host.Content;
    private bool Has(Duties d) => (_shown!.Duties & d) != 0;

    private void Order(CommandKind kind, int a, int b = 0, int c = 0) => Give(new(kind, _shown!.Human, a, b, c));
    private void Give(Command c) { _diary.Order(_shown!.Day / SimHost.Year); _given = c; _host.Submit(c); _sinceText = 1; } // its effect is shown with the next picture of the game

    /// <summary>A button for a command: off, and explaining why, when the simulation would refuse it.</summary>
    private Act Try(string text, CommandKind kind, int a, int b = 0, string? tip = null, string? icon = null)
    {
        var c = new Command(kind, _shown!.Human, a, b); var no = _shown.Can(c);
        return new(text, () => Give(c), no == Refusal.None, Tip: no == Refusal.None ? tip : Why(c, no) + (tip is null ? "" : "\n" + tip), Icon: icon, Order: c);
    }

    private string Why(Command c, Refusal r) => (c.Kind, r) switch
    {
        (CommandKind.DeclareWar, Refusal.NotAllowed) => _shown?.Moot.Laws.Any(l => l.Motion == (int)Motion.LongTruce) == true ? T("no.war.long") : T(_shown?.Me?.Rule is { State: State.Round, Change: 0 } ? "no.round" : "no.truce"), (CommandKind.Reform, Refusal.Busy) => T("no.reform.busy"), (CommandKind.Reform, Refusal.NotAllowed) => T("no.reform.war"), (CommandKind.OfferPact, Refusal.NotAllowed) => T("no.pact", Rules.PactDay / SimHost.Year + 1), (CommandKind.OfferPact, Refusal.Full) => T("no.pact.full", _shown?.Me?.Rule.PactRoom ?? World.MaxPacts), (CommandKind.BuildShip, Refusal.NotAllowed) => T("no.build.ship"), (CommandKind.BeginWork, Refusal.NotAllowed) => T("no.work", Rules.WorkTechs), (CommandKind.BeginWork, Refusal.BadTarget) => T("no.work.place"),
        (CommandKind.Approach, _) => WhyDweller(c, r), (CommandKind.Claim, Refusal.NotAllowed) => T("no.dw.claim"), (CommandKind.OfferBargain or CommandKind.AnswerBargain, _) => T("no.OfferBargain." + r), (CommandKind.Vote, _) => T("no.Vote"), (CommandKind.Propose, Refusal.Full) => T("no.Propose.Full", C.Rules.LawRoom), (CommandKind.Propose, Refusal.Busy or Refusal.NotAllowed) => T("no.Propose." + r),
        (CommandKind.Survey or CommandKind.Claim or CommandKind.Move, Refusal.OutOfReach) => T("no.reach." + c.Kind), _ => T("no." + r),
    };

    private void WritePage()
    {
        var v = _shown!; var p = _page; p.Begin();
        switch (_tab)
        {
            case Tab.System: SystemPage(p, v); break;
            case Tab.Colonies: ColoniesPage(p, v); break;
            case Tab.Fleets: FleetsPage(p, v); break;
            case Tab.Research: ResearchPage(p, v); break;
            case Tab.Empires: EmpiresPage(p, v); break;
            case Tab.Advisors: AdvisorsPage(p, v); break;
            case Tab.News: NewsPage(p, v); break;
            default: HelpPage(p, v); break;
        }
        p.End();
        _tree.Visible = _tab == Tab.Colonies; if (_tree.Visible) WriteTree(v);
    }

    // ---- live pictures ---------------------------------------------------------------------------------------------------------

    private static readonly Color Calm = new("5fb4ff"), Warm = new("ffc861");
    private static readonly string[] FacilityIcons = ["farm:food", "mine:ore", "reactor:power", "institute:insight"];
    private static string? FacilityIcon(string id) => FacilityIcons.FirstOrDefault(x => x.StartsWith(id + ":"))?.Split(':')[1];

    private static Vector3 Rgb(Color c) => new(c.R, c.G, c.B);
    private static Sight StarSight(Snapshot v, int system) => new("orb", $"star{v.Seed}.{system}", [("star", true), ("glow", Rgb(Looks.StarTint(v.Seed, system))), ("seed", new Vector3(system, 3, 5))], [("dim", v.Systems[system].Dim / 100f)]);
    private static Sight Emblem(Snapshot v, int e) => new("emblem", $"sign{v.Seed}.{e}", [("shape", v.Empires[e].Species + e / 4 * 4), ("tint", Looks.Of(e))], [("alive", v.Empires[e].Alive ? 1f : 0f)]);

    private static Sight WorldSight(Snapshot v, int planet)
    {
        var w = v.Planets[planet]; var kind = Looks.Kind(v.Seed, planet, w); var (seed, sea) = Looks.Terrain(v.Seed, planet, kind); var c = w.Colony >= 0 ? v.Colonies[w.Colony] : null; var s = v.Systems[w.System];
        return new("orb", $"world{v.Seed}.{planet}", [("star", false), ("kind", (int)kind), ("seed", seed), ("sea", sea), ("glow", Rgb(Looks.Air[(int)kind]))], [("people", c is null ? 0f : Looks.Lights(c.Population)), ("fire", c is null || s.SiegeBy < 0 ? 0f : s.SiegePercent / 100f)]);
    }

    private void Near(int system, int planet) { if (_map.Inside == system) _map.Follow(planet); else { _map.Selected = system; _map.Enter(system); _map.Then(planet); } }

    private void SystemPage(Page p, Snapshot v)
    {
        int id = _map.Selected; if (id < 0) { p.Title(T("system")); p.Note(T("hint")); return; }
        var s = v.Systems[id]; var me = v.Me; bool mine = me is not null && s.Owner == v.Human, known = me is null || me.Surveyed[id];
        p.Hero(StarSight(v, id), SystemName(v.Seed, id), s.Owner < 0 ? T("free") : T("owner", Empire(v, s.Owner)), Looks.Of(s.Owner).Lightened(.25f), 84, 25, () => _map.Enter(id), T("look"));
        if (_map.Inside != id) p.Buttons(new Act(T("enter"), () => _map.Enter(id), Tip: T("enter.tip"), Icon: "enter"));
        SwarmHere(p, v, id, s); DwellersHere(p, v, id);
        if (s.SiegePercent > 0 && s.SiegeBy >= 0) p.Bar(T("siege", Empire(v, s.SiegeBy), s.SiegePercent), "", s.SiegePercent / 100.0, Bad);
        if (me is { Alive: true }) foreach (var x in me.Projects) if (x.Kind != ProjectKind.Colonize && x.Target == id) p.Bar(T("proj." + x.Kind, x.DaysLeft), "", 1 - x.DaysLeft / (double)Math.Max(1, x.Days), Good);
        if (me is { Alive: true } && FindAt(id) is { } find)
        {
            var def = C.Finds[find.Def]; p.Line(); p.Model(find.Open ? def.Look : "signal", 110); p.Text(find.Open ? StoryTexts.Say(v, me, find.Def) : T("signal"), Skin.Gold, 19); p.Note(find.Open ? T("find.at", SystemName(v.Seed, id), find.DaysLeft) : T("signal.text", find.DaysLeft));
            var see = new Act(T("find.look"), () => _map.VisitFind(id), Icon: "enter");
            if (find.Open) p.Buttons(new Act(T("find.decide"), () => OpenFind(id), On: true, Icon: "find"), see); else if (me.Projects.Any(x => x.Kind == ProjectKind.Study && x.Target == id)) p.Buttons(see); else p.Buttons(Try(T("do.study", v.Terms!.StudyDays), CommandKind.Study, id, icon: "survey"), see);
        }
        if (mine && me!.Regions.FirstOrDefault(r => r.Systems.Contains(id)) is { } voice) { p.Line(); RegionBlock(p, v, voice, true); }
        if (v.Empires.FirstOrDefault(e => e.Work.At == id) is { } maker) { p.Line(); WorkBlock(p, v, maker, false); }
        else if (mine && me!.Alive && me.Work.At < 0 && s.Colonies > 0 && me.TechLevels.Sum() >= C.Rules.WorkTechs) { p.Line(); p.Buttons(Begin(v, me, id)); }
        if (!known) { p.Note(T("unknown")); if (me!.Alive) p.Buttons(Try(T("do.survey", v.Terms!.SurveyDays), CommandKind.Survey, id, icon: "survey")); }
        else if (me is { Alive: true } && s.Owner < 0) p.Buttons(Try(T("do.claim", C.Rules.ClaimCost / 1000, C.Rules.ClaimDays), CommandKind.Claim, id, icon: "claim"));

        foreach (var g in v.Fleets.Where(f => f.From == id && f.To == id).GroupBy(f => f.Owner).OrderBy(g => g.Key))
        {
            p.Text(T("fleet", Empire(v, g.Key), g.Sum(f => f.Ships[0]), g.Sum(f => f.Ships[1]), g.Sum(f => f.Ships[2]), g.Min(f => f.Supply)), Looks.Of(g.Key).Lightened(.2f)); if (g.Key != v.Human) continue;
            var here = g.Select(f => f.Id).ToArray(); bool all = here.All(_map.Chosen.Contains), locked = Has(Duties.Fleets); p.Buttons(new Act(T("select"), () => { if (all) _map.Chosen.ExceptWith(here); else _map.Chosen.UnionWith(here); WriteTexts(); }, !locked, all, locked ? T("locked") : null, "Fleets"));
        }
        if (!known) return;
        if (s.Planets.Length == 0) p.Note(T("noplanets"));
        for (int i = 0; i < s.Planets.Length; i++)
        {
            int planet = s.Planets[i]; var w = v.Planets[planet]; p.Line();
            p.Hero(WorldSight(v, planet), SpaceView.WorldName(v, planet), T("world", T("kind." + Looks.Kind(v.Seed, planet, w)), w.Size, w.Habitability), size: 68, press: () => Near(id, planet), tip: T("look")); p.Note(T("rich", w.Richness[0], w.Richness[1], w.Richness[2], w.Richness[3]));
            if (w.Colony >= 0) { ColonyBlock(p, v, v.Colonies[w.Colony], mine && me!.Alive); continue; }
            var on = me?.Projects.FirstOrDefault(x => x.Kind == ProjectKind.Colonize && x.Target == planet);
            if (on is not null) p.Bar(T("proj.Colonize", on.DaysLeft), "", 1 - on.DaysLeft / (double)Math.Max(1, on.Days), Good);
            else if (w.Habitability < (me?.Life.Least ?? C.Rules.MinHabitability)) p.Note(T("hostile"));
            else if (mine && w.Habitability < C.Rules.MinHabitability) { p.Note(T("harsh")); p.Buttons(Try(T("do.colonize", C.Rules.ColonizeCost / 1000, v.Terms!.ColonizeDays), CommandKind.Colonize, planet, icon: "colonize")); }
            else if (mine) p.Buttons(Try(T("do.colonize", C.Rules.ColonizeCost / 1000, v.Terms!.ColonizeDays), CommandKind.Colonize, planet, icon: "colonize"));
        }
    }

    private void ColonyBlock(Page p, Snapshot v, ColonyView c, bool mine)
    {
        int used = c.Facilities.Sum(), waiting = c.Queue.Count(q => !q.Ship);
        p.Bar(T("m.housing"), T("m.of", Short(c.Population), Short(c.Housing)), c.Population / (double)Math.Max(1, c.Housing), Calm);
        p.Bar(T("m.stability"), $"{c.Stability} %", c.Stability / 100.0, c.Stability < 50 ? Bad : c.Stability < 70 ? Warm : Good); if (c.AutonomistPercent > 0) p.Bar(T("m.autonomists"), $"{c.AutonomistPercent} %", c.AutonomistPercent / 100.0, Bad);
        p.Bar(T("m.sites"), T("m.of", used + waiting, c.Size), (used + waiting) / (double)Math.Max(1, c.Size), Warm);
        p.Text(T("facilities", c.Facilities[0], c.Facilities[1], c.Facilities[2], c.Facilities[3], c.Size - used - waiting)); p.Text(T("output", Amount(c.Output[0]), Amount(c.Output[1]), Amount(c.Output[2]), Amount(c.Output[3]))); if (c.Unemployed > 0) p.Note(T("idle", Short(c.Unemployed)));
        if (c.Queue.Length > 0)
        {
            var q = c.Queue[0]; int days = q.Ship ? C.Ships[q.Def].Days : C.Facilities[q.Def].Days; string Name(OrderView o) => o.Ship ? T("ship." + C.Ships[o.Def].Id) : T("fac." + C.Facilities[o.Def].Id);
            p.Bar(Name(q), T("m.days", q.DaysLeft), 1 - q.DaysLeft / (double)Math.Max(1, days), Good); if (c.Queue.Length > 1) p.Note(T("queue", string.Join(", ", c.Queue.Skip(1).Select(Name))));
        }
        if (!mine) return;
        bool locked = Has(Duties.Colonies); string? tip = locked ? T("locked") : null;
        p.Note($"{T("governor")}: {(c.Policy == Policy.Direct ? T("policy.0") : T("reason." + (int)c.Reason))}");
        p.Buttons([.. Enum.GetValues<Policy>().Select(x => new Act(T("policy." + (int)x), () => Order(CommandKind.SetGovernor, c.Id, (int)x, x == Policy.Direct ? 0 : (int)Math.Max(20_000, c.Budget)), !locked, c.Policy == x, tip, Order: new(CommandKind.SetGovernor, _shown!.Human, c.Id, (int)x)))]);
        if (c.Policy == Policy.Direct)
        {
            p.Note(T("build")); p.Buttons([.. C.Facilities.Select((f, i) => Try(T("fac." + f.Id), CommandKind.BuildFacility, c.Id, i, T("cost", _shown!.Terms!.Facilities[i] / 1000, f.Days), FacilityIcon(f.Id)))]);
        }
        else { p.Note(T("budget")); p.Buttons(Budgets(c.Budget, b => Order(CommandKind.SetGovernor, c.Id, (int)c.Policy, b), !locked, tip)); }
        p.Note(T("ships")); p.Buttons([.. C.Ships.Select((x, i) => Try(T("ship." + x.Id), CommandKind.BuildShip, c.Id, i, ShipTip(i), x.Id))]);
    }

    private static Act[] Budgets(long now, Action<int> set, bool enabled, string? tip) => [.. new[] { 0, 10, 20, 40, 60, 100 }.Select(b => new Act(b.ToString(System.Globalization.CultureInfo.InvariantCulture), () => set(b * 1000), enabled, now == b * 1000, tip))];

    private string ShipTip(int i)
    {
        var x = C.Ships[i];
        return T("cost", _shown!.Terms!.Ships[i] / 1000, x.Days) + "\n" + T("ship.tip", x.Attack, x.Hull, x.Size, x.Speed, C.Prey[i] < 0 ? "–" : T("ship." + C.Ships[C.Prey[i]].Id), x.Siege) + (x.Cover > 0 ? "\n" + T("ship.cover", x.Cover / x.Size, C.Rules.CoverPercent) : "");
    }

    // ---- colonies ------------------------------------------------------------------------------------------------------------

    private Policy _allPolicy = Policy.Growth; private int _allBudget = 20_000; private int _sort = 1; private bool _down = true; private string _treeKey = "";

    private void ColoniesPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Colonies"));
        if (v.Me is { Alive: true })
        {
            bool locked = Has(Duties.Colonies); string? tip = locked ? T("locked") : null; p.Note(T("all"));
            p.Buttons([.. Enum.GetValues<Policy>().Select(x => new Act(T("policy." + (int)x), () => { _allPolicy = x; _host.GovernAll(x, x == Policy.Direct ? 0 : _allBudget); }, !locked, Tip: tip))]);
            p.Note(T("budget")); p.Buttons(Budgets(_allBudget, b => { _allBudget = b; if (_allPolicy != Policy.Direct) _host.GovernAll(_allPolicy, b); }, !locked, tip));
        }
        if (v.Me is { Alive: true } me)
        {
            p.Line(); p.Text(T("regions"), Colors.White, 18); if (me.Regions.Length == 0) p.Note(T("regions.none", C.Rules.RegionJumps));
            if (me.Regions.Length > 0) { PrecedentBar(p, me); p.Note(T("precedent.tip")); }
            foreach (var r in me.Regions.OrderByDescending(r => r.Tension)) RegionBlock(p, v, r, false); p.Line();
        }
        p.Note(T("sort"));
    }

    private void SetUpTree()
    {
        _tree.Columns = 4; _tree.ColumnTitlesVisible = true; _tree.HideRoot = true; _tree.SelectMode = Tree.SelectModeEnum.Row; _tree.CustomMinimumSize = new Vector2(0, 420); _tree.FocusMode = FocusModeEnum.None;
        for (int i = 1; i < 4; i++) { _tree.SetColumnExpandRatio(i, 1); } _tree.SetColumnExpandRatio(0, 2); _tree.AddThemeFontSizeOverride("font_size", 14);
        _tree.ColumnTitleClicked += (column, _) => { if (_sort == column) _down = !_down; else { _sort = (int)column; _down = column != 0; } _treeKey = ""; WriteTexts(); };
        _tree.ItemSelected += () => { int colony = _tree.GetSelected().GetMetadata(0).AsInt32(); Choose(_shown!.Colonies[colony].System); };
    }

    private void WriteTree(Snapshot v)
    {
        string[] heads = ["col.colony", "col.pop", "col.mood", "col.governor"]; for (int i = 0; i < 4; i++) _tree.SetColumnTitle(i, T(heads[i]) + (_sort == i ? _down ? " ▼" : " ▲" : ""));
        var rows = v.Colonies.Where(c => v.Human < 0 ? c.Owner >= 0 : c.Owner == v.Human).ToArray();
        IComparable Key(ColonyView c) => _sort switch { 0 => SystemName(v.Seed, c.System), 1 => c.Population, 2 => c.Stability, _ => (int)c.Policy };
        rows = [.. (_down ? rows.OrderByDescending(Key) : rows.OrderBy(Key)).ThenBy(c => c.Id)];
        string key = string.Join(",", rows.Select(r => r.Id)) + v.Game;
        if (key != _treeKey)
        {
            _treeKey = key; double at = _tree.GetScroll().Y; _tree.Clear(); var root = _tree.CreateItem();
            foreach (var r in rows) { var item = _tree.CreateItem(root); item.SetMetadata(0, r.Id); for (int i = 1; i < 3; i++) item.SetTextAlignment(i, HorizontalAlignment.Right); }
        }
        int n = 0;
        foreach (var item in _tree.GetRoot().GetChildren())
        {
            var c = rows[n++]; string[] text = [$"{SystemName(v.Seed, c.System)} {Array.IndexOf(v.Systems[c.System].Planets, c.Planet) + 1}", Short(c.Population), $"{c.Stability} %", T("policy." + (int)c.Policy)];
            for (int i = 0; i < 4; i++) if (item.GetText(i) != text[i]) item.SetText(i, text[i]);
        }
    }

    // ---- fleets --------------------------------------------------------------------------------------------------------------

    private Act ChooseFleet(FleetView f) => new(T("select"), () => { if (!_map.Chosen.Remove(f.Id)) _map.Chosen.Add(f.Id); WriteTexts(); }, !Has(Duties.Fleets), _map.Chosen.Contains(f.Id), Has(Duties.Fleets) ? T("locked") : null);

    private int _template, _adjust = -1, _askDrop = -1; // the plan for a new banner, the banner whose settings are open, and the one whose last button waits for a second press
    private static readonly int[] BannerSizes = [20, 40, 80];

    /// <summary>A few ships that stand for all of them, in the right proportion.</summary>
    private int[] Few(int[] mix, int size) { int ships = Math.Clamp(size / 8 + 2, 3, 12); double all = mix.Select((m, i) => m / (double)C.Ships[i].Size).Sum(); return [.. mix.Select((m, i) => (int)Math.Round(ships * m / (double)C.Ships[i].Size / Math.Max(.01, all)))]; }

    /// <summary>How much of a fleet its aegis shelter; the light is that of their skin.</summary>
    private void Shelter(Page p, int size, int[] ships) { int part = C.Sheltered(size, ships); p.Bar(T("shelter"), part == 0 ? T("shelter.none") : T("shelter.part", part / 10), part / 1000.0, Calm); }

    private void BannerCard(Page p, Snapshot v, EmpireView me, BannerView b)
    {
        int[] plan = Few(b.Mix, b.Size); double part = Math.Min(1, b.With / (double)b.Size); int full = plan.Sum(), here = b.With == 0 ? 0 : Math.Max(1, (int)Math.Round(full * part)), sum = Math.Max(1, b.Have.Sum()); var have = b.Have.Select(n => (int)Math.Round(here * n / (double)sum)).ToArray();
        var want = plan; plan = [.. have]; while (plan.Sum() < full) { int t = Enumerable.Range(0, plan.Length).MaxBy(i => want[i] - plan[i]); plan[t]++; } // lights only for what is really missing
        p.Line(); p.Wing(have, plan, v.Human, 118); p.Text(BannerTexts.Name(b.Id), Looks.Of(v.Human).Lightened(.3f), 18); p.Text(BannerTexts.Doing(v, b), Colors.White);
        string more = (b.Coming > 0 ? " · " + T("banner.coming", b.Coming) : "") + (b.Building > 0 ? " · " + T("banner.building", b.Building) : ""); p.Bar(T("banner.strength"), T("m.of", b.With, b.Size) + more, part, part < .3 ? Bad : part < .8 ? Warm : Good);
        var f = v.Fleets.FirstOrDefault(x => x.Id == b.Fleet); if (f is not null) p.Bar(T("m.supply"), T("m.days", f.Supply), f.Supply / 120.0, f.Supply < 30 ? Bad : f.Supply < 60 ? Warm : Calm); if (f is not null) Shelter(p, f.Size, f.Ships);
        if (b.Muster is Muster.Ore or Muster.Power or Muster.Yards) p.Text(b.Muster == Muster.Ore && me.Enemies.Length == 0 ? T("muster.Ore.peace", Amount(C.Rules.MusterReserve)) : T("muster." + b.Muster), Warm);
        p.Buttons([.. Enum.GetValues<Stance>().Select(s => new Act(T("stance." + s), () => Order(CommandKind.OrderBanner, b.Id, (int)s, b.Base), On: b.Stance == s, Tip: T("stance." + s + ".tip"), Order: new(CommandKind.OrderBanner, v.Human, b.Id, (int)s)))]);
        var acts = new List<Act>(); if (f is not null) { acts.Add(new(T("banner.see"), () => See(f.From), Icon: "enter")); acts.Add(new(T("select"), () => { if (!_map.Chosen.Remove(f.Id)) _map.Chosen.Add(f.Id); WriteTexts(); }, On: _map.Chosen.Contains(f.Id), Tip: T("banner.byhand"))); }
        acts.Add(new(T("banner.adjust"), () => { _adjust = _adjust == b.Id ? -1 : b.Id; _askDrop = -1; WriteTexts(); }, On: _adjust == b.Id)); p.Buttons([.. acts]); if (_adjust != b.Id) return;
        p.Wings(v.Human, [.. C.Templates.Select((x, i) => (Few(i == b.Template ? b.Mix : Shown(x), 8), T("template." + x.Id)))], b.Template, i => Order(CommandKind.PlanBanner, b.Id, i, b.Size)); p.Note(T("template." + C.Templates[b.Template].Id + ".text"));
        p.Buttons(new(T("banner.less") + " −10", () => Order(CommandKind.PlanBanner, b.Id, b.Template, b.Size - 10), b.Size - 10 >= World.MinBanner), new(T("banner.more") + " +10", () => Order(CommandKind.PlanBanner, b.Id, b.Template, b.Size + 10), b.Size + 10 <= World.MaxBanner));
        p.Note(b.Base < 0 ? T("banner.base.any") : T("banner.base", SystemName(v.Seed, b.Base))); var rest = new List<Act>();
        if (_map.Selected >= 0 && v.Systems[_map.Selected].Owner == v.Human && _map.Selected != b.Base) { int at = _map.Selected; rest.Add(new(T("banner.base.here", SystemName(v.Seed, at)), () => Order(CommandKind.OrderBanner, b.Id, (int)b.Stance, at))); }
        if (b.Base >= 0) rest.Add(new(T("banner.base.free"), () => Order(CommandKind.OrderBanner, b.Id, (int)b.Stance, -1)));
        rest.Add(new(T(_askDrop == b.Id ? "banner.drop.sure" : "banner.drop"), () => { if (_askDrop == b.Id) { _askDrop = _adjust = -1; Order(CommandKind.DropBanner, b.Id); } else { _askDrop = b.Id; WriteTexts(); } }, Tip: T("banner.drop.tip"))); p.Buttons([.. rest]);
    }

    private int[] Shown(TemplateDef t) => t.Answers ? [.. t.Mix.Select(_ => 100 / t.Mix.Length)] : t.Mix;

    private void FleetsPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Fleets")); if (v.Me is not { Alive: true } me) { p.Note(T("nofleets")); return; }
        p.Text(T("banners"), Colors.White, 18); if (me.Banners.Length == 0) p.Note(T("banners.text")); bool locked = Has(Duties.Fleets); if (locked && me.Banners.Length > 0) p.Note(T("banners.advisor"));
        foreach (var b in me.Banners) BannerCard(p, v, me, b);
        p.Line();
        if (me.Banners.Length >= World.MaxBanners) p.Note(T("banners.full", World.MaxBanners));
        else
        {
            p.Text(T(me.Banners.Length == 0 ? "banners.first" : "banners.more"), Colors.White); var plan = C.Templates[_template]; var mix = Shown(plan);
            p.Wings(v.Human, [.. C.Templates.Select(x => (Few(Shown(x), 8), T("template." + x.Id)))], _template, i => { _template = i; WriteTexts(); }); p.Note(T("template." + plan.Id + ".text"));
            long Price(int size) => mix.Select((m, i) => (long)size * m / 100 / C.Ships[i].Size * v.Terms!.Ships[i]).Sum();
            p.Buttons([.. BannerSizes.Select(n => new Act(T("banners.raise", n), () => Order(CommandKind.RaiseBanner, -1, _template, n), Tip: T("banners.raise.tip", Amount(Price(n)), C.Rules.CommandWidth), Icon: "Fleets", Order: new(CommandKind.RaiseBanner, v.Human, -1, _template, n)))]);
        }
        p.Line(); if (C.Species[me.Species].Trait == Trait.Shipborn) { RuleNow(p, v, me); p.Line(); } int feed = v.Terms!.Supply;
        p.Text(T("loose"), Colors.White, 18); p.Note(T("order.ships"));
        p.Ships(v.Human, [.. C.Ships.Select((x, i) => (x.Id, T("ship." + x.Id), T("ship." + x.Id + ".role"), new[] { 1, 5, 20 }.Select(n => new Act($"+{n}", () => _host.OrderShips(i, n), me.Stock[1] >= v.Terms!.Ships[i], Tip: ShipTip(i))).ToArray()))]);
        p.Note(T("width", C.Rules.CommandWidth, feed, feed * 4));
        var mine = v.Fleets.Where(f => f.Owner == v.Human && f.Banner == 0).OrderByDescending(f => f.Size).ThenBy(f => f.Id).ToArray(); if (mine.Length == 0) { p.Note(T(v.Fleets.Any(f => f.Owner == v.Human) ? "loose.none" : "nofleets")); return; }
        string? tip = locked ? T("locked") : null; p.Note(locked ? tip! : T("fleethint"));
        p.Buttons(new(T("select.all"), () => { _map.Chosen.UnionWith(mine.Select(f => f.Id)); WriteTexts(); }, !locked, Tip: tip), new(T("select.none"), () => { _map.Chosen.Clear(); WriteTexts(); }),
            new(T("merge"), () => { foreach (var g in mine.Where(f => f.Path.Length == 0).GroupBy(f => f.From)) foreach (var f in g.Skip(1)) Order(CommandKind.Merge, g.First().Id, f.Id); }, !locked && mine.Where(f => f.Path.Length == 0).GroupBy(f => f.From).Any(g => g.Count() > 1), Tip: tip));
        foreach (var f in mine.Take(40)) // the rest are smaller; joining them is the answer
        {
            p.Line(); p.Text(f.Path.Length == 0 ? T("fleet.at", SystemName(v.Seed, f.From)) : T("fleet.to", SystemName(v.Seed, f.Path[^1])), Colors.White); int size = Math.Clamp((f.Size + 9) / 10 * 10, 20, World.MaxBanner);
            p.Note(T("fleet.line", f.Size, f.Ships[0], f.Ships[1], f.Ships[2])); p.Bar(T("m.supply"), T("m.days", f.Supply), f.Supply / 120.0, f.Supply < 30 ? Bad : f.Supply < 60 ? Warm : Calm); Shelter(p, f.Size, f.Ships);
            p.Buttons(ChooseFleet(f), new(T("banner.give"), () => Order(CommandKind.RaiseBanner, f.Id, _template, size), me.Banners.Length < World.MaxBanners, Tip: T("banner.give.tip", size)), new(T("tab.System"), () => { Choose(f.From); _map.Centre(f.From); }), new(T("split"), () => Order(CommandKind.Split, f.Id, 50), !locked && f.Path.Length == 0 && f.Ships.Any(n => n > 1), Tip: tip));
        }
    }

    // ---- research, empires, advisors, news -------------------------------------------------------------------------------------

    private Act Begin(Snapshot v, EmpireView me, int system) => Try(T("work.begin", Amount(me.Work.Ore)), CommandKind.BeginWork, system, tip: T("work.begin.tip", SystemName(v.Seed, system)), icon: "threshold");
    private void See(int system) { Choose(system); _map.Enter(system); }

    /// <summary>The ring as it stands, and what the player can do about it.</summary>
    private void WorkBlock(Page p, Snapshot v, EmpireView e, bool look)
    {
        var w = e.Work; int stages = C.Rules.WorkStages; bool mine = e.Id == v.Human, whole = w.Stage >= stages; var gold = Skin.Gold;
        if (w.At < 0)
        {
            p.Text(T("work"), gold, 19); p.Note(T("work.text")); int have = e.TechLevels.Sum(), need = C.Rules.WorkTechs; if (have < need) { p.Bar(T("work.levels"), T("m.of", have, need), have / (double)need, Calm); p.Note(T("work.need", need, have)); } else p.Buttons(Begin(v, e, e.Capital)); return;
        }
        p.Model($"threshold/{(int)Halo.Built(w, stages)}", 150, e.Id); p.Text(T("work"), gold, 19); p.Bar(whole ? T("work.done") : T("work.stage", Math.Min(stages, w.Stage + 1), stages), whole ? "" : w.Percent + " %", (w.Stage + w.Percent / 100.0) / stages, whole ? Good : gold);
        var see = new Act(T("work.see"), () => See(w.At), Icon: "enter"); bool fire = v.Systems[w.At].SiegeBy >= 0;
        if (!mine) { if (!whole) p.Note(T("work.theirs", SystemName(v.Seed, w.At), w.Stage, stages)); if (v.Winner < 0 && v.Me is { Alive: true }) p.Text(T("work.close", Empire(v, e.Id), SystemName(v.Seed, w.At)), w.Stage >= stages - 2 ? Bad : null); if (look) p.Buttons(see); return; }
        if (whole) { if (look) p.Buttons(see); return; }
        p.Note(w.Pace > 100 ? T("work.pace", Amount(w.Insight), w.Pace - 100) : T("work.cost", Amount(w.Insight))); if (fire) p.Text(T("work.fire"), Bad);
        Act[] act = !w.Paid ? [Try(T("work.raise", w.Stage + 1, Amount(w.Ore)), CommandKind.RaiseWork, 0, icon: "threshold")] : !w.Active ? [Try(T("work.on"), CommandKind.Research, C.Techs.Length, icon: "threshold")] : [];
        if (!w.Paid) p.Note(T("work.unpaid", Amount(w.Ore))); else if (!w.Active) p.Text(T("work.off"), Bad); if (look) act = [.. act, see]; if (act.Length > 0) p.Buttons(act);
    }

    private void ResearchPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Research")); if (v.Me is not { Alive: true } me) { p.Note(T("al.EmpireFell")); return; }
        p.Text(T("insight", Amount(Math.Max(0, me.Income[3]))));
        if (me.Research >= 0) p.Bar(me.Research == C.Techs.Length ? T("work") : T("tech." + C.Techs[me.Research].Id), T("m.of", Amount(me.Progress), Amount(me.ResearchCost)), me.Progress / (double)Math.Max(1, me.ResearchCost), Calm); else p.Text(T("warn.research"), Bad);
        if (_tech < 0) _tech = me.Research < 0 || me.Research >= C.Techs.Length ? 0 : C.SchoolOf[me.Research] >= 0 ? C.SchoolOf[me.Research] : me.Research;
        p.Techs(C, me, v.Terms!, _tech, t => { _tech = t; WriteTexts(); }); if (me.TechLevels.Sum() == 0) p.Note(T("tech.map"));
        TechBlock(p, v, me, _tech); p.Line(); WorkBlock(p, v, me, true);
    }

    private int _tech = -1; // the technology that the page explains

    /// <summary>One technology and its two schools.</summary>
    private void TechBlock(Page p, Snapshot v, EmpireView me, int i)
    {
        var t = C.Techs[i]; int level = me.TechLevels[i]; p.Text(T("tech." + t.Id), Colors.White, 19); p.Note(T("tech.line", T("level", level, t.Levels), t.Percent, T("effect." + t.Effect)));
        var missing = C.TechRequires[i].Where(r => me.TechLevels[r] == 0).Select(r => T("tech." + C.Techs[r].Id)).ToArray();
        if (level == t.Levels) p.Text(T("done"), Good);
        else
        {
            bool now = v.Terms!.Practised[i]; p.Text(T(now ? "practice.now" : "practice", C.Rules.PracticePercent, T("practice." + t.Practice)), now ? Good : Skin.Mute, 14); if (v.Terms.Known[i]) p.Note(T("tech.known"));
            if (missing.Length > 0) p.Text(T("needs", string.Join(", ", missing)), Warm); else p.Buttons(Try(T("research", Amount(v.Terms.Techs[i])), CommandKind.Research, i, icon: "Research") with { On = me.Research == i });
        }
        var schools = Enumerable.Range(0, C.Techs.Length).Where(s => C.SchoolOf[s] == i).ToArray(); if (schools.Length == 0) return;
        int mine = Array.Find([.. schools, -1], s => s < 0 || me.TechLevels[s] > 0); var gold = Skin.Gold; p.Line();
        if (mine >= 0)
        {
            p.Model(C.Techs[mine].Id, 170, me.Id); p.Text($"{T("school.mine")}: {T("tech." + C.Techs[mine].Id)}", gold, 17); p.Text(About(C, mine)); p.Note(T("school.closed", T("tech." + C.Techs[C.Rival[mine]].Id))); return;
        }
        bool open = level >= C.Rules.SchoolLevel; p.Text(open ? T("school.two") : T("school.later", C.Rules.SchoolLevel), open ? gold : Skin.Mute, open ? 16 : 14);
        p.Cards(me.Id, [.. schools.Select(s => (C.Techs[s].Id, T("tech." + C.Techs[s].Id), About(C, s), open ? new[] { Try(T("school.take", Amount(v.Terms!.Techs[s])), CommandKind.Research, s, icon: "Research") with { On = me.Research == s } } : []))]);
    }

    /// <summary>What the rule of a species does to its empire today.</summary>
    private void RuleNow(Page p, Snapshot v, EmpireView e)
    {
        var life = e.Life;
        switch (C.Species[e.Species].Trait)
        {
            case Trait.OneMind: { var b = e.Boons.FirstOrDefault(x => x.Effect == Effect.Stability && x.Percent == -C.Species[e.Species].Amount && x.DaysLeft > 0); if (b.DaysLeft > 0) p.Text(T("rule.mourning", b.Percent, b.DaysLeft), Bad); else p.Text(T("rule.whole"), Good); break; }
            case Trait.OreEaters: p.Text(T("rule.meals", Amount(life.EatsOre), Amount(life.EatsFood))); break;
            case Trait.AnyWorld: p.Text(T("rule.harsh", v.Colonies.Count(c => c.Owner == e.Id && v.Planets[c.Planet].Habitability < C.Rules.MinHabitability), e.Colonies)); break;
            case Trait.Shipborn: p.Bar(T("rule.crews"), T("m.of", life.Working, life.Room), life.Working / (double)Math.Max(1, life.Room), Calm); p.Text(T("rule.crews.gain", Amount(life.CrewOre)), life.CrewOre > 0 ? Good : null); break;
        }
    }

    private void EmpiresPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Empires")); if (v.Me is { Alive: true } me0) { p.Text(T("ways"), Colors.White, 17); p.Bar(T("m.domination"), $"{me0.Systems * 100 / v.Systems.Length} %", me0.Systems / (double)v.Systems.Length, Calm); p.Note(v.Winner >= 0 ? T("won") : T("goal", me0.Systems * 100 / v.Systems.Length, C.Rules.DominationPercent)); p.Bar(T("work"), me0.Work.At < 0 ? T("m.of", me0.Techs, C.Rules.WorkTechs) : T("m.of", me0.Work.Stage, C.Rules.WorkStages), me0.Work.At < 0 ? 0 : (me0.Work.Stage + me0.Work.Percent / 100.0) / C.Rules.WorkStages, Skin.Gold); p.Note(me0.Work.At < 0 ? T("work.need", C.Rules.WorkTechs, me0.Techs) : T("work.text")); }
        MootPart(p, v);
        foreach (var e in v.Empires)
        {
            p.Line(); p.Hero(Emblem(v, e.Id), $"{Looks.Mark(e.Id)} {Empire(v, e.Id)}{(e.Id == v.Human ? $" ({T("you")})" : "")}{(e.Alive ? "" : $" ({T("fallen")})")}", e.Alive ? $"{T("col.systems")} {e.Systems} · {T("col.pop")} {Short(e.Population)} · {T("col.navy")} {Amount(e.Navy)} · {T("col.tech")} {e.Techs}" : "", e.Alive ? Looks.Of(e.Id).Lightened(.15f) : new Color("7f889d"), 58);
            if (e.Alive && v.Swarm is not null && e.Light.Glow != Glow.Steady) p.Text(T("glow.is." + (int)e.Light.Glow), GlowInk[(int)e.Light.Glow]); if (e.Parent >= 0) p.Note(T("free.was", Empire(v, e.Parent)));
            if (!e.Alive) continue; var kin = C.Species[e.Species]; bool own = e.Id == v.Human;
            p.Being(kin.Id, e.Id, own ? 170 : 110); p.Text(T("rule." + kin.Trait), Skin.Gold, own ? 17 : 15); if (own) { p.Note(SpeciesTexts.Rule(C, e.Species)); RuleNow(p, v, e); }
            if (!own && e.Temper != Temper.None) { p.Text(T("temper.is", TemperTexts.Name(e.Temper)), Skin.Gold); p.Note(T($"temper.{e.Temper}.text")); }
            p.Text(T("state.ruled", StateTexts.Name(e.Rule.State)), Skin.Gold, own ? 17 : 15); p.Note(own ? StateTexts.Now(C, e) : StateTexts.Rule(C, e.Rule.State));
            var taught = Enumerable.Range(0, C.Techs.Length).Where(t => C.SchoolOf[t] >= 0 && e.TechLevels[t] > 0).Select(t => T("tech." + C.Techs[t].Id)).ToArray(); if (taught.Length > 0) p.Note(T("school.theirs", string.Join(", ", taught)));
            if (e.Work.At >= 0 && e.Id != v.Human) { var at = e.Work; p.Text(T("work.theirs", SystemName(v.Seed, at.At), at.Stage, C.Rules.WorkStages), at.Stage >= C.Rules.WorkStages - 2 ? Bad : Skin.Gold); p.Buttons(new Act(T("work.see"), () => See(at.At), Icon: "threshold")); }
            if (v.Me is not { Alive: true } me || e.Id == v.Human) { if (v.Me is null && e.Pacts.Length > 0) p.Note(T("pacts", string.Join(", ", e.Pacts.Select(x => Empire(v, x.With))))); if (e.Enemies.Length > 0) p.Note(T("wars", string.Join(", ", e.Enemies.Select(x => Empire(v, x))))); continue; }
            Regarded(p, e); { int to = e.Id; bool asks0 = v.Offers.Any(o => o.With == to && !o.Mine); if (asks0) p.Text(T("warn.deal", Empire(v, to)), Good); p.Buttons(new Act(T("deal"), () => OpenDeal(to), !Has(Duties.Diplomacy), asks0, Has(Duties.Diplomacy) ? T("locked") : T("deal.tip"), "deal")); }
            var others = e.Pacts.Where(x => x.With != v.Human).Select(x => Empire(v, x.With)).ToArray(); if (others.Length > 0) p.Note(T(others.Length < e.Pacts.Length ? "pacts.also" : "pacts", string.Join(", ", others)));
            bool war = me.Enemies.Contains(e.Id); int since = v.Day - me.Since[e.Id], truce = me.Rule.Truce - since;
            if (me.Pacts.FirstOrDefault(x => x.With == e.Id) is { } pact)
            {
                p.Text(pact.Days < SimHost.Year ? T("rel.pact.new") : T("rel.pact", pact.Days / SimHost.Year), Good); p.Bar(T("m.trust"), pact.Trust + " %", pact.Trust / 100.0, Skin.Gold);
                if (pact.Trade > 0) p.Note(T("pact.trade", Texts.Fine(pact.Trade))); else p.Text(T("pact.cut"), Bad);
                var look = new Act(T("show"), () => { Choose(e.Capital); _map.Centre(e.Capital); }, Icon: "enter");
                if (_askLeave == e.Id) p.Buttons(Try(T("pact.leave.sure"), CommandKind.LeavePact, e.Id) with { On = true, Do = () => { _askLeave = -1; Order(CommandKind.LeavePact, e.Id); } }, look); else p.Buttons(new Act(T("pact.leave"), () => { _askLeave = e.Id; WriteTexts(); }, Icon: "pact"), look);
                continue;
            }
            p.Text(war ? T("rel.war", since / 30) : truce > 0 && me.Since[e.Id] > 0 ? T("rel.truce", truce / 30 + 1) : T("rel.peace"), war ? Bad : null);
            int id = e.Id; var show = new Act(T("show"), () => { Choose(e.Capital); _map.Centre(e.Capital); }, Icon: "enter");
            if (war && me.Wars.First(x => x.With == e.Id) is var mine && e.Wars.First(x => x.With == v.Human) is var theirs) { p.Note(e.Parent == v.Human ? T("free.back") : T("war.limits", theirs.Limit - theirs.Lost, mine.Limit - mine.Lost)); if (mine.HelpingWith >= 0) p.Note(T("war.helping", Empire(v, mine.HelpingWith))); }
            if (!war && _askWar == id && e.Pacts.Length > 0) p.Text(T("war.defended", string.Join(", ", e.Pacts.Select(x => Empire(v, x.With)))), Bad);
            bool asks = e.Offers.Contains(v.Human), asked = me.Offers.Contains(id); if (!war && asks) p.Text(T("pact.asks"), Good); else if (!war && asked) p.Note(T("pact.sent"));
            var deal = asked && !asks ? Try(T("pact.undo"), CommandKind.LeavePact, id) : Try(T(asks ? "pact.accept" : "pact"), CommandKind.OfferPact, id, tip: T("pact.tip", me.Rule.PactRoom), icon: "pact") with { On = asks };
            if (war && e.GotOffer) p.Note(T("peace.sent"));
            if (war) p.Buttons(Try(T(e.OffersPeace ? "peace.accept" : "peace"), CommandKind.OfferPeace, id, icon: "peace"), show);
            else if (_askWar == id) p.Buttons(Try(T("war.sure"), CommandKind.DeclareWar, id, icon: "war") with { On = true }, deal, show);
            else p.Buttons(Try(T("war"), CommandKind.DeclareWar, id, icon: "war") with { Do = () => { _askWar = id; WriteTexts(); } }, deal, show);
        }
    }

    private void NewsPage(Page p, Snapshot v)
    {
        Stories(p, v); p.Title(T("news")); var lines = v.News.Reverse().Select(n => (n, text: News(v, n))).Where(x => x.text is not null).Take(40).Select(x => $"{x.n.Day / 360 + 1}: {x.text}").ToArray();
        p.Text(lines.Length == 0 ? T("nonews") : string.Join("\n", lines));
    }

    private int _told = -1; // the story that is open to be read again

    /// <summary>The stories of the empire: how far each has come, and all that was said when it is open.</summary>
    private void Stories(Page p, Snapshot v)
    {
        if (v.Me is not { Alive: true } me) return; p.Title(T("stories")); var all = me.Tales.Where(t => t.Heard).OrderBy(t => t.Over).ThenByDescending(t => t.Past.LastOrDefault()?.Day ?? 0).ToArray(); if (all.Length == 0) p.Note(T("stories.none"));
        foreach (var t in all)
        {
            var s = C.Stories[t.Story]; var open = me.Finds.FirstOrDefault(f => f.Open && C.Finds[f.Def].Story == t.Story); bool read = _told == t.Story; if (!t.Over && !Low) p.Model(open is null ? s.Look : C.Finds[open.Def].Look, 96);
            p.Text(T("story." + s.Id), Skin.Gold, 17); p.Thread([.. t.Past.Select(x => Knot(v, x))], open is not null, t.Over);
            var again = new Act(T(read ? "stories.close" : "stories.read"), () => { _told = read ? -1 : t.Story; WriteTexts(); }, t.Past.Length > 0, read);
            if (open is null) { p.Note(T(t.Over ? "stories.over" : "stories.goes")); p.Buttons(again); } else p.Buttons(new Act(T("find.decide"), () => OpenFind(open.System), On: true, Icon: "find"), again);
            if (read) foreach (var x in t.Past)
            {
                string answer = "." + C.Finds[x.Def].Choices[x.Answer].Id; p.Text(T("stories.year", x.Day / SimHost.Year + 1, StoryTexts.Say(v, me, x.Def)), Skin.Title, 15); p.Note(StoryTexts.Say(v, me, x.Def, ".text"));
                p.Text(StoryTexts.Say(v, me, x.Def, answer) + ". " + StoryTexts.Say(v, me, x.Def, answer + (x.Good ? ".good" : ".bad")));
            }
            p.Line();
        }
    }
}
