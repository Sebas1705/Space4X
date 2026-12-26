namespace Space4X.Sim;

/// <summary>What only one species does. What they eat goes with the people, whoever rules them; the other rules need an empire of their own.</summary>
public enum Trait
{
    None,
    /// <summary>One mind: under their own flag nobody turns autonomist and no region asks, but all of them feel each lost system.</summary>
    OneMind,
    /// <summary>They eat ore and not food.</summary>
    OreEaters,
    /// <summary>They settle worlds where nobody else would.</summary>
    AnyWorld,
    /// <summary>Their ships are homes: whatever stays inside the border works there and brings ore.</summary>
    Shipborn,
}

public sealed partial class World
{
    private SpeciesDef Kin(int species) => Content.Species[species];
    public Trait TraitOf(int empire) => Kin(Empires[empire].Species).Trait;

    /// <summary>Whether these people share one mind with the empire that rules them.</summary>
    public bool OneMind(int empire, PopGroup g) => g.Species == Empires[empire].Species && Kin(g.Species).Trait == Trait.OneMind;

    /// <summary>A lost system hurts everybody at once. A new loss begins the mourning again and does not make it deeper.</summary>
    private void Mourn(int empire)
    {
        if (TraitOf(empire) != Trait.OneMind) return; int much = -Kin(Empires[empire].Species).Amount; var boons = Empires[empire].Boons;
        boons.RemoveAll(b => b.Effect == (int)Effect.Stability && b.Percent == much && b.Until > 0); boons.Add(new Boon { Effect = (int)Effect.Stability, Percent = much, Until = Day + R.MourningDays });
    }

    // ---- what they eat ---------------------------------------------------------------------------------------------------

    public bool EatsOre(int species) => Kin(species).Trait == Trait.OreEaters;

    /// <summary>What the people of a colony eat in a month. Better food technology also makes ore go further.</summary>
    public (long Food, long Ore) Meals(Colony c)
    {
        long food = 0, ore = 0; foreach (var g in c.Pops) if (EatsOre(g.Species)) ore += g.Amount * Kin(g.Species).Amount / 100; else food += g.Amount;
        return (food * R.FoodPerPop / 1000, ore == 0 ? 0 : ore * R.FoodPerPop / 1000 * 100 / (100 + Bonus(c.Owner, Effect.Food)));
    }

    /// <summary>Percent of the people of an empire who eat food; the others eat ore.</summary>
    public int FoodEaters(int empire)
    {
        long food = 0, all = 0; foreach (var c in Colonies) if (c.Owner == empire) foreach (var g in c.Pops) { all += g.Amount; if (!EatsOre(g.Species)) food += g.Amount; }
        return all == 0 ? 100 : (int)(food * 100 / all);
    }

    // ---- where they live -------------------------------------------------------------------------------------------------

    /// <summary>The least habitable world that this empire settles. It needs an empire of their own: subjects do not teach their masters.</summary>
    public int MinHabitability(int empire) => Kin(Empires[empire].Species) is { Trait: Trait.AnyWorld } s ? s.Amount : R.MinHabitability;

    /// <summary>Colonies beyond the first that make insight dearer. Whoever is at home on harsh worlds runs those without help.</summary>
    private int Burden(int empire)
    {
        int n = 0, least = TraitOf(empire) == Trait.AnyWorld ? R.MinHabitability : 0; foreach (var c in Colonies) if (c.Owner == empire && Planets[c.Planet].Habitability >= least) n++;
        return Math.Max(0, n - 1);
    }

    /// <summary>Whoever would leave for a world: the largest group of the largest colony or, for a harsh world, the largest group that can bear it.</summary>
    private PopGroup? Settlers(int empire, int habitability)
    {
        PopGroup? best = null; bool harsh = habitability < R.MinHabitability; Colony? from = null;
        foreach (var c in Colonies) if (c.Owner == empire)
        {
            if (!harsh) { if (from is null || c.Population > from.Population) from = c; continue; }
            foreach (var g in c.Pops) if (Kin(g.Species).Trait == Trait.AnyWorld && (best is null || g.Amount > best.Amount)) best = g;
        }
        if (from is not null) foreach (var g in from.Pops) if (best is null || g.Amount > best.Amount) best = g;
        return best is null || best.Amount <= R.ColonyPops ? null : best;
    }

    // ---- fleets that work ------------------------------------------------------------------------------------------------

    /// <summary>Size of the ships that work at home, and how much finds work there.</summary>
    public (int Working, int Room) Crews(int empire)
    {
        if (TraitOf(empire) != Trait.Shipborn) return (0, 0); int size = 0;
        foreach (var f in Fleets) if (f.Owner == empire && !f.Moving && Systems[f.System].Owner == empire && Systems[f.System].SiegeBy < 0) size += FleetSize(f);
        int room = Holds(empire) * R.CrewsPerSystem; return (Math.Min(size, room), room);
    }

    public long CrewOre(int empire) => (long)Crews(empire).Working * Kin(Empires[empire].Species).Amount;
}
