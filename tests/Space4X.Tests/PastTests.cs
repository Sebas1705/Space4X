using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")]
public class PastTests
{
    private static Content C => Env.Content;
    private static World From(Past past, ulong seed = 1, int systems = 60, int empires = 3) => new World(C, new Setup(seed, systems, empires, FirstPast: (int)past)).Alike();
    private static PastDef Def(Past p) => C.Pasts[(int)p];
    public static TheoryData<Past> Each => [.. Enum.GetValues<Past>()];

    [Theory, MemberData(nameof(Each))] public void Each_past_starts_as_it_says(Past past)
    {
        var w = From(past); var e = w.Empires[0]; var p = Def(past); var home = w.Colonies[e.Capital]; Assert.Equal((int)past, e.Past); Assert.Empty(w.Problems());
        Assert.Equal(p.Size, w.Planets[home.Planet].Size); Assert.Equal(p.People, w.Colonies.Where(c => c.Owner == 0).Sum(c => c.Population)); Assert.Equal(p.Known, e.Techs.Sum());
        Assert.Equal(p.Ships.Sum(), w.Fleets.Where(f => f.Owner == 0).Sum(f => f.Ships.Sum())); Assert.Equal(past == Past.Cradles ? 2 : 1, w.Colonies.Count(c => c.Owner == 0));
    }

    [Fact] public void The_first_past_is_chosen_the_others_are_chance_and_nobody_needs_one()
    {
        var seen = new HashSet<int>(); for (ulong s = 1; s < 12; s++) foreach (var e in From(Past.Ember, s).Empires.Skip(1)) seen.Add(e.Past); Assert.Equal(C.Pasts.Length, seen.Count);
        Assert.All(new World(C, new Setup(1, 60, 3, FirstPast: Setup.NoPasts)).Empires, e => Assert.Equal(World.NoPast, e.Past)); Assert.NotEqual(World.NoPast, new World(C, new Setup(1, 60, 3)).Empires[0].Past);
        foreach (int bad in new[] { -3, C.Pasts.Length }) Assert.Throws<ArgumentException>(() => new World(C, new Setup(1, FirstPast: bad)));
    }

    [Fact] public void A_choice_changes_nothing_for_the_others()
    {
        var a = From(Past.Hearth); var b = From(Past.Closed); for (int e = 1; e < 3; e++) { Assert.Equal(a.Empires[e].Past, b.Empires[e].Past); Assert.Equal(a.Empires[e].Techs, b.Empires[e].Techs); Assert.Equal(a.CapitalSystem(e), b.CapitalSystem(e)); }
    }

    [Fact] public void The_home_of_the_Hearth_makes_more_and_grows_for_a_century()
    {
        var w = From(Past.Hearth); var home = w.Colonies[w.Empires[0].Capital]; Assert.Equal(100 + Def(Past.Hearth).Amount, w.Homely(home)); long room = w.Housing(home), jobs = w.JobsAt(home, 0);
        w.Day = 50 * 360; Assert.Equal(100 + 50 * Def(Past.Hearth).Deepen, w.Roomy(home)); Assert.Equal(room * w.Roomy(home) / 100, w.Housing(home)); Assert.Equal(jobs * w.Roomy(home) / 100, w.JobsAt(home, 0));
        w.Day = 100 * 360; int most = w.Roomy(home); w.Day = 300 * 360; Assert.Equal(most, w.Roomy(home));
        var other = new Colony { Planet = w.Neighbour(0), Owner = 0 }; Assert.Equal(100, w.Homely(other)); Assert.Equal(100, w.Roomy(other)); // only the home world
    }

