using Space4X.Sim;

namespace Space4X.Ai;

/// <summary>
/// What an improvement is worth to an empire as it stands today, in thousandths of ore a month. Rough on purpose: it only has to put the choices in a sensible order,
/// and that order changes with the size of the empire, its people, its neighbours and its wars.
/// </summary>
public sealed class Appraisal
{
    private readonly World _w; private readonly int _me; private readonly bool _peaceful, _work, _war; private readonly Empire _e;
    private readonly long[] _output = new long[4], _weight = new long[4];
    private readonly long _all, _navy, _threat; // threat: the strongest empire that is not a partner
    private readonly int _colonies, _empty, _targets, _full, _rebels, _far, _stability, _sites;

    public Appraisal(World w, int me, Style style)
    {
        _w = w; _me = me; _peaceful = style.Peaceful; _work = style.Work; _e = w.Empires[me]; _war = Array.IndexOf(_e.AtWar, true) >= 0;
        long people = 0, homes = 0, rebels = 0, far = 0, calm = 0, sites = 0, free = 0;
        foreach (var c in w.Colonies)
        {
            if (c.Owner != me) continue;
            long n = c.Population; _colonies++; people += n; homes += w.Housing(c); calm += c.Stability * n; far += Math.Min(40, 3 * w.JumpsFromCapital(me, w.Planets[c.Planet].System)) * n;
            foreach (var g in c.Pops) if (g.Leaning == (int)Leaning.Autonomist) rebels += g.Amount;
            bool fresh = Array.TrueForAll(c.LastOutput, x => x == 0); // before its first month: what its facilities could make
            for (int f = 0; f < c.Facilities.Length; f++)
            {
                var d = w.Content.Facilities[f]; int r = (int)d.Output;
                _output[r] += fresh ? (long)c.Facilities[f] * d.Jobs * d.PerWorker / 1000 * w.Planets[c.Planet].Richness[r] / 100 * w.Content.Species[_e.Species].Percent(d.Output) / 100 : c.LastOutput[r];
            }
            sites += w.Planets[c.Planet].Size; free += w.FreeSites(c);
        }
        people = Math.Max(1, people); _full = (int)Math.Min(100, people * 100 / Math.Max(1, homes)); _rebels = (int)(rebels * 100 / people); _far = (int)(far / people); _stability = (int)(calm / people); _sites = (int)(free * 100 / Math.Max(1, sites));
        int least = w.MinHabitability(me); bool stone = w.EatsOre(_e.Species); if (stone) { _output[(int)Res.Food] = 0; foreach (var c in w.Colonies) if (c.Owner == me) _output[(int)Res.Food] += w.Meals(c).Ore; }
        for (int s = 0; s < w.Systems.Count; s++)
        {
            var x = w.Systems[s]; bool mine = x.Owner == me;
            if (mine && !x.Planets.Exists(p => w.Planets[p].Colony >= 0)) _empty++;
            if (mine || (x.Owner < 0 && _e.Surveyed[s])) foreach (int p in x.Planets) if (w.Planets[p].Colony < 0 && w.Planets[p].Habitability >= least) _targets++;
        }
        long room = w.Storage(me);
        foreach (var r in Enum.GetValues<Res>()) { int i = (int)r; _output[i] += 1_000; _all += _output[i]; bool short_ = _e.Income[i] < 0 && _e.Stock[i] < room / 2; _weight[i] = r == Res.Insight ? 210 : short_ ? 160 : _e.Stock[i] > room * 8 / 10 ? 35 : r == Res.Ore ? 100 : r == Res.Power ? 100 : 80; }
        if (stone) _weight[(int)Res.Food] = 100; // what technology saves of their meals is ore
        _navy = Bot.Strength(w, me); for (int o = 0; o < w.Empires.Count; o++) if (o != me && !w.Allied(me, o)) _threat = Math.Max(_threat, Bot.Strength(w, o));
    }

    /// <summary>What the navy costs a month: a part of it is lost and built again all the time, more so in a war.</summary>
    private long Fleet => (_navy + 200_000) / (_war ? 25 : 50);

