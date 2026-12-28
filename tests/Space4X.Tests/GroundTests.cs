using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class GroundTests
{
    private const int Farm = 0, Mine = 1, Reactor = 2, Institute = 3;

    /// <summary>A colony of the first empire on a world of the given kind, ruled by its player.</summary>
    private static (World W, Colony C) On(Ground ground, params int[] built)
    {
        var w = Env.New(); int id = w.Colonies.FindIndex(c => c.Owner == 0); var c = w.Colonies[id]; var p = w.Planets[c.Planet]; p.Ground = (int)ground; p.Size = 20; c.Policy = (int)Policy.Direct; c.Queue.Clear(); built.CopyTo(c.Facilities, 0); return (w, c);
    }

    private static int Accord(Ground g, params int[] f) => Env.New().Accord(g, f, 20);

    [Fact] public void Facilities_are_in_the_order_that_these_tests_expect() => Assert.Equal(["farm", "mine", "reactor", "institute"], Env.Content.Facilities.Select(f => f.Id));

    [Theory]
    [InlineData(Ground.Cradle, 100, 0, 9, 0, 0)]
    [InlineData(Ground.Ocean, 100, 4, 3, 2, 1), InlineData(Ground.Ocean, 0, 8, 1, 1, 0), InlineData(Ground.Ocean, 50, 6, 2, 1, 1)]
    [InlineData(Ground.Desert, 100, 0, 9, 1, 0), InlineData(Ground.Desert, 0, 4, 3, 2, 1), InlineData(Ground.Desert, 100, 0, 0, 0, 5)]
    [InlineData(Ground.Ice, 100, 2, 1, 1, 0), InlineData(Ground.Ice, 0, 2, 2, 0, 2), InlineData(Ground.Ice, 50, 3, 3, 1, 0), InlineData(Ground.Ice, 100, 0, 0, 4, 0)]
    [InlineData(Ground.Rock, 100, 2, 6, 1, 1), InlineData(Ground.Rock, 50, 7, 3, 0, 0)]
    [InlineData(Ground.Lava, 100, 1, 4, 4, 1), InlineData(Ground.Lava, 0, 5, 0, 0, 5)]
    [InlineData(Ground.Toxic, 100, 2, 2, 1, 5), InlineData(Ground.Toxic, 0, 5, 5, 0, 0)]
    [InlineData(Ground.Gas, 100, 1, 1, 4, 4), InlineData(Ground.Gas, 0, 5, 5, 0, 0)]
    [InlineData(Ground.Jungle, 100, 2, 2, 2, 2), InlineData(Ground.Jungle, 0, 5, 5, 5, 5), InlineData(Ground.Jungle, 50, 4, 4, 3, 3)]
    public void Every_nature_rewards_its_own_way_to_build(Ground ground, int accord, params int[] built) => Assert.Equal(accord, Accord(ground, built));

    [Fact] public void No_set_of_facilities_is_the_best_for_all()
    {
        int[] mixed = [3, 3, 2, 2], one = [0, 10, 0, 0]; Assert.True(Accord(Ground.Ocean, mixed) > Accord(Ground.Ocean, one)); Assert.True(Accord(Ground.Desert, one) > Accord(Ground.Desert, mixed));
    }

    [Theory, InlineData(Ground.Ocean), InlineData(Ground.Jungle), InlineData(Ground.Desert), InlineData(Ground.Ice), InlineData(Ground.Rock), InlineData(Ground.Lava), InlineData(Ground.Toxic), InlineData(Ground.Gas)]
    public void The_accord_stays_between_nothing_and_all_for_every_way_to_build(Ground ground)
    {
        var w = Env.New(); for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) for (int c = 0; c < 6; c++) for (int d = 0; d < 6; d++) Assert.InRange(w.Accord(ground, [a, b, c, d], 20), 0, 100);
        Assert.InRange(w.Accord(ground, [9, 9, 9, 9], 20), 0, 100); // more than there is room for, after a world shrinks
    }

    [Fact] public void The_accord_decides_what_the_facilities_make()
    {
        var r = Env.Content.Rules; var (w, c) = On(Ground.Desert, 0, 10, 0, 0); Assert.Equal(r.NatureHigh, w.Yield(c));
        (w, c) = On(Ground.Desert, 3, 3, 2, 2); Assert.Equal(r.NatureLow, w.Yield(c)); (w, c) = On(Ground.Lava, 0, 5, 5, 0); Assert.Equal(r.HarshHigh, w.Yield(c));
        (w, c) = On(Ground.Desert, 1, 1, 0, 0); Assert.Equal(100, w.Yield(c)); // too young to be judged
        (w, c) = On(Ground.Cradle, 0, 10, 0, 0); Assert.Equal(100, w.Yield(c));
    }

    [Fact] public void A_month_brings_more_where_the_world_agrees()
    {
        long Ore(Ground g) { var (w, c) = On(g, 1, 8, 1, 0); w.Steps(Env.Content.Rules.DaysPerMonth); return c.LastOutput[(int)Res.Ore]; }
        long plain = Ore(Ground.Cradle), desert = Ore(Ground.Desert), ocean = Ore(Ground.Ocean); Assert.True(plain > 0); Assert.True(desert > plain && plain > ocean, $"{desert} > {plain} > {ocean}");
    }

    [Fact] public void Only_a_jungle_feeds_people_without_a_facility_and_only_on_wild_ground()
    {
        var (w, c) = On(Ground.Jungle, 1, 0, 0, 0); c.Pops[0].Amount = 30_000; long jobs = Env.Content.Facilities[Farm].Jobs, people = c.Population; Assert.Equal(Math.Min(people - jobs, 19L * Env.Content.Rules.ForestPeople), w.Foresters(c)); Assert.True(w.Foresters(c) > 0);
        c.Facilities[Farm] = 20; Assert.Equal(0, w.Foresters(c)); (w, c) = On(Ground.Ocean, 1, 0, 0, 0); c.Pops[0].Amount = 30_000; Assert.Equal(0, w.Foresters(c));
        (w, c) = On(Ground.Jungle, 5, 0, 0, 0); c.Pops[0].Amount = 1; Assert.Equal(0, w.Foresters(c)); // never fewer than nobody
    }

    [Fact] public void A_governor_leaves_the_forest_standing()
    {
        var (w, c) = On(Ground.Jungle, 2, 1, 1, 0); c.Pops[0].Amount = 200_000; c.Policy = (int)Policy.Industry; c.Budget = c.Funds = 1_000_000;
        for (int m = 0; m < 60; m++) { w.Empires[0].Stock[(int)Res.Ore] = 1_000_000; w.Empires[0].Stock[(int)Res.Power] = 1_000_000; c.Funds = 1_000_000; w.Steps(30); }
        int leave = Env.Content.Rules.ForestLeave; Assert.True((20 - c.Built) * 100 >= 20 * leave, $"{c.Built} of 20"); Assert.Equal((int)GovernorReason.Wild, c.LastReason);
    }

    [Fact] public void What_a_preview_says_is_what_comes()
    {
        var (w, c) = On(Ground.Ice, 3, 3, 1, 0); int more = w.AccordWith(c, Reactor), less = w.AccordWith(c, Farm, -1), now = w.Accord(c); Assert.True(more > now && less > now);
        c.Facilities[Reactor]++; Assert.Equal(more, w.Accord(c)); c.Facilities[Reactor]--; c.Facilities[Farm]--; Assert.Equal(less, w.Accord(c)); c.Facilities[Farm]++;
        c.Queue.Add(new Order { Def = Reactor, DaysLeft = 5 }); Assert.Equal(w.Accord(Ground.Ice, [3, 3, 3, 0], 20), w.AccordWith(c, Reactor)); // what is ordered counts too
    }

    [Fact] public void A_facility_can_be_taken_down_only_by_who_rules_there_and_the_last_one_stays()
    {
        var (w, c) = On(Ground.Desert, 1, 2, 0, 0); int id = w.Colonies.IndexOf(c); long ore = w.Empires[0].Stock[(int)Res.Ore]; Command Clear(int f, int who = 0) => new(CommandKind.ClearSite, who, id, f);
        var before = w.Checksum(); Assert.Equal(Refusal.None, w.Check(Clear(Farm))); Assert.Equal(before, w.Checksum()); // asking changes nothing
        Assert.Equal(Refusal.BadTarget, w.Submit(Clear(Reactor))); Assert.Equal(Refusal.BadTarget, w.Submit(Clear(-1))); Assert.Equal(Refusal.BadTarget, w.Submit(Clear(4))); Assert.NotEqual(Refusal.None, w.Submit(Clear(Farm, 1)));
        c.Policy = (int)Policy.Growth; Assert.Equal(Refusal.NotAllowed, w.Submit(Clear(Farm))); c.Policy = (int)Policy.Direct;
        Assert.Equal(Refusal.None, w.Submit(Clear(Farm))); Assert.Equal(ore, w.Empires[0].Stock[(int)Res.Ore]); Assert.Equal(Refusal.None, w.Submit(Clear(Mine))); Assert.Equal(Refusal.NotAllowed, w.Submit(Clear(Mine))); Assert.Equal(1, c.Built);
    }

    [Fact] public void Homes_are_cradles_and_a_galaxy_has_every_kind()
    {
        var w = new World(Env.Content, new Setup(5, 200, 6, FirstPast: Setup.NoPasts)); foreach (var e in w.Empires) Assert.Equal((int)Ground.Cradle, w.Planets[w.Colonies[e.Capital].Planet].Ground);
        Assert.Equal(Enum.GetValues<Ground>().Order(), w.Planets.Select(p => (Ground)p.Ground).Distinct().Order()); Assert.Equal(w.Empires.Count, w.Planets.Count(p => p.Ground == 0));
        Assert.All(w.Planets.Where(p => p.Habitability < 40), p => Assert.True(p.Ground >= (int)Ground.Ice)); Assert.All(w.Planets.Where(p => p.Habitability >= 55 && p.Ground != 0), p => Assert.True(p.Ground <= (int)Ground.Ice));
    }

    [Fact] public void The_nature_is_saved_with_the_game()
    {
        var w = new World(Env.Content, new Setup(5, 60, 3, FirstPast: Setup.NoPasts)); using var s = new MemoryStream(); SaveGame.Write(s, w); s.Position = 0; var again = SaveGame.Read(s, Env.Content); Assert.Equal(w.Planets.Select(p => p.Ground), again.Planets.Select(p => p.Ground)); Assert.Equal(w.Checksum(), again.Checksum());
    }

    [Theory, InlineData("en"), InlineData("es")]
    public void Every_nature_says_what_it_wants(string language)
    {
        string before = Texts.Language;
        try { Texts.Language = language; var said = Enum.GetValues<Ground>().Select(g => GroundTexts.Text(g, Env.Content.Rules)).ToArray(); Assert.Equal(said.Length, said.Distinct().Count()); Assert.All(said, t => Assert.DoesNotContain("{", t)); Assert.All(Enum.GetValues<Ground>(), g => Assert.NotEmpty(Texts.Get("ground." + g))); }
        finally { Texts.Language = before; }
    }
}
