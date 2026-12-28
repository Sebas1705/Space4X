using System.Text.RegularExpressions;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

public class StoryTests
{
    private static readonly Content C = Env.Content;
    private static int Def(string id) { int d = Array.FindIndex(C.Finds, f => f.Id == id); Assert.True(d >= 0, id); return d; }
    /// <summary>Puts the first empire in front of a chapter.</summary>
    private static Find Begin(World w, string id, int other = 1)
    {
        int d = Def(id), s = w.CapitalSystem(0), story = C.Finds[d].Story; w.Empires[0].Finds.Clear(); w.Empires[0].Tales.RemoveAll(t => t.Story == story);
        var f = new Find { System = s, Def = d, Open = true, Until = w.Day + 360 }; w.Empires[0].Finds.Add(f); w.Empires[0].Tales.Add(new Tale { Story = story, Next = d, Due = w.Day, System = s, Other = other }); return f;
    }
    private static int Reply(string id, string answer) { int i = Array.FindIndex(C.Finds[Def(id)].Choices, c => c.Id == answer); Assert.True(i >= 0, answer); return i; }
    private static World Rich(ulong seed = 1) { var w = Env.New(seed); w.Empires[0].Stock[(int)Res.Ore] = 5_000_000; w.Empires[0].Met[1] = w.Empires[1].Met[0] = true; return w; }

    [Fact] public void Every_story_reads_well_in_both_languages()
    {
        Assert.True(C.Stories.Length >= 16);
        foreach (var s in C.Stories)
        {
            Assert.InRange(s.Chapters.Length, 5, 9); Assert.Contains(s.Chapters, c => c.Recall is { Length: > 0 }); Assert.Contains(s.Chapters, c => c.Answers.Any(a => a.Needs.Length > 0));
            foreach (var c in s.Chapters)
            {
                string at = s.Id + "." + c.Id; Assert.InRange(c.Answers.Length, 2, 4); Assert.True(c == s.Chapters[0] ? c.To == 0 : c.From >= 3 && c.To <= 25, at);
                Short(c.Name, 34, at); Short(c.Text, 330, at); foreach (var r in c.Recall ?? []) Short(new(r.En, r.Es), 170, at);
                foreach (var a in c.Answers) { Short(a.Label, 48, at); Short(a.GoodText, 210, at); if (a.BadText is { } bad) Short(bad, 210, at); }
                void Short(Phrase p, int most, string where)
                {
                    foreach (string t in new[] { p.En, p.Es })
                    {
                        Assert.False(string.IsNullOrWhiteSpace(t), where); Assert.True(t.Length <= most, $"{where}: {t.Length} letters, {most} fit: {t}"); Assert.DoesNotContain("—", t); Assert.Equal(t.Trim(), t);
                        foreach (Match m in Regex.Matches(t, @"\{[^}]*\}")) { Assert.Equal("{0}", m.Value); Assert.True(c.Other, $"{where} names another empire and does not say so"); }
                    }
                    Assert.NotEqual(p.En, p.Es);
                }
            }
        }
    }

    [Fact] public void Every_chapter_can_be_reached_and_every_story_ends()
    {
        foreach (var s in C.Stories)
        {
            var reached = new HashSet<int> { s.First }; int ends = 0;
            for (int d = s.First; d < s.First + s.Chapters.Length; d++)
            {
                Assert.Contains(d, reached);
                foreach (var o in C.Finds[d].Choices.SelectMany(c => new[] { c.Good, c.Bad }).OfType<Outcome>()) if (o.Next.Length == 0) ends++; else reached.Add(Def(o.Next));
            }
            Assert.True(ends > 0, s.Id); Assert.All(C.Finds[s.First + s.Chapters.Length - 1].Choices, c => Assert.Equal("", c.Good.Next));
        }
    }

