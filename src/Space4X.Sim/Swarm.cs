namespace Space4X.Sim;

public enum SwarmStage { Asleep, Stirring, Awake, Over }
/// <summary>How an empire shows itself to the duskwings. Veiled: less output and less to see. Beacon: more to see, and open doors, stores and a stronger hand for its fleets.</summary>
public enum Glow { Steady, Veiled, Beacon }

/// <summary>A flight of duskwings. Life is hull in hundredths, like the damage of ships.</summary>
public sealed class Flock : ISynced
{
    public int Id, System, DaysToNext, Target = -1;
    public long Life;
    public List<int> Path = [];
    public bool Moving => Path.Count > 0;
    public void Sync(Archive a) { a.Sync(ref Id); a.Sync(ref System); a.Sync(ref DaysToNext); a.Sync(ref Target); a.Sync(ref Life); a.Sync(Path); }
}

/// <summary>The duskwings of a galaxy: the star where they sleep, the brood that never leaves it and the flocks that do.</summary>
public sealed class Swarm : ISynced
{
    public int Stage, Nest = -1, Since, NextFlock = 1, Waves;
    public long Brood, BroodFull;
    public List<Flock> Flocks = [];
    public void Sync(Archive a) { a.Sync(ref Stage); a.Sync(ref Nest); a.Sync(ref Since); a.Sync(ref NextFlock); a.Sync(ref Waves); a.Sync(ref Brood); a.Sync(ref BroodFull); a.Sync(Flocks); }
}

/// <summary>
/// The late crisis. Duskwings live on starlight and fly to whoever shines most, so the threat grows with the lead of the first empire and not with bad luck.
/// Too much light in one place wakes them early: a very large empire, or a Threshold. They dim a star, move on and come back stronger, until somebody puts out their nest.
/// </summary>
public sealed partial class World
{
    public Swarm Swarm = new();
    /// <summary>Thousandths of dimming from which a star counts as dark.</summary>
    public const int Dark = 800;

    public bool SwarmAwake => Swarm.Stage == (int)SwarmStage.Awake;
    public bool SwarmUp => Swarm.Stage is (int)SwarmStage.Stirring or (int)SwarmStage.Awake;
    private bool Carries(int empire) => SwarmAwake && Empires[empire].Glow == (int)Glow.Beacon;

    /// <summary>What the duskwings see of a system: what its colonies make and the ring that is being raised there.</summary>
    public long LightAt(int system)
    {
        int owner = Systems[system].Owner; if (owner < 0) return 0; long n = 0;
        foreach (int p in Systems[system].Planets) if (Planets[p].Colony >= 0) foreach (long x in Colonies[Planets[p].Colony].LastOutput) n += x;
        if (Empires[owner].Work is { At: var at, Stage: var stage } && at == system) n = n * (100 + R.SwarmRing * stage) / 100;
        return Shown(owner, n);
    }

    public long LightOf(int empire)
    {
        long n = 0; foreach (var c in Colonies) if (c.Owner == empire) foreach (long x in c.LastOutput) n += x;
        return Shown(empire, n * (100 + R.SwarmRing * Empires[empire].Work.Stage) / 100);
    }

    private long Shown(int empire, long light) => Empires[empire].Glow switch { (int)Glow.Veiled => light * R.VeilLight / 100, (int)Glow.Beacon => light * R.BeaconLight / 100, _ => light };

    /// <summary>Days that a flock flies between two systems.</summary>
    public int FlockDays(int from, int to) => Math.Max(1, Distance(from, to) / R.SwarmSpeed);

    /// <summary>Hull in hundredths of everything that waits in a system.</summary>
    public long SwarmAt(int system)
    {
        if (!SwarmAwake) return 0; long n = system == Swarm.Nest ? Swarm.Brood : 0;
        foreach (var f in Swarm.Flocks) if (!f.Moving && f.System == system) n += f.Life;
        return n;
    }

    /// <summary>The same in ore, to compare it with <see cref="FleetValue"/>.</summary>
    public static long SwarmValue(long life) => life * 10;

    /// <summary>True while a flock feeds on this empire or is on its way to it.</summary>
    public bool Hunted(int empire) { foreach (var f in Swarm.Flocks) if (Systems[f.System].Owner == empire && !f.Moving || f.Target >= 0 && Systems[f.Target].Owner == empire) return true; return false; }

    /// <summary>Ships of everybody who carries a light, in ore, and what it takes to go for the nest together.</summary>
    public (long Have, long Need) Alliance()
    {
        long have = 0; foreach (var f in Fleets) if (Empires[f.Owner].Glow == (int)Glow.Beacon) have += FleetValue(f);
        return (have, SwarmValue(SwarmAt(Swarm.Nest)) * R.SwarmRally / 100);
    }

