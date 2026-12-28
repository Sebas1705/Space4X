using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public static class Env
{
    public static string ContentJson { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "content", "core.json"));
    public static Content Content { get; } = Host.SimHost.LoadContent();
    /// <summary>A world without pasts where every empire is a Ledger, the state that touches the fewest rules, so that a test of something else measures only that.</summary>
    public static World New(ulong seed = 1, int systems = 40, int empires = 2) => Alike(new(Content, new Setup(seed, systems, empires, FirstPast: Setup.NoPasts)));
    /// <summary>All empires ruled in the same way.</summary>
    public static World Alike(this World w, State state = State.Ledger) { foreach (var e in w.Empires) { e.State = (int)state; e.Temper = 0; } return w; }
    public static World Played(int days, ulong seed = 1, int systems = 60, int empires = 3) => Game.Play(new World(Content, new Setup(seed, systems, empires)), Game.Bots(empires), days);
    public static void Steps(this World w, int days) { for (int i = 0; i < days; i++) w.Step(); }
    public static int CapitalSystem(this World w, int e) => w.SystemOf(w.Empires[e].Capital);
    public static Fleet AddFleet(this World w, int owner, int system, params int[] ships)
    {
        var f = new Fleet { Id = w.NextFleet++, Owner = owner, System = system, Supply = w.Content.Rules.SupplyDays, Ships = ships, Damage = new long[ships.Length] };
        w.Fleets.Add(f); return f;
    }
    /// <summary>Gives a system next to the capital of an empire to it, or finds one that already is.</summary>
    public static int Neighbour(this World w, int e) => w.Systems[w.CapitalSystem(e)].Lanes[0];
    /// <summary>A war without a goal: it ends by the losses, by the years or at the table.</summary>
    public static void War(this World w, int a, int b) { Assert.Equal(Refusal.None, w.Submit(new(CommandKind.DeclareWar, a, b, (int)Aim.Silence))); w.Empires[a].Goals.Clear(); w.Empires[b].Goals.Clear(); }
}

public class DeterminismTests
{
    // The same number must come out on Windows and Linux. Update it only when a change of rules or content is intended.
    private const ulong Golden = 0x1D16FD7AB0C6E74D;

    [Fact] public void Golden_game_has_the_expected_checksum() => Assert.Equal(Golden.ToString("X16"), Env.Played(60 * 360, 12345, 100, 4).Checksum().ToString("X16"));

    [Fact] public void Same_seed_gives_the_same_game_and_another_seed_does_not()
    {
        Assert.Equal(Env.Played(9000).Checksum(), Env.Played(9000).Checksum());
        Assert.NotEqual(Env.Played(9000).Checksum(), Env.Played(9000, seed: 2).Checksum());
    }

    [Fact] public void Games_played_at_the_same_time_do_not_disturb_each_other()
    {
        ulong alone = Env.Played(7200).Checksum(); var many = new ulong[6];
        Parallel.For(0, many.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => many[i] = Env.Played(7200).Checksum());
        Assert.All(many, m => Assert.Equal(alone, m));
    }

    [Fact] public void Replaying_the_commands_without_bots_gives_the_same_world()
    {
        var w = Env.Played(18000);
        Assert.True(w.Log.Count > 500);
        Assert.Equal(w.Checksum(), World.Replay(Env.Content, new Setup(1, 60, 3), w.Log, w.Day).Checksum());
    }

    [Fact] public void A_replay_that_diverges_says_so() =>
        Assert.Throws<InvalidOperationException>(() => World.Replay(Env.Content, new Setup(1, 60, 3), [(5, new Command(CommandKind.Colonize, 0, -1))], 10));

    [Theory, InlineData(1), InlineData(3607), InlineData(12001), InlineData(20011)]
    public void Saving_and_loading_at_any_day_does_not_change_the_game(int day)
    {
        var w = Env.Played(day); using var m = new MemoryStream();
        SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, Env.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum());
        Assert.Equal(Game.Play(w, Game.Bots(3), day + 5000).Checksum(), Game.Play(loaded, Game.Bots(3), day + 5000).Checksum());
    }
}

public class SaveTests
{
    private static byte[] Bytes(World w) { using var m = new MemoryStream(); SaveGame.Write(m, w); return m.ToArray(); }
    private static World Load(byte[] b, Content? c = null) => SaveGame.Read(new MemoryStream(b), c ?? Env.Content);

