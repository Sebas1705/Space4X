namespace Space4X.Sim;

public sealed partial class World
{
    /// <summary>Advances one day. Movement and combat run daily; the monthly work of colonies is spread over the 30 days of the month.</summary>
    public void Step()
    {
        Day++;
        MoveFleets(); Supply(); Battles(); Swarming(); Dwell(); Sieges(); Projects();
        for (int i = 0; i < Colonies.Count; i++)
        {
            var c = Colonies[i];
            if (c.Owner < 0) continue;
            WorkQueue(c);
            if ((Day + i) % R.DaysPerMonth == 0) Review(c);
        }
        Convene(); if (Day % R.DaysPerMonth == 0) { ShareOut(); Encounters(); Heal(); }
        for (int e = 0; e < Empires.Count; e++) if (Empires[e].Alive && (Day + e) % R.DaysPerMonth == 0) CloseMonth(e);
        for (int e = 0; e < Empires.Count; e++) if (Empires[e] is { Alive: true, Banners.Count: > 0 }) { if ((Day + e) % MusterDays == 0) FillBanners(e); if ((Day + e) % MarchDays == 0) March(e); }
        if (Winner < 0 && Day % R.DaysPerMonth == 0) CheckVictory();
    }

    // ---- fleets --------------------------------------------------------------------------------------------------------------

    private void MoveFleets()
    {
        foreach (var f in Fleets)
        {
            if (!f.Moving) continue;
            if (f.DaysToNext == 0)
            {
                if (!MayEnter(f.Owner, f.Path[0]) && MayEnter(f.Owner, f.System)) { f.Path.Clear(); continue; } // someone claimed it meanwhile
                f.DaysToNext = TravelDays(f, f.System, f.Path[0]);
            }
            if (--f.DaysToNext > 0) continue;
            f.System = f.Path[0]; f.Path.RemoveAt(0);
            // A fleet cannot slip past a waiting enemy.
            foreach (var o in Fleets) if (!o.Moving && o.System == f.System && AtWar(o.Owner, f.Owner)) { f.Path.Clear(); break; }
            if (SwarmAwake && SwarmAt(f.System) > 0) f.Path.Clear();
        }
    }

    public int TravelDays(Fleet f, int from, int to) => Math.Max(1, (Distance(from, to) + Speed(f) - 1) / Speed(f));

    private int Speed(Fleet f)
    {
        int s = int.MaxValue;
        for (int i = 0; i < f.Ships.Length; i++) if (f.Ships[i] > 0) s = Math.Min(s, Content.Ships[i].Speed);
        return Math.Max(1, s * (100 + Bonus(f.Owner, Effect.Speed)) / 100);
    }

    /// <summary>How much fleet size a system can feed for an empire: most at its colonies, some with a partner or next to its border, none deep in foreign space.</summary>
    public int SupplyLimit(int empire, int system)
    {
        int b = R.SystemSupply * (100 + Bonus(empire, Effect.Supply)) / 100;
        var s = Systems[system];
        if (s.Owner == empire) { foreach (int p in s.Planets) if (Planets[p].Colony >= 0) return b * 4; return b * 2; }
        if (Allied(empire, s.Owner) || Carries(empire)) return b;
        foreach (int v in s.Lanes) if (Systems[v].Owner == empire) return b;
        return 0;
    }

    private void Supply()
    {
        for (int i = 0; i < Fleets.Count; i++)
        {
            var f = Fleets[i];
            int here = 0; foreach (var o in Fleets) if (o.Owner == f.Owner && o.System == f.System) here += FleetSize(o);
            int limit = SupplyLimit(f.Owner, f.System);
            if (here > limit) f.Supply = Math.Max(0, f.Supply - (here > 3 * R.CommandWidth ? 2 : 1));
            else if (Systems[f.System].Owner == f.Owner) f.Supply = Math.Min(R.SupplyDays, f.Supply + 10);
            if (f.Supply == 0) for (int s = 0; s < f.Ships.Length; s++) Hurt(f, s, f.Ships[s] * HullOf(f.Owner, s) * R.HungerPerMille / 1000);
            else if (Systems[f.System].Owner == f.Owner && !f.Moving) for (int s = 0; s < f.Ships.Length; s++) f.Damage[s] = Math.Max(0, f.Damage[s] - 100);
        }
        RemoveEmptyFleets();
    }

