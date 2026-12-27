using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>The people who run an empire: the same galaxies with a first empire that chooses them well, by chance and badly.</summary>
public static class Table
{
    private const int Year = 360, Mark = 100;
    private sealed record Life(long Made, bool Alive, bool Won, int Chosen, int Aged, int Angry, int Quarrels, int Grew, int Years, double Trust, double Skill, int[] Creeds);

    /// <summary>Fails unless choosing well brings a tenth more output in year 100 than choosing by chance.</summary>
    public static int Report(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        Picks[] ways = [Picks.Best, Picks.Random, Picks.Worst]; var all = new Life[ways.Length, games];
        Parallel.For(0, games * ways.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => all[i % ways.Length, i / ways.Length] = Play(content, seed + i / ways.Length, years, systems, empires, ways[i % ways.Length]));
        Life[] Of(int k) => [.. Enumerable.Range(0, games).Select(g => all[k, g])]; int Median(IEnumerable<int> x) { var s = x.Order().ToArray(); return s.Length == 0 ? 0 : s[s.Length / 2]; }
        var best = Of(0); int gain = 0;
        for (int k = 0; k < ways.Length; k++)
        {
            var l = Of(k); var both = Enumerable.Range(0, games).Where(g => best[g].Alive && l[g].Alive && l[g].Made > 0).ToArray(); double total = 100.0 * both.Sum(g => best[g].Made) / Math.Max(1, both.Sum(g => l[g].Made)) - 100; int median = Median(both.Select(g => (int)(best[g].Made * 100 / l[g].Made))) - 100; if (k == 1) gain = median;
            Console.WriteLine($"{ways[k],-7} wins {l.Count(x => x.Won) * 100 / games,3} %, alive in year {Mark} {l.Count(x => x.Alive) * 100 / games,3} %; the best choice makes {median,3} % more in the median game and {total,3:F0} % in all, over {both.Length} games");
        }
        double Per(Func<Life, int> n) => best.Sum(n) * 100.0 / Math.Max(1, best.Sum(x => x.Years));
        Console.WriteLine($"in a hundred years: {Per(x => x.Chosen):F1} chosen, {Per(x => x.Aged):F1} grow old, {Per(x => x.Angry):F1} leave in anger, {Per(x => x.Quarrels):F1} quarrels, {Per(x => x.Grew):F1} levels gained; trust {best.Average(x => x.Trust):F0}, skill {best.Average(x => x.Skill):F1}");
        Console.WriteLine($"creeds at the table: {string.Join(", ", Enum.GetValues<Creed>().Select(c => $"{c} {best.Sum(x => x.Creeds[(int)c]) * 100 / Math.Max(1, best.Sum(x => x.Creeds.Sum()))} %"))}");
        Console.WriteLine($"{(gain >= 10 ? "ok" : "FAILED")}: whom you appoint changes the output of year {Mark} by {gain} %"); return gain >= 10 ? 0 : 1;
    }

    private static Life Play(Content content, int seed, int years, int systems, int empires, Picks how)
    {
        var w = new World(content, new Setup((ulong)seed, systems, empires)); var bots = Ai.Game.Bots(empires).ToList(); bots[0] = new Bot(0, new Style(People: how)); long made = 0; bool alive = false; int chosen = 0, aged = 0, angry = 0, quarrels = 0, grew = 0, seats = 0; double trust = 0, skill = 0; var creeds = new int[4];
        while (w.Day < years * Year && w.Winner < 0)
        {
            Ai.Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step(); var e = w.Empires[0];
            foreach (var x in w.Events) if (x.Empire == 0) switch (x.Kind) { case EventKind.SeatOpen: chosen++; break; case EventKind.PersonLeft: if (World.Gone(x.B).Why == Farewell.Age) aged++; else angry++; break; case EventKind.Quarrelled: quarrels++; break; case EventKind.PersonGrew: grew++; break; }
            w.Events.Clear(); w.Log.Clear();
            if (w.Day % Year == 0) foreach (var p in e.People) { seats++; trust += p.Trust; skill += p.Skill; creeds[p.Creed]++; }
            if (w.Day == Mark * Year) { alive = e.Alive; made = Leading.Output(w)[0]; }
            if (!e.Alive) break;
        }
        return new(made, alive, w.Winner == 0, chosen, aged, angry, quarrels, grew, w.Day / Year, trust / Math.Max(1, seats), skill / Math.Max(1, seats), creeds);
    }
}
