using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>The end of the game: the Threshold with its five stages, the question that its maker asks everybody, and the crown.</summary>
public partial class Main
{
    private int _leave = -1; private static readonly Color Way = new("8fd8ff");

    // ---- the Threshold ---------------------------------------------------------------------------------------------------------

    private Act Begin(Snapshot v, EmpireView me, int system) => Try(T("work.begin", Amount(me.Work.Ore)), CommandKind.BeginWork, system, tip: T("work.begin.tip", SystemName(v.Seed, system)), icon: "threshold");
    private void See(int system) { Choose(system); _map.Enter(system); }
    private void SeeAnchor(int system) { Choose(system); _map.VisitAnchor(system); }
    private static string Goods(Res r) => Lower(T("res." + (int)r));

    /// <summary>What a stage asks for, in words.</summary>
    private string Asks(int stage) => (WorkPart)stage switch
    {
        WorkPart.Anchors => T("work.part.1.text", C.Rules.WorkAnchors, C.Rules.AnchorJumps), WorkPart.Opening => T("work.part.4.text", C.Rules.HoldDays / SimHost.Year), _ => T($"work.part.{stage}.text"),
    };

    /// <summary>The ring as it stands, and what the player can do about it.</summary>
    /// <param name="look">In the page of research, away from its star.</param>
    private void WorkBlock(Page p, Snapshot v, EmpireView e, bool look)
    {
        var w = e.Work; int stages = C.Rules.WorkStages; bool mine = e.Id == v.Human, whole = w.Stage >= stages; var gold = Skin.Gold;
        if (w.At < 0)
        {
            p.Text(T("work"), gold, 19); p.Note(T("work.text", C.Rules.HoldDays / SimHost.Year)); int have = e.TechLevels.Sum(), need = C.Rules.WorkTechs;
            if (have < need) { p.Bar(T("work.levels"), T("m.of", have, need), have / (double)need, Calm); p.Note(T("work.need", need, have)); } if (!v.WayKnown) p.Note(T("work.unknown")); else if (have >= need) p.Buttons(Begin(v, e, e.Capital)); return;
        }
        p.Model($"threshold/{(int)Halo.Built(w, stages)}{(w.Open ? "/open" : "")}", 150, e.Id); p.Text(T("work"), gold, 19);
        p.Bar(whole ? T("work.done") : T("work.stage", Math.Min(stages, w.Stage + 1), stages), whole ? "" : w.Percent + " %", (w.Stage + w.Percent / 100.0) / stages, whole ? Good : w.Open ? Way : gold);
        var see = new Act(T("work.see"), () => See(w.At), Icon: "enter"); if (whole) { if (look) p.Buttons(see); return; }
        p.Text(T("work.part." + w.Stage), Colors.White, 17); p.Note(Asks(w.Stage)); if (w.Halt != Halt.None && !(w.Halt == Halt.Anchor && w.Part == WorkPart.Anchors && !w.Paid)) p.Text(T("work.halt." + w.Halt), mine ? Bad : Good);
        if (w.Open) { int years = WorkTexts.Years(w.OpenDays); p.Text(mine ? T("work.open.mine", years) : T("work.open.left", years, Empire(v, e.Id)), mine ? Way : Bad); }
        if (w.Part >= WorkPart.Anchors) { p.Bar(T("work.waits.anchors", w.Anchors.Length, C.Rules.WorkAnchors), "", w.Anchors.Length / (double)C.Rules.WorkAnchors, w.Anchors.Length < C.Rules.WorkAnchors ? Warm : Good); if (w.Anchors.Length > 0) p.Buttons([.. w.Anchors.Select(s => new Act(SystemName(v.Seed, s), () => SeeAnchor(s), Icon: "threshold", Tip: T("work.anchor.label")))]); }
        if (w.Part == WorkPart.Leave || w.Against.Length > 0 && look) Answers(p, v, e, look ? 120 : 0);
        if (!mine)
        {
            if (v.Me is { Alive: true } me)
            {
                if (w.Asks(me.Id)) p.Buttons(new Act(T("leave", Empire(v, e.Id)), () => OpenLeave(e.Id), On: true, Icon: "threshold")); if (w.For.Contains(me.Id)) p.Text(T("work.said", C.Rules.LeaveInsight), Good); if (w.Against.Contains(me.Id)) p.Text(T("work.refused"), Warm);
                if (v.Winner < 0 && !w.Open) p.Text(T("work.close", Empire(v, e.Id), SystemName(v.Seed, w.At)), w.Stage >= stages - 2 ? Bad : null);
            }
            if (look) p.Buttons(see); return;
        }
        if (w.Part != WorkPart.Opening) p.Note(w.Pace > 100 ? T("work.pace", Amount(w.Insight), w.Pace - 100) : T("work.cost", Amount(w.Insight)));
        List<Act> act = [];
        if (w.Part >= WorkPart.Anchors && w.Anchors.Length < C.Rules.WorkAnchors)
        {
            if (w.Best >= 0) act.Add(Try(T("work.anchor", SystemName(v.Seed, w.Best), Amount(w.Anchor)), CommandKind.SetAnchor, w.Best, tip: T("work.anchor.tip"), icon: "threshold")); else p.Text(T("work.anchor.none", C.Rules.AnchorJumps), Bad);
        }
        if (!w.Paid && w.Part != WorkPart.Anchors)
        {
            if (w.AnswerDays == 0) p.Note(w.Price == 0 ? T("work.free") : T("work.unpaid", Amount(w.Price), Goods(w.Kind)));
            if (w.AnswerDays == 0) act.Add(Try(w.Part == WorkPart.Opening ? T("work.open", Amount(w.Price)) : w.Price == 0 ? T("work.raise.free", w.Stage + 1) : T("work.raise", w.Stage + 1, Amount(w.Price), Goods(w.Kind)), CommandKind.RaiseWork, 0, icon: "threshold"));
        }
        else if (w.Paid && !w.Active) { p.Text(T("work.off"), Bad); act.Add(Try(T("work.on"), CommandKind.Research, C.Techs.Length, icon: "threshold")); }
        if (look) act.Add(see); if (act.Count > 0) p.Buttons([.. act]);
    }