    private long HullOf(int empire, int ship) => Content.Ships[ship].Hull * (100L + Bonus(empire, Effect.Hull));

    private int Hurt(Fleet f, int ship, long damage)
    {
        if (f.Ships[ship] == 0) { f.Damage[ship] = 0; return 0; }
        long hull = HullOf(f.Owner, ship), total = f.Damage[ship] + damage;
        int lost = (int)Math.Min(f.Ships[ship], total / hull);
        f.Ships[ship] -= lost;
        f.Damage[ship] = f.Ships[ship] == 0 ? 0 : total % hull; return lost;
    }

    private static int[] Row(int[,] of, int row) { var r = new int[of.GetLength(1)]; for (int i = 0; i < r.Length; i++) r[i] = of[row, i]; return r; }

    private void RemoveEmptyFleets() => Fleets.RemoveAll(f => f.Empty);

    // Damage and hull are both kept in hundredths, so the percentages of technology never round away.
    private void Battles()
    {
        List<int>? places = null;
        for (int i = 0; i < Fleets.Count; i++)
        {
            var a = Fleets[i]; if (a.Moving) continue;
            for (int j = i + 1; j < Fleets.Count; j++)
            {
                var b = Fleets[j];
                if (b.Moving || a.System != b.System || !AtWar(a.Owner, b.Owner)) continue;
                places ??= []; if (!places.Contains(a.System)) places.Add(a.System);
            }
        }
        if (places is null) return;
        places.Sort();
        int types = Content.Ships.Length;
        foreach (int place in places)
        {
            int n = Empires.Count;
            var ships = new int[n, types]; var size = new int[n]; var hungry = new int[n];
            foreach (var f in Fleets) if (!f.Moving && f.System == place)
                for (int s = 0; s < types; s++) { ships[f.Owner, s] += f.Ships[s]; size[f.Owner] += f.Ships[s] * Content.Ships[s].Size; if (f.Supply == 0) hungry[f.Owner] += f.Ships[s] * Content.Ships[s].Size; }
            var damage = new long[n, types];
            for (int a = 0; a < n; a++)
            {
                if (size[a] == 0) continue;
                long hull = 0;
                for (int d = 0; d < n; d++) if (AtWar(a, d)) for (int t = 0; t < types; t++) hull += ships[d, t] * HullOf(d, t);
                if (hull == 0) continue;
                long factor = Force(a, place, size[a], hungry[a]);
                for (int s = 0; s < types; s++)
                {
                    if (ships[a, s] == 0) continue;
                    // Only so many ships find room to fire: a bigger pile lasts longer, but it does not hit harder.
                    long fire = (long)ships[a, s] * Content.Ships[s].Attack * factor * Math.Min(size[a], R.CommandWidth) / size[a];
                    for (int d = 0; d < n; d++) if (AtWar(a, d)) for (int t = 0; t < types; t++) if (ships[d, t] > 0)
                        damage[d, t] += fire * (ships[d, t] * HullOf(d, t)) / hull * (Content.Prey[s] == t ? 150 : 100) / 100 * R.FirePercent / 100;
                }
            }
            for (int d = 0; d < n; d++) if (size[d] > 0 && Content.Sheltered(size[d], Row(ships, d)) is > 0 and var cover) for (int t = 0; t < types; t++) damage[d, t] = damage[d, t] * (1000 - cover * R.CoverPercent / 100) / 1000;
            long wrecks = 0;
            for (int d = 0; d < n; d++) for (int t = 0; t < types; t++)
            {
                if (damage[d, t] == 0) continue;
                long left = damage[d, t]; int shipsLeft = ships[d, t];
                foreach (var f in Fleets) if (!f.Moving && f.System == place && f.Owner == d && f.Ships[t] > 0)
                {
                    long part = left * f.Ships[t] / shipsLeft; left -= part; shipsLeft -= f.Ships[t];
                    int dead = Hurt(f, t, part); wrecks += (long)dead * Content.Ships[t].Cost; if (dead > 0) { Systems[place].Wrecks += dead; Systems[place].WreckDay = Day; }
                }
            }
            for (int a = 0; a < n; a++) if (size[a] > 0) Salvage(a, wrecks);
            Scar(place, R.ScarBattle);
            if (Day % 10 == 0) Events.Add(new(Day, EventKind.Battle, -1, place));
        }
        RemoveEmptyFleets();
    }

