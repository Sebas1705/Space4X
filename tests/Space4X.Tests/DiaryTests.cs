using System.Text.RegularExpressions;
using Space4X.Host;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")]
public class DiaryTests
{
    [Fact] public void Only_played_seconds_count_and_each_picture_adds_at_most_one()
    {
        var d = new Diary();
        foreach (double s in new[] { 0, -1, double.NaN }) d.Pass(s, 1, "ignored", 0);
        Assert.Equal(0d, d.Seconds); Assert.Empty(d.OnPage); Assert.Equal(default(Diary.Lull), d.Longest);
        d.Pass(8, 1, "map", 1); Assert.Equal(1d, d.Seconds);
        d.Pass(.5, 1, "fleet", 2); d.Pass(.25, -2, "map", 2); d.Pass(3, SimHost.Speeds.Length + 2, "map", 3);
        Assert.Equal(2.75, d.Seconds); Assert.Equal(d.Seconds, d.AtSpeed.Sum()); Assert.Equal(d.Seconds, d.OnPage.Values.Sum());
        Assert.Equal(.25, d.AtSpeed[0]); Assert.Equal(1.5, d.AtSpeed[1]); Assert.Equal(1d, d.AtSpeed[^1]);
        Assert.Equal(2.25, d.OnPage["map"]); Assert.Equal(.5, d.OnPage["fleet"]);
    }

    [Fact] public void A_lull_survives_a_pause_and_the_longest_can_be_over_or_still_running()
    {
        var d = new Diary(); d.Pass(1, 0, "map", 1); d.Pass(1, 1, "map", 2); d.Pass(1, 0, "map", 2);
        Assert.Equal(new Diary.Lull(1, 2, 2), d.Longest);
        d.Pass(.5, 2, "map", 4); Assert.Equal(new Diary.Lull(1.5, 2, 4), d.Longest);
        d.Order(5); d.Pass(1, 1, "map", 6); Assert.Equal(new Diary.Lull(1.5, 2, 5), d.Longest);
        d.Pass(1, 1, "map", 8); Assert.Equal(new Diary.Lull(2, 6, 8), d.Longest);
        d.Begin("New game"); d.Pass(1, 1, "map", 1); Assert.Equal(new Diary.Lull(2, 6, 8), d.Longest);
    }

    [Fact] public void Orders_are_counted_by_the_first_year_of_each_decade()
    {
        var d = new Diary(); d.Order(0); d.Order(9); d.Order(10); d.Order(25);
        Assert.Equal(4, d.Orders); Assert.Equal(new[] { 0, 10, 20 }, d.OrdersByDecade.Keys);
        Assert.Equal(new[] { 2, 1, 1 }, d.OrdersByDecade.Values);
    }

    [Fact] public void The_last_of_at_most_sixty_marks_is_always_the_newest()
    {
        var d = new Diary();
        for (int i = 1; i <= 80; i++)
        {
            d.Pass(1, 1, "map", i); d.Note(i, $"Event {i}");
            Assert.Equal(Math.Min(i, 60), d.Marks.Count);
            Assert.Equal(new Diary.Mark(i / 60d, i, $"Event {i}"), d.Marks[^1]);
        }
    }

    [Theory, InlineData("en", "Your opinion"), InlineData("es", "Tu opinión")]
    public void The_report_keeps_the_facts_trims_words_and_lists_each_reason_once_in_order(string language, string title)
    {
        string old = Texts.Language;
        try
        {
            Texts.Language = language;
            static string T(string key) => Texts.Get("say." + key);
            var d = new Diary();
            var lines = d.Write(2, [4, 0, 4, 1, 0], "  More stars! \t", "Version 42", "GPU 7").Split(Environment.NewLine);
            Assert.Contains("Space4X · " + title, lines); Assert.Contains("Version 42", lines); Assert.Contains("GPU 7", lines);
            Assert.Contains(T("feel") + " " + T("feel.2"), lines); Assert.Contains("More stars!", lines);
            string reasons = T("bored.0") + ", " + T("bored.1") + ", " + T("bored.4");
            Assert.Equal(T("bored") + " " + reasons, Assert.Single(lines, line => line.StartsWith(T("bored"), StringComparison.Ordinal)));
            string blank = d.Write(-1, [], " \t ");
            Assert.Contains(T("feel") + " -", blank); Assert.Contains(T("bored") + " -", blank);
            Assert.Contains(T("words") + Environment.NewLine + "-" + Environment.NewLine, blank);
        }
        finally { Texts.Language = old; }
    }

    [Fact] public void Every_opinion_option_exists_and_both_languages_use_the_same_placeholders()
    {
        static string[] Holes(string t) => [.. Regex.Matches(t, @"\{\d+\}").Select(m => m.Value).Order()];
        for (int i = 0; i < OpinionTexts.Feels; i++) Assert.Contains("say.feel." + i, OpinionTexts.All);
        for (int i = 0; i < OpinionTexts.Reasons; i++) Assert.Contains("say.bored." + i, OpinionTexts.All);
        foreach (var (key, (en, es)) in OpinionTexts.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(en) || string.IsNullOrWhiteSpace(es), key);
            Assert.Equal(Holes(en), Holes(es)); Assert.Equal((en, es), Texts.All[key]);
        }
    }

    private static void Window(Pace pace, double seconds, bool ask, double refresh = 60)
    {
        int frames = (int)Math.Ceiling(Pace.Window / seconds);
        for (int i = 1; i < frames; i++) Assert.False(pace.TooSlow(seconds, refresh));
        Assert.Equal(ask, pace.TooSlow(seconds, refresh));
    }

    [Fact] public void Fast_pictures_never_ask_and_break_a_run_of_slow_windows()
    {
        var p = new Pace();
        for (int i = 0; i < 5; i++) Window(p, .015625, false);
        Window(p, .0625, false); Window(p, .015625, false); Window(p, .0625, false);
    }

    [Fact] public void Every_pair_of_slow_windows_asks_once()
    {
        var p = new Pace();
        Window(p, .0625, false); Window(p, .0625, true);
        Window(p, .0625, false); Window(p, .0625, true);
    }

    [Fact] public void Pictures_longer_than_four_tenths_do_not_count()
    {
        var p = new Pace(); Window(p, .0625, false);
        for (int i = 0; i < 20; i++) Assert.False(p.TooSlow(.401, 60));
        Window(p, .0625, true);
    }

    [Theory, InlineData(30, false), InlineData(60, true), InlineData(-1, true)]
    public void Pictures_of_33_ms_depend_on_the_refresh_rate(int refresh, bool ask)
    {
        var p = new Pace(); Window(p, .033, false, refresh); Window(p, .033, ask, refresh);
    }

    [Fact] public void Reset_forgets_both_the_last_slow_window_and_the_partial_one()
    {
        var p = new Pace(); Window(p, .0625, false);
        for (int i = 0; i < 32; i++) Assert.False(p.TooSlow(.0625, 60));
        p.Reset(); Window(p, .0625, false); Window(p, .0625, true);
    }
}
