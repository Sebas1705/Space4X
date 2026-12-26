using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>
/// Plays as somebody who knows nothing and does only what the guide says, one thing a month. The same galaxies are played by somebody who does nothing and by a bot, to compare.
/// It cannot tell whether a person understands the guide; it tells whether following it is enough.
/// </summary>
public static class Following
{
    private sealed record Life(bool Ended, bool Won, bool Alive, int Year, int Orders, int Handed, int FirstDecade, int Silence, Dictionary<string, int> Steps, int[] Held, string? Wrong);

    public static int Report(int seed, int games, int years, int systems, int empires, int threads)
    {
        var all = new Life[3, games]; Parallel.For(0, games * 3, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => all[i % 3, i / 3] = Play(i % 3, seed + i / 3, years, systems, empires));
        string[] who = ["follows the guide", "does nothing", "is a bot"]; for (int k = 0; k < 3; k++)
        {
            var l = Enumerable.Range(0, games).Select(g => all[k, g]).ToArray(); int P(Func<Life, bool> f) => l.Count(f) * 100 / games; int M(Func<Life, int> f) { var s = l.Select(f).Order().ToArray(); return s[s.Length / 2]; }
            Console.WriteLine($"{who[k],-18} wins {P(x => x.Won),3} %, alive at the end {P(x => x.Alive),3} %, games that end {P(x => x.Ended),3} % (middle year {M(x => x.Year)}); systems in years 10, 25, 50, 100: {string.Join(" ", Enumerable.Range(0, 4).Select(m => M(x => x.Held[m])))}");
        }
        var guided = Enumerable.Range(0, games).Select(g => all[0, g]).ToArray(); Console.WriteLine($"orders in a game {guided.Average(x => x.Orders):F0}, of them {guided.Average(x => x.FirstDecade):F0} in the first ten years; areas handed over {guided.Average(x => x.Handed):F1}; longest time without anything to do {guided.Select(x => x.Silence).Order().ElementAt(games / 2)} years");
        Console.WriteLine("steps: " + string.Join(", ", guided.SelectMany(x => x.Steps).GroupBy(x => x.Key).OrderByDescending(x => x.Sum(y => y.Value)).Select(x => $"{x.Key} {x.Sum(y => y.Value) / (double)games:F1} ({x.Count() * 100 / games} %)")));
        var wrong = guided.Where(x => x.Wrong is not null).Select(x => x.Wrong).Distinct().Take(5).ToArray(); foreach (var w in wrong) Console.WriteLine("WRONG: " + w);
        int won = guided.Count(x => x.Won) * 100 / games, alive = guided.Count(x => x.Alive) * 100 / games; return wrong.Length == 0 && won >= 80 / empires && alive >= 60 ? 0 : 1;
    }

    private static Life Play(int kind, int seed, int years, int systems, int empires)
    {
        using var h = SimHost.ByHand(new Setup((ulong)seed, systems, empires, seed % 4), 0, kind == 0 ? Duties.Survey : kind == 1 ? Duties.Survey : Duties.All);
        var steps = new Dictionary<string, int>(); int orders = 0, handed = 0, first = 0, silence = 0, last = 0; var held = new int[4]; string? wrong = null; int[] marks = [10, 25, 50, 100]; string before = "";
        while (h.Current is { Winner: < 0 } v && v.Day < years * 360)
        {
            for (int m = 0; m < 4; m++) if (v.Day / 360 == marks[m] && held[m] == 0) held[m] = v.Me!.Systems;
            if (kind == 0 && Guide.Next(v, h.Content, _ => false, 1) is { Ask: Ask.Order or Ask.Hand } hint)
            {
                steps[hint.Id] = steps.GetValueOrDefault(hint.Id) + 1; if (hint.Ask == Ask.Hand) { h.Delegate(hint.Hand, true); handed++; } else h.Submit(hint.Order); orders++; if (v.Day < 3600) first++; silence = Math.Max(silence, (v.Day - last) / 360); last = v.Day;
                h.Advance(0); while (h.Refused.TryDequeue(out var no)) wrong ??= $"galaxy {seed}, year {v.Day / 360}: {hint.Id} was refused, {no.Refusal}"; string now = hint.Id + hint.Order; if (now == before && Guide.Next(h.Current, h.Content, _ => false, 1) is { } same && same.Id + same.Order == now) wrong ??= $"galaxy {seed}, year {v.Day / 360}: {hint.Id} is asked for again and again"; before = now;
            }
            h.Advance(30); h.Alerts.Clear(); h.Heard.Clear();
        }
        var end = h.Current; return new(end.Winner >= 0, end.Winner == 0, end.Me!.Alive, end.Day / 360, orders, handed, first, silence, steps, held, wrong);
    }
}
