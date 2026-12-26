using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class PactTests
{
    private static World New()
    {
        var w = Env.New(1, 60, 4); w.Day = w.Content.Rules.PactDay; return w;
    }

    private static void Offer(World w, int a, int b) => Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPact, a, b)));
    private static void Sign(World w, int a, int b) { Offer(w, a, b); Offer(w, b, a); Assert.True(w.Allied(a, b)); }
    private static int Year(World w) => 12 * w.Content.Rules.DaysPerMonth;

    [Fact] public void Only_the_second_offer_signs_the_pact_and_clears_both_offers()
    {
        var w = New(); var a = w.Empires[0]; var b = w.Empires[1];
        Offer(w, 0, 1); Assert.Equal(1, a.PactOffer[1]); Assert.Equal(0, a.Pact[1]); Assert.Equal(0, b.Pact[0]);
        Offer(w, 1, 0); Assert.True(w.Allied(0, 1)); Assert.Equal(a.Pact[1], b.Pact[0]);
        Assert.Equal(0, a.PactOffer[1]); Assert.Equal(0, b.PactOffer[0]);
    }

    [Fact] public void Offers_open_on_pact_day()
    {
        var w = New(); w.Day--;
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.OfferPact, 0, 1)));
        w.Step(); Offer(w, 0, 1);
    }

    [Fact] public void Yourself_and_a_fallen_empire_are_bad_targets()
    {
        var w = New(); w.Empires[1].Alive = false;
        Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.OfferPact, 0, 0)));
        Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.OfferPact, 0, 1)));
    }

    [Fact] public void Enemies_cannot_offer_a_pact()
    {
        var w = New(); w.War(0, 1);
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.OfferPact, 0, 1)));
    }

    [Fact] public void Repeating_an_offer_is_busy()
    {
        var w = New(); Offer(w, 0, 1);
        Assert.Equal(Refusal.Busy, w.Submit(new(CommandKind.OfferPact, 0, 1)));
    }

    [Fact] public void A_full_empire_cannot_offer_or_gain_another_partner()
    {
        var w = New(); int other = World.MaxPacts + 1; Offer(w, 0, other);
        for (int i = 1; i <= World.MaxPacts; i++) Sign(w, 0, i);
        Assert.Equal(Refusal.Full, w.Submit(new(CommandKind.OfferPact, 0, other)));
        Offer(w, other, 0); Assert.Equal(1, w.Empires[other].PactOffer[0]);
        Assert.False(w.Allied(other, 0)); Assert.Equal(World.MaxPacts, w.Pacts(0));
    }

    [Fact] public void Leaving_takes_back_an_unsigned_offer()
    {
        var w = New(); Offer(w, 0, 1);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.LeavePact, 0, 1)));
        Assert.Equal(0, w.Empires[0].PactOffer[1]); Offer(w, 1, 0); Assert.False(w.Allied(0, 1));
    }

    [Fact] public void Leaving_a_pact_starts_a_truce_for_both_sides()
    {
        var w = New(); Sign(w, 0, 1);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.LeavePact, 0, 1)));
        Assert.False(w.Allied(0, 1)); Assert.False(w.Allied(1, 0));
        w.Steps(w.Content.Rules.TruceDays - 1);
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 0, 1)));
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 1, 0)));
        w.Step(); w.War(1, 0);
    }

    [Fact] public void Partners_cannot_declare_war_on_each_other()
    {
        var w = New(); Sign(w, 0, 1);
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 0, 1)));
    }

    [Fact] public void Both_partners_defend_the_victim_even_against_their_own_partner()
    {
        const int victim = 1;
        var w = New(); Sign(w, victim, 2); Sign(w, victim, 3); Sign(w, 0, 2); w.War(0, victim);
        foreach (int helper in new[] { 2, 3 })
        {
            Assert.True(w.AtWar(helper, 0)); Assert.True(w.AtWar(0, helper));
            Assert.Equal(victim + 1, w.Empires[helper].Helping[0]); Assert.True(w.Allied(helper, victim));
        }
        Assert.False(w.Allied(0, 2)); Assert.False(w.Allied(2, 0));
    }

    [Fact] public void Partners_of_partners_stay_out()
    {
        var w = New(); Sign(w, 1, 2); Sign(w, 2, 3); w.War(0, 1);
        Assert.True(w.AtWar(2, 0)); Assert.False(w.AtWar(3, 0)); Assert.False(w.AtWar(0, 3));
    }

    [Fact] public void Peace_with_the_victim_ends_the_helpers_wars_too()
    {
        var w = New(); Sign(w, 1, 2); Sign(w, 1, 3); w.War(0, 1);
        Assert.True(w.AtWar(2, 0)); Assert.True(w.AtWar(3, 0));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPeace, 0, 1)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPeace, 1, 0)));
        foreach (int other in new[] { 1, 2, 3 })
        {
            Assert.False(w.AtWar(0, other)); Assert.False(w.AtWar(other, 0)); Assert.Equal(0, w.Empires[other].Helping[0]);
        }
    }

    [Fact] public void Trust_grows_from_its_start_to_full_after_the_required_days()
    {
        var w = New(); Sign(w, 0, 1); var r = w.Content.Rules;
        Assert.Equal(r.TrustStart, w.Trust(0, 1));
        w.Day += r.TrustDays - 1; Assert.True(w.Trust(0, 1) < 100);
        w.Step(); Assert.Equal(100, w.Trust(0, 1));
    }

    [Fact] public void Both_partners_earn_the_same_trade_as_trust_grows()
    {
        var w = New(); Sign(w, 0, 1); var r = w.Content.Rules;
        long start = (long)r.TradePerColony * r.TrustStart / 100;
        Assert.Equal(start, w.Trade(0, 1)); Assert.Equal(start, w.Trade(1, 0));
        w.Day += r.TrustDays / 2;
        Assert.True(w.Trade(0, 1) > start); Assert.Equal(w.Trade(0, 1), w.Trade(1, 0));
    }

    [Fact] public void The_smaller_partner_sets_the_number_of_trading_colonies()
    {
        var w = New(); Sign(w, 0, 1); long one = w.Trade(0, 1); Assert.True(one > 0);
        w.Colonies.Add(new Colony { Owner = 0 }); Assert.Equal(one, w.Trade(0, 1)); Assert.Equal(one, w.Trade(1, 0));
        w.Colonies.Add(new Colony { Owner = 1 }); w.Colonies.Add(new Colony { Owner = 1 });
        Assert.Equal(2 * one, w.Trade(0, 1)); Assert.Equal(2 * one, w.Trade(1, 0));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void Trade_stops_when_an_enemy_or_a_siege_blocks_every_way(bool siege)
    {
        var w = New(); Sign(w, 0, 1); w.War(0, 2);
        var route = w.TradeRoute(0, 1); Assert.NotNull(route); Assert.True(route.Count > 2);
        foreach (int s in w.Systems[route[0]].Lanes)
        {
            if (siege) w.Systems[s].SiegeBy = 2; else w.Systems[s].Owner = 2;
        }
        Assert.Equal(0L, w.Trade(0, 1)); Assert.Equal(0L, w.Trade(1, 0));
        var open = w.Systems[route[1]]; open.Owner = -1; open.SiegeBy = -1;
        Assert.True(w.Trade(0, 1) > 0); Assert.True(w.Trade(1, 0) > 0);
    }

    [Fact] public void Partners_can_enter_and_draw_supply_away_from_their_own_borders()
    {
        var w = New(); Sign(w, 0, 1); int home = w.CapitalSystem(0);
        Assert.True(w.MayEnter(1, home)); Assert.Equal(w.Content.Rules.SystemSupply, w.SupplyLimit(1, home));
        Assert.False(w.MayEnter(2, home)); Assert.Equal(0, w.SupplyLimit(2, home));
    }

    [Fact] public void War_ends_at_the_loss_limit_and_a_recovered_system_does_not_count()
    {
        var w = New(); var r = w.Content.Rules;
        int stake = (r.WarLossMin + 1) * 100 / r.WarLossPercent + 1;
        var targets = Enumerable.Range(0, w.Systems.Count).Where(i => w.Systems[i].Owner < 0).Take(stake - 1).ToArray();
        foreach (int s in targets) w.Systems[s].Owner = 1;
        w.War(0, 1); int limit = w.WarLimit(1, 0); Assert.Equal(stake * r.WarLossPercent / 100, limit);
        void Take(int by, int s)
        {
            var f = w.AddFleet(by, s, r.CommandWidth, 0, 0);
            w.Systems[s].SiegeBy = by; w.Systems[s].Siege = w.SiegeNeeded(s) - 1;
            w.Step(); Assert.Equal(by, w.Systems[s].Owner); w.Fleets.Remove(f);
        }
        Take(0, targets[0]); Assert.Equal(1, w.Empires[1].Lost[0]);
        Take(1, targets[0]); Assert.Equal(0, w.Empires[1].Lost[0]); Assert.Equal(0, w.Empires[0].Lost[1]);
        for (int i = 0; i < limit; i++) { Assert.True(w.AtWar(0, 1)); Take(0, targets[i]); }
        Assert.False(w.AtWar(0, 1)); Assert.False(w.AtWar(1, 0));
    }

    [Fact] public void Saving_during_a_pact_and_a_war_preserves_the_next_year_of_bots()
    {
        var w = New(); Sign(w, 1, 2); w.War(0, 1); w.Steps(w.Content.Rules.DaysPerMonth);
        Assert.True(w.Allied(1, 2)); Assert.True(w.AtWar(2, 0));
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum()); int until = w.Day + Year(w);
        Assert.Equal(Game.Play(w, Game.Bots(4), until).Checksum(), Game.Play(loaded, Game.Bots(4), until).Checksum());
    }

    [Fact] public void Four_bots_including_one_peaceful_empire_keep_a_sound_world_for_forty_years()
    {
        var w = Env.New(1, 60, 4); var bots = Game.Bots(4); bots[0] = new Bot(0, new Style(Peaceful: true));
        int year = Year(w);
        Game.Play(w, bots, 40 * year, x => { if (x.Day % year == 0) Assert.Empty(x.Problems()); });
    }
}