    /// <summary>What an empire makes of its attack today, in hundredths: technology, luck, hunger, pay and the ground it fights on.</summary>
    private long Force(int a, int place, int size, int hungry)
    {
        int luck = Rng.Range(Seed, Rng.Flow.Battle, place * 64L + a, Day, 80, 120);
        return (100L + Bonus(a, Effect.Attack) + (Systems[place].Owner == a ? 0 : Bonus(a, Effect.Raid))) * luck / 100 * (200 * size - 100 * hungry) / (200 * size) * Paid(a) / 100 * (Systems[place].Owner == a ? R.DefenderPercent * (100 + Bonus(a, Effect.Bastion)) / 100 : 100) / 100;
    }

    /// <summary>Percent of strength and output left when the empire cannot pay its power bill.</summary>
    private int Paid(int empire) => Empires[empire].Stock[(int)Res.Power] == 0 ? 75 : 100;

    public long SiegeNeeded(int system)
    {
        long need = R.SiegeBase;
        foreach (int p in Systems[system].Planets) if (Planets[p].Colony >= 0) need += Colonies[Planets[p].Colony].Population / 5;
        return Systems[system].Owner is >= 0 and var o ? need * (100 + Bonus(o, Effect.Bastion)) / 100 : need;
    }

    private void Sieges()
    {
        for (int i = 0; i < Systems.Count; i++)
        {
            var s = Systems[i];
            if (s.Owner < 0) continue;
            int by = -1; bool defended = false;
            foreach (var f in Fleets) if (!f.Moving && f.System == i)
            {
                if (f.Owner == s.Owner || (Allied(f.Owner, s.Owner) && s.SiegeBy >= 0 && AtWar(f.Owner, s.SiegeBy))) defended = true;
                else if (AtWar(f.Owner, s.Owner) && (by < 0 || f.Owner < by) && MayBesiege(i, f.Owner)) by = f.Owner;
            }
            if (by < 0 || defended) { if (s.Siege > 0) { s.Siege = Math.Max(0, s.Siege - 50); if (s.Siege == 0) s.SiegeBy = -1; } continue; }
            if (s.SiegeBy != by) { s.SiegeBy = by; s.Siege = 0; }
            long fire = 0; int size = 0;
            foreach (var f in Fleets) if (!f.Moving && f.System == i && f.Owner == by) { size += FleetSize(f); for (int t = 0; t < f.Ships.Length; t++) fire += f.Ships[t] * Content.Ships[t].Siege; }
            s.Siege += Math.Max(1, fire * Math.Min(size, R.CommandWidth) / size);
            if (s.Siege >= SiegeNeeded(i)) Take(i, by);
        }
    }

