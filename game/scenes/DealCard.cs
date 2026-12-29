using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;
using Side = Space4X.Sim.Side;

namespace Space4X.Game;

/// <summary>Bargaining: the scales between the player and another empire.</summary>
public partial class Main
{
    private int _deal = -1; private bool _drafting; private Side _give, _ask; private TableView? _table; private WorldEvent? _dealDone; private static readonly Color Gold = new("ffd27a");

    /// <param name="draft">False to look first at what the other has proposed, if there is something.</param>
    private void OpenDeal(int with, bool draft = false, Side give = default, Side ask = default)
    {
        if (_shown is not { Me.Alive: true } v || with < 0 || with >= v.Empires.Length || !v.Empires[with].Alive) { _host.Resume(); return; }
        ClearCard(); _deal = with; _drafting = draft || !v.Offers.Any(o => o.With == with && !o.Mine); _findPage.Arrive(); _find.Visible = true; Lay(give, ask); WriteFind();
    }

    private void Lay(Side give, Side ask) { _give = give; _ask = ask; _host.Lay(_deal, give, ask); _sinceText = 1; }
    private void ShowBargained(WorldEvent e) { _dealDone = e; WriteFind(); _findPage.React(e.Kind == EventKind.BargainStruck ? Good : Bad); }

    /// <summary>What an empire thinks of the player, as a bar.</summary>
    private static void Regarded(Page p, EmpireView e) => p.Bar(T("regard"), T("regard." + DealTexts.Mood(e.Regard)), (e.Regard + 100) / 200.0, e.Regard <= -12 ? Bad : e.Regard < 12 ? Calm : Good);

    private static string IconOf(Ware w) => w switch { Ware.Power => "power", Ware.Ore => "ore", Ware.Food => "food", Ware.Lesson => "Research", Ware.System => "System", Ware.Truce => "pause", Ware.Pact => "pact", Ware.Peace => "peace", Ware.War => "war", _ => "moot" };

    private WareTable.Half Half(Snapshot v, TableView t, bool mine)
    {
        var all = mine ? t.Mine : t.Theirs; var now = mine ? _give : _ask; var other = mine ? _ask : _give; bool late = t.Wait > 0;
        void Put(Side s) { if (mine) Lay(s, _ask); else Lay(_give, s); WriteTexts(); }
        string Kind(Ware w) => w is Ware.Power or Ware.Ore or Ware.Food ? T("res." + ((int)w - 1)) : T("kind.ware." + w);
        var kinds = all.Select(s => s.Ware).Distinct().Select(w =>
        {
            bool on = now.Ware == w, clash = w == other.Ware && w is not (Ware.Lesson or Ware.System) || new Side(w).Mutual && other.Mutual; var first = all.First(s => s.Ware == w); int most = first.N;
            return new Act(Kind(w), () => Put(on ? default : first.IsStock ? first with { N = Math.Clamp(most / 10 >= 100 ? most / 100 * 10 : most / 10, 1, most) } : first), !clash || on, on, clash && !on ? T("no.OfferBargain.BadTarget") : Kind(w), IconOf(w), Short: !on);
        }).ToArray();
        var which = now.IsStock || now.Mutual || now.Ware == Ware.Nothing ? [] : all.Where(s => s.Ware == now.Ware).Take(12).Select(s => new Act(Upper(DealTexts.Name(v, s)), () => Put(s), true, s == now)).ToArray();
        int top = now.IsStock ? all.FirstOrDefault(s => s.Ware == now.Ware).N : 0;
        return new(T(mine ? "deal.give" : "deal.ask"), kinds, which, now.Ware == Ware.Nothing ? kinds.Length == 0 ? T("deal.nothing") : "" : DealTexts.Tip(now), Math.Clamp(now.N, 1, Math.Max(1, top)), top, n => { if (mine) Lay(_give with { N = n }, _ask); else Lay(_give, _ask with { N = n }); });
    }
    private static string Upper(string s) => s.Length == 0 ? s : char.ToUpper(s[0], System.Globalization.CultureInfo.InvariantCulture) + s[1..];

    private float Much(int empire, Side s) => s.IsStock ? s.N * 1000f / Math.Max(1, _shown!.Empires[empire].Storage) : 1;
    private void Scales(Page p, Snapshot v, Side give, Side ask, float lean, int height) => p.Balance((C.Species[v.Me!.Species].Id, v.Human), (C.Species[v.Empires[_deal].Species].Id, _deal), give, ask, lean, (Much(v.Human, give), Much(_deal, ask)), height, _dealDone is { } done ? done.Kind == EventKind.BargainStruck ? (Feeling.Glad, Feeling.Glad) : (Feeling.Sad, Feeling.Angry) : (Feeling.Calm, give.Ware == Ware.Nothing && ask.Ware == Ware.Nothing || !_drafting ? Feelings.Of(v.Empires[_deal], v.Human) : Feelings.Before(lean, Feelings.Of(v.Empires[_deal], v.Human))));

