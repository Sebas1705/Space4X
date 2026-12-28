namespace Space4X.Sim;

/// <summary>What a world is made of. Each nature rewards another way to build; <see cref="Cradle"/> is the home of a species and asks for nothing. Saved as a number, so the order stays.</summary>
public enum Ground { Cradle, Ocean, Jungle, Desert, Ice, Rock, Lava, Toxic, Gas }

public sealed partial class World
{
    /// <summary>With fewer facilities a colony has no shape yet, and its nature does not judge it.</summary>
    public const int Shaped = 3;

    /// <summary>Decided once, when the galaxy is made. Worlds that people like are seas and forests; the others follow their size and riches.</summary>
    internal static int GroundOf(Planet p, int roll)
    {
        if (p.Habitability >= 78) return (int)(roll < 50 ? Ground.Ocean : Ground.Jungle);
        if (p.Habitability >= 55) return (int)(roll < 25 ? Ground.Ocean : roll < 50 ? Ground.Jungle : roll < 80 ? Ground.Desert : Ground.Ice);
        if (p.Habitability >= 40) return (int)(roll < 50 ? Ground.Desert : Ground.Ice);
        if (p.Size >= 14 && roll < 75) return (int)Ground.Gas;
        if (p.Richness[(int)Res.Power] >= 110 && roll < 70) return (int)Ground.Lava;
        return (int)(roll < 45 ? Ground.Rock : roll < 70 ? Ground.Toxic : Ground.Ice);
    }

    /// <summary>How well a set of facilities fits a world, from 0 to 100 percent. The number of free sites counts only in a jungle.</summary>
    public int Accord(Ground nature, ReadOnlySpan<int> facilities, int size)
    {
        int all = 0, most = 0; foreach (int n in facilities) { all += n; most = Math.Max(most, n); }
        if (nature == Ground.Cradle) return 100;
        if (nature == Ground.Jungle) return Math.Clamp((size - all) * 100 / Math.Max(1, size) * 100 / R.ForestLeave, 0, 100);
        if (all == 0) return 0;
        int Share(Res a, Res b, ReadOnlySpan<int> f) => (f[Content.FacilityFor[(int)a]] + (a == b ? 0 : f[Content.FacilityFor[(int)b]])) * 100 / all;
        int percent = most * 100 / all;
        switch (nature)
        {
            case Ground.Ocean: return Math.Clamp((80 - percent) * 100 / 40, 0, 100); // currents carry what one kind leaves to the next
            case Ground.Desert: return Math.Clamp((percent - 40) * 100 / 45, 0, 100); // one single work, as far as the eye can see
            case Ground.Ice:
            {
                int heat = facilities[Content.FacilityFor[(int)Res.Power]], cold = all - heat;
                return cold == 0 ? 100 : Math.Min(cold, heat * R.HeatReach) * 100 / cold;
            }
            case Ground.Rock: return Math.Min(100, Share(Res.Ore, Res.Ore, facilities) * 100 / 60);
            case Ground.Lava: return Math.Min(100, Share(Res.Power, Res.Ore, facilities) * 100 / 80);
            case Ground.Toxic: return Math.Min(100, Share(Res.Insight, Res.Insight, facilities) * 100 / 50);
            default: return Math.Min(100, Share(Res.Power, Res.Insight, facilities) * 100 / 80);
        }
    }

    public int Accord(Colony c) => Accord((Ground)Planets[c.Planet].Ground, c.Facilities, Planets[c.Planet].Size);

    /// <summary>The accord with one facility more, or one less.</summary>
    public int AccordWith(Colony c, int facility, int change = 1)
    {
        Span<int> f = stackalloc int[c.Facilities.Length]; c.Facilities.CopyTo(f); foreach (var o in c.Queue) if (!o.Ship) f[o.Def]++;
        f[facility] = Math.Max(0, f[facility] + change); return Accord((Ground)Planets[c.Planet].Ground, f, Planets[c.Planet].Size);
    }

    private int YieldAt(Ground nature, int accord) => nature is Ground.Cradle or Ground.Jungle ? 100 : R.NatureLow + ((nature >= Ground.Rock ? R.HarshHigh : R.NatureHigh) - R.NatureLow) * accord / 100;

    /// <summary>What the facilities of a colony make because of its world, in percent of the usual.</summary>
    public int Yield(Colony c) => c.Built < Shaped ? 100 : YieldAt((Ground)Planets[c.Planet].Ground, Accord(c));

    /// <summary>People without a facility who live off the forest: only in a jungle, and only on ground that is still wild.</summary>
    public long Foresters(Colony c)
    {
        if (Planets[c.Planet].Ground != (int)Ground.Jungle) return 0;
        long jobs = 0; for (int f = 0; f < c.Facilities.Length; f++) jobs += (long)c.Facilities[f] * Content.Facilities[f].Jobs;
        return Math.Clamp(c.Population - jobs, 0, Math.Max(0, FreeSites(c)) * (long)R.ForestPeople);
    }

    /// <summary>Half of them bring food and half learn from what they see. A species that eats no food only learns.</summary>
    private void Forage(Colony c, long people)
    {
        if (people == 0) return;
        PopGroup most = c.Pops[0]; foreach (var g in c.Pops) if (g.Amount > most.Amount) most = g;
        foreach (var r in (ReadOnlySpan<Res>)[Res.Food, Res.Insight])
        {
            long who = EatsOre(most.Species) ? r == Res.Food ? 0 : people : people / 2; var def = Content.Facilities[Content.FacilityFor[(int)r]];
            c.LastOutput[(int)r] += who * def.PerWorker / 1000 * R.ForestPercent / 100 * Content.Species[most.Species].Percent(r) / 100 * Planets[c.Planet].Richness[(int)r] / 100
                * (100 + Bonus(c.Owner, (Effect)r)) / 100 * (50 + c.Stability / 2) / 100;
        }
    }

    /// <summary>Whether a governor should leave the ground that is left as it is.</summary>
    public bool LeaveWild(Colony c) => Planets[c.Planet].Ground == (int)Ground.Jungle && FreeSites(c) * 100 <= Planets[c.Planet].Size * R.ForestLeave;

    /// <summary>How much a governor likes a facility because of the world, in thousandths: the accord weighs more than its yield, or no colony would ever get a shape.</summary>
    private long Suits(Colony c, int facility)
    {
        long y = YieldAt((Ground)Planets[c.Planet].Ground, AccordWith(c, facility)); y = y * y * y / 1000; return y * y / 1000; // its sixth power
    }

    /// <summary>Takes down a facility, so that a colony can be given another shape. Nothing is paid back.</summary>
    private Refusal Clear(Colony c, int facility, bool dry)
    {
        if (facility < 0 || facility >= Content.Facilities.Length || c.Facilities[facility] == 0) return Refusal.BadTarget;
        if (c.Policy != (int)Policy.Direct || c.Built <= 1) return Refusal.NotAllowed;
        if (!dry) c.Facilities[facility]--; return Refusal.None;
    }
}
