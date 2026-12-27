using Space4X.Sim;

namespace Space4X.Ai;

/// <summary>
/// What bargains and laws are worth to an empire, in thousandths of ore. Everything it looks at is public, so a player sees the same numbers that a bot decides by,
/// and a bot can guess what a player would like.
/// </summary>
public sealed class Haggle
{
    private const long Never = 1_000_000_000_000; private const int Horizon = 60; // months that a law or a treaty is looked at
    private readonly World _w; private readonly long[] _navy; private readonly Appraisal?[] _plans; private readonly Func<int, Style> _style;

    /// <param name="style">How each empire plays; a player is taken for an ordinary bot.</param>
    public Haggle(World w, Func<int, Style>? style = null)
    {
        _w = w; _style = style ?? (_ => new Style()); _navy = new long[w.Empires.Count]; _plans = new Appraisal?[w.Empires.Count];
        foreach (var f in w.Fleets) _navy[f.Owner] += w.FleetValue(f);
    }

    private Nature Its(int e) => Nature.Of(_w, e);
    private Appraisal Plan(int e) => _plans[e] ??= new Appraisal(_w, e, _style(e));

    /// <summary>What <paramref name="who"/> gains when <paramref name="other"/> hands it this.</summary>
    public long Gain(int who, int other, Side s) => s.Ware switch
    {
        Ware.Nothing => 0,
        Ware.Power or Ware.Ore or Ware.Food => Stock(who, s.Res, s.N * 1000L),
        Ware.Lesson => _w.TechCost(who, s.N) * 14 / 10,
        Ware.System => 220_000 + 250_000L * _w.Systems[s.N].Planets.Count(p => _w.Planets[p].Habitability >= _w.MinHabitability(who)),
        Ware.War => Math.Min(_navy[other], _navy[s.N]) / 2 + 100_000,
        Ware.Vote => Ballot(who, other, s.N == 1),
        _ => Tie(who, other, s.Ware),
    };

    /// <summary>What <paramref name="who"/> loses by handing this to <paramref name="other"/>. It can be less than nothing: then it would do so for its own good.</summary>
    public long Cost(int who, int other, Side s) => s.Ware switch
    {
        Ware.Nothing => 0,
        Ware.Power or Ware.Ore or Ware.Food => -Stock(who, s.Res, -s.N * 1000L),
        // A lesson costs nothing but the lead: more for a rival, and most when it brings the other close to the end.
        Ware.Lesson => _w.TechCost(other, s.N) * 14 / 10 * (Near(other) ? 140 : _w.Allied(who, other) ? 25 : 45) / 100,
        Ware.System => 330_000 + 350_000L * _w.Systems[s.N].Planets.Count(p => _w.Planets[p].Habitability >= _w.MinHabitability(who)),
        Ware.War => _style(who).Peaceful || Its(who).Gentle || _w.Allied(who, s.N) || _navy[who] * 10 < _navy[s.N] * 7 ? Never : 200_000 + _navy[s.N] / 4 - _w.Regard(who, s.N) * 2_000L + Its(who).Margin * 4_000L,
        Ware.Vote => _w.Moot.Motion < 0 ? 0 : _w.Moot.Target == who && s.N == 1 ? Never : Math.Max(15_000, -Stand(who, _w.Moot.Motion, _w.Moot.Target) * (s.N == 1 ? 1 : -1)),
        _ => -Tie(who, other, s.Ware),
    };

    /// <summary>An empire that is about to win with its Threshold.</summary>
    private bool Near(int e) => _w.TechLevels(e) >= _w.Content.Rules.WorkTechs - 3;

    /// <summary>More or less of a resource. What is short is dear, what does not fit is worth nothing.</summary>
    private long Stock(int who, Res r, long n)
    {
        if (r == Res.Food && _w.EatsOre(_w.Empires[who].Species)) return n > 0 ? 0 : n / 10;
        var e = _w.Empires[who]; long room = _w.Storage(who), have = Math.Min(e.Stock[(int)r], room), then = Math.Clamp(have + n, 0, room);
        long worth = Filled(then, room) - Filled(have, room); if (e.Income[(int)r] < 0) worth += (then - have) * 40 / 100; return r == Res.Food ? worth * 7 / 10 : worth;
    }

