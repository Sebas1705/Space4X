using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>The six characters: what each of them does to its neighbours, and how often it wins. Each galaxy is played six times, so that every character starts once from each place.</summary>
public static class Dispositions
{
    private const int Year = 360;

    /// <summary>Fails unless each of them wins 15 to 35 % of the games it is in, and the extremes differ at least twice in wars, bargains and broken pacts.</summary>
    public static int Report(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        const int Rows = 11; int kinds = World.Tempers; var sum = new long[kinds, Rows]; int ended = 0, work = 0; var gate = new object();
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            var w = new World(content, new Setup((ulong)(seed + g / kinds), systems, empires, g / kinds % content.Species.Length)); int step = g / kinds % 2 == 0 ? 1 : 5; for (int e = 0; e < empires; e++) w.Give(e, (e * step + g) % kinds + 1);
            var first = w.Empires.Select(e => e.Temper - 1).ToArray(); var bots = Game.Bots(empires).ToList(); var mine = new long[kinds, Rows];
            while (w.Day < years * Year && w.Winner < 0)
            {
                Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                foreach (var x in w.Events)
                {
                    if (x.Empire < 0 || x.Empire >= empires) continue; int k = first[x.Empire], o = x.A >= 0 && x.A < empires ? first[x.A] : -1;
                    switch (x.Kind)
                    {
                        case EventKind.WarDeclared: mine[k, 1]++; if (o >= 0) mine[o, 2]++; break;
                        case EventKind.BargainStruck: mine[k, 3]++; if (o >= 0) mine[o, 3]++; break;
                        case EventKind.PactSigned: mine[k, 4]++; if (o >= 0) mine[o, 4]++; break;
                        case EventKind.PactEnded: mine[k, 5]++; break; case EventKind.SystemTaken: mine[k, 6]++; break;
                    }
                }
                w.Events.Clear(); w.Log.Clear();
                if (w.Day % Year == 0) for (int e = 0; e < empires; e++) if (w.Empires[e].Alive) { int k = first[e]; mine[k, 0]++; if (w.Empires[e].AtWar.Contains(true)) mine[k, 7]++; mine[k, 8] += w.Pacts(e); mine[k, 10] += w.Holds(e); }
            }
            int winner = w.Winner; while (winner >= empires) winner = w.Empires[winner].Parent; if (winner >= 0) mine[first[winner], 9]++;
            lock (gate) { if (winner >= 0) { ended++; if (w.WonBy == (int)Victory.Threshold) work++; } for (int k = 0; k < kinds; k++) for (int r = 0; r < Rows; r++) sum[k, r] += mine[k, r]; }
        });
        int bad = 0; double each = games * empires / (double)kinds; double[] Rate(int row) => [.. Enumerable.Range(0, kinds).Select(k => sum[k, row] * 100.0 / Math.Max(1, sum[k, 0]))];
        for (int k = 0; k < kinds; k++)
        {
            double wins = sum[k, 9] * 100 / each, c = Math.Max(1, sum[k, 0]) / 100.0; if (wins is < 15 or > 35) bad++;
            Console.WriteLine($"{(Temper)(k + 1),-10} wins {wins,3:F0} %; in a century: begins {sum[k, 1] / c:F1} wars, is attacked {sum[k, 2] / c:F1} times, strikes {sum[k, 3] / c:F1} bargains, signs {sum[k, 4] / c:F1} pacts, leaves {sum[k, 5] / c:F1}, takes {sum[k, 6] / c:F1} systems; at war {sum[k, 7] / c,2:F0} % of the time, partners {sum[k, 8] / c / 100:F2}, systems {sum[k, 10] / c / 100:F0}");
        }
        foreach (var (row, name) in new[] { (1, "wars"), (3, "bargains"), (5, "broken pacts") }) { var r = Rate(row); double times = r.Max() / Math.Max(.1, r.Min()); if (times < 2) bad++; Console.WriteLine($"{name}: the most is {times:F1} times the least"); }
        Console.WriteLine($"{ended * 100 / games} % of the games have a winner, {work * 100 / Math.Max(1, ended)} % of them with the Threshold"); return bad == 0 ? 0 : 1;
    }
}
