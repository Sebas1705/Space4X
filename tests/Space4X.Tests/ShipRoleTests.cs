using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class ShipRoleTests
{
    [Fact] public void A_third_of_the_size_in_aegis_shelters_the_whole_fleet()
    {
        var c = Env.Content;
        Assert.Equal(0, c.Sheltered(0, [0, 0, 1]));
        for (int n = 0; n <= 12; n++)
            Assert.Equal(Math.Min(1000, n * 250), c.Sheltered(36, [36 - 3 * n, 0, n]));
    }

    [Fact] public void Only_the_sheltered_side_takes_less_damage()
    {
        (long Sheltered, long Open) Damage(Content c)
        {
            var w = new World(c, new Setup(1, 40, 2)); w.War(0, 1);
            int s = w.Systems.FindIndex(x => x.Owner < 0);
            var a = w.AddFleet(0, s, 0, 0, 3); var b = w.AddFleet(1, s, 8, 0, 0); w.Step();
            return (a.Damage[2], b.Damage[0]);
        }
        var c = Env.Content; int percent = c.Rules.CoverPercent;
        var low = Damage(Content.FromJson(Env.ContentJson.Replace($"\"coverPercent\": {percent}", "\"coverPercent\": 1")));
        var normal = Damage(c);
        Assert.True(normal.Open > 0); Assert.Equal(low.Open, normal.Open);
        Assert.True(normal.Sheltered > 0 && normal.Sheltered < low.Sheltered);
        // Eight needles deal a multiple of ten before cover, so rounding up recovers the original hit.
        long hit = (low.Sheltered * 100 + 98) / 99;
        Assert.Equal(hit * (100 - percent) / 100, normal.Sheltered);
    }

    [Theory, InlineData(36), InlineData(120)]
    public void Each_role_beats_its_prey_and_an_even_mix_beats_all_three(int size)
    {
        int arcs = size / 6, aegis = size / 9;
        int[][] fleets = [[size, 0, 0], [0, size / 2, 0], [0, 0, size / 3], [size - 2 * arcs - 3 * aegis, arcs, aegis]];
        for (ulong seed = 1; seed <= 5; seed++)
        {
            void Beats(int winner, int loser)
            {
                var w = Env.New(seed); int s = w.Systems.FindIndex(x => x.Owner < 0);
                var a = w.AddFleet(0, s, fleets[winner].ToArray()); var b = w.AddFleet(1, s, fleets[loser].ToArray());
                for (int d = 0; d < 500 && !a.Empty && !b.Empty; d++)
                {
                    a.Supply = b.Supply = w.Content.Rules.SupplyDays;
                    w.Empires[0].AtWar[1] = w.Empires[1].AtWar[0] = true; w.Step();
                }
                Assert.True(!a.Empty && b.Empty, $"Fleet {winner} failed to beat {loser} at size {size} with seed {seed}");
            }
            Beats(0, 1); Beats(1, 2); Beats(2, 0);
            Beats(3, 0); Beats(3, 1); Beats(3, 2);
        }
    }

    [Fact] public void Aegis_advance_a_siege_faster_within_the_command_width()
    {
        long Advance(int type, int count)
        {
            var w = Env.New(); int s = w.CapitalSystem(1); w.War(0, 1);
            int[] ships = [0, 0, 0]; ships[type] = count;
            var f = w.AddFleet(0, s, ships); int size = w.FleetSize(f); w.Step();
            Assert.Equal((long)count * w.Content.Ships[type].Siege * Math.Min(size, w.Content.Rules.CommandWidth) / size, w.Systems[s].Siege);
            return w.Systems[s].Siege;
        }
        long aegis = Advance(2, 13);
        Assert.True(aegis > Advance(0, 40)); Assert.True(aegis > Advance(1, 20)); Advance(2, 20);
    }

    [Fact] public void A_fleet_travels_at_the_speed_of_its_slowest_ship()
    {
        var w = Env.New(); int from = w.CapitalSystem(0), to = w.CapitalSystem(1);
        int Days(params int[] ships) => w.TravelDays(w.AddFleet(0, from, ships), from, to);
        int needle = Days(1, 0, 0), arc = Days(0, 1, 0), aegis = Days(0, 0, 1);
        Assert.True(needle < arc && arc < aegis);
        Assert.Equal(arc, Days(10, 1, 0)); Assert.Equal(aegis, Days(10, 10, 1));
    }

    [Theory]
    [InlineData("\"siege\": 5", "\"siege\": 0")]
    [InlineData("\"cover\": 9", "\"cover\": -1")]
    [InlineData("\"coverPercent\": 25", "\"coverPercent\": 100")]
    public void Invalid_siege_and_cover_values_are_refused(string before, string after) =>
        Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson.Replace(before, after)));

    [Fact] public void A_lost_aegis_no_longer_shelters_the_fleet()
    {
        var w = Env.New(); int s = w.Systems.FindIndex(x => x.Owner < 0); w.War(0, 1);
        var f = w.AddFleet(0, s, 12, 0, 2); w.AddFleet(1, s, 0, 10, 0);
        int before = w.Content.Sheltered(w.FleetSize(f), f.Ships);
        f.Damage[2] = w.Content.Ships[2].Hull * 100L - 1; w.Step();
        Assert.Equal(1, f.Ships[2]); Assert.True(w.Content.Sheltered(w.FleetSize(f), f.Ships) < before);
    }
}