    /// <summary>A system and the people on it change hands, by force or at the table.</summary>
    private void Pass(int system, int by)
    {
        var s = Systems[system]; int old = s.Owner; s.From = old; s.Fell = Day; s.Signed = 0;
        s.Owner = by; s.Siege = 0; s.SiegeBy = -1; Empires[by].Surveyed[system] = true;
        foreach (int p in s.Planets) if (Planets[p].Colony >= 0)
        {
            var c = Colonies[Planets[p].Colony];
            c.Owner = by; c.Queue.Clear(); c.Policy = (int)Policy.Direct; c.Budget = 0; c.Funds = 0; c.LastReason = 0; c.LastBuilt = -1;
            foreach (var g in c.Pops.ToArray()) if (g.Leaning == (int)Leaning.Loyal && !OneMind(by, g)) Shift(c, g, Leaning.Autonomist, g.Amount * (100 - Bonus(by, Effect.Welcome)) / 200);
        }
        LoseWork(system, old, by);
    }

    private void Take(int system, int by)
    {
        int old = Systems[system].Owner; Pass(system, by); Scar(system, R.ScarTaken);
        Events.Add(new(Day, EventKind.SystemTaken, by, system, old)); Stir(by, Deed.Conquest); Think(old, by, -R.LossRegard); if (old >= 0) Stir(old, Deed.Loss);
        Mourn(old); Loot(by, system); CheckAlive(old); if (Empires[old].Alive) { Tally(by, old); CheckGoal(by, old); }
    }

    private void CheckAlive(int empire)
    {
        var e = Empires[empire];
        if (Colonies[e.Capital].Owner == empire) return;
        int best = -1;
        for (int i = 0; i < Colonies.Count; i++) if (Colonies[i].Owner == empire && (best < 0 || Colonies[i].Population > Colonies[best].Population)) best = i;
        if (best >= 0) { e.Capital = best; _fromCapital[empire] = Jumps(SystemOf(best)); return; }
        foreach (var d in Dwellers) if (d.Friend == empire) d.Friend = -1;
        e.Alive = false; e.Projects.Clear(); e.Finds.Clear(); e.Tales.Clear(); e.Regions.Clear(); e.Banners.Clear(); e.People.Clear(); e.Hopefuls.Clear(); e.Quarrel = new(); e.Bargains.Clear(); e.Vote = 0; e.Pledged = false; e.Research = -1; e.Reign = 0; DropWork(empire);
        foreach (var s in Systems) if (s.Owner == empire) { s.Owner = -1; s.Siege = 0; s.SiegeBy = -1; }
        Fleets.RemoveAll(f => f.Owner == empire);
        for (int o = 0; o < Empires.Count; o++) { if (e.AtWar[o]) SetWar(empire, o, false); if (e.Pact[o] > 0) SetPact(empire, o, false); Empires[o].PactOffer[empire] = 0; }
        Events.Add(new(Day, EventKind.EmpireFell, empire, -1));
    }

    // ---- projects and construction -------------------------------------------------------------------------------------------

    private void Projects()
    {
        for (int id = 0; id < Empires.Count; id++)
        {
            var e = Empires[id];
            for (int i = 0; i < e.Projects.Count; i++)
            {
                var p = e.Projects[i];
                if (--p.DaysLeft > 0) continue;
                e.Projects.RemoveAt(i--);
                switch ((ProjectKind)p.Kind)
                {
                    case ProjectKind.Survey:
                        e.Surveyed[p.Target] = true;
                        Events.Add(new(Day, EventKind.Surveyed, id, p.Target)); if (DwellerAt(p.Target) is >= 0 and var who && Dwellers[who].Stage == (int)Dwelling.Free) Events.Add(new(Day, EventKind.DwellerMet, id, who)); LookAround(id, p.Target);
                        break;
                    case ProjectKind.Study:
                        if (FindAt(id, p.Target) is { } find) { find.Open = true; find.Until = Day + R.FindDays; Events.Add(new(Day, EventKind.Found, id, p.Target, find.Def)); }
                        break;
                    case ProjectKind.Teach: Taught(id, p.Target); break;
                    case ProjectKind.Listen: Listened(id, p.Target); break;
                    case ProjectKind.Claim:
                        if (Systems[p.Target].Owner >= 0 || Inhabited(id, p.Target) || (SwarmUp && p.Target == Swarm.Nest)) { e.Stock[(int)Res.Ore] += R.ClaimCost; break; } // someone was faster
                        Systems[p.Target].Owner = id; Events.Add(new(Day, EventKind.Claimed, id, p.Target)); Stir(id, Deed.Claim);
                        break;
                    case ProjectKind.Colonize:
                        if (!Settle(id, p.Target)) e.Stock[(int)Res.Ore] += ColonizeCost(id);
                        break;
                }
            }
        }
    }

