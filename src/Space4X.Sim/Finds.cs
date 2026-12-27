using System.Text.Json.Serialization;

namespace Space4X.Sim;

/// <summary>What an answer brings. Resources, ships and people grow with the empire (<see cref="World.FindScale"/>); an effect without days lasts for ever.</summary>
/// <param name="Habitability">Percent added to the best world of the system.</param>
/// <param name="Reveal">Unknown systems nearest to the capital that become known.</param>
/// <param name="People">People who join the capital.</param>
/// <param name="Unrest">Percent of the loyal people of the capital who turn autonomist.</param>
/// <param name="Next">Another find, whose signal appears elsewhere, or the next chapter of a story.</param>
/// <param name="Mark">What a story remembers of it (see Stories.cs).</param>
/// <param name="Regard">What the other empire of the story thinks of it.</param>
public sealed record Outcome(int Power = 0, int Ore = 0, int Food = 0, int Insight = 0, Effect? Effect = null, int Percent = 0, int Days = 0, int Habitability = 0,
    string Ship = "", int Ships = 0, int Reveal = 0, int People = 0, int Unrest = 0, string Next = "", string Mark = "", int Regard = 0)
{
    public int Of(Res r) => r switch { Res.Power => Power, Res.Ore => Ore, Res.Food => Food, _ => Insight };
}
/// <param name="Cost">Ore, paid at once; it grows with the empire too.</param>
/// <param name="Odds">Percent chance of <paramref name="Good"/>; otherwise <paramref name="Bad"/> happens.</param>
public sealed record ChoiceDef(string Id, Outcome Good, Outcome? Bad = null, int Odds = 100, int Cost = 0, string Needs = "");
/// <param name="Look">The object that the player sees.</param>
/// <param name="World">Only in systems with a world.</param>
/// <param name="Chain">Only appears as the next step of another find.</param>
public sealed record FindDef(string Id, string Look, ChoiceDef[] Choices, bool World = false, bool Chain = false)
{
    /// <summary>The story of which it is a chapter, or -1; and for a chapter, when, where and with whom it comes.</summary>
    [JsonIgnore] public int Story { get; internal init; } = -1;
    [JsonIgnore] public int From { get; internal init; }
    [JsonIgnore] public int To { get; internal init; }
    [JsonIgnore] public bool Other { get; internal init; }
    [JsonIgnore] public Place At { get; internal init; }
}

/// <summary>Something an empire has found in a system: first only a signal, and open once somebody has looked at it.</summary>
public sealed class Find : ISynced
{
    public int System, Def, Until; public bool Open;
    public void Sync(Archive a) { a.Sync(ref System); a.Sync(ref Def); a.Sync(ref Until); a.Sync(ref Open); }
}

/// <summary>A lasting effect of a find. Until is a day, or 0 when it never ends.</summary>
public sealed class Boon : ISynced
{
    public int Effect, Percent, Until;
    public void Sync(Archive a) { a.Sync(ref Effect); a.Sync(ref Percent); a.Sync(ref Until); }
}

/// <summary>
/// Exploration. The first empire to survey a system may find something, and later signals appear in and around its space for the whole game.
/// Every find asks for a decision; without one, its last answer is taken when the time is over.
/// </summary>
public sealed partial class World
{
    public const int MaxFinds = 3;

    public Find? FindAt(int empire, int system) { foreach (var f in Empires[empire].Finds) if (f.System == system) return f; return null; }

    /// <summary>Percent of the written amounts that an empire pays and gets: a find neither makes a small empire rich nor bores a large one.</summary>
    public int FindScale(int empire) { int n = 0; foreach (var c in Colonies) if (c.Owner == empire) n++; return R.FindGrowthPercent * (n + 1); }
    /// <summary>What an outcome brings: <see cref="FindScale"/> and the school that looks better.</summary>
    public int FindGain(int empire) => FindScale(empire) * (100 + Bonus(empire, Effect.Scouting)) / 100;
    public long FindCost(int empire, ChoiceDef c) => (long)c.Cost * FindScale(empire) / 100;

    private bool Taken(int system) { foreach (var e in Empires) foreach (var f in e.Finds) if (f.System == system) return true; return false; }

    /// <summary>A kind of find that this empire has not seen, or -1: nothing is found twice.</summary>
    private int Pick(int id, int system)
    {
        var e = Empires[id]; List<int> fresh = [];
        for (int d = 0; d < Content.Finds.Length; d++)
        {
            if (Content.Finds[d].Chain || Content.Finds[d].Story >= 0 || (Content.Finds[d].World && Systems[system].Planets.Count == 0)) continue;
            if (!e.Seen[d]) fresh.Add(d);
        }
        return fresh.Count == 0 ? -1 : fresh[Rng.Range(Seed, Rng.Flow.Find, system * 16L + id, Day, 0, fresh.Count - 1)];
    }

    private void Discover(int id, int system, int def, bool open)
    {
        var e = Empires[id]; if (def < 0 || Loose(e) >= MaxFinds || Taken(system)) return;
        Open(id, system, def, open);
    }

    /// <summary>Finds that belong to no story.</summary>
    private int Loose(Empire e) { int n = 0; foreach (var f in e.Finds) if (Content.Finds[f.Def].Story < 0) n++; return n; }

    private void Open(int id, int system, int def, bool open)
    {
        var e = Empires[id];
        e.Seen[def] = true; e.Finds.Add(new Find { System = system, Def = def, Open = open, Until = Day + (open ? 1 : 2) * R.FindDays });
        Events.Add(new(Day, open ? EventKind.Found : EventKind.Signal, id, system, def));
    }