    [Fact] public void Saves_to_a_file_and_replaces_the_previous_one()
    {
        string dir = Directory.CreateTempSubdirectory("space4x").FullName, path = Path.Combine(dir, "a.sav");
        try
        {
            var w = Env.New(); SaveGame.Write(path, w); w.Steps(40); SaveGame.Write(path, w);
            Assert.Equal(40, SaveGame.Read(path, Env.Content).Day); Assert.Single(Directory.GetFiles(dir));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact] public void Damaged_or_foreign_files_are_refused()
    {
        var good = Bytes(Env.Played(2000));
        Assert.ThrowsAny<IOException>(() => Load(good[..(good.Length / 2)])); Assert.ThrowsAny<IOException>(() => Load([]));
        Assert.Throws<InvalidDataException>(() => Load(new byte[64]));
        for (int i = 0; i < good.Length; i += Math.Max(1, good.Length / 60))
        {
            var bad = (byte[])good.Clone(); bad[i] ^= 0x55;
            Assert.True(Record.Exception(() => Load(bad)) is IOException or InvalidDataException, $"byte {i} was not checked");
        }
    }

    [Fact] public void A_save_from_another_version_or_content_is_refused()
    {
        var b = Bytes(Env.New()); b[4]++;
        Assert.Contains("not supported", Assert.Throws<InvalidDataException>(() => Load(b)).Message);
        var other = Content.FromJson(Env.ContentJson.Replace("\"claimDays\": 150", "\"claimDays\": 151"));
        Assert.Contains("other content", Assert.Throws<InvalidDataException>(() => Load(Bytes(Env.New()), other)).Message);
    }
}

public class ContentTests
{
    [Fact] public void Line_endings_and_spaces_do_not_change_the_hash() => Assert.Equal(Content.FromJson(Env.ContentJson).Hash, Content.FromJson(Env.ContentJson.Replace("\n", "\r\n  ")).Hash);

    [Theory]
    [InlineData("\"requires\": [\"closed_ecology\"]", "\"requires\": [\"nothing\"]", "require")]
    [InlineData("\"id\": \"arc\"", "\"id\": \"needle\"", "repeated")]
    [InlineData("\"strongAgainst\": \"arc\"", "\"strongAgainst\": \"ghost\"", "unknown ship")]
    [InlineData("\"output\": \"ore\"", "\"output\": \"power\"", "every resource")]
    [InlineData("\"claimDays\": 150", "\"claimDays\": 0", "positive")]
    [InlineData("\"claimDays\": 150,", "", "claimDays")]
    [InlineData("\"claimDays\": 150", "\"claimDayz\": 150", "claimDayz")]
    [InlineData("\"effect\": \"food\"", "\"effect\": \"magic\"", "Invalid content")]
    public void Mistakes_are_reported(string from, string to, string message)
    {
        int i = Env.ContentJson.IndexOf(from, StringComparison.Ordinal); Assert.True(i >= 0);
        string json = Env.ContentJson[..i] + to + Env.ContentJson[(i + from.Length)..];
        Assert.Contains(message, Assert.Throws<InvalidDataException>(() => Content.FromJson(json)).Message);
    }
}

public class GalaxyTests
{
    [Fact] public void A_thousand_galaxies_are_connected_and_fair()
    {
        Parallel.For(1, 1001, new ParallelOptions { MaxDegreeOfParallelism = 4 }, seed =>
        {
            int empires = 1 + seed % 8, systems = empires * 4 + seed % 90;
            var w = new World(Env.Content, new Setup((ulong)seed, systems, empires, FirstPast: Setup.NoPasts));
            Assert.Equal(systems, w.Systems.Count); Assert.Equal(empires, w.Systems.Count(s => s.Owner >= 0));
            Assert.All(w.Jumps(0), d => Assert.True(d < 99));
            for (int i = 0; i < systems; i++) Assert.All(w.Systems[i].Lanes, v => { Assert.NotEqual(i, v); Assert.Contains(i, w.Systems[v].Lanes); });
            Assert.All(w.Systems, s => Assert.Equal(s.Lanes.Count, s.Lanes.Distinct().Count()));
            Assert.Empty(w.Problems());
        });
    }

    [Theory, InlineData(0, 1), InlineData(100, 0), InlineData(100, 17), InlineData(15, 4), InlineData(2001, 2)]
    public void Impossible_setups_are_refused(int systems, int empires) => Assert.Throws<ArgumentException>(() => new World(Env.Content, new Setup(1, systems, empires, FirstPast: Setup.NoPasts)));
}

public class CommandTests
{
    [Fact] public void Refused_commands_change_nothing()
    {
        var w = Env.Played(6000); ulong before = w.Checksum(); int log = w.Log.Count, refused = 0;
        int[] values = [int.MinValue, -1, 0, 1, 7, 50, 99, 1000, int.MaxValue];
        foreach (var kind in Enum.GetValues<CommandKind>()) foreach (int e in values) foreach (int a in values) foreach (int b in values)
        {
            if (w.Submit(new(kind, e, a, b, -5)) != Refusal.None) { refused++; Assert.Equal(before, w.Checksum()); }
            else { log++; before = w.Checksum(); }
        }
        Assert.True(refused > 5000); Assert.Equal(log, w.Log.Count); Assert.Empty(w.Problems());
        Assert.Equal(Refusal.BadTarget, w.Submit(new((CommandKind)99, 0)));
    }

    [Fact] public void Checking_an_order_gives_the_answer_of_giving_it_and_changes_nothing()
    {
        var w = Env.Played(9000); int[] values = [-1, 0, 1, 2, 3, 5, 8, 13, 21, 34, 50, 59, 99]; int accepted = 0;
        foreach (var kind in Enum.GetValues<CommandKind>()) for (int e = 0; e < 3; e++)
            foreach (int a in values.Concat(w.Fleets.Select(f => f.Id)).ToArray()) foreach (int b in values)
            {
                var c = new Command(kind, e, a, b, 10); ulong before = w.Checksum(); var answer = w.Check(c); Assert.Equal(before, w.Checksum());
                Assert.Equal(answer, w.Submit(c)); if (answer == Refusal.None) accepted++;
            }
        Assert.True(accepted > 100, $"only {accepted}"); Assert.Empty(w.Problems());
    }

