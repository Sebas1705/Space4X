using Space4X.Ai;
using Space4X.Sim;
using Xunit;
using W = Space4X.Sim.Ware;

namespace Space4X.Tests;

public class BargainTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static readonly Side Gift = new(W.Power, 1);
    private static void Offer(World w, Side give, Side ask = default) =>
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferBargain, 0, 1, give.Packed, ask.Packed)));
    private static void Answer(World w, int yes = 1) => Assert.Equal(Refusal.None, w.Submit(new(CommandKind.AnswerBargain, 1, 0, yes)));
    private static void Deal(World w, Side give, Side ask = default) { Offer(w, give, ask); Answer(w); }

    [Fact] public void Sides_round_trip_and_bad_numbers_do_not_wrap()
    {
        foreach (var ware in Enum.GetValues<Ware>())
            foreach (int n in new[] { 0, 1, 9999999 }) Assert.Equal(new Side(ware, n), Side.Of(new Side(ware, n).Packed));
        Assert.Equal(new Side(W.Ore), Side.Of(new Side(W.Ore, -1).Packed));
        Assert.Equal(new Side(W.Ore, 9999999), Side.Of(new Side(W.Ore, int.MaxValue).Packed));
        foreach (int n in new[] { -1, int.MaxValue }) Assert.Equal((Ware)(-1), Side.Of(n).Ware);
    }

    [Fact] public void Both_sides_and_both_empires_must_qualify()
    {
        var w = Env.New();
        Refusal Check(Side g, Side a = default) => w.CanBargain(0, 1, g, a);
        Assert.Equal(Refusal.BadTarget, Check(default));
        Assert.Equal(Refusal.BadTarget, Check(Gift, new(W.Power, 2)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.Truce), new(W.Pact)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.Ore)));
        Assert.Equal(Refusal.NoFunds, Check(Gift, new(W.Ore, 99999)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.Vote)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.War, 1)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.Lesson, w.Content.Techs.Length)));
        Assert.Equal(Refusal.BadTarget, Check(new(W.Peace)));
        Assert.Equal(Refusal.BadTarget, Check(Side.Of(-1)));
        foreach (int i in new[] { -1, 0, 2 }) Assert.Equal(Refusal.BadTarget, w.CanBargain(0, i, Gift, default));
        w.Empires[1].Alive = false; Assert.Equal(Refusal.BadTarget, Check(Gift));
        Assert.Equal(Refusal.BadTarget, w.CanBargain(1, 0, Gift, default));
    }

    [Fact] public void A_lesson_needs_a_lead_requirements_and_time()
    {
        var w = Env.New(); w.Day = 1; var a = w.Empires[0].Techs;
        Refusal Teach(int i) => w.CanGive(0, 1, new(W.Lesson, i));
        Assert.Equal(Refusal.BadTarget, Teach(0));
        int school = Array.FindIndex(w.Content.SchoolOf, x => x >= 0);
        int locked = Array.FindIndex(w.Content.TechRequires, x => x.Length > 0);
        a[school] = a[locked] = 1;
        Assert.Equal(Refusal.BadTarget, Teach(school)); Assert.Equal(Refusal.NotAllowed, Teach(locked));
        a[0] = 2; Deal(w, new(W.Lesson)); Assert.Equal(1, w.Empires[1].Techs[0]);
        w.Day += R.LessonDays - 1; Assert.Equal(Refusal.Busy, Teach(0));
        w.Day++; Assert.Equal(Refusal.None, Teach(0));
    }

    [Fact] public void Only_an_empty_free_border_system_changes_hands()
    {
        var w = Env.New(); int i = w.Systems[w.CapitalSystem(1)].Lanes[0]; var s = w.Systems[i];
        Refusal Give(int n) => w.CanGive(0, 1, new(W.System, n));
        Assert.Equal(Refusal.NotAllowed, Give(w.CapitalSystem(0)));
        Assert.Equal(Refusal.BadTarget, Give(w.Systems.Count));
        Assert.Equal(Refusal.BadTarget, Give(i));
        s.Owner = 0; s.SiegeBy = 1; Assert.Equal(Refusal.NotAllowed, Give(i));
        s.SiegeBy = -1; w.Empires[0].Work.At = i; Assert.Equal(Refusal.NotAllowed, Give(i));
        w.Empires[0].Work.At = -1; int home = w.CapitalSystem(1); w.Systems[home].Owner = -1;
        Assert.Equal(Refusal.OutOfReach, Give(i)); w.Systems[home].Owner = 1;
        Deal(w, new(W.System, i)); Assert.Equal(1, s.Owner);
    }

    [Fact] public void Stocks_change_on_acceptance_and_overflow_is_lost()
    {
        var w = Env.New(); var a = w.Empires[0].Stock; var b = w.Empires[1].Stock;
        a[0] = b[1] = 10000; a[1] = 0; b[0] = w.Storage(1) - 100;
        Deal(w, new(W.Power, 3), new(W.Ore, 2));
        Assert.Equal(7000, a[0]); Assert.Equal(w.Storage(1), b[0]);
        Assert.Equal(2000, a[1]); Assert.Equal(8000, b[1]);
        Assert.Equal(R.BargainRegard, w.Regard(0, 1)); Assert.Equal(R.BargainRegard, w.Regard(1, 0));
        w.Day += R.BargainDays - 1;
        Assert.Equal(Refusal.Busy, w.CanBargain(1, 0, Gift, default));
        w.Day++; Deal(w, Gift);
    }

    [Fact] public void Refusal_withdrawal_and_expiry_leave_the_pair_free()
    {
        var w = Env.New(); Offer(w, Gift); Answer(w, 0); Offer(w, Gift);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.TakeBack, 0, 1)));
        Assert.Null(w.Offered(0, 1)); Offer(w, Gift);
        w.Day = R.BargainDays - 1; Assert.NotNull(w.Offered(0, 1)); w.Step();
        Assert.Null(w.Offered(0, 1)); Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.AnswerBargain, 1, 0, 1)));
    }

    [Fact] public void Treaties_bind_both_empires()
    {
        var w = Env.New(); Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, new(W.Pact)));
        w.Day = R.PactDay; Deal(w, new(W.Truce));
        Assert.Equal(Refusal.NotAllowed, w.MayAttack(0, 1)); Assert.Equal(Refusal.NotAllowed, w.MayAttack(1, 0));
        Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, new(W.Truce)));
        w.Day += R.BargainDays; Deal(w, new(W.Pact)); Assert.True(w.Allied(0, 1));
        Assert.Equal(Refusal.BadTarget, w.CanGive(0, 1, new(W.Pact)));
        Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, new(W.Truce)));
    }

    [Fact] public void A_full_table_leaves_no_room_for_another_pact()
    {
        var w = Env.New(1, 60, 4); w.Day = R.PactDay;
        for (int i = 2; i < 4; i++) w.Empires[0].Pact[i] = w.Empires[i].Pact[0] = 1;
        Assert.Equal(Refusal.Full, w.CanGive(0, 1, new(W.Pact)));
        Assert.Equal(Refusal.Full, w.CanGive(1, 0, new(W.Pact)));
    }

    [Fact] public void Only_peace_can_be_discussed_during_war()
    {
        var w = Env.New(); w.Day = R.PactDay; w.War(0, 1);
        foreach (var ware in new[] { W.Truce, W.Pact }) Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, new(ware)));
        Assert.Equal(Refusal.NotAllowed, w.CanBargain(0, 1, Gift, default));
        Deal(w, Gift, new(W.Peace)); Assert.False(w.AtWar(0, 1));
    }

    [Fact] public void War_can_be_bought_only_against_an_enemy()
    {
        var w = Env.New(empires: 3); var war = new Side(W.War, 2);
        Assert.Equal(Refusal.BadTarget, w.CanGive(0, 1, war));
        w.Empires[0].Since[2] = w.Day; w.War(1, 2);
        Assert.Equal(Refusal.BadTarget, w.CanGive(0, 1, new(W.War, 0)));
        Assert.Equal(Refusal.BadTarget, w.CanGive(0, 1, new(W.War, 3)));
        Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, war)); w.Day += R.TruceDays;
        Deal(w, war); Assert.True(w.AtWar(0, 2));
        Assert.Equal(Refusal.BadTarget, w.CanGive(0, 1, war));
        Assert.Contains(w.Events, e => e is { Kind: EventKind.WarDeclared, Empire: 0, A: 2 } && e.Day == w.Day);
        Assert.Equal(-R.WarRegard, w.Regard(2, 0));
    }

    [Fact] public void Regard_is_bounded_and_fades_in_both_directions()
    {
        var w = Env.New(); Deal(w, new(W.Power, 100)); Assert.True(w.Regard(1, 0) > 0);
        w.Day += R.BargainDays; w.Empires[1].Regard[0] = 99; Deal(w, new(W.Power, 100));
        Assert.Equal(100, w.Regard(1, 0)); w.Empires[1].Regard[0] = -99;
        w.War(0, 1); Assert.Equal(-100, w.Regard(1, 0));
        w.Empires[1].Regard[0] = -2; w.Empires[0].Regard[1] = 2;
        w.Steps(3 * R.RegardFade * R.DaysPerMonth);
        Assert.Equal(0, w.Regard(0, 1)); Assert.Equal(0, w.Regard(1, 0));
    }

    [Theory, InlineData(0, true), InlineData(-1, false)]
    public void The_bot_answers_at_the_price_and_below_it(int change, bool yes)
    {
        var w = Env.New(); var h = new Haggle(w); var ask = new Side(W.Ore, 26);
        w.Empires[1].Stock[0] = w.Empires[1].Stock[1] = 300000;
        int price = h.Price(1, 0, Res.Power, ask); Assert.Equal(30, price);
        var give = new Side(W.Power, price + change);
        Assert.Equal(yes, h.Weigh(1, 0, give, ask) >= 100);
        Offer(w, give, ask); new Bot(1, new Style()).Answer(w);
        Assert.Null(w.Offered(0, 1)); Assert.Equal(yes, w.NextBargain(0, 1) > 0);
        Assert.Equal(yes ? 330000L : 300000L, w.Empires[1].Stock[0]);
    }
}
