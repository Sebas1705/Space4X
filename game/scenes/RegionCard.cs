using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>What a region says: the same card as for finds asks what to answer, and shows how the tension moved.</summary>
public partial class Main
{
    private int _regionAt = -1, _before, _known; private WorldEvent? _regionDone; private static readonly string[] DemandLooks = ["scaffold", "watch", "scales", "moot"];

    public static Color Heat(int tension) => tension >= 75 ? Bad : tension >= 40 ? Warm : Good;
    private RegionView? RegionAt(int seat) => _shown?.Me?.Regions.FirstOrDefault(r => r.Seat == seat);

    private void OpenRegion(int seat) { if (RegionAt(seat) is not { Asks: >= 0 }) { _host.Resume(); return; } ClearCard(); _regionAt = seat; _regionDone = null; _findPage.Arrive(); _find.Visible = true; WriteFind(); }

    /// <summary>What they made of the answer.</summary>
    private void ShowAnswered(WorldEvent e) { if (_regionAt != e.A) _before = -1; ClearCard(); _regionAt = e.A; _regionDone = e; _findPage.Arrive(); _find.Visible = true; WriteFind(); _findPage.React(C.Demands[e.B / 100].Answers[e.B % 100].Relief >= 0 ? Good : Bad); }

    private void VisitRegion(int seat) { _map.Selected = seat; _host.Focus(seat); SetTab(Tab.System); _map.VisitHall(seat); WriteTexts(); }

    private void TensionBar(Page p, RegionView r) => p.Bar(T("m.tension"), r.Goal > r.Tension + 2 ? T("m.goal", r.Tension, r.Goal) : r.Goal < r.Tension - 2 ? T("m.goal.down", r.Tension, r.Goal) : r.Tension + " %", r.Tension / 100.0, Heat(r.Tension));
    private void PrecedentBar(Page p, EmpireView me) { p.Bar(T("precedent"), me.Precedent / 10 + " %", me.Precedent / 1000.0, me.Precedent >= 300 ? Bad : me.Precedent >= 100 ? Warm : Good); p.Note(RegionTexts.Precedent(C, me.Precedent)); }
    private string Reasons(Snapshot v, RegionView r) => T("region.why", r.Stability, r.AutonomistPercent, r.PeoplePercent, _jumps(v, r.Seat)).Replace(" %", "\u00a0%");

    private (int Game, int From, int[] Far) _far = (-1, -1, []);
    private int _jumps(Snapshot v, int to)
    {
        int from = v.Me!.Capital; if (_far.Game != v.Game || _far.From != from)
        {
            var far = new int[v.Systems.Length]; Array.Fill(far, -1); far[from] = 0; var next = new System.Collections.Generic.Queue<int>(); next.Enqueue(from); var ways = v.Lanes.SelectMany(l => new[] { (l.A, l.B), (A: l.B, B: l.A) }).ToLookup(l => l.Item1, l => l.Item2);
            while (next.TryDequeue(out int s)) foreach (int o in ways[s]) if (far[o] < 0) { far[o] = far[s] + 1; next.Enqueue(o); }
            _far = (v.Game, from, far);
        }
        return _far.Far[to];
    }

    /// <summary>A short window: cards leave their model out.</summary>
    private bool Low => GetViewportRect().Size.Y < 760;