    [Fact] public void Nobody_commands_what_belongs_to_others()
    {
        var w = Env.New(); int theirs = w.Empires[1].Capital; var f = w.AddFleet(1, w.CapitalSystem(1), 5, 0, 0);
        Assert.Equal(Refusal.NotYours, w.Submit(new(CommandKind.BuildFacility, 0, theirs)));
        Assert.Equal(Refusal.NotYours, w.Submit(new(CommandKind.SetGovernor, 0, theirs, 1, 1)));
        Assert.Equal(Refusal.NotYours, w.Submit(new(CommandKind.BuildShip, 0, theirs)));
        Assert.Equal(Refusal.NotYours, w.Submit(new(CommandKind.Move, 0, f.Id, 0)));
    }

    [Fact] public void Building_costs_ore_takes_time_and_needs_room()
    {
        var w = Env.New(); int c = w.Empires[0].Capital; var def = Env.Content.Facilities[0]; long ore = w.Empires[0].Stock[1];
        int had = w.Colonies[c].Facilities[0];
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.BuildFacility, 0, c)));
        Assert.Equal(ore - def.Cost, w.Empires[0].Stock[1]);
        w.Steps(def.Days - 1); Assert.Equal(had, w.Colonies[c].Facilities[0]);
        w.Steps(1); Assert.Equal(had + 1, w.Colonies[c].Facilities[0]);
        w.Empires[0].Stock[1] = 100_000_000;
        for (int i = 0; i < World.MaxQueue; i++) Assert.Equal(Refusal.None, w.Submit(new(CommandKind.BuildFacility, 0, c)));
        Assert.Equal(Refusal.Busy, w.Submit(new(CommandKind.BuildFacility, 0, c)));
        w.Colonies[c].Queue.Clear(); w.Colonies[c].Facilities[0] += w.FreeSites(w.Colonies[c]);
        Assert.Equal(Refusal.Full, w.Submit(new(CommandKind.BuildFacility, 0, c)));
        w.Colonies[c].Facilities[0] = 1; w.Empires[0].Stock[1] = def.Cost - 1;
        Assert.Equal(Refusal.NoFunds, w.Submit(new(CommandKind.BuildFacility, 0, c)));
    }

    [Fact] public void Expansion_goes_survey_then_claim_then_colonize()
    {
        var w = Env.New(systems: 60); var r = Env.Content.Rules; w.Empires[0].Stock[1] = 900_000;
        int near = w.Neighbour(0), far = Enumerable.Range(0, 60).First(s => w.JumpsFromCapital(0, s) == 2);
        Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.Claim, 0, far)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Survey, 0, far)));
        Assert.Equal(Refusal.Busy, w.Submit(new(CommandKind.Survey, 0, far)));
        w.Steps(r.SurveyDays); Assert.True(w.Empires[0].Surveyed[far]);
        Assert.Equal(Refusal.OutOfReach, w.Submit(new(CommandKind.Claim, 0, far)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Claim, 0, near)));
        w.Steps(r.ClaimDays); Assert.Equal(0, w.Systems[near].Owner);
        int p = w.Planets.Count; w.Planets.Add(new Planet { System = near, Size = 10, Habitability = 80, Richness = [100, 100, 100, 100] }); w.Systems[near].Planets.Add(p);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Colonize, 0, p)));
        w.Steps(r.ColonizeDays); Assert.Equal(0, w.Colonies[w.Planets[p].Colony].Owner);
    }

    [Fact] public void The_first_of_two_claims_wins_and_the_other_gets_its_ore_back()
    {
        var w = Env.New(); int s = w.Neighbour(0); long ore = w.Empires[0].Stock[1];
        w.Submit(new(CommandKind.Claim, 0, s)); w.Systems[s].Owner = 1;
        w.Empires[0].Projects[0].DaysLeft = 1; long before = w.Empires[0].Stock[1]; w.Steps(1);
        Assert.Equal(1, w.Systems[s].Owner); Assert.True(w.Empires[0].Stock[1] >= before + Env.Content.Rules.ClaimCost);
    }
}

public class ColonyTests
{
    [Fact] public void A_conquered_colony_keeps_its_people_and_half_turn_autonomist()
    {
        var w = Env.New(); int s = w.CapitalSystem(1); var c = w.Colonies[w.Empires[1].Capital]; long people = c.Population;
        w.War(0, 1); w.AddFleet(0, s, 10, 0, 0); w.Systems[s].SiegeBy = 0; w.Systems[s].Siege = w.SiegeNeeded(s) - 1;
        w.Step();
        Assert.Equal(0, c.Owner); Assert.Equal(0, w.Systems[s].Owner); Assert.Equal(people, c.Population);
        Assert.Equal(people / 2, c.Pops.Single(g => g.Leaning == (int)Leaning.Autonomist).Amount);
    }

