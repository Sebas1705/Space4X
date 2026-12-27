using Space4X.Ai;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class FindTests
{
    private static Find Add(World w, string id, bool open = true, int? system = null)
    {
        int d = Array.FindIndex(w.Content.Finds, x => x.Id == id);
        var f = new Find { System = system ?? w.CapitalSystem(0), Def = d, Open = open, Until = w.Day + (open ? 1 : 2) * w.Content.Rules.FindDays };
        w.Empires[0].Finds.Add(f); w.Empires[0].Seen[d] = true; return f;
    }

    [Fact] public void About_a_third_of_first_surveys_open_a_find_and_a_second_survey_never_does()
    {
        int found = 0;
        for (ulong seed = 1; seed <= 500; seed++)
        {
            var w = Env.New(seed); int s = Enumerable.Range(0, w.Systems.Count).First(i => w.Empires.All(e => !e.Surveyed[i]));
            foreach (var e in w.Empires) e.Surveyed[w.Systems[s].Lanes[0]] = true;
            Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Survey, 0, s))); w.Steps(w.Content.Rules.SurveyDays);
            if (w.FindAt(0, s) is { } f)
            {
                Assert.True(f.Open); Assert.Equal(w.Day + w.Content.Rules.FindDays, f.Until); found++;
                Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, s, w.Content.Finds[f.Def].Choices.Length - 1)));
            }
            Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Survey, 1, s))); w.Steps(w.Content.Rules.SurveyDays);
            Assert.Null(w.FindAt(1, s));
        }
        Assert.InRange(found / 500.0, .25, .41);
    }

    [Fact] public void A_signal_needs_the_whole_study_before_it_can_be_answered()
    {
        var w = Env.New(); var f = Add(w, "silent_hull", false); var answer = new Command(CommandKind.Decide, 0, f.System, 1);
        Assert.Equal(Refusal.BadTarget, w.Submit(answer));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Study, 0, f.System)));
        w.Steps(w.Content.Rules.StudyDays - 1); Assert.Equal(Refusal.BadTarget, w.Submit(answer));
        w.Step(); Assert.Equal(w.Day + w.Content.Rules.FindDays, f.Until); Assert.Equal(Refusal.None, w.Submit(answer));
    }

    [Fact] public void Studies_and_surveys_share_the_explorers()
    {
        var w = Env.New(); var e = w.Empires[0]; var f = Add(w, "silent_hull", false);
        var other = Add(w, "star_chart", false, w.Neighbour(0));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Study, 0, f.System)));
        var targets = Enumerable.Range(0, w.Systems.Count).Where(s => !e.Surveyed[s] && w.Systems[s].Lanes.Exists(v => e.Surveyed[v])).Take(World.MaxSurveys).ToArray();
        Assert.Equal(World.MaxSurveys, targets.Length);
        foreach (int s in targets[..^1]) Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Survey, 0, s)));
        Assert.Equal(Refusal.Busy, w.Submit(new(CommandKind.Survey, 0, targets[^1])));
        Assert.Equal(Refusal.Busy, w.Submit(new(CommandKind.Study, 0, other.System)));
    }

    [Fact] public void A_refused_answer_changes_nothing()
    {
        var w = Env.New(); var f = Add(w, "silent_hull"); w.Empires[0].Stock[(int)Res.Ore] = 0;
        ulong before = w.Checksum();
        void Refused(int system, int answer, Refusal why)
        {
            Assert.Equal(why, w.Submit(new(CommandKind.Decide, 0, system, answer)));
            Assert.Equal(before, w.Checksum()); Assert.Empty(w.Log); Assert.Empty(w.Events);
        }
        Refused(w.Neighbour(0), 0, Refusal.BadTarget); Refused(f.System, -1, Refusal.BadTarget);
        Refused(f.System, w.Content.Finds[f.Def].Choices.Length, Refusal.BadTarget); Refused(f.System, 0, Refusal.NoFunds);
    }

    /// <summary>Gives the first empire a story in which it did what leaves a mark.</summary>
    private static void Mark(World w, string mark)
    {
        for (int d = 0; d < w.Content.Finds.Length; d++) for (int c = 0; c < w.Content.Finds[d].Choices.Length; c++)
            { var x = w.Content.Finds[d].Choices[c]; int how = x.Good.Mark == mark ? 0 : x.Bad?.Mark == mark ? 1 : -1; if (how < 0) continue; w.Empires[0].Tales.Add(new Tale { Story = w.Content.Finds[d].Story, Next = -1, Past = [d, c * 2 + how, 0] }); return; }
        Assert.Fail(mark);
    }

    [Fact] public void Every_answer_to_every_find_leaves_a_sound_world()
    {
        foreach (var d in Env.Content.Finds) for (int i = 0; i < d.Choices.Length; i++)
        {
            var w = Env.New(); var f = Add(w, d.Id); w.Empires[0].Stock[(int)Res.Ore] = d.Choices[i].Cost; if (d.Choices[i].Needs.TrimStart('!') is { Length: > 0 } mark) Mark(w, mark);
            Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, f.System, i)));
            Assert.Null(w.FindAt(0, f.System)); Assert.Empty(w.Problems());
        }
    }

    [Fact] public void A_boon_changes_the_bonus_until_its_last_day_and_one_without_days_lasts_for_ever()
    {
        var w = Env.New().Alike(State.Watch); foreach (var e in w.Empires) e.Vacant = Enumerable.Repeat(1_000_000, w.Content.Seats.Length).ToArray(); /* nobody sits down */ var f = Add(w, "glass_garden"); var g = Add(w, "dead_fleet", system: w.Neighbour(0));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, f.System, 0)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, g.System, 0)));
        int power = w.Content.Finds[f.Def].Choices[0].Good.Percent, attack = w.Content.Finds[g.Def].Choices[0].Good.Percent; Assert.True(power > 0 && attack > 0);
        Assert.Equal(power, w.Bonus(0, Effect.Power)); Assert.Equal(attack, w.Bonus(0, Effect.Attack));
        w.Steps(w.Content.Finds[f.Def].Choices[0].Good.Days - 1); Assert.Equal(power, w.Bonus(0, Effect.Power));
        w.Step(); Assert.Equal(0, w.Bonus(0, Effect.Power));
        w.Steps(100 * 360); Assert.Equal(attack, w.Bonus(0, Effect.Attack));
    }

    [Fact] public void An_unanswered_find_takes_its_last_answer_on_time()
    {
        var w = Env.New(); var f = Add(w, "silent_hull");
        w.Steps(w.Content.Rules.FindDays - 1); Assert.Same(f, w.FindAt(0, f.System));
        w.Step(); Assert.DoesNotContain(f, w.Empires[0].Finds);
        var decision = Assert.Single(w.Events, x => x.Kind == EventKind.Decided);
        Assert.Equal(w.Day, decision.Day); Assert.Equal(f.Def * 100 + (w.Content.Finds[f.Def].Choices.Length - 1) * 2, decision.B);
    }

    [Fact] public void A_signal_nobody_studies_fades_without_an_answer()
    {
        var w = Env.New();
        while (w.Empires[0].Finds.Count == 0 && w.Day < 30 * 360) w.Step();
        var f = Assert.Single(w.Empires[0].Finds); Assert.False(f.Open);
        w.Steps(2 * w.Content.Rules.FindDays - 1); Assert.Same(f, w.FindAt(0, f.System));
        w.Step(); Assert.DoesNotContain(f, w.Empires[0].Finds); Assert.DoesNotContain(w.Events, x => x.Kind == EventKind.Decided);
    }

    [Fact] public void The_same_place_gives_the_same_luck_on_different_days()
    {
        int Roll(ulong seed, int day)
        {
            var w = Env.New(seed); var f = Add(w, "silent_hull"); w.Steps(day);
            Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, f.System, 0)));
            return w.Events[^1].B % 2;
        }
        var rolls = new HashSet<int>();
        for (ulong seed = 1; seed <= 40; seed++) { int first = Roll(seed, 0); rolls.Add(first); Assert.Equal(first, Roll(seed, 103)); }
        Assert.Equal(2, rolls.Count);
    }

    [Fact] public void Finds_stay_within_the_limit_and_never_share_a_system()
    {
        var taken = new HashSet<int>();
        Game.Play(Env.New(1, 100, 4), Game.Bots(4), 60 * 360, w =>
        {
            taken.Clear();
            foreach (var e in w.Empires)
            {
                Assert.InRange(e.Finds.Count(f => Env.Content.Finds[f.Def].Story < 0), 0, World.MaxFinds);
                foreach (var f in e.Finds) Assert.True(taken.Add(f.System));
            }
        });
    }

    [Fact] public void An_empire_sees_every_kind_that_was_dealt_once_and_none_twice()
    {
        var w = Env.New(empires: 1); var e = w.Empires[0]; Array.Clear(e.Surveyed); e.Surveyed[w.CapitalSystem(0)] = true;
        var unseen = Env.Content.Finds.Where(d => !d.Chain && d.Story < 0 && !e.Seen[Array.IndexOf(Env.Content.Finds, d)]).Select(d => d.Id).ToHashSet(); Assert.Equal(Env.Content.Rules.FindDeck, unseen.Count);
        while (unseen.Count > 0 && w.Day < 200 * 360)
        {
            w.Steps(30);
            foreach (var f in e.Finds) if (Env.Content.Finds[f.Def].Story < 0) Assert.True(unseen.Remove(w.Content.Finds[f.Def].Id));
            e.Finds.Clear(); e.Tales.Clear();
        }
        Assert.Empty(unseen);
    }

    [Fact] public void Saving_during_finds_studies_and_boons_preserves_the_rest_of_the_game()
    {
        var w = Env.New(); var f = Add(w, "glass_garden");
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, f.System, 0)));
        var signal = Add(w, "silent_hull", false, w.Neighbour(0)); Add(w, "star_chart");
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Study, 0, signal.System)));
        w.Steps(45); using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, Env.Content);
        Assert.Equal(w.Checksum(), loaded.Checksum());
        Assert.Equal(Game.Play(w, Game.Bots(2), 5000).Checksum(), Game.Play(loaded, Game.Bots(2), 5000).Checksum());
    }

    [Fact] public void Content_rejects_a_costly_last_answer_an_unknown_next_find_or_odds_without_a_bad_outcome()
    {
        void Reject(string from, string to, string message) =>
            Assert.Contains(message, Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson.Replace(from, to))).Message);
        Reject("\"id\": \"salvage\"", "\"id\": \"salvage\", \"cost\": 1", "last one free");
        Reject("\"next\": \"cold_yard\"", "\"next\": \"missing\"", "impossible outcome");
        Reject("\"id\": \"log\"", "\"id\": \"log\", \"odds\": 50", "bad outcome");
    }
}
