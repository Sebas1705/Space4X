using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>A war begins with a question: what is it for? And what wars have left can be read on the pages.</summary>
public partial class Main
{
    private int _warWith = -1; private static readonly string[] AimLooks = ["ware_system", "ware_ore", "ware_truce"];

    private void OpenWar(int with) { ClearCard(); _warWith = with; _findPage.Arrive(); _find.Visible = true; WriteFind(); _findPage.React(Looks.Of(with)); }

    /// <summary>Opens the question. It is off when no war can be declared at all, and says why.</summary>
    private Act WarButton(int id)
    {
        var all = C.Aims.Select(a => Declare(id, a.Id, T("war"))).ToArray(); var any = all.FirstOrDefault(a => a.Enabled) ?? all[(int)Sim.Aim.Tribute];
        return any with { Do = () => OpenWar(id), Icon = "war" };
    }

    private Act Declare(int id, Sim.Aim aim, string text) => Try(text, CommandKind.DeclareWar, id, (int)aim, icon: "war", c: aim == Sim.Aim.Border ? _shown!.Empires[id].Want.First : 0);

    private void WriteWar()
    {
        var v = _shown!; var p = _findPage; int id = _warWith; var e = v.Empires[id]; if (v.Me is not { Alive: true } me || !e.Alive || me.Enemies.Contains(id)) { CloseFind(true); return; }
        p.Begin(); p.Hero(Emblem(v, id), Empire(v, id), T("aim.ask"), Looks.Of(id).Lightened(.2f), 54, 20);
        if (e.Pacts.Length > 0) p.Text(T("war.defended", string.Join(", ", e.Pacts.Select(x => Empire(v, x.With)))), Bad);
        if (me.Treaties.FirstOrDefault(t => t.With == id) is { } t) p.Text(T("aim.break", WarTexts.Years(t.DaysLeft)), Bad);
        p.Cards(id, [.. C.Aims.Select(a => (AimLooks[(int)a.Id], T("aim." + a.Id), WarTexts.About(C, a.Id, v.Seed, e.Want.Systems), new[] { Declare(id, a.Id, T("war")) is var act ? act with { Do = () => { act.Do(); CloseFind(true); } } : act }))]);
        p.Note(T("aim.pick")); p.Buttons(new Act(T("aim.not"), () => CloseFind(true))); p.End();
    }

    /// <summary>How near each side is to what it wants.</summary>
    private void WarPart(Page p, Snapshot v, EmpireView e, WarView mine, WarView theirs)
    {
        foreach (var (w, key, ink) in new[] { (mine, "war.mine", Good), (theirs, "war.theirs", Bad) })
        {
            if (w.Aim is null) { if (w == theirs) p.Note(T(key, WarTexts.Aim(w))); continue; }
            p.Bar(T(key, WarTexts.Aim(w)), T("war.taken", w.Has, w.Needs), w.Has / (double)System.Math.Max(1, w.Needs), ink); if (w.Named.Length > 0) p.Note(WarTexts.Names(v.Seed, w.Named));
        }
    }

    private Act Yield(EmpireView e)
    {
        int id = e.Id; bool sure = _askYield == id; var act = Try(T(sure ? "peace.yield.sure" : "peace.yield"), CommandKind.OfferPeace, id, 1, T("peace.yield.tip"));
        return sure ? act with { On = true, Do = () => { _askYield = -1; Order(CommandKind.OfferPeace, id, 1); } } : act with { Do = () => { _askYield = id; WriteTexts(); } };
    }

    private void TreatyPart(Page p, Snapshot v, EmpireView e)
    {
        if (v.Me?.Treaties.FirstOrDefault(t => t.With == e.Id) is not { } t) return;
        p.Text(T("treaty", Empire(v, e.Id), WarTexts.Years(t.DaysLeft)), Skin.Gold); p.Note(WarTexts.Terms(C, t)); if (t.Systems.Length > 0) p.Note(T("treaty.lands", WarTexts.Names(v.Seed, t.Systems)));
    }

    /// <summary>What wars have left in a system: ruins, wrecks and a signature.</summary>
    private void WarHere(Page p, Snapshot v, int id, SystemView s)
    {
        if (s.Scar > 0 && s.Colonies > 0) { p.Bar(T("scar"), s.Scar + " %", s.Scar / 100.0, Bad); if (s.ScarCost > 0) p.Note(T("scar.text", s.ScarCost)); }
        if (s.SignedBy >= 0) p.Note(s.Owner == v.Human ? T("signed.mine", Empire(v, s.SignedBy), WarTexts.Years(s.SignedDays)) : s.SignedBy == v.Human ? T("signed.away", Empire(v, s.Owner), WarTexts.Years(s.SignedDays)) : T("signed.other", Empire(v, s.Owner), Empire(v, s.SignedBy)));
        if (s.Wrecks > 0) { int year = s.WreckDay / SimHost.Year + 1; p.Note(s.Wrecks == 1 ? T("wrecks.one", 1, year) : T("wrecks", s.Wrecks, year)); p.Buttons(new Act(T("look"), () => _map.VisitGraves(id), Icon: "enter")); }
    }

    private string WarText(Snapshot v, WorldEvent e)
    {
        if (e.Kind == EventKind.WarDeclared) return T("al.WarDeclared." + System.Math.Max(0, e.B), Empire(v, e.Empire), v.Empires[e.Empire].Wars.FirstOrDefault(w => w.With == v.Human) is { Named.Length: > 0 } w ? WarTexts.Names(v.Seed, w.Named) : T("aim.Border").ToLowerInvariant());
        int other = e.Empire == v.Human ? e.A : e.Empire; string head = T(e.B < 0 ? "al.even" : e.Empire == v.Human ? "al.won" : "al.lost", Empire(v, other)); if (v.Me?.Treaties.FirstOrDefault(t => t.With == other) is not { } t) return head;
        return head + " " + WarTexts.Terms(C, t) + (t.Systems.Length > 0 ? "\n" + T("treaty.lands", WarTexts.Names(v.Seed, t.Systems)) : "");
    }
}