    [Fact] public void Settlers_leave_the_largest_colony()
    {
        var w = Env.New(); int s = w.CapitalSystem(0), p = w.Planets.Count; var home = w.Colonies[w.Empires[0].Capital];
        w.Planets.Add(new Planet { System = s, Size = 10, Habitability = 80, Richness = [100, 100, 100, 100] }); w.Systems[s].Planets.Add(p);
        w.Submit(new(CommandKind.Colonize, 0, p)); w.Empires[0].Projects[0].DaysLeft = 1; long before = home.Population; w.Step();
        Assert.Equal(before - Env.Content.Rules.ColonyPops, home.Population);
        Assert.Equal(Env.Content.Rules.ColonyPops, w.Colonies[w.Planets[p].Colony].Population);
    }

    [Fact] public void An_empire_reduced_to_nothing_can_build_its_economy_again()
    {
        var w = Env.New(); var e = w.Empires[0]; var c = w.Colonies[e.Capital];
        Array.Clear(e.Stock); Array.Clear(c.Facilities);
        w.Submit(new(CommandKind.SetGovernor, 0, e.Capital, (int)Policy.Science, 50_000));
        w.Steps(360 * 30);
        Assert.True(c.Facilities[Env.Content.FacilityFor[(int)Res.Ore]] > 0); Assert.True(e.Income[(int)Res.Ore] > Env.Content.Rules.ColonyBaseOre); Assert.True(c.Built >= 4);
    }

    [Fact] public void Governors_follow_their_policy_and_budget()
    {
        int[] Built(Policy p, int budget)
        {
            var w = Env.New(); var e = w.Empires[0]; w.Submit(new(CommandKind.SetGovernor, 0, e.Capital, (int)p, budget));
            for (int d = 0; d < 360 * 25; d++) { e.Stock[0] = e.Stock[1] = e.Stock[2] = 900_000; w.Step(); }
            return w.Colonies[e.Capital].Facilities;
        }
        int ore = Env.Content.FacilityFor[1], lab = Env.Content.FacilityFor[3];
        var industry = Built(Policy.Industry, 60_000); var science = Built(Policy.Science, 60_000);
        Assert.True(industry[ore] > science[ore]); Assert.True(science[lab] > industry[lab]);
        Assert.Equal(7, Built(Policy.Industry, 0).Sum()); // no budget: nothing new
    }

    [Fact] public void A_governor_explains_itself_and_leaves_no_room_for_manual_orders()
    {
        var w = Env.New(); int c = w.Empires[0].Capital;
        w.Submit(new(CommandKind.SetGovernor, 0, c, (int)Policy.Growth, 100)); w.Steps(35);
        Assert.NotEqual((int)GovernorReason.None, w.Colonies[c].LastReason);
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.BuildFacility, 0, c)));
        long funds = w.Colonies[c].Funds, ore = w.Empires[0].Stock[1]; Assert.True(funds > 0);
        w.Submit(new(CommandKind.SetGovernor, 0, c)); Assert.Equal(ore + funds, w.Empires[0].Stock[1]);
    }

    [Fact] public void Hunger_shrinks_a_colony_but_never_empties_it()
    {
        var w = Env.New(); var e = w.Empires[0]; var c = w.Colonies[e.Capital]; Array.Clear(c.Facilities); long before = c.Population;
        for (int d = 0; d < 360 * 60; d++) { e.Stock[2] = 0; w.Step(); }
        Assert.InRange(c.Population, 400, before / 2); Assert.True(c.Stability < 80);
    }

    [Fact] public void Stores_have_a_limit()
    {
        var w = Env.New(); w.Empires[0].Stock[0] = 50_000_000; w.Steps(60); Assert.True(w.Empires[0].Stock[0] <= w.Storage(0) + 100_000);
    }
}

public class WarTests
{
    private static (World W, int Place) Arena(ulong seed = 1)
    {
        var w = Env.New(seed); w.War(0, 1);
        int place = Enumerable.Range(0, w.Systems.Count).First(s => w.Systems[s].Owner < 0); return (w, place);
    }

    private static int Left(World w, int e) => w.Fleets.Where(f => f.Owner == e).Sum(f => w.FleetSize(f));

    [Fact] public void Each_ship_beats_the_one_it_is_strong_against_at_equal_cost()
    {
        for (int t = 0; t < Env.Content.Ships.Length; t++)
        {
            int prey = Env.Content.Prey[t], wins = 0;
            for (ulong seed = 1; seed <= 11; seed++)
            {
                var (w, s) = Arena(seed); const int budget = 1_440_000; // small enough for every ship to fire
                int[] a = [0, 0, 0], b = [0, 0, 0]; a[t] = budget / Env.Content.Ships[t].Cost; b[prey] = budget / Env.Content.Ships[prey].Cost;
                w.AddFleet(0, s, a); w.AddFleet(1, s, b);
                for (int d = 0; d < 100 && Left(w, 0) > 0 && Left(w, 1) > 0; d++) w.Step();
                if (Left(w, 0) > Left(w, 1)) wins++;
            }
            Assert.True(wins >= 9, $"{Env.Content.Ships[t].Id} won only {wins} of 11");
        }
    }

