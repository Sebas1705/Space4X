namespace Space4X.Sim;

/// <summary>
/// The schools of thought. At a certain level a technology splits into two schools; an empire can follow only one of them, for ever, and each one changes a rule
/// instead of adding a little more of the same. Which one is better depends on the galaxy and on the neighbours.
/// </summary>
public sealed partial class World
{
    /// <summary>Whether another living empire is ahead in a technology, or follows a school.</summary>
    public bool Known(int empire, int tech) { for (int o = 0; o < Empires.Count; o++) if (o != empire && Empires[o].Alive && Empires[o].Techs[tech] > Empires[empire].Techs[tech]) return true; return false; }

    /// <summary>People learn fastest what they are living through.</summary>
    public bool Practised(int empire, Practice p)
    {
        if (p == Practice.None) return false;
        var e = Empires[empire];
        switch (p)
        {
            case Practice.Hunger: return e.Income[(int)Res.Food] < 0 || (EatsOre(e.Species) && e.Income[(int)Res.Ore] < 0);
            case Practice.War: foreach (bool war in e.AtWar) if (war) return true; return false;
            case Practice.Exploring: return Explorers(e) >= MaxSurveys;
            case Practice.FarFleets: foreach (var f in Fleets) if (f.Owner == empire && Systems[f.System].Owner != empire) return true; return false;
            case Practice.Menace:
            {
                var navy = new long[Empires.Count]; foreach (var f in Fleets) navy[f.Owner] += FleetValue(f);
                for (int o = 0; o < navy.Length; o++) if (o != empire && Empires[o].Alive && !Allied(empire, o) && navy[o] * 2 > navy[empire] * 3) return true; return false;
            }
        }
        int young = 0, queue = 0; long people = 0, rebels = 0, sites = 0; var kinds = new long[4];
        foreach (var c in Colonies)
        {
            if (c.Owner != empire) continue;
            long n = c.Population; people += n; queue += c.Queue.Count; if (n * 4 < Housing(c)) young++;
            foreach (var g in c.Pops) if (g.Leaning == (int)Leaning.Autonomist) rebels += g.Amount;
            for (int f = 0; f < c.Facilities.Length; f++) { sites += c.Facilities[f]; kinds[(int)Content.Facilities[f].Output] += c.Facilities[f]; }
        }
        return p switch
        {
            Practice.Mines => kinds[(int)Res.Ore] * 3 >= sites, Practice.Plants => kinds[(int)Res.Power] * 3 >= sites, Practice.Archives => kinds[(int)Res.Insight] * 4 >= sites,
            Practice.YoungWorlds => young >= 3, Practice.Crowding => Colonies[e.Capital].Population * 100 >= Housing(Colonies[e.Capital]) * 85, Practice.Building => queue >= 4,
            _ => rebels * 100 >= people * 12, // unrest
        };
    }

    public int ShipCost(int empire, int ship) => Content.Ships[ship].Cost * (100 - Bonus(empire, Effect.ShipCost)) / 100;
    public int FacilityCost(int empire, int facility) => Content.Facilities[facility].Cost * (100 - Bonus(empire, Effect.SiteCost)) / 100;
    public int SurveyDays(int empire) => R.SurveyDays * 100 / (100 + Bonus(empire, Effect.Scouting));
    public int StudyDays(int empire) => R.StudyDays * 100 / (100 + Bonus(empire, Effect.Scouting));
    public int ColonizeDays(int empire) => R.ColonizeDays * 100 / (100 + Bonus(empire, Effect.Settle));
    /// <summary>Power that the systems and the fleets of an empire cost a month.</summary>
    public long Bill(int empire)
    {
        long n = 0; foreach (var s in Systems) if (s.Owner == empire) n += R.SystemUpkeep;
        foreach (var f in Fleets) if (f.Owner == empire) for (int t = 0; t < f.Ships.Length; t++) n += (long)f.Ships[t] * Content.Ships[t].Upkeep * Kept(empire, f.System) / 100;
        return n * (100 - Bonus(empire, Effect.Lanes)) / 100;
    }
    /// <summary>Ore that one system without colonies brings in a month.</summary>
    public int SystemHarvest(int empire) => R.ColonyBaseOre * Bonus(empire, Effect.Harvest) / 100;

    private void Harvest(int id)
    {
        int each = SystemHarvest(id), echo = Echoes(id); if (each == 0 && echo == 0) return;
        foreach (var s in Systems) if (s.Owner == id && s.SiegeBy < 0 && !s.Planets.Exists(p => Planets[p].Colony >= 0)) { Gain(Empires[id], Res.Ore, each); Gain(Empires[id], Res.Insight, echo); }
    }

    /// <summary>Wrecks of both sides, for whoever has a fleet at the battle and knows how to use them.</summary>
    private void Salvage(int empire, long wrecks)
    {
        if (wrecks > 0 && Bonus(empire, Effect.Salvage) is var b and > 0) Empires[empire].Stock[(int)Res.Ore] += wrecks * b / 100; // not income: it comes only once
    }
}
