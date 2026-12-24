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
    private int _askWar = -1; // the empire whose war button waits for a second press

    private static string T(string key, params object[] args) => Texts.Get(key, args); // Godot objects have a Get of their own
    private static string Amount(long thousandths) => Short(thousandths / 1000);
    private static string Signed(long v) => (v >= 0 ? "+" : "") + Amount(v);
    private Content C => _host.Content;
    private bool Has(Duties d) => (_shown!.Duties & d) != 0;

    private void Order(CommandKind kind, int a, int b = 0, int c = 0) => _host.Submit(new(kind, _shown!.Human, a, b, c));

    /// <summary>A button for a command: off, and explaining why, when the simulation would refuse it.</summary>
    private Act Try(string text, CommandKind kind, int a, int b = 0, string? tip = null)
    {
        var c = new Command(kind, _shown!.Human, a, b); var no = _shown.Can(c);
        return new(text, () => _host.Submit(c), no == Refusal.None, Tip: no == Refusal.None ? tip : Why(c, no) + (tip is null ? "" : "\n" + tip));
    }

    private static string Why(Command c, Refusal r) => (c.Kind, r) switch
    {
        (CommandKind.DeclareWar, Refusal.NotAllowed) => T("no.truce"), (CommandKind.BuildShip, Refusal.NotAllowed) => T("no.build.ship"),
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
            default: p.Title(T("tab.Help")); p.Text(T("help", C.Rules.MinHabitability, C.Rules.CommandWidth)); break;
        }
        p.End();
        _tree.Visible = _tab == Tab.Colonies; if (_tree.Visible) WriteTree(v);
    }

    private void SystemPage(Page p, Snapshot v)
    {
        int id = _map.Selected; if (id < 0) { p.Title(T("system")); p.Note(T("hint")); return; }
        var s = v.Systems[id]; var me = v.Me; bool mine = me is not null && s.Owner == v.Human, known = me is null || me.Surveyed[id];
        p.Title(SystemName(v.Seed, id)); p.Text(s.Owner < 0 ? T("free") : T("owner", Empire(v, s.Owner)), GalaxyMap.ColorOf(s.Owner));
        if (s.SiegePercent > 0 && s.SiegeBy >= 0) p.Text(T("siege", Empire(v, s.SiegeBy), s.SiegePercent), Bad);
        if (me is { Alive: true }) foreach (var x in me.Projects) if (x.Kind != ProjectKind.Colonize && x.Target == id) p.Text(T("proj." + x.Kind, x.DaysLeft), Good);
        if (!known) { p.Note(T("unknown")); if (me!.Alive) p.Buttons(Try(T("do.survey", C.Rules.SurveyDays), CommandKind.Survey, id)); }
        else if (me is { Alive: true } && s.Owner < 0) p.Buttons(Try(T("do.claim", C.Rules.ClaimCost / 1000, C.Rules.ClaimDays), CommandKind.Claim, id));

        foreach (var f in v.Fleets.Where(f => f.From == id && f.To == id))
        {
            p.Text(T("fleet", Empire(v, f.Owner), f.Ships[0], f.Ships[1], f.Ships[2], f.Supply), GalaxyMap.ColorOf(f.Owner));
            if (f.Owner == v.Human) p.Buttons(ChooseFleet(f));
        }
        if (!known) return;
        if (s.Planets.Length == 0) p.Note(T("noplanets"));
        for (int i = 0; i < s.Planets.Length; i++)
        {
            int planet = s.Planets[i]; var w = v.Planets[planet]; p.Line();
            p.Text(T("planet", i + 1, w.Size, w.Habitability), Colors.White, 16); p.Note(T("rich", w.Richness[0], w.Richness[1], w.Richness[2], w.Richness[3]));
            if (w.Colony >= 0) { ColonyBlock(p, v, v.Colonies[w.Colony], mine && me!.Alive); continue; }
            var on = me?.Projects.FirstOrDefault(x => x.Kind == ProjectKind.Colonize && x.Target == planet);
            if (on is not null) p.Text(T("proj.Colonize", on.DaysLeft), Good);
            else if (w.Habitability < C.Rules.MinHabitability) p.Note(T("hostile"));
            else if (mine) p.Buttons(Try(T("do.colonize", C.Rules.ColonizeCost / 1000, C.Rules.ColonizeDays), CommandKind.Colonize, planet));
        }
    }

    private void ColonyBlock(Page p, Snapshot v, ColonyView c, bool mine)
    {
        p.Text(T("people", Short(c.Population), Short(c.Housing), Short(c.Unemployed))); p.Text(T("mood", c.Stability, c.AutonomistPercent), c.Stability < 50 ? Bad : null);
        int free = c.Size - c.Facilities.Sum() - c.Queue.Count(q => !q.Ship);
        p.Text(T("facilities", c.Facilities[0], c.Facilities[1], c.Facilities[2], c.Facilities[3], free)); p.Text(T("output", Amount(c.Output[0]), Amount(c.Output[1]), Amount(c.Output[2]), Amount(c.Output[3])));
        if (c.Queue.Length > 0) p.Text(T("queue", string.Join(", ", c.Queue.Select(q => T("days", q.Ship ? T("ship." + C.Ships[q.Def].Id) : T("fac." + C.Facilities[q.Def].Id), q.DaysLeft)))), Good);
        if (!mine) return;
        bool locked = Has(Duties.Colonies); string? tip = locked ? T("locked") : null;
        p.Note($"{T("governor")}: {(c.Policy == Policy.Direct ? T("policy.0") : T("reason." + (int)c.Reason))}");
        p.Buttons([.. Enum.GetValues<Policy>().Select(x => new Act(T("policy." + (int)x), () => Order(CommandKind.SetGovernor, c.Id, (int)x, x == Policy.Direct ? 0 : (int)Math.Max(20_000, c.Budget)), !locked, c.Policy == x, tip))]);
        if (c.Policy == Policy.Direct)
        {
            p.Note(T("build")); p.Buttons([.. C.Facilities.Select((f, i) => Try(T("fac." + f.Id), CommandKind.BuildFacility, c.Id, i, T("cost", f.Cost / 1000, f.Days)))]);
        }
        else { p.Note(T("budget")); p.Buttons(Budgets(c.Budget, b => Order(CommandKind.SetGovernor, c.Id, (int)c.Policy, b), !locked, tip)); }
        p.Note(T("ships")); p.Buttons([.. C.Ships.Select((x, i) => Try(T("ship." + x.Id), CommandKind.BuildShip, c.Id, i, ShipTip(i)))]);
    }

    private static Act[] Budgets(long now, Action<int> set, bool enabled, string? tip) => [.. new[] { 0, 10, 20, 40, 60, 100 }.Select(b => new Act(b.ToString(System.Globalization.CultureInfo.InvariantCulture), () => set(b * 1000), enabled, now == b * 1000, tip))];

    private string ShipTip(int i)
    {
        var x = C.Ships[i];
        return T("cost", x.Cost / 1000, x.Days) + "\n" + T("ship.tip", x.Attack, x.Hull, x.Size, x.Speed, C.Prey[i] < 0 ? "–" : T("ship." + C.Ships[C.Prey[i]].Id));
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

    private void FleetsPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Fleets")); if (v.Me is not { Alive: true } me) { p.Note(T("nofleets")); return; }
        p.Text(T("order.ships"));
        for (int i = 0; i < C.Ships.Length; i++) { int ship = i; p.Buttons([.. new[] { 1, 5, 20 }.Select(n => new Act($"{n} × {T("ship." + C.Ships[ship].Id)}", () => _host.OrderShips(ship, n), me.Stock[1] >= C.Ships[ship].Cost, Tip: ShipTip(ship)))]); }
        p.Line(); int b = C.Rules.SystemSupply * (100 + C.Techs.Select((t, i) => t.Effect == Effect.Supply ? t.Percent * me.TechLevels[i] : 0).Sum()) / 100;
        p.Note(T("width", C.Rules.CommandWidth, b, b * 4));
        var mine = v.Fleets.Where(f => f.Owner == v.Human).OrderByDescending(f => f.Size).ThenBy(f => f.Id).ToArray(); if (mine.Length == 0) { p.Note(T("nofleets")); return; }
        bool locked = Has(Duties.Fleets); string? tip = locked ? T("locked") : null; p.Note(locked ? tip! : T("fleethint"));
        p.Buttons(new(T("select.all"), () => { _map.Chosen.UnionWith(mine.Select(f => f.Id)); WriteTexts(); }, !locked, Tip: tip), new(T("select.none"), () => { _map.Chosen.Clear(); WriteTexts(); }),
            new(T("merge"), () => { foreach (var g in mine.Where(f => f.Path.Length == 0).GroupBy(f => f.From)) foreach (var f in g.Skip(1)) Order(CommandKind.Merge, g.First().Id, f.Id); }, !locked && mine.Where(f => f.Path.Length == 0).GroupBy(f => f.From).Any(g => g.Count() > 1), Tip: tip));
        foreach (var f in mine.Take(40)) // the rest are smaller; joining them is the answer
        {
            p.Line(); p.Text(f.Path.Length == 0 ? T("fleet.at", SystemName(v.Seed, f.From)) : T("fleet.to", SystemName(v.Seed, f.Path[^1])), Colors.White);
            p.Note(T("fleet.line", f.Size, f.Ships[0], f.Ships[1], f.Ships[2], f.Supply));
            p.Buttons(ChooseFleet(f), new(T("tab.System"), () => { Choose(f.From); _map.Centre(f.From); }), new(T("split"), () => Order(CommandKind.Split, f.Id, 50), !locked && f.Path.Length == 0 && f.Ships.Any(n => n > 1), Tip: tip));
        }
    }

    // ---- research, empires, advisors, news -------------------------------------------------------------------------------------

    private void ResearchPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Research")); if (v.Me is not { Alive: true } me) return;
        p.Text(T("insight", Amount(Math.Max(0, me.Income[3]))));
        if (me.Research >= 0) { p.Text(T("researching", T("tech." + C.Techs[me.Research].Id), Amount(me.Progress), Amount(me.ResearchCost)), Good); p.Bar(100.0 * me.Progress / me.ResearchCost); } else p.Text(T("warn.research"), Bad);
        for (int i = 0; i < C.Techs.Length; i++)
        {
            var t = C.Techs[i]; int level = me.TechLevels[i]; p.Line(); p.Text(T("tech." + t.Id), Colors.White, 16);
            p.Note(T("tech.line", T("level", level, t.Levels), t.Percent, T("effect." + t.Effect)));
            var missing = C.TechRequires[i].Where(r => me.TechLevels[r] == 0).Select(r => T("tech." + C.Techs[r].Id)).ToArray();
            if (level == t.Levels) p.Text(T("done"), Good); else if (missing.Length > 0) p.Note(T("needs", string.Join(", ", missing)));
            else p.Buttons(Try(T("research", Amount(v.TechCosts[i])), CommandKind.Research, i) with { On = me.Research == i });
        }
    }

    private void EmpiresPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Empires")); if (v.Me is { Alive: true } me0) p.Text(T("goal", me0.Systems * 100 / v.Systems.Length, C.Rules.DominationPercent));
        foreach (var e in v.Empires)
        {
            p.Line(); p.Text($"{GalaxyMap.Mark(e.Id)} {Empire(v, e.Id)}{(e.Id == v.Human ? $" ({T("you")})" : "")}{(e.Alive ? "" : $" ({T("fallen")})")}", e.Alive ? GalaxyMap.ColorOf(e.Id) : new Color("6c7489"), 16);
            if (!e.Alive) continue;
            p.Note($"{T("col.systems")} {e.Systems} · {T("col.pop")} {Short(e.Population)} · {T("col.navy")} {Amount(e.Navy)} · {T("col.tech")} {e.Techs}");
            if (v.Me is not { Alive: true } me || e.Id == v.Human) { if (e.Enemies.Length > 0) p.Note(T("wars", string.Join(", ", e.Enemies.Select(x => Empire(v, x))))); continue; }
            bool war = me.Enemies.Contains(e.Id); int since = v.Day - me.Since[e.Id], truce = C.Rules.TruceDays - since;
            p.Text(war ? T("rel.war", since / 30) : truce > 0 && me.Since[e.Id] > 0 ? T("rel.truce", truce / 30 + 1) : T("rel.peace"), war ? Bad : null);
            int id = e.Id; var show = new Act(T("show"), () => { Choose(e.Capital); _map.Centre(e.Capital); });
            if (war && e.GotOffer) p.Note(T("peace.sent"));
            if (war) p.Buttons(Try(T(e.OffersPeace ? "peace.accept" : "peace"), CommandKind.OfferPeace, id), show);
            else if (_askWar == id) p.Buttons(Try(T("war.sure"), CommandKind.DeclareWar, id) with { On = true }, show);
            else p.Buttons(Try(T("war"), CommandKind.DeclareWar, id) with { Do = () => { _askWar = id; WriteTexts(); } }, show);
        }
    }

    private void AdvisorsPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Advisors")); p.Note(T("advisors"));
        foreach (var d in new[] { Duties.Survey, Duties.Research, Duties.Expand, Duties.Colonies, Duties.Shipyards, Duties.Fleets, Duties.Diplomacy })
            p.Buttons(new Act((Has(d) ? "✓ " : "") + T("duty." + d), () => { _host.Delegate(d, !Has(d)); if (d == Duties.Fleets) _map.Chosen.Clear(); }, v.Me is { Alive: true }, Has(d)));
        p.Line(); p.Buttons(new Act((_host.AutoPause ? "✓ " : "") + T("autopause"), () => { _host.AutoPause = !_host.AutoPause; WriteTexts(); }, On: _host.AutoPause));
    }

    private static void NewsPage(Page p, Snapshot v)
    {
        p.Title(T("news")); var lines = v.News.Reverse().Select(n => (n, text: News(v, n))).Where(x => x.text is not null).Take(40).Select(x => $"{x.n.Day / 360 + 1}: {x.text}").ToArray();
        p.Text(lines.Length == 0 ? T("nonews") : string.Join("\n", lines));
    }
}