    [Fact] public void Ships_beyond_the_command_width_do_not_add_damage()
    {
        long Hurt(int ships)
        {
            var (w, s) = Arena(); w.AddFleet(0, s, ships, 0, 0); var target = w.AddFleet(1, s, 0, 0, 1000); w.Step();
            return target.Damage[2] + (1000 - target.Ships[2]) * Env.Content.Ships[2].Hull * 100L;
        }
        int width = Env.Content.Rules.CommandWidth;
        Assert.True(Hurt(width) > Hurt(width / 2) * 3 / 2); Assert.InRange(Hurt(width * 5) * 100 / Hurt(width), 98, 102);
    }

    [Fact] public void A_battle_between_equals_lasts_weeks_so_help_can_arrive()
    {
        var (w, s) = Arena(); w.AddFleet(0, s, 40, 0, 0); w.AddFleet(1, s, 40, 0, 0); int days = 0;
        while (Left(w, 0) > 0 && Left(w, 1) > 0 && days < 1000) { w.Step(); days++; }
        Assert.InRange(days, 14, 120);
    }

    [Fact] public void A_fleet_without_supply_wears_out_and_one_at_home_does_not()
    {
        var (w, s) = Arena(); var far = w.AddFleet(0, s, 30, 0, 0); w.Systems[s].Lanes.ForEach(v => { if (w.Systems[v].Owner == 0) w.Systems[v].Owner = -1; });
        var home = w.AddFleet(0, w.CapitalSystem(0), 30, 0, 0); w.Empires[0].Stock[0] = 900_000;
        w.Steps(Env.Content.Rules.SupplyDays + 200);
        Assert.True(far.Ships[0] < 25, $"{far.Ships[0]} left"); Assert.Equal(30, home.Ships[0]); Assert.Equal(Env.Content.Rules.SupplyDays, home.Supply);
    }

    [Fact] public void Taking_the_last_colony_ends_an_empire()
    {
        var w = Env.New(); w.War(0, 1); w.AddFleet(0, w.CapitalSystem(1), 100, 0, 0);
        for (int d = 0; d < 400 && w.Empires[1].Alive; d++) { w.Empires[0].Stock[0] = 900_000; w.Step(); }
        Assert.False(w.Empires[1].Alive); Assert.Empty(w.Problems()); w.Steps(40);
        Assert.Equal(0, w.Winner); Assert.Contains(w.Events, x => x.Kind == EventKind.Victory);
        Assert.Contains(w.Colonies[w.Empires[1].Capital].Pops, g => g.Leaning == (int)Leaning.Autonomist);
        Assert.Equal(Refusal.NotYours, w.Submit(new(CommandKind.OfferPeace, 1, 0)));
    }

    [Fact] public void Borders_are_closed_in_peace()
    {
        var w = Env.New(); var f = w.AddFleet(0, w.CapitalSystem(0), 1, 0, 0);
        Assert.Equal(Refusal.OutOfReach, w.Submit(new(CommandKind.Move, 0, f.Id, w.CapitalSystem(1))));
        w.War(0, 1); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Move, 0, f.Id, w.CapitalSystem(1))));
    }

    [Fact] public void Peace_needs_both_sides_sends_fleets_home_and_starts_a_truce()
    {
        var w = Env.New(); w.War(0, 1); var f = w.AddFleet(0, w.CapitalSystem(1), 1, 0, 0);
        w.Submit(new(CommandKind.OfferPeace, 0, 1)); Assert.True(w.AtWar(0, 1));
        w.Submit(new(CommandKind.OfferPeace, 1, 0)); Assert.False(w.AtWar(0, 1)); Assert.False(w.AtWar(1, 0));
        Assert.Equal(w.CapitalSystem(0), f.Path[^1]); w.Steps(700); Assert.Equal(w.CapitalSystem(0), f.System);
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 1, 0, (int)Aim.Silence)));
        w.Steps(Env.Content.Rules.TruceDays); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.DeclareWar, 1, 0, (int)Aim.Silence)));
    }

    [Fact] public void Wars_end_by_themselves()
    {
        var w = Env.New(); w.War(0, 1); w.Steps(Env.Content.Rules.MaxWarDays + 31); Assert.False(w.AtWar(0, 1));
    }

    [Fact] public void Splitting_and_joining_keeps_every_ship()
    {
        var w = Env.New(); var f = w.AddFleet(0, w.CapitalSystem(0), 11, 7, 5); f.Damage = [100, 200, 300];
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Split, 0, f.Id, 40)));
        var g = w.Fleets.Single(x => x != f); Assert.Equal(new[] { 4, 2, 2 }, g.Ships); Assert.Equal(new[] { 7, 5, 3 }, f.Ships);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Merge, 0, f.Id, g.Id)));
        Assert.Equal(new[] { 11, 7, 5 }, f.Ships); Assert.Equal(new long[] { 100, 200, 300 }, f.Damage); Assert.Single(w.Fleets);
    }

    [Fact] public void A_moving_fleet_that_changes_its_mind_first_arrives()
    {
        var w = Env.New(); int home = w.CapitalSystem(0), next = w.Neighbour(0); var f = w.AddFleet(0, home, 1, 0, 0);
        w.Submit(new(CommandKind.Move, 0, f.Id, next)); w.Step(); Assert.True(f.DaysToNext > 0);
        w.Submit(new(CommandKind.Move, 0, f.Id, home)); Assert.Equal(new[] { next, home }, f.Path);
        w.Steps(200); Assert.Equal(home, f.System); Assert.False(f.Moving);
    }
}