    /// <summary>Reasons for a navy to leave its posts: a war, a flock at home, or a nest that the allies can put out.</summary>
    public bool Embattled(int empire) => Array.IndexOf(Empires[empire].AtWar, true) >= 0 || (SwarmAwake && (Hunted(empire) || (Carries(empire) && Alliance() is var (have, need) && have >= need)));

    private Refusal SetGlow(int me, int glow, bool dry)
    {
        var e = Empires[me];
        if (glow < 0 || glow > (int)Glow.Beacon || glow == e.Glow) return Refusal.BadTarget;
        if (!SwarmUp) return Refusal.NotAllowed;
        if (e.GlowSince > 0 && Day - e.GlowSince < R.GlowDays) return Refusal.Busy;
        if (dry) return Refusal.None;
        e.Glow = glow; e.GlowSince = Day; Events.Add(new(Day, EventKind.GlowChanged, me, glow)); GoHome(me, me); return Refusal.None;
    }

    // ---- day by day ----------------------------------------------------------------------------------------------------------

    private void Swarming()
    {
        for (int i = 0; i < Systems.Count; i++) if (Systems[i].Dim > 0 && (Day + i) % R.SwarmHeal == 0 && !FedOn(i)) Systems[i].Dim--;
        switch ((SwarmStage)Swarm.Stage)
        {
            case SwarmStage.Asleep: if (Day % R.DaysPerMonth == 0 && Winner < 0 && Disturbed() && FindNest() is >= 0 and var nest) { Swarm.Stage = (int)SwarmStage.Stirring; Swarm.Nest = nest; Swarm.Since = Day; Events.Add(new(Day, EventKind.SwarmStirred, -1, nest)); } break;
            case SwarmStage.Stirring: if (Day - Swarm.Since >= R.SwarmWarn) Wake(); break;
            case SwarmStage.Awake: FlySwarm(); FightSwarm(); if (SwarmAwake) { Feed(); Breed(); if (Day - Swarm.Since >= R.SwarmYears * 360) EndSwarm(sated: true); } break;
            case SwarmStage.Over: // without the nest they lose their way and fade
                FlySwarm(); FightSwarm(); foreach (var f in Swarm.Flocks) f.Life -= f.Life / 60 + 100;
                Swarm.Flocks.RemoveAll(f => f.Life <= 0); break;
        }
    }

    private bool Disturbed()
    {
        int year = Day / 360; if (year < R.SwarmEarly) return false;
        if (year >= R.SwarmYear + Rng.Range(Seed, Rng.Flow.Swarm, 1, 0, 0, R.SwarmRoll)) return true;
        for (int e = 0; e < Empires.Count; e++) if (Empires[e].Alive && Holds(e) * 100 >= Systems.Count * R.SwarmHold) return true;
        return false;
    }

    /// <summary>A star without colonies, as far as possible from every capital.</summary>
    private int FindNest()
    {
        int best = -1, most = -1;
        for (int s = 0; s < Systems.Count; s++)
        {
            if (Systems[s].Planets.Exists(p => Planets[p].Colony >= 0) || Empires.Exists(e => e.Work.At == s) || DwellerAt(s) is >= 0 and var i && Dwellers[i].Stage == (int)Dwelling.Free) continue;
            int near = 99; for (int e = 0; e < Empires.Count; e++) if (Empires[e].Alive) near = Math.Min(near, JumpsFromCapital(e, s)); if (near == 99) continue;
            int score = near * 1000 + (Systems[s].Owner < 0 ? 1500 : 0) + Rng.Range(Seed, Rng.Flow.Swarm, 100 + s, 0, 0, 900);
            if (score > most) { best = s; most = score; }
        }
        return best;
    }

    private void Wake()
    {
        int nest = Swarm.Nest; if (Systems[nest].Planets.Exists(p => Planets[p].Colony >= 0)) { nest = FindNest(); if (nest < 0) { Swarm.Stage = (int)SwarmStage.Asleep; return; } Swarm.Nest = nest; }
        Swarm.Stage = (int)SwarmStage.Awake; Swarm.Since = Day; int old = Systems[nest].Owner; Systems[nest].Owner = -1; Systems[nest].Siege = 0; Systems[nest].SiegeBy = -1; Systems[nest].Dim = 1000; if (old >= 0) LoseWork(nest, old, -1);
        Swarm.Brood = Swarm.BroodFull = Math.Max(500_000, Light() * R.SwarmBrood / 1000); Events.Add(new(Day, EventKind.SwarmWoke, -1, nest)); Hatch();
    }

