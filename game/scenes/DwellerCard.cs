using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>Who lives among the stars without an empire: what they are like, and everything that can be done with them.</summary>
public partial class Main
{
    private int _dweller = -1; private WorldEvent? _dwellerDone;
    public static Color Ink(DwellerKind k) => k switch { DwellerKind.Folk => new("8fe6c4"), DwellerKind.Raiders => new("ff9468"), _ => new("d9c2ff") };
    public static string Badge(DwellerKind k) => k switch { DwellerKind.Folk => "folk", DwellerKind.Raiders => "raid", _ => "guardian" };
    private string LookOf(DwellerView d) => DwellerTexts.Kind(d) == DwellerKind.Raiders ? "lair" : C.Dwellers[d.Def].Id;

    private void OpenDweller(int which, WorldEvent? done = null)
    {
        if (_shown is not { } v || which < 0 || which >= v.Dwellers.Length || !v.Dwellers[which].Known && done is null) { _host.Resume(); return; }
        ClearCard(); _dweller = which; _dwellerDone = done; _host.Focus(v.Dwellers[which].System); _findPage.Arrive(); _find.Visible = true; WriteFind(); if (done is not null) _findPage.React(done.Value.Kind is EventKind.RaidSent or EventKind.RaidSold or EventKind.FolkTaken or EventKind.GuardianBroken ? Bad : Ink(DwellerTexts.Kind(v.Dwellers[which])));
    }

    private void SeeDweller(int system) { _map.Selected = system; _host.Focus(system); SetTab(Tab.System); _map.VisitDweller(system); WriteTexts(); }

    private Act Deal(int which, Approach a, int whom = 0)
    {
        var v = _shown!; var c = new Command(CommandKind.Approach, v.Human, which, (int)a, whom); var no = v.Can(c); bool away = Has(Duties.Diplomacy);
        return new(a == Approach.Hire ? T("dw.Hire", Empire(v, whom)) : T("dw." + a), () => Give(c), no == Refusal.None && !away, On: Advised(which) == c, Tip: away ? T("locked") : no == Refusal.None ? null : Why(c, no), Icon: a switch { Approach.Gift => "folk", Approach.Teach or Approach.Listen => "insight", Approach.Welcome => "claim", Approach.Pay => "ore", Approach.Hire or Approach.Defy => "war", _ => "peace" }, Order: c);
    }

    private string WhyDweller(Command c, Refusal r) => ((Approach)c.B, r) switch
    {
        (_, Refusal.NoFunds) => T("no.NoFunds"), (Approach.Gift, Refusal.Busy) => T("no.dw.rest", _shown!.Dwellers[c.A].Rest), (Approach.Teach or Approach.Listen, Refusal.Busy) => T("no.dw.busy"), (_, Refusal.Full) => T("no.dw.full"), (Approach.Welcome, Refusal.OutOfReach) => T("no.dw.border"), (Approach.Welcome, _) => T("no.dw.friend"),
        (Approach.Pay, _) => T("no.dw.safe"), (Approach.Hire, Refusal.Busy) => T("no.dw.out"), (Approach.Hire, _) => T("no.dw.hire"), _ => T("no.dw.friend"),
    };