public class LongGameTests(Xunit.Abstractions.ITestOutputHelper output)
{
    [Fact] public void Peaceful_fleets_spread_out_and_gather_where_there_is_room()
    {
        var w = Env.New(empires: 1); int home = w.CapitalSystem(0);
        var nearby = Enumerable.Range(0, w.Systems.Count).Where(s => s != home).OrderBy(s => w.JumpsFromCapital(0, s)).Take(3).ToArray();
        foreach (int s in nearby) w.Systems[s].Owner = 0;
        for (int i = 0; i < 6; i++) w.AddFleet(0, home, 40, 0, 0);
        w.AddFleet(0, nearby[1], 5, 0, 0); w.AddFleet(0, nearby[2], 5, 0, 0);

        Game.Play(w, [new Bot(0, new Style(Peaceful: true), Duties.Fleets)], 360, x => x.Empires[0].Stock[(int)Res.Power] = 900_000);
        Assert.Equal(w.SupplyLimit(0, home), w.Fleets.Where(f => f.System == home).Sum(w.FleetSize));
        Assert.Equal(250, w.Fleets.Sum(w.FleetSize));
        Assert.Contains(w.Fleets, f => w.FleetSize(f) == 10);
        Assert.DoesNotContain(w.Log, x => x.Command.Kind == CommandKind.Move && x.Day >= 180);
        Assert.All(w.Fleets, f => { Assert.False(f.Moving); Assert.True(f.Supply > 0); });
    }

    [Fact] public void Idle_fleets_in_own_systems_rarely_run_out_of_supply()
    {
        long empty = 0, total = 0;
        for (ulong seed = 1; seed <= 4; seed++)
            Game.Play(Env.New(seed, 100, 4), Game.Bots(4), 80 * 360, w =>
            {
                foreach (var f in w.Fleets) if (!f.Moving && w.Systems[f.System].Owner == f.Owner)
                {
                    int size = w.FleetSize(f); total += size;
                    if (f.Supply == 0) empty += size;
                }
            });
        output.WriteLine($"{empty}/{total} idle fleet-size-days without supply ({(double)empty / total:P3})");
        Assert.True(empty * 100 < total);
    }

    [Fact] public void Bot_games_stay_healthy() => Parallel.For(1, 13, new ParallelOptions { MaxDegreeOfParallelism = 4 }, seed =>
    {
        int empires = 2 + seed % 5; var w = Env.New((ulong)seed, 30 + seed * 10, empires);
        Game.Play(w, Game.Bots(empires, new Style(Delegate: seed % 2 == 0, Concentrate: seed % 3 == 0)), 200 * 360, x => { if (x.Day % 90 == 0) Assert.Empty(x.Problems()); });
    });
}

[Collection("Host")]
public class HostTests
{
    private static void Wait(Func<bool> ready) { var t = System.Diagnostics.Stopwatch.StartNew(); while (!ready()) { Assert.True(t.Elapsed.TotalSeconds < 20, "timed out"); Thread.Sleep(5); } }

    private static World Inside(string path) { using var f = File.OpenRead(path); f.Position = 24; return SaveGame.Read(f, Env.Content); } // after the header of the host

    [Fact] public void A_player_who_delegates_everything_plays_like_a_bot()
    {
        string path = Path.GetTempFileName(); File.Delete(path);
        try
        {
            using var h = new Host.SimHost(new Setup(3, 60, 3), 0, Duties.All) { AutoPause = false };
            h.Speed = 4; Wait(() => h.Current.Day > 12000); h.Speed = 0; h.Save(path); Wait(() => File.Exists(path));
            var w = Inside(path); Assert.Equal(Game.Play(new World(Env.Content, new Setup(3, 60, 3, Player: 0)), Game.Bots(3), w.Day).Checksum(), w.Checksum());
        }
        finally { File.Delete(path); }
    }

    [Fact] public void An_idle_player_survives_the_program_and_the_game_goes_on_after_a_defeat()
    {
        using var h = new Host.SimHost(new Setup(2, 60, 4), 0); h.Speed = 4;
        Wait(() => { h.Speed = 4; return h.Current.Day > 60 * 360; });
        Assert.Null(h.Error); Assert.Contains(h.Alerts, a => a.Kind == EventKind.WarDeclared && a.A == 0);
    }

