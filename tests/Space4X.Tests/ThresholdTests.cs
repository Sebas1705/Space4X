using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class ThresholdTests
{
    private static World New()
    {
        var w = Env.New(1, 60, 4); w.Day = w.Content.Rules.PactDay; return w;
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
        e.Stock[(int)Res.Ore]--; Order(w, begin, Refusal.NoFunds); e.Stock[(int)Res.Ore]++;
        Order(w, begin); Assert.Equal(0L, e.Stock[(int)Res.Ore]);
        Assert.Equal(home, e.Work.At); Assert.Equal(0, e.Work.Stage); Assert.True(e.Work.Paid);
        Assert.Contains(new WorldEvent(w.Day, EventKind.WorkBegun, 0, home), w.Events);
        e.Stock[(int)Res.Ore] = w.WorkOre(0); Order(w, begin, Refusal.Busy);
    }

    [Fact] public void Each_stage_takes_its_own_payment_and_releases_research()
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
        Order(w, research, Refusal.BadTarget);
        e.Stock[(int)Res.Ore] = w.WorkOre(0) - 1; Order(w, raise, Refusal.NoFunds); Assert.False(e.Work.Paid);
        e.Stock[(int)Res.Ore]++; Order(w, raise); Assert.Equal(0L, e.Stock[(int)Res.Ore]);
        Assert.True(e.Work.Paid); Assert.Equal(1, e.Work.Stage); Order(w, research); Assert.Equal(w.WorkResearch, e.Research);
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
        var w = New(); var r = w.Content.Rules; w.Day -= w.Day % r.DaysPerMonth;
        foreach (int i in new[] { 0, 1 })
        {
            Start(w, i); var e = w.Empires[i]; e.Work.Stage = r.WorkStages - 1;
            e.Progress = w.WorkInsight(i) - 1; e.Stock[(int)Res.Insight] = 1;
        }
        // Empire one closes its month a day earlier.
        w.Steps(r.DaysPerMonth - 1); Assert.Equal(r.WorkStages, w.Empires[1].Work.Stage); VictoryOf(w, 1, Victory.Threshold);
        w.Step(); Assert.Equal(r.WorkStages, w.Empires[0].Work.Stage); VictoryOf(w, 1, Victory.Threshold);
        w.Empires[0].Stock[(int)Res.Ore] = w.WorkOre(0); Order(w, new(CommandKind.RaiseWork, 0), Refusal.Busy);
    }

    [Fact] public void Owning_enough_systems_still_wins_by_domination()
    {
        var w = New(); foreach (var s in w.Systems) if (s.Owner < 0) s.Owner = 0;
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

    [Fact] public void Saving_halfway_through_a_stage_preserves_the_next_year()
    {
        var w = New(); Start(w); var e = w.Empires[0]; e.Work.Stage = w.Content.Rules.WorkStages / 2;
        e.Progress = w.WorkInsight(0) / 2; w.Steps(w.Content.Rules.DaysPerMonth);
        Assert.InRange(e.Progress, 1L, w.WorkInsight(0) - 1);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum());
        int until = w.Day + Year(w);
        Assert.Equal(Game.Play(w, Game.Bots(4), until).Checksum(), Game.Play(loaded, Game.Bots(4), until).Checksum());
    }

    [Fact] public void Bots_begin_the_Threshold_in_a_sound_world_and_repeat_the_same_game()
    {
        var w = Env.New(1, 60, 4); var bots = Game.Bots(4); int year = Year(w);
        while (w.Day < 100 * year && !w.Empires.Any(e => e.Work.At >= 0))
        {
            foreach (var b in bots) b.Act(w);
            w.Step(); w.Events.Clear();
            if (w.Day % year == 0) Assert.Empty(w.Problems());
        }
        Assert.Contains(w.Empires, e => e.Work.At >= 0); Assert.Empty(w.Problems());
        Assert.Equal(w.Checksum(), Game.Play(Env.New(1, 60, 4), Game.Bots(4), w.Day).Checksum());
    }
}
