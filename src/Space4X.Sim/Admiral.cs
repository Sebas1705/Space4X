namespace Space4X.Sim;

/// <summary>How a navy is led when nobody gives every order. It knows nothing that its empire could not see.</summary>
public sealed partial class World
{
    private const int SmallGroup = 12;

    /// <summary>
    /// Leads a navy for five days: joins small groups, splits what cannot fire or eat together, frees besieged systems, attacks what it can beat and comes back to rest.
    /// Bots give the orders as commands; banners carry them out themselves.
    /// </summary>
    /// <param name="fleets">The fleets it may use, looked up again after a split.</param>
    /// <param name="concentrate">Keep everything in one pile.</param>
    /// <param name="attack">Go for systems of the enemy, and not only for besieged ones.</param>
    /// <param name="order">Move: fleet, system. Merge: fleet that stays, fleet that joins. Split: fleet, percent.</param>
    public void Lead(int me, Func<List<Fleet>> fleets, bool concentrate, bool attack, Action<CommandKind, int, int> order)
    {
        var mine = fleets(); var e = Empires[me];
        bool war = Embattled(me);
        int home = SystemOf(e.Capital), width = R.CommandWidth;
        int total = 0; foreach (var f in mine) total += FleetSize(f);
        int groups = concentrate ? 1 : Math.Clamp(total / width, 1, 6);

        // Keep groups separate if they cannot be fed together.
        for (int i = 0; i < mine.Count; i++) for (int j = mine.Count - 1; j > i; j--)
            if (!mine[i].Moving && !mine[j].Moving && mine[i].System == mine[j].System
                && (Systems[mine[i].System].Owner != me || FleetSize(mine[i]) + FleetSize(mine[j]) <= SupplyLimit(me, mine[i].System))
                && (Groups(mine) > groups || FleetSize(mine[j]) < SmallGroup || FleetSize(mine[i]) < SmallGroup))
            { order(CommandKind.Merge, mine[i].Id, mine[j].Id); mine.RemoveAt(j); }
        // More than can fire together is worth more as two groups.
        foreach (var f in mine) if (!f.Moving && FleetSize(f) > width * 3 / 2 && !Fighting(f)
            && (Groups(mine) < groups || (Systems[f.System].Owner == me && FleetSize(f) > SupplyLimit(me, f.System))))
        { order(CommandKind.Split, f.Id, 50); mine = fleets(); break; }
        mine.Sort((a, b) => FleetValue(a) != FleetValue(b) ? FleetValue(b).CompareTo(FleetValue(a)) : a.Id.CompareTo(b.Id));

        var taken = new HashSet<int>();
        for (int i = 0; i < mine.Count; i++)
        {
            var f = mine[i];
            if (f.Moving || Fighting(f)) continue;
            bool own = Systems[f.System].Owner == me;
            int size = FleetSize(f);
            if (size < SmallGroup || (concentrate && i > 0))
            {
                int gather = Room(me, home, f) >= size ? home : Haven(me, f, gather: true);
                if (gather != f.System) order(CommandKind.Move, f.Id, gather);
                continue;
            }
            if (!war && f.Supply >= 30 && size >= R.RegionGuard && Empires[me].Regions.Find(r => r.Promise == (int)Promise.Guard && SupplyLimit(me, r.Seat) >= size && (RegionOf(f.System) == r || !Guarded(me, r)) && taken.Add(r.Seat)) is { } word)
            {
                if (RegionOf(f.System) != word) order(CommandKind.Move, f.Id, word.Seat); // a promise is a promise
                continue;
            }
            if (!war && attack && MenaceAt(me, f.System) > 0 && f.Supply >= 30) { taken.Add(f.System); continue; } // finish what was begun
            if (!war && f.Supply >= 90 && Prowl(me, f, taken, attack) is >= 0 and var lair) { taken.Add(lair); if (lair != f.System) order(CommandKind.Move, f.Id, lair); continue; }
            if (f.Supply < 30 || !war)
            {
                if (own ? Room(me, f.System, f) < size : f.Supply < 30 || SupplyLimit(me, f.System) < size)
                {
                    int post = Haven(me, f);
                    if (post != f.System) order(CommandKind.Move, f.Id, post);
                }
                continue;
            }
            if (own && f.Supply < 90) continue;
            if (!own && attack && AtWar(me, Systems[f.System].Owner) && MayBesiege(f.System, me)) { taken.Add(f.System); continue; } // keep the siege going
            // The single pile picks up its reinforcements when they are worth the trip.
            if (concentrate && mine.Count > 1 && mine[1].System == home && !mine[1].Moving && FleetSize(mine[1]) * 3 > size && Room(me, home, f) >= size) { order(CommandKind.Move, f.Id, home); continue; }
            int target = Target(me, f, taken, attack);
            if (target >= 0) { if (SwarmAt(target) == 0) taken.Add(target); if (target != f.System) order(CommandKind.Move, f.Id, target); }
        }
    }

    private int Groups(List<Fleet> fleets) { int n = 0; foreach (var f in fleets) if (FleetSize(f) >= SmallGroup) n++; return n; }

