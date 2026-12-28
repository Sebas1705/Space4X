using System.Text.Json.Nodes;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class StateTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static Command Reform(State to) => new(CommandKind.Reform, 0, (int)to);

    [Fact] public void The_first_state_is_chosen_and_the_rest_depend_on_the_seed()
    {
        int[] Others(ulong seed, State first)
        {
            var w = new World(Env.Content, new Setup(seed, 60, 6, FirstState: (int)first, Player: 0, FirstPast: Setup.NoPasts));
            Assert.True(w.Ruled(0, first));
            return w.Empires.Skip(1).Select(e => e.State).ToArray();
        }

        var others = Others(1, State.Watch);
        foreach (var state in Enum.GetValues<State>()) Assert.Equal(others, Others(1, state));
        Assert.Equal(others, Others(1, State.Watch));
        Assert.Contains(Enumerable.Range(2, 8), seed => !others.SequenceEqual(Others((ulong)seed, State.Watch)));
        foreach (int bad in new[] { -1, Env.Content.States.Length })
            Assert.Throws<ArgumentException>(() => new World(Env.Content, new Setup(1, FirstState: bad, FirstPast: Setup.NoPasts)));
    }

    [Fact] public void The_Helm_strengthens_a_talent()
    {
        var w = Env.New();
        var p = new Person { Skill = 2, Until = int.MaxValue };
        w.Empires[0].People.Add(p);
        Assert.Equal(10, w.Gives(0, p));
        w.Alike(State.Helm);
        Assert.Equal(16, w.Gives(0, p));
    }

    [Theory, InlineData(Farewell.Age), InlineData(Farewell.Anger), InlineData(Farewell.Dismissed)]
    public void Each_farewell_restarts_the_same_period_of_grief(Farewell why)
    {
        var w = Env.New().Alike(State.Helm);
        var e = w.Empires[0];
        void Leave()
        {
            e.People.Add(new Person { Until = why == Farewell.Age ? w.Day + 1 : int.MaxValue,
                Trust = why == Farewell.Anger ? 0 : 50, Since = w.Day - R.PersonDays });
            if (why == Farewell.Dismissed) Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Dismiss, 0, 0)));
            else w.Steps(R.DaysPerMonth - w.Day % R.DaysPerMonth);
            Assert.Null(w.Seated(0, 0));
            Assert.Equal(why, World.Gone(w.Events.Last(x => x.Kind == EventKind.PersonLeft).B).Why);
            Assert.Equal(-w.StateOf(0).Price, w.Bonus(0, Effect.Stability));
        }

        Leave();
        int firstEnd = w.Day + R.StateGrief;
        w.Day += R.DaysPerMonth;
        Leave();
        int end = w.Day + R.StateGrief;
        w.Day = firstEnd;
        Assert.Equal(-12, w.Bonus(0, Effect.Stability));
        w.Day = end - 1;
        Assert.Equal(-12, w.Bonus(0, Effect.Stability));
        w.Step();
        Assert.Equal(0, w.Bonus(0, Effect.Stability));
    }

    [Theory, InlineData(State.Round), InlineData(State.Ledger), InlineData(State.Watch)]
    public void Only_the_Helm_grieves(State state)
    {
        var w = Env.New().Alike(state);
        w.Empires[0].People.Add(new Person { Until = 1 });
        w.Steps(R.DaysPerMonth);
        Assert.Empty(w.Empires[0].People);
        Assert.Equal(0, w.Bonus(0, Effect.Stability));
    }

    private static Region Frontier(World w)
    {
        w.Empires[0].Species = 2;
        int seat = Enumerable.Range(0, w.Systems.Count).First(i => w.Systems[i].Owner < 0 &&
            w.JumpsFromCapital(0, i) >= R.RegionJumps && w.Systems[i].Lanes.Any(j => w.Systems[j].Owner < 0));
        foreach (int s in new[] { seat, w.Systems[seat].Lanes.First(j => w.Systems[j].Owner < 0) })
        {
            int p = w.Planets.Count;
            w.Systems[s].Owner = 0;
            w.Systems[s].Planets.Add(p);
            w.Empires[0].Surveyed[s] = true;
            w.Planets.Add(new Planet { System = s, Size = 12, Habitability = 100, Richness = [100, 100, 100, 100], Colony = w.Colonies.Count });
            w.Colonies.Add(new Colony { Planet = p, Pops = [new PopGroup { Amount = 6000 }], Unemployed = 6000 });
        }
        var region = new Region { Seat = seat, Tension = 500 };
        w.Empires[0].Regions.Add(region);
        return region;
    }

    [Fact] public void The_Round_calms_regions_and_can_defend_itself_but_never_starts_a_war()
    {
        var w = Env.New(1, 120);
        var region = Frontier(w);
        int pressure = w.Pressure(0, region);
        w.Empires[0].State = (int)State.Round;
        Assert.Equal(pressure - w.StateOf(0).Amount, w.Pressure(0, region));
        Assert.Equal(w.PactRoom(1) + 1, w.PactRoom(0));
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 0, 1)));
        w.War(1, 0);
        Assert.True(w.AtWar(0, 1));
        Take(w, w.CapitalSystem(1));
    }

    [Theory, InlineData(State.Helm), InlineData(State.Round), InlineData(State.Ledger), InlineData(State.Watch)]
    public void A_region_that_leaves_chooses_a_different_state(State parent)
    {
        var w = Env.New(1, 120).Alike(parent);
        var r = Frontier(w);
        r.Warned = true; r.Tension = 1000; r.Calm = -100;
        w.Day = R.RegionPause - 1;
        w.Step();
        int child = w.Systems[r.Seat].Owner;
        Assert.Equal(2, child);
        Assert.NotEqual(parent, w.StateOf(child).Id);
        Assert.True(w.Ruled(child, w.StateOf(child).Id));
    }

    [Fact] public void The_Ledger_pays_interest_into_stores_and_monthly_income()
    {
        var w = Env.New();
        var control = Env.New().Alike(State.Helm);
        // Remove power production so the Ledger's production gift cannot affect the comparison.
        foreach (var game in new[] { w, control })
        {
            game.Colonies[0].Facilities[Env.Content.FacilityFor[(int)Res.Power]] = 0;
            game.Empires[0].Stock = [123456, 234567, 345678, 456789];
            game.Steps(R.DaysPerMonth - 1);
        }
        Assert.Equal(1234L, w.Interest(0, Res.Power));
        Assert.Equal(2345L, w.Interest(0, Res.Ore));
        Assert.Equal(0L, w.Interest(0, Res.Food));
        Assert.Equal(0L, w.Interest(0, Res.Insight));
        w.Step(); control.Step();
        foreach (var res in Enum.GetValues<Res>())
        {
            int i = (int)res;
            var e = w.Empires[0]; var other = control.Empires[0];
            long earned = res is Res.Power or Res.Ore ? other.Stock[i] / 100 : 0;
            Assert.Equal(other.Stock[i] + earned, e.Stock[i]);
            Assert.Equal(other.Income[i] + earned, e.Income[i]);
        }
        foreach (var state in new[] { State.Helm, State.Round, State.Watch })
        {
            w.Alike(state);
            Assert.All(Enum.GetValues<Res>(), res => Assert.Equal(0L, w.Interest(0, res)));
        }
    }

    private static void Take(World w, int site)
    {
        w.AddFleet(0, site, 1, 0, 0);
        w.Systems[site].SiegeBy = 0;
        w.Systems[site].Siege = w.SiegeNeeded(site) - 1;
        w.Step();
        Assert.Equal(0, w.Systems[site].Owner);
    }

    [Theory, InlineData(State.Watch, false, 100000L), InlineData(State.Watch, true, 200000L), InlineData(State.Ledger, true, 0L)]
    public void Siege_pays_the_Watch_once_for_the_system_and_again_for_each_colony(State state, bool inhabited, long reward)
    {
        var w = Env.New().Alike(state);
        int site = inhabited ? w.CapitalSystem(1) : w.Neighbour(1);
        w.Systems[site].Owner = 1;
        w.War(0, 1);
        var e = w.Empires[0];
        long ore = e.Stock[(int)Res.Ore];
        Take(w, site);
        Assert.Equal(ore + reward, e.Stock[(int)Res.Ore]);
        Assert.Equal(0L, e.Income[(int)Res.Ore]);
        Assert.Equal(0L, e.Accumulating[(int)Res.Ore]);
    }

    [Fact] public void The_Watch_can_break_the_peace_at_exactly_half_a_truce()
    {
        var w = Env.New();
        w.Empires[0].State = (int)State.Watch;
        w.War(0, 1);
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPeace, 0, 1)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPeace, 1, 0)));
        Assert.Equal(R.TruceDays, w.Truce(1));
        Assert.Equal(R.TruceDays / 2, w.Truce(0));
        w.Day += R.TruceDays / 2 - 1;
        Assert.Equal(Refusal.NotAllowed, w.Submit(new(CommandKind.DeclareWar, 0, 1)));
        w.Day++;
        Assert.Equal(Refusal.NotAllowed, w.Check(new(CommandKind.DeclareWar, 1, 0)));
        w.War(0, 1);
    }

    [Fact] public void A_long_peace_costs_the_Watch_stability_until_war()
    {
        var w = Env.New().Alike(State.Watch);
        Assert.Equal(R.StatePeace, w.PeaceLeft(0));
        w.Day = R.StatePeace - 1;
        Assert.Equal(1, w.PeaceLeft(0));
        Assert.Equal(0, w.Bonus(0, Effect.Stability));
        w.Day++;
        Assert.Equal(0, w.PeaceLeft(0));
        Assert.Equal(-w.StateOf(0).Price, w.Bonus(0, Effect.Stability));
        w.War(0, 1);
        Assert.Equal(-1, w.PeaceLeft(0));
        Assert.Equal(0, w.Bonus(0, Effect.Stability));
    }

    [Fact] public void Reform_requires_a_different_valid_state_peace_and_time_since_settlement()
    {
        var w = Env.New();
        var order = Reform(State.Round);
        w.Empires[0].Settled = 37;
        w.Day = 37 + R.StateDays - 1;
        Assert.Equal(Refusal.Busy, w.Submit(order));
        w.Day++;
        foreach (int target in new[] { -1, (int)State.Ledger, Env.Content.States.Length })
            Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.Reform, 0, target)));
        Assert.Equal(Refusal.None, w.Check(order));
        w.War(1, 0);
        Assert.Equal(Refusal.NotAllowed, w.Submit(order));
    }

    [Fact] public void Reform_changes_trust_once_and_suspends_both_rules_and_their_gifts()
    {
        var w = Env.New(); w.Day = R.StateDays;
        var e = w.Empires[0];
        var creed = Env.Content.Creeds[(int)Env.Content.States[(int)State.Round].Creed];
        var supporter = new Person { Creed = (int)creed.Id, Until = int.MaxValue };
        var rival = new Person { Creed = (int)creed.Rival, Seat = 1, Until = int.MaxValue };
        e.People.AddRange([supporter, rival]);
        var order = Reform(State.Round);
        Assert.True(w.Ruled(0, State.Ledger));
        Assert.Equal(6, w.Bonus(0, Effect.Power));
        var hash = w.Checksum();
        Assert.Equal(Refusal.None, w.Check(order));
        Assert.Equal(hash, w.Checksum());
        Assert.Empty(w.Log); Assert.Empty(w.Events);
        Assert.Equal(Refusal.None, w.Submit(order));
        Assert.Equal(50 + R.QuarrelWon, supporter.Trust);
        Assert.Equal(50 - R.QuarrelLost, rival.Trust);
        Assert.Equal(new WorldEvent(w.Day, EventKind.Reformed, 0, (int)State.Round), Assert.Single(w.Events));
        Assert.Equal(w.Day + R.StateChange, e.Settled);
        var gifts = w.StateOf(0).Gifts.Concat(Env.Content.States[(int)State.Ledger].Gifts);
        for (int day = 0; day < R.StateChange; day++, w.Day++)
        {
            Assert.False(w.Ruled(0, State.Ledger));
            Assert.False(w.Ruled(0, State.Round));
            Assert.Equal(0L, w.Interest(0, Res.Ore));
            Assert.Equal(World.MaxPacts, w.PactRoom(0));
            Assert.Equal(-R.StateUnrest, w.Bonus(0, Effect.Stability));
            foreach (var gift in gifts) Assert.Equal(0, w.Bonus(0, gift.Effect));
        }
        Assert.True(w.Ruled(0, State.Round));
        Assert.Equal(World.MaxPacts + 1, w.PactRoom(0));
        Assert.Equal(0, w.Bonus(0, Effect.Stability));
        foreach (var gift in w.StateOf(0).Gifts) Assert.Equal(gift.Percent, w.Bonus(0, gift.Effect));
        w.Day += R.StateDays - 1;
        Assert.Equal(Refusal.Busy, w.Check(Reform(State.Watch)));
        w.Day++;
        Assert.Equal(Refusal.None, w.Check(Reform(State.Watch)));
    }

    [Fact] public void A_reform_survives_saving_and_replaying()
    {
        var setup = new Setup(3, 60, 3, FirstState: (int)State.Ledger, FirstPast: Setup.NoPasts);
        var w = new World(Env.Content, setup);
        w.Steps(R.StateDays);
        Assert.Equal(Refusal.None, w.Submit(Reform(State.Watch)));
        w.Steps(45);
        Assert.Equal(w.Checksum(), World.Replay(Env.Content, setup, w.Log, w.Day).Checksum());
        using var m = new MemoryStream();
        SaveGame.Write(m, w); m.Position = 0;
        var loaded = SaveGame.Read(m, Env.Content);
        Assert.Equal(State.Watch, loaded.StateOf(0).Id);
        Assert.Equal(w.Empires[0].Settled, loaded.Empires[0].Settled);
        Assert.False(loaded.Settled(0));
        int until = w.Day + R.StateChange + 400;
        Assert.Equal(Game.Play(w, Game.Bots(3), until).Checksum(), Game.Play(loaded, Game.Bots(3), until).Checksum());
    }

    [Fact] public void Wrong_content_is_refused()
    {
        static void Bad(Action<JsonArray> change)
        {
            var all = JsonNode.Parse(Env.ContentJson)!;
            change(all["states"]!.AsArray());
            Assert.Throws<InvalidDataException>(() => Content.FromJson(all.ToJsonString()));
        }

        Assert.Equal(4, Content.FromJson(JsonNode.Parse(Env.ContentJson)!.ToJsonString()).States.Length);
        Bad(s => s.RemoveAt(3));
        Bad(s => { var first = s[0]!; s.RemoveAt(0); s.Add(first); });
        Bad(s => s[1]!["gifts"]![0]!["percent"] = 0);
        Bad(s => s[2]!["amount"] = 0);
        Bad(s => s[3]!["price"] = -1);
    }

    [Fact] public void Every_state_and_gift_has_words_in_both_languages()
    {
        string old = Texts.Language;
        try
        {
            foreach (string language in Texts.Languages) foreach (var s in Env.Content.States)
            {
                Texts.Language = language;
                foreach (string key in new[] { $"state.{s.Id}", $"state.{s.Id}.text", $"state.{s.Id}.rule" }) Assert.NotEqual(key, Texts.Get(key));
                foreach (string text in new[] { StateTexts.Rule(Env.Content, s.Id), StateTexts.Also(Env.Content, s.Id) })
                {
                    Assert.DoesNotContain("{", text);
                    Assert.DoesNotContain("state.", text);
                    Assert.DoesNotContain("effect.", text);
                }
            }
            Texts.Language = "es";
            Assert.Contains("un 1\u00a0%", StateTexts.Rule(Env.Content, State.Ledger));
        }
        finally { Texts.Language = old; }
    }

    [Fact] public void The_player_sees_the_change_and_what_the_state_does_today()
    {
        var h = SimHost.ByHand(new Setup(1, 60, 3, FirstState: (int)State.Ledger, FirstPast: Setup.NoPasts), 0, Duties.All);
        h.Advance(30);
        var me = h.Current.Me!;
        Assert.Equal(State.Ledger, me.Rule.State);
        Assert.True(me.Rule.Power > 0 && me.Rule.Ore > 0);
        Assert.Equal(-1, me.Rule.Peace);
        Assert.Equal(R.StateDays - 30, me.Rule.Wait);
        Assert.Equal(R.TruceDays, me.Rule.Truce);
        Assert.Equal(Refusal.Busy, h.Current.Can(new(CommandKind.Reform, 0, (int)State.Round)));
        Assert.Equal(Refusal.BadTarget, h.Current.Can(new(CommandKind.Reform, 0, (int)State.Ledger)));
    }

    [Fact] public void The_guide_names_the_Round_only_when_a_region_is_about_to_leave()
    {
        using var h = SimHost.ByHand(new Setup(1, 40, 2, FirstState: (int)State.Ledger, FirstPast: Setup.NoPasts), 0, Duties.All);
        while (h.Current.Day < R.StateDays || h.Current.Me!.Enemies.Length > 0) h.Advance(30);
        var v = h.Current; var me = v.Me!;
        var torn = new RegionView(me.Capital, 900, 900, -1, 0, true, 40, 50, 20, 6000, 0, 0, 0, false, 0, Promise.None, 0, 0, 0, 10, [], []);
        string? Says(RegionView[] regions, State state)
            => Guide.Next(v with { Empires = [me with { Regions = regions, Rule = me.Rule with { State = state } }, .. v.Empires.Skip(1)] }, h.Content, _ => false, 1)?.Id;
        Assert.Equal(Refusal.None, v.Can(Reform(State.Round)));
        Assert.Equal("reform", Says([torn with { Warned = true }], State.Ledger));
        Assert.NotEqual("reform", Says([torn with { Warned = false }], State.Ledger));
        Assert.NotEqual("reform", Says([torn with { Warned = true }], State.Round));
    }
}
