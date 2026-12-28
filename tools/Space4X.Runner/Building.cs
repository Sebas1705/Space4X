using System.Text.Json.Nodes;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Whether colonies on different kinds of world are built in different ways: how they look in the end, and how often the facilities alone tell the world.</summary>
public static class Building
{
    private sealed record Town(Ground Ground, double[] Share, double Free, int Accord, int Yield, double Worth, long People, int Stability, bool Known);

    /// <summary>The same rules, but with worlds that are only a picture.</summary>
    public static Content Plain(string path) => Content.FromFile(path, Flat);
    private static string Flat(string json)
    {
        var all = JsonNode.Parse(json)!; var r = all["rules"]!; foreach (var (name, value) in new[] { ("natureLow", 100), ("natureHigh", 100), ("harshHigh", 100), ("forestLeave", 1), ("forestPeople", 1) }) r[name] = value;
        return all.ToJsonString();
    }

    public static int Report(Content content, Content plain, int seed, int games, int years, int systems, int empires, int threads)
    {
        var with = Play(content, seed, games, years, systems, empires, threads); var without = Play(plain, seed, games, years, systems, empires, threads);
        Console.WriteLine($"{"world",-8}{"towns",6}{"power",7}{"ore",6}{"food",6}{"insight",9}{"most",6}{"free",6}{"accord",8}{"yield",7}{"worth",7}{"calm",6}{"people",8}   worth without natures");
        foreach (var n in Enum.GetValues<Ground>())
        {
            var l = with.Where(t => t.Ground == n).ToArray(); var o = without.Where(t => t.Ground == n).ToArray(); if (l.Length == 0) continue;
            Console.WriteLine($"{n,-8}{l.Length,6}{string.Concat(Enumerable.Range(0, 4).Select(r => $"{l.Average(t => t.Share[r]) * 100,7:F0}"))}{l.Average(t => t.Share.Max()) * 100,8:F0}{l.Average(t => t.Free) * 100,6:F0}{l.Average(t => t.Accord),8:F0}{l.Average(t => t.Yield),7:F0}{l.Average(t => t.Worth),7:F1}{l.Average(t => t.Stability),6:F0}{l.Average(t => t.People) / 1000,8:F1}{(o.Length > 0 ? o.Average(t => t.Worth) : 0),8:F1}");
        }
        double told = Told(with), before = Told(without); bool ok = told >= 70 && told >= before + 30;
        Console.WriteLine($"{(ok ? "ok" : "FAILED")}: the facilities alone tell which of the four gentle worlds a colony stands on in {told:F0} % of the cases, and in {before:F0} % without natures (chance is 25 %)"); return ok ? 0 : 1;
    }

    private static List<Town> Play(Content content, int seed, int games, int years, int systems, int empires, int threads)
    {
        var all = new List<Town>[games]; Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = threads }, g =>
        {
            var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); Game.Play(w, Game.Bots(empires), years * 360); var l = all[g] = [];
            foreach (var c in w.Colonies)
            {
                if (c.Built < 5 || w.Systems[w.Planets[c.Planet].System].SiegeBy >= 0) continue; var p = w.Planets[c.Planet];
                double worth = (c.LastOutput[0] + c.LastOutput[1] * 1.3 + c.LastOutput[2] * .75 + c.LastOutput[3] * 2) / Math.Max(1.0, c.Population); // by what a worker can make of each
                l.Add(new((Ground)p.Ground, [.. Enumerable.Range(0, 4).Select(r => c.Facilities[content.FacilityFor[r]] / (double)c.Built)], w.FreeSites(c) / (double)p.Size, w.Accord(c), w.Yield(c), worth, c.Population, c.Stability, g % 2 == 0));
            }
        });
        return [.. all.SelectMany(x => x)];
    }

    /// <summary>Learns what the colonies of half the games look like and guesses the worlds of the other half: the most similar average wins.</summary>
    private static double Told(List<Town> towns)
    {
        double[] Look(Town t) => [t.Share.Max(), t.Share[0], t.Free, t.Share.Min()];
        var gentle = new[] { Ground.Ocean, Ground.Jungle, Ground.Desert, Ground.Ice };
        var mean = gentle.Select(n => { var l = towns.Where(t => t.Known && t.Ground == n).Select(Look).ToArray(); return Enumerable.Range(0, 4).Select(i => l.Length == 0 ? 9 : l.Average(x => x[i])).ToArray(); }).ToArray();
        double right = 0; foreach (var n in gentle)
        {
            var l = towns.Where(t => !t.Known && t.Ground == n).ToArray(); if (l.Length == 0) continue;
            right += l.Count(t => { var x = Look(t); return gentle[Enumerable.Range(0, 4).MinBy(k => Enumerable.Range(0, 4).Sum(i => (x[i] - mean[k][i]) * (x[i] - mean[k][i])))] == n; }) * 25.0 / l.Length;
        }
        return right;
    }
}
