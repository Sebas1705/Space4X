using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>How much an early lead decides: who made most in years 50, 75, 100 and 125, and who won in the end.</summary>
public static class Leading
{
    private static readonly int[] Marks = [50, 75, 100, 125];

    private sealed record Game(int[] First, int[] Margin, int Winner, int Way, int Year, int Sure, int Stirred, int Woke, int Over, int Dark, int Slain, int Own, int[] Glows, int Hero, int Leader, int Sated);

    public static int Report(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        var all = new Game[games]; Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g => all[g] = Play(content, seed + g, years, systems, empires));
        for (int m = 0; m < Marks.Length; m++)
        {
            var l = all.Where(g => g.First[m] >= 0).ToArray(); if (l.Length == 0) continue;
            Console.WriteLine($"who led in year {Marks[m],3} wins {l.Count(g => g.Winner == g.First[m]) * 100 / l.Length,3} % of the {l.Length} games still open; median lead over the second {l.Select(g => g.Margin[m]).Order().ElementAt(l.Length / 2)} %");
        }
        var ends = all.Where(g => g.Winner >= 0).Select(g => g.Year).Order().ToArray();
        Console.WriteLine($"games with a winner {ends.Length} of {games}, years {(ends.Length > 0 ? $"{ends[0]} / {ends[ends.Length / 2]} / {ends[^1]}" : "-")}; by the Threshold {all.Count(g => g.Winner >= 0 && g.Way == (int)Victory.Threshold)}");
        var sure = all.Where(g => g.Winner >= 0).Select(g => g.Sure).Order().ToArray(); if (sure.Length > 0) Console.WriteLine($"years the winner was already first without a break {sure[sure.Length / 4]} / {sure[sure.Length / 2]} / {sure[sure.Length * 3 / 4]} (quarter / median / three quarters)");
        string Q(IEnumerable<int> x) { var s = x.Order().ToArray(); return s.Length == 0 ? "-" : $"{s[s.Length / 4]} / {s[s.Length / 2]} / {s[s.Length * 3 / 4]}"; }
        var woke = all.Where(g => g.Woke > 0).ToArray(); var over = woke.Where(g => g.Over > 0).ToArray(); if (woke.Length == 0) return 0;
        Console.WriteLine($"duskwings awake in {woke.Length} games ({all.Count(g => g.Year >= 100)} reached year 100), in year {Q(woke.Select(g => g.Woke))}; put out in {over.Length}, after {Q(over.Select(g => g.Over - g.Woke))} years; gone by themselves in {woke.Sum(g => g.Sated)}, still there at the end {woke.Length - over.Length - woke.Sum(g => g.Sated)}");
        Console.WriteLine($"stars gone dark {Q(woke.Select(g => g.Dark))}, flocks slain {Q(woke.Select(g => g.Slain))}; years veiled {woke.Average(g => g.Glows[1]):F0}, as a beacon {woke.Average(g => g.Glows[2]):F0} (all empires together)");
        Console.WriteLine($"who led when they woke loses {Q(woke.Select(g => g.Own))} stars and wins {woke.Count(g => g.Leader == g.Winner) * 100 / woke.Length} %; who did most against the nest wins {(over.Length == 0 ? 0 : over.Count(g => g.Hero == g.Winner) * 100 / over.Length)} %");
        if (Environment.GetEnvironmentVariable("S4X_SCALE") is not null) foreach (var line in Scale.Order()) Console.WriteLine(line);
        return 0;
    }

    private static readonly System.Collections.Concurrent.ConcurrentBag<string> Scale = [];

    private static Game Play(Content content, int seed, int years, int systems, int empires)
    {
        var w = new World(content, new Setup((ulong)seed, systems, empires)); var bots = Ai.Game.Bots(empires).ToList(); int[] first = [-1, -1, -1, -1], margin = new int[4]; int lead = -1, since = 0, stirred = 0, woke = 0, over = 0, dark = 0, slain = 0, own = 0, sated = 0, hero = -1, leader = -1; var glows = new int[3];
        while (w.Day < years * 360 && w.Winner < 0)
        {
            for (int d = 0; d < 30; d++)
            {
                Ai.Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                foreach (var e in w.Events) switch (e.Kind)
                {
                    case EventKind.SwarmStirred: stirred = w.Day / 360; break;
                    case EventKind.SwarmWoke: woke = Math.Max(1, w.Day / 360); leader = lead; Scale.Add($"seed {seed} year {woke} light {Enumerable.Range(0, w.Empires.Count).Sum(w.LightOf)} brood {World.SwarmValue(w.Swarm.Brood) / 1000} flock {World.SwarmValue(w.Swarm.Flocks[0].Life) / 1000} navies {string.Join("/", Enumerable.Range(0, w.Empires.Count).Select(i => Bot.Strength(w, i) / 1000))}"); break;
                    case EventKind.StarDark: dark++; if (e.Empire == leader) own++; break; case EventKind.FlockSlain: slain++; break; case EventKind.SwarmEnded: if (e.Empire < 0) { sated = 1; break; } over = w.Day / 360; hero = e.Empire; break;
                }
                w.Events.Clear();
            }
            if (w.Day % 360 == 0) foreach (var e in w.Empires) if (e.Alive && w.SwarmAwake) glows[e.Glow]++;
            if (w.Day % 360 != 0) continue;
            var made = Output(w); int now = Array.IndexOf(made, made.Max()); if (now != lead) { lead = now; since = w.Day / 360; }
            int m = Array.IndexOf(Marks, w.Day / 360); if (m < 0) continue; var order = Enumerable.Range(0, made.Length).OrderByDescending(e => made[e]).ToArray(); first[m] = order[0]; margin[m] = (int)(made[order[0]] * 100 / Math.Max(1, made[order[1]]) - 100);
        }
        return new(first, margin, w.Winner, w.WonBy, w.Day / 360, lead == w.Winner ? w.Day / 360 - since : 0, stirred, woke, over, dark, slain, own, glows, hero, leader, sated);
    }

    /// <summary>The same galaxies with a first empire that always shows itself in one way: whether the choice changes anything.</summary>
    public static int Glows(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        Glow?[] ways = [null, Glow.Steady, Glow.Veiled, Glow.Beacon]; var made = new long[ways.Length, games]; var won = new int[ways.Length, games]; var dark = new int[ways.Length, games]; var share = new long[ways.Length, games]; var beaten = new int[ways.Length, games]; var fleet = new long[ways.Length, games];
        Parallel.For(0, games * ways.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            int k = i % ways.Length, g = i / ways.Length; var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); var bots = Ai.Game.Bots(empires).ToList(); bots[0] = new Bot(0, new Style(Glow: ways[k])); int end = 0;
            while (w.Day < years * 360 && w.Winner < 0)
            {
                Ai.Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step(); if (w.SwarmAwake && end == 0) end = w.Day + 15 * 360;
                foreach (var e in w.Events) if (e.Kind == EventKind.StarDark && e.Empire == 0) dark[k, g]++; else if (e.Kind == EventKind.SwarmEnded && e.Empire >= 0) beaten[k, g] = 1; w.Events.Clear();
                if (w.Day == end) { var o = Output(w); made[k, g] = o[0] * 1000 / Math.Max(1, o.Sum()); fleet[k, g] = Bot.Strength(w, 0) / 1000; share[k, g] = w.Empires[0].Deed * 100 / Math.Max(1, w.Empires.Sum(e => e.Deed)); }
            }
            won[k, g] = w.Winner == 0 ? 1 : 0;
        });
        for (int k = 0; k < ways.Length; k++) { double A<T>(T[,] x) => Enumerable.Range(0, games).Average(g => Convert.ToDouble(x[k, g])); Console.WriteLine($"{ways[k]?.ToString() ?? "chooses",-8} wins {A(won) * 100,3:F0} %, stars dark {A(dark),5:F1}, fifteen years after the waking: {A(made) / 10,4:F1} % of all output, navy {A(fleet),6:F0}, {A(share),3:F0} % of the harm done; nest put out in {A(beaten) * 100,3:F0} %"); }
        return 0;
    }

    public static long[] Output(World w) { var n = new long[w.Empires.Count]; foreach (var c in w.Colonies) if (c.Owner >= 0) foreach (long x in c.LastOutput) n[c.Owner] += x; return n; }
}