    [Fact] public void Orders_of_the_player_work_while_paused_and_refusals_are_reported()
    {
        using var h = new Host.SimHost(new Setup(5, 60, 3, FirstPast: Setup.NoPasts), 0); int next = h.Current.Lanes.Select(l => l.A == h.Current.Me!.Capital ? l.B : l.B == h.Current.Me.Capital ? l.A : -1).First(x => x >= 0);
        var claim = new Command(CommandKind.Claim, 0, next); h.Focus(next); Wait(() => h.Current.Options.ContainsKey(claim)); Assert.Equal(Refusal.None, h.Current.Can(claim));
        h.Submit(claim); Wait(() => h.Current.Me!.Projects.Length == 1); Assert.Equal(Refusal.Busy, h.Current.Can(claim));
        h.Submit(claim); Wait(() => !h.Refused.IsEmpty); Assert.True(h.Refused.TryDequeue(out var r)); Assert.Equal(Refusal.Busy, r.Refusal);
        h.OrderShips(0, 2); Wait(() => h.Current.Colonies[0].Queue.Length == 2);
        h.Delegate(Duties.Research, true); h.Delegate(Duties.Fleets, true); h.Delegate(Duties.Research, false); Wait(() => h.Current.Duties == Duties.Fleets); // quick changes do not undo each other
        h.GovernAll(Policy.Industry, 20_000); Wait(() => h.Current.Colonies[0].Policy == Policy.Industry); Assert.Equal(0, h.Current.Day);
    }