    [Fact] public void A_story_goes_on_years_later_and_remembers()
    {
        var w = Rich(); Begin(w, "sleeper.cradle"); int day = w.Day; Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Decide, 0, w.CapitalSystem(0), Reply("sleeper.cradle", "wake"))));
        var t = w.TaleOf(0, C.Finds[Def("sleeper.cradle")].Story)!; Assert.True(w.Marked(0, "nemi_woken")); Assert.False(w.Marked(0, "nemi_studied")); Assert.False(w.Marked(1, "nemi_woken"));
        var next = C.Finds[Def("sleeper.school")]; Assert.Equal(Def("sleeper.school"), t.Next); Assert.InRange(t.Due - day, next.From * 360, next.To * 360);
        while (w.Day < t.Due) { Assert.DoesNotContain(w.Empires[0].Finds, f => f.Def == t.Next); w.Step(); }
        w.Empires[0].Finds.Clear(); w.Steps(60); var f = Assert.Single(w.Empires[0].Finds, f => f.Def == t.Next); Assert.True(f.Open); Assert.Equal(w.CapitalSystem(0), f.System);
    }

    [Fact] public void Some_answers_are_only_for_those_who_did_something_before()
    {
        var w = Rich(); var f = Begin(w, "sleeper.fleet"); int nemi = Reply("sleeper.fleet", "nemi"); var order = new Command(CommandKind.Decide, 0, f.System, nemi); Assert.Equal(Refusal.NotAllowed, w.Check(order));
        w.TaleOf(0, C.Finds[f.Def].Story)!.Past.AddRange([Def("sleeper.order"), Reply("sleeper.order", "back") * 2, 0]); Assert.Equal(Refusal.None, w.Submit(order)); Assert.True(w.Marked(0, "sleepers_home"));
    }

    [Fact] public void When_nobody_answers_the_story_takes_the_last_answer_and_goes_on()
    {
        var w = Rich(); var f = Begin(w, "exile.letter"); w.Steps(400); var t = w.TaleOf(0, C.Finds[f.Def].Story)!; int last = C.Finds[f.Def].Choices.Length - 1;
        Assert.Equal([f.Def, last * 2], t.Past.Take(2)); Assert.Equal(Def("exile.son"), t.Next);
    }

    [Fact] public void The_other_empire_forms_an_opinion_and_is_changed_when_it_falls()
    {
        var w = Rich(); Begin(w, "exile.door"); int was = w.Regard(1, 0); w.Submit(new(CommandKind.Decide, 0, w.CapitalSystem(0), Reply("exile.door", "return"))); Assert.Equal(was + 25, w.Regard(1, 0));
        var t = w.TaleOf(0, C.Finds[Def("exile.door")].Story)!; t.Other = 1; w.Empires[1].Alive = false; t.Due = w.Day; w.Steps(90); Assert.DoesNotContain(w.Empires[0].Finds, f => f.Def == t.Next); // nobody to speak of: it waits
    }

    [Fact] public void An_ending_ends_and_the_story_is_never_told_again()
    {
        var w = Rich(); Begin(w, "old_guard.heirs"); w.Submit(new(CommandKind.Decide, 0, w.CapitalSystem(0), Reply("old_guard.heirs", "teach"))); int story = C.Finds[Def("old_guard.heirs")].Story;
        Assert.Equal(-1, w.TaleOf(0, story)!.Next); w.Steps(20 * 360); Assert.Single(w.Empires[0].Tales, t => t.Story == story); Assert.Equal(-1, w.TaleOf(0, story)!.Next);
    }

    [Fact] public void Stories_survive_a_long_game_a_save_and_a_split()
    {
        var w = Env.Played(70 * 360, 3, 60, 4); Assert.Empty(w.Problems()); Assert.Contains(w.Empires, e => e.Tales.Count(t => t.Past.Count >= 6) > 0);
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var again = SaveGame.Read(m, C); Assert.Equal(w.Checksum(), again.Checksum());
        int n = w.Empires.Count; Assert.Equal(Game.Play(w, Game.Bots(n), 3000).Checksum(), Game.Play(again, Game.Bots(n), 3000).Checksum());
    }

    [Fact] public void Two_games_do_not_have_the_same_finds()
    {
        var a = Env.New(1); var b = Env.New(2); int loose = C.Finds.Count(f => !f.Chain && f.Story < 0);
        foreach (var e in a.Empires) { Assert.Equal(loose - C.Rules.FindDeck, e.Seen.Where((x, d) => x && C.Finds[d].Story < 0).Count()); Assert.Equal(C.Rules.StoryDeck, C.Stories.Count(s => s.Past is null && !e.Seen[s.First])); }
        Assert.NotEqual(a.Empires[0].Seen, b.Empires[0].Seen);
    }

    [Fact] public void Content_rejects_a_story_that_goes_back_leads_nowhere_or_asks_for_what_never_happens()
    {
        string one = """{ "id": "x", "look": "relic", "name": { "en": "a", "es": "b" }, "chapters": [ { "id": "p", "name": { "en": "a", "es": "b" }, "text": { "en": "a", "es": "b" }, "answers": [ { "id": "u", "label": { "en": "a", "es": "b" }, "good": { "ore": 1, "next": "q", "mark": "m" }, "goodText": { "en": "a", "es": "b" } }, { "id": "v", "label": { "en": "a", "es": "b" }, "good": { "ore": 1 }, "goodText": { "en": "a", "es": "b" } } ] }, { "id": "q", "name": { "en": "a", "es": "b" }, "text": { "en": "a", "es": "b" }, "answers": [ { "id": "u", "label": { "en": "a", "es": "b" }, "good": { "ore": 2 }, "goodText": { "en": "a", "es": "b" } }, { "id": "v", "label": { "en": "a", "es": "b" }, "good": { "ore": 3 }, "goodText": { "en": "a", "es": "b" } } ] } ] }""";
        Assert.Single(Content.FromJson(Env.ContentJson, one).Stories);
        void Reject(string from, string to, string message) { Assert.Contains(from, one); Assert.Contains(message, Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson, one.Replace(from, to))).Message); }
        Reject("\"next\": \"q\", ", "", "nothing leads"); Reject("\"ore\": 2", "\"ore\": 2, \"next\": \"q\"", "goes back"); Reject("\"id\": \"v\", ", "\"id\": \"v\", \"needs\": \"m\", ", "asks for a mark"); Reject("\"next\": \"q\"", "\"next\": \"z\"", "nothing leads");
    }

    [Fact] public void Every_sentence_of_a_story_is_in_the_texts()
    {
        foreach (var s in C.Stories) { Assert.Contains("story." + s.Id, Texts.All.Keys); foreach (var c in s.Chapters) Assert.Contains($"find.{s.Id}.{c.Id}.text", Texts.All.Keys); }
    }
}
