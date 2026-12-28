using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Whether a war leaves a mark: what is taken stays taken, and the figures of both sides tell years later that there was a war.</summary>
public static class Warring
{
    private const int Year = 360;
    /// <summary>One war between two empires, from both sides together.</summary>
    private sealed class War { public int A, B, From, Until = -1, Taken, Back, Kept; public bool Main; public Dictionary<int, int> Was = []; }
    private sealed class Count { public int Moves, Back, SameWar, Previous, Conquests, ConquestsBack; public int[] Gap = new int[6], Asked = new int[3], Won = new int[4]; public int Paid, Broken, Scars, Wrecks, Born; public SortedDictionary<string, (int All, int Back)> Why = []; public List<War> Wars = []; public int Winner = -1, Year; }

    public static int Report(Content content, int seed, int games, int years, int systems, int empires, int threads, bool whole)
    {
        var all = new Count[games];
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); var bots = Game.Bots(empires).ToList(); var k = new Count(); all[g] = k;
            var owner = w.Systems.Select(s => s.Owner).ToArray(); var had = owner.Select(o => new HashSet<int> { o }).ToArray(); var last = new int[systems]; var from = new int[systems]; Array.Fill(from, -1); var goals = new Dictionary<(int, int), int>(); var before = new (int From, int Signed, int Fell)[systems]; var open = new Dictionary<(int, int), War>();
            while (w.Day < years * Year && (whole || w.Winner < 0))
            {
                Game.Join(w, bots); foreach (var b in bots) b.Act(w); for (int s = 0; s < systems; s++) before[s] = (w.Systems[s].From, w.Systems[s].Signed, w.Systems[s].Fell); w.Step();
                for (int a = 0; a < w.Empires.Count; a++) for (int b = a + 1; b < w.Empires.Count; b++)
                {
                    bool now = w.AtWar(a, b); if (now && !open.ContainsKey((a, b))) { var x = new War { A = a, B = b, From = w.Day, Main = w.Empires[a].Helping[b] == 0 && w.Empires[b].Helping[a] == 0 && w.Empires[a].Parent != b && w.Empires[b].Parent != a }; open[(a, b)] = x; k.Wars.Add(x); for (int s = 0; s < systems; s++) x.Was[s] = owner[s]; }
                    else if (!now && open.Remove((a, b), out var done)) { done.Until = w.Day; for (int s = 0; s < systems; s++) if (done.Was[s] is var was && w.Systems[s].Owner is var o && was != o && (was == a || was == b) && (o == a || o == b)) done.Kept++; }
                }
                foreach (var e in w.Events) if (e.Kind == EventKind.WarDeclared) k.Asked[e.B]++; else if (e.Kind == EventKind.TreatyBroken) k.Broken++; else if (e.Kind == EventKind.Seceded) k.Born++; else if (e.Kind == EventKind.TreatySigned) { var t = w.Treaties.FindLast(t => t.Between(e.Empire, e.A))!; if (t.Winner < 0) k.Won[3]++; else if (goals.TryGetValue((t.Winner, t.Loser), out int aim) && aim == t.Aim) k.Won[t.Aim]++; else k.Paid++; }
                goals.Clear(); for (int e = 0; e < w.Empires.Count; e++) foreach (var g0 in w.Empires[e].Goals) { goals[(e, g0.Against)] = g0.Aim; }
                var taken = w.Events.Where(e => e.Kind == EventKind.SystemTaken).Select(e => e.A).ToHashSet();
                for (int s = 0; s < systems; s++)
                {
                    int o = w.Systems[s].Owner, was = owner[s]; if (o == was) continue; owner[s] = o; if (was < 0 || o < 0) { if (o >= 0) had[s].Add(o); from[s] = was >= 0 ? was : from[s]; last[s] = w.Day; continue; }
                    bool back = had[s].Contains(o); k.Moves++; if (back) k.Back++;
                    string why = !taken.Contains(s) ? w.Events.Any(e => e.Kind == EventKind.SystemCeded && e.A == s) ? "bargain" : w.Events.Any(e => e.Kind == EventKind.Seceded && e.Empire == o) ? "secession" : "handed over" : w.Empires[was].Parent == o ? "from its child" : w.Empires[o].Parent == was ? "from its parent" : last[s] > 0 && w.Empires[o].Since[was] <= last[s] && from[s] == o ? "same war" : w.GoalOf(o, was) is { } g1 ? g1.Systems.Contains(s) ? "named" : "attack, not named " + (Aim)g1.Aim : w.GoalOf(was, o) is not null ? "counterattack" : "helping";
                    if (back && taken.Contains(s) && why != "same war") { var (f0, signed, fell) = before[s]; string x = f0 != o ? "back: through a third" : signed == 0 ? "back: never signed " + (w.TreatyOf(o, was) is null) : w.Day - signed >= content.Rules.SignedDays ? "back: old" : w.GoalOf(o, was) is { } g2 && g2.Systems.Contains(s) ? "back: named" : w.Exposed(was, o) ? "back: about to win" : "back: ?"; var d = k.Why.GetValueOrDefault(x); k.Why[x] = (d.All + 1, d.Back + 1); }
                    var c = k.Why.GetValueOrDefault(why); k.Why[why] = (c.All + 1, c.Back + (back ? 1 : 0));
                    if (taken.Contains(s))
                    {
                        k.Conquests++; var (x, y) = o < was ? (o, was) : (was, o); if (open.TryGetValue((x, y), out var war)) { war.Taken++; if (back) war.Back++; }
                        if (back) { k.ConquestsBack++; if (from[s] == o) k.Previous++; if (war is not null && last[s] >= war.From && from[s] == o) k.SameWar++; int gap = (w.Day - last[s]) / Year; k.Gap[gap < 1 ? 0 : gap < 5 ? 1 : gap < 10 ? 2 : gap < 20 ? 3 : gap < 40 ? 4 : 5]++; }
                    }
                    had[s].Add(o); from[s] = was; last[s] = w.Day;
                }
                w.Events.Clear(); w.Log.Clear();
            }
            k.Scars = w.Systems.Count(x => x.Scar >= 100); k.Wrecks = w.Systems.Count(x => x.Wrecks >= 10);
            k.Winner = w.Winner; k.Year = w.Day / Year;
        });
        double A(Func<Count, double> f) => all.Average(f); int moves = all.Sum(k => k.Moves), con = Math.Max(1, all.Sum(k => k.Conquests)); int bk = all.Sum(k => k.ConquestsBack); var wars = all.SelectMany(k => k.Wars).Where(x => x.Until >= 0).ToArray();
        Console.WriteLine($"{games} games{(whole ? $" of {years} years" : " until somebody wins")}, {A(k => k.Year):F0} years on average");
        Console.WriteLine($"systems that change hands {A(k => k.Moves):F0} a game, {all.Sum(k => k.Back) * 100 / Math.Max(1, moves)} % to a former owner; by conquest {A(k => k.Conquests):F0}, {bk * 100 / con} % to a former owner");
        Console.WriteLine($"of those that go back: in the same war {all.Sum(k => k.SameWar) * 100 / Math.Max(1, bk)} %, to the one who had it just before {all.Sum(k => k.Previous) * 100 / Math.Max(1, bk)} %; after less than 1, 5, 10, 20, 40 years and more: {string.Join(" ", Enumerable.Range(0, 6).Select(i => all.Sum(k => k.Gap[i]) * 100 / Math.Max(1, bk)))} %");
        foreach (var y in all.SelectMany(k => k.Why).GroupBy(p => p.Key).OrderBy(p => -p.Sum(x => x.Value.Back))) Console.WriteLine($"  {y.Key,-28}{y.Sum(x => x.Value.All) / (double)games,5:F1} a game, {y.Sum(x => x.Value.Back) / (double)games,5:F1} back");
        Console.WriteLine($"wars {A(k => k.Wars.Count):F1} a game, {wars.Average(x => (x.Until - x.From) / 360.0):F1} years long; systems taken {wars.Average(x => x.Taken):F1}, still changed when it ends {wars.Average(x => x.Kept):F1}, nothing changed in {wars.Count(x => x.Kept == 0) * 100 / wars.Length} %");
        var main = wars.Where(x => x.Main).ToArray(); Console.WriteLine($"of them between the two that began it {main.Length * 100 / wars.Length} %: {main.Average(x => (x.Until - x.From) / 360.0):F1} years long, taken {main.Average(x => x.Taken):F1}, changed when it ends {main.Average(x => x.Kept):F1}, nothing changed in {main.Count(x => x.Kept == 0) * 100 / main.Length} %");
        for (int a = 0; a < 3; a++) Console.WriteLine($"  wars for {(Aim)a,-8} {A(k => k.Asked[a]),5:F1} a game, won {A(k => k.Won[a]):F1}");
        Console.WriteLine($"  won by the one attacked {A(k => k.Paid):F1}, signed without a winner {A(k => k.Won[3]):F1}, treaties broken {A(k => k.Broken):F1}, secessions {A(k => k.Born):F1}; at the end {A(k => k.Scars):F1} systems in ruins and {A(k => k.Wrecks):F1} with ten wrecks or more");
        Console.WriteLine($"games with a winner {all.Count(k => k.Winner >= 0) * 100 / games} %");
        int share = all.Sum(k => k.Back) * 100 / Math.Max(1, moves); Console.WriteLine(share < 25 ? "PASS" : $"FAILED: {share} % of the systems go back to a former owner, less than 25 asked"); return share < 25 ? 0 : 1;
    }
}
