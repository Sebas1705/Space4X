using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class DwellerTests
{
    private static readonly Content C = Env.Content;
    private static readonly RulesDef R = C.Rules;
    private static World Rich()
    {
        var w = Env.New(1, 100, 4);
        foreach (var e in w.Empires) { e.Stock[(int)Res.Ore] = 900_000; foreach (var d in w.Dwellers) e.Surveyed[d.System] = true; }
        return w;
    }
    private static Dweller First(World w, DwellerKind kind) => w.Dwellers.First(d => w.Of(d).Kind == kind);
    private static Dweller Folk(World w, Fondness likes) => w.Dwellers.Single(d => w.Of(d).Likes == likes);
    private static void Order(World w, Dweller d, Approach a, Refusal expected = Refusal.None, int me = 0, int whom = -1)
    {
        var c = new Command(CommandKind.Approach, me, w.Dwellers.IndexOf(d), (int)a, whom); var hash = w.Checksum();
        Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum());
        Assert.Equal(expected, w.Submit(c)); if (expected != Refusal.None) Assert.Equal(hash, w.Checksum());
    }
    private static void Border(World w, Dweller d) => w.Systems[w.Systems[d.System].Lanes[0]].Owner = 0;
    private static void Win(World w, Dweller d)
    {
        w.AddFleet(0, d.System, 200, 0, 0);
        for (int i = 0; i < 60 && d.Stage == (int)Dwelling.Free; i++) w.Step();
        Assert.Equal((int)Dwelling.Broken, d.Stage);
    }

    [Fact] public void The_same_seed_puts_the_same_inhabitants_off_the_main_roads_and_apart()
    {
        for (ulong seed = 1; seed <= 8; seed++)
        {
            var w = Env.New(seed, 100, 4); Assert.Equal(w.Checksum(), Env.New(seed, 100, 4).Checksum());
            foreach (var k in Enum.GetValues<DwellerKind>()) Assert.Equal(k == DwellerKind.Folk ? 4 : 2, w.Dwellers.Count(d => w.Of(d).Kind == k));
            foreach (var d in w.Dwellers)
            {
                var s = w.Systems[d.System]; Assert.Equal(-1, s.Owner);
                for (int e = 0; e < 4; e++) Assert.True(w.JumpsFromCapital(e, d.System) > 1);
                Assert.DoesNotContain(w.Dwellers, o => o != d && (o.System == d.System || s.Lanes.Contains(o.System)));
                if (w.Of(d).Kind == DwellerKind.Folk) Assert.Contains(s.Planets, p => w.Planets[p].Colony < 0);
                var reached = new HashSet<int> { s.Lanes[0] }; var todo = new Queue<int>(reached);
                while (todo.TryDequeue(out int u)) foreach (int v in w.Systems[u].Lanes) if (v != d.System && reached.Add(v)) todo.Enqueue(v);
                Assert.Equal(w.Systems.Count - 1, reached.Count);
            }
        }
    }

    [Fact] public void A_tiny_galaxy_can_start() => Assert.Empty(Env.New(1, 8, 2).Problems());

    [Fact] public void Even_a_neighbour_cannot_claim_an_inhabited_star()
    {
        var w = Rich();
        foreach (var d in w.Dwellers) { Border(w, d); Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.Claim, 0, d.System))); }
    }

    [Fact] public void Only_the_empire_that_heard_every_lesson_can_claim_the_guardians_star()
    {
        var w = Rich(); var d = First(w, DwellerKind.Guardian); Border(w, d); var claim = new Command(CommandKind.Claim, 0, d.System);
        for (int i = 0; i < R.GuardLessons; i++)
        {
            Assert.Equal(Refusal.NotAllowed, w.Check(claim)); Order(w, d, Approach.Listen); w.Steps(3 * w.StudyDays(0));
        }
        int next = w.Systems[d.System].Lanes[0]; w.Systems[next].Owner = 1;
        Assert.Equal(Refusal.NotAllowed, w.Check(new(CommandKind.Claim, 1, d.System))); w.Systems[next].Owner = 0; Assert.Equal(Refusal.None, w.Submit(claim));
        w.Steps(R.ClaimDays); Assert.Equal(0, w.Systems[d.System].Owner);
    }

    [Theory, InlineData(Fondness.Gifts, 2), InlineData(Fondness.Guard, 1)]
    public void Gifts_cost_ore_and_win_more_trust_from_those_who_like_them(Fondness likes, int times)
    {
        var w = Rich(); var d = Folk(w, likes); long ore = w.Empires[0].Stock[(int)Res.Ore]; int trust = d.Trust[0];
        Order(w, d, Approach.Gift); Assert.Equal(ore - R.FolkGift, w.Empires[0].Stock[(int)Res.Ore]); Assert.Equal(trust + times * R.FolkGain, d.Trust[0]);
    }

    [Theory, InlineData(0), InlineData(1)]
    public void A_second_gift_must_wait_the_whole_rest_period(int day)
    {
        var w = Rich(); w.Day = day; var d = Folk(w, Fondness.Guard); Order(w, d, Approach.Gift);
        Order(w, d, Approach.Gift, Refusal.Busy); w.Steps(R.FolkRest - 1); Order(w, d, Approach.Gift, Refusal.Busy);
        w.Step(); Order(w, d, Approach.Gift);
    }

    [Fact] public void A_refused_approach_changes_nothing()
    {
        var w = Rich(); var d = First(w, DwellerKind.Folk); var e = w.Empires[0];
        e.Surveyed[d.System] = false; Order(w, d, Approach.Gift, Refusal.BadTarget);
        e.Surveyed[d.System] = true; Order(w, d, Approach.Pay, Refusal.BadTarget);
        e.Stock[(int)Res.Ore] = 0; Order(w, d, Approach.Gift, Refusal.NoFunds);
    }

    [Fact] public void Teaching_and_listening_keep_explorers_until_the_work_is_done()
    {
        var w = Rich(); var e = w.Empires[0]; var d = Folk(w, Fondness.Lessons); var g = First(w, DwellerKind.Guardian);
        int days = w.StudyDays(0); d.Trust[0] = 0; Order(w, d, Approach.Teach); Order(w, g, Approach.Listen);
        w.Steps(2 * days - 1); Assert.Equal(2, World.Explorers(e)); Assert.Equal(0, d.Trust[0]);
        w.Step(); Assert.Equal(1, World.Explorers(e)); Assert.Equal(2 * R.FolkGain, d.Trust[0]);
        w.Steps(days - 1); Assert.Equal(0, g.Heard[0]); w.Step(); Assert.Equal(1, g.Heard[0]); Assert.Equal(0, World.Explorers(e));
    }

    [Fact] public void Defying_either_host_calls_the_explorer_back()
    {
        var w = Rich(); var d = Folk(w, Fondness.Lessons); var g = First(w, DwellerKind.Guardian);
        Order(w, d, Approach.Teach); Order(w, g, Approach.Listen); Order(w, d, Approach.Defy); Assert.Equal(1, World.Explorers(w.Empires[0]));
        Order(w, g, Approach.Defy); Assert.Equal(0, World.Explorers(w.Empires[0])); w.Steps(3 * w.StudyDays(0));
        Assert.Equal(0, d.Trust[0]); Assert.Equal(0, g.Heard[0]);
    }

    [Fact] public void Friendship_gives_its_bonus_and_only_changes_for_twenty_five_points_or_defiance()
    {
        var w = Rich(); var d = Folk(w, Fondness.Gifts); var def = w.Of(d); int before = w.Bonus(0, def.Effect);
        d.Trust[0] = 60; d.Trust[1] = 55; w.Steps(30); Assert.Equal(0, d.Friend); Assert.Equal(before + def.Percent, w.Bonus(0, def.Effect));
        d.Trust[1] = 84; w.Steps(30); Assert.Equal(0, d.Friend);
        d.Trust[1] = 85; w.Steps(30); Assert.Equal(1, d.Friend); Assert.Equal(before, w.Bonus(0, def.Effect));
        Order(w, d, Approach.Defy, me: 1); Assert.Equal(0, d.Friend); Assert.Equal(before + def.Percent, w.Bonus(0, def.Effect));
    }

    [Fact] public void Trust_falls_one_point_in_four_months()
    {
        var w = Rich(); var d = Folk(w, Fondness.Gifts); d.Trust[0] = 40;
        w.Steps(4 * R.DaysPerMonth - 1); Assert.Equal(40, d.Trust[0]); w.Step(); Assert.Equal(39, d.Trust[0]);
    }

    [Fact] public void The_same_guard_wins_trust_from_one_people_and_loses_it_from_another()
    {
        var w = Rich(); var guard = Folk(w, Fondness.Guard); var quiet = Folk(w, Fondness.Quiet); guard.Trust[0] = quiet.Trust[0] = 20;
        w.AddFleet(0, guard.System, R.RegionGuard - 1, 0, 0); w.AddFleet(0, quiet.System, R.RegionGuard, 0, 0);
        w.Steps(30); Assert.Equal(20, guard.Trust[0]); Assert.Equal(16, quiet.Trust[0]);
        w.AddFleet(0, guard.System, 1, 0, 0); w.Steps(30); Assert.Equal(23, guard.Trust[0]);
    }

    [Fact] public void Only_a_trusted_friend_on_the_border_can_welcome_a_people()
    {
        var w = Rich(); var d = First(w, DwellerKind.Folk); d.Trust[0] = R.FolkTrust;
        Order(w, d, Approach.Welcome, Refusal.NotAllowed); d.Friend = 0; d.Trust[0]--; Order(w, d, Approach.Welcome, Refusal.NotAllowed);
        d.Trust[0]++; Order(w, d, Approach.Welcome, Refusal.OutOfReach); Border(w, d); Order(w, d, Approach.Welcome);
        var s = w.Systems[d.System]; var c = w.Colonies[w.Planets[s.Planets[0]].Colony];
        Assert.Equal(0, s.Owner); Assert.Equal(0, c.Owner); Assert.Equal(w.FolkPeople(), c.Population);
        Assert.All(c.Pops, p => Assert.Equal(w.Of(d).Species, C.Species[p.Species].Id)); Assert.Equal((int)Dwelling.Joined, d.Stage); Assert.Equal(-1, d.Friend);
    }

    [Fact] public void Defiance_costs_trust_at_home_and_abroad_and_the_regard_of_known_empires()
    {
        var w = Rich(); var d = Folk(w, Fondness.Gifts); var other = Folk(w, Fondness.Guard);
        d.Trust[0] = other.Trust[0] = 60; w.Empires[1].Met[0] = true; int before = w.Regard(1, 0);
        Order(w, d, Approach.Defy); Assert.Equal(0, d.Trust[0]); Assert.Equal(60 - R.FolkFear, other.Trust[0]); Assert.True(w.Regard(1, 0) < before);
    }

    [Fact] public void Relenting_stops_the_fight()
    {
        var w = Rich(); var d = First(w, DwellerKind.Folk); Order(w, d, Approach.Defy); w.AddFleet(0, d.System, 10, 0, 0);
        w.Step(); Assert.True(d.Life < w.Full(d)); long left = d.Life; Order(w, d, Approach.Relent); w.Step(); Assert.Equal(left, d.Life);
    }

    [Fact] public void Conquest_leaves_half_the_people_and_most_want_autonomy()
    {
        var w = Rich(); var d = First(w, DwellerKind.Folk); Order(w, d, Approach.Defy); Win(w, d);
        var s = w.Systems[d.System]; var c = w.Colonies[w.Planets[s.Planets[0]].Colony]; Assert.Equal(0, s.Owner); Assert.Equal(0, c.Owner);
        Assert.Equal(w.FolkPeople() / 2, c.Population); Assert.True(c.Pops.Where(p => p.Leaning == (int)Leaning.Autonomist).Sum(p => p.Amount) > c.Population / 2);
    }

    [Fact] public void Raiders_wait_until_their_year()
    {
        var w = Rich(); w.Steps(R.RaidYear * 360 - 1);
        foreach (var d in w.Dwellers.Where(d => w.Of(d).Kind == DwellerKind.Raiders)) { Assert.False(d.Out); Assert.True(d.Next > w.Day); Assert.Equal(0, d.Hoard); }
    }

    private static (World, Dweller, int) Raid(bool defended = false)
    {
        var w = Rich(); var d = First(w, DwellerKind.Raiders); int target = Enumerable.Range(0, 4).First(i => w.JumpsFromCapital(i, d.System) <= R.RaidReach);
        int home = w.SystemOf(w.Empires[target].Capital);
        foreach (var f in w.Fleets) if (f.Owner == target) f.System = w.Systems[home].Lanes[0];
        if (defended) w.AddFleet(target, home, 200, 0, 0);
        for (int i = 0; i < 4; i++) if (i != target) d.Safe[i] = R.RaidPeace;
        d.Next = R.DaysPerMonth; w.Steps(d.Next); Assert.True(d.Out); Assert.Equal(target, w.Systems[d.Goal].Owner); return (w, d, target);
    }

    [Fact] public void A_raid_brings_home_its_share_of_the_right_stock()
    {
        var (w, d, target) = Raid(); int r = (int)w.Of(d).Takes;
        for (int i = 0; i < 800 && d.Stay < R.RaidStay - 1; i++) w.Step();
        Assert.Equal(R.RaidStay - 1, d.Stay);
        if ((w.Day + 1 + target) % R.DaysPerMonth == 0) w.Day++; // Keep the monthly accounts off the day of the theft.
        long before = w.Empires[target].Stock[r], taken = before * R.RaidTake / 100; Assert.True(taken > 0);
        w.Step(); Assert.Equal(taken, d.Loot); Assert.Equal(before - taken, w.Empires[target].Stock[r]);
        for (int i = 0; i < 800 && d.Out; i++) w.Step();
        Assert.False(d.Out); Assert.Equal(taken, d.Hoard);
    }

    [Fact] public void A_strong_fleet_at_home_beats_the_party_before_it_can_steal()
    {
        var (w, d, _) = Raid(true); for (int i = 0; i < 800 && d.Out; i++) w.Step();
        Assert.False(d.Out); Assert.Equal(0, d.Hoard); Assert.Contains(w.Events, e => e.Kind == EventKind.RaidBeaten);
    }

    [Fact] public void Paying_turns_back_a_raid_and_keeps_the_band_away()
    {
        var (w, d, target) = Raid(); Order(w, d, Approach.Pay, me: target); Assert.True(d.Homeward); Assert.Equal(d.System, d.Goal);
        w.Steps(360); Assert.False(d.Out); Assert.Equal(0, d.Hoard); Assert.True(d.Safe[target] > w.Day);
        d.Next = w.Day; w.Steps(30); Assert.False(d.Out);
    }

    [Fact] public void Raiders_can_be_hired_only_against_a_known_unprotected_rival()
    {
        var w = Rich(); var d = First(w, DwellerKind.Raiders); int prey = Enumerable.Range(0, 4).First(i => w.JumpsFromCapital(i, d.System) <= R.RaidReach);
        int me = (prey + 1) % 4; var e = w.Empires[me]; Order(w, d, Approach.Hire, Refusal.BadTarget, me, me);
        e.Met[prey] = false; Order(w, d, Approach.Hire, Refusal.BadTarget, me, prey);
        e.Met[prey] = true; e.Pact[prey] = 1; Order(w, d, Approach.Hire, Refusal.NotAllowed, me, prey); e.Pact[prey] = 0;
        Order(w, d, Approach.Hire, me: me, whom: prey); w.Steps(60); Assert.True(d.Out); Assert.Equal(prey, w.Systems[d.Goal].Owner);
    }

    [Fact] public void Payment_protects_against_hiring_and_against_a_fight_at_the_lair()
    {
        var w = Rich(); var d = First(w, DwellerKind.Raiders); int me = Enumerable.Range(0, 4).First(i => w.JumpsFromCapital(i, d.System) <= R.RaidReach);
        int other = (me + 1) % 4; w.Empires[other].Met[me] = true; Order(w, d, Approach.Pay, me: me);
        Order(w, d, Approach.Hire, Refusal.NotAllowed, other, me); long life = d.Life;
        w.AddFleet(me, d.System, 200, 0, 0); w.Steps(10); Assert.Equal(life, d.Life);
    }

    [Fact] public void Breaking_the_lair_frees_the_star_and_pays_the_hoard_and_prize()
    {
        var w = Rich(); var d = First(w, DwellerKind.Raiders); Border(w, d); var stock = w.Empires[0].Stock; int r = (int)w.Of(d).Takes;
        stock[r] = stock[(int)Res.Ore] = 0; d.Hoard = 12345; Win(w, d);
        Assert.Equal(0, d.Hoard); Assert.Equal(12345 + R.RaidPrize, stock[(int)Res.Ore] + (r == (int)Res.Ore ? 0 : stock[r]));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Claim, 0, d.System)));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void The_owner_of_a_guarded_place_gets_half_the_bonus_if_the_guardian_died(bool killed)
    {
        var w = Rich(); var d = First(w, DwellerKind.Guardian); var def = w.Of(d); Border(w, d);
        if (killed) { Order(w, d, Approach.Defy); Win(w, d); } else d.Heard[0] = R.GuardLessons;
        int before = w.Bonus(0, def.Effect), other = w.Bonus(1, def.Effect); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Claim, 0, d.System)));
        w.Steps(R.ClaimDays); Assert.Equal(0, w.Systems[d.System].Owner); Assert.Equal(before + (killed ? def.Percent / 2 : def.Percent), w.Bonus(0, def.Effect)); Assert.Equal(other, w.Bonus(1, def.Effect));
    }

    [Fact] public void A_new_empire_has_a_place_in_every_inhabitants_memory()
    {
        var w = Env.New(1, 120, 2); w.Day = R.RegionPause - 1; w.Empires[0].Species = 2;
        int s = Enumerable.Range(0, w.Systems.Count).First(i => w.Systems[i].Owner < 0 && w.DwellerAt(i) < 0 && w.JumpsFromCapital(0, i) >= R.RegionJumps && w.Systems[i].Lanes.Any(j => w.Systems[j].Owner < 0 && w.DwellerAt(j) < 0));
        foreach (int v in new[] { s, w.Systems[s].Lanes.First(j => w.Systems[j].Owner < 0 && w.DwellerAt(j) < 0) })
        {
            int p = w.Planets.Count; w.Systems[v].Owner = 0; w.Systems[v].Planets.Add(p); w.Empires[0].Surveyed[v] = true;
            w.Planets.Add(new Planet { System = v, Size = 12, Habitability = 100, Richness = [100, 100, 100, 100], Colony = w.Colonies.Count });
            w.Colonies.Add(new Colony { Planet = p, Pops = [new PopGroup { Amount = 6000 }], Unemployed = 6000 });
        }
        w.Empires[0].Regions.Add(new Region { Seat = s, Tension = 1000, Warned = true, Calm = -100 }); w.Step();
        Assert.Equal(3, w.Empires.Count); Assert.Empty(w.Problems());
        foreach (var d in w.Dwellers) foreach (Array a in new Array[] { d.Trust, d.Heard, d.Safe, d.Spoke, d.Foe }) Assert.Equal(w.Empires.Count, a.Length);
    }

    [Fact] public void Saving_on_the_way_to_a_raid_preserves_the_next_four_hundred_days()
    {
        var (w, d, _) = Raid(); w.Step(); Assert.True(d.Moving);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, C);
        w.Steps(400); loaded.Steps(400); Assert.Equal(w.Checksum(), loaded.Checksum());
    }

    [Fact] public void Three_galaxies_play_sixty_years_without_problems()
    {
        for (ulong seed = 1; seed <= 3; seed++) Assert.Empty(Game.Play(Env.New(seed, 60, 3), Game.Bots(3), 60 * 360).Problems());
    }
}