    /// <summary>Hull of a new flock: the light of a hundred systems feeds it, and every wave is larger than the one before.</summary>
    private long FlockLife()
    {
        return Math.Max(100_000, Light() * R.SwarmLife / 10 / Systems.Count * (100 + R.SwarmGrow * Math.Min(Swarm.Waves, 20)) / 100);
    }

    private long Light() { long n = 0; foreach (var c in Colonies) if (c.Owner >= 0) foreach (long x in c.LastOutput) n += x; return n; }

    private void Hatch() { Swarm.Waves++; Swarm.Flocks.Add(new Flock { Id = Swarm.NextFlock++, System = Swarm.Nest, Life = FlockLife() }); }

    private void Breed()
    {
        if (!Visited(Swarm.Nest)) Swarm.Brood = Math.Min(Swarm.BroodFull, Swarm.Brood + Swarm.BroodFull / 36_000);
        if ((Day - Swarm.Since) % R.SwarmBreed == 0 && Day > Swarm.Since && Swarm.Flocks.Count < 2 + Systems.Count / R.SwarmFlocks) Hatch();
    }

    private bool Visited(int system) { foreach (var f in Fleets) if (!f.Moving && f.System == system) return true; return false; }
    private bool FedOn(int system) { foreach (var f in Swarm.Flocks) if (!f.Moving && f.System == system) return true; return false; }

    private void FlySwarm()
    {
        foreach (var f in Swarm.Flocks)
        {
            if (!f.Moving)
            {
                if (Visited(f.System)) continue; // busy with the ships that wait there
                if (!SwarmAwake || (f.Target == f.System && LightAt(f.System) > 0 && Systems[f.System].Dim < 1000)) continue; // it stays until the star is dark
                f.Target = Prey(f); if (f.Target < 0 || f.Target == f.System) continue;
                f.Path = Flight(f.System, f.Target); if (f.Path.Count > 0) f.DaysToNext = FlockDays(f.System, f.Path[0]); else f.Target = -1;
                continue;
            }
            if (--f.DaysToNext > 0) continue;
            f.System = f.Path[0]; f.Path.RemoveAt(0);
            if (Visited(f.System) || LightAt(f.Target) == 0 && f.System != f.Target) f.Path.Clear();
            if (f.Moving) f.DaysToNext = FlockDays(f.System, f.Path[0]);
        }
    }

    /// <summary>The brightest star of the brightest empire, unless a nearer one shines almost as much. Two flocks never go for the same one.</summary>
    private int Prey(Flock f)
    {
        var d = Jumps(f.System); int best = -1; long most = 0; var shine = new long[Empires.Count]; for (int e = 0; e < shine.Length; e++) shine[e] = Empires[e].Alive ? LightOf(e) / 1000 : 0;
        for (int s = 0; s < Systems.Count; s++)
        {
            if (Systems[s].Owner < 0 || d[s] == 99 || Systems[s].Dim >= Dark || Swarm.Flocks.Exists(o => o != f && o.Target == s)) continue;
            long score = LightAt(s) / 100 * shine[Systems[s].Owner] / (4 + d[s]); if (score > most) { best = s; most = score; }
        }
        return best;
    }

    private List<int> Flight(int from, int to)
    {
        var prev = new int[Systems.Count]; Array.Fill(prev, -1); prev[from] = from; var q = new Queue<int>(); q.Enqueue(from);
        while (prev[to] < 0 && q.TryDequeue(out int u)) foreach (int v in Systems[u].Lanes) if (prev[v] < 0) { prev[v] = u; q.Enqueue(v); }
        var way = new List<int>(); if (prev[to] < 0) return way; for (int v = to; v != from; v = prev[v]) way.Add(v); way.Reverse(); return way;
    }

    private void Feed()
    {
        foreach (var f in Swarm.Flocks)
        {
            if (f.Moving || f.Target != f.System || Visited(f.System) || LightAt(f.System) == 0) continue;
            var s = Systems[f.System]; int before = s.Dim; s.Dim = Math.Min(1000, s.Dim + R.SwarmFeed);
            if (before < Dark && s.Dim >= Dark)
            {
                Events.Add(new(Day, EventKind.StarDark, s.Owner, f.System));
                if (Empires[s.Owner].Work is { Stage: > 0 } w && w.At == f.System) w.Stage--; // the ring lives on the same light
            }
            if (s.Dim == 1000) f.Life = Math.Max(f.Life, Math.Min(2 * FlockLife(), f.Life + f.Life * R.SwarmFed / 100)); // no flock outgrows what the light of the galaxy can feed
        }
    }

    // ---- battles -------------------------------------------------------------------------------------------------------------