    /// <summary>What a store is worth when it is filled up to here: the first units are dear, the last ones cheap. More is never worth less.</summary>
    private static long Filled(long n, long room) => (Math.Min(n, room * 15 / 100) * 130 + Part(n, room, 15, 40) * 100 + Part(n, room, 40, 75) * 80 + Part(n, room, 75, 100) * 45) / 100;
    private static long Part(long n, long room, int from, int to) => Math.Clamp(n - room * from / 100, 0, room * to / 100 - room * from / 100);

    /// <summary>What an empire that fears another would give to be left alone.</summary>
    private long Fear(int who, int other) { bool near = Borders(who, other); long gap = _navy[other] - _navy[who]; return gap <= 0 ? 0 : Math.Min(1_500_000, gap / (near ? 3 : 8)); }

    private long Tie(int who, int other, Ware ware)
    {
        long fear = Fear(who, other), hope = _style(who).Peaceful ? 0 : Fear(other, who);
        switch (ware)
        {
            case Ware.Truce: return fear - hope - (_style(who).Peaceful ? 0 : 80_000);
            case Ware.Peace:
            {
                int days = _w.Day - _w.Empires[who].Since[other], lost = _w.Empires[who].Lost[other], won = _w.Empires[other].Lost[who];
                return 150_000 + fear * 2 + lost * 150_000L + Math.Min(days, 1800) * 200L - (_style(who).Peaceful ? 0 : hope * 3 / 2 + won * 80_000L);
            }
            default:
                if (!Bot.Welcome(_w, who, other, _style(who))) return -Never;
                long trade = _w.Content.Rules.TradePerColony * 2L * Horizon * Math.Min(Colonies(who), Colonies(other)) / 3, liking = _w.Regard(who, other) * 2_000L - (_w.Pacts(who) + 1 >= _w.PactRoom(who) ? 200_000 : 60_000);
                return Seeks(who, other) ? 120_000 + trade + liking : liking - 700_000 - hope; // whoever fears nobody would rather keep its hands free
        }
    }

    private bool Seeks(int who, int other) => Bot.Seeks(_w, who, other, Bot.Feared(who, _navy), _style(who));
    private int Colonies(int e) { int n = 0; foreach (var c in _w.Colonies) if (c.Owner == e) n++; return n; }
    private bool Borders(int a, int b) { foreach (var s in _w.Systems) if (s.Owner == a) foreach (int v in s.Lanes) if (_w.Systems[v].Owner == b) return true; return false; }

    // ---- the Moot ------------------------------------------------------------------------------------------------------------

    /// <summary>What a law is worth to an empire; below zero it is against it.</summary>
    public long Stand(int who, int motion, int target)
    {
        var w = _w; var e = w.Empires[who]; int percent = w.Content.Motions[motion].Amount; var style = _style(who); long threat = 0, all = 0; int alive = 0, techs = 0, most = 0;
        for (int o = 0; o < w.Empires.Count; o++) if (w.Empires[o].Alive) { alive++; all += w.Empires[o].Stock[0] + w.Empires[o].Stock[1]; techs += w.TechLevels(o); if (o != who) { most = Math.Max(most, w.TechLevels(o)); if (!w.Allied(who, o)) threat = Math.Max(threat, _navy[o]); } }
        long gap = threat - _navy[who]; bool war = Array.IndexOf(e.AtWar, true) >= 0, gentle = style.Peaceful || Its(who).Gentle, hunter = !gentle && gap < 0;
        long worth = (Motion)motion switch
        {
            Motion.OpenRoads => Trade(who) * 3 * percent / 100 * Horizon + (hunter ? 60_000 : 0) - Math.Clamp(gap, 0, 1_000_000) / 5 + 10_000,
            Motion.SharedArchives => (techs / alive - w.TechLevels(who)) * 25_000L + Plan(who).Value(Effect.Borrow, percent) * Horizon / 3,
            Motion.CommonChest => (all / alive - e.Stock[0] - e.Stock[1]) * percent / 1000 * Horizon / 2,
            Motion.DearShips => gap / 4 + (gentle ? 150_000 : -60_000) - (war ? 150_000 : 0),
            Motion.LongTruce => (hunter ? gap : gap / 3) + (gentle || w.Ruled(who, State.Round) ? 200_000 : 0) - (w.Ruled(who, State.Watch) ? 250_000 : 150_000),
            Motion.Sanction => target == who ? -2_000_000 : w.Allied(who, target) ? -400_000 : Rival(who, target),
            Motion.SlowGate => w.Building(who) || w.TechLevels(who) > most ? -300_000 : (most - w.TechLevels(who)) * 20_000L + (w.Empires.Any(o => o.Alive && o.Work.Stage > e.Work.Stage) ? 200_000 : -20_000),
            _ => 150_000,
        };
        return motion == w.Moot.Motion && w.Moot.Chair >= 0 && w.Moot.Chair != who ? worth + w.Regard(who, w.Moot.Chair) * 1_500L : worth;
    }

