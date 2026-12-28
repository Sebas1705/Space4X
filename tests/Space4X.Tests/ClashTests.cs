using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

/// <summary>What is said about a battle while it lasts.</summary>
[Collection("Host")] // the language of the texts is shared
public class ClashTests
{
    private static (World W, int Place) Field(int[] a, int[] b, int seed = 1)
    {
        var w = Env.New((ulong)seed, 60, 3); w.Fleets.Clear(); int place = Enumerable.Range(0, 60).First(s => w.Systems[s].Owner < 0 && w.DwellerAt(s) < 0); foreach (var (p, q) in new[] { (0, 1), (1, 0) }) { w.Empires[p].AtWar[q] = true; w.Empires[p].Since[q] = w.Day; w.Empires[p].Stake[q] = 50; }
        w.AddFleet(0, place, a[0], a[1], a[2]); w.AddFleet(1, place, b[0], b[1], b[2]); return (w, place);
    }

    [Fact] public void Nothing_is_foreseen_where_nobody_fights()
    {
        var (w, place) = Field([5, 5, 5], [5, 5, 5]); Assert.NotNull(w.Foresee(place)); Assert.Null(w.Foresee(w.CapitalSystem(2))); w.Empires[0].AtWar[1] = w.Empires[1].AtWar[0] = false; Assert.Null(w.Foresee(place));
    }

    [Fact] public void Foreseeing_changes_nothing()
    {
        var (w, place) = Field([20, 8, 4], [10, 10, 10]); ulong before = w.Checksum(); w.Foresee(place); Assert.Equal(before, w.Checksum());
    }

    [Fact] public void What_is_foreseen_comes_true()
    {
        int right = 0, all = 0, near = 0;
        for (int k = 0; k < 60; k++)
        {
            var rng = new Random(k); int[] Ships() => [rng.Next(4, 24), rng.Next(3, 18), rng.Next(2, 14)]; var (w, place) = Field(Ships(), Ships(), k + 1); var end = w.Foresee(place)!; if (end.Winner < 0 || end.Left < 25) continue; all++; int began = w.Day;
            while (w.Fleets.Where(f => f.System == place).Select(f => f.Owner).Distinct().Count() > 1) { foreach (var f in w.Fleets) f.Supply = Env.Content.Rules.SupplyDays; w.Step(); }
            if (w.Fleets.First(f => f.System == place).Owner == end.Winner) right++; if (Math.Abs(w.Day - began - end.Days) <= 6 + end.Days / 4) near++;
        }
        Assert.True(all > 20, $"{all}"); Assert.True(right * 100 >= all * 97, $"{right} of {all}"); Assert.True(near * 100 >= all * 90, $"{near} of {all}");
    }

    [Fact] public void Losses_are_counted_while_the_battle_lasts_and_then_forgotten()
    {
        var (w, place) = Field([20, 8, 4], [9, 5, 3]); int Alive(int o, int t) => w.Fleets.Where(f => f.Owner == o).Sum(f => f.Ships[t]); int[] was = [20, 8, 4];
        for (int d = 0; d < 20; d++) w.Step(); Assert.True(w.Clashes.ContainsKey(place)); for (int t = 0; t < 3; t++) Assert.Equal(was[t] - Alive(0, t), w.Clashes[place].Lost[0, t]);
        w.Fleets.RemoveAll(f => f.Owner == 1); w.Step(); Assert.Empty(w.Clashes);
    }

    [Fact] public void The_screen_is_told_who_fights_on_which_side_and_who_is_winning()
    {
        using var h = new SimHost(new Setup(1, 60, 3), human: 1); string file = Path.GetTempFileName();
        try
        {
            var (w, place) = Field([30, 14, 8], [8, 5, 3]); using (var to = File.Create(file)) { h.Save(file + ".s"); for (int i = 0; i < 400 && !File.Exists(file + ".s"); i++) Thread.Sleep(10); Thread.Sleep(50); byte[] head = File.ReadAllBytes(file + ".s"); to.Write(head, 0, 24); SaveGame.Write(to, w); }
            int game = h.Current.Game; h.Load(file); for (int i = 0; i < 400 && h.Current.Game == game; i++) Thread.Sleep(10); var b = Assert.Single(h.Current.Battles); Assert.Equal(place, b.System); Assert.Equal(2, b.Sides.Length); int me = h.Current.Human;
            if (me is 0 or 1) Assert.Equal(me, b.Sides[0].Empire); Assert.Equal([0, 1], b.Sides.Select(s => s.Camp)); Assert.Equal(0, b.Winner); Assert.InRange(b.Sides.Sum(s => s.Might), 99, 101); Assert.True(b.Sides.First(s => s.Empire == 0).Might > 60); Assert.Equal(b.Sides[0].Empire == 0, b.Edge > 0);
        }
        finally { File.Delete(file); File.Delete(file + ".s"); }
    }

    [Theory]
    [InlineData(60, 40, 0, 40, 0, "Vas ganando")]
    [InlineData(60, 40, 0, 10, 0, "Está muy igualada")]
    [InlineData(30, 70, 1, 40, 0, "Vas perdiendo")]
    [InlineData(60, 40, 0, 40, 5, "Va ganando E0")]
    [InlineData(50, 50, -1, 0, 0, "Está muy igualada")]
    public void The_verdict_is_said_from_the_side_of_who_plays(int mine, int theirs, int winner, int left, int human, string expected)
    {
        string was = Texts.Language; try { Texts.Language = "es"; Assert.Equal(expected, BattleTexts.Verdict(new BattleView(3, 0, [new SideView(0, 0, [1, 0, 0], [0, 0, 0], 1, mine), new SideView(1, 1, [1, 0, 0], [0, 0, 0], 1, theirs)], winner, 40, left), human, e => $"E{e}")); } finally { Texts.Language = was; }
    }

    [Fact] public void The_end_of_a_battle_is_told_in_round_figures()
    {
        BattleView In(int winner, int days) => new(3, 0, [], winner, days, 50); string was = Texts.Language;
        try { Texts.Language = "en"; Assert.Contains("10 days", BattleTexts.End(In(0, 1))); Assert.Contains("70 days", BattleTexts.End(In(0, 74))); Assert.Contains("3 months", BattleTexts.End(In(0, 80))); Assert.Equal(Texts.Get("battle.end.long"), BattleTexts.End(In(-1, 0))); } finally { Texts.Language = was; }
    }
}