    private bool Settle(int empire, int planet)
    {
        var p = Planets[planet];
        if (Systems[p.System].Owner != empire || p.Colony >= 0) return false;
        if (Settlers(empire, p.Habitability) is not { } g) return false;
        long people = Math.Min(g.Amount - 1, R.ColonyPops * (100L + 2 * Bonus(empire, Effect.Settle)) / 100); g.Amount -= people;
        p.Colony = Colonies.Count;
        var facilities = new int[Content.Facilities.Length]; facilities[Content.FacilityFor[(int)(EatsOre(g.Species) ? Res.Ore : Res.Food)]] = 1;
        Colonies.Add(new Colony { Planet = planet, Owner = empire, Facilities = facilities, Pops = [new PopGroup { Species = g.Species, Leaning = g.Leaning, Amount = people }] });
        Events.Add(new(Day, EventKind.Colonized, empire, planet)); Stir(empire, Deed.Colony);
        return true;
    }

    private void WorkQueue(Colony c)
    {
        if (c.Queue.Count == 0 || --c.Queue[0].DaysLeft > 0) return;
        var o = c.Queue[0]; c.Queue.RemoveAt(0);
        if (!o.Ship) { c.Facilities[o.Def]++; return; }
        Deliver(c.Owner, Planets[c.Planet].System, o.Def, o.Banner);
    }

    // ---- the monthly review of a colony --------------------------------------------------------------------------------------

    private static void Gain(Empire e, Res r, long amount)
    {
        long before = e.Stock[(int)r];
        e.Stock[(int)r] = Math.Max(0, before + amount); // a debt is not carried over: its penalty is the shortage itself
        e.Accumulating[(int)r] += amount;
    }

