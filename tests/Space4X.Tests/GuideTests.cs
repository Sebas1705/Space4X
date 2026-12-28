using System.Text.RegularExpressions;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class GuideTests
{
    [Fact] public void Every_step_and_lesson_has_the_same_gaps_in_both_languages()
    {
        static string Gaps(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Order());
        static void Check(string key)
        {
            Assert.True(Texts.All.TryGetValue(key, out var t), key);
            Assert.False(string.IsNullOrWhiteSpace(t.En), key); Assert.False(string.IsNullOrWhiteSpace(t.Es), key);
            Assert.Equal(Gaps(t.En), Gaps(t.Es));
        }

        string[] steps = ["find", "region", "peace", "peace.ask", "pact.accept", "campaign", "work", "work.raise", "work.on", "work.anchor", "work.open", "leave", "leave.no",
            "research", "govern", "govern.more", "colonize", "claim", "expand", "banner", "colonies", "science", "pact", "diplomacy", "banner.more", "folk", "teach", "welcome", "listen", "raiders", "clock"];
        foreach (var id in steps) { Check("guide." + id); Check("guide." + id + ".text"); }
        foreach (var id in new[] { "work", "open", "crown", "way", "war", "Claim", "Colonize", "ore", "claim", "goal" }) Check("guide.wait." + id);
        foreach (var id in Guide.Lessons) Check("lesson." + id);
    }

    private static SimHost New(int seed = 1, Duties duties = Duties.Survey) => SimHost.ByHand(new Setup((ulong)seed, 40, 2, seed % 4, FirstPast: Setup.NoPasts), 0, duties);
    private static Hint? Next(SimHost h, int speed = 1) => Guide.Next(h.Current, h.Content, _ => false, speed);

    private static void Do(SimHost h, Hint hint)
    {
        if (hint.Ask == Ask.Hand) h.Delegate(hint.Hand, true); else h.Submit(hint.Order);
        h.Advance(0); Assert.Empty(h.Refused);
        if (Next(h) is { } next) Assert.NotEqual((hint.Id, hint.Order), (next.Id, next.Order));
    }

    [Fact] public void Research_and_a_governor_come_before_starting_the_clock()
    {
        using var h = New();
        foreach (var id in new[] { "research", "govern" })
        {
            var hint = Next(h, 0)!; Assert.Equal((id, Ask.Order), (hint.Id, hint.Ask)); Do(h, hint);
        }
        if (Next(h, 0) is { Id: "colonize" } colony) Do(h, colony);
        if (Next(h, 0) is { Id: "claim" } claim) Do(h, claim);
        var clock = Next(h, 0)!; Assert.Equal(("clock", Ask.Clock), (clock.Id, clock.Ask));
        Assert.Equal(Ask.Wait, Next(h)!.Ask);
    }

    [Fact] public void Skipping_can_leave_only_the_clock_or_a_wait()
    {
        using var h = New(); var v = h.Current;
        Assert.Equal("govern", Guide.Next(v, h.Content, id => id == "research", 1)!.Id);
        Assert.Equal(Ask.Clock, Guide.Next(v, h.Content, _ => true, 0)!.Ask);
        Assert.Equal(Ask.Wait, Guide.Next(v, h.Content, _ => true, 1)!.Ask);
    }

    [Fact] public void The_guide_is_silent_for_watchers_fallen_empires_and_finished_games()
    {
        using var h = New(); var v = h.Current;
        Hint? Step(Snapshot s) => Guide.Next(s, h.Content, _ => false, 1);
        Assert.Null(Step(v with { Human = -1 }));
        Assert.Null(Step(v with { Empires = [v.Empires[0] with { Alive = false }, v.Empires[1]] }));
        Assert.Null(Step(v with { Winner = 0 }));
    }

    private static Snapshot Follow(int seed, int years, Duties duties = Duties.Survey)
    {
        using var h = New(seed, duties); bool research = false, expand = false;
        bool Keep(string id, bool learnt)
        {
            bool now = Guide.Learnt(h.Current, h.Content, id);
            if (learnt) Assert.True(now, id);
            return now;
        }
        void CheckLessons()
        {
            research = Keep("research", research); expand = Keep("expand", expand);
        }

        while (h.Current.Winner < 0 && h.Current.Day < years * SimHost.Year)
        {
            if (Next(h) is { Ask: Ask.Order or Ask.Hand } hint)
            {
                if (duties == Duties.All) Assert.Contains(hint.Id, new[] { "work", "work.raise", "work.on" });
                Do(h, hint); CheckLessons();
            }
            h.Advance(30); CheckLessons();
        }
        return h.Current;
    }

    [Theory, InlineData(1), InlineData(2), InlineData(3), InlineData(4), InlineData(5), InlineData(6)]
    public void Following_the_guide_teaches_the_first_six_lessons(int seed)
    {
        var v = Follow(seed, 40);
        foreach (var id in new[] { "research", "govern", "claim", "colonize", "banner", "expand" })
            Assert.True(Guide.Learnt(v, Env.Content, id), id);
    }

    [Fact] public void Following_the_same_guide_twice_gives_the_same_empire()
    {
        var a = Follow(1, 10); var b = Follow(1, 10);
        Assert.Equal(a.Day, b.Day); Assert.Equal(a.Me!.Systems, b.Me!.Systems); Assert.Equal(a.Me!.Stock, b.Me!.Stock);
    }

    [Fact] public void The_guide_gives_a_region_the_least_that_soothes_it()
    {
        int heard = 0, cheaper = 0;
        for (int seed = 1; seed <= 4; seed++)
        {
            using var h = SimHost.ByHand(new Setup((ulong)seed, 60, 3, seed % 4, FirstPast: Setup.NoPasts), 0, Duties.Survey);
            while (h.Current is { Winner: < 0, Day: < 80 * 360 } v)
            {
                while (Next(h) is { Ask: Ask.Order or Ask.Hand } hint)
                {
                    if (hint.Id == "region")
                    {
                        var r = h.Current.Me!.Regions.First(x => x.Seat == hint.Order.A); var answers = h.Content.Demands[r.Asks].Answers; var given = answers[hint.Order.B]; heard++;
                        for (int i = 0; i < answers.Length; i++)
                            if (answers[i] is { Relief: > 0, Promise: Promise.None } other && h.Current.Can(hint.Order with { B = i }) == Refusal.None) { Assert.True(given.Relief > 0 && given.Precedent <= other.Precedent); if (given.Precedent < other.Precedent) cheaper++; }
                    }
                    Do(h, hint);
                }
                h.Advance(30); h.Alerts.Clear(); h.Heard.Clear();
            }
        }
        Assert.True(heard > 0 && cheaper > 0, $"{heard} petitions, {cheaper} dearer answers left aside");
    }

    [Fact] public void Whoever_follows_the_guide_makes_friends_among_the_inhabitants()
    {
        int friends = 0, paid = 0, heard = 0, taught = 0; const int games = 8;
        for (int seed = 1; seed <= games; seed++)
        {
            using var h = SimHost.ByHand(new Setup((ulong)seed, 100, 4, seed % 4, FirstPast: Setup.NoPasts), 0, Duties.Survey); var rules = h.Content.Rules; bool friend = false;
            while (h.Current is { Winner: < 0, Day: < 25 * 360 } && h.Current.Me!.Alive)
            {
                while (Next(h) is { Ask: Ask.Order or Ask.Hand } hint)
                {
                    var v = h.Current; var me = v.Me!;
                    if (hint.Id is "teach" or "folk") { var d = v.Dwellers[hint.Order.A]; taught += hint.Id == "teach" ? 1 : 0; Assert.True(d.Friend is 0 or -1, "nobody woos the friends of another"); Assert.True(d.Friend != 0 || d.Trust < 90, "nor somebody who is won already"); }
                    if (hint.Id == "raiders") { var d = v.Dwellers[hint.Order.A]; paid++; Assert.True(me.Navy * 100 < d.Raid!.Worth * 13, "a navy that can stop them costs less"); Assert.True(me.Stock[(int)h.Content.Dwellers[d.Def].Takes] * rules.RaidTake / 50 >= d.Ore[(int)Approach.Pay], "they ask for more than they would take"); }
                    if (hint.Id == "listen") { heard++; Assert.True(v.Dwellers[hint.Order.A].Heard < rules.GuardLessons); }
                    Do(h, hint);
                }
                friend |= h.Current.Dwellers.Any(d => d.Friend == 0); h.Advance(30); h.Alerts.Clear(); h.Heard.Clear();
            }
            if (friend) friends++;
        }
        Assert.True(friends >= games - 1 && taught > 0 && heard > 0 && paid > 0, $"a friend in {friends} of {games} games, {taught} teachers, {heard} lessons, {paid} payments");
    }

    [Fact] public void With_everything_delegated_only_the_Threshold_needs_the_player() => Follow(1, 60, Duties.All);

    [Fact] public void A_game_with_its_own_clock_cannot_be_advanced_by_hand()
    {
        using var h = new SimHost(new Setup(1, 40, 2, FirstPast: Setup.NoPasts));
        Assert.Throws<InvalidOperationException>(() => h.Advance(30));
    }
}
