using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>The people who run the empire: who would take a chair, two who quarrel, and the table with everybody at it.</summary>
public partial class Main
{
    private int _seat = -1; private bool _quarrel; private static readonly Color[] CreedInk = [new("ff9a7a"), new("ffd27a"), new("8fd0ff"), new("8fe39a")]; private static readonly string[] CreedIcons = ["war", "peace", "enter", "food"];
    private static readonly Duties[][] Work = [[Duties.Colonies], [Duties.Survey, Duties.Expand], [Duties.Research, Duties.Finds], [Duties.Diplomacy, Duties.Regions], [Duties.Shipyards, Duties.Fleets]];

    private void ClearCard() { _leave = -1; _dweller = -1; _dwellerDone = null; _meeting = -1; _warWith = -1; _swarm = false; _swarmDone = null; _findAt = _regionAt = -1; _findDone = _regionDone = null; _seat = -1; _quarrel = false; if (_deal >= 0) _host.Lay(-1, default, default); _deal = -1; _dealDone = null; _table = null; _give = _ask = default; _hall = false; _hallDone = null; _motion = _aimAt = -1; }
    private PersonView? Sitting(int seat) => _shown?.Me?.Council.People.FirstOrDefault(p => p.Seat == seat);

    private void OpenSeat(int seat) { if (_shown?.Me?.Council.Hopefuls.Any(p => p.Seat == seat) != true) { _host.Resume(); return; } ClearCard(); _seat = seat; _findPage.Arrive(); _find.Visible = true; WriteFind(); }
    private void OpenQuarrel() { if (_shown?.Me is not { Council.A: >= 0 }) { _host.Resume(); return; } ClearCard(); _quarrel = true; _findPage.Arrive(); _find.Visible = true; WriteFind(); }

    /// <summary>Everything that matters about somebody, in lines.</summary>
    private (string, Color)[] Traits(PersonView p, bool words) => [.. new (string, Color)?[]
    {
        (T("person.age", T("being." + C.Species[p.Species].Id), p.Age), Skin.Mute), (Stars(p.Skill), Warm), (PersonTexts.Gives(p), Good), p.Fault is null ? null : (PersonTexts.Costs(p), Bad),
        (T("creed." + p.Creed), CreedInk[(int)p.Creed]), (PersonTexts.Likes(C, p.Creed) + " " + PersonTexts.Hates(C, p.Creed), Skin.Mute), words ? (PersonTexts.Says(p), Skin.Ivory) : null,
    }.Where(x => x is not null).Select(x => x!.Value)];
    private static string Stars(int skill) => new string('★', skill) + new string('☆', World.MaxSkill - skill);

    private void WriteSeat()
    {
        var v = _shown!; var p = _findPage; int seat = _seat; var three = v.Me?.Council.Hopefuls.Where(h => h.Seat == seat).ToArray() ?? []; if (three.Length == 0) { CloseFind(false); return; } // somebody else has decided
        bool tall = Size.Y >= 760; p.Begin(); p.Title(T("seat.choose", PersonTexts.Office(seat)), Skin.Gold); var gone = v.News.LastOrDefault(n => n.Kind == EventKind.PersonLeft && n.Empire == v.Human && n.A == seat && v.Day - n.Day <= C.Rules.SeatDays + 30);
        p.Text(gone.Kind == EventKind.PersonLeft ? PersonTexts.Left(gone.B) : T($"seat.{(Seat)seat}.text"), size: 16); p.Note(T("seat.days", v.Me!.Council.Waits[seat])); p.Line(); bool away = Has(Duties.People);
        p.People(v.Human, tall ? 170 : 104, [.. three.Select((h, i) => (h, PersonTexts.Name(h), Traits(h, tall), new[] { Try(T("seat.take"), CommandKind.Appoint, seat, i) is var a && away ? a with { Enabled = false, Tip = T("locked") } : a with { Do = () => { Order(CommandKind.Appoint, seat, i); CloseFind(true); _audio.Say("voice." + C.Species[h.Species].Id, .3); } } }))]);
        p.Line(); if (_guide && v.Me.Council.Advised[seat] is >= 0 and var best && best < three.Length) p.Note(T("seat.advised", PersonTexts.Name(three[best]))); p.Buttons(new Act(T("find.later"), () => CloseFind(true))); p.End();
    }

