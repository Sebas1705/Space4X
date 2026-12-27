using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>The Moot: who speaks, what is voted on, how everybody votes and what is in force.</summary>
public partial class Main
{
    private bool _hall; private WorldEvent? _hallDone; private int _motion = -1, _aimAt = -1;

    private void OpenMoot(WorldEvent? done = null)
    {
        if (_shown is not { } v || v.Moot.Stage == MootStage.Unborn) { _host.Resume(); return; }
        ClearCard(); _hall = true; _hallDone = done; _findPage.Arrive(); _find.Visible = true; WriteFind(); if (done is { } e) _findPage.React((e.Kind == EventKind.MotionFailed) != (e.Kind is EventKind.MotionPassed or EventKind.MotionFailed && e.B == v.Human) ? Bad : Good);
    }

    private void SeeMoot() { int seat = _shown!.Moot.Seat; if (seat < 0) return; _map.Selected = seat; _host.Focus(seat); SetTab(Tab.System); _map.VisitMoot(seat); WriteTexts(); }

    private void Hall(Page p, Snapshot v, int height, bool words)
    {
        var m = v.Moot; bool votes = m.Stage == MootStage.Voting, talks = v.Me is { Alive: true } && !Has(Duties.Diplomacy); var here = v.Empires.Where(e => e.Alive).OrderByDescending(e => e.Id == m.Chair).ThenByDescending(e => m.Voices[e.Id]).Take(8).OrderBy(e => e.Id).ToArray(); float most = Math.Max(1, here.Length == 0 ? 1 : here.Max(e => m.Voices[e.Id]));
        int Says(EmpireView e) => !votes ? 0 : m.Votes[e.Id] != 0 ? m.Votes[e.Id] : e.Id == v.Human ? 0 : m.Leaning[e.Id] > 0 ? 1 : m.Leaning[e.Id] < 0 ? 2 : 0;
        p.Gather([.. here.Select(e => (C.Species[e.Species].Id, e.Id, Says(e), votes && m.Votes[e.Id] != 0, m.Voices[e.Id] / most))], m.Chair, m.Laws.Length, height); if (!words) return;
        p.Ballots([.. here.Select(e =>
        {
            int says = Says(e), id = e.Id; bool sure = m.Votes[id] != 0; string vote = !votes ? "" : says == 0 ? T("moot.silent") : sure ? T(says == 1 ? "moot.for" : "moot.against") : T(says == 1 ? "moot.leans.for" : "moot.leans.against"); Act[] acts = votes && talks && id != v.Human && !m.Pledged[id] ? [new Act(T("moot.ask"), () => OpenDeal(id, true, default, new(Ware.Vote, m.Votes[v.Human] == 2 ? 0 : 1)), Icon: "deal", Short: true)] : [];
            return ($"{Looks.Mark(id)} {Empire(v, id)}", Looks.Of(id).Lightened(.2f), T("moot.voices", m.Voices[id]) + (vote.Length > 0 ? "\n" + vote : m.Chair == id && m.Stage == MootStage.Calling ? "\n" + T("moot.chair") : ""), says == 1 ? Good : says == 2 ? Bad : new Color("a7b2ca"), acts);
        })]);
    }

    private void Laws(Page p, Snapshot v, bool brief = false)
    {
        if (brief) { p.Note(T("moot.laws") + ": " + string.Join("; ", v.Moot.Laws.Select(l => T("moot.law", DealTexts.Motion(v, l.Motion, l.Target), (l.DaysLeft + SimHost.Year - 1) / SimHost.Year)))); return; }
        p.Text(T("moot.laws"), Colors.White, 16); if (v.Moot.Laws.Length == 0) p.Note(T("moot.nolaws"));
        foreach (var l in v.Moot.Laws) { p.Text(T("moot.law", DealTexts.Motion(v, l.Motion, l.Target), (l.DaysLeft + SimHost.Year - 1) / SimHost.Year), Gold); p.Note(DealTexts.About(C, l.Motion)); }
    }

    private string Status(Snapshot v) => v.Moot is var m && m.Stage switch
    {
        MootStage.Unborn => T("moot.unborn", (m.DaysLeft + SimHost.Year - 1) / SimHost.Year), MootStage.Resting => T("moot.resting", m.DaysLeft), MootStage.Closed => T("moot.closed"), MootStage.Voting => T("moot.voting", Empire(v, m.Chair), DealTexts.Motion(v, m.Motion, m.Target)),
        _ => m.Chair == v.Human ? T("moot.calling.me", m.DaysLeft) : T("moot.calling", Empire(v, m.Chair), m.DaysLeft),
    } is var text ? text : "";

    /// <summary>The Moot on the page of the empires.</summary>
    private void MootPart(Page p, Snapshot v)
    {
        var m = v.Moot; p.Line(); p.Title(T("moot"), Gold); if (m.Stage == MootStage.Unborn) { p.Note(Status(v)); return; }
        p.Model("assembly", 130); p.Text(Status(v)); if (m.Stage == MootStage.Voting) p.Bar(T("moot.for") + " " + m.For, T("moot.against") + " " + m.Against, m.For / (double)Math.Max(1, m.For + m.Against), Good);
        if (m.Stage == MootStage.Closed) return; p.Buttons(new Act(T("moot.open"), () => OpenMoot(), On: Waits(v), Icon: "moot"), new Act(T("moot.see"), SeeMoot, Icon: "enter")); Laws(p, v);
    }

