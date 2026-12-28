namespace Space4X.Sim;

/// <summary>What is remembered of a battle while it lasts: when it began and the ships that each empire has lost, by type. It changes nothing in the game and is not saved.</summary>
public sealed class Clash(int since, int empires, int types) { public int Since = since; public readonly int[,] Lost = new int[empires, types]; }

/// <summary>How a battle would end if nobody else came, without luck.</summary>
/// <param name="Winner">Who is left with most hull, or -1 when nobody wins.</param>
/// <param name="Left">Percent of its hull of today that the winner would keep.</param>
/// <param name="Hull">What each empire can still take, in hundredths of a point.</param>
/// <param name="Fire">What each empire does in a day.</param>
public sealed record Forecast(int Winner, int Days, int Left, long[] Hull, long[] Fire);

public sealed partial class World
{
    /// <summary>The battles of today, by system.</summary>
    public readonly Dictionary<int, Clash> Clashes = [];

    private Clash ClashAt(int place) { if (!Clashes.TryGetValue(place, out var c)) Clashes[place] = c = new Clash(Day, Empires.Count, Content.Ships.Length); return c; }

    /// <summary>What a day of battle does to every kind of ship of every empire.</summary>
    private long[,] Exchange(int[,] ships, int[] size, long[] factor)
    {
        int n = Empires.Count, types = Content.Ships.Length; var damage = new long[n, types];
        for (int a = 0; a < n; a++)
        {
            if (size[a] == 0) continue;
            long hull = 0;
            for (int d = 0; d < n; d++) if (AtWar(a, d)) for (int t = 0; t < types; t++) hull += ships[d, t] * HullOf(d, t);
            if (hull == 0) continue;
            for (int s = 0; s < types; s++)
            {
                if (ships[a, s] == 0) continue;
                // Only so many ships find room to fire: a bigger pile lasts longer, but it does not hit harder.
                long fire = (long)ships[a, s] * Content.Ships[s].Attack * factor[a] * Math.Min(size[a], R.CommandWidth) / size[a];
                for (int d = 0; d < n; d++) if (AtWar(a, d)) for (int t = 0; t < types; t++) if (ships[d, t] > 0)
                    damage[d, t] += fire * (ships[d, t] * HullOf(d, t)) / hull * (Content.Prey[s] == t ? 150 : 100) / 100 * R.FirePercent / 100;
            }
        }
        for (int d = 0; d < n; d++) if (size[d] > 0 && Content.Sheltered(size[d], Row(ships, d)) is > 0 and var cover) for (int t = 0; t < types; t++) damage[d, t] = damage[d, t] * (1000 - cover * R.CoverPercent / 100) / 1000;
        return damage;
    }

    /// <summary>Fights a battle to its end on paper, or null when nobody fights there.</summary>
    public Forecast? Foresee(int place)
    {
        const int Step = 4, Longest = 3600; int n = Empires.Count, types = Content.Ships.Length; var ships = new int[n, types]; var hull = new long[n, types]; var size = new int[n]; var hungry = new int[n]; bool war = false;
        foreach (var f in Fleets) if (!f.Moving && f.System == place)
            for (int t = 0; t < types; t++) { ships[f.Owner, t] += f.Ships[t]; hull[f.Owner, t] += (long)f.Ships[t] * HullOf(f.Owner, t) - f.Damage[t]; int s = f.Ships[t] * Content.Ships[t].Size; size[f.Owner] += s; if (f.Supply == 0) hungry[f.Owner] += s; }
        bool Fought() { for (int a = 0; a < n; a++) if (size[a] > 0) for (int b = a + 1; b < n; b++) if (size[b] > 0 && AtWar(a, b)) return true; return false; }
        long All(int a) { long h = 0; for (int t = 0; t < types; t++) h += hull[a, t]; return h; }
        var factor = new long[n]; var began = new long[n]; var fire = new long[n]; for (int a = 0; a < n; a++) if (size[a] > 0) { factor[a] = Force(a, place, size[a], hungry[a], 100); began[a] = All(a); for (int t = 0; t < types; t++) fire[a] += (long)ships[a, t] * Content.Ships[t].Attack * factor[a] * Math.Min(size[a], R.CommandWidth) / size[a]; }
        int day = 0; for (; day < Longest && Fought(); day += Step)
        {
            war = true; var damage = Exchange(ships, size, factor);
            for (int a = 0; a < n; a++) if (size[a] > 0) { size[a] = 0; for (int t = 0; t < types; t++) { long h = HullOf(a, t); hull[a, t] = Math.Max(0, hull[a, t] - damage[a, t] * Step); ships[a, t] = (int)((hull[a, t] + h - 1) / h); size[a] += ships[a, t] * Content.Ships[t].Size; } }
        }
        if (!war) return null; int best = -1; if (day < Longest) for (int a = 0; a < n; a++) if (size[a] > 0 && (best < 0 || All(a) > All(best))) best = a;
        return new(best, day, best < 0 ? 0 : (int)(All(best) * 100 / Math.Max(1, began[best])), began, fire);
    }
}
