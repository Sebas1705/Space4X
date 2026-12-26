using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class BannerTests
{
    private static readonly RulesDef R = Env.Content.Rules;

    private static void Order(World w, Command c, Refusal expected = Refusal.None)
    {
        var hash = w.Checksum(); var counts = (w.Log.Count, w.Events.Count);
        Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum()); Assert.Equal(counts, (w.Log.Count, w.Events.Count));
        Assert.Equal(expected, w.Submit(c)); if (expected != Refusal.None) Assert.Equal(hash, w.Checksum());
    }

    private static Banner Raise(World w, int fleet = -1, int template = 1, int size = 10)
    {
        Order(w, new(CommandKind.RaiseBanner, 0, fleet, template, size)); return w.Empires[0].Banners[^1];
    }

    private static World New()
    {
        var w = Env.New(); var e = w.Empires[0];
        e.Stock[(int)Res.Ore] = e.Stock[(int)Res.Power] = w.Storage(0); e.Income[(int)Res.Power] = R.MusterPower;
        return w;
    }

    private static Fleet Fill(World w, Banner b)
    {
        for (int i = 0; i < 300; i++)
        {
            var e = w.Empires[0]; e.Stock[(int)Res.Ore] = e.Stock[(int)Res.Power] = w.Storage(0);
            e.Income[(int)Res.Power] = R.MusterPower; w.Steps(10);
            var (here, coming, building) = w.Strength(0, b); Assert.True(here + coming + building <= b.Size);
            if (here == b.Size && b.Muster == (int)Muster.Ready) break;
        }
        Assert.Equal((b.Size, 0, 0), w.Strength(0, b)); Assert.Equal((int)Muster.Ready, b.Muster);
        var f = Assert.Single(w.Fleets, x => x.Owner == 0 && x.Banner == b.Id);
        Assert.Equal(b.Fleet, f.Id); Assert.Equal(b.Size, w.FleetSize(f)); return f;
    }

    [Fact] public void Only_free_fleets_and_valid_plans_fit_under_eight_banners()
    {
        var w = Env.New(); var f = w.AddFleet(0, w.CapitalSystem(0), 10, 0, 0); var other = w.AddFleet(1, w.CapitalSystem(1), 1, 0, 0);
        var c = new Command(CommandKind.RaiseBanner, 0, f.Id, 0, World.MinBanner);
        foreach (var bad in new[] { c with { B = -1 }, c with { B = w.Content.Templates.Length }, c with { C = World.MinBanner - 1 }, c with { C = World.MaxBanner + 1 } })
            Order(w, bad, Refusal.BadTarget);
        Order(w, c with { A = other.Id }, Refusal.NotYours); Order(w, c); Order(w, c, Refusal.BadTarget);
        for (int i = 1; i < World.MaxBanners; i++) Raise(w, size: World.MaxBanner);
        Order(w, c with { A = -1 }, Refusal.Full);
        int id = w.Empires[0].Banners[2].Id; Order(w, new(CommandKind.DropBanner, 0, id));
        Assert.Equal(id, Raise(w).Id);
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3)]
    public void The_yard_fills_one_fleet_to_its_size_and_mix(int template)
    {
        var w = New(); var b = Raise(w, -1, template, 30); w.Steps(10);
        var o = Assert.Single(w.Colonies[0].Queue); Assert.True(o.Ship); Assert.Equal(b.Id, o.Banner);
        int post = w.Neighbour(0); w.Systems[post].Owner = 0;
        Order(w, new(CommandKind.OrderBanner, 0, b.Id, (int)Stance.Guard, post));
        var f = Fill(w, b); w.Steps(100); Assert.Equal((30, 0, 0), w.Strength(0, b)); Assert.Equal(post, f.System);
        for (int t = 0; t < f.Ships.Length; t++)
            Assert.InRange(Math.Abs(f.Ships[t] * w.Content.Ships[t].Size - 30 * w.Content.Templates[template].Mix[t] / 100), 0, 1);
    }

    [Fact] public void Peace_keeps_an_ore_reserve()
    {
        var w = New(); var b = Raise(w); w.Empires[0].Stock[(int)Res.Ore] = R.MusterReserve - 1;
        w.Steps(10); Assert.Equal((int)Muster.Ore, b.Muster); Assert.Empty(w.Colonies[0].Queue);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void The_answer_is_even_in_peace_and_counters_the_largest_enemy_share_in_war(bool war)
    {
        var w = New(); w.AddFleet(1, w.CapitalSystem(1), 4, 3, 0); if (war) w.War(0, 1);
        var f = Fill(w, Raise(w, -1, 0, 30));
        for (int t = 0; t < f.Ships.Length; t++)
        {
            int wanted = war ? w.Content.Prey[t] == 1 ? 18 : 6 : 10;
            Assert.InRange(Math.Abs(f.Ships[t] * w.Content.Ships[t].Size - wanted), 0, 1);
        }
    }

    [Fact] public void A_lost_fleet_is_built_again()
    {
        var w = New(); var f = w.AddFleet(0, w.CapitalSystem(0), 10, 0, 0); var b = Raise(w, f.Id);
        w.Fleets.Remove(f); Assert.NotEqual(f.Id, Fill(w, b).Id);
    }

    [Fact] public void Dropping_a_banner_keeps_both_the_fleet_and_its_order()
    {
        var w = New(); var f = w.AddFleet(0, w.CapitalSystem(0), 2, 0, 0); var b = Raise(w, f.Id); w.Steps(10);
        var yard = w.Colonies[0]; var o = Assert.Single(yard.Queue); Assert.Equal(b.Id, o.Banner);
        Order(w, new(CommandKind.DropBanner, 0, b.Id)); Assert.Empty(w.Empires[0].Banners);
        Assert.Equal((0, 2), (f.Banner, w.FleetSize(f))); Assert.Same(o, Assert.Single(yard.Queue)); Assert.Equal(0, o.Banner);
        w.Steps(o.DaysLeft); Assert.Empty(yard.Queue); Assert.Equal(3, w.FleetSize(Assert.Single(w.Fleets))); Assert.Equal(0, f.Banner);
    }

    [Fact] public void A_larger_plan_adds_ships_and_a_smaller_one_scraps_none()
    {
        var w = New(); var f = w.AddFleet(0, w.CapitalSystem(0), 10, 0, 0); var b = Raise(w, f.Id);
        Order(w, new(CommandKind.PlanBanner, 0, b.Id, 2, 20)); w.Steps(10); Assert.True(w.Strength(0, b).Building > 0);
        Assert.Same(f, Fill(w, b)); var ships = f.Ships.ToArray();
        Order(w, new(CommandKind.PlanBanner, 0, b.Id, 1, 10)); w.Steps(100);
        Assert.Equal(10, b.Size); Assert.Equal(ships, f.Ships); Assert.Equal((20, 0, 0), w.Strength(0, b));
    }

    [Fact] public void A_banner_rests_at_its_base_until_it_is_lost()
    {
        var w = Env.New(); int home = w.CapitalSystem(0), post = w.Neighbour(0); w.Systems[post].Owner = 0;
        var f = w.AddFleet(0, home, 10, 0, 0); var b = Raise(w, f.Id);
        var c = new Command(CommandKind.OrderBanner, 0, b.Id, (int)Stance.Guard, post);
        Order(w, c with { C = w.CapitalSystem(1) }, Refusal.NotYours);
        Order(w, c); Order(w, c with { C = -1 }); Assert.Equal(-1, b.Base); Order(w, c);
        w.Steps(5 + w.TravelDays(f, home, post));
        for (int i = 0; i < 60; i++) { w.Step(); Assert.Equal(post, f.System); Assert.False(f.Moving); }
        w.Systems[post].Owner = 1; w.Steps(5); Assert.Equal(-1, b.Base);
    }

    [Fact] public void Only_the_carrier_can_set_a_base_or_an_errand_by_hand()
    {
        var w = New(); int home = w.CapitalSystem(0), post = w.Neighbour(0); w.Systems[post].Owner = 0;
        var f = w.AddFleet(0, post, 1, 0, 0); var b = Raise(w, f.Id); w.Steps(50);
        var joiner = Assert.Single(w.Fleets, x => x.Banner == b.Id && x != f);
        int outside = w.Systems.FindIndex(s => s.Owner < 0);
        Order(w, new(CommandKind.Move, 0, f.Id, home)); Assert.Equal((home, -1), (b.Base, b.Errand));
        Order(w, new(CommandKind.Move, 0, f.Id, post)); Assert.Equal((post, -1), (b.Base, b.Errand));
        Order(w, new(CommandKind.Move, 0, f.Id, outside)); Assert.Equal((post, outside), (b.Base, b.Errand));
        Order(w, new(CommandKind.Move, 0, joiner.Id, home)); Assert.Equal((post, outside), (b.Base, b.Errand));
        Order(w, new(CommandKind.Move, 0, joiner.Id, w.Systems.FindLastIndex(s => s.Owner < 0)));
        Assert.Equal((post, outside), (b.Base, b.Errand));
        Order(w, new(CommandKind.Move, 0, f.Id, home)); Assert.Equal((home, -1), (b.Base, b.Errand));
    }

    [Theory, InlineData(Stance.Hold), InlineData(Stance.Guard), InlineData(Stance.Campaign)]
    public void Stance_decides_whether_to_hold_relieve_or_besiege(Stance stance)
    {
        var w = Env.New(); int home = w.CapitalSystem(0), next = w.Neighbour(0); var s = w.Systems[next];
        var f = w.AddFleet(0, home, 30, 0, 0); var b = Raise(w, f.Id, 1, 30);
        Order(w, new(CommandKind.OrderBanner, 0, b.Id, (int)stance, -1)); w.War(1, 0);
        if (stance == Stance.Campaign)
        {
            s.Owner = 1; w.Steps(6 + w.TravelDays(f, home, next));
            Assert.Equal(next, f.System); Assert.Equal(0, s.SiegeBy); Assert.True(s.Siege > 0); return;
        }
        s.Owner = 0; var enemy = w.AddFleet(1, next, 1, 0, 0); w.Step(); Assert.Equal(1, s.SiegeBy);
        int border = w.Systems[home].Lanes.Concat(s.Lanes).First(i => i != next && i != home); w.Systems[border].Owner = 1;
        for (int i = 0; i < 300; i++)
        {
            w.Step();
            if (stance == Stance.Hold) { Assert.Equal(home, f.System); Assert.False(f.Moving); }
            else Assert.NotEqual(1, w.Systems[f.System].Owner);
        }
        if (stance == Stance.Hold) Assert.Equal(1, s.SiegeBy);
        else { Assert.Null(w.FindFleet(enemy.Id)); Assert.Equal((0, -1), (s.Owner, s.SiegeBy)); Assert.Equal(1, w.Systems[border].Owner); }
    }

    [Fact] public void Merging_keeps_one_banner_and_splitting_gives_the_part_none()
    {
        var w = Env.New(); int home = w.CapitalSystem(0); var a = w.AddFleet(0, home, 6, 0, 0); var b = w.AddFleet(0, home, 4, 0, 0);
        var kept = Raise(w, a.Id); Raise(w, b.Id); Order(w, new(CommandKind.Merge, 0, a.Id, b.Id));
        Assert.Same(kept, Assert.Single(w.Empires[0].Banners)); Assert.Equal((kept.Id, 10), (a.Banner, w.FleetSize(a)));
        Order(w, new(CommandKind.Split, 0, a.Id, 50)); Assert.Equal((kept.Id, 5), (a.Banner, w.FleetSize(a)));
        Assert.Equal((0, 5), (w.Fleets[^1].Banner, w.FleetSize(w.Fleets[^1])));
    }

    [Fact] public void Banners_lend_ships_in_a_war_and_share_them_again_in_peace()
    {
        var w = Env.New(); int home = w.CapitalSystem(0); var a = w.AddFleet(0, home, 20, 0, 0); var b = w.AddFleet(0, home, 5, 0, 0);
        var full = Raise(w, a.Id, 1, 30); var weak = Raise(w, b.Id, 1, 30); w.War(1, 0); w.Steps(5);
        Assert.Equal(25, w.FleetSize(Assert.Single(w.Fleets, f => f.Owner == 0))); Assert.Equal(0, w.Strength(0, weak).With);
        Order(w, new(CommandKind.PlanBanner, 0, full.Id, 1, 15)); w.Steps(5); Assert.Equal(25, w.Strength(0, full).With);
        w.Submit(new(CommandKind.OfferPeace, 0, 1)); w.Submit(new(CommandKind.OfferPeace, 1, 0)); Assert.False(w.AtWar(0, 1)); w.Steps(10);
        Assert.Equal(15, w.Strength(0, full).With); Assert.Equal(10, w.Strength(0, weak).With); Assert.Empty(w.Problems());
    }

    [Fact] public void Ordinary_ships_pass_over_a_banner_at_the_yard()
    {
        var w = Env.New(); var f = w.AddFleet(0, w.CapitalSystem(0), 10, 0, 0); Raise(w, f.Id);
        Order(w, new(CommandKind.BuildShip, 0, 0, 0)); w.Steps(100);
        Assert.Equal(10, w.FleetSize(f)); Assert.Equal(1, w.FleetSize(Assert.Single(w.Fleets, x => x.Banner == 0)));
    }

    [Fact] public void Saving_with_a_banner_in_the_yard_preserves_every_day_of_play()
    {
        var w = New(); var b = Raise(w, -1, 1, 30); w.Steps(50);
        Assert.True(b.Fleet >= 0); Assert.True(w.Strength(0, b).Building > 0);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum()); int until = w.Day + 400; var hashes = new Queue<ulong>();
        var style = new Style(Standing: true); Game.Play(w, Game.Bots(2, style), until, x => hashes.Enqueue(x.Checksum()));
        Game.Play(loaded, Game.Bots(2, style), until, x => Assert.Equal(hashes.Dequeue(), x.Checksum())); Assert.Empty(hashes);
    }

    [Theory, InlineData(1), InlineData(2)]
    public void Standing_orders_keep_the_world_sound_for_sixty_years(int seed)
    {
        var w = Env.New((ulong)seed); int year = 12 * R.DaysPerMonth;
        Game.Play(w, Game.Bots(2, new Style(Standing: true)), 60 * year, x => { if (x.Day % R.DaysPerMonth == 0) Assert.Empty(x.Problems()); });
        Assert.Equal(60 * year, w.Day); Assert.Contains(w.Log, x => x.Command.Kind == CommandKind.RaiseBanner);
    }

    [Theory, InlineData("[70, 20, 9]"), InlineData("[70, 30]")]
    public void A_fixed_mix_shares_out_one_hundred_percent_among_all_ship_types(string mix)
    {
        string json = Env.ContentJson.Replace("[70, 20, 10]", mix);
        Assert.Contains("template", Assert.Throws<InvalidDataException>(() => Content.FromJson(json)).Message);
    }
}