    /// <summary>Nobody punishes the weak: it takes somebody who is about to have too much, or an old grudge.</summary>
    private long Rival(int who, int target)
    {
        int share = _w.Holds(target) * 100 / _w.Systems.Count, even = 100 / Math.Max(2, _w.Empires.Count(e => e.Alive));
        return (share - even - 6) * 20_000L + (_navy[target] - _navy[who]) / 10 - _w.Regard(who, target) * 6_000L + (_w.AtWar(who, target) ? 250_000 : 0) + (_w.Empires[target].Work.Stage >= 2 ? 250_000 : 0);
    }

    private long Trade(int who) { long n = 0; for (int o = 0; o < _w.Empires.Count; o++) if (_w.Allied(who, o)) n += _w.Trade(who, o); return n; }

    /// <summary>What a promised vote is worth: nothing when it changes nothing.</summary>
    private long Ballot(int who, int other, bool yes)
    {
        var m = _w.Moot; if (m.Motion < 0) return 0; long stand = Stand(who, m.Motion, m.Target) * (yes ? 1 : -1); if (stand <= 0) return 0;
        var (a, b) = Forecast(m.Motion, m.Target, m.Chair); if (!yes) (a, b) = (b, a); int voice = _w.Voices()[other]; int now = Leaning(other); if ((now > 0) == yes && now != 0) return 0;
        bool wins = yes ? a > b : a >= b, then = yes ? a + voice > b - (now != 0 ? voice : 0) : a + voice >= b - (now != 0 ? voice : 0); return wins ? 0 : then ? stand : stand / 5;
    }

    /// <summary>How an empire would vote today: 1, -1 or 0. A vote that has been given counts as it is.</summary>
    public int Leaning(int e)
    {
        if (_w.Empires[e] is { Vote: not 0 } x) return x.Vote == World.Yes ? 1 : -1;
        long s = Stand(e, _w.Moot.Motion, _w.Moot.Target); return s > Mild ? 1 : s < -Mild ? -1 : 0;
    }
    public const long Mild = 25_000; // nobody gets up from the chair for less

    /// <summary>Voices for and against a motion of somebody, by what each empire gains from it.</summary>
    public (int For, int Against) Forecast(int motion, int target, int chair)
    {
        var v = _w.Voices(); int yes = 0, no = 0; bool open = _w.Voting;
        for (int i = 0; i < v.Length; i++) if (_w.Empires[i].Alive)
        {
            long s = i == chair ? 1 : 0; if (s == 0) { s = open ? Leaning(i) : Stand(i, motion, target) + _w.Regard(i, chair) * 1_500L; if (!open && Math.Abs(s) <= Mild) s = 0; }
            if (s > 0) yes += v[i]; else if (s < 0) no += v[i];
        }
        return (yes, no);
    }

    // ---- offers --------------------------------------------------------------------------------------------------------------

    /// <summary>Percent of what it gives that <paramref name="who"/> wants back: friends get better prices.</summary>
    public int Margin(int who, int other) => Math.Clamp(115 + Its(who).Margin - _w.Regard(who, other) / 5, 100, 170);

    /// <summary>How an offer looks to whoever receives it: 100 or more is a yes.</summary>
    /// <param name="give">What the other brings; <paramref name="ask"/> is what <paramref name="who"/> would have to give.</param>
    public int Weigh(int who, int from, Side give, Side ask)
    {
        long gets = Gain(who, from, give), gives = Cost(who, from, ask); if (gives >= Never / 2 || gets <= -Never / 2) return 0;
        if (gets < 0) (gives, gets) = (gives - gets, 0); if (gives < 0) (gets, gives) = (gets - gives, 0);
        if (gets <= 0) return 0; if (gives <= 0) return 200; return (int)Math.Min(200, gets * 10_000 / (gives * Margin(who, from)));
    }

