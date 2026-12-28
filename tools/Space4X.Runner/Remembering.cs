using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Whether a past can still be told from the figures of an empire, long after the start.</summary>
public static class Remembering
{
    private const int Year = 360;
    private static readonly string[] Names = ["capital %", "second %", "people/world", "worlds", "empty systems", "insight %", "food %", "ore %", "power %", "insight/world", "levels", "navy", "navy/output"];
    private sealed record Life(int Game, int Past, double[] Figures);

    /// <summary>
    /// Learns what each past looks like from one half of the galaxies and guesses in the other half, both ways round.
    /// Fails unless it guesses 60 % at the last year and each past wins 15 to 35 % of the galaxies where it starts, as a fair share of 4 empires would be 25.
    /// </summary>
    public static int Report(Content content, int seed, int games, int years, int systems, int empires, int threads)
    {
        int kinds = content.Pasts.Length; int[] at = [.. new[] { 20, 50, years }.Distinct().Where(y => y <= years)]; var lives = at.ToDictionary(y => y, _ => new List<Life>()); var gate = new object();
        var starts = new int[kinds]; var wins = new int[kinds]; var alive = new int[kinds]; var output = new long[kinds]; int ended = 0;
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            var w = new World(content, new Setup((ulong)(seed + g), systems, empires, g % content.Species.Length, g / 5 % content.States.Length, FirstPast: g % kinds)); var past = w.Empires.Select(e => e.Past).ToArray(); var bots = Game.Bots(empires).ToList(); var mine = new List<(int Year, Life Life)>();
            var made = new long[empires]; var there = new bool[empires];
            while (w.Day < 200 * Year && w.Winner < 0)
            {
                Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step(); w.Events.Clear(); w.Log.Clear(); if (w.Day % Year != 0) continue; int y = w.Day / Year;
                if (at.Contains(y)) for (int e = 0; e < empires; e++) if (w.Empires[e].Alive) mine.Add((y, new Life(g, past[e], Figures(w, e))));
                if (y == years) for (int e = 0; e < empires; e++) { there[e] = w.Empires[e].Alive; made[e] = Made(w, e).Sum(); }
            }
            int winner = w.Winner; while (winner >= empires) winner = w.Empires[winner].Parent;
            lock (gate)
            {
                foreach (var (y, l) in mine) lives[y].Add(l); if (winner >= 0) { ended++; wins[past[winner]]++; }
                for (int e = 0; e < empires; e++) { starts[past[e]]++; if (there[e]) alive[past[e]]++; output[past[e]] += made[e]; }
            }
        });
        int bad = 0; long all = Math.Max(1, output.Sum());
        for (int k = 0; k < kinds; k++)
        {
            int share = wins[k] * 100 / Math.Max(1, starts[k]); if (share is < 15 or > 35) bad++;
            Console.WriteLine($"{content.Pasts[k].Id,-8} starts {starts[k],3}, wins {share,2} %, alive in year {years} {alive[k] * 100 / Math.Max(1, starts[k]),3} %, output {output[k] * starts.Sum() * 100 / all / Math.Max(1, starts[k]),3} % of the mean");
        }
        double right = 0;
        foreach (int y in at)
        {
            var (hit, by) = Guess(lives[y], kinds); right = hit; var (chance, _) = Guess([.. lives[y].Select(l => l with { Past = (l.Past + l.Game * 7 + (int)l.Figures[3]) % kinds })], kinds);
            Console.WriteLine($"year {y,3}: {hit:F0} % guessed right ({string.Join(", ", by.Select((b, k) => $"{content.Pasts[k].Id} {b:F0}"))}); with the names mixed up {chance:F0} %; {lives[y].Count} empires");
        }
        foreach (int k in Enumerable.Range(0, kinds)) { var own = lives[at[^1]].Where(l => l.Past == k).ToArray(); if (own.Length > 0) Console.WriteLine($"{content.Pasts[k].Id,-8} " + string.Join(", ", Names.Select((n, i) => $"{n} {Middle(own.Select(l => l.Figures[i])):F1}"))); }
        Console.WriteLine($"{ended * 100 / games} % of the games have a winner"); return bad == 0 && right >= 60 ? 0 : 1;
    }

    private static double Middle(IEnumerable<double> of) { var s = of.Order().ToArray(); return s[s.Length / 2]; }
    private static long[] Made(World w, int empire) { var n = new long[4]; foreach (var c in w.Colonies) if (c.Owner == empire) for (int r = 0; r < 4; r++) n[r] += c.LastOutput[r]; return n; }

    /// <summary>Only what the page of an empire shows; never its past, its species or its state.</summary>
    private static double[] Figures(World w, int e)
    {
        var worlds = w.Colonies.Where(c => c.Owner == e).ToArray(); double people = Math.Max(1, worlds.Sum(c => c.Population)); var made = Made(w, e); for (int r = 0; r < 4; r++) made[r] = Math.Max(0, made[r]); double sum = Math.Max(1, made.Sum());
        long capital = w.Colonies[w.Empires[e].Capital].Population; var sizes = worlds.Select(c => c.Population).OrderDescending().ToArray(); int held = w.Systems.Count(s => s.Owner == e), empty = w.Systems.Count(s => s.Owner == e && !s.Planets.Exists(p => w.Planets[p].Colony >= 0));
        double insight = Math.Max(0, w.Empires[e].Income[(int)Res.Insight]), navy = Bot.Strength(w, e) / 1000.0;
        return [capital * 100 / people, sizes.Length < 2 ? 0 : sizes[1] * 100 / people, people / worlds.Length / 1000, worlds.Length, empty, insight * 100 / sum, made[2] * 100 / sum, made[1] * 100 / sum, made[0] * 100 / sum, insight / worlds.Length / 1000, w.Empires[e].Techs.Sum(), navy, navy * 1000 / sum];
    }

    /// <summary>Linear discriminant with one common spread, learned on even galaxies and tried on odd ones, and the other way round.</summary>
    private static (double Right, double[] By) Guess(List<Life> lives, int kinds)
    {
        int n = Names.Length; var hit = new double[kinds]; var seen = new double[kinds];
        for (int side = 0; side < 2; side++)
        {
            var learn = lives.Where(l => l.Game % 2 == side).ToArray(); if (learn.Length < 2 * n) continue; var mean = new double[n]; var wide = new double[n];
            for (int i = 0; i < n; i++) { mean[i] = learn.Average(l => l.Figures[i]); wide[i] = Math.Sqrt(learn.Average(l => Math.Pow(l.Figures[i] - mean[i], 2))) + 1e-9; }
            double[] Z(Life l) => [.. l.Figures.Select((f, i) => Math.Clamp((f - mean[i]) / wide[i], -4, 4))];
            var centre = Enumerable.Range(0, kinds).Select(k => { var own = learn.Where(l => l.Past == k).Select(Z).ToArray(); return own.Length == 0 ? null : Enumerable.Range(0, n).Select(i => own.Average(z => z[i])).ToArray(); }).ToArray();
            var spread = new double[n, n]; foreach (var l in learn) { var z = Z(l); var c = centre[l.Past]!; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) spread[i, j] += (z[i] - c[i]) * (z[j] - c[j]) / learn.Length; }
            for (int i = 0; i < n; i++) spread[i, i] += .1;
            var weight = centre.Select(c => c is null ? null : Solve(spread, c)).ToArray();
            foreach (var l in lives.Where(l => l.Game % 2 != side))
            {
                var z = Z(l); int best = -1; double most = double.MinValue; for (int k = 0; k < kinds; k++) if (weight[k] is { } w) { double s = 0; for (int i = 0; i < n; i++) s += w[i] * (z[i] - centre[k]![i] / 2); if (s > most) { most = s; best = k; } }
                seen[l.Past]++; if (best == l.Past) hit[l.Past]++;
            }
        }
        return (hit.Sum() * 100 / Math.Max(1, seen.Sum()), [.. hit.Select((h, k) => h * 100 / Math.Max(1, seen[k]))]);
    }

    private static double[] Solve(double[,] m, double[] right)
    {
        int n = right.Length; var a = (double[,])m.Clone(); var x = (double[])right.Clone();
        for (int i = 0; i < n; i++)
        {
            int p = i; for (int r = i + 1; r < n; r++) if (Math.Abs(a[r, i]) > Math.Abs(a[p, i])) p = r;
            if (p != i) { for (int c = 0; c < n; c++) (a[i, c], a[p, c]) = (a[p, c], a[i, c]); (x[i], x[p]) = (x[p], x[i]); }
            for (int r = i + 1; r < n; r++) { double f = a[r, i] / a[i, i]; for (int c = i; c < n; c++) a[r, c] -= f * a[i, c]; x[r] -= f * x[i]; }
        }
        for (int i = n - 1; i >= 0; i--) { for (int c = i + 1; c < n; c++) x[i] -= a[i, c] * x[c]; x[i] /= a[i, i]; }
        return x;
    }
}
