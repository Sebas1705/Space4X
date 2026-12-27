using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>How games end in small and large galaxies: which way wins, when, and how long the end itself lasts.</summary>
public static class Ending
{
    private static readonly (int Empires, int Systems)[] Kinds = [(3, 60), (4, 60), (6, 60), (3, 100), (4, 100), (6, 100)];
    private sealed record Game(int Way, int Year, int Span, int[] Most, int First, int Lost, int[] Part, int[] Parts, int Yes, int No, int Loose, int Crowns, int Fallen, string Problem, int[] Known);

    public static int Report(int seed, int games, int years, int threads, Content content)
    {
        var all = new Game[Kinds.Length, games]; Parallel.For(0, games * Kinds.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => { var (e, s) = Kinds[i % Kinds.Length]; all[i % Kinds.Length, i / Kinds.Length] = Play(content, seed + i / Kinds.Length, years, s, e); });
        string Q(IEnumerable<int> x) { var s = x.Order().ToArray(); return s.Length == 0 ? "-" : $"{s[s.Length / 10]}/{s[s.Length / 2]}/{s[s.Length * 9 / 10]}"; }
        for (int k = 0; k < Kinds.Length; k++)
        {
            var l = Enumerable.Range(0, games).Select(g => all[k, g]).ToArray(); int P(int way) => l.Count(g => g.Way == way) * 100 / games;
            Console.WriteLine($"{Kinds[k].Empires} empires, {Kinds[k].Systems,3} systems: domination {P(0),3} %, Threshold {P(1),3} %, nobody {P(-1),3} %; year {Q(l.Where(g => g.Way >= 0).Select(g => g.Year))}; first stone in {Q(l.Where(g => g.First > 0).Select(g => g.First))}; years from the winner's first step to the end: Threshold {Q(l.Where(g => g.Way == 1).Select(g => g.Span))}, domination {Q(l.Where(g => g.Way == 0).Select(g => g.Span))}; largest share in years 75, 100, 125, 150: {string.Join(" ", Enumerable.Range(0, 4).Select(m => Q(l.Where(g => g.Most[m] > 0).Select(g => g.Most[m]))))}; works lost {l.Average(g => g.Lost):F1}");
        }
        var every = all.Cast<Game>().ToArray(); double Each(Func<Game, int> f) => every.Average(f);
        Console.WriteLine($"years for each stage: {string.Join(", ", Enumerable.Range(0, 5).Select(s => $"{(WorkPart)s} {every.Sum(g => g.Part[s]) / 360.0 / Math.Max(1, every.Sum(g => g.Parts[s])):F1} ({every.Sum(g => g.Parts[s])})"))}");
        Console.WriteLine($"leave given {every.Sum(g => g.Yes)}, refused {every.Sum(g => g.No)}; in a game: {Each(g => g.Loose):F1} anchors lost, {Each(g => g.Lost):F1} works lost, {Each(g => g.Crowns):F1} crowns taken and {Each(g => g.Fallen):F1} fallen");
        Console.WriteLine($"levels known by the middle empire in years 40, 60, 80, 100: {string.Join(" ", Enumerable.Range(0, 4).Select(m => Q(every.Where(g => g.Known[m] > 0).Select(g => g.Known[m]))))}");
        foreach (var g in every.Where(g => g.Problem.Length > 0).Take(3)) Console.WriteLine($"PROBLEM: {g.Problem}");
        int bad = every.Count(g => g.Problem.Length > 0); foreach (int size in new[] { 60, 100 })
        {
            var l = Enumerable.Range(0, Kinds.Length).Where(k => Kinds[k].Systems == size).SelectMany(k => Enumerable.Range(0, games).Select(g => all[k, g])).ToArray(); int d = l.Count(g => g.Way == 0) * 100 / l.Length, t = l.Count(g => g.Way == 1) * 100 / l.Length; var span = l.Where(g => g.Way == 1).Select(g => g.Span).Order().ToArray(); int middle = span.Length == 0 ? 999 : span[span.Length / 2];
            bool ok = d >= 20 && t >= 20 && middle < 60 && d + t >= 90; if (!ok) bad++; Console.WriteLine($"{(ok ? "ok" : "FAILED")}: with {size} systems domination wins {d} % and the Threshold {t} %; the winner began it {middle} years before the end");
        }
        return bad == 0 ? 0 : 1;
    }

    private static Game Play(Content content, int seed, int years, int systems, int empires)
    {
        var w = new World(content, new Setup((ulong)seed, systems, empires)); var bots = Ai.Game.Bots(empires).ToList(); var since = new List<int>(); var most = new int[4]; int first = 0, lost = 0, yes = 0, no = 0, loose = 0, crowns = 0, fallen = 0; int[] part = new int[5], parts = new int[5]; var stage = new Dictionary<int, int>(); string problem = ""; int[] known = new int[4];
        while (w.Day < years * 360 && w.Winner < 0)
        {
            Ai.Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step(); while (since.Count < w.Empires.Count) since.Add(0);
            foreach (var e in w.Events) switch (e.Kind)
            {
                case EventKind.WorkBegun: stage[e.Empire] = w.Day; break;
                case EventKind.WorkStage: if (stage.TryGetValue(e.Empire, out int from) && e.B <= 5) { part[e.B - 1] += w.Day - from; parts[e.B - 1]++; } stage[e.Empire] = w.Day; break;
                case EventKind.WorkLost: lost++; stage.Remove(e.Empire); break;
                case EventKind.LeaveGiven: yes++; break; case EventKind.LeaveRefused: no++; break; case EventKind.AnchorLost: loose++; break;
                case EventKind.CrownTaken: crowns++; break; case EventKind.CrownLost: fallen++; break;
            }
            w.Events.Clear(); if (w.Day % 360 == 0 && problem.Length == 0 && w.Problems() is { Count: > 0 } p) problem = $"seed {seed}, year {w.Day / 360}: {p[0]}";
            for (int e = 0; e < w.Empires.Count; e++) if (w.Empires[e].Work.At < 0) since[e] = 0; else if (since[e] == 0) { since[e] = w.Day; if (first == 0) first = w.Day / 360; }
            if (w.Day % 360 == 0 && Array.IndexOf([75, 100, 125, 150], w.Day / 360) is >= 0 and var m) most[m] = Enumerable.Range(0, w.Empires.Count).Max(w.Holds) * 100 / systems;
            if (w.Day % 360 == 0 && Array.IndexOf([40, 60, 80, 100], w.Day / 360) is >= 0 and var y) known[y] = Enumerable.Range(0, empires).Where(e => w.Empires[e].Alive).Select(w.TechLevels).Order().ElementAt(Enumerable.Range(0, empires).Count(e => w.Empires[e].Alive) / 2);
        }
        return new(w.Winner < 0 ? -1 : w.WonBy, w.Day / 360, w.Winner >= 0 && w.WonBy == (int)Victory.Threshold ? (w.Day - since[w.Winner]) / 360 : 0, most, first, lost, part, parts, yes, no, loose, crowns, fallen, problem, known);
    }
}