    [Fact] public void Two_cradles_think_better_together_and_mourn_a_lost_one()
    {
        var w = From(Past.Cradles); var e = w.Empires[0]; int twin = w.Planets[e.Twin].System; Assert.Contains(twin, w.Systems[w.CapitalSystem(0)].Lanes); Assert.Equal(0, w.Systems[twin].Owner); Assert.True(w.Together(0));
        int insight = w.Bonus(0, Effect.Insight), calm = w.Bonus(0, Effect.Stability); var c = w.Colonies[w.Planets[e.Twin].Colony]; w.Day = 360 * 10; Assert.Equal(w.Roomy(w.Colonies[e.Capital]), w.Roomy(c));
        c.Owner = 1; w.Systems[twin].Owner = 1; Assert.False(w.Together(0)); Assert.Equal(insight - Def(Past.Cradles).Amount, w.Bonus(0, Effect.Insight)); Assert.Equal(calm - Def(Past.Cradles).Price, w.Bonus(0, Effect.Stability)); Assert.Equal(100, w.Roomy(c));
        c.Owner = 0; w.Systems[twin].Owner = 0; Assert.Equal(calm, w.Bonus(0, Effect.Stability));
    }

    [Fact] public void The_convoy_pays_less_for_a_colony_and_gets_back_what_it_paid()
    {
        var w = From(Past.Convoy); var e = w.Empires[0]; int cost = w.ColonizeCost(0); Assert.Equal(C.Rules.ColonizeCost * (100 - Def(Past.Convoy).Amount) / 100, cost); Assert.True(w.ColonizeDays(0) < C.Rules.ColonizeDays);
        int at = w.Neighbour(0); w.Systems[at].Owner = 0; w.Systems[at].Planets.Add(w.Planets.Count); w.Planets.Add(new Planet { System = at, Size = 10, Habitability = 80, Richness = [100, 100, 100, 100] });
        long ore = e.Stock[(int)Res.Ore]; Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Colonize, 0, w.Planets.Count - 1))); Assert.Equal(ore - cost, e.Stock[(int)Res.Ore]);
        w.Systems[at].Owner = -1; e.Projects[0].DaysLeft = 1; ore = e.Stock[(int)Res.Ore]; w.Step(); Assert.Equal(ore + cost, e.Stock[(int)Res.Ore]); // it was lost on the way
    }

    [Fact] public void Empty_systems_teach_the_Ember_more_each_year()
    {
        var w = From(Past.Ember); var p = Def(Past.Ember); Assert.Equal(p.Amount, w.Echoes(0)); int at = w.Neighbour(0); long Gained() { var e = w.Empires[0]; e.Research = -1; long was = e.Accumulating[(int)Res.Insight]; w.Systems[at].Owner = 0; var copy = Saved(w); copy.Systems[at].Owner = -1; w.Step(); copy.Step(); return w.Empires[0].Income[(int)Res.Insight] - copy.Empires[0].Income[(int)Res.Insight]; }
        w.Steps(29); Assert.Equal(p.Amount, Gained()); w.Day = 100 * 360; Assert.Equal(p.Amount + 100 * p.Deepen, w.Echoes(0)); w.Day = 180 * 360; Assert.Equal(p.Amount + 100 * p.Deepen, w.Echoes(0)); Assert.Equal(0, From(Past.Hearth).Echoes(0));
    }

    [Fact] public void Ships_of_the_Closed_sky_are_cheap_at_home_only()
    {
        var w = From(Past.Closed); w.Fleets.Clear(); long none = w.Bill(0); var f = w.AddFleet(0, w.CapitalSystem(0), 10, 0, 0); int full = 10 * C.Ships[0].Upkeep, saved = full * Def(Past.Closed).Amount / 100;
        Assert.Equal(full - saved, w.Bill(0) - none); Assert.Equal(saved, w.SavedAtHome(0)); f.System = w.Neighbour(0); w.Systems[f.System].Owner = -1; Assert.Equal(full, w.Bill(0) - none); Assert.Equal(0, w.SavedAtHome(0));
    }

    [Theory, MemberData(nameof(Each))] public void Only_its_own_people_live_its_story(Past past)
    {
        var w = From(past, 3); for (int o = 1; o < 3; o++) w.Empires[o].Past = ((int)past + o) % C.Pasts.Length; int story = C.StoryOf[(int)past]; while (w.Day <= C.Rules.PastYear * 360 + 60) { foreach (var o in w.Empires) o.Finds.RemoveAll(f => C.Finds[f.Def].Story < 0); w.Step(); }
        var t = w.TaleOf(0, story); Assert.NotNull(t); Assert.Contains(w.Empires[0].Finds, f => f.Def == C.Stories[story].First && f.Open && f.System == w.CapitalSystem(0)); Assert.Null(w.TaleOf(1, story)); Assert.NotNull(w.TaleOf(1, C.StoryOf[w.Empires[1].Past]));
        w.Steps(110 * 360); Assert.Equal(-1, w.TaleOf(0, story)!.Next); Assert.True(w.TaleOf(0, story)!.Past.Count >= 15); // nobody answers, and it ends
    }

    [Fact] public void A_region_that_leaves_has_no_past_yet()
    {
        var w = Env.Played(1); w.Empires[0].Past = World.NoPast; Assert.Null(w.PastOf(0)); Assert.Equal(0, w.Echoes(0)); w.Steps(5 * 360); Assert.DoesNotContain(w.Empires[0].Tales, t => C.Stories[t.Story].Past is not null);
        var born = new System.Collections.Concurrent.ConcurrentBag<Empire>(); Parallel.For(1, 41, new ParallelOptions { MaxDegreeOfParallelism = 6 }, s => { if (born.IsEmpty) foreach (var e in Env.Played(90 * 360, (ulong)s, 80, 4).Empires) if (e.Parent >= 0) born.Add(e); });
        Assert.NotEmpty(born); Assert.All(born, e => Assert.True(e.Past == World.NoPast && e.Twin < 0));
    }

    [Theory, MemberData(nameof(Each))] public void A_past_survives_a_save(Past past)
    {
        var w = Game.Play(From(past, 5), Game.Bots(3), 3600); var again = Saved(w); Assert.Equal(w.Checksum(), again.Checksum()); w.Steps(400); again.Steps(400); Assert.Equal(w.Checksum(), again.Checksum()); Assert.Empty(w.Problems());
    }
    private static World Saved(World w) { using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; return SaveGame.Read(m, C); }

    [Fact] public void Every_past_is_told_in_both_languages_with_its_numbers()
    {
        string was = Texts.Language;
        try
        {
            foreach (string language in Texts.Languages) foreach (var p in C.Pasts)
            {
                Texts.Language = language; string rule = PastTexts.Rule(C, p.Id); Assert.Contains(p.Amount >= 1000 ? Texts.Fine(p.Amount) : p.Amount.ToString(), rule); foreach (string t in new[] { rule, PastTexts.Name(p.Id), PastTexts.About(p.Id), PastTexts.Story(C, p.Id), PastTexts.Also(C, p.Id) }) { Assert.DoesNotContain("{", t); Assert.DoesNotContain("effect.", t); }
                using var h = SimHost.ByHand(new Setup(1, 60, 3, FirstPast: (int)p.Id), 0, Duties.All); var me = h.Current.Me!; Assert.Equal(p.Id, me.Past.From); Assert.DoesNotContain("{", PastTexts.Now(C, me)); Assert.Equal(p.Id == Past.Convoy, h.Current.Terms!.ColonizeCost < C.Rules.ColonizeCost);
            }
        }
        finally { Texts.Language = was; }
    }

    [Fact] public void Content_rejects_a_past_that_is_missing_or_has_two_stories()
    {
        Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson.Replace("\"id\": \"ember\", \"size\": 18", "\"id\": \"ember\", \"size\": 0")));
        string dir = Path.Combine(AppContext.BaseDirectory, "content", "stories"), beds = File.ReadAllText(Path.Combine(dir, "beds.json")); Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson, beds, beds.Replace("\"id\": \"beds\"", "\"id\": \"beds2\"")));
        Assert.Throws<InvalidDataException>(() => Content.FromJson(Env.ContentJson, beds.Replace("\"at\": \"home\"", "\"at\": \"away\"")));
    }
}