    private void WriteRegion()
    {
        var v = _shown!; var p = _findPage; int at = _regionAt; string place = SystemNameOf(at); var gold = new Color("ffd27a"); var r = RegionAt(at);
        if (_regionDone is { } done)
        {
            var def = C.Demands[done.B / 100]; var a = def.Answers[done.B % 100]; string key = $"demand.{def.Id}"; p.Begin(); var others = v.Me!.Regions.Where(o => o.Seat != at && o.Systems.Length > 1).ToArray(); if (others.Length > 0) p.Rumour(v.Human, others.Select(o => o.Tension / 100f).ToArray(), a.Precedent / 40f, Low ? 150 : 210); else p.Model(DemandLooks[(int)def.Id], Low ? 120 : 170, v.Human); p.Title(T(key), gold); p.Note($"{T("region", place)} · {T($"{key}.{a.Id}")}");
            p.Text(T($"{key}.{a.Id}.done"), size: 17); if (r is not null) { if (_before >= 0) p.Text(T("region.now", _before, r.Tension), a.Relief >= 0 ? Good : Bad); TensionBar(p, r); } if (_before >= 0) p.Text(T("precedent.now", _known / 10, v.Me.Precedent / 10), a.Precedent > 3 ? Warm : Good); p.Note(RegionTexts.Precedent(C, v.Me.Precedent)); if (others.Length > 0 && a.Precedent > 0) p.Note(others.Length == 1 ? T("precedent.heard.one") : T("precedent.heard", others.Length)); p.Buttons(new Act(T("ok"), () => CloseFind(true), On: true)); p.End(); return;
        }
        if (r is not { Asks: >= 0 }) { CloseFind(false); return; } // an adviser answered, or the region is gone
        var ask = C.Demands[r.Asks]; string say = $"demand.{ask.Id}"; _before = r.Tension; _known = v.Me!.Precedent; p.Begin(); if (!Low) p.Model(DemandLooks[(int)ask.Id], 150, v.Human); p.Title(T(say), gold); p.Note(T("region.at", T("region", place), r.DaysLeft)); p.Text(T(say + ".text"), size: 17); TensionBar(p, r); p.Note(Reasons(v, r)); PrecedentBar(p, v.Me); if (r.Warned) p.Text(T("region.last"), Bad); p.Line();
        for (int i = 0; i < ask.Answers.Length; i++)
        {
            var a = ask.Answers[i]; p.Buttons(Try(T($"{say}.{a.Id}"), CommandKind.AnswerRegion, at, i)); long cost = r.Costs.ElementAtOrDefault(i); p.Note((cost > 0 ? T("find.cost", cost / 1000) + " " : "") + RegionTexts.Effects(C, a, r.Warned && r.Tension + -a.Relief >= 100));
        }
        p.Line(); p.Buttons(new Act(T("find.later"), () => CloseFind(true), Tip: T("region.later.tip")), new Act(T("region.see"), () => { CloseFind(false); VisitRegion(at); }, Icon: "enter")); p.End();
    }

    private string SystemNameOf(int system) => Texts.SystemName(_shown!.Seed, system);

    /// <summary>How a region is doing and what it is owed.</summary>
    private void RegionBlock(Page p, Snapshot v, RegionView r, bool here)
    {
        string name = T("region", SystemNameOf(r.Seat));
        if (here) p.Text(name, new Color("ffd27a"), 18); else p.Hero(StarSight(v, r.Seat), name, T("region.line", r.Systems.Length, Short(r.Population), r.ShareOfOutput), size: 52, press: () => { Choose(r.Seat); _map.Centre(r.Seat); }, tip: T("look"));
        TensionBar(p, r); p.Note(Reasons(v, r)); if (r.Withheld > 0) p.Text(T("region.withheld", r.Withheld), Bad);
        if (r.Kept > 0) p.Note(r.KeptDays > 0 ? T("region.keeps", r.Kept, (r.KeptDays + SimHost.Year - 1) / SimHost.Year) : T("region.keeps.ever", r.Kept)); if (r.Council > 0) p.Note(T("region.council", r.Council));
        if (r.Promise == Promise.Works) p.Bar(T("region.owed.Works", r.Have, r.Left, r.PromiseDays), "", r.Have / (double)Math.Max(1, r.Left), Warm); else if (r.Promise == Promise.Guard) p.Bar(T("region.owed.Guard", C.Rules.RegionGuard, r.Left, r.PromiseDays), "", 1 - r.Left / (double)World.GuardMonths, Warm);
        var see = new Act(T("region.see"), () => VisitRegion(r.Seat), Icon: "enter"); if (r.Warned && r.Asks >= 0) p.Text(T("region.last"), Bad); p.Buttons(r.Asks >= 0 ? [new Act(T("region.listen"), () => OpenRegion(r.Seat), !Has(Duties.Regions), true, Has(Duties.Regions) ? T("locked") : null, "region"), see] : [see]);
    }
}