    private void FightSwarm()
    {
        List<int>? places = null; if (SwarmAwake && Visited(Swarm.Nest)) places = [Swarm.Nest];
        foreach (var f in Swarm.Flocks) if (!f.Moving && Visited(f.System) && places?.Contains(f.System) != true) (places ??= []).Add(f.System);
        if (places is null) return; places.Sort(); int n = Empires.Count, types = Content.Ships.Length;
        foreach (int place in places)
        {
            var ships = new int[n, types]; var size = new int[n]; var hungry = new int[n]; long hull = 0;
            foreach (var f in Fleets) if (!f.Moving && f.System == place)
                for (int t = 0; t < types; t++) { int s = f.Ships[t] * Content.Ships[t].Size; ships[f.Owner, t] += f.Ships[t]; size[f.Owner] += s; if (f.Supply == 0) hungry[f.Owner] += s; hull += f.Ships[t] * HullOf(f.Owner, t); }
            long nest = place == Swarm.Nest && SwarmAwake ? Swarm.Brood : 0, life = nest; foreach (var f in Swarm.Flocks) if (!f.Moving && f.System == place) life += f.Life; if (hull == 0 || life == 0) continue;
            long dealt = 0;
            for (int a = 0; a < n; a++)
            {
                if (size[a] == 0) continue; long fire = 0, factor = Force(a, place, size[a], hungry[a]) * (Carries(a) ? 100 + R.BeaconAttack : 100) / 100 * (100 + Law(Motion.CommonShield)) / 100;
                for (int t = 0; t < types; t++) fire += (long)ships[a, t] * Content.Ships[t].Attack * factor * Math.Min(size[a], R.CommandWidth) / size[a] * R.FirePercent / 100;
                fire = Math.Min(fire, life - dealt); dealt += fire; Empires[a].Deed += fire;
            }
            long bite = life * R.SwarmBite / 1000 * Rng.Range(Seed, Rng.Flow.Swarm, 5000 + place, Day, 80, 120) / 100;
            foreach (var f in Fleets) if (!f.Moving && f.System == place)
            {
                int cover = Content.Sheltered(size[f.Owner], Row(ships, f.Owner));
                for (int t = 0; t < types; t++) if (f.Ships[t] > 0) Hurt(f, t, (long)((Int128)bite * (f.Ships[t] * HullOf(f.Owner, t)) / hull) * (1000 - cover * R.CoverPercent / 100) / 1000);
            }
            foreach (var f in Swarm.Flocks) if (!f.Moving && f.System == place && dealt > 0) { long part = Math.Min(dealt, f.Life); f.Life -= part; dealt -= part; if (f.Life > 0) continue; Events.Add(new(Day, EventKind.FlockSlain, First(size), place)); if (SwarmAwake) Swarm.Brood = Math.Max(1, Swarm.Brood - Swarm.BroodFull * R.SwarmLoss / 100); } // they are one: the nest feels every flock it loses
            if (nest > 0) Swarm.Brood -= Math.Min(dealt, Swarm.Brood);
            if (Day % 10 == 0) Events.Add(new(Day, EventKind.Battle, -1, place));
        }
        Swarm.Flocks.RemoveAll(f => f.Life <= 0); RemoveEmptyFleets(); if (SwarmAwake && Swarm.Brood <= 0) EndSwarm();
    }

    private static int First(int[] size) { int best = 0; for (int i = 1; i < size.Length; i++) if (size[i] > size[best]) best = i; return best; }

    /// <summary>The nest is out, or they have had enough after many years. Everybody who did a fair part of the work shares what it had stored and learns from its glass.</summary>
    private void EndSwarm(bool sated = false)
    {
        Swarm.Stage = (int)SwarmStage.Over; Swarm.Since = Day; long all = 0, light = 0; int hero = -1;
        for (int e = 0; e < Empires.Count; e++) { all += Empires[e].Deed; if (Empires[e].Alive) { light += LightOf(e); if (hero < 0 || Empires[e].Deed > Empires[hero].Deed) hero = e; } }
        for (int id = 0; id < Empires.Count; id++)
        {
            var e = Empires[id]; e.Glow = 0; e.GlowSince = 0; if (!e.Alive || all == 0 || sated) continue; int share = (int)(e.Deed * 100 / all); if (share < R.SwarmShare) continue;
            e.Stock[(int)Res.Ore] = Math.Min(Storage(id), e.Stock[(int)Res.Ore] + light * R.SwarmPrize / 100 * share / 100);
            e.Boons.Add(new Boon { Effect = (int)Effect.Insight, Percent = R.SwarmGlass, Until = Day + R.SwarmGlassDays });
        }
        for (int id = 0; id < Empires.Count; id++) GoHome(id, id);
        Events.Add(new(Day, EventKind.SwarmEnded, sated ? -1 : hero, Swarm.Nest));
    }
}