    public long Value(Effect effect, int percent)
    {
        long p = percent;
        return effect switch
        {
            Effect.Power or Effect.Ore or Effect.Food or Effect.Insight => _output[(int)effect] * _weight[(int)effect] / 100 * p / 100,
            Effect.Growth => _all * p / 100 * (100 - _full) / 110, // people make people
            Effect.Housing => _all * p / 100 * _full / 180,
            Effect.Build => _all * p / 100 * (20 + _sites) / 600,
            Effect.Stability => _stability >= 98 ? 0 : _all * Math.Min(p, 100 - _stability) / (100 + _stability) * (_stability < 65 ? 2 : 1),
            Effect.Attack or Effect.Hull => Fleet * p / 100,
            Effect.Supply or Effect.Speed => Fleet * p / 250,
            Effect.Settle => Math.Min(_targets, 10) * 1_800L * p / 100,
            Effect.Harvest => (_empty + 3L) * _w.Content.Rules.ColonyBaseOre * p / 100 * _weight[(int)Res.Ore] / 100,
            Effect.Lanes => (_w.Bill(_me) + 3_000) * p / 100 * Math.Max(75, _weight[(int)Res.Power]) / 100,
            Effect.Raid => _peaceful ? 0 : Fleet * p / (_threat > _navy ? 180 : 110),
            Effect.Bastion => Fleet * p / (_peaceful || _threat > _navy ? 40 : 90),
            Effect.Borrow => _output[(int)Res.Insight] * 210 / 100 * p / (100 - p) * Ahead() / 100,
            Effect.ShipCost => Fleet * p / 120,
            Effect.SiteCost => _output[(int)Res.Ore] * p / 100 * _sites / 60,
            Effect.Salvage => Fleet * p / (_peaceful ? 300 : 130),
            Effect.Welcome => Value(Effect.Stability, (int)(_rebels * p / 200)) + (_peaceful ? 0 : _all * p / 100 / 60),
            Effect.Reach => Value(Effect.Stability, (int)(_far * p / 100)),
            Effect.Scouting => _w.FindScale(_me) * 118L * p / 100 + (_targets < 3 ? 1_500 : 0),
            _ => 0,
        };
    }

    /// <summary>What somebody at the table is worth with a skill in hundredths and ordinary trust.</summary>
    public long Of(World w, Person p, long skill) { var t = w.TalentOf(p); long n = Value(t.Effect, (int)(t.Percent * skill / 100)); if (p.Fault >= 0) n -= Value(w.Content.Faults[p.Fault].Effect, w.Content.Faults[p.Fault].Percent); return n; }

    /// <summary>What somebody who wants a chair promises over the years they can stay.</summary>
    public long Promise(World w, Person p)
    {
        var rules = w.Content.Rules; long left = Math.Max(5, (rules.PersonLeast + rules.PersonMost) / 2 - w.Age(p));
        return Of(w, p, Math.Min(World.MaxSkill * 100, p.Skill * 100 + left * 180_000 / rules.PersonMerit)) * Math.Min(left, 30);
    }

    /// <summary>What it is worth to take the side of one of two who quarrel.</summary>
    public long Siding(World w, Person won, Person lost) { var rules = w.Content.Rules; var boon = w.Content.Creeds[won.Creed].Boon; return Value(boon.Effect, boon.Percent) + Of(w, won, won.Skill * 100) * rules.QuarrelWon / 200 - Of(w, lost, lost.Skill * 100) * rules.QuarrelLost / 200; }

    /// <summary>Percent of the technologies in which somebody is ahead.</summary>
    private int Ahead() { int n = 0, all = 0; for (int t = 0; t < _w.Content.Techs.Length; t++) if (!_w.Content.Techs[t].IsSchool && _e.Techs[t] < _w.Content.Techs[t].Levels) { all++; if (_w.Known(_me, t)) n++; } return all == 0 ? 0 : n * 100 / all; }

    /// <summary>Value of the last plan for its cost.</summary>
    public long Score { get; private set; }

    /// <summary>Looks at a technology together with everything it needs first, and says where to begin; -1 when it is out of reach.</summary>
    public int FirstStep(int target)
    {
        var c = _w.Content; if (_e.Techs[target] >= c.Techs[target].Levels || (c.Rival[target] is >= 0 and var r && _e.Techs[r] > 0)) return -1;
        long worth = 0, cost = 0; int first = -1;
        void Reach(int t, int level)
        {
            if (_e.Techs[t] >= level) return;
            if (c.SchoolOf[t] >= 0) Reach(c.SchoolOf[t], c.Rules.SchoolLevel); foreach (int need in c.TechRequires[t]) Reach(need, 1);
            if (first < 0) first = t;
            for (int l = _e.Techs[t]; l < level; l++) { cost += _w.TechCost(_me, t, l); worth += Value(c.Techs[t].Effect, c.Techs[t].Percent) + Level; }
        }
        Reach(target, _e.Techs[target] + 1);
        Score = worth * 1_000_000 / Math.Max(1, cost); return first;
    }

    /// <summary>Every level brings the last great task closer.</summary>
    private long Level => _work ? _all * _w.TechLevels(_me) / _w.Content.Rules.WorkTechs / 60 : 0;
}
