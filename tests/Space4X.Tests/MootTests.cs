using Space4X.Sim;
using Xunit;
using static Space4X.Sim.Motion;

namespace Space4X.Tests;

public class MootTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static World Open(int n = 3)
    {
        var w = Env.New(1, 60, n); w.Day = R.MootDay - 1; Assert.False(w.Meeting); w.Step(); return w;
    }
    private static void Finish(World w, int days) { w.Day = w.Moot.Since + days - 1; w.Step(); }
    private static void Move(World w, Motion m, int target = -1) =>
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Propose, w.Moot.Chair, (int)m, target)));
    private static void Add(World w, Motion m, int target = -1) =>
        w.Moot.Laws.Add(new Law { Motion = (int)m, Target = target, Until = w.Day + 2 });
    private static void Pact(World w)
    {
        foreach (int i in new[] { 0, 1 }) Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPact, i, 1 - i)));
        Assert.True(w.Trade(0, 1) > 0);
    }

    [Fact] public void Three_open_the_Moot_and_silent_chairs_lose_their_turn()
    {
        var pair = Open(2); pair.Steps(R.MootCall + R.MootRest); Assert.False(pair.Meeting);
        var w = Open(); Assert.True(w.Meeting);
        foreach (int i in new[] { 0, 1, 2, 0 })
        {
            Assert.Equal(i, w.Moot.Chair); Assert.Equal(R.MootCall, w.MootLeft);
            Finish(w, R.MootCall); Assert.Equal(R.MootRest, w.MootLeft); Finish(w, R.MootRest);
        }
        w.Empires[2].Alive = false; w.Step(); Assert.Equal((int)MootStage.Closed, w.Moot.Stage);
    }

    [Fact] public void Only_the_chair_can_move_a_valid_motion_with_room()
    {
        var w = Open(4);
        Refusal Try(Motion m, int t = -1) => w.CanMove(0, (int)m, t);
        Assert.Equal(Refusal.NotAllowed, w.CanMove(1, (int)OpenRoads, -1));
        foreach (int t in new[] { -1, 0, 4 }) Assert.Equal(Refusal.BadTarget, Try(Sanction, t));
        Assert.Equal(Refusal.BadTarget, Try(OpenRoads, 1));
        Assert.Equal(Refusal.NotAllowed, Try(CommonShield));
        Add(w, OpenRoads); Assert.Equal(Refusal.Busy, Try(OpenRoads));
        for (int i = 1; i < R.LawRoom; i++) Add(w, Sanction, i);
        Assert.Equal(Refusal.Full, Try(LongTruce));
    }

    [Fact] public void Even_the_largest_empire_gets_at_most_half_the_other_voices()
    {
        var w = Open(); foreach (var s in w.Systems) if (s.Owner < 0) s.Owner = 0;
        var v = w.Voices(); Assert.True(v[0] > 0); Assert.Equal((v[1] + v[2]) / 2, v[0]);
    }

    [Theory, InlineData(0, true), InlineData(1, true), InlineData(2, false)]
    public void A_tie_fails_and_both_outcomes_have_a_pause(int vote, bool passed)
    {
        var w = Open(); Move(w, OpenRoads); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Vote, 1, vote)));
        if (vote == 2) Assert.Equal(w.Count().For, w.Count().Against);
        Finish(w, R.MootVote); Assert.Equal(passed, w.InForce(OpenRoads)); Assert.Equal((int)MootStage.Resting, w.Moot.Stage);
        Assert.Equal(passed ? 0 : R.MotionPause, w.MotionRests((int)OpenRoads)); Assert.All(w.Empires, e => Assert.True(e is { Vote: 0, Pledged: false }));
        if (!passed) return; w.Day = w.Moot.Laws[0].Until - 1; w.Step(); Assert.False(w.InForce(OpenRoads)); Assert.Equal(R.MotionPause, w.MotionRests((int)OpenRoads)); Assert.Contains(w.Events, e => e.Kind == EventKind.LawEnded && e.A == (int)OpenRoads);
    }

    [Fact] public void A_vote_can_change_until_it_is_promised()
    {
        var w = Open(); Refusal Cast(int e, int v) => w.Submit(new(CommandKind.Vote, e, v));
        Assert.Equal(Refusal.BadTarget, Cast(1, 1)); Move(w, OpenRoads); Assert.Equal(Refusal.NotAllowed, Cast(0, 2));
        foreach (int v in new[] { 1, 2, 0, 2 }) { Assert.Equal(Refusal.None, Cast(1, v)); Assert.Equal(v, w.Empires[1].Vote); }
        foreach (int v in new[] { -1, 3 }) Assert.Equal(Refusal.BadTarget, Cast(1, v));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferBargain, 0, 1, new Side(Ware.Power, 1).Packed, new Side(Ware.Vote, 1).Packed))); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.AnswerBargain, 1, 0, 1)));
        Assert.Equal(World.Yes, w.Empires[1].Vote); Assert.Equal(Refusal.NotAllowed, Cast(1, 2)); Assert.Equal(Refusal.BadTarget, w.CanGive(1, 2, new(Ware.Vote, 0)));
    }

    [Fact] public void Votes_are_remembered()
    {
        var w = Open(4); Move(w, Sanction, 3); w.Submit(new(CommandKind.Vote, 1, World.Yes)); w.Submit(new(CommandKind.Vote, 2, World.No)); w.Submit(new(CommandKind.Vote, 3, World.No)); Finish(w, R.MootVote);
        Assert.True(w.Regard(0, 1) > 0 && w.Regard(0, 2) < 0 && w.Regard(0, 3) < 0); Assert.True(w.Regard(3, 1) < 0 && w.Regard(3, 2) > 0); Assert.True(w.Regard(3, 0) < w.Regard(3, 1));
    }

    [Fact] public void A_motion_against_somebody_who_is_gone_is_dropped()
    {
        var w = Open(4); Move(w, Sanction, 3); w.Empires[3].Alive = false; w.Step(); Assert.Equal((int)MootStage.Resting, w.Moot.Stage); Assert.Empty(w.Moot.Laws);
        Add(w, Sanction, 2); w.Empires[2].Alive = false; w.Empires[3].Alive = true; w.Step(); Assert.Empty(w.Moot.Laws);
    }

    [Theory, InlineData(0), InlineData(1), InlineData(2)]
    public void The_chest_brings_stores_closer_and_loses_nothing(int more)
    {
        var w = Open().Alike(State.Round); w.Day = R.MootDay + 29 - R.MootDay % 30; Add(w, CommonChest); w.Moot.Laws[0].Until = w.Day + 900; var u = Copy(w); u.Moot.Laws.Clear();
        foreach (var x in new[] { w, u }) for (int i = 0; i < 3; i++) x.Empires[i].Stock[1] = 40_000 + 60_000 * i + more; w.Step(); u.Step(); Assert.Equal(0, w.Day % 30);
        long Sum(World x) => x.Empires.Sum(e => e.Stock[1]); long Gap(World x) => x.Empires.Max(e => e.Stock[1]) - x.Empires.Min(e => e.Stock[1]); Assert.Equal(Sum(u), Sum(w)); Assert.True(Gap(w) < Gap(u));
    }

    [Fact] public void Laws_change_prices_wars_and_trade()
    {
        var w = Open(); w.Day = Math.Max(w.Day, R.PactDay); Pact(w); int ship = w.ShipCost(2, 0); long trade = w.Trade(0, 1); int power = w.Bonus(1, Effect.Power); Assert.Equal(Refusal.None, w.MayAttack(0, 2));
        Add(w, DearShips); Assert.True(w.ShipCost(2, 0) > ship); Add(w, OpenRoads); Assert.True(w.Trade(0, 1) > trade); Add(w, LongTruce); Assert.Equal(Refusal.NotAllowed, w.MayAttack(0, 2)); Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 0, 2)));
        w.Moot.Laws.Clear(); Add(w, Sanction, 1); Assert.Equal(0, w.Trade(0, 1)); Assert.Equal(power - w.Content.Motions[(int)Sanction].Amount, w.Bonus(1, Effect.Power)); Assert.Equal(ship, w.ShipCost(2, 0)); Assert.Equal(0, w.Law(Sanction, 0)); Assert.Equal(w.Content.Motions[(int)Sanction].Amount, w.Law(Sanction, 1));
    }

    [Fact] public void The_shield_makes_the_flocks_fall_faster()
    {
        var w = Env.New(1, 40, 3); w.Steps(R.DaysPerMonth + 1); w.Swarm.Stage = (int)SwarmStage.Stirring; w.Swarm.Nest = w.Systems.FindIndex(x => x.Owner < 0); w.Swarm.Since = w.Day; w.Day += R.SwarmWarn - 1; w.Step(); w.Fleets.Clear();
        int home = w.CapitalSystem(0); var f = Assert.Single(w.Swarm.Flocks); f.System = f.Target = home; w.AddFleet(0, home, 4, 0, 0); var u = Copy(w); Add(w, CommonShield); long life = f.Life; w.Step(); u.Step();
        long with = life - Assert.Single(w.Swarm.Flocks).Life, without = life - Assert.Single(u.Swarm.Flocks).Life; Assert.True(without > 0); Assert.InRange(with * 100 / without, 100 + w.Content.Motions[(int)CommonShield].Amount - 2, 100 + w.Content.Motions[(int)CommonShield].Amount + 2);
    }

    [Fact] public void A_vote_that_was_asked_for_too_late_is_worth_nothing()
    {
        // The offer outlives the ballot; to weigh it then stopped the game.
        var w = Open(3); Move(w, OpenRoads); w.Day += R.MootVote / 2; Side gift = new(Ware.Power, 1);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferBargain, 0, 1, gift.Packed, new Side(Ware.Vote, 1).Packed)));
        Finish(w, R.MootVote); Assert.False(w.Voting); Assert.Equal(-1, w.Moot.Motion); var table = new Space4X.Ai.Haggle(w); var vote = new Side(Ware.Vote, 1);
        Assert.NotNull(w.Offered(0, 1)); Assert.Equal(0, table.Cost(1, 0, vote)); Assert.Equal(0, table.Gain(0, 1, vote)); table.Weigh(1, 0, gift, vote);
        Assert.NotEqual(Refusal.None, w.CanBargain(0, 1, gift, vote));
    }

    private static World Copy(World w) { using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; return SaveGame.Read(m, Env.Content); }
    [Fact] public void The_Moot_and_the_table_survive_a_save()
    {
        var w = Open(4); Add(w, OpenRoads); Move(w, Sanction, 2); w.Submit(new(CommandKind.Vote, 1, World.No)); w.Submit(new(CommandKind.OfferBargain, 1, 3, new Side(Ware.Power, 1).Packed, 0)); w.Empires[2].Regard[0] = -40;
        var u = Copy(w); Assert.Equal(w.Checksum(), u.Checksum()); Assert.NotNull(u.Offered(1, 3)); Assert.Equal(World.No, u.Empires[1].Vote); Assert.Equal(2, u.Moot.Target); foreach (var x in new[] { w, u }) x.Steps(400); Assert.Equal(w.Checksum(), u.Checksum());
    }
}
