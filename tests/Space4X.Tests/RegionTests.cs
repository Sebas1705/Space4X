using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class RegionTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static void Settle(World w, int s)
    {
        int p = w.Planets.Count; w.Systems[s].Owner = 0; w.Systems[s].Planets.Add(p); w.Empires[0].Surveyed[s] = true;
        w.Planets.Add(new Planet { System = s, Size = 12, Habitability = 100, Richness = [100, 100, 100, 100], Colony = w.Colonies.Count });
        w.Colonies.Add(new Colony { Planet = p, Pops = [new PopGroup { Amount = 6000 }], Unemployed = 6000 });
    }

    private static (World, Region) New(int voices = 2, int empires = 2)
    {
        var w = Env.New(1, 120, empires); w.Day = R.RegionPause - 1; w.Empires[0].Species = 2; // the first species is of one mind and its regions ask for nothing
        int s = Enumerable.Range(0, w.Systems.Count).First(i => w.Systems[i].Owner < 0 && w.JumpsFromCapital(0, i) >= R.RegionJumps && w.Systems[i].Lanes.Any(j => w.Systems[j].Owner < 0));
        Settle(w, s); if (voices > 1) Settle(w, w.Systems[s].Lanes.First(j => w.Systems[j].Owner < 0));
        var r = new Region { Seat = s, Tension = 500 }; w.Empires[0].Regions.Add(r); return (w, r);
    }

    private static void Order(World w, Command c, Refusal expected = Refusal.None)
    {
        var hash = w.Checksum(); var counts = (w.Log.Count, w.Events.Count);
        Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum()); Assert.Equal(counts, (w.Log.Count, w.Events.Count));
        Assert.Equal(expected, w.Submit(c)); if (expected != Refusal.None) Assert.Equal(hash, w.Checksum());
    }

    private static int Review(World w, Region r)
    {
        int start = r.Tension; w.Step(); int gap = w.Pressure(0, r) * 10 - start, step = gap / R.RegionMonths;
        return start + (step == 0 ? Math.Sign(gap) : step);
    }

    [Fact] public void Only_enough_colonies_can_ask()
    {
        var (w, r) = New(R.RegionVoices - 1); int near = w.Neighbour(0); w.Systems[near].Owner = 0;
        Assert.Null(w.RegionOf(near)); Assert.Same(r, w.RegionOf(r.Seat));
        r.Tension = 600; w.Step(); Assert.Equal(-1, r.Asks);
        int next = w.Systems[r.Seat].Lanes.First(i => w.Systems[i].Owner < 0); Settle(w, next);
        var other = new Region { Seat = next }; w.Empires[0].Regions.Add(other); Assert.Same(other, w.RegionOf(next));
        w.Empires[0].Regions.Remove(other); Assert.Same(r, w.RegionOf(next));
        w.Steps(R.DaysPerMonth - 1); r.Tension = R.RegionAsk * 10 - 1; r.Calm = w.Pressure(0, r) - R.RegionAsk - 1; w.Step();
        int d = (int)Demand.Works; var answers = w.Content.Demands[d].Answers;
        Assert.Equal((R.RegionAsk * 10, d, 1, w.Day + R.RegionDays), (r.Tension, r.Asks, r.Asked, r.Until));
        Assert.Contains(new WorldEvent(w.Day, EventKind.RegionAsked, 0, r.Seat, d), w.Events);
        w.Steps(R.RegionDays - 1); Assert.Equal(d, r.Asks); r.Calm = -100;
        int before = r.Tension + (w.Pressure(0, r) * 10 - r.Tension) / R.RegionMonths; w.Step();
        Assert.Equal((-1, before - answers[^1].Relief * 10), (r.Asks, r.Tension));
        Assert.Contains(new WorldEvent(w.Day, EventKind.RegionAnswered, 0, r.Seat, d * 100 + answers.Length - 1), w.Events);
    }

    [Theory, InlineData(0), InlineData(900)]
    public void Tension_moves_towards_pressure(int start)
    {
        var (w, r) = New(); r.Tension = start; Assert.Equal(Review(w, r), r.Tension);
        r.Asks = 0; r.Tension = start; Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, start == 0 ? 0 : 2));
        Assert.Equal(start == 0 ? 0 : 1000, r.Tension);
    }

    [Fact] public void Invalid_answers_are_refused()
    {
        var (w, r) = New(); var c = new Command(CommandKind.AnswerRegion, 0, r.Seat);
        Order(w, c, Refusal.BadTarget); r.Asks = (int)Demand.Works; var answers = w.Content.Demands[r.Asks].Answers;
        foreach (var bad in new[] { c with { A = w.CapitalSystem(0) }, c with { Empire = 1 }, c with { B = -1 }, c with { B = answers.Length } })
            Order(w, bad, Refusal.BadTarget);
        w.Empires[0].Stock[(int)Res.Ore] = 2 * answers[0].Cost - 1; Order(w, c, Refusal.NoFunds);
    }

    [Fact] public void Every_answer_delivers_its_terms()
    {
        foreach (var d in Env.Content.Demands) for (int i = 0; i < d.Answers.Length; i++)
        {
            var (w, r) = New(); r.Asks = (int)d.Id; var a = d.Answers[i]; var e = w.Empires[0];
            long ore = e.Stock[(int)Res.Ore]; Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, i));
            Assert.Equal(ore - 2L * a.Cost - a.Ships * w.ShipCost(0, 0), e.Stock[(int)Res.Ore]);
            Assert.Equal((-1, w.Day, 500 - a.Relief * 10), (r.Asks, r.Answered, r.Tension));
            Assert.All(w.ColoniesOf(0, r), c => Assert.Equal(a.Facilities, c.Built));
            Assert.Equal(a.Ships, w.Fleets.Where(f => f.Owner == 0 && f.System == r.Seat).Sum(f => f.Ships[0]));
            Assert.Equal(a.Share, w.Share(r)); Assert.Equal(a.Share > 0 && a.Days > 0 ? w.Day + a.Days : 0, r.ShareUntil);
            Assert.Equal((a.Council, a.Calm, (int)a.Promise), (r.Council, r.Calm, r.Promise));
        }
    }

    [Theory, InlineData(25, 0), InlineData(0, 30), InlineData(25, 30)]
    public void Share_and_withholding_cut_output(int share, int excess)
    {
        var (w, r) = New(); var c = w.Colonies[^1]; int i = (int)Res.Insight;
        c.Facilities[w.Content.FacilityFor[i]]++; w.Day = R.DaysPerMonth - w.Colonies.Count;
        r.Share = share; r.Tension = (R.RegionAsk + excess) * 10; w.Step();
        int held = excess * 2 / 3; Assert.Equal(held, w.Withheld(r)); Assert.True(c.LastOutput[i] > 0);
        Assert.Equal(c.LastOutput[i] * (100 - share - held) / 100, w.Empires[0].Stock[i]);
    }

    [Theory, InlineData(Demand.Works, true), InlineData(Demand.Works, false), InlineData(Demand.Shield, true), InlineData(Demand.Shield, false)]
    public void A_promise_is_judged_once(Demand d, bool kept)
    {
        var (w, r) = New(); w.Step(); r.Asks = (int)d; Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, 1));
        Assert.Equal(w.Day + w.Content.Demands[(int)d].Answers[1].Days, r.Due);
        if (d == Demand.Works)
        {
            Assert.Equal(2, r.Left); if (kept) foreach (var c in w.ColoniesOf(0, r)) c.Facilities[0]++; if (kept) w.Steps(R.DaysPerMonth - 1);
        }
        else if (kept)
        {
            w.AddFleet(0, r.Seat, R.RegionGuard, 0, 0); w.Steps(World.GuardMonths * R.DaysPerMonth - 1); Assert.Equal(1, r.Left);
        }
        if (!kept) w.Steps(r.Due - w.Day - 1);
        Assert.NotEqual(0, r.Promise); r.Tension = 500; int before = Review(w, r);
        Assert.Equal(0, r.Promise); Assert.Equal(before + (kept ? -R.PromiseKept : R.PromiseBroken) * 10, r.Tension);
        Assert.Contains(new WorldEvent(w.Day, kept ? EventKind.PromiseKept : EventKind.PromiseBroken, 0, r.Seat), w.Events);
    }

    private static void Leave(World w, Region r)
    {
        r.Tension = 1000; r.Warned = true; r.Calm = -100; w.Step();
    }

    [Fact] public void A_warned_region_leaves_and_accepts_peace()
    {
        var (w, r) = New(); var systems = w.SystemsOf(0, r); var colonies = w.ColoniesOf(0, r); int id = w.Empires.Count;
        Leave(w, r); var e = w.Empires[id]; Assert.Equal(0, e.Parent); Assert.Equal(r.Seat, e.Seat);
        Assert.Contains(new WorldEvent(w.Day, EventKind.Seceded, id, r.Seat, 0), w.Events); for (int o = 0; o < id; o++) Assert.Equal(e.Met[o], w.Empires[o].Met[id]);
        Assert.All(systems, s => Assert.Equal(id, w.Systems[s].Owner)); Assert.All(colonies, c => Assert.Equal(id, c.Owner));
        int types = w.Content.Ships.Length;
        var navy = w.Fleets.Where(f => f.Owner == id && f.System == w.SystemOf(e.Capital));
        for (int t = 0; t < types; t++) Assert.Equal(R.RegionMilitia * colonies.Count / types, navy.Sum(f => f.Ships[t]));
        foreach (var x in w.Empires) foreach (Array a in new Array[] { x.AtWar, x.PeaceOffer, x.Since, x.Pact, x.PactOffer, x.Stake, x.Lost, x.Helping }) Assert.Equal(id + 1, a.Length);
        Assert.Empty(w.Problems()); Assert.True(w.AtWar(0, id)); Order(w, new(CommandKind.OfferPeace, 0, id)); Assert.False(w.AtWar(0, id));
    }

    [Fact] public void Empires_have_a_limit()
    {
        var (w, r) = New(2, World.MaxEmpires); Leave(w, r);
        Assert.Equal(World.MaxEmpires, w.Empires.Count); Assert.Equal(0, w.Systems[r.Seat].Owner); Assert.Equal(1000, r.Tension);
    }

    [Theory, InlineData(0), InlineData(1), InlineData(2)]
    public void Saving_preserves_four_hundred_days_of_bots(int stage)
    {
        var (w, r) = New();
        if (stage == 2) Leave(w, r);
        else { w.Step(); Assert.Equal((int)Demand.Works, r.Asks); if (stage == 1) Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, 1)); }
        w.Steps(R.DaysPerMonth); using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum()); int until = w.Day + 400, n = w.Empires.Count;
        Assert.Equal(Game.Play(w, Game.Bots(n), until).Checksum(), Game.Play(loaded, Game.Bots(n), until).Checksum());
    }

    [Fact] public void Every_demand_and_answer_has_words_in_both_languages()
    {
        var c = SimHost.LoadContent(); string old = Texts.Language;
        try
        {
            foreach (string lang in Texts.Languages) foreach (var d in c.Demands)
            {
                Texts.Language = lang; string k = "demand." + d.Id; Assert.NotEqual(k, Texts.Get(k)); Assert.NotEqual(k + ".text", Texts.Get(k + ".text"));
                foreach (var a in d.Answers)
                {
                    string key = k + "." + a.Id; Assert.NotEqual(key, Texts.Get(key)); Assert.NotEqual(key + ".done", Texts.Get(key + ".done"));
                    Assert.DoesNotContain("{", RegionTexts.Effects(c, a, true));
                }
            }
        }
        finally { Texts.Language = old; }
    }
}
