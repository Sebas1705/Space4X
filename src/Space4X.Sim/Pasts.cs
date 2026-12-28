namespace Space4X.Sim;

/// <summary>Where a people comes from: another start, a rule that lasts for ever and a story that nobody else lives.</summary>
public enum Past
{
    /// <summary>They never wanted to leave: a great home world that makes more, and slow, small colonies.</summary>
    Hearth,
    /// <summary>They grew up on two worlds at once: together they think faster, and to lose one of them hurts.</summary>
    Cradles,
    /// <summary>They came in ships and never quite unpacked: colonies are cheap, quick and full of people, and the home world is small.</summary>
    Convoy,
    /// <summary>They had already been among the stars once: what lies in empty systems still teaches them something.</summary>
    Ember,
    /// <summary>For two centuries nothing could leave their sky: ships are cheap to keep at home, and home is hard to take.</summary>
    Closed,
}

/// <param name="Size">Size of the home world.</param>
/// <param name="People">People at the start.</param>
/// <param name="Amount">Hearth: percent more that the capital makes. Cradles: percent more insight while both are held. Convoy: percent less ore for a colony. Ember: insight that each system without colonies brings in a month. Closed: percent less power for ships at home.</param>
/// <param name="Deepen">How a past grows with the years, for a century. Hearth and Cradles: percent more people who live and work on each home world, a year. Ember: insight more from each empty system, a year. The others do not need it.</param>
/// <param name="Price">Cradles: stability lost while one of the two is in other hands.</param>
/// <param name="Known">Technologies known at the start.</param>
/// <param name="Ships">Ships at the start, by type.</param>
/// <param name="Gifts">What it adds or, below zero, takes away.</param>
public sealed record PastDef(Past Id, int Size, int People, int Amount, int Deepen, int Price, int Known, int[] Ships, TalentDef[] Gifts);

public sealed partial class World
{
    public const int NoPast = -1;

    public bool Comes(int empire, Past from) => Empires[empire].Past == (int)from;
    /// <summary>The past of an empire; null for a region that has just become one, and has everything still to live.</summary>
    public PastDef? PastOf(int empire) => Empires[empire].Past < 0 ? null : Content.Pasts[Empires[empire].Past];

    /// <summary>Whether the second cradle is still in the hands of those who were born there.</summary>
    public bool Together(int empire) => Empires[empire].Twin is >= 0 and var t && Planets[t].Colony is >= 0 and var c && Colonies[c].Owner == empire;

    private int PastBonus(int empire, Effect effect)
    {
        if (PastOf(empire) is not { } p) return 0; int sum = 0; foreach (var g in p.Gifts) if (g.Effect == effect) sum += g.Percent;
        if (p.Id != Past.Cradles || Empires[empire].Twin < 0) return sum;
        return effect == Effect.Insight && Together(empire) ? sum + p.Amount : effect == Effect.Stability && !Together(empire) ? sum - p.Price : sum;
    }

    public int ColonizeCost(int empire) => Comes(empire, Past.Convoy) ? R.ColonizeCost * (100 - PastOf(empire)!.Amount) / 100 : R.ColonizeCost;

    /// <summary>Percent of its normal output that a colony makes because of where its people come from.</summary>
    public int Homely(Colony c) => Comes(c.Owner, Past.Hearth) && ReferenceEquals(Colonies[Empires[c.Owner].Capital], c) ? 100 + PastOf(c.Owner)!.Amount : 100;

    /// <summary>Years for which a past has grown: a century at most.</summary>
    private int Lived => Math.Min(100, Day / 360);

    /// <summary>Percent of the people of any other world that this one holds because of where its people come from.</summary>
    public int Roomy(Colony c) => PastOf(c.Owner) is { Id: Past.Hearth or Past.Cradles } p && (ReferenceEquals(Colonies[Empires[c.Owner].Capital], c) || Empires[c.Owner].Twin == c.Planet) ? 100 + p.Deepen * Lived : 100;

    /// <summary>People who can work in the facilities of one kind. Where more people live, each facility has room for more.</summary>
    public long JobsAt(Colony c, int facility) => (long)c.Facilities[facility] * Content.Facilities[facility].Jobs * Roomy(c) / 100;

