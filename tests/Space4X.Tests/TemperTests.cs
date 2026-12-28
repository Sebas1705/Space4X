using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class TemperTests
{
    [Theory, InlineData(2, 0), InlineData(6, 3), InlineData(7, 0), InlineData(9, -1)]
    public void Nobody_shares_a_character_until_all_are_taken_and_the_player_has_none(int empires, int player)
    {
        var w = new World(Env.Content, new Setup(5, 80, empires, Player: player)); var rivals = w.Empires.Where((_, i) => i != player).Select(e => e.Temper).ToArray();
        Assert.All(rivals, t => Assert.InRange(t, 1, World.Tempers)); Assert.Equal(Math.Min(World.Tempers, rivals.Length), rivals.Distinct().Count());
        Assert.True(rivals.GroupBy(t => t).Max(g => g.Count()) <= (rivals.Length + World.Tempers - 1) / World.Tempers); if (player >= 0) Assert.Equal(0, w.Empires[player].Temper);
        Assert.Equal(w.Checksum(), new World(Env.Content, new Setup(5, 80, empires, Player: player)).Checksum());
    }

    [Fact] public void Other_games_deal_other_characters() => Assert.True(Enumerable.Range(1, 30).Select(s => new World(Env.Content, new Setup((ulong)s, 40, 2, Player: 0)).Empires[1].Temper).Distinct().Count() == World.Tempers);

    [Fact] public void Two_empires_meet_once_when_their_borders_touch_and_a_save_remembers()
    {
        var w = Env.New(); int home = w.CapitalSystem(0), next = w.Systems[home].Lanes[0]; Assert.False(w.Empires[0].Met[1]); if (w.Systems[next].Owner < 0) w.Systems[next].Owner = 1;
        int met = 0; void Month() { for (int d = 0; d < Env.Content.Rules.DaysPerMonth; d++) { w.Events.Clear(); w.Step(); foreach (var e in w.Events.Where(e => e.Kind == EventKind.Met)) { met++; Assert.Equal((0, 1), (e.Empire, e.A)); } } }
        Month(); Month(); Assert.Equal(1, met); Assert.True(w.Empires[0].Met[1] && w.Empires[1].Met[0]); w.Empires[1].Temper = (int)Temper.Schemer;
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var u = SaveGame.Read(m, Env.Content); Assert.True(u.Empires[0].Met[1]); Assert.Equal((int)Temper.Schemer, u.Empires[1].Temper); Assert.Equal(w.Checksum(), u.Checksum());
    }

    [Theory, InlineData(Temper.Recluse, false), InlineData(Temper.Oathkeeper, false), InlineData(Temper.Hunter, true), InlineData(Temper.Reckoner, true)]
    public void Who_attacks_a_weak_neighbour_that_did_nothing(Temper temper, bool attacks) => Assert.Equal(attacks, Begins(temper, _ => { }));

    [Theory, InlineData(Temper.Trader), InlineData(Temper.Oathkeeper), InlineData(Temper.Hunter)]
    public void All_but_recluses_attack_whoever_is_about_to_win(Temper temper) => Assert.True(Begins(temper, Win));
    [Fact] public void Recluses_keep_to_themselves_even_then() => Assert.False(Begins(Temper.Recluse, Win));

    [Fact] public void Nobody_who_lives_from_war_is_ruled_by_the_Round()
    {
        foreach (var t in new[] { Temper.Hunter, Temper.Schemer, Temper.Reckoner }) { var w = Env.New().Alike(State.Round); w.Give(1, (int)t); Assert.False(w.Ruled(1, State.Round)); }
        var calm = Env.New().Alike(State.Round); calm.Give(1, (int)Temper.Recluse); Assert.True(calm.Ruled(1, State.Round));
    }

    [Fact] public void Whoever_runs_out_of_something_talks_business()
    {
        var w = Env.New(); var e = w.Empires[0]; Array.Fill(e.Stock, 500_000L); Array.Fill(e.Income, 1000L); Assert.False(Bot.Lacks(w, 0));
        e.Income[(int)Res.Ore] = -1000; Assert.False(Bot.Lacks(w, 0)); e.Stock[(int)Res.Ore] = 0; Assert.True(Bot.Lacks(w, 0));
    }

    private static void Win(World w) => w.Empires[1].Work = new() { At = w.CapitalSystem(1), Stage = w.Content.Rules.WorkStages - 1 };

    private static bool Begins(Temper temper, Action<World> change)
    {
        var w = Env.New(); w.Empires[0].Temper = (int)temper; w.Day = 3600; int home = w.CapitalSystem(0); foreach (int n in w.Systems[home].Lanes) if (w.Systems[n].Owner < 0) { w.Systems[n].Owner = 1; break; }
        w.AddFleet(0, home, 40, 20, 10); change(w); var bot = new Bot(0, new Style()); for (int d = 0; d < 360 && !w.AtWar(0, 1); d++) { bot.Act(w); w.Step(); }
        return w.AtWar(0, 1);
    }

    [Fact] public void Every_character_has_something_to_say_in_both_languages()
    {
        string was = Texts.Language; try
        {
            foreach (string language in Texts.Languages) foreach (var t in Enum.GetValues<Temper>().Skip(1))
            {
                Texts.Language = language; foreach (string k in new[] { "", ".text", ".tip" }) Assert.False(string.IsNullOrWhiteSpace(Texts.Get($"temper.{t}{k}")));
                foreach (var m in Enum.GetValues<TemperTexts.Moment>()) for (int i = 0; i < 2; i++) Assert.Contains($"say.{t}.{m}.{i}", TemperTexts.All);
            }
        }
        finally { Texts.Language = was; }
    }
}
