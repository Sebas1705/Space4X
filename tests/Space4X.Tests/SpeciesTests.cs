using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class SpeciesTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static World New(int species) => Env.Alike(new(Env.Content, new Setup(1, 40, 4, species, FirstPast: Setup.NoPasts)));

    private static Colony Settle(World w, int habitability)
    {
        int p = w.Planets.Count, s = w.CapitalSystem(0); w.Systems[s].Planets.Add(p);
        w.Planets.Add(new Planet { System = s, Size = 12, Habitability = habitability, Richness = [100, 100, 100, 100] });
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Colonize, 0, p))); w.Steps(w.ColonizeDays(0));
        return w.Colonies[w.Planets[p].Colony];
    }

    [Theory, InlineData(0, 0), InlineData(1, 120)]
    public void One_mind_needs_its_own_flag(int species, int rebels)
    {
        var w = New(species); var c = w.Colonies[0]; c.Pops[0].Species = 0; w.Planets[c.Planet].Size = 6; w.Empires[0].Stock[(int)Res.Food] = 90_000;
        w.Empires[0].Boons.Add(new Boon { Effect = (int)Effect.Stability, Percent = -90 });
        for (int i = 0; i < (species == 0 ? 12 : 1); i++)
        {
            w.Steps(R.DaysPerMonth); Assert.Equal(10, c.Stability);
            Assert.Equal((i + 1L) * rebels, c.Pops.Where(g => g.Leaning == (int)Leaning.Autonomist).Sum(g => g.Amount));
        }
    }

    [Fact] public void Only_a_majority_of_one_mind_stops_pressure()
    {
        var w = New(0); int s = w.Neighbour(0), p = w.Planets.Count; w.Systems[s].Owner = 0; w.Systems[s].Planets.Add(p);
        w.Planets.Add(new Planet { System = s, Colony = w.Colonies.Count });
        var c = new Colony { Planet = p, Stability = 10, Pops = [new PopGroup { Amount = 6000 }, new PopGroup { Species = 1, Amount = 6000 }] };
        w.Colonies.Add(c); var r = new Region { Seat = s }; w.Empires[0].Regions.Add(r);
        Assert.Equal(108, w.Pressure(0, r)); c.Pops[0].Amount++; Assert.Equal(0, w.Pressure(0, r));
    }

    private static void Lose(World w, int owner)
    {
        int s = w.Systems.FindIndex(x => x.Owner < 0), by = (owner + 1) % w.Empires.Count;
        var system = w.Systems[s]; system.Owner = owner; system.SiegeBy = by; system.Siege = w.SiegeNeeded(s) - 1;
        w.AddFleet(by, s, 1, 0, 0); w.Step(); Assert.Equal(by, system.Owner);
    }

    [Fact] public void A_second_loss_restarts_mourning_without_stacking()
    {
        var w = New(0); w.War(1, 0);
        Lose(w, 0); var e = w.Empires[0]; var b = Assert.Single(e.Boons);
        Assert.Equal(((int)Effect.Stability, -20, w.Day + 720), (b.Effect, b.Percent, b.Until));
        w.Steps(59); Lose(w, 0); Assert.Equal(w.Day + R.MourningDays, Assert.Single(e.Boons).Until);
        w.Steps(R.MourningDays - 1); Assert.Equal(-20, w.Bonus(0, Effect.Stability));
        w.Step(); Assert.Equal(0, w.Bonus(0, Effect.Stability));
        w.War(2, 1); Lose(w, 1); Assert.Empty(w.Empires[1].Boons);
        w.War(3, 2); Lose(w, 2); Assert.Empty(w.Empires[2].Boons);
        w.War(0, 3); Lose(w, 3); Assert.Empty(w.Empires[3].Boons);
    }

    [Fact] public void Meals_follow_the_people_and_food_technology_saves_ore()
    {
        var w = New(1); var c = w.Colonies[0]; Assert.Equal((0L, 6600L), w.Meals(c));
        c.Pops.Add(new PopGroup { Species = 0, Amount = 4000 });
        Assert.Equal((4000L, 6600L), w.Meals(c)); Assert.Equal(25, w.FoodEaters(0));
        w.Empires[0].Techs[0] = 1; Assert.Equal((4000L, 5500L), w.Meals(c));
        c.Pops.RemoveAt(0); Assert.Equal((4000L, 0L), w.Meals(c));
    }

    [Fact] public void Ore_eaters_start_and_settle_with_mines_and_keep_their_food()
    {
        var w = New(1); var e = w.Empires[0]; int farm = w.Content.FacilityFor[(int)Res.Food], mine = w.Content.FacilityFor[(int)Res.Ore];
        Assert.Equal((0, 4), (w.Colonies[0].Facilities[farm], w.Colonies[0].Facilities[mine]));
        e.Stock[(int)Res.Food] = 12345; var c = Settle(w, 100);
        Assert.Equal((0, 1, 1), (c.Facilities[farm], c.Facilities[mine], c.Built));
        for (int i = 0; i < 12; i++) { w.Steps(R.DaysPerMonth); Assert.Equal(12345, e.Stock[(int)Res.Food]); }
    }

    [Theory, InlineData(0, 11880, 55), InlineData(10000, 12000, 80)]
    public void Only_missing_ore_starves_ore_eaters(int ore, int people, int mood)
    {
        var w = New(1).Alike(State.Watch); var c = w.Colonies[0]; var e = w.Empires[0]; Array.Clear(c.Facilities); w.Planets[c.Planet].Size = 6;
        e.Stock[(int)Res.Ore] = ore; e.Stock[(int)Res.Food] = 0; w.Steps(R.DaysPerMonth);
        Assert.Equal(Math.Max(0, ore - 3600), e.Stock[(int)Res.Ore]); Assert.Equal(people, c.Population); Assert.Equal(mood, c.Stability);
    }

    [Fact] public void Governors_redirect_food_priority_and_order_mines_for_a_shortage()
    {
        var w = New(1); var e = w.Empires[0]; var c = w.Colonies[0]; Assert.Equal(0, w.FoodEaters(0));
        int[] weights = [1, 1, 100, 1]; Assert.Equal((Res.Ore, GovernorReason.Priority), w.Wanted(0, weights, c));
        e.Income[(int)Res.Ore] = -1000; e.Stock[(int)Res.Ore] = 35999;
        Assert.True(w.Practised(0, Practice.Hunger));
        Assert.Equal((Res.Ore, GovernorReason.Shortage), w.Wanted(0, [100, 1, 1, 1], c));
    }

    [Fact] public void Governors_ignore_last_months_food_shortage_after_the_last_food_eaters_leave()
    {
        var w = New(1); var c = w.Colonies[0]; c.Pops.Add(new PopGroup { Species = 0, Amount = 4000 });
        w.Steps(R.DaysPerMonth); Assert.Equal(-4000, w.Empires[0].Income[(int)Res.Food]);
        c.Pops.RemoveAll(g => g.Species == 0); Assert.Equal(0, w.FoodEaters(0));
        // The shortage of last month was about people who are gone.
        Assert.Equal((Res.Ore, GovernorReason.Priority), w.Wanted(0, [1, 1, 100, 1], c));
    }

    [Theory, InlineData(0, 40), InlineData(1, 40), InlineData(2, 15), InlineData(3, 40)]
    public void Habitability_has_an_inclusive_floor(int species, int least)
    {
        var w = New(species); int p = w.Planets.Count; w.Systems[w.CapitalSystem(0)].Planets.Add(p);
        w.Planets.Add(new Planet { System = w.CapitalSystem(0), Habitability = least - 1 });
        var order = new Command(CommandKind.Colonize, 0, p); Assert.Equal(Refusal.BadTarget, w.Submit(order));
        w.Planets[p].Habitability++; Assert.Equal(Refusal.None, w.Submit(order));
    }

    [Fact] public void Only_hardy_people_settle_harsh_worlds_and_only_normal_worlds_raise_costs()
    {
        var w = New(2); w.Colonies[0].Pops.Add(new PopGroup { Species = 0, Amount = 20000 });
        Assert.Equal(370000, w.TechCost(0, 1)); var harsh = Settle(w, 15);
        Assert.Equal(2, Assert.Single(harsh.Pops).Species); Assert.Equal(370000, w.TechCost(0, 1));
        var normal = Settle(w, R.MinHabitability); Assert.Equal(0, Assert.Single(normal.Pops).Species);
        Assert.Equal(392200, w.TechCost(0, 1));
    }

    [Fact] public void Only_idle_ships_at_home_outside_a_siege_work()
    {
        var w = New(3); int home = w.CapitalSystem(0), away = w.CapitalSystem(1), next = w.Neighbour(0);
        w.AddFleet(0, home, 0, 1, 0); w.AddFleet(0, home, 1, 0, 0).Path.Add(next);
        w.AddFleet(0, away, 1, 0, 0); w.AddFleet(1, home, 1, 0, 0);
        Assert.Equal((2, 4), w.Crews(0)); Assert.Equal(2800, w.CrewOre(0));
        w.Systems[home].SiegeBy = 1; Assert.Equal((0, 4), w.Crews(0)); w.Systems[home].SiegeBy = -1;
        w.AddFleet(0, home, 8, 0, 0); Assert.Equal((4, 4), w.Crews(0));
        w.Systems[next].Owner = 0; Assert.Equal((8, 8), w.Crews(0)); Assert.Equal(11200, w.CrewOre(0));
        for (int i = 1; i < 4; i++) { w.AddFleet(i, w.CapitalSystem(i), 4, 0, 0); Assert.Equal((0, 0), w.Crews(i)); }
    }

    [Fact] public void Crews_deliver_ore_at_month_end()
    {
        var w = New(3).Alike(State.Watch); w.AddFleet(0, w.CapitalSystem(0), 0, 0, 1); var e = w.Empires[0];
        Array.Clear(w.Colonies[0].Facilities); w.Steps(R.DaysPerMonth - 1); Assert.Equal(400000, e.Stock[(int)Res.Ore]);
        w.Step(); Assert.Equal(407200, e.Stock[(int)Res.Ore]); Assert.Equal(7200, e.Income[(int)Res.Ore]);
    }

    [Theory, InlineData(0), InlineData(1), InlineData(2), InlineData(3)]
    public void Saving_during_mourning_preserves_four_hundred_days_of_bots(int species)
    {
        var w = New(species); int owner = (4 - species) % 4; w.War((owner + 1) % 4, owner); Lose(w, owner);
        w.Steps(R.MourningDays / 2); Assert.Equal(-20, w.Bonus(owner, Effect.Stability));
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum()); int until = w.Day + 400; var hashes = new Queue<ulong>();
        Game.Play(w, Game.Bots(4), until, x => hashes.Enqueue(x.Checksum()));
        Game.Play(loaded, Game.Bots(4), until, x => Assert.Equal(hashes.Dequeue(), x.Checksum())); Assert.Empty(hashes);
    }

    [Theory, InlineData("oneMind", 0), InlineData("none", 20)]
    public void A_trait_and_its_amount_belong_together(string trait, int amount)
    {
        string json = Env.ContentJson.Replace("\"trait\": \"oneMind\", \"amount\": 20", $"\"trait\": \"{trait}\", \"amount\": {amount}");
        Assert.Contains("trait", Assert.Throws<InvalidDataException>(() => Content.FromJson(json)).Message);
    }
}
