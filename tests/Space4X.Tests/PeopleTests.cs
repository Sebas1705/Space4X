using System.Text.Json.Nodes;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class PeopleTests
{
    private static readonly RulesDef R = Env.Content.Rules;
    private static int Close(int day) => (day + R.DaysPerMonth - 1) / R.DaysPerMonth * R.DaysPerMonth;
    private static int First => Close(Env.Content.Seats[0].Opens);

    private static void Order(World w, Command c, Refusal expected = Refusal.None)
    {
        var hash = w.Checksum(); Assert.Equal(expected, w.Check(c)); Assert.Equal(hash, w.Checksum());
        Assert.Equal(expected, w.Submit(c)); if (expected != Refusal.None) Assert.Equal(hash, w.Checksum());
    }

    private static Person Sit(World w, int seat, int creed = 0, int empire = 0)
    {
        var p = new Person { Seat = seat, Creed = creed, Skill = 2, Since = w.Day, Until = w.Day + 40 * 360 };
        w.Empires[empire].People.Add(p); return p;
    }

    [Fact] public void Each_seat_opens_at_the_first_month_close_with_three_different_talents()
    {
        var w = Env.New(); var e = w.Empires[0]; bool skilled = false;
        foreach (var seat in w.Content.Seats)
        {
            int s = (int)seat.Id, day = Close(seat.Opens); w.Steps(day - w.Day - 1);
            Assert.DoesNotContain(e.Hopefuls, p => p.Seat == s); Assert.Null(w.Seated(0, s));
            w.Step(); Assert.Equal(day, e.Vacant[s]); Assert.Contains(new WorldEvent(day, EventKind.SeatOpen, 0, s), w.Events);
            var all = e.Hopefuls.Where(p => p.Seat == s).ToArray();
            Assert.Equal(3, all.Length); Assert.Equal(3, all.Select(p => p.Talent).Distinct().Count());
            foreach (var p in all)
            {
                if (p.Skill == 3) { skilled = true; Assert.True(p.Fault >= 0); }
                if (p.Fault >= 0) Assert.NotEqual(w.TalentOf(p).Effect, w.Content.Faults[p.Fault].Effect);
            }
        }
        Assert.True(skilled);
    }

    [Fact] public void Appointment_uses_the_index_in_that_seat_and_closes_it()
    {
        var w = Env.New(); w.Steps(First); var e = w.Empires[0]; var chosen = e.Hopefuls[2];
        foreach (var c in new Command[] { new(CommandKind.Appoint, 0, -1), new(CommandKind.Appoint, 0, 1),
            new(CommandKind.Appoint, 0, w.Content.Seats.Length), new(CommandKind.Appoint, 0, 0, -1), new(CommandKind.Appoint, 0, 0, 3) })
            Order(w, c, Refusal.BadTarget);
        Order(w, new(CommandKind.Appoint, 0, 0, 2));
        Assert.Same(chosen, Assert.Single(e.People)); Assert.Empty(e.Hopefuls); Assert.Equal((w.Day, 0), (chosen.Since, e.Vacant[0]));
        Order(w, new(CommandKind.Appoint, 0, 0), Refusal.Busy);
    }

    [Fact] public void The_first_candidate_takes_the_seat_when_time_runs_out()
    {
        var w = Env.New(); w.Steps(First); var first = w.Empires[0].Hopefuls[0];
        w.Steps(R.SeatDays - 1); Assert.Null(w.Seated(0, 0)); w.Step();
        Assert.Same(first, w.Seated(0, 0)); Assert.Equal(w.Day, first.Since); Assert.Empty(w.Empires[0].Hopefuls);
    }

    [Theory, InlineData(0, 50), InlineData(50, 100), InlineData(100, 150)]
    public void Trust_scales_the_talent_but_not_the_fault(int trust, int percent)
    {
        var w = Env.New(); var t = w.Content.Seats[0].Talents[0]; int i = Array.FindIndex(w.Content.Faults, f => f.Effect != t.Effect);
        var f = w.Content.Faults[i]; int good = w.Bonus(0, t.Effect), bad = w.Bonus(0, f.Effect);
        var p = Sit(w, 0); p.Trust = trust; p.Fault = i;
        Assert.Equal(t.Percent * p.Skill * percent / 100, w.Gives(0, p));
        Assert.Equal(good + w.Gives(0, p), w.Bonus(0, t.Effect)); Assert.Equal(bad - f.Percent, w.Bonus(0, f.Effect));
    }

    private static void Reaction(World w, Deed deed, Action act, int empire = 0)
    {
        var people = w.Empires[empire].People.ToArray(); // The last conquest clears the losing table.
        var expected = people.Select(p => Math.Clamp(p.Trust + w.Content.Creeds[p.Creed].Likes[(int)deed], 0, 100)).ToArray();
        act(); Assert.Equal(expected, people.Select(p => p.Trust));
    }

    [Fact] public void War_peace_and_pacts_move_trust_within_bounds()
    {
        var w = Env.New(); w.Day = R.PactDay;
        foreach (var c in w.Content.Creeds) Sit(w, (int)c.Id, (int)c.Id);
        Sit(w, 4, 0).Trust = 99; w.Empires[0].People[1].Trust = 1;
        Reaction(w, Deed.War, () => w.War(0, 1));
        Order(w, new(CommandKind.OfferPeace, 0, 1));
        Reaction(w, Deed.Peace, () => Order(w, new(CommandKind.OfferPeace, 1, 0)));
        Order(w, new(CommandKind.OfferPact, 0, 1));
        Reaction(w, Deed.Pact, () => Order(w, new(CommandKind.OfferPact, 1, 0)));
    }

    [Theory, InlineData(0, Deed.Granted), InlineData(2, Deed.Refused)]
    public void The_table_hears_the_answer_to_a_region(int answer, Deed deed)
    {
        var w = Env.New(); var r = new Region { Seat = w.Neighbour(0), Asks = 0 }; w.Empires[0].Regions.Add(r);
        foreach (var c in w.Content.Creeds) Sit(w, (int)c.Id, (int)c.Id);
        Reaction(w, deed, () => Order(w, new(CommandKind.AnswerRegion, 0, r.Seat, answer)));
    }

    [Fact] public void Claiming_and_colonizing_please_the_horizon()
    {
        var w = Env.New(systems: 60); int s = w.Neighbour(0); var e = w.Empires[0]; e.Stock[(int)Res.Ore] = 900_000;
        Sit(w, 0, (int)Creed.Horizon);
        Order(w, new(CommandKind.Claim, 0, s)); e.Projects[0].DaysLeft = 1;
        Reaction(w, Deed.Claim, w.Step);
        int p = w.Planets.Count; w.Planets.Add(new Planet { System = s, Size = 10, Habitability = 80, Richness = [100, 100, 100, 100] });
        w.Systems[s].Planets.Add(p); Order(w, new(CommandKind.Colonize, 0, p)); e.Projects[0].DaysLeft = 1;
        Reaction(w, Deed.Colony, w.Step);
    }

    [Fact] public void Taking_a_system_moves_trust_on_both_sides()
    {
        var w = Env.New(); int s = w.CapitalSystem(1); w.War(0, 1);
        Sit(w, 0); Sit(w, 0, empire: 1); w.AddFleet(0, s, 10, 0, 0);
        w.Systems[s].SiegeBy = 0; w.Systems[s].Siege = w.SiegeNeeded(s) - 1;
        Reaction(w, Deed.Conquest, () => Reaction(w, Deed.Loss, w.Step, 1));
    }

    private static void Left(World w, Person p, Farewell why)
    {
        Assert.Null(w.Seated(0, p.Seat));
        var ev = Assert.Single(w.Events, x => x.Kind == EventKind.PersonLeft && x.Empire == 0 && x.A == p.Seat && x.Day == w.Day);
        Assert.Equal((p.Species, p.Face, why), World.Gone(ev.B));
    }

    [Theory, InlineData(Farewell.Anger), InlineData(Farewell.Age)]
    public void Leaving_at_month_close_reopens_the_seat(Farewell why)
    {
        var w = Env.New(); w.Steps(First); Order(w, new(CommandKind.Appoint, 0));
        var p = Assert.Single(w.Empires[0].People); p.Species = 1; p.Face = 81723; p.Until = w.Day + R.DaysPerMonth;
        if (why == Farewell.Anger) { p.Until += 360; p.Trust = 0; }
        w.Steps(R.DaysPerMonth - 1); Assert.Same(p, w.Seated(0, 0)); w.Step(); Left(w, p, why);
        Assert.Contains(new WorldEvent(w.Day, EventKind.SeatOpen, 0, 0), w.Events); Assert.Equal(3, w.Empires[0].Hopefuls.Count);
    }

    [Fact] public void Monthly_merit_raises_skill_only_up_to_the_limit()
    {
        var w = Env.New(); var p = Sit(w, 0); p.Skill = World.MaxSkill - 1; p.Merit = R.PersonMerit - 101;
        w.Steps(R.DaysPerMonth); Assert.Equal((World.MaxSkill - 1, R.PersonMerit - 1), (p.Skill, p.Merit));
        w.Steps(R.DaysPerMonth); Assert.Equal((World.MaxSkill, 0), (p.Skill, p.Merit));
        Assert.Contains(new WorldEvent(w.Day, EventKind.PersonGrew, 0, 0, World.MaxSkill), w.Events);
        p.Merit = R.PersonMerit - 1; w.Steps(R.DaysPerMonth); Assert.Equal(World.MaxSkill, p.Skill);
        Assert.DoesNotContain(w.Events, x => x.Day == w.Day && x.Kind == EventKind.PersonGrew && x.Empire == 0);
    }

    [Fact] public void Dismissal_must_wait_and_only_offends_the_same_creed()
    {
        var w = Env.New(); var p = Sit(w, 0); var friend = Sit(w, 1); var other = Sit(w, 2, 1);
        var c = new Command(CommandKind.Dismiss, 0, 0);
        w.Day = R.PersonDays - 1; Order(w, c, Refusal.Busy); w.Day++; Order(w, c);
        Left(w, p, Farewell.Dismissed); Assert.Equal((50 - R.PersonGrudge, 50), (friend.Trust, other.Trust));
    }

    private static World Rivals()
    {
        var w = Env.New(); w.Day = Env.Content.Seats[2].Opens - 1;
        var a = Sit(w, 0); var b = Sit(w, 1, (int)w.Content.Creeds[a.Creed].Rival);
        a.Since = b.Since = w.Day + 1 - R.PersonDays; return w;
    }

    private static World Dispute()
    {
        var w = Rivals(); w.Step(); var q = w.Empires[0].Quarrel;
        Assert.Equal((0, 1, w.Day + R.QuarrelDays), (q.A, q.B, q.Until));
        Assert.Contains(new WorldEvent(w.Day, EventKind.Quarrelled, 0, 0, 1), w.Events); return w;
    }

    [Fact] public void Only_rivals_who_have_both_served_long_enough_quarrel()
    {
        foreach (int seat in new[] { 0, 1 })
        {
            var w = Rivals(); w.Empires[0].People[seat].Since++; w.Step(); Assert.Equal(-1, w.Empires[0].Quarrel.A);
        }
        var calm = Rivals(); calm.Empires[0].People[1].Creed = 2; calm.Step(); Assert.Equal(-1, calm.Empires[0].Quarrel.A);
        Order(calm, new(CommandKind.TakeSide, 0), Refusal.BadTarget);
    }

    [Theory, InlineData(0), InlineData(1), InlineData(2)]
    public void Taking_a_side_changes_trust_and_only_a_winner_brings_a_boon(int side)
    {
        var w = Dispute(); var e = w.Empires[0]; Order(w, new(CommandKind.TakeSide, 0, 3), Refusal.BadTarget);
        Order(w, new(CommandKind.TakeSide, 0, side)); Assert.Equal((-1, -1), (e.Quarrel.A, e.Quarrel.B));
        if (side == 2)
        {
            Assert.All(e.People, p => Assert.Equal(50 - R.QuarrelNeither, p.Trust)); Assert.Empty(e.Boons); return;
        }
        var won = e.People[side]; Assert.Equal(50 + R.QuarrelWon, won.Trust); Assert.Equal(50 - R.QuarrelLost, e.People[1 - side].Trust);
        var boon = w.Content.Creeds[won.Creed].Boon; var b = Assert.Single(e.Boons);
        Assert.Equal(((int)boon.Effect, boon.Percent, w.Day + R.QuarrelBoon), (b.Effect, b.Percent, b.Until));
    }

    [Fact] public void Silence_costs_both_when_the_quarrel_expires()
    {
        var w = Dispute(); var e = w.Empires[0]; w.Steps(R.QuarrelDays - 1);
        Assert.Equal(0, e.Quarrel.A); Assert.All(e.People, p => Assert.Equal(50, p.Trust));
        w.Step(); Assert.Equal(-1, e.Quarrel.A); Assert.Empty(e.Boons);
        Assert.All(e.People.Take(2), p => Assert.Equal(50 - R.QuarrelNeither, p.Trust));
    }

    [Fact] public void A_departure_ends_the_quarrel()
    {
        var w = Dispute(); var e = w.Empires[0]; e.People[1].Trust = 0; w.Steps(R.DaysPerMonth);
        Assert.Null(w.Seated(0, 1)); Assert.Equal((-1, -1), (e.Quarrel.A, e.Quarrel.B));
        Order(w, new(CommandKind.TakeSide, 0), Refusal.BadTarget);
    }

    [Fact] public void Saving_keeps_people_candidates_and_an_open_quarrel()
    {
        var w = Dispute(); var e = w.Empires[0]; Assert.NotEmpty(e.People); Assert.NotEmpty(e.Hopefuls);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, Env.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum());
    }

    [Fact] public void Four_bots_keep_valid_councils_for_sixty_years() =>
        Game.Play(Env.New(1, 60, 4), Game.Bots(4), 60 * 360, w => { if (w.Day % R.DaysPerMonth == 0) Assert.Empty(w.Problems()); });

    [Fact] public void Missing_seats_one_way_rivalries_and_repeated_faults_are_refused()
    {
        string json = Env.ContentJson;
        void Bad(Action<JsonNode> change) { var all = JsonNode.Parse(json)!; change(all); Assert.ThrowsAny<Exception>(() => Content.FromJson(all.ToJsonString())); }
        Assert.Equal(5, Content.FromJson(JsonNode.Parse(json)!.ToJsonString()).Seats.Length);
        Bad(all => all["seats"]!.AsArray().RemoveAt(4));
        Bad(all => all["creeds"]![0]!["rival"] = "roots");
        Bad(all => all["creeds"]![0]!["likes"]!.AsArray().RemoveAt(0));
        Bad(all => all["faults"]![1]!["effect"] = "ore");
    }

    // ---- what the player sees --------------------------------------------------------------------------------------------------

    [Fact] public void Everybody_has_a_name_and_every_word_about_them_exists_in_both_languages()
    {
        for (int species = 0; species < Env.Content.Species.Length; species++) for (int face = 0; face < 256; face++) Assert.True(PersonTexts.Name(species, face).Length > 2);
        Assert.Equal(64, Enumerable.Range(0, 256).Select(f => PersonTexts.Name(0, f)).Distinct().Count());
        var keys = Enum.GetNames<Seat>().SelectMany(s => new[] { "seat." + s, $"seat.{s}.text" }).Concat(Enum.GetNames<Creed>().SelectMany(c => new[] { "creed." + c, $"creed.{c}.0", $"creed.{c}.1" }))
            .Concat(Enum.GetNames<Deed>().Select(d => "deed." + d)).Concat(Enum.GetNames<Farewell>().Select(f => "left." + f)).Concat(["quarrel.0.0", "quarrel.0.1", "quarrel.1.0", "quarrel.1.1", "duty.People"]);
        foreach (string key in keys) { var (en, es) = Texts.All[key]; Assert.False(string.IsNullOrWhiteSpace(en), key); Assert.False(string.IsNullOrWhiteSpace(es), key); }
    }

    private static SimHost Host(Duties duties) => SimHost.ByHand(new Setup(1, 40, 2), 0, duties);

    [Fact] public void An_open_chair_stops_the_game_unless_the_chairs_are_handed_over()
    {
        using var mine = Host(Duties.Survey); using var theirs = Host(Duties.Survey | Duties.People); foreach (var h in new[] { mine, theirs }) h.Advance(First);
        Assert.Contains(mine.Alerts, a => a.Kind == EventKind.SeatOpen && a.A == 0); Assert.DoesNotContain(theirs.Alerts, a => a.Kind == EventKind.SeatOpen);
        var t = mine.Current.Me!.Council; Assert.Equal(3, t.Hopefuls.Length); Assert.Equal(R.SeatDays, t.Waits[0]); Assert.All(t.Waits.Skip(1), d => Assert.Equal(-1, d));
        Assert.All(mine.Current.Empires.Where(e => e.Id != 0), e => Assert.Empty(e.Council.Hopefuls)); // who wants to work for a rival is their business
        theirs.Advance(60); Assert.Single(theirs.Current.Me!.Council.People);
        mine.Alerts.Clear(); mine.Advance(R.SeatDays - 40); Assert.DoesNotContain(mine.Alerts, a => a.Kind == EventKind.SeatOpen); mine.Advance(20); Assert.Contains(mine.Alerts, a => a.Kind == EventKind.SeatOpen); // a last call
    }

    [Fact] public void The_guide_asks_for_an_empty_chair_and_its_order_works()
    {
        using var h = Host(Duties.Survey); h.Advance(First); var seen = Guide.Next(h.Current, h.Content, _ => false, 1);
        for (int i = 0; i < 12 && seen is { Id: not "seat" }; i++) { if (seen.Ask == Ask.Hand) h.Delegate(seen.Hand, true); else if (seen.Ask == Ask.Order) h.Submit(seen.Order); h.Advance(1); seen = Guide.Next(h.Current, h.Content, _ => false, 1); }
        Assert.Equal("seat", seen?.Id); Assert.True(seen!.Free); Assert.Equal(h.Current.Me!.Council.Advised[0], seen.Order.B); Assert.InRange(seen.Order.B, 0, 2); h.Submit(seen.Order); h.Advance(0); Assert.Empty(h.Refused); Assert.Single(h.Current.Me!.Council.People);
        Assert.NotEqual("seat", Guide.Next(h.Current, h.Content, _ => false, 1)?.Id);
    }

    [Fact] public void The_news_say_who_left_and_why()
    {
        using var h = Host(Duties.All); string text = PersonTexts.News(h.Current, new WorldEvent(1, EventKind.PersonLeft, 0, 2, 4711 * 100 + 3 * 10 + (int)Farewell.Anger))!;
        Assert.Contains(PersonTexts.Name(3, 4711), text); Assert.Equal(Texts.Get("left.Anger", PersonTexts.Name(3, 4711)), text);
    }
}