    private void Review(Colony c)
    {
        var e = Empires[c.Owner]; var planet = Planets[c.Planet];
        long people = c.Population;

        // Work. With too few people every kind of facility gets its share; inside that share the best suited group goes first.
        int kinds = Content.Facilities.Length;
        Span<long> open = stackalloc long[kinds]; long jobs = 0;
        for (int f = 0; f < kinds; f++) { open[f] = JobsAt(c, f); jobs += open[f]; }
        if (people < jobs) for (int f = 0; f < kinds; f++) open[f] = open[f] * people / jobs;
        Span<long> free = stackalloc long[c.Pops.Count];
        for (int g = 0; g < free.Length; g++) free[g] = c.Pops[g].Amount;
        Array.Clear(c.LastOutput);
        while (true)
        {
            int bg = -1, bf = -1, score = -1;
            for (int g = 0; g < free.Length; g++) if (free[g] > 0) for (int f = 0; f < kinds; f++)
                if (open[f] > 0 && Content.Species[c.Pops[g].Species].Percent(Content.Facilities[f].Output) is var s && s > score) { bg = g; bf = f; score = s; }
            if (bg < 0) break;
            long workers = Math.Min(free[bg], open[bf]); free[bg] -= workers; open[bf] -= workers;
            var def = Content.Facilities[bf]; int res = (int)def.Output;
            c.LastOutput[res] += workers * def.PerWorker / 1000 * score / 100 * planet.Richness[res] / 100
                * (100 + Bonus(c.Owner, (Effect)res)) / 100 * (50 + c.Stability / 2) / 100 * Paid(c.Owner) / 100;
        }
        long wild = Foresters(c); if (Yield(c) is not 100 and var yield) for (int r = 0; r < c.LastOutput.Length; r++) c.LastOutput[r] = c.LastOutput[r] * yield / 100;
        if (Homely(c) is not 100 and var homely) for (int r = 0; r < c.LastOutput.Length; r++) c.LastOutput[r] = c.LastOutput[r] * homely / 100;
        Forage(c, wild);
        int dim = Systems[planet.System].Dim, lit = (1000 - dim * R.SwarmDark / 100) * (e.Glow == (int)Glow.Veiled ? 100 - R.VeilCost : 100) / 100;
        if (lit < 1000) for (int r = 0; r < c.LastOutput.Length; r++) c.LastOutput[r] = c.LastOutput[r] * lit / 1000;
        if (ScarCost(planet.System) is > 0 and var ruins) for (int r = 0; r < c.LastOutput.Length; r++) c.LastOutput[r] = c.LastOutput[r] * (100 - ruins) / 100;
        c.Unemployed = Math.Max(0, people - jobs - wild);
        int kept = KeptAt(planet.System); // what a region keeps for itself
        for (int r = 0; r < c.LastOutput.Length; r++) Gain(e, (Res)r, c.LastOutput[r] * (100 - kept) / 100);

        Gain(e, Res.Ore, R.ColonyBaseOre); // surface gathering: an empire without mines can always save for its first one

        // Bills.
        long upkeep = 0; for (int f = 0; f < kinds; f++) upkeep += (long)c.Facilities[f] * Content.Facilities[f].Upkeep;
        Gain(e, Res.Power, -upkeep);
        var (food, ore) = Meals(c); Gain(e, Res.Food, -food); if (ore > 0) Gain(e, Res.Ore, -ore);
        bool noFood = food > 0 && e.Stock[(int)Res.Food] == 0, noOre = ore > 0 && e.Stock[(int)Res.Ore] == 0, starving = noFood || noOre;

        // People.
        long room = Housing(c); long all = 0;
        foreach (var g in c.Pops) all += g.Amount;
        foreach (var g in c.Pops)
        {
            if ((EatsOre(g.Species) ? noOre : noFood) || dim >= Dark) { if (all > 500) g.Amount -= g.Amount / 100; continue; }
            if (all >= room) { if (all > room + room / 20) g.Amount -= g.Amount / 200; continue; }
            g.Amount += g.Amount * R.GrowthPerMille / 1000 * Content.Species[g.Species].Growth / 100 * (100 + Bonus(c.Owner, Effect.Growth)) / 100 * (room - all) / room;
        }

        // Mood: distance and autonomists lower stability; low stability makes more autonomists.
        long rebels = 0, total = 0; foreach (var g in c.Pops) { total += g.Amount; if (g.Leaning == (int)Leaning.Autonomist) rebels += g.Amount; }
        int mood = 100 - (int)(rebels * 50 / total) * (100 - Bonus(c.Owner, Effect.Welcome)) / 100 - Math.Min(40, 3 * JumpsFromCapital(c.Owner, planet.System)) * (100 - Bonus(c.Owner, Effect.Reach)) / 100 + Bonus(c.Owner, Effect.Stability) - (starving ? 25 : 0) - dim / 50 - (int)(c.Unemployed * 20 / total);
        c.Stability = Math.Clamp(mood, 10, 100);
        for (int i = 0, n = c.Pops.Count; i < n; i++)
        {
            var g = c.Pops[i];
            if (c.Stability < 50 && g.Leaning == (int)Leaning.Loyal && !OneMind(c.Owner, g)) Shift(c, g, Leaning.Autonomist, g.Amount / 100);
            else if (c.Stability > 65 && g.Leaning == (int)Leaning.Autonomist) Shift(c, g, Leaning.Loyal, Math.Max(g.Amount / 100, Math.Min(10, g.Amount)));
        }
        c.Pops.RemoveAll(g => g.Amount == 0);

        if (c.Policy != (int)Policy.Direct) Govern(c, e);
    }