    /// <summary>Everybody who was asked, and what they have said.</summary>
    private void Answers(Page p, Snapshot v, EmpireView maker, int height)
    {
        var w = maker.Work; var all = v.Empires.Where(e => e.Alive && e.Id != maker.Id).Take(8).ToArray(); int Says(int e) => w.For.Contains(e) ? World.Yes : w.Against.Contains(e) ? World.No : 0; if (w.AnswerDays > 0) p.Note(T("work.answers", w.AnswerDays));
        if (height > 0) p.Gather([.. all.Select(e => (C.Species[e.Species].Id, e.Id, Says(e.Id), Says(e.Id) != 0, .5f))], -1, 0, height);
        p.Ballots([.. all.Select(e => { int says = Says(e.Id); return ($"{Looks.Mark(e.Id)} {Empire(v, e.Id)}", Looks.Of(e.Id).Lightened(.2f), T(says == World.Yes ? "work.yes" : says == World.No ? "work.no" : "work.silent"), says == World.Yes ? Good : says == World.No ? Bad : Skin.Mute, Array.Empty<Act>()); })]);
    }

    /// <summary>What a system has to do with a Threshold whose ring is elsewhere.</summary>
    private void AnchorHere(Page p, Snapshot v, int id, bool mine)
    {
        foreach (var e in v.Empires) if (e.Work.Anchors.Contains(id)) { p.Line(); p.Model("anchor", 130, e.Id); p.Text(T("work.anchor.label"), Skin.Gold, 19); p.Note(T("work.anchor.is", Empire(v, e.Id))); p.Buttons(new Act(T("work"), () => See(e.Work.At), Icon: "threshold")); }
        if (mine && v.Me is { Alive: true, Work: { At: >= 0, Part: >= WorkPart.Anchors } w } && w.Anchors.Length < C.Rules.WorkAnchors && w.At != id && !w.Anchors.Contains(id) && v.Can(new(CommandKind.SetAnchor, v.Human, id)) is Refusal.None or Refusal.NoFunds) { p.Line(); p.Buttons(Try(T("work.anchor.here", Amount(w.Anchor)), CommandKind.SetAnchor, id, icon: "threshold")); }
    }

