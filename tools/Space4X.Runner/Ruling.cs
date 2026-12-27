using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>The four ways to rule an empire: every galaxy is played four times, so that each of them starts once from each place.</summary>
public static class Ruling
{
    private const int Year = 360;
    private sealed class Sum { public int Won, Work, Alive, Wars, Taken, Gone, Reforms, People, Seen, Pacts; public long Young, Old, Asked, Earned, Stock, Navy; }

    /// <summary>Fails unless each of them wins 15 to 35 % of the games that somebody wins.</summary>
    public static int Report(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        int kinds = content.States.Length; var sum = Enumerable.Range(0, kinds).Select(_ => new Sum()).ToArray(); int ended = 0; var gate = new object();
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            var w = new World(content, new Setup((ulong)(seed + g / kinds), systems, empires, g / kinds % content.Species.Length)); for (int e = 0; e < empires; e++) w.Empires[e].State = (e + g) % kinds;
            var first = w.Empires.Select(e => e.State).ToArray(); var bots = Game.Bots(empires).ToList(); var mine = Enumerable.Range(0, kinds).Select(_ => new Sum()).ToArray(); int winner = -1;
            while (w.Day < years * Year && w.Winner < 0)
            {
                Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                foreach (var x in w.Events)
                {
                    if (x.Kind == EventKind.Seceded && x.B < empires) mine[first[x.B]].Gone++; if (x.Empire < 0 || x.Empire >= empires) continue; var m = mine[first[x.Empire]];
                    switch (x.Kind) { case EventKind.WarDeclared: m.Wars++; break; case EventKind.SystemTaken: m.Taken++; break; case EventKind.RegionAsked: m.Asked++; break; case EventKind.Reformed: m.Reforms++; break; }
                }
                w.Events.Clear(); w.Log.Clear();
                if (w.Day % Year == 0) for (int e = 0; e < empires; e++) if (w.Empires[e] is { Alive: true } x)
                {
                    var m = mine[first[e]]; m.Seen++; m.Pacts += w.Pacts(e); m.Earned += 12 * (w.Interest(e, Res.Power) + w.Interest(e, Res.Ore)); m.Stock += x.Stock[(int)Res.Ore] * 100 / w.Storage(e); m.Navy += Bot.Strength(w, e); foreach (var p in x.People) m.People += w.Gives(e, p);
                }
                if (w.Day == 50 * Year) for (int e = 0; e < empires; e++) mine[first[e]].Young += Made(w, e);
                if (w.Day == 100 * Year) for (int e = 0; e < empires; e++) { mine[first[e]].Old += Made(w, e); if (w.Empires[e].Alive) mine[first[e]].Alive++; }
            }
            if (w.Winner >= 0) { winner = w.Winner; while (winner >= empires) winner = w.Empires[winner].Parent; }
            lock (gate)
            {
                if (winner >= 0) { ended++; mine[first[winner]].Won++; if (w.WonBy == (int)Victory.Threshold) mine[first[winner]].Work++; }
                for (int k = 0; k < kinds; k++) { var a = sum[k]; var b = mine[k]; a.Won += b.Won; a.Work += b.Work; a.Alive += b.Alive; a.Wars += b.Wars; a.Taken += b.Taken; a.Gone += b.Gone; a.Reforms += b.Reforms; a.People += b.People; a.Seen += b.Seen; a.Pacts += b.Pacts; a.Young += b.Young; a.Old += b.Old; a.Asked += b.Asked; a.Earned += b.Earned; a.Stock += b.Stock; a.Navy += b.Navy; }
            }
        });
        int bad = 0; long young = Math.Max(1, sum.Sum(x => x.Young)), old = Math.Max(1, sum.Sum(x => x.Old));
        for (int k = 0; k < kinds; k++)
        {
            var x = sum[k]; int share = x.Won * 100 / Math.Max(1, ended), seen = Math.Max(1, x.Seen); if (share is < 15 or > 35) bad++; double each = games * empires / (double)kinds, century = seen / 100.0;
            Console.WriteLine($"{content.States[k].Id,-6} wins {share,2} % ({x.Work * 100 / Math.Max(1, x.Won),3} % with the Threshold); output {x.Young * 100 / young,2} and {x.Old * 100 / old,2} %; in a century: begins {x.Wars / century:F1} wars, takes {x.Taken / century:F1} systems, hears {x.Asked / century:F1} petitions, loses {x.Gone / century:F2} regions, earns {x.Earned / 1000 / century:F0} of interest, reforms {x.Reforms / century:F2}; table {x.People / seen,2} %, partners {x.Pacts / (double)seen:F2}, stores {x.Stock / seen,2} % full, navy {x.Navy / 1000 / seen}");
        }
        Console.WriteLine($"{ended * 100 / games} % of the games have a winner"); return bad == 0 ? 0 : 1;
    }

    private static long Made(World w, int empire) { long n = 0; foreach (var c in w.Colonies) if (c.Owner == empire) n += c.LastOutput.Sum(); return n; }
}