    /// <summary>Moves people between leanings. There is at most one group for each species and leaning, so the number of groups stays small.</summary>
    private static void Shift(Colony c, PopGroup from, Leaning to, long amount)
    {
        if (amount <= 0) return;
        PopGroup? target = null;
        foreach (var g in c.Pops) if (g.Species == from.Species && g.Leaning == (int)to) target = g;
        if (target is null) c.Pops.Add(target = new PopGroup { Species = from.Species, Leaning = (int)to });
        from.Amount -= amount; target.Amount += amount;
    }

    // ---- governors -----------------------------------------------------------------------------------------------------------

    private static readonly int[][] PolicyWeights = [[1, 1, 1, 1], [2, 2, 5, 1], [3, 5, 2, 1], [3, 2, 2, 5]]; // by policy; power, ore, food, insight

    private void Govern(Colony c, Empire e)
    {
        c.LastBuilt = -1;
        long most = 0; for (int f = 0; f < Content.Facilities.Length; f++) most = Math.Max(most, FacilityCost(c.Owner, f));
        long grant = Math.Min(Math.Min(c.Budget, Math.Max(0, 2 * most - c.Funds)), e.Stock[(int)Res.Ore]);
        e.Stock[(int)Res.Ore] -= grant; c.Funds += grant;
        if (FreeSites(c) <= 0) { c.LastReason = (int)GovernorReason.Full; return; }
        if (LeaveWild(c)) { c.LastReason = (int)GovernorReason.Wild; return; }
        foreach (var o in c.Queue) if (!o.Ship) { c.LastReason = (int)GovernorReason.Busy; return; }
        long jobs = 0; for (int f = 0; f < c.Facilities.Length; f++) jobs += JobsAt(c, f);
        if (c.Population < jobs) { c.LastReason = (int)GovernorReason.NoWorkers; return; }
        var (res, reason) = Wanted(c.Owner, PolicyWeights[c.Policy], c);
        int def = Content.FacilityFor[(int)res];
        long cost = FacilityCost(c.Owner, def); if (c.Funds < cost) { c.LastReason = (int)GovernorReason.NoBudget; return; }
        c.Funds -= cost; Enqueue(c, ship: false, def);
        c.LastBuilt = def; c.LastReason = (int)reason;
    }

    /// <summary>
    /// What a colony should build next: first whatever the empire is running out of, then the resource furthest below its weight, scaled by local richness.
    /// Governors and bots share this rule; a player's own choice can be better.
    /// </summary>
    public (Res Resource, GovernorReason Reason) Wanted(int empire, int[] weights, Colony c)
    {
        var e = Empires[empire];
        int eaters = FoodEaters(empire);
        foreach (Res r in (ReadOnlySpan<Res>)(eaters < 100 ? [Res.Ore, Res.Food, Res.Power] : [Res.Food, Res.Power]))
            if ((r != Res.Food || eaters > 0) && e.Income[(int)r] < 0 && e.Stock[(int)r] < -e.Income[(int)r] * 36 && !Coming(empire, r)) return (r, GovernorReason.Shortage);
        if (e.Stock[(int)Res.Ore] < Content.Facilities[Content.FacilityFor[(int)Res.Ore]].Cost && !HasMine(empire) && !Coming(empire, Res.Ore)) return (Res.Ore, GovernorReason.Shortage);
        long plenty = Storage(empire) / 2;
        int best = 0; long bestScore = -1;
        for (int r = 0; r < 4; r++)
        {
            int weight = r == (int)Res.Food ? weights[r] * eaters : r == (int)Res.Ore ? weights[r] * 100 + weights[(int)Res.Food] * (100 - eaters) / 2 : weights[r] * 100;
            long score = 10_000L * weight * Planets[c.Planet].Richness[r] / 100 / (1 + 2 * Already(empire, c, r)) * Suits(c, Content.FacilityFor[r]) / 1000;
            if (e.Stock[r] > plenty && e.Income[r] >= 0) score /= 4; // there is plenty already
            if (score > bestScore) { best = r; bestScore = score; }
        }
        return ((Res)best, GovernorReason.Priority);
    }