    private void WriteDweller()
    {
        var v = _shown!; var p = _findPage; int which = _dweller; var d = v.Dwellers[which]; var def = C.Dwellers[d.Def]; var rules = C.Rules; string name = DwellerTexts.Name(d), place = SystemNameOf(d.System); var ink = Ink(def.Kind); bool low = Size.Y < 760; if (_dwellerDone is { } e) { WriteDwellerDone(e, d, def, name, place, ink); return; }
        if (d.Stage != Dwelling.Free || v.Me is not { Alive: true } me) { CloseFind(true); return; }
        p.Begin(); if (!low) p.Model(LookOf(d), Size.Y >= 1000 ? 230 : 150); p.Title(name, ink); p.Note($"{T("dw." + def.Kind)} · {place}"); p.Text(T($"dw.{def.Id}.text"), size: low ? 15 : 16);
        int percent = me.Navy <= 0 ? 999 : (int)Math.Min(999, d.Worth * 10 / me.Navy); string strong = percent >= 999 ? "> 999 %" : percent + " %";
        switch (def.Kind)
        {
            case DwellerKind.Folk:
                p.Text(T("dw.likes." + def.Likes, rules.RegionGuard), Skin.Title); p.Note(T("dw.gives", def.Percent, T("effect." + def.Effect)) + " " + (d.Friend == v.Human ? T("dw.friend.me") : d.Friend >= 0 ? T("dw.friend.other", Empire(v, d.Friend)) : T("dw.friend.none", rules.FolkFriend)));
                p.Bar(T("dw.trust"), d.Trust + " %", d.Trust / 100.0, d.Trust >= rules.FolkFriend ? Good : Warm); if (d.Rival >= 0) p.Bar(T("dw.trust.rival", Empire(v, d.Rival)), d.RivalTrust + " %", d.RivalTrust / 100.0, Looks.Of(d.Rival)); break;
            case DwellerKind.Raiders:
                p.Text(T("dw.raid.how"), Skin.Title); p.Note(T("dw.takes", T("effect." + def.Takes), rules.RaidTake) + (d.Safe > 0 ? " " + T("dw.safe", d.Safe) : "") + (d.Hired >= 0 ? " " + T("dw.hired", Empire(v, d.Hired)) : "")); p.Bar(T("dw.strength"), strong, percent / 100.0, percent > 80 ? Bad : percent > 45 ? Warm : Good); break;
            default:
                p.Note(T("dw.place", def.Percent, T("effect." + def.Effect))); p.Bar(T("dw.heard"), $"{d.Heard} / {rules.GuardLessons}", d.Heard / (double)rules.GuardLessons, ink); if (d.Heard >= rules.GuardLessons) p.Text(T("dw.lesson.end"), Good); if (d.Foe || d.Heard == 0) p.Bar(T("dw.strength"), strong, percent / 100.0, percent > 60 ? Bad : Warm); break;
        }
        foreach (var x in me.Projects) if (x.Target == d.System && x.Kind is ProjectKind.Teach or ProjectKind.Listen && x.Target == d.System) p.Bar(T("proj." + x.Kind, x.DaysLeft), "", 1 - x.DaysLeft / (double)Math.Max(1, x.Days), Good);
        if (d.Foe) p.Text(T("dw.foe"), Bad); p.Line(); int K(Approach a) => d.Ore[(int)a] / 1000; int days = v.Terms!.StudyDays, gain = rules.FolkGain;
        if (def.Kind == DwellerKind.Folk && !d.Foe) p.Choices((Deal(which, Approach.Gift), T("dw.Gift.note", K(Approach.Gift), def.Likes == Fondness.Gifts ? gain * 2 : gain)), (Deal(which, Approach.Teach), T("dw.Teach.note", days * 2, def.Likes == Fondness.Lessons ? gain * 2 : gain)), (Deal(which, Approach.Welcome), T("dw.Welcome.note", K(Approach.Welcome), Short(d.People), rules.FolkTrust)));
        else if (def.Kind == DwellerKind.Guardian && !d.Foe) p.Choices((Deal(which, Approach.Listen), T("dw.Listen.note", days * 3, K(Approach.Listen), rules.GuardLessons)), (Deal(which, Approach.Defy), T("dw.Defy.Guardian.note")));
        else if (def.Kind == DwellerKind.Raiders)
        {
            p.Buttons(Deal(which, Approach.Pay)); p.Note(T("dw.Pay.note", K(Approach.Pay), rules.RaidPeace / SimHost.Year)); var rivals = v.Empires.Where(o => o.Alive && o.Id != v.Human && v.Can(new(CommandKind.Approach, v.Human, which, (int)Approach.Hire, o.Id)) != Refusal.BadTarget).Select(o => Deal(which, Approach.Hire, o.Id)).ToArray();
            if (rivals.Length > 0) { p.Text(T("dw.Hire.head"), Colors.White, 16); p.Buttons(rivals); p.Note(T("dw.Hire.note", K(Approach.Hire))); }
        }
        if (d.Foe) { p.Buttons(Deal(which, Approach.Relent)); p.Note(T("dw.Relent.note")); } else if (def.Kind == DwellerKind.Folk) { p.Buttons(Deal(which, Approach.Defy)); p.Note(T("dw.Defy.Folk.note")); }
        p.Line(); p.Buttons(new Act(T("dw.close"), () => CloseFind(true)), new Act(T("dw.see"), () => { CloseFind(false); SeeDweller(d.System); }, Icon: "enter")); p.End();
    }

