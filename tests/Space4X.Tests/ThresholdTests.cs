using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class ThresholdTests
{
    private static World New()
    {
        var w = Env.New(1, 60, 4); w.Day = w.Content.Rules.PactDay; Hear(w); return w;
    }

    /// <summary>The duskwings stir far away and stay there: from now on everybody knows that there is a way out.</summary>
    private static void Hear(World w)
    {
        w.Swarm.Stage = (int)SwarmStage.Over; w.Swarm.Nest = w.Systems.FindIndex(s => s.Owner < 0);
    }

    private static void Offer(World w, int a, int b) => Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPact, a, b)));
    private static void Sign(World w, int a, int b) { Offer(w, a, b); Offer(w, b, a); Assert.True(w.Allied(a, b)); }
    private static int Year(World w) => 12 * w.Content.Rules.DaysPerMonth;

    private static void Order(World w, Command c, Refusal expected = Refusal.None)
    {
        var hash = w.Checksum(); int events = w.Events.Count, log = w.Log.Count;
        Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum());
        Assert.Equal(events, w.Events.Count); Assert.Equal(log, w.Log.Count);
        Assert.Equal(expected, w.Submit(c));
    }

    private static void Ready(World w, int me)
    {
        var e = w.Empires[me]; int left = w.Content.Rules.WorkTechs;
        for (int i = 0; i < e.Techs.Length; i++) { e.Techs[i] = Math.Min(left, w.Content.Techs[i].Levels); left -= e.Techs[i]; }
        e.Stock[(int)Res.Ore] = w.WorkOre(me);
    }

    private static void Start(World w, int me = 0)
    {
        Ready(w, me); Order(w, new(CommandKind.BeginWork, me, w.CapitalSystem(me)));
        Order(w, new(CommandKind.Research, me, w.WorkResearch));
    }

    [Fact] public void Only_an_owned_colony_with_enough_technology_and_ore_can_begin()
    {
        var w = New(); var e = w.Empires[0]; Ready(w, 0); int home = w.CapitalSystem(0);
        var begin = new Command(CommandKind.BeginWork, 0, home);
        Order(w, begin with { A = -1 }, Refusal.BadTarget); Order(w, begin with { A = w.Systems.Count }, Refusal.BadTarget);
        Order(w, begin with { A = w.CapitalSystem(1) }, Refusal.NotYours);
        int empty = w.Systems.FindIndex(s => s.Owner < 0); w.Systems[empty].Owner = 0;
        Order(w, begin with { A = empty }, Refusal.BadTarget);
        e.Techs[0]--; Order(w, begin, Refusal.NotAllowed); e.Techs[0]++;
        w.Swarm.Stage = (int)SwarmStage.Asleep; Order(w, begin, Refusal.NotAllowed); w.Swarm.Stage = (int)SwarmStage.Stirring; Order(w, begin with { A = empty }, Refusal.BadTarget); w.Swarm.Stage = (int)SwarmStage.Over;
        e.Stock[(int)Res.Ore]--; Order(w, begin, Refusal.NoFunds); e.Stock[(int)Res.Ore]++;
        Order(w, begin); Assert.Equal(0L, e.Stock[(int)Res.Ore]);
        Assert.Equal(home, e.Work.At); Assert.Equal(0, e.Work.Stage); Assert.True(e.Work.Paid);
        Assert.Contains(new WorldEvent(w.Day, EventKind.WorkBegun, 0, home), w.Events);
        e.Stock[(int)Res.Ore] = w.WorkOre(0); Order(w, begin, Refusal.Busy);
    }

    [Fact] public void A_stage_takes_insight_and_releases_research()
    {
        var w = New(); var e = w.Empires[0]; var raise = new Command(CommandKind.RaiseWork, 0);
        var research = new Command(CommandKind.Research, 0, w.WorkResearch);
        Order(w, raise, Refusal.BadTarget); Order(w, research, Refusal.BadTarget);
        Start(w); e.Stock[(int)Res.Ore] = w.WorkOre(0); Order(w, raise, Refusal.Busy); var levels = e.Techs.ToArray();
        // Leave one unit for the next month.
        w.Colonies[e.Capital].Facilities[w.Content.FacilityFor[(int)Res.Insight]] = 0;
        e.Stock[(int)Res.Insight] = w.WorkInsight(0) - 1; w.Steps(w.Content.Rules.DaysPerMonth);
        Assert.Equal(w.WorkInsight(0) - 1, e.Progress); Assert.Equal(w.WorkResearch, e.Research);
        Assert.Equal(0L, e.Stock[(int)Res.Insight]); Assert.Equal(0, e.Work.Stage); Assert.Equal(-1, w.Winner);
        e.Stock[(int)Res.Insight] = 1; w.Steps(w.Content.Rules.DaysPerMonth);
        Assert.Equal(levels, e.Techs); Assert.Equal(-1, e.Research); Assert.Equal(0L, e.Progress);
        Assert.Equal(1, e.Work.Stage); Assert.False(e.Work.Paid); Assert.Equal(-1, w.Winner);
        Assert.Contains(new WorldEvent(w.Day, EventKind.WorkStage, 0, e.Work.At, e.Work.Stage), w.Events);
        Order(w, research, Refusal.BadTarget); Order(w, raise, Refusal.NotAllowed);
    }

    /// <summary>A Threshold of the first empire with so many stages, in systems that it has been given.</summary>
    private static int[] At(World w, WorkPart stage, int anchors)
    {
        Ready(w, 0); int home = w.CapitalSystem(0); var far = w.Jumps(home); var e = w.Empires[0];
        int[] spots = [.. Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Owner < 0 && s != w.Swarm.Nest && far[s] >= w.Content.Rules.AnchorJumps && far[s] < 99).OrderBy(s => far[s]).Take(w.Content.Rules.WorkAnchors + 1)];
        foreach (int s in spots) w.Systems[s].Owner = 0;
        e.Work.At = home; e.Work.Stage = (int)stage; e.Work.Since = w.Day; e.Work.Anchors.AddRange(spots.Take(anchors)); Assert.Empty(w.Problems()); return spots;
    }

    [Fact] public void Three_anchors_far_from_the_ring_and_paid_one_by_one_let_the_second_stage_begin()
    {
        var w = New(); var r = w.Content.Rules; var e = w.Empires[0]; Command Anchor(int s) => new(CommandKind.SetAnchor, 0, s);
        Order(w, Anchor(0), Refusal.BadTarget); var spots = At(w, WorkPart.Foundation, 0); Order(w, Anchor(spots[0]), Refusal.NotAllowed); e.Work.Stage = (int)WorkPart.Anchors;
        Order(w, Anchor(-1), Refusal.BadTarget); Order(w, Anchor(w.Systems.Count), Refusal.BadTarget); Order(w, Anchor(w.CapitalSystem(1)), Refusal.NotYours); Order(w, Anchor(e.Work.At), Refusal.BadTarget);
        int close = w.Systems[e.Work.At].Lanes[0], was = w.Systems[close].Owner; w.Systems[close].Owner = 0; Order(w, Anchor(close), Refusal.BadTarget); w.Systems[close].Owner = was;
        w.Systems[spots[0]].SiegeBy = 1; Order(w, Anchor(spots[0]), Refusal.NotAllowed); w.Systems[spots[0]].SiegeBy = -1;
        e.Stock[(int)Res.Ore] = w.AnchorOre(0) - 1; Order(w, Anchor(spots[0]), Refusal.NoFunds); e.Stock[(int)Res.Ore] = w.AnchorOre(0) * r.WorkAnchors;
        for (int i = 0; i < r.WorkAnchors; i++)
        {
            Assert.False(e.Work.Paid); Assert.Equal(Halt.Anchor, w.Halted(0)); Order(w, new(CommandKind.RaiseWork, 0), Refusal.NotAllowed);
            Order(w, Anchor(spots[i])); Assert.Contains(new WorldEvent(w.Day, EventKind.AnchorSet, 0, spots[i], i + 1), w.Events); if (i == 0) Order(w, Anchor(spots[0]), Refusal.BadTarget);
        }
        Assert.Equal(0L, e.Stock[(int)Res.Ore]); Assert.True(e.Work.Paid && w.Moored(0)); Assert.Equal(Halt.None, w.Halted(0)); e.Stock[(int)Res.Ore] = w.AnchorOre(0); Order(w, Anchor(spots[^1]), Refusal.Full);
        Order(w, new(CommandKind.Research, 0, w.WorkResearch)); Assert.Empty(w.Problems());
    }

    [Theory, InlineData(WorkPart.Anchors), InlineData(WorkPart.Light)]
    public void Who_loses_an_anchor_stops_until_there_is_another(WorkPart stage)
    {
        var w = New(); var e = w.Empires[0]; var spots = At(w, stage, w.Content.Rules.WorkAnchors); e.Work.Paid = true; Order(w, new(CommandKind.Research, 0, w.WorkResearch));
        w.Systems[spots[1]].SiegeBy = 1; Assert.Equal(Halt.Anchor, w.Halted(0)); w.Systems[spots[1]].SiegeBy = -1; Assert.Equal(Halt.None, w.Halted(0));
        Take(w, spots[1]); Assert.Equal(w.Content.Rules.WorkAnchors - 1, e.Work.Anchors.Count); Assert.Equal(Halt.Anchor, w.Halted(0)); Assert.Contains(new WorldEvent(w.Day, EventKind.AnchorLost, 0, spots[1], 1), w.Events);
        Assert.Equal(stage != WorkPart.Anchors, e.Work.Paid); Assert.Empty(w.Empires[1].Work.Anchors); Assert.Empty(w.Problems());
        e.Stock[(int)Res.Insight] = 1000; long before = e.Progress; w.Steps(w.Content.Rules.DaysPerMonth); Assert.Equal(before, e.Progress);
        foreach (int s in spots) w.Systems[s].SiegeBy = -1; e.Stock[(int)Res.Ore] = w.AnchorOre(0); Order(w, new(CommandKind.SetAnchor, 0, spots[^1])); Assert.True(e.Work.Paid); Assert.Equal(Halt.None, w.Halted(0));
    }

    [Fact] public void An_anchor_cannot_be_given_away()
    {
        var w = New(); var spots = At(w, WorkPart.Leave, w.Content.Rules.WorkAnchors); int s = spots[0]; w.Systems[w.Systems[s].Lanes[0]].Owner = 1;
        Assert.Equal(Refusal.NotAllowed, w.CanBargain(0, 1, new Side(Ware.System, s), new Side(Ware.Nothing, 0)));
    }

    private static Command Leave(int who, int answer) => new(CommandKind.GiveLeave, who, 0, answer);

    [Fact] public void Each_no_makes_the_third_stage_dearer_and_opens_a_way_around_the_truce()
    {
        var w = New(); var r = w.Content.Rules; var e = w.Empires[0]; Order(w, Leave(1, World.Yes), Refusal.BadTarget); At(w, WorkPart.Leave, r.WorkAnchors); var raise = new Command(CommandKind.RaiseWork, 0);
        Order(w, Leave(0, World.Yes), Refusal.BadTarget); Order(w, Leave(1, 0), Refusal.BadTarget); Order(w, Leave(1, 3), Refusal.BadTarget); Order(w, raise, Refusal.Busy);
        foreach (var x in w.Empires) Array.Fill(x.Since, w.Day); int insight = w.Bonus(1, Effect.Insight), pace = w.WorkPace(0); Assert.Equal(Refusal.NotAllowed, w.MayAttack(2, 0));
        Order(w, Leave(1, World.Yes)); Order(w, Leave(1, World.No), Refusal.BadTarget); Assert.Equal(insight + r.LeaveInsight, w.Bonus(1, Effect.Insight)); Assert.Equal(pace + r.LeavePace, w.WorkPace(0)); Assert.Equal(r.LeaveRegard, w.Regard(0, 1));
        Order(w, Leave(2, World.No)); Assert.Equal(-r.LeaveRegard, w.Regard(0, 2)); Assert.Equal((Res.Ore, w.WorkOre(0) / 3), w.WorkPrice(0));
        Assert.Equal(Refusal.NotAllowed, w.MayAttack(1, 0)); Assert.Equal(Refusal.None, w.MayAttack(2, 0)); Assert.Equal(Refusal.NotAllowed, w.MayAttack(0, 2));
        Assert.False(w.Heard(0)); w.Day += r.LeaveDays; Assert.True(w.Heard(0)); // who says nothing agrees to nothing and stops nothing
        e.Stock[(int)Res.Ore] = w.WorkOre(0) / 3 - 1; Order(w, raise, Refusal.NoFunds); e.Stock[(int)Res.Ore]++; Order(w, raise); Assert.Equal(0L, e.Stock[(int)Res.Ore]); Order(w, Leave(3, World.Yes), Refusal.BadTarget); Assert.Empty(w.Problems());
    }

    [Fact] public void When_everybody_has_answered_nobody_waits_and_a_leave_from_all_is_free()
    {
        var w = New(); At(w, WorkPart.Leave, w.Content.Rules.WorkAnchors); for (int o = 1; o < 4; o++) Order(w, Leave(o, World.Yes));
        w.Empires[0].Stock[(int)Res.Ore] = 0; Order(w, new(CommandKind.RaiseWork, 0)); Order(w, new(CommandKind.Research, 0, w.WorkResearch));
    }

    [Fact] public void The_light_is_paid_in_power_and_the_opening_in_ore_and_years()
    {
        var w = New(); var r = w.Content.Rules; var e = w.Empires[0]; var raise = new Command(CommandKind.RaiseWork, 0); At(w, WorkPart.Light, r.WorkAnchors); var (res, price) = w.WorkPrice(0); Assert.Equal(Res.Power, res); Assert.True(price <= w.Storage(0));
        e.Stock[(int)Res.Power] = price - 1; Order(w, raise, Refusal.NoFunds); e.Stock[(int)Res.Power]++; Order(w, raise); Assert.Equal(0L, e.Stock[(int)Res.Power]);
        e.Work.Stage = (int)WorkPart.Opening; e.Work.Paid = false; e.Stock[(int)Res.Ore] = w.WorkOre(0); foreach (var x in w.Empires) Array.Fill(x.Since, w.Day); Assert.Equal(Refusal.NotAllowed, w.MayAttack(1, 0));
        Order(w, raise); Assert.True(w.Opening(0)); Assert.Contains(new WorldEvent(w.Day, EventKind.WayOpening, 0, e.Work.At), w.Events); Order(w, new(CommandKind.Research, 0, w.WorkResearch), Refusal.BadTarget);
        Assert.Equal(Refusal.None, w.MayAttack(1, 0)); w.Steps(r.DaysPerMonth); Assert.Equal(r.DaysPerMonth, e.Work.Held);
        w.War(1, 0); w.Fleets.RemoveAll(f => f.System == e.Work.At); var siege = w.AddFleet(1, e.Work.At, 1, 0, 0); w.Steps(r.DaysPerMonth); Assert.Equal(r.DaysPerMonth, e.Work.Held);
        w.Fleets.Clear(); w.Systems[e.Work.At].SiegeBy = -1; e.Work.Held = r.HoldDays - 2 * r.DaysPerMonth; w.Steps(r.DaysPerMonth); Assert.Equal(-1, w.Winner); w.Steps(r.DaysPerMonth); VictoryOf(w, 0, Victory.Threshold); Assert.Empty(w.Problems());
    }

    [Fact] public void A_ring_whose_star_goes_dark_steps_back_without_breaking_anything()
    {
        for (int stage = 1; stage < 5; stage++) foreach (bool paid in new[] { false, true })
        {
            var w = New(); At(w, (WorkPart)stage, w.Content.Rules.WorkAnchors); var e = w.Empires[0]; e.Work.Paid = paid; e.Work.Stage--; if (!paid && stage == 3) Assert.True(w.Asks(0, 1));
            foreach (var s in e.Stock.Select((_, i) => i)) e.Stock[s] = w.Storage(0); w.Day += w.Content.Rules.LeaveDays; if (!paid) Order(w, new(CommandKind.RaiseWork, 0)); Order(w, new(CommandKind.Research, 0, w.WorkResearch)); Assert.Empty(w.Problems());
        }
    }

    [Theory, InlineData(1), InlineData(20), InlineData(60)]
    public void Both_costs_grow_like_technologies_and_the_ore_fits(int colonies)
    {
        var w = New(); var r = w.Content.Rules;
        for (int i = 1; i < colonies; i++) w.Colonies.Add(new Colony { Owner = 0 });
        int scale = 100 + (colonies - 1) * r.TechCostPerColonyPercent;
        Assert.Equal((long)r.WorkOre * scale / 100, w.WorkOre(0)); Assert.True(w.WorkOre(0) <= w.Storage(0));
        Assert.Equal(r.WorkInsight * 1000L * scale / 100, w.WorkInsight(0));
        Assert.Equal(w.WorkInsight(0), w.TechCost(0, w.WorkResearch));
    }

    [Fact] public void Each_partner_sends_help_according_to_trust_until_the_pact_ends()
    {
        var w = New(); var r = w.Content.Rules; Assert.Equal(100, w.WorkPace(0));
        Sign(w, 0, 1); w.Day += r.TrustDays; Sign(w, 0, 2);
        int Help(int other) => r.WorkPartnerPercent * w.Trust(0, other) / 100;
        Assert.Equal(100 + Help(1) + Help(2), w.WorkPace(0));
        Assert.Equal(100, w.WorkPace(3)); Assert.Equal(100 + Help(1), w.WorkPace(1));
        Order(w, new(CommandKind.LeavePact, 0, 1)); Assert.Equal(100 + Help(2), w.WorkPace(0));
        Order(w, new(CommandKind.LeavePact, 0, 2)); Assert.Equal(100, w.WorkPace(0));
    }

    [Fact] public void A_siege_stops_the_work()
    {
        var w = New(); Start(w); var e = w.Empires[0]; int site = e.Work.At;
        int month = w.Content.Rules.DaysPerMonth; w.Day += month - 1 - w.Day % month;
        w.War(1, 0); w.Fleets.RemoveAll(f => f.System == site); w.AddFleet(1, site, 1, 0, 0);
        e.Stock[(int)Res.Insight] = w.Storage(0); w.Step();
        Assert.Equal(1, w.Systems[site].SiegeBy); Assert.Equal(0L, e.Progress); Assert.Equal(0, e.Work.Stage);
        Assert.Equal(w.Storage(0), e.Stock[(int)Res.Insight]);
    }

    private static void VictoryOf(World w, int winner, Victory way)
    {
        Assert.Equal(winner, w.Winner); Assert.Equal((int)way, w.WonBy);
        var v = Assert.Single(w.Events, x => x.Kind == EventKind.Victory);
        Assert.Equal(winner, v.Empire); Assert.Equal((int)way, v.B);
    }

    [Fact] public void Only_the_first_to_finish_wins()
    {
        var w = New(); var r = w.Content.Rules; w.Day -= w.Day % r.DaysPerMonth; At(w, WorkPart.Opening, r.WorkAnchors); var a = w.Empires[0].Work; var b = w.Empires[1].Work;
        b.At = w.CapitalSystem(1); b.Stage = a.Stage; foreach (int s in Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Owner < 0 && s != w.Swarm.Nest).Take(r.WorkAnchors)) { w.Systems[s].Owner = 1; b.Anchors.Add(s); }
        a.Paid = b.Paid = true; a.Held = b.Held = r.HoldDays - r.DaysPerMonth;
        // Empire one closes its month a day earlier.
        w.Steps(r.DaysPerMonth - 1); Assert.Equal(r.WorkStages, b.Stage); VictoryOf(w, 1, Victory.Threshold);
        w.Step(); Assert.Equal(r.WorkStages, a.Stage); VictoryOf(w, 1, Victory.Threshold);
        w.Empires[0].Stock[(int)Res.Ore] = w.WorkOre(0); Order(w, new(CommandKind.RaiseWork, 0), Refusal.Busy);
    }

    [Fact] public void The_crown_has_to_be_worn_for_years_and_falls_with_a_few_stars()
    {
        var w = New(); var r = w.Content.Rules; w.Day -= w.Day % r.DaysPerMonth; var e = w.Empires[0]; foreach (var s in w.Systems) if (s.Owner < 0) s.Owner = 0; w.Swarm.Stage = (int)SwarmStage.Asleep;
        foreach (var x in w.Empires) Array.Fill(x.Since, w.Day); Assert.Equal(Refusal.NotAllowed, w.MayAttack(1, 0));
        w.Steps(r.DaysPerMonth); Assert.Equal(-1, w.Winner); Assert.Equal(r.DaysPerMonth, e.Reign); Assert.Single(w.Events, x => x.Kind == EventKind.CrownTaken); Assert.Equal(Refusal.None, w.MayAttack(1, 0)); Assert.Equal(Refusal.NotAllowed, w.MayAttack(0, 1));
        e.Reign = r.HoldDays / 2; var mine = w.Systems.Where(s => s.Owner == 0 && !s.Planets.Exists(p => w.Planets[p].Colony >= 0)).ToArray(); foreach (var s in mine) s.Owner = -1;
        w.Steps(r.DaysPerMonth); Assert.Equal(0, e.Reign); Assert.Single(w.Events, x => x.Kind == EventKind.CrownLost);
        foreach (var s in mine) s.Owner = 0; e.Reign = r.HoldDays - r.DaysPerMonth; w.Steps(r.DaysPerMonth); VictoryOf(w, 0, Victory.Domination);
    }

    [Fact] public void Nobody_counts_the_days_of_a_crown_while_the_duskwings_are_awake()
    {
        var w = New(); var r = w.Content.Rules; int nest = w.Swarm.Nest; foreach (var s in w.Systems) if (s.Owner < 0) s.Owner = 0; w.Systems[nest].Owner = -1;
        w.Swarm.Stage = (int)SwarmStage.Awake; w.Swarm.Since = w.Day; w.Swarm.Brood = w.Swarm.BroodFull = 1_000_000_000; w.Empires[0].Reign = 60; w.Steps(r.DaysPerMonth); Assert.Equal(60, w.Empires[0].Reign); Assert.Equal(-1, w.Winner);
    }

    [Fact] public void Who_is_left_alone_does_not_wait()
    {
        var w = New(); for (int i = 1; i < 4; i++) { w.Empires[i].Alive = false; foreach (var s in w.Systems) if (s.Owner == i) s.Owner = 0; foreach (var c in w.Colonies) if (c.Owner == i) c.Owner = 0; w.Fleets.RemoveAll(f => f.Owner == i); }
        w.Steps(w.Content.Rules.DaysPerMonth); VictoryOf(w, 0, Victory.Domination);
    }

    private static void Take(World w, int s)
    {
        w.War(1, 0); w.Fleets.RemoveAll(f => f.System == s);
        w.AddFleet(1, s, 1, 0, 0);
        w.Systems[s].SiegeBy = 1; w.Systems[s].Siege = w.SiegeNeeded(s) - 1;
        w.Step(); Assert.Equal(1, w.Systems[s].Owner);
    }

    [Theory, InlineData(false, false), InlineData(true, false), InlineData(true, true)]
    public void The_conqueror_keeps_one_site_and_loses_two_stages(bool late, bool busy)
    {
        var w = New(); Start(w); var e = w.Empires[0]; var other = w.Empires[1]; int site = e.Work.At;
        int stage = late ? w.Content.Rules.WorkStages - 1 : 1;
        e.Work.Stage = stage; e.Progress = w.WorkInsight(0) / 2;
        if (busy) Start(w, 1);
        Take(w, site);
        Assert.Equal(-1, e.Work.At); Assert.Equal(-1, e.Research); Assert.Equal(0L, e.Progress);
        Assert.Contains(new WorldEvent(w.Day, EventKind.WorkLost, 0, site, 1), w.Events);
        Assert.Equal(busy ? w.CapitalSystem(1) : site, other.Work.At);
        Assert.Equal(busy ? 0 : Math.Max(0, stage - 2), other.Work.Stage); Assert.Equal(busy, other.Work.Paid);
    }

    [Fact] public void A_fallen_empire_drops_even_a_work_away_from_its_capital()
    {
        var w = New(); Start(w); var e = w.Empires[0]; int home = e.Work.At;
        int other = w.Systems.FindIndex(s => s.Owner < 0); w.Systems[other].Owner = 0; e.Work.At = other;
        Take(w, home); Assert.False(e.Alive); Assert.Equal(-1, e.Work.At); Assert.False(e.Work.Paid);
        Assert.Equal(-1, w.Empires[1].Work.At);
    }

    private static int[] Spots(World w) { var all = Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Owner < 0 && s != w.Swarm.Nest).Take(w.Content.Rules.WorkAnchors).ToArray(); foreach (int s in all) w.Systems[s].Owner = 0; return all; }

    [Fact] public void Saving_halfway_through_a_stage_preserves_the_next_year()
    {
        var w = New(); Start(w); var e = w.Empires[0]; e.Work.Stage = w.Content.Rules.WorkStages / 2;
        e.Work.Anchors.AddRange(Spots(w)); e.Work.For.Add(1); e.Work.Against.Add(2); e.Reign = 0; e.Progress = w.WorkInsight(0) / 2; w.Steps(w.Content.Rules.DaysPerMonth);
        Assert.InRange(e.Progress, 1L, w.WorkInsight(0) - 1);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum());
        int until = w.Day + Year(w);
        Assert.Equal(Game.Play(w, Game.Bots(4), until).Checksum(), Game.Play(loaded, Game.Bots(4), until).Checksum());
    }

    [Fact] public void Bots_begin_the_Threshold_in_a_sound_world_and_repeat_the_same_game()
    {
        var w = Env.New(1, 60, 4); var bots = Game.Bots(4); int year = Year(w);
        while (w.Day < 150 * year && !w.Empires.Any(e => e.Work.For.Count + e.Work.Against.Count > 1))
        {
            foreach (var b in bots) b.Act(w);
            w.Step(); w.Events.Clear();
            if (w.Day % year == 0) Assert.Empty(w.Problems());
        }
        Assert.Contains(w.Empires, e => e.Work is { Stage: >= (int)WorkPart.Leave, Anchors.Count: > 0 }); Assert.Empty(w.Problems());
        Assert.Equal(w.Checksum(), Game.Play(Env.New(1, 60, 4), Game.Bots(4), w.Day).Checksum());
    }

    [Fact] public void The_host_shows_the_way_the_anchors_and_the_answers()
    {
        var calm = Env.New(1, 60, 4); using (var h = SimHost.ByHand(calm, 0, Duties.None)) Assert.False(h.Current.WayKnown);
        var w = New(); Start(w); var e = w.Empires[0]; e.Work.Stage = (int)WorkPart.Anchors; e.Work.Paid = false; w.Swarm.Flocks.Clear(); e.Stock[(int)Res.Ore] = w.Storage(0); var spots = Spots(w);
        using (var h = SimHost.ByHand(w, 0, Duties.None))
        {
            var v = h.Current; var k = v.Me!.Work; Assert.True(v.WayKnown); Assert.Null(v.Swarm); // they are gone, and what they taught stays
            Assert.Equal((WorkPart.Anchors, false, w.AnchorOre(0), w.BestAnchor(0)), (k.Part, k.Open, k.Anchor, k.Best)); Assert.True(k.Best >= 0); Assert.Equal(Refusal.None, v.Can(new(CommandKind.SetAnchor, 0, k.Best)));
        }
        e.Work.Anchors.AddRange(spots); e.Work.Stage = (int)WorkPart.Leave; e.Work.Since = w.Day; e.Work.For.Add(1); e.Work.Against.Add(2);
        using (var h = SimHost.ByHand(w, 0, Duties.None)) { var k = h.Current.Me!.Work; Assert.Equal([1], k.For); Assert.Equal([2], k.Against); Assert.Equal(w.Content.Rules.LeaveDays, k.AnswerDays); Assert.True(k.Asks(3)); Assert.False(k.Asks(1)); }
        e.Work.Stage = (int)WorkPart.Opening; e.Work.Paid = true; e.Work.Held = w.Content.Rules.HoldDays / 2;
        using (var h = SimHost.ByHand(w, 0, Duties.None)) { var k = h.Current.Me!.Work; Assert.True(k.Open); Assert.Equal((50, w.Content.Rules.HoldDays / 2, Halt.None), (k.Percent, k.OpenDays, k.Halt)); }
        w.Systems[e.Work.Anchors[0]].SiegeBy = 1; using (var h = SimHost.ByHand(w, 0, Duties.None)) Assert.Equal(Halt.Anchor, h.Current.Me!.Work.Halt);
    }

    [Fact] public void The_player_is_asked_for_leave_and_can_give_or_refuse_it()
    {
        var w = New(); var k = w.Empires[1].Work; k.At = w.CapitalSystem(1); k.Stage = (int)WorkPart.Leave; k.Since = w.Day;
        using var h = SimHost.ByHand(w, 0, Duties.None); var v = h.Current; Assert.True(v.Empires[1].Work.Asks(0)); Assert.Equal(-1, v.Empires[1].Work.Best); // where others are weak is not told
        Assert.Equal(Refusal.None, v.Can(new(CommandKind.GiveLeave, 0, 1, 1))); Assert.Equal(Refusal.None, v.Can(new(CommandKind.GiveLeave, 0, 1, 2)));
    }

    [Theory] [InlineData("en")] [InlineData("es")] public void A_time_to_hold_reads_well(string language)
    {
        string before = Texts.Language; try { Texts.Language = language; Assert.Equal((6, 6, 1, 0), (WorkTexts.Years(6 * SimHost.Year), WorkTexts.Years(5 * SimHost.Year + 1), WorkTexts.Years(1), WorkTexts.Years(0))); bool en = language == "en"; Assert.Equal(en ? "Hold out 1 more year" : "Resiste 1 año más", Texts.Get("warn.open.me", 1)); Assert.Equal(en ? "Crown: 1 year" : "Corona: 1 año", Texts.Get("crown.label", 1)); Assert.Equal(en ? "Crown: 11 years" : "Corona: 11 años", Texts.Get("crown.label", 11)); } finally { Texts.Language = before; }
    }
}