    // ---- the question ----------------------------------------------------------------------------------------------------------

    private void OpenLeave(int maker)
    {
        if (_shown is not { Me: { Alive: true } me } v || !v.Empires[maker].Work.Asks(me.Id)) { _host.Resume(); return; }
        ClearCard(); _leave = maker; _findPage.Arrive(); _find.Visible = true; WriteFind();
    }

    private void WriteLeave()
    {
        var v = _shown!; var p = _findPage; var e = v.Empires[_leave]; var w = e.Work; var r = C.Rules; if (v.Me is not { Alive: true } me || !w.Asks(me.Id)) { CloseFind(true); return; }
        string who = Empire(v, e.Id); bool away = Has(Duties.Diplomacy); p.Begin(); p.Model($"threshold/{(int)Halo.Built(w, r.WorkStages)}", Low ? 120 : 190, e.Id); p.Title(T("leave", who), Skin.Gold); p.Note(T("leave.days", w.AnswerDays)); p.Text(T("leave.text", SystemName(v.Seed, w.At), who), size: 17);
        Act Say(int answer, string icon) { var a = Try(T(answer == World.Yes ? "leave.yes" : "leave.no"), CommandKind.GiveLeave, e.Id, answer, icon: icon); return a with { Enabled = a.Enabled && !away, Tip = away ? T("locked") : a.Tip, Do = () => { a.Do(); CloseFind(true); } }; }
        p.Choices((Say(World.Yes, "peace"), T("leave.yes.note", r.LeaveInsight, r.LeavePace)), (Say(World.No, "war"), T("leave.no.note")));
        if (v.Empires.Count(x => x.Alive) > 2) { p.Line(); p.Text(T("leave.others"), Colors.White, 16); Answers(p, v, e, Low ? 0 : 120); }
        p.Buttons(new Act(T("leave.later"), () => CloseFind(true), Tip: T("leave.later.tip")), new Act(T("work.see"), () => { CloseFind(false); See(w.At); }, Icon: "enter")); p.End();
    }

    // ---- the crown -------------------------------------------------------------------------------------------------------------

    /// <summary>How long somebody has worn the crown, and how long is left.</summary>
    private void Crown(Page p, Snapshot v, EmpireView e, bool model)
    {
        if (e.Reign <= 0 || v.Winner >= 0) return; int days = C.Rules.HoldDays, left = WorkTexts.Years(days - e.Reign); bool mine = e.Id == v.Human;
        if (model) p.Model("crown", 130, e.Id); p.Bar(T("crown"), T("crown.label", left), e.Reign / (double)days, Skin.Gold); p.Text(mine ? T("crown.mine", C.Rules.DominationPercent, left) : T("crown.theirs", left), mine ? Good : Bad); if (v.Swarm is { Stage: SwarmStage.Awake }) p.Note(T("crown.still"));
    }

    /// <summary>The text of an alert about the end of the game.</summary>
    private string EndText(Snapshot v, WorldEvent e) => T("al." + e.Kind + (e.Empire == v.Human && (e.Kind is EventKind.WayOpening or EventKind.CrownTaken) ? ".me" : ""), Empire(v, e.Empire), e.A >= 0 ? SystemName(v.Seed, e.A) : "", e.B, C.Rules.WorkStages, C.Rules.HoldDays / SimHost.Year, v.Empires[e.Empire].Systems * 100 / v.Systems.Length, C.Rules.DominationPercent);
}
