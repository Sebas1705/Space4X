using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class PrecedentTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static (World, Region) New()
    {
        var w = Env.New(1, 120, 2); w.Day = R.RegionPause - 1; var e = w.Empires[0]; e.Species = 2;
        int s = Enumerable.Range(0, w.Systems.Count).First(i => w.Systems[i].Owner < 0 && w.JumpsFromCapital(0, i) >= R.RegionJumps && w.Systems[i].Lanes.Any(j => w.Systems[j].Owner < 0));
        foreach (int i in new[] { s, w.Systems[s].Lanes.First(j => w.Systems[j].Owner < 0) })
        {
            int p = w.Planets.Count; w.Systems[i].Owner = 0; w.Systems[i].Planets.Add(p); e.Surveyed[i] = true;
            w.Planets.Add(new Planet { System = i, Size = 12, Habitability = 100, Richness = [100, 100, 100, 100], Colony = w.Colonies.Count });
            w.Colonies.Add(new Colony { Planet = p, Pops = [new PopGroup { Amount = 6000 }], Unemployed = 6000 });
        }
        var r = new Region { Seat = s, Tension = 500 }; e.Regions.Add(r); return (w, r);
    }

    private static void Order(World w, Command c, Refusal expected = Refusal.None)
    {
        var hash = w.Checksum(); Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum());
        Assert.Equal(expected, w.Submit(c)); if (expected != Refusal.None) Assert.Equal(hash, w.Checksum());
    }

    [Theory, InlineData(1), InlineData(537), InlineData(999)]
    public void Every_answer_moves_precedent_within_bounds(int start)
    {
        foreach (var d in Env.Content.Demands) for (int i = 0; i < d.Answers.Length; i++)
        {
            var (w, r) = New(); r.Asks = (int)d.Id; w.Empires[0].Precedent = start; w.Empires[0].Stock[(int)Res.Ore] = 2_000_000; // whoever has given a lot is asked for more
            Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, i));
            Assert.Equal(Math.Clamp(start + d.Answers[i].Precedent * 10, 0, 1000), w.Empires[0].Precedent);
        }
    }

    [Fact] public void Every_region_feels_its_own_empires_precedent()
    {
        var (w, r) = New(); var e = w.Empires[0]; e.Regions.Add(new Region { Seat = w.SystemsOf(0, r).First(i => i != r.Seat) });
        var before = e.Regions.Select(x => w.Pressure(0, x)).ToArray(); e.Precedent = 637;
        int envy = e.Precedent * R.PrecedentWeight / 1000; Assert.Equal(envy, w.Envy(0));
        for (int i = 0; i < e.Regions.Count; i++) Assert.Equal(before[i] + envy, w.Pressure(0, e.Regions[i]));
        r.Share = 15; int lax = e.Precedent * R.PrecedentLevy / 1000;
        Assert.Equal(lax, w.Lax(0)); Assert.Equal(lax, w.KeptAt(w.CapitalSystem(0)));
        Assert.Equal(lax + w.Share(r) + w.Withheld(r), w.KeptAt(r.Seat));
        Assert.Equal(0, w.KeptAt(w.Systems.FindIndex(s => s.Owner < 0))); Assert.Equal(0, w.KeptAt(w.CapitalSystem(1)));
        e.Precedent = 0; w.Empires[1].Precedent = 1000; Assert.Equal(0, w.Envy(0)); Assert.Equal(0, w.Lax(0));
        r.Share = 0; for (int i = 0; i < e.Regions.Count; i++) Assert.Equal(before[i], w.Pressure(0, e.Regions[i]));
    }

    [Theory, InlineData(Demand.Works), InlineData(Demand.Shield)]
    public void An_answer_needs_the_full_increased_price(Demand demand)
    {
        var (w, r) = New(); r.Asks = (int)demand; var a = w.Content.Demands[r.Asks].Answers[0]; var e = w.Empires[0];
        long price = 2L * a.Cost + a.Ships * w.ShipCost(0, 0); e.Precedent = 637;
        long cost = price * (1000 + e.Precedent) / 1000; Assert.Equal(cost, w.AnswerCost(0, r, a));
        var c = new Command(CommandKind.AnswerRegion, 0, r.Seat); int ore = (int)Res.Ore;
        e.Stock[ore] = cost - 1; Order(w, c, Refusal.NoFunds); e.Stock[ore] = cost; Order(w, c); Assert.Equal(0L, e.Stock[ore]);
    }

    private static int Faded(int p) => p - Math.Max(1, p / R.PrecedentMonths);

    [Theory, InlineData(1000), InlineData(537), InlineData(2)]
    public void Precedent_fades_each_month_and_stops_at_zero(int start)
    {
        var w = Env.New(); var e = w.Empires[0]; e.Precedent = start;
        for (int i = 0; i < 3; i++)
        {
            int before = e.Precedent; w.Steps(R.DaysPerMonth - 1); Assert.Equal(before, e.Precedent);
            w.Step(); Assert.Equal(before == 0 ? 0 : Faded(before), e.Precedent);
        }
    }

    [Fact] public void Silence_counts_as_the_last_answer()
    {
        var (w, r) = New(); r.Asks = (int)Demand.Works; r.Until = w.Day + 1; var answers = w.Content.Demands[r.Asks].Answers;
        w.Empires[0].Precedent = 600; w.Step(); Assert.Equal(-1, r.Asks);
        Assert.Equal(Faded(600) + answers[^1].Precedent * 10, w.Empires[0].Precedent);
        Assert.Contains(new WorldEvent(w.Day, EventKind.RegionAnswered, 0, r.Seat, (int)Demand.Works * 100 + answers.Length - 1), w.Events);
    }

    [Fact] public void A_new_state_does_not_inherit_precedent()
    {
        var (w, r) = New(); int id = w.Empires.Count; w.Empires[0].Precedent = 600;
        r.Tension = 1000; r.Warned = true; r.Calm = -100; w.Step();
        Assert.Equal(id, w.Systems[r.Seat].Owner); Assert.Equal(0, w.Empires[id].Precedent); Assert.Equal(Faded(600), w.Empires[0].Precedent);
    }

    [Fact] public void Saving_preserves_precedent()
    {
        var (w, r) = New(); r.Asks = (int)Demand.Works; Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, 0));
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Empires[0].Precedent, loaded.Empires[0].Precedent); Assert.Equal(w.Checksum(), loaded.Checksum());
        int until = w.Day + 400, n = w.Empires.Count;
        Assert.Equal(Game.Play(w, Game.Bots(n), until).Checksum(), Game.Play(loaded, Game.Bots(n), until).Checksum());
    }

    [Fact] public void The_first_answer_sets_the_highest_precedent_and_refusal_lowers_it()
    {
        foreach (var d in Env.Content.Demands)
        {
            Assert.All(d.Answers.Skip(1), a => Assert.True(d.Answers[0].Precedent > a.Precedent));
            Assert.True(d.Answers[^1].Precedent < 0);
        }
    }

    [Fact] public void Both_languages_show_the_numbers()
    {
        var c = SimHost.LoadContent(); string old = Texts.Language;
        try
        {
            foreach (string lang in Texts.Languages)
            {
                Texts.Language = lang; string line = RegionTexts.Precedent(c, 637); Assert.DoesNotContain("{", line);
                Assert.Contains((637 * R.PrecedentWeight / 1000).ToString(), line); Assert.Contains((637 * R.PrecedentLevy / 1000).ToString(), line);
                foreach (var d in c.Demands) foreach (var a in d.Answers)
                {
                    string effects = RegionTexts.Effects(c, a, false); Assert.DoesNotContain("{", effects);
                    if (a.Precedent != 0) Assert.Contains((a.Precedent > 0 ? "+" : "−") + Math.Abs(a.Precedent), effects);
                }
            }
        }
        finally { Texts.Language = old; }
    }
}
