using System.Collections.Concurrent;
using System.Globalization;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Do stories last? Follows one empire in many games and counts the cards that ask it for a decision about something found or told.</summary>
internal static class Telling
{
    public static int Run(Content content, int games, int seed, int systems, int empires, ParallelOptions many)
    {
        const int Decades = 12, Year = 360; var all = new ConcurrentDictionary<int, (int[] First, HashSet<int> Seen, int Chapters, int Over, int Begun, int[] Paths)>(); var chosen = new ConcurrentDictionary<(int, int), int>(); int needs = 0;
        Parallel.For(0, games, many, g =>
        {
            int me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); var bots = Game.Bots(empires).ToList(); bots[me] = new Bot(me, new Style(Finds: g % 2 == 0 ? Answers.Best : Answers.Random));
            var first = new int[Decades]; var seen = new HashSet<int>(); int chapters = 0;
            while (w.Day < Decades * 10 * Year && w.Empires[me].Alive)
            {
                int d = w.Day / (10 * Year); Game.Join(w, bots); foreach (var b in bots) b.Act(w); Look(); w.Step(); Look();
                void Look()
                {
                    foreach (var x in w.Events)
                    {
                        if (x.Empire != me) continue;
                        if (x.Kind == EventKind.Found && seen.Add(x.B)) { first[d]++; if (content.Finds[x.B].Story >= 0) chapters++; }
                        if (x.Kind == EventKind.Decided) { chosen.AddOrUpdate((x.B / 100, x.B % 100 / 2), 1, (_, n) => n + 1); if (content.Finds[x.B / 100].Choices[x.B % 100 / 2].Needs.Length > 0) Interlocked.Increment(ref needs); }
                    }
                    w.Events.Clear(); w.Log.Clear();
                }
            }
            if (w.Empires[me].Alive) all[g] = (first, seen, chapters, w.Empires[me].Tales.Count(t => t.Next < 0), w.Empires[me].Tales.Count, []);
        });
        var runs = all.OrderBy(x => x.Key).Select(x => x.Value).ToArray(); string F(double x) => x.ToString("0.0", CultureInfo.InvariantCulture);
        double[] each = [.. Enumerable.Range(0, Decades).Select(d => runs.Average(r => r.First[d]))]; long known = 0, cards = 0;
        for (int a = 0; a < runs.Length; a++) for (int b = 0; b < runs.Length; b++) if (a != b) { cards += runs[b].Seen.Count; known += runs[b].Seen.Count(runs[a].Seen.Contains); }
        double again = known * 100.0 / Math.Max(1, cards);
        Console.WriteLine($"{runs.Length} empires that lived 120 years, {content.Stories.Length} stories with {content.Finds.Count(f => f.Story >= 0)} chapters\nnew cards by decade: {string.Join("  ", each.Select(F))}");
        Console.WriteLine($"in a game: {F(runs.Average(r => r.Seen.Count))} kinds of card, {F(runs.Average(r => r.Chapters))} of them chapters; {F(runs.Average(r => r.Begun))} stories begun, {F(runs.Average(r => r.Over))} finished\nof the cards of a second game, {F(again)} % were in the first; {needs} answers needed something done before");
        foreach (var s in content.Stories) { Console.WriteLine($"  {s.Id}"); for (int c = 0; c < s.Chapters.Length; c++) { int def = s.First + c; int n(int i) => chosen.GetValueOrDefault((def, i)); int sum = content.Finds[def].Choices.Select((_, i) => n(i)).Sum(); Console.WriteLine($"    {s.Chapters[c].Id,-12}{sum,5}  {string.Join("   ", content.Finds[def].Choices.Select((x, i) => $"{x.Id} {n(i) * 100 / Math.Max(1, sum)} %"))}"); } }
        bool good = each.Min() >= 3 && again < 50; Console.WriteLine(good ? "PASS" : "FAIL"); return good ? 0 : 1;
    }
}