    /// <summary>The first look at a system.</summary>
    private void LookAround(int id, int system)
    {
        for (int o = 0; o < Empires.Count; o++) if (o != id && Empires[o].Surveyed[system]) return;
        if (Rng.Range(Seed, Rng.Flow.Find, system, 0, 1, 100) <= R.FindPercent) Discover(id, system, Pick(id, system), open: true);
    }

    /// <summary>Once a month: signals that appear, fade away or run out of time.</summary>
    private void Listen(int id)
    {
        var e = Empires[id];
        e.Boons.RemoveAll(b => b.Until > 0 && b.Until <= Day);
        foreach (var f in e.Finds.ToArray())
        {
            if (Day < f.Until || Has(e, ProjectKind.Study, f.System)) continue;
            if (f.Open) Decide(id, f, Content.Finds[f.Def].Choices.Length - 1); else { e.Finds.Remove(f); e.Tales.RemoveAll(t => t.Next == f.Def); } // a story that nobody heard can begin another day
        }
        TellStories(id);
        if (Rng.Range(Seed, Rng.Flow.Find, 1_000_000L + id, Day, 1, 1200) > R.SignalPercent) return; // a percentage for each year, rolled every month
        var places = Places(id); if (places.Count == 0) return;
        int at = places[Rng.Range(Seed, Rng.Flow.Find, 2_000_000L + id, Day, 0, places.Count - 1)]; Discover(id, at, Pick(id, at), open: false);
    }

    /// <summary>The luck depends on the place and not on the day, so loading a game again does not change it.</summary>
    private void Decide(int id, Find f, int choice)
    {
        var e = Empires[id]; var c = Content.Finds[f.Def].Choices[choice]; bool good = c.Bad is null || Rng.Range(Seed, Rng.Flow.Find, 3_000_000L + f.System * 64L + f.Def, id, 1, 100) <= c.Odds;
        e.Finds.Remove(f); if (Content.Finds[f.Def].Story >= 0) Follow(id, f.Def, choice * 2 + (good ? 0 : 1)); Bring(id, f.System, good ? c.Good : c.Bad!); Events.Add(new(Day, EventKind.Decided, id, f.System, f.Def * 100 + choice * 2 + (good ? 0 : 1)));
    }

    private void Bring(int id, int system, Outcome o)
    {
        var e = Empires[id]; int scale = FindGain(id), home = SystemOf(e.Capital); var capital = Colonies[e.Capital];
        foreach (Res r in Enum.GetValues<Res>())
        {
            long n = (long)o.Of(r) * scale / 100;
            if (r == Res.Insight && e.Research >= 0) e.Progress += n; else e.Stock[(int)r] = Math.Max(0, e.Stock[(int)r] + n); // not income: it comes only once
        }
        if (o.Effect is { } effect) e.Boons.Add(new Boon { Effect = (int)effect, Percent = o.Percent, Until = o.Days == 0 ? 0 : Day + o.Days });
        if (o.Habitability != 0)
        {
            int best = -1; foreach (int p in Systems[system].Planets) if (best < 0 || Planets[p].Habitability > Planets[best].Habitability) best = p;
            if (best >= 0) Planets[best].Habitability = Math.Clamp(Planets[best].Habitability + o.Habitability, 0, 100);
        }
        if (o.Ships > 0) Launch(id, home, Array.FindIndex(Content.Ships, s => s.Id == o.Ship), Math.Max(1, o.Ships * scale / 100));
        for (int i = 0; i < o.Reveal; i++)
        {
            int best = -1; for (int s = 0; s < Systems.Count; s++) if (!e.Surveyed[s] && (best < 0 || JumpsFromCapital(id, s) < JumpsFromCapital(id, best))) best = s;
            if (best < 0) break; e.Surveyed[best] = true; e.Projects.RemoveAll(p => p.Kind == (int)ProjectKind.Survey && p.Target == best);
        }
        if (o.People > 0)
        {
            // Strangers who join are of another species.
            int species = (e.Species + 1) % Content.Species.Length; PopGroup? group = null;
            foreach (var g in capital.Pops) if (g.Species == species && g.Leaning == (int)Leaning.Loyal) group = g;
            if (group is null) capital.Pops.Add(group = new PopGroup { Species = species, Leaning = (int)Leaning.Loyal }); group.Amount += Math.Max(1, (long)o.People * scale / 100);
        }
        if (o.Unrest > 0) foreach (var g in capital.Pops.ToArray()) if (g.Leaning == (int)Leaning.Loyal && !OneMind(id, g)) Shift(capital, g, Leaning.Autonomist, g.Amount * o.Unrest / 100);
        if (o.Next.Length > 0 && o.Next.IndexOf('.') < 0) // a chapter comes later
        {
            var places = new List<int>(); for (int s = 0; s < Systems.Count; s++) if (s != system && e.Surveyed[s] && !Taken(s) && Systems[s].Owner is var x && (x < 0 || x == id)) places.Add(s);
            if (places.Count > 0) Discover(id, places[Rng.Range(Seed, Rng.Flow.Find, 4_000_000L + id, system, 0, places.Count - 1)], Array.FindIndex(Content.Finds, d => d.Id == o.Next), open: false);
        }
    }

    /// <summary>Puts new ships into the fleet that waits in a system, or into a new one.</summary>
    private void Launch(int owner, int system, int ship, int count)
    {
        Fleet? f = null; foreach (var x in Fleets) if (x.Owner == owner && x.System == system && !x.Moving && x.Banner == 0) { f = x; break; }
        if (f is null) Fleets.Add(f = new Fleet { Id = NextFleet++, Owner = owner, System = system, Supply = R.SupplyDays, Ships = new int[Content.Ships.Length], Damage = new long[Content.Ships.Length] });
        f.Ships[ship] += count;
    }
}