    /// <summary>What has just happened between them and the player.</summary>
    private void WriteDwellerDone(WorldEvent e, DwellerView d, DwellerDef def, string name, string place, Color ink)
    {
        var v = _shown!; var p = _findPage; var rules = C.Rules; int which = _dweller, tall = Size.Y >= 760 ? 200 : 130; string gives = def.Percent == 0 ? "" : T("effect." + def.Effect); var close = new Act(T("ok"), () => CloseFind(true), On: true); var see = new Act(T("dw.see"), () => { CloseFind(false); SeeDweller(d.System); }, Icon: "enter"); p.Begin(); p.Model(e.Kind == EventKind.RaidSent ? "raider" : LookOf(d), tall);
        switch (e.Kind)
        {
            case EventKind.DwellerMet:
                p.Title(T("dw.met"), ink); p.Text(name, Skin.Title, 19); p.Note($"{T("dw." + def.Kind)} · {place}"); p.Text(T($"dw.{def.Id}.text"), size: 17); p.Note(def.Kind switch { DwellerKind.Folk => T("dw.gives", def.Percent, gives), DwellerKind.Raiders => T("dw.raid.how"), _ => T("dw.place", def.Percent, gives) });
                p.Buttons(new Act(T("dw.open"), () => OpenDweller(which), d.Stage == Dwelling.Free, On: true, Icon: Badge(def.Kind)), see, close with { Text = T("not.now"), On = false }); break;
            case EventKind.GuardianHeard:
                p.Title(name, ink); p.Note(T("dw.lesson", Math.Min(e.B, rules.GuardLessons), rules.GuardLessons)); p.Text(T($"dw.{def.Id}.{Math.Clamp(e.B, 1, 3)}"), size: 17); if (e.B >= rules.GuardLessons) p.Text(T("dw.lesson.end"), Good);
                p.Buttons(e.B < rules.GuardLessons && d.Stage == Dwelling.Free ? [Deal(which, Approach.Listen), see, close] : [see, close]); break;
            case EventKind.RaidSent:
                int days = d.Raid is { } r ? r.DaysLeft + (r.Path.Length > 1 ? r.Path.Length * r.Days - r.Days : 0) : 0; p.Title(T("dw.RaidSent", SystemNameOf(e.B)), ink); p.Text(T("dw.RaidSent.text", name, SystemNameOf(e.B), days, rules.RaidTake, T("effect." + def.Takes)), size: 17); if (d.Raid is { } party && v.Me is { Navy: > 0 } me) p.Note(T("dw.raid.stand", Math.Min(999, party.Worth * 10 / me.Navy)));
                p.Buttons([.. d.Known && d.Raid is { Homeward: false } ? new[] { Deal(which, Approach.Pay) } : [], new Act(T("dw.raid.go"), () => { CloseFind(false); Choose(e.B); _map.Centre(e.B); }, Icon: "enter"), close]); if (d.Known) p.Note(T("dw.Pay.note", d.Ore[(int)Approach.Pay] / 1000, rules.RaidPeace / SimHost.Year)); break;
            case EventKind.RaidSold: p.Title(T("dw.RaidSold"), ink); p.Note(name); p.Text(T("dw.RaidSold.text", Empire(v, e.Empire)), size: 17); p.Buttons(close); break;
            default:
                p.Title(T("dw." + e.Kind, name), ink); p.Note(place); p.Text(T($"dw.{e.Kind}.text"), size: 17); if (e.Kind == EventKind.GuardianBroken) p.Text(T("dw.place.half", def.Percent / 2, gives), Good); p.Buttons(see, close); break;
        }
        p.End();
    }

    /// <summary>Who lives in a system, on its page.</summary>
    private void DwellersHere(Page p, Snapshot v, int id)
    {
        for (int i = 0; i < v.Dwellers.Length; i++)
        {
            var d = v.Dwellers[i]; int which = i; if (d.Raid is { Robbing: true } raid && raid.At == id) { p.Text(T("dw.raid.here"), Bad); if (v.Me is { Navy: > 0 } me) p.Note(T("dw.raid.stand", Math.Min(999, raid.Worth * 10 / me.Navy))); }
            if (d.System != id || !d.Known || d.Stage == Dwelling.Joined || DwellerTexts.Kind(d) != DwellerKind.Guardian && d.Stage != Dwelling.Free) continue; var def = C.Dwellers[d.Def]; var ink = Ink(def.Kind); p.Line();
            if (d.Stage == Dwelling.Broken) { p.Note(T("dw.place.half", def.Percent / 2, T("effect." + def.Effect))); continue; }
            p.Model(LookOf(d), 110); p.Text(DwellerTexts.Name(d), ink, 19); p.Note(T("dw." + def.Kind) + ". " + T(def.Kind == DwellerKind.Guardian && d.Heard >= C.Rules.GuardLessons ? "dw.here.open" : "dw.here")); if (v.Me is not { Alive: true }) continue;
            if (def.Kind == DwellerKind.Folk) p.Bar(T("dw.trust"), d.Trust + " %", d.Trust / 100.0, d.Trust >= C.Rules.FolkFriend ? Good : Warm); if (d.Foe) p.Text(T("dw.foe"), Bad); p.Buttons(new Act(T("dw.open"), () => OpenDweller(which), On: true, Icon: Badge(def.Kind), Order: Advised(which)), new Act(T("dw.see"), () => SeeDweller(id), Icon: "enter"));
        }
    }
}