    public bool Fighting(Fleet f) { foreach (var o in Fleets) if (!o.Moving && o.System == f.System && AtWar(f.Owner, o.Owner)) return true; return SwarmAt(f.System) > 0 || MenaceAt(f.Owner, f.System) > 0 && f.Supply >= 30; }

    /// <summary>How much more a system can feed next to the other fleets. Each one counts at its destination as soon as it gets orders.</summary>
    public int Room(int empire, int system, Fleet f)
    {
        int left = SupplyLimit(empire, system);
        foreach (var o in Fleets) if (o.Owner == empire && o != f && (o.Moving ? o.Path[^1] : o.System) == system) left -= FleetSize(o);
        return left;
    }

    /// <summary>The nearest own system that can feed this fleet next to those already there, or the best one there is. To gather, near the capital: the same place from every yard.</summary>
    public int Haven(int empire, Fleet f, bool gather = false)
    {
        var d = Jumps(f.System); int best = SystemOf(Empires[empire].Capital); long bestScore = long.MinValue; int size = FleetSize(f);
        for (int s = 0; s < d.Length; s++)
        {
            if (Systems[s].Owner != empire) continue;
            long score = Math.Min(0, Room(empire, s, f) - size) * 100L - (gather ? JumpsFromCapital(empire, s) : d[s]);
            if (score > bestScore) { best = s; bestScore = score; }
        }
        return best;
    }

    /// <summary>In peace: raiders at home or on their way, and then whoever lives near the border and has been defied. Only what this fleet can beat.</summary>
    private int Prowl(int empire, Fleet f, HashSet<int> taken, bool attack)
    {
        int[]? far = null; int best = -1, least = 99; long mine = FleetValue(f);
        foreach (var d in Dwellers)
        {
            if (d.Out && !d.Homeward && Systems[d.Goal].Owner == empire && Robs(d, empire) && !taken.Contains(d.Goal) && mine * 10 > SwarmValue(d.Party) * 11) { far ??= Jumps(f.System); if (far[d.Goal] < least) { best = d.Goal; least = far[d.Goal]; } }
            if (best >= 0 || !attack || !Fights(d, empire) || taken.Contains(d.System) || mine * 10 < SwarmValue(d.Life) * 16) continue; far ??= Jumps(f.System);
            if (Systems[d.System].Lanes.Exists(v => Systems[v].Owner == empire || Systems[v].Lanes.Exists(x => Systems[x].Owner == empire)) && far[d.System] < 99 && Route(empire, f.System, d.System) is not null) return d.System;
        }
        return best;
    }

    /// <summary>Free a besieged system first; else, if it may attack, the nearest enemy system on the border that this fleet can win.</summary>
    public int Target(int empire, Fleet f, HashSet<int> taken, bool mayAttack = true)
    {
        var d = Jumps(f.System); int best = -1; long bestScore = long.MinValue; long mine = FleetValue(f);
        if (SwarmAwake) // everybody goes together, or nobody does
        {
            long navy = 0; foreach (var o in Fleets) if (o.Owner == empire) navy += FleetValue(o);
            foreach (var flock in Swarm.Flocks)
            {
                int s = flock.Target >= 0 && Systems[flock.Target].Owner == empire && d[flock.Target] < 99 ? flock.Target : flock.System; if (Systems[s].Owner != empire || d[s] == 99) continue;
                if (navy < SwarmValue(flock.Life) * 6 / 10) continue; long score = 260 - 40L * d[s]; if (score > bestScore) { best = s; bestScore = score; }
            }
            if (mayAttack && Carries(empire) && d[Swarm.Nest] < 99 && Alliance() is var (have, need) && have >= need && 200 > bestScore) { best = Swarm.Nest; bestScore = 200; }
        }
        for (int s = 0; s < Systems.Count; s++)
        {
            var sys = Systems[s];
            bool defend = sys.SiegeBy >= 0 && (sys.Owner == empire || (Allied(empire, sys.Owner) && AtWar(empire, sys.SiegeBy))), attack = mayAttack && AtWar(empire, sys.Owner) && MayBesiege(s, empire);
            if ((!defend && !attack) || taken.Contains(s) || d[s] == 99) continue;
            if (attack && !sys.Lanes.Exists(v => Systems[v].Owner == empire)) continue; // stay within reach of supply
            long enemy = 0; foreach (var o in Fleets) if (o.System == s && AtWar(empire, o.Owner)) enemy += FleetValue(o);
            if (enemy * 11 > mine * 10) continue;
            long score = (defend ? sys.Owner == empire ? 300 : 100 : 0) - 40L * d[s];
            foreach (int p in sys.Planets) if (Planets[p].Colony >= 0) score += 60 + Colonies[Planets[p].Colony].Population / 500;
            if (attack && GoalOf(empire, sys.Owner) is { } goal && goal.Systems.Contains(s)) score += 300;
            if (attack && Empires[sys.Owner].Work.At == s) score += 400;
            if (attack && Empires[sys.Owner].Work.Anchors.Contains(s)) score += 150;
            if (score > bestScore) { best = s; bestScore = score; }
        }
        return best;
    }
}