    /// <summary>The least of a resource that makes the other say yes, or 0 when no amount does.</summary>
    public int Price(int who, int from, Res r, Side ask) => Least(n => Weigh(who, from, new((Ware)((int)r + 1), n), ask) >= 100, (int)(_w.Empires[from].Stock[(int)r] / 1000));
    /// <summary>The most of a resource that the other would give for something, or 0.</summary>
    public int Worth(int who, int from, Side give, Res r)
    {
        int top = (int)(_w.Empires[who].Stock[(int)r] / 1000), over = Least(n => Weigh(who, from, give, new((Ware)((int)r + 1), n)) < 100, top); int n0 = over == 0 ? top : over - 1; n0 = n0 >= 50 ? n0 / 10 * 10 : n0;
        return n0 > 0 && Weigh(who, from, give, new((Ware)((int)r + 1), n0)) >= 100 ? n0 : 0;
    }

    private static int Least(Func<int, bool> enough, int top)
    {
        if (top <= 0 || !enough(top)) return 0; int low = 0, high = top; while (high - low > 1) { int mid = low + (high - low) / 2; if (enough(mid)) high = mid; else low = mid; }
        int round = (high + 9) / 10 * 10; return round <= top && enough(round) ? round : high;
    }

    /// <summary>The best thing to propose to another empire, or null when there is nothing in it for both.</summary>
    public (Side Give, Side Ask, long Gain)? Best(int me, int other)
    {
        var w = _w; (Side, Side, long)? best = null; long most = Bot.Lacks(w, me) ? Math.Min(30_000, Its(me).Least) : Its(me).Least;
        List<Side> Wares(int from, int to)
        {
            var l = new List<Side>(); if (w.AtWar(from, to)) return l; int lesson = -1; long top = 0;
            if (w.Day >= w.NextLesson(to)) for (int t = 0; t < w.Content.Techs.Length; t++) if (w.CanGive(from, to, new(Ware.Lesson, t)) == Refusal.None && Gain(to, from, new(Ware.Lesson, t)) is var x && x > top) { lesson = t; top = x; }
            if (lesson >= 0) l.Add(new(Ware.Lesson, lesson)); if (w.Voting) l.Add(new(Ware.Vote, Stand(to, w.Moot.Motion, w.Moot.Target) > 0 ? 1 : 0));
            for (int s = 0; s < w.Systems.Count; s++) if (w.Systems[s].Owner == from && w.CanGive(from, to, new(Ware.System, s)) == Refusal.None) { l.Add(new(Ware.System, s)); break; }
            for (int x = 0; x < w.Empires.Count; x++) if (w.CanGive(from, to, new(Ware.War, x)) == Refusal.None) l.Add(new(Ware.War, x)); return l;
        }
        var asks = Wares(other, me); if (w.AtWar(me, other)) asks.Add(new(Ware.Peace)); else { asks.Add(new(Ware.Truce)); if (!(Seeks(me, other) && Seeks(other, me))) asks.Add(new(Ware.Pact)); } // what both want costs nothing
        var gives = Wares(me, other); Res[] stocks = [Res.Power, Res.Ore, Res.Food];
        void Try(Side give, Side ask)
        {
            if (w.CanBargain(me, other, give, ask) != Refusal.None || Weigh(other, me, give, ask) < 100) return;
            long gets = Gain(me, other, ask), gain = gets - Cost(me, other, give); if (gets > 0 && gain > most && gain * 5 > Cost(me, other, give)) { most = gain; best = (give, ask, gain); }
        }
        foreach (var a in asks) if (Gain(me, other, a) > 0 && w.CanGive(other, me, a) == Refusal.None) { foreach (var r in stocks) if (Price(other, me, r, a) is > 0 and var n) Try(new((Ware)((int)r + 1), n), a); if (!a.Mutual) foreach (var g in gives) Try(g, a); else foreach (var g in gives) if (g.Ware == Ware.Lesson) Try(g, a); }
        foreach (var g in gives) foreach (var r in stocks) if (Worth(other, me, g, r) is > 0 and var n) Try(g, new((Ware)((int)r + 1), n));
        foreach (var r in stocks) if (w.Empires[me].Stock[(int)r] > w.Storage(me) * 6 / 10) foreach (var q in stocks) if (q != r) { int n = (int)(w.Storage(me) / 5000); var give = new Side((Ware)((int)r + 1), n); if (Worth(other, me, give, q) is > 0 and var m) Try(give, new((Ware)((int)q + 1), m)); }
        return best;
    }
}