    /// <summary>Percent of its normal power that a ship costs in a system.</summary>
    private int Kept(int empire, int system) => Comes(empire, Past.Closed) && Systems[system].Owner == empire ? 100 - PastOf(empire)!.Amount : 100;

    /// <summary>Power that the ships of an empire save in a month by being at home.</summary>
    public long SavedAtHome(int empire)
    {
        long n = 0; foreach (var f in Fleets) if (f.Owner == empire && Kept(empire, f.System) is var k and < 100) for (int t = 0; t < f.Ships.Length; t++) n += (long)f.Ships[t] * Content.Ships[t].Upkeep * (100 - k) / 100;
        return n * (100 - Bonus(empire, Effect.Lanes)) / 100;
    }

    /// <summary>Insight that a system without colonies brings in a month.</summary>
    public int Echoes(int empire) => Comes(empire, Past.Ember) ? PastOf(empire)!.Amount + PastOf(empire)!.Deepen * Lived : 0;

    /// <summary>Gives an empire what it brings from before. All the homes must be founded already.</summary>
    internal void Remember(int id, int past)
    {
        var e = Empires[id]; e.Past = past; if (past < 0) return; var p = Content.Pasts[past]; int home = SystemOf(e.Capital); var capital = Colonies[e.Capital];
        Planets[capital.Planet].Size = p.Size; capital.Pops[0].Amount = p.People;
        if (p.Ships.Any(n => n > 0)) for (int t = 0; t < p.Ships.Length; t++) if (p.Ships[t] > 0) Launch(id, home, t, p.Ships[t]);
        var roots = Enumerable.Range(0, Content.Techs.Length).Where(t => !Content.Techs[t].IsSchool && Content.TechRequires[t].Length == 0).ToList();
        for (int n = 0; n < p.Known && roots.Count > 0; n++) { int at = Rng.Range(Seed, Rng.Flow.Home, id, 10 + n, 0, roots.Count - 1); e.Techs[roots[at]] = 1; roots.RemoveAt(at); }
        if (p.Id == Past.Ember) { var far = Jumps(home); for (int s = 0; s < Systems.Count; s++) if (far[s] <= 3) e.Surveyed[s] = true; }
        if (p.Id == Past.Cradles) Twin(id, home);
    }

    /// <summary>The other cradle, on the nearest free system beside the home.</summary>
    private void Twin(int id, int home)
    {
        var e = Empires[id]; int best = -1; foreach (int v in Systems[home].Lanes) if (Systems[v].Owner < 0 && (best < 0 || Distance(home, v) < Distance(home, best))) best = v;
        if (best < 0) return; // no room for it: the people of both live at home
        var one = Colonies[e.Capital]; long half = one.Pops[0].Amount * 2 / 5; one.Pops[0].Amount -= half; var facilities = new int[Content.Facilities.Length]; facilities[Content.FacilityFor[(int)(EatsOre(e.Species) ? Res.Ore : Res.Food)]] = 1; facilities[Content.FacilityFor[(int)Res.Insight]] = 1;
        e.Twin = Planets.Count; Planets.Add(new Planet { System = best, Size = Planets[one.Planet].Size, Habitability = 100, Richness = [100, 100, 100, 100], Colony = Colonies.Count });
        Systems[best].Planets.Insert(0, e.Twin); Systems[best].Owner = id; e.Surveyed[best] = true; foreach (int next in Systems[best].Lanes) e.Surveyed[next] = true;
        Colonies.Add(new Colony { Planet = e.Twin, Owner = id, Facilities = facilities, Pops = [new PopGroup { Species = e.Species, Amount = half }] });
    }

    /// <summary>The story of its past begins by itself, at home and with the first years. It never takes the place of another.</summary>
    private void TellPast(int id)
    {
        var e = Empires[id]; if (e.Past < 0 || Day < R.PastYear * 360) return; int story = Content.StoryOf[e.Past]; if (story < 0 || TaleOf(id, story) is not null) return;
        int home = SystemOf(e.Capital), first = Content.Stories[story].First; if (Taken(home)) return; // next month
        e.Tales.Add(new Tale { Story = story, Next = first, Due = Day, System = home }); Open(id, home, first, true);
    }
}
