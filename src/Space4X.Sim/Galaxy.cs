namespace Space4X.Sim;

/// <param name="FirstSpecies">Species of empire 0; the others follow in the order of the content.</param>
/// <param name="Player">The empire of a person, who has no character of its own; -1 when all are bots.</param>
/// <param name="FirstPast">Where empire 0 comes from, AnyPast or NoPasts; for the others it is chance.</param>
/// <param name="FirstState">How empire 0 is ruled; for the others it is chance.</param>
public sealed record Setup(ulong Seed, int Systems = 100, int Empires = 4, int FirstSpecies = 0, int FirstState = 0, int Player = -1, int FirstPast = Setup.AnyPast)
{
    /// <summary>The past of every empire is chance.</summary>
    public const int AnyPast = -1;
    /// <summary>A galaxy where nobody has a past, to compare with.</summary>
    public const int NoPasts = -2;
}

internal static class Galaxy
{
    public static void Generate(World w, Setup setup)
    {
        int n = setup.Systems; ulong seed = setup.Seed;
        long radius = IntMath.Sqrt(n) * 60L;
        for (int i = 0, attempt = 0; i < n; attempt++)
        {
            int spacing = Math.Max(8, 60 - attempt / (n * 4)); // relax slowly when the disc is crowded
            int x = Rng.Range(seed, Rng.Flow.Position, attempt, 0, (int)-radius, (int)radius), y = Rng.Range(seed, Rng.Flow.Position, attempt, 1, (int)-radius, (int)radius);
            if ((long)x * x + (long)y * y > radius * radius || w.Systems.Exists(s => Dist2(s, x, y) < spacing * spacing)) continue;
            w.Systems.Add(new StarSystem { X = x, Y = y }); i++;
        }
        ConnectAll(w);
        var homes = Homes(w, setup);
        for (int i = 0; i < n; i++)
        {
            int count = Rng.Range(seed, Rng.Flow.Planet, i, 0, 0, 3);
            for (int k = 0; k < count; k++)
            {
                int id = i * 8 + k;
                var p = new Planet { System = i, Size = Rng.Range(seed, Rng.Flow.Planet, id, 1, 6, 18), Habitability = Rng.Range(seed, Rng.Flow.Planet, id, 2, 0, 90) };
                for (int r = 0; r < 4; r++) p.Richness[r] = Rng.Range(seed, Rng.Flow.Planet, id, 3 + r, 70, 130); p.Ground = World.GroundOf(p, Rng.Range(seed, Rng.Flow.Planet, id, 7, 0, 99));
                w.Systems[i].Planets.Add(w.Planets.Count); w.Planets.Add(p);
            }
        }
        for (int e = 0; e < setup.Empires; e++) w.FoundEmpire(e, homes[e], setup.Empires, (e + setup.FirstSpecies) % w.Content.Species.Length, e == 0 ? setup.FirstState : Rng.Range(seed, Rng.Flow.Home, e, 3, 0, w.Content.States.Length - 1));
        for (int e = 0; e < setup.Empires && setup.FirstPast != Setup.NoPasts; e++) w.Remember(e, e == 0 && setup.FirstPast >= 0 ? setup.FirstPast : Rng.Range(seed, Rng.Flow.Home, e, 4, 0, w.Content.Pasts.Length - 1));
        w.GiveTempers(setup.Player); w.Populate(); w.DealFinds();
    }

    private static long Dist2(StarSystem s, int x, int y) { long dx = s.X - x, dy = s.Y - y; return dx * dx + dy * dy; }

    /// <summary>A minimum spanning tree guarantees that everything is reachable; short extra lanes add loops, so there is more than one front.</summary>
    private static void ConnectAll(World w)
    {
        var s = w.Systems; int n = s.Count;
        var best = new long[n]; var from = new int[n]; var done = new bool[n];
        Array.Fill(best, long.MaxValue); best[0] = 0; from[0] = -1;
        for (int step = 0; step < n; step++)
        {
            int u = -1;
            for (int i = 0; i < n; i++) if (!done[i] && (u < 0 || best[i] < best[u])) u = i;
            done[u] = true;
            if (from[u] >= 0) Link(s, u, from[u]);
            for (int v = 0; v < n; v++) { long d = Dist2(s[u], s[v].X, s[v].Y); if (!done[v] && d < best[v]) { best[v] = d; from[v] = u; } }
        }
        for (int i = 0; i < n; i++)
        {
            int self = i;
            foreach (int v in Enumerable.Range(0, n).Where(v => v != self).OrderBy(v => Dist2(s[self], s[v].X, s[v].Y)).ThenBy(v => v).Take(3))
                if (s[i].Lanes.Count < 4 && s[v].Lanes.Count < 5 && !s[i].Lanes.Contains(v)) Link(s, i, v);
        }
        foreach (var x in s) x.Lanes.Sort();
    }

    private static void Link(List<StarSystem> s, int a, int b) { s[a].Lanes.Add(b); s[b].Lanes.Add(a); }

    /// <summary>Homes are as far from each other as possible, counted in jumps.</summary>
    private static int[] Homes(World w, Setup setup)
    {
        var homes = new List<int> { Rng.Range(setup.Seed, Rng.Flow.Home, 0, 0, 0, setup.Systems - 1) };
        var near = w.Jumps(homes[0]);
        homes[0] = Farthest(near); near = w.Jumps(homes[0]);
        while (homes.Count < setup.Empires)
        {
            int next = Farthest(near); homes.Add(next);
            var d = w.Jumps(next);
            for (int i = 0; i < near.Length; i++) near[i] = Math.Min(near[i], d[i]);
        }
        return [.. homes];
        static int Farthest(int[] d) { int b = 0; for (int i = 1; i < d.Length; i++) if (d[i] > d[b]) b = i; return b; }
    }
}