    /// <summary>What there is already of a kind: here, or on average in the empire for a desert, which wants only one kind.</summary>
    private int Already(int empire, Colony c, int r)
    {
        int f = Content.FacilityFor[r]; if (Planets[c.Planet].Ground != (int)Ground.Desert) return c.Facilities[f];
        int all = 0, colonies = 0; foreach (var o in Colonies) if (o.Owner == empire) { all += o.Facilities[f]; colonies++; } return all / colonies;
    }

    private bool HasMine(int empire)
    {
        int mine = Content.FacilityFor[(int)Res.Ore];
        foreach (var c in Colonies) if (c.Owner == empire && c.Facilities[mine] > 0) return true;
        return false;
    }

    /// <summary>True when enough facilities for a resource are under construction to end the shortage, so that not every colony reacts to it.</summary>
    private bool Coming(int empire, Res r)
    {
        int def = Content.FacilityFor[(int)r]; long soon = 0;
        foreach (var c in Colonies) if (c.Owner == empire) foreach (var o in c.Queue) if (!o.Ship && o.Def == def) soon += (long)Content.Facilities[def].Jobs * Content.Facilities[def].PerWorker / 1000;
        return soon > 0 && soon >= -Empires[empire].Income[(int)r];
    }

    // ---- the monthly accounts of an empire -----------------------------------------------------------------------------------

    private void CloseMonth(int id)
    {
        var e = Empires[id];
        Gain(e, Res.Power, -Bill(id));
        if (e.Stock[(int)Res.Power] == 0) // crews that are not paid leave, one ship a month
            foreach (var f in Fleets) if (f.Owner == id) { for (int t = 0; t < f.Ships.Length; t++) if (f.Ships[t] > 0) { if (--f.Ships[t] == 0) f.Damage[t] = 0; break; } break; }
        RemoveEmptyFleets();

        bool work = e.Research == WorkResearch;
        if (e.Research >= 0 && !(work && Halted(id) != Halt.None))
        {
            e.Progress += work ? e.Stock[(int)Res.Insight] * WorkPace(id) / 100 : e.Stock[(int)Res.Insight]; e.Stock[(int)Res.Insight] = 0;
            long cost = TechCost(id, e.Research);
            if (work && e.Progress >= cost) { e.Progress -= cost; e.Research = -1; CompleteStage(id); }
            else if (!work && e.Progress >= cost) { e.Progress -= cost; e.Techs[e.Research]++; Events.Add(new(Day, EventKind.TechDone, id, e.Research, e.Techs[e.Research])); e.Research = -1; }
        }
        HoldOpen(id);
        for (int o = 0; o < Empires.Count; o++) if (e.AtWar[o] && Day - e.Since[o] >= R.MaxWarDays) MakePeace(id, o);
        PayTribute(id); Exchange(id); Harvest(id); foreach (var r in (ReadOnlySpan<Res>)[Res.Power, Res.Ore]) if (Interest(id, r) is var earned and > 0) Gain(e, r, earned); if (CrewOre(id) is var crews and > 0) Gain(e, Res.Ore, crews); Listen(id); HearRegions(id); Forget(id); Lapse(id); Govern(id);
        long room = Storage(id); for (int r = 0; r < 4; r++) e.Stock[r] = Math.Min(e.Stock[r], room);
        Array.Copy(e.Accumulating, e.Income, 4); Array.Clear(e.Accumulating);
    }
}