    private void WriteQuarrel()
    {
        var v = _shown!; var p = _findPage; if (v.Me is not { Council: { A: >= 0 } t } || Sitting(t.A) is not { } a || Sitting(t.B) is not { } b) { CloseFind(false); return; }
        bool tall = Size.Y >= 760, away = Has(Duties.People); var r = C.Rules; Act Side(string text, int side) { var act = Try(text, CommandKind.TakeSide, side); return away ? act with { Enabled = false, Tip = T("locked") } : act with { Do = () => { Order(CommandKind.TakeSide, side); CloseFind(true); } }; }
        (string, Color)[] Lines(PersonView x) { var boon = C.Creeds[(int)x.Creed].Boon; return [(PersonTexts.Office(x.Seat) + " · " + T("creed." + x.Creed), CreedInk[(int)x.Creed]), (T("person.trust") + ": " + x.Trust, Heat(100 - x.Trust)), (PersonTexts.Gives(x), Good), .. tall ? new[] { (PersonTexts.Says(x), Skin.Ivory) } : [], (T("quarrel.gain", boon.Percent, T("effect." + boon.Effect), r.QuarrelBoon / SimHost.Year, r.QuarrelWon, r.QuarrelLost), Skin.Mute)]; }
        p.Begin(); p.Title(T("quarrel"), Skin.Gold); p.Text(PersonTexts.Matter(a, b), size: 17); p.Note(T("quarrel.days", t.DaysLeft)); p.Line();
        p.People(v.Human, tall ? 200 : 120, (a, PersonTexts.Name(a), Lines(a), [Side(T("quarrel.side", PersonTexts.Name(a)), 0)]), (b, PersonTexts.Name(b), Lines(b), [Side(T("quarrel.side", PersonTexts.Name(b)), 1)]));
        p.Line(); p.Buttons(Side(T("quarrel.neither"), 2), new Act(T("find.later"), () => CloseFind(true))); p.Note(T("quarrel.neither.note", r.QuarrelNeither)); p.End();
    }

    /// <summary>The table: who sits where, how they do, and what each may run without asking.</summary>
    private void AdvisorsPage(Page p, Snapshot v)
    {
        if (v.Me is { Alive: true } ruler) { RulePart(p, v, ruler); PastPart(p, ruler); }
        p.Title(T("council")); p.Note(T("council.text")); if (v.Me is not { } me) return; bool lives = me.Alive;
        Act Switch(Duties d) => new((Has(d) ? "✓ " : "") + T("duty." + d), () => { _host.Delegate(d, !Has(d)); if (d == Duties.Fleets) _map.Chosen.Clear(); }, lives, Has(d), Hand: d);
        if (me.Council.A >= 0) p.Buttons(new Act(T("quarrel"), () => OpenQuarrel(), !Has(Duties.People), true, Has(Duties.People) ? T("locked") : null, "warn"));
        for (int s = 0; s < C.Seats.Length; s++)
        {
            int seat = s; p.Line();
            if (Sitting(s) is { } x)
            {
                p.Person(x, v.Human, PersonTexts.Name(x), PersonTexts.Office(s) + " · " + T("person.age", T("being." + C.Species[x.Species].Id), x.Age), Stars(x.Skill) + "  " + PersonTexts.Gives(x) + (x.Fault is null ? "" : "   " + PersonTexts.Costs(x)), T("creed." + x.Creed), CreedInk[(int)x.Creed]);
                p.Bar(T("person.trust"), x.Trust + " %", x.Trust / 100.0, Heat(100 - x.Trust)); p.Note(PersonTexts.Likes(C, x.Creed) + " " + PersonTexts.Hates(C, x.Creed) + " " + (x.Next > 0 ? T("person.next", x.Next) : T("person.best")) + ".");
                if (x.Trust < 15) p.Text(T("person.angry"), Bad); if (x.Old) p.Text(T("person.old"), Warm); var bye = Try(T("person.dismiss"), CommandKind.Dismiss, seat); bool young = v.Can(new(CommandKind.Dismiss, v.Human, seat)) == Refusal.Busy;
                p.Buttons([.. Work[s].Select(Switch), bye with { Enabled = bye.Enabled && !Has(Duties.People), Tip = Has(Duties.People) ? T("locked") : young ? T("person.dismiss.new") : T("person.dismiss.tip"), Icon = "close" }]);
            }
            else
            {
                bool open = me.Council.Waits[s] >= 0; p.Text(PersonTexts.Office(s) + (open ? " · " + T("seat.empty") : ""), Skin.Gold, 17); if (!open && v.Day < C.Seats[s].Opens) p.Note(T("seat.opens", C.Seats[s].Opens / SimHost.Year + 1));
                p.Buttons([.. open ? new[] { new Act(T("seat.see"), () => OpenSeat(seat), !Has(Duties.People), true, Has(Duties.People) ? T("locked") : null, "Advisors") } : [], .. Work[s].Select(Switch)]);
            }
        }
        p.Line(); p.Buttons(Switch(Duties.People)); p.Note(T("advisors")); p.Buttons(new Act((_host.AutoPause ? "✓ " : "") + T("autopause"), () => { _host.AutoPause = !_host.AutoPause; WriteTexts(); }, On: _host.AutoPause));
        if (me.Boons.Length > 0) { p.Line(); p.Text(T("boons"), Skin.Gold, 17); foreach (var b in me.Boons) p.Note(T(b.DaysLeft > 0 ? "out.for" : "out.ever", (b.Percent > 0 ? "+" : "") + b.Percent, T("effect." + b.Effect), (b.DaysLeft + SimHost.Year - 1) / SimHost.Year)); }
    }
}
