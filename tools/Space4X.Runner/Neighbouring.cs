using System.Collections.Concurrent;
using System.Globalization;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Do the inhabitants matter? How many empires do something about them before year 50, what becomes of them, and what happens to an empire that treats them in another way than the rest.</summary>
internal static class Neighbouring
{
    public static int Run(Content content, int games, int seed, int systems, int empires, ParallelOptions many)
    {
        const int Year = 360, Early = 50 * Year; var fates = new ConcurrentDictionary<string, int>(); var deeds = new ConcurrentDictionary<string, int>(); var years = new ConcurrentDictionary<string, ConcurrentBag<int>>(); void Tell(string what, int day) { fates.AddOrUpdate(what, 1, (_, x) => x + 1); years.GetOrAdd(what, _ => []).Add(day / Year); } var kinds = Enum.GetValues<Manners>(); var runs = new ConcurrentBag<(Manners Odd, bool Won, bool Alive, double Share, int Touched, int Acted, int Felt, int Seats, int First, bool Ended)>();
        Parallel.For(0, games * kinds.Length, many, g =>
        {
            var odd = kinds[g % kinds.Length]; int n = g / kinds.Length, me = n % empires; var w = new World(content, new Setup((ulong)(seed + n), systems, empires, n % content.Species.Length)); var bots = Game.Bots(empires).ToList(); bots[me] = new Bot(me, new Style(Dwellers: odd));
            var touched = new bool[empires]; var acted = new bool[empires]; var felt = new bool[empires]; int first = 200 * Year, logged = 0; double share = 0;
            while (w.Day < 200 * Year && w.Winner < 0)
            {
                Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step(); if (w.Day == 100 * Year) { long all = 0, mine = 0; foreach (var c in w.Colonies) if (c.Owner >= 0) { long o = c.LastOutput.Sum(); all += o; if (c.Owner == me) mine += o; } share = mine * 100.0 / Math.Max(1, all); }
                for (; logged < w.Log.Count; logged++) if (w.Log[logged].Command is { Kind: CommandKind.Approach } c && odd == Manners.Best) { deeds.AddOrUpdate(((Approach)c.B).ToString(), 1, (_, x) => x + 1); if (w.Day < Early && c.Empire < empires) { touched[c.Empire] = acted[c.Empire] = true; first = Math.Min(first, w.Day); } }
                foreach (var e in w.Events) if (odd == Manners.Best)
                {
                    if (e.Kind == EventKind.Raided && w.Day < Early && e.Empire < empires) touched[e.Empire] = true;
                    if (e.Kind is EventKind.FolkJoined or EventKind.FolkTaken or EventKind.RaidSent or EventKind.Raided or EventKind.RaidBeaten or EventKind.RaidSold or EventKind.LairBroken or EventKind.GuardianBroken or EventKind.FolkFriend) Tell(e.Kind.ToString(), w.Day);
                    if (w.Day < Early && e.Empire >= 0 && e.Empire < empires && (e.Kind is EventKind.FolkFriend or EventKind.FolkJoined or EventKind.FolkTaken or EventKind.Raided or EventKind.RaidBeaten or EventKind.LairBroken or EventKind.GuardianBroken || e.Kind == EventKind.Claimed && w.DwellerAt(e.A) >= 0 && w.Of(w.Dwellers[w.DwellerAt(e.A)]).Kind == DwellerKind.Guardian)) felt[e.Empire] = true;
                    if (e.Kind == EventKind.Claimed && w.DwellerAt(e.A) >= 0 && w.Of(w.Dwellers[w.DwellerAt(e.A)]).Kind == DwellerKind.Guardian) Tell("GuardedPlaceClaimed", w.Day);
                }
                w.Events.Clear(); if (w.Log.Count > 4000) { w.Log.Clear(); logged = 0; }
            }
            runs.Add((odd, w.Winner == me, w.Empires[me].Alive, share, touched.Count(x => x), acted.Count(x => x), felt.Count(x => x), empires, first, w.Winner >= 0));
        });
        string F(double x) => x.ToString("0.0", CultureInfo.InvariantCulture); var plain = runs.Where(r => r.Odd == Manners.Best).ToArray(); double seats = plain.Sum(r => r.Seats);
        double any = plain.Count(r => r.Touched > 0) * 100.0 / plain.Length, act = plain.Sum(r => r.Acted) * 100 / seats, touch = plain.Sum(r => r.Touched) * 100 / seats;
        Console.WriteLine($"before year 50: in {any:0} % of {plain.Length} games somebody neutral matters to some empire; {act:0} % of all empires do something about them and {touch:0} % do or are robbed; {plain.Sum(r => r.Felt) * 100 / seats:0} % gain or lose something real for it, and somebody does in {plain.Count(r => r.Felt > 0) * 100.0 / plain.Length:0} % of the games; first in year {plain.Select(r => r.First / Year).Order().ElementAt(plain.Length / 2)}");
        Console.WriteLine("in a game: " + string.Join(", ", deeds.OrderBy(x => x.Key).Select(x => $"{x.Key} {F(x.Value / (double)plain.Length)}"))); Console.WriteLine("and (median year): " + string.Join(", ", fates.OrderBy(x => x.Key).Select(x => $"{x.Key} {F(x.Value / (double)plain.Length)} ({years[x.Key].Order().ElementAt(years[x.Key].Count / 2)})")));
        foreach (var k in kinds) { var r = runs.Where(x => x.Odd == k).ToArray(); Console.WriteLine($"one empire that is {k,-7} wins {r.Count(x => x.Won) * 100.0 / r.Length,3:0} %, alive {r.Count(x => x.Alive) * 100.0 / r.Length,3:0} %, {F(r.Average(x => x.Share))} % of the output of year 100; games that end {r.Count(x => x.Ended) * 100 / r.Length} %"); }
        double Share(Manners k) => runs.Where(x => x.Odd == k).Average(x => x.Share); bool good = act >= 80 && plain.Sum(r => r.Felt) * 100 / seats >= 80 && Share(Manners.Ignore) < Share(Manners.Best); Console.WriteLine(good ? "PASS" : "FAIL"); return good ? 0 : 1;
    }
}