    private void WriteDeal()
    {
        var v = _shown!; var p = _findPage; if (v.Me is not { Alive: true } || !v.Empires[_deal].Alive) { CloseFind(false); return; }
        bool tall = Size.Y >= 760, away = Has(Duties.Diplomacy); int high = Size.Y >= 1000 ? 330 : tall ? 260 : 168; var e = v.Empires[_deal]; string who = Empire(v, _deal); p.Begin(); p.Title(T("deal.with", who), Gold); if (_dealDone is null && e.Temper != Temper.None) p.Note($"{TemperTexts.Name(e.Temper)}. {T($"temper.{e.Temper}.text")}");
        if (_dealDone is { } done)
        {
            bool yes = done.Kind == EventKind.BargainStruck; var deal = v.Deals.LastOrDefault(); var (give, ask) = yes && deal.To == _deal ? (deal.Give, deal.Ask) : (_give, _ask); Scales(p, v, give, ask, yes ? 0 : -.8f, high);
            p.Text(yes ? T("deal.done") : T("deal.refused", who), yes ? Good : Bad, 19); if (yes) p.Text(T("deal.done.text", DealTexts.Name(v, give), DealTexts.Name(v, ask)), size: 16); Regarded(p, e);
            p.Buttons(yes ? [new Act(T("ok"), () => CloseFind(true), On: true)] : [new Act(T("deal.again"), () => { _dealDone = null; Lay(_give, _ask); WriteTexts(); }, On: true), new Act(T("find.later"), () => CloseFind(true))]); p.End(); return;
        }
        Regarded(p, e); if (tall) p.Note(T("regard.tip"));
        if (!_drafting)
        {
            if (v.Offers.FirstOrDefault(o => o.With == _deal && !o.Mine) is not { } offer) { _drafting = true; WriteDeal(); return; }
            Scales(p, v, offer.Ask, offer.Give, Math.Clamp((100 - offer.Advice) / 70f, -1, 1), high); if (TemperTexts.Say(e, TemperTexts.Moment.Deal, v.Day) is { Length: > 0 } words) p.Text(words, Skin.Title); p.Text(T("deal.asks", who, DealTexts.Name(v, offer.Give), DealTexts.Name(v, offer.Ask)), size: 18);
            if (offer.Give.Ware != Ware.Nothing) p.Note(DealTexts.Tip(offer.Give)); if (offer.Ask.Ware != Ware.Nothing && offer.Ask.Ware != offer.Give.Ware && !(offer.Ask.IsStock && offer.Give.IsStock)) p.Note(DealTexts.Tip(offer.Ask));
            if (offer.No != Refusal.None) p.Text(T("deal.void", Lower(T("no.OfferBargain." + offer.No))), Bad); else p.Text(T(offer.Advice >= 100 ? "deal.advice.yes" : offer.Advice >= 75 ? "deal.advice.even" : "deal.advice.no"), offer.Advice >= 100 ? Good : offer.Advice >= 75 ? Warm : Bad);
            p.Note(T("deal.left", offer.DaysLeft)); int from = _deal; Act Answer(string text, int yes, string icon) { var a = Try(text, CommandKind.AnswerBargain, from, yes, icon: icon); return away ? a with { Enabled = false, Tip = T("locked") } : a with { Do = () => { Order(CommandKind.AnswerBargain, from, yes); CloseFind(true); if (yes == 1) Say(T("deal.done")); } }; }
            p.Buttons(Answer(T("deal.accept"), 1, "pact") with { On = offer.Advice >= 100 }, Answer(T("deal.refuse"), 0, "close"), new Act(T("deal.other"), () => { _drafting = true; Lay(offer.Ask, offer.Give); WriteTexts(); }, Icon: "deal"), new Act(T("find.later"), () => CloseFind(true))); p.End(); return;
        }
        if (v.Table is { } fresh && fresh.With == _deal && fresh.Give == _give && fresh.Ask == _ask) _table = fresh; bool known = _table is { } old && old.With == _deal && old.Give == _give && old.Ask == _ask; if (_table is not { } t || t.With != _deal) { Scales(p, v, _give, _ask, 0, high); p.End(); return; }
        bool empty = _give.Ware == Ware.Nothing && _ask.Ware == Ware.Nothing, bad = !empty && t.No != Refusal.None && known; Scales(p, v, _give, _ask, empty ? 0 : Math.Clamp((t.Weigh - 100) / 70f, -1, 1), high); string verdict = DealTexts.Verdict(t);
        if (t.Wait > 0) p.Text(T("deal.wait", t.Wait), Warm, 17); else if (bad) p.Text(T("no.OfferBargain." + t.No), Bad, 17); else p.Text(T(verdict), empty ? null : t.Weigh >= 100 ? Good : t.Weigh >= 75 ? Warm : Bad, 17);
        p.Wares(Half(v, t, true), Half(v, t, false)); bool stock = _give.IsStock || _ask.IsStock, both = _give.Ware != Ware.Nothing && _ask.Ware != Ware.Nothing; int with = _deal;
        var send = new Act(T("deal.send"), () => { _host.Offer(with, _give, _ask); _diary.Order(v.Day / SimHost.Year); _given = new(CommandKind.OfferBargain, v.Human, with); }, !empty && known && t.No == Refusal.None && !away, t.Weigh >= 100, away ? T("locked") : T("deal.tip"), "deal");
        var fair = new Act(T("deal.fair"), () => { if (_give.IsStock) Lay(_give with { N = t.Fair }, _ask); else Lay(_give, _ask with { N = t.Fair }); WriteTexts(); }, t.Fair > 0, Tip: T(t.Fair > 0 ? "deal.fair.tip" : "deal.fair.no"), Icon: "find");
        p.Buttons([send, .. stock && both ? new[] { fair } : [], new Act(T("find.later"), () => CloseFind(true))]); p.End();
    }
    private static string Lower(string s) => s.Length == 0 ? s : char.ToLower(s[0], System.Globalization.CultureInfo.InvariantCulture) + s[1..];
}