    [Fact] public void The_game_of_a_player_is_kept_on_exit_with_its_settings()
    {
        string dir = Directory.CreateTempSubdirectory("space4x").FullName, path = Path.Combine(dir, "auto.sav");
        try
        {
            using (var h = new Host.SimHost(new Setup(5, 60, 3, 2), 0, Duties.Survey, path) { AutoPause = false }) { Assert.Equal(2, h.Current.Me!.Species); h.Speed = 4; Wait(() => h.Current.Day > 200); }
            using (var watch = new Host.SimHost(new Setup(9), -1, Duties.None, Path.Combine(dir, "none.sav"))) { watch.Load(path); Wait(() => watch.Current.Human == 0); Assert.Equal(Duties.Survey, watch.Current.Duties); Assert.True(watch.Current.Day > 200); }
            Assert.True(File.Exists(path));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact] public void A_find_pauses_the_game_asks_and_tells_what_came_of_it()
    {
        using var h = new Host.SimHost(new Setup(5, 60, 3, 2, FirstPast: Setup.NoPasts), 0, Duties.Survey); h.Speed = 4; Wait(() => !h.Alerts.IsEmpty && h.Speed == 0);
        Assert.True(h.Alerts.TryDequeue(out var e)); Assert.Equal(EventKind.Found, e.Kind); Wait(() => h.Current.Me!.Finds.Any(f => f.System == e.A && f.Open)); int day = h.Current.Day, last = h.Content.Finds[e.B].Choices.Length - 1;
        var answer = new Command(CommandKind.Decide, 0, e.A, last); Assert.Equal(Refusal.None, h.Current.Can(answer)); h.Submit(answer); Wait(() => h.Alerts.Any(a => a.Kind == EventKind.Decided && a.A == e.A));
        Wait(() => h.Current.News.Any(n => n.Kind == EventKind.Decided)); Assert.Equal(day, h.Current.Day); Assert.All(h.Current.News, n => Assert.False(string.IsNullOrWhiteSpace(Host.Texts.News(h.Current, n)))); h.Resume(); Assert.Equal(4, h.Speed);
        h.Alerts.Clear(); h.Delegate(Duties.Finds, true); h.AutoPause = false; Wait(() => h.Current.Day > day + 1500); Assert.DoesNotContain(h.Alerts, a => a.Kind is EventKind.Found or EventKind.Decided && a.Day > day + 400);
    }

    [Fact] public void A_find_that_waits_is_asked_again_before_its_time_is_over()
    {
        using var h = new Host.SimHost(new Setup(5, 60, 3, 2, FirstPast: Setup.NoPasts), 0, Duties.Survey); h.Speed = 4; Wait(() => !h.Alerts.IsEmpty && h.Speed == 0); Assert.True(h.Alerts.TryPeek(out var e)); h.Delegate(Duties.Survey, false);
        for (int i = 0; i < 20 && h.Alerts.Count(a => a.Kind == EventKind.Found && a.A == e.A) < 2; i++) { h.Resume(); Wait(() => h.Speed == 0); }
        Assert.Equal(Host.SimHost.LastCallDays, h.Current.Me!.Finds.Single(f => f.System == e.A).DaysLeft); Assert.DoesNotContain(h.Alerts, a => a.Kind == EventKind.Decided && a.A == e.A);
        h.Resume(); Wait(() => h.Alerts.Any(a => a.Kind == EventKind.Decided && a.A == e.A)); Assert.Equal(h.Content.Finds[e.B].Choices.Length - 1, h.Alerts.First(a => a.Kind == EventKind.Decided && a.A == e.A).B % 100 / 2);
    }

    [Fact] public void New_colonies_get_the_governor_of_the_rest()
    {
        using var h = new Host.SimHost(new Setup(3, 60, 3), 0, Duties.Survey | Duties.Expand) { AutoPause = false }; h.GovernAll(Policy.Science, 30_000); h.Speed = 4;
        Wait(() => h.Current.Me!.Colonies >= 3 || !h.Current.Me.Alive); Assert.All(h.Current.Colonies.Where(c => c.Owner == 0), c => Assert.Equal(Policy.Science, c.Policy));
    }

    [Fact] public void The_host_plays_the_same_game_as_the_runner_and_saves_it()
    {
        string path = Path.GetTempFileName();
        try
        {
            using var h = new Host.SimHost(new Setup(1, 60, 3)); Assert.Equal(0, h.Current.Day);
            h.Speed = 4; Wait(() => h.Current.Day > 3000); h.Speed = 0; h.Save(path); Wait(() => new FileInfo(path).Length > 0);
            int saved = h.Current.Day; Assert.Equal(Env.Played(saved).Checksum(), Inside(path).Checksum());
            h.NewGame(new Setup(9)); Wait(() => h.Current.Seed == 9); Assert.Equal(100, h.Current.Systems.Length); Assert.Empty(h.Current.News);
            h.Load(path); Wait(() => h.Current.Seed == 1); Assert.Equal(saved, h.Current.Day);
            h.Notices.Clear(); File.WriteAllText(path, "nonsense");
            // Every failure is told, even when another request follows at once.
            h.Load(path); h.Focus(1); h.Load(path); h.Save(Path.Combine(path, "no-folder", "game.sav")); h.Focus(2); Wait(() => h.Notices.Count == 3);
            Assert.Equal([Host.SimHost.Notice.LoadFailed, Host.SimHost.Notice.LoadFailed, Host.SimHost.Notice.SaveFailed], h.Notices); Assert.Equal(saved, h.Current.Day);
            h.Speed = 4; Wait(() => h.Current.Day > saved + 100); Assert.Null(Record.Exception(() => h.Current.Empires.Length));
        }
        finally { File.Delete(path); }
    }

    [Fact] public void Pause_stops_time_and_speed_is_respected()
    {
        using var h = new Host.SimHost(new Setup(1, 60, 3)); Thread.Sleep(150); Assert.Equal(0, h.Current.Day);
        h.Speed = 2; Thread.Sleep(1000); Assert.InRange(h.Current.Day, 6, 25); h.Speed = -5; Thread.Sleep(80); int d = h.Current.Day; Thread.Sleep(150); Assert.Equal(d, h.Current.Day);
    }

    [Fact] public void Every_text_exists_in_both_languages_with_the_same_gaps()
    {
        static string Gaps(string s) => string.Join(",", System.Text.RegularExpressions.Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Order());
        Assert.All(Host.Texts.All, t => { Assert.False(string.IsNullOrWhiteSpace(t.Value.En)); Assert.False(string.IsNullOrWhiteSpace(t.Value.Es)); Assert.Equal(Gaps(t.Value.En), Gaps(t.Value.Es)); });
        foreach (var p in Enum.GetValues<Policy>()) Assert.True(Host.Texts.All.ContainsKey("policy." + (int)p));
        foreach (var r in Enum.GetValues<GovernorReason>()) Assert.True(Host.Texts.All.ContainsKey("reason." + (int)r));
        for (int s = 0; s < Env.Content.Species.Length; s++) Assert.True(Host.Texts.All.ContainsKey("empire." + s));
        foreach (var f in Env.Content.Facilities) Assert.True(Host.Texts.All.ContainsKey("fac." + f.Id));
        foreach (var x in Env.Content.Ships) Assert.True(Host.Texts.All.ContainsKey("ship." + x.Id));
        foreach (var t in Env.Content.Techs) { Assert.True(Host.Texts.All.ContainsKey("tech." + t.Id)); Assert.True(Host.Texts.All.ContainsKey("effect." + t.Effect)); }
        foreach (var f in Env.Content.Finds)
        {
            Assert.True(Host.Texts.All.ContainsKey($"find.{f.Id}") && Host.Texts.All.ContainsKey($"find.{f.Id}.text"));
            foreach (var c in f.Choices) { Assert.True(Host.Texts.All.ContainsKey($"find.{f.Id}.{c.Id}") && Host.Texts.All.ContainsKey($"find.{f.Id}.{c.Id}.good")); Assert.Equal(c.Bad is not null, Host.Texts.All.ContainsKey($"find.{f.Id}.{c.Id}.bad")); Assert.NotEmpty(Host.Texts.Effects(Env.Content, c.Good, 26)); }
        }
        Assert.Equal(Env.Content.Finds.Sum(f => 2 + f.Choices.Sum(c => c.Bad is null ? 2 : 3)), Host.Texts.All.Keys.Count(k => k.StartsWith("find.") && Env.Content.Finds.Any(f => k == $"find.{f.Id}" || k.StartsWith($"find.{f.Id}."))));
        foreach (var r in Enum.GetValues<Refusal>()) Assert.True(r == Refusal.None || Host.Texts.All.ContainsKey("no." + r));
        foreach (var d in Enum.GetValues<Duties>()) Assert.True(d is Duties.None or Duties.All || Host.Texts.All.ContainsKey("duty." + d));
        Assert.Equal(256, Enumerable.Range(0, 256).Select(i => Host.Texts.SystemName(77, i)).Distinct().Count());
    }
}
