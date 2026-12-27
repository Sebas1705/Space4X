using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Bargains and the Moot: how often they happen, what about, and what an empire loses that takes no part.</summary>
public static class Dealing
{
    private const int Year = 360;

    /// <summary>Fails when bargains or votes are rare, when a motion always or never passes, or when it does not matter whether an empire bargains.</summary>
    public static int Report(int seed, int games, int years, int systems, int empires, int threads, Content content)
    {
        int motions = content.Motions.Length, wares = Enum.GetValues<Ware>().Length; var gate = new object();
        var moved = new int[motions]; var passed = new int[motions]; var traded = new int[wares]; long offered = 0, struck = 0, refused = 0, wars = 0, seen = 0, force = 0; int ended = 0, work = 0; var pairs = new Dictionary<string, int>();
        // Each galaxy is played four times: everybody takes part; one never bargains; one never votes; nobody does either.
        const int Kinds = 4; var made = new long[Kinds]; var won = new int[Kinds]; var others = new long[Kinds]; var fights = new long[Kinds]; var lived = new long[Kinds]; var gates = new int[Kinds]; var ends = new int[Kinds];
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            for (int kind = 0; kind < Kinds; kind++)
            {
                int odd = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires, g % content.Species.Length)); var bots = Enumerable.Range(0, empires).Select(i => new Bot(i, new Style(Deals: kind is 0 or 2 || (kind == 1 && i != odd), Votes: kind < 2 || (kind == 2 && i != odd)))).ToList();
                var mv = new int[motions]; var ps = new int[motions]; var tr = new int[wares]; int of = 0, st = 0, re = 0, wr = 0, age = 0, laws = 0; var pr = new List<string>(); long mine = 0, rest = 0;
                while (w.Day < years * Year && w.Winner < 0)
                {
                    Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                    foreach (var x in w.Events) switch (x.Kind)
                    {
                        case EventKind.BargainOffered: of++; break; case EventKind.BargainRefused: re++; break; case EventKind.WarDeclared: wr++; break;
                        case EventKind.BargainStruck: { st++; var b = w.Empires[x.Empire].Bargains.Find(b => b.To == x.A); if (b is null) break; Side a = Side.Of(b.Give), c = Side.Of(b.Ask); tr[(int)a.Ware]++; tr[(int)c.Ware]++; pr.Add(string.Join("-", new[] { a.Ware, c.Ware }.OrderBy(q => q))); break; }
                        case EventKind.MotionMoved: mv[x.A]++; break; case EventKind.MotionPassed: ps[x.A]++; break;
                    }
                    w.Events.Clear(); w.Log.Clear(); if (w.Day % Year == 0) { age++; laws += w.Moot.Laws.Count; }
                    if (w.Day == 100 * Year) foreach (var c in w.Colonies) if (c.Owner == odd) mine += c.LastOutput.Sum(); else rest += c.LastOutput.Sum();
                }
                int winner = w.Winner; while (winner >= empires) winner = w.Empires[winner].Parent;
                lock (gate)
                {
                    made[kind] += mine; others[kind] += rest; if (winner == odd) won[kind]++; fights[kind] += wr; lived[kind] += age; if (winner >= 0) ends[kind]++; if (w.WonBy == (int)Victory.Threshold) gates[kind]++; if (kind > 0) continue; if (winner >= 0) { ended++; if (w.WonBy == (int)Victory.Threshold) work++; }
                    offered += of; struck += st; refused += re; wars += wr; seen += age; force += laws; for (int k = 0; k < motions; k++) { moved[k] += mv[k]; passed[k] += ps[k]; } for (int k = 0; k < wares; k++) traded[k] += tr[k]; foreach (var p in pr) pairs[p] = pairs.GetValueOrDefault(p) + 1;
                }
            }
        });
        double century = seen / 100.0; int all = moved.Sum(), ok = passed.Sum();
        Console.WriteLine($"in a century of a galaxy: {offered / century:F1} offers, {struck / century:F1} bargains, {refused / century:F1} refusals, {wars / century:F1} wars; {all / century:F1} motions, {ok * 100 / Math.Max(1, all)} % passed, {force / (double)seen:F1} laws in force; {ended * 100 / games} % of the games have a winner, {work * 100 / Math.Max(1, ended)} % with the Threshold");
        Console.WriteLine("wares: " + string.Join(", ", Enum.GetValues<Ware>().Select(x => $"{x} {traded[(int)x] * 100 / Math.Max(1, struck * 2)} %")));
        Console.WriteLine("bargains: " + string.Join(", ", pairs.OrderByDescending(p => p.Value).Take(14).Select(p => $"{p.Key} {p.Value * 100 / Math.Max(1, struck)} %")));
        for (int k = 0; k < motions; k++) Console.WriteLine($"  {content.Motions[k].Id,-15} moved {moved[k] / century,5:F2}, passed {passed[k] * 100 / Math.Max(1, moved[k]),3} %");
        int Share(int k) => (int)(made[k] * 1000 / Math.Max(1, made[k] + others[k]));
        for (int k = 0; k < Kinds; k++) Console.WriteLine($"{(k == 0 ? "takes part" : k == 1 ? "never bargains" : k == 2 ? "never votes" : "nobody does"),-15} makes {Share(k) / 10.0:F1} % of the output of year 100, wins {won[k] * 100 / games} %; {fights[k] * 100.0 / Math.Max(1, lived[k]):F1} wars in a century, {gates[k] * 100 / Math.Max(1, ends[k])} % of the winners with the Threshold, in year {lived[k] / games}");
        bool good = struck / century >= 5 && all / century >= 5 && ok * 100 / Math.Max(1, all) is >= 40 and <= 85 && Share(0) > Share(1) && moved.Count(n => n > 0) >= motions - 1; Console.WriteLine(good ? "PASS" : "FAIL"); return good ? 0 : 1;
    }
}