    /// <summary>Whether the Moot waits for the player.</summary>
    private bool Waits(Snapshot v) => v.Me is { Alive: true } && !Has(Duties.Diplomacy) && (v.Moot.Stage == MootStage.Calling && v.Moot.Chair == v.Human || v.Moot.Stage == MootStage.Voting && v.Moot.Votes[v.Human] == 0);

    private void WriteMoot()
    {
        var v = _shown!; var p = _findPage; var m = v.Moot; bool tall = Size.Y >= 760, away = Has(Duties.Diplomacy), lives = v.Me is { Alive: true }; int high = Size.Y >= 1000 ? 360 : tall ? 240 : 150; p.Begin();
        if (_hallDone is { Kind: EventKind.MotionPassed or EventKind.MotionFailed } done)
        {
            bool yes = done.Kind == EventKind.MotionPassed; p.Title(T(yes ? "moot.passed" : "moot.failed"), yes != (done.B == v.Human) ? Good : Bad); Hall(p, v, high, true); p.Text(DealTexts.Motion(v, done.A, done.B), Gold, 19); p.Text(DealTexts.About(C, done.A)); p.Buttons(new Act(T("ok"), () => CloseFind(true), On: true)); p.End(); return;
        }
        p.Title(m.Seat < 0 ? T("moot") : T("moot.at", SystemName(v.Seed, m.Seat)), Gold); if (_hallDone is { Kind: EventKind.MootOpened }) p.Text(T("moot.opened", SystemName(v.Seed, m.Seat)), size: 16); else if (tall) p.Note(T("moot.text"));
        Hall(p, v, high, true); if (tall && m.Stage != MootStage.Calling) p.Note(T("moot.each")); p.Line(); p.Text(Status(v), size: 17);
        var close = new Act(T("find.later"), () => CloseFind(true)); var see = new Act(T("moot.see"), () => { CloseFind(false); SeeMoot(); }, Icon: "enter");
        if (m.Stage == MootStage.Voting)
        {
            p.Text(DealTexts.About(C, m.Motion), Gold, 16); p.Bar(T("moot.for") + " " + m.For, T("moot.against") + " " + m.Against, m.For / (double)Math.Max(1, m.For + m.Against), Good); p.Note(T("moot.days", m.DaysLeft));
            if (lives && m.Pledged[v.Human]) p.Note(T(m.Chair == v.Human ? "moot.mine" : "moot.pledged"));
            else if (lives)
            {
                Act Ballot(string text, int vote, string icon) { var a = Try(T(text), CommandKind.Vote, vote, icon: icon) with { On = m.Votes[v.Human] == vote }; return away ? a with { Enabled = false, Tip = T("locked") } : a; }
                p.Buttons(Ballot("moot.yes", 1, "peace"), Ballot("moot.no", 2, "close"), Ballot("moot.nothing", 0, "pause")); if (tall) p.Note(T("moot.buy"));
            }
        }
        else if (m.Stage == MootStage.Calling && m.Choices.Length > 0) Choose(p, v, tall, away);
        bool busy = m.Stage == MootStage.Voting || m.Choices.Length > 0; if (!busy) { p.Line(); Laws(p, v); } else if (m.Laws.Length > 0) Laws(p, v, true); p.Buttons(close, see); p.End();
    }

    /// <summary>What the player could put to the vote.</summary>
    private void Choose(Page p, Snapshot v, bool tall, bool away)
    {
        var all = v.Moot.Choices; if (_motion < 0) { var best = all.Where(c => c.No == Refusal.None).OrderByDescending(c => c.For - c.Against).FirstOrDefault(); if (best is null) { p.Note(T("no.Propose.Busy")); return; } _motion = best.Motion; _aimAt = best.Target; }
        string? No(MotionView c) => c.No == Refusal.None ? null : c.No == Refusal.Full ? T("no.Propose.Full", C.Rules.LawRoom) : T("no.Propose." + c.No);
        p.Buttons([.. all.GroupBy(c => c.Motion).Select(g => { var c = g.FirstOrDefault(x => x.No == Refusal.None) ?? g.First(); return new Act(T("motion." + (Motion)g.Key), () => { _motion = g.Key; _aimAt = c.Target; WriteTexts(); }, c.No == Refusal.None, _motion == g.Key, No(c) ?? DealTexts.About(C, g.Key)); })]);
        if (_motion == (int)Motion.Sanction) p.Buttons([.. all.Where(c => c.Motion == _motion).Select(c => new Act(T("moot.aim", Empire(v, c.Target)), () => { _aimAt = c.Target; WriteTexts(); }, c.No == Refusal.None, _aimAt == c.Target, No(c)))]);
        if (all.FirstOrDefault(c => c.Motion == _motion && c.Target == _aimAt) is not { } now) { _motion = -1; return; }
        p.Text(DealTexts.About(C, _motion), Gold, 16); p.Text(T("moot.forecast", now.For, now.Against), now.For > now.Against ? Good : Bad); var move = Try(T("moot.move"), CommandKind.Propose, _motion, _aimAt, icon: "moot") with { On = true }; p.Buttons(away ? move with { Enabled = false, Tip = T("locked") } : move);
    }
}
