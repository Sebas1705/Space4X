using System.Text.RegularExpressions;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class SwarmTests
{
    private static readonly RulesDef R = Env.Content.Rules;

    private static World Awake(int empires = 2)
    {
        var w = Env.New(1, 40, empires); w.Steps(R.DaysPerMonth + 1);
        var s = w.Swarm; s.Stage = (int)SwarmStage.Stirring; s.Nest = w.Systems.FindIndex(x => x.Owner < 0);
        s.Since = w.Day; w.Day += R.SwarmWarn - 1; w.Step(); Assert.True(w.SwarmAwake); return w;
    }

    private static void Order(World w, Glow glow, Refusal expected = Refusal.None, int empire = 0)
    {
        var c = new Command(CommandKind.SetGlow, empire, (int)glow);
        var hash = w.Checksum(); var counts = (w.Log.Count, w.Events.Count);
        Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum()); Assert.Equal(counts, (w.Log.Count, w.Events.Count));
        Assert.Equal(expected, w.Submit(c));
        if (expected != Refusal.None) { Assert.Equal(hash, w.Checksum()); Assert.Equal(counts, (w.Log.Count, w.Events.Count)); }
    }

    [Fact] public void Only_a_different_valid_glow_during_the_crisis_is_allowed()
    {
        var w = Env.New(); Order(w, Glow.Beacon, Refusal.NotAllowed);
        w.Swarm.Stage = (int)SwarmStage.Stirring;
        Order(w, Glow.Steady, Refusal.BadTarget); Order(w, (Glow)(-1), Refusal.BadTarget);
        Order(w, (Glow)((int)Glow.Beacon + 1), Refusal.BadTarget);
        w.Swarm.Stage = (int)SwarmStage.Over; Order(w, Glow.Veiled, Refusal.NotAllowed);
    }

    [Fact] public void Glow_can_change_again_on_the_last_day_of_the_wait()
    {
        var w = Awake(); Order(w, Glow.Veiled); w.Steps(R.GlowDays - 1);
        Order(w, Glow.Beacon, Refusal.Busy); w.Step(); Order(w, Glow.Beacon);
        Assert.Equal((int)Glow.Beacon, w.Empires[0].Glow);
    }

    [Theory, InlineData(Glow.Veiled), InlineData(Glow.Beacon)]
    public void Glow_changes_what_the_flocks_see(Glow glow)
    {
        var w = Awake(); long light = w.LightOf(0); Assert.True(light > 0); Order(w, glow);
        Assert.Equal(light * (glow == Glow.Veiled ? R.VeilLight : R.BeaconLight) / 100, w.LightOf(0));
    }

    [Theory, InlineData(true), InlineData(false)]
    public void A_veil_or_a_dim_star_cuts_monthly_output(bool veil)
    {
        var w = Awake(); var clear = Awake(); int home = w.CapitalSystem(0);
        if (veil) Order(w, Glow.Veiled); else w.Systems[home].Dim = World.Dark;
        w.Steps(R.DaysPerMonth); clear.Steps(R.DaysPerMonth);
        long made = clear.Colonies[clear.Empires[0].Capital].LastOutput.Sum();
        Assert.InRange(w.Colonies[w.Empires[0].Capital].LastOutput.Sum(), 1L, made - 1);
    }

    [Fact] public void A_large_empire_stirs_the_swarm_at_the_first_possible_month()
    {
        var w = Env.New(); int needed = (w.Systems.Count * R.SwarmHold + 99) / 100;
        foreach (var s in w.Systems.Where(s => s.Owner < 0).Take(needed - w.Holds(0) - 1)) s.Owner = 0;
        w.Day = R.SwarmEarly * SimHost.Year - 1; w.Step(); Assert.Equal((int)SwarmStage.Asleep, w.Swarm.Stage);
        w = Env.New();
        foreach (var s in w.Systems.Where(s => s.Owner < 0).Take(needed - w.Holds(0))) s.Owner = 0;
        w.Day = R.SwarmEarly * SimHost.Year - 2 * R.DaysPerMonth; w.Steps(2 * R.DaysPerMonth - 1);
        Assert.Equal((int)SwarmStage.Asleep, w.Swarm.Stage); w.Step();
        Assert.Equal((int)SwarmStage.Stirring, w.Swarm.Stage);
        Assert.Contains(new WorldEvent(w.Day, EventKind.SwarmStirred, -1, w.Swarm.Nest), w.Events);
    }

    [Fact] public void The_warning_lasts_until_the_nest_wakes_dark_and_empty()
    {
        var w = Env.New(); var s = w.Swarm; s.Stage = (int)SwarmStage.Stirring;
        s.Nest = w.Systems.FindIndex(x => x.Owner < 0); w.Systems[s.Nest].Owner = 0;
        Order(w, Glow.Veiled); w.Steps(R.SwarmWarn - 1); Assert.Equal((int)SwarmStage.Stirring, s.Stage); w.Step();
        Assert.True(w.SwarmAwake); Assert.Equal(R.SwarmWarn, s.Since);
        Assert.Contains(new WorldEvent(w.Day, EventKind.SwarmWoke, -1, s.Nest), w.Events);
        var nest = w.Systems[s.Nest]; Assert.Equal(-1, nest.Owner); Assert.True(nest.Dim >= World.Dark);
        Assert.All(nest.Planets, p => Assert.Equal(-1, w.Planets[p].Colony));
    }

    private static World Feeding()
    {
        var w = Awake(); w.Fleets.Clear(); var f = Assert.Single(w.Swarm.Flocks);
        f.System = f.Target = w.CapitalSystem(0); Assert.True(w.LightAt(f.System) > 0); return w;
    }

    [Fact] public void An_anchor_or_a_ring_is_lost_where_the_nest_wakes()
    {
        foreach (bool ring in new[] { false, true })
        {
            var w = Env.New(3, 40, 2); int nest = Enumerable.Range(0, w.Systems.Count).First(s => w.Systems[s].Owner < 0 && w.Systems[s].Planets.All(p => w.Planets[p].Colony < 0) && w.DwellerAt(s) < 0);
            w.Systems[nest].Owner = 0; w.Empires[0].Work = new Work { At = ring ? nest : w.CapitalSystem(0), Stage = (int)WorkPart.Anchors, Anchors = ring ? [] : [nest] };
            w.Swarm.Stage = (int)SwarmStage.Stirring; w.Swarm.Nest = nest; w.Swarm.Since = w.Day - R.SwarmWarn; w.Step();
            Assert.True(w.SwarmAwake); Assert.Equal(-1, w.Systems[nest].Owner); Assert.Empty(w.Empires[0].Work.Anchors); if (ring) Assert.Equal(-1, w.Empires[0].Work.At); Assert.Empty(w.Problems());
        }
    }

    [Fact] public void A_waiting_fleet_stops_the_daily_feeding()
    {
        var w = Feeding(); int home = w.CapitalSystem(0); w.Step(); Assert.Equal(R.SwarmFeed, w.Systems[home].Dim);
        w.AddFleet(0, home, 20, 0, 0); w.Step(); Assert.NotEmpty(w.Swarm.Flocks); Assert.Equal(R.SwarmFeed, w.Systems[home].Dim);
    }

    [Fact] public void A_star_goes_dark_only_once_as_the_flock_feeds()
    {
        var w = Feeding(); int home = w.CapitalSystem(0); var star = w.Systems[home];
        star.Dim = World.Dark - R.SwarmFeed - 1; w.Step(); Assert.Equal(World.Dark - 1, star.Dim);
        w.Step(); Assert.Contains(new WorldEvent(w.Day, EventKind.StarDark, 0, home), w.Events);
        w.Step(); Assert.Single(w.Events, e => e.Kind == EventKind.StarDark);
    }

    [Fact] public void An_unvisited_star_recovers_one_step_per_healing_period()
    {
        var w = Awake(); w.Swarm.Flocks.Clear(); var star = w.Systems[w.CapitalSystem(0)];
        star.Dim = World.Dark; w.Steps(R.SwarmHeal); Assert.Equal(World.Dark - 1, star.Dim);
    }

    [Fact] public void Flocks_choose_different_stars_starting_with_the_brighter_empire()
    {
        var w = Awake(); var s = w.Swarm; int a = w.CapitalSystem(0), b = w.CapitalSystem(1);
        var left = w.Jumps(a); var right = w.Jumps(b);
        int from = Enumerable.Range(0, w.Systems.Count).First(i => w.Systems[i].Owner < 0 && Math.Abs(left[i] - right[i]) <= 1);
        w.Fleets.Clear(); var first = Assert.Single(s.Flocks); first.System = from;
        var second = new Flock { Id = s.NextFlock++, System = from, Life = first.Life }; s.Flocks.Add(second);
        w.Colonies[w.Empires[1].Capital].LastOutput[0] += w.LightOf(0) * 2;
        Assert.True(w.LightOf(1) > w.LightOf(0)); w.Step();
        Assert.Equal(b, first.Target); Assert.Equal(a, second.Target);
    }

    [Fact] public void A_slain_flock_weakens_the_nest()
    {
        var w = Feeding(); int home = w.CapitalSystem(0); w.Swarm.Flocks[0].Life = 1;
        // A simultaneous attack keeps the nest from regenerating. Count its direct damage separately.
        w.AddFleet(0, home, 1, 0, 0); w.AddFleet(1, w.Swarm.Nest, 20, 0, 0); w.Step(); Assert.Empty(w.Swarm.Flocks);
        Assert.Contains(new WorldEvent(w.Day, EventKind.FlockSlain, 0, home), w.Events);
        Assert.Equal(w.Swarm.BroodFull * R.SwarmLoss / 100, w.Swarm.BroodFull - w.Swarm.Brood - w.Empires[1].Deed);
    }

    [Fact] public void Putting_out_the_nest_rewards_every_empire_that_did_its_share()
    {
        var w = Awake(3); var s = w.Swarm; s.Flocks.Clear(); s.Brood = 1;
        Order(w, Glow.Beacon); Order(w, Glow.Veiled, empire: 1); w.AddFleet(0, s.Nest, 1, 0, 0);
        w.Empires[0].Deed = 100 - 2 * R.SwarmShare; w.Empires[1].Deed = R.SwarmShare; w.Empires[2].Deed = R.SwarmShare - 1;
        foreach (var e in w.Empires) e.Stock[(int)Res.Ore] = 0;
        w.Step(); Assert.Equal((int)SwarmStage.Over, s.Stage); Assert.Equal(0L, s.Brood);
        Assert.All(w.Empires, e => Assert.Equal((int)Glow.Steady, e.Glow));
        foreach (var e in w.Empires.Take(2))
        {
            Assert.True(e.Stock[(int)Res.Ore] > 0);
            Assert.Contains(e.Boons, b => b.Effect == (int)Effect.Insight && b.Percent == R.SwarmGlass && b.Until == w.Day + R.SwarmGlassDays);
        }
        Assert.Equal(0L, w.Empires[2].Stock[(int)Res.Ore]); Assert.Empty(w.Empires[2].Boons);
    }

    [Fact] public void The_swarm_leaves_without_a_prize_and_its_flocks_fade()
    {
        var w = Feeding(); var s = w.Swarm; w.Empires[0].Deed = 1; Order(w, Glow.Beacon);
        w.Day = s.Since + R.SwarmYears * SimHost.Year - 2; w.Step(); Assert.True(w.SwarmAwake);
        long ore = w.Empires[0].Stock[(int)Res.Ore]; w.Step();
        Assert.Equal((int)SwarmStage.Over, s.Stage); Assert.Contains(new WorldEvent(w.Day, EventKind.SwarmEnded, -1, s.Nest), w.Events);
        Assert.Equal(ore, w.Empires[0].Stock[(int)Res.Ore]); Assert.Empty(w.Empires[0].Boons);
        Assert.NotEmpty(s.Flocks);
        for (int i = 0; i < R.SwarmYears * SimHost.Year && s.Flocks.Count > 0; i++) w.Step();
        Assert.Empty(s.Flocks);
    }

    [Theory, InlineData(SwarmStage.Asleep), InlineData(SwarmStage.Stirring), InlineData(SwarmStage.Awake), InlineData(SwarmStage.Over)]
    public void Saving_in_each_stage_preserves_the_next_four_hundred_days(SwarmStage stage)
    {
        var w = Env.New(); var s = w.Swarm;
        if (stage != SwarmStage.Asleep)
        {
            s.Stage = (int)SwarmStage.Stirring; s.Nest = w.Systems.FindIndex(x => x.Owner < 0);
            if (stage != SwarmStage.Stirring) { w.Day = R.SwarmWarn - 1; w.Step(); Order(w, Glow.Beacon); w.Step(); }
            if (stage == SwarmStage.Over) { w.Day = s.Since + R.SwarmYears * SimHost.Year - 1; w.Step(); }
        }
        Assert.Equal((int)stage, s.Stage); using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0;
        var loaded = SaveGame.Read(m, w.Content); Assert.Equal(w.Checksum(), loaded.Checksum());
        w.Steps(400); loaded.Steps(400); Assert.Equal(w.Checksum(), loaded.Checksum());
    }

    [Fact] public void Only_fleets_under_a_beacon_count_towards_the_alliance()
    {
        var w = Awake(3); w.Fleets.Clear(); var a = w.AddFleet(0, w.CapitalSystem(0), 2, 0, 0);
        var b = w.AddFleet(1, w.CapitalSystem(1), 1, 0, 0); w.AddFleet(2, w.CapitalSystem(2), 3, 0, 0);
        Order(w, Glow.Veiled, empire: 2); Assert.Equal(0L, w.Alliance().Have);
        Order(w, Glow.Beacon); Assert.Equal(w.FleetValue(a), w.Alliance().Have);
        Order(w, Glow.Beacon, empire: 1); Assert.Equal(w.FleetValue(a) + w.FleetValue(b), w.Alliance().Have);
    }

    [Fact] public void Bots_keep_the_galaxy_sound_through_an_early_swarm()
    {
        var w = Awake(3); int home = w.CapitalSystem(0), other = w.CapitalSystem(1);
        w.Fleets.Clear(); var flock = Assert.Single(w.Swarm.Flocks); flock.System = flock.Target = home;
        Order(w, Glow.Beacon, empire: 1); w.War(2, 1); w.AddFleet(2, other, 10, 0, 0);
        w.Systems[other].SiegeBy = 2; w.Systems[other].Siege = w.SiegeNeeded(other) - 1;
        w.Step();
        Assert.True(w.Systems[home].Dim > 0); Assert.False(w.Empires[1].Alive);
        int end = w.Day + 30 * SimHost.Year;
        Game.Play(w, Game.Bots(w.Empires.Count), end, x =>
        {
            if (x.Day % R.DaysPerMonth != 0) return;
            var s = x.Swarm; Assert.InRange(s.Brood, 0L, s.BroodFull);
            Assert.All(x.Systems, star => Assert.InRange(star.Dim, 0, 1000));
            Assert.InRange(s.Nest, 0, x.Systems.Count - 1);
            if (x.SwarmAwake) Assert.Equal(-1, x.Systems[s.Nest].Owner);
            foreach (var f in s.Flocks)
            {
                Assert.True(f.Life > 0); Assert.InRange(f.System, 0, x.Systems.Count - 1);
                Assert.InRange(f.Target, -1, x.Systems.Count - 1); Assert.All(f.Path, i => Assert.InRange(i, 0, x.Systems.Count - 1));
            }
        });
        Assert.Equal(end, w.Day);
    }

    [Fact] public void The_screen_is_told_of_the_swarm_from_the_first_stir_until_the_last_flock_is_gone()
    {
        var w = Awake(3); using var h = SimHost.ByHand(w, 0, Duties.All & ~Duties.Diplomacy); var v = h.Current; var s = Assert.IsType<SwarmView>(v.Swarm);
        Assert.Equal((SwarmStage.Awake, w.Swarm.Nest, 100), (s.Stage, s.Nest, s.Life)); Assert.InRange(s.DaysLeft, 1, R.SwarmYears * SimHost.Year); Assert.Equal(100, v.Systems[s.Nest].Dim);
        var f = Assert.Single(s.Flocks); Assert.True(f.Worth > 0); Assert.Equal(w.Alliance().Need, s.Need);
        Assert.All(v.Empires, e => Assert.Equal(w.LightOf(e.Id), e.Light.Seen));
        Assert.Equal(Refusal.BadTarget, v.Can(new(CommandKind.SetGlow, 0, (int)Glow.Steady))); Assert.Equal(Refusal.None, v.Can(new(CommandKind.SetGlow, 0, (int)Glow.Beacon)));
        // The guide asks who has kept diplomacy to choose, once
        var hint = Guide.Next(v, Env.Content, _ => false, 1); Assert.NotNull(hint); for (var skip = new HashSet<string>(); hint!.Id != "glow"; hint = Guide.Next(v, Env.Content, skip.Contains, 1)!) Assert.True(skip.Add(hint.Id));
        h.Submit(new(CommandKind.SetGlow, 0, (int)Glow.Beacon)); h.Advance(1); Assert.Equal(Glow.Beacon, h.Current.Me!.Light.Glow); Assert.InRange(h.Current.Me.Light.DaysLeft, R.GlowDays - 2, R.GlowDays); Assert.True(h.Current.Me.Light.Seen > v.Me!.Light.Seen);
        w.Swarm.Stage = (int)SwarmStage.Over; w.Swarm.Flocks.Clear(); h.Advance(1); Assert.Null(h.Current.Swarm);
        using var calm = SimHost.ByHand(Env.New(), 0, Duties.All); Assert.Null(calm.Current.Swarm);
    }

    [Fact] public void Every_text_exists_in_both_languages_and_is_filled_with_the_same_things()
    {
        static string[] Holes(string t) => [.. Regex.Matches(t, @"\{\d\}").Select(m => m.Value).Distinct().Order()];
        foreach (var (key, (en, es)) in SwarmTexts.All) { Assert.False(string.IsNullOrWhiteSpace(en) || string.IsNullOrWhiteSpace(es), key); Assert.Equal(Holes(en), Holes(es)); Assert.Equal((en, es), Texts.All[key]); }
    }
}
