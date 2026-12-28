namespace Space4X.Sim;

public enum EventKind { Surveyed, Claimed, Colonized, TechDone, WarDeclared, PeaceSigned, Battle, SystemTaken, EmpireFell, Victory, Signal, Found, Decided, PactOffered, PactSigned, PactEnded, Joined, WorkBegun, WorkStage, WorkLost,
    RegionAsked, RegionWarned, RegionAnswered, PromiseKept, PromiseBroken, Seceded,
    SwarmStirred, SwarmWoke, StarDark, FlockSlain, SwarmEnded, GlowChanged,
    SeatOpen, PersonGrew, PersonLeft, Quarrelled,
    Reformed,
    BargainOffered, BargainStruck, BargainRefused, SystemCeded, MootOpened, ChairTaken, MotionMoved, MotionPassed, MotionFailed, LawEnded, MootClosed, Met,
    DwellerMet, FolkFriend, FolkJoined, FolkTaken, Defied, RaidSent, Raided, RaidBeaten, RaidSold, LairBroken, GuardianHeard, GuardianBroken,
    AnchorSet, AnchorLost, LeaveAsked, LeaveGiven, LeaveRefused, WayOpening, CrownTaken, CrownLost,
    TreatySigned, TreatyBroken }
/// <summary>Something worth telling the player. Of the inhabitants, A is always which of them. FolkFriend: B the friend before. RaidSent: Empire is who will be robbed and B where. Raided: B thousands taken. RaidBeaten: B where. RaidSold: Empire has hired them and B was the prey. GuardianHeard: B lessons so far. Met: A the other empire, B the system where they meet. Signal and Found: A system, B find. Decided: A system, B find x 100 + answer x 2, and 1 more when it went wrong. TechDone: A the technology, B its new level. Joined: A the attacker, B the partner it helps. Work…: A the system, B the stage or the conqueror. Victory: B the way. AnchorSet: A the system, B how many. AnchorLost: A the system, B who took it. LeaveAsked and WayOpening: A the system of the ring. LeaveGiven and LeaveRefused: A who builds, B the system of the ring. Region… and Promise…: A the seat, B the demand; RegionAnswered: B demand x 100 + answer. Seceded: the new empire, A its seat, B the empire it left. Bargain…: who offers, A to whom; BargainRefused: who refuses, A whose offer. SystemCeded: who gives it, A the system, B to whom. Motion… and LawEnded: the chair, A the motion, B its target. Events are not part of the state: they never influence the simulation.</summary>
public readonly record struct WorldEvent(int Day, EventKind Kind, int Empire, int A, int B = -1);

/// <summary>
/// The whole game state and the rules that advance it one day at a time. Only <see cref="Submit"/> and <see cref="Step"/> change it, in a fixed order
/// and with integers only, so the same setup and the same commands always give the same world.
/// </summary>
public sealed partial class World
{
    public Content Content { get; }
    public ulong Seed;
    public int Day, NextFleet = 1, Winner = -1, WonBy;
    public readonly List<StarSystem> Systems = [];
    public readonly List<Planet> Planets = [];
    public readonly List<Colony> Colonies = [];
    public readonly List<Empire> Empires = [];
    public readonly List<Fleet> Fleets = [];

    /// <summary>Accepted commands with their day since this object was created; not part of the state.</summary>
    public readonly List<(int Day, Command Command)> Log = [];
    public readonly List<WorldEvent> Events = [];

    private RulesDef R => Content.Rules;
    private int[][] _fromCapital = []; // derived: jumps from each capital

    private World(Content content) => Content = content;

    public World(Content content, Setup setup) : this(content)
    {
        if (setup.Empires is < 1 or > 16) throw new ArgumentException("Between 1 and 16 empires.");
        if (setup.Systems < setup.Empires * 4 || setup.Systems > 2000) throw new ArgumentException("At least 4 systems per empire and at most 2000.");
        if (setup.FirstState < 0 || setup.FirstState >= content.States.Length) throw new ArgumentException("Unknown state.");
        if (setup.FirstSpecies < 0) throw new ArgumentException("Unknown species.");
        if (setup.FirstPast < Setup.NoPasts || setup.FirstPast >= content.Pasts.Length) throw new ArgumentException("Unknown past.");
        Seed = setup.Seed;
        Galaxy.Generate(this, setup);
        RebuildDerived();
    }

    // ---- state ---------------------------------------------------------------------------------------------------------------

    private void Sync(Archive a)
    {
        a.Sync(ref Seed); a.Sync(ref Day); a.Sync(ref NextFleet); a.Sync(ref Winner); a.Sync(ref WonBy);
        a.Sync(Systems); a.Sync(Planets); a.Sync(Colonies); a.Sync(Empires); a.Sync(Fleets); Swarm.Sync(a); Moot.Sync(a); a.Sync(Dwellers); a.Sync(Treaties);
    }

    public byte[] StateBytes()
    {
        using var m = new MemoryStream();
        using (var w = new BinaryWriter(m)) Sync(new Archive(w));
        return m.ToArray();
    }

    public ulong Checksum() => IntMath.Hash(StateBytes());

    internal static World FromState(Content content, byte[] state)
    {
        var w = new World(content);
        using var r = new BinaryReader(new MemoryStream(state));
        w.Sync(new Archive(r));
        w.RebuildDerived();
        return w;
    }

    /// <summary>Plays recorded commands again on a new world. A refused command means that the rules or the content changed.</summary>
    public static World Replay(Content content, Setup setup, IEnumerable<(int Day, Command Command)> log, int untilDay)
    {
        var w = new World(content, setup);
        foreach (var (day, command) in log)
        {
            while (w.Day < day) w.Step();
            var refusal = w.Submit(command);
            if (refusal != Refusal.None) throw new InvalidOperationException($"Replay diverged on day {day}: {command} was refused ({refusal}).");
        }
        while (w.Day < untilDay) w.Step();
        return w;
    }

    private void RebuildDerived() => _fromCapital = Empires.Select(e => e.Alive ? Jumps(SystemOf(e.Capital)) : []).ToArray();

    internal void FoundEmpire(int id, int system, int count, int species, int state)
    {
        var home = Systems[system];
        var planet = new Planet { System = system, Size = 18, Habitability = 100, Richness = [100, 100, 100, 100] };
        // No two starts ask for the same opening: every home world is rich in one thing and poor in another.
        int rich = Rng.Range(Seed, Rng.Flow.Home, id, 1, 0, 3); planet.Richness[rich] += 40; planet.Richness[(rich + Rng.Range(Seed, Rng.Flow.Home, id, 2, 1, 3)) % 4] -= 20;
        home.Owner = id; home.Planets.Insert(0, Planets.Count);
        Planets.Add(planet);
        planet.Colony = Colonies.Count;
        var facilities = new int[Content.Facilities.Length];
        foreach (Res r in Enum.GetValues<Res>()) facilities[Content.FacilityFor[(int)r]] = r == Res.Insight ? 1 : 2;
        if (EatsOre(species)) { facilities[Content.FacilityFor[(int)Res.Food]] = 0; facilities[Content.FacilityFor[(int)Res.Ore]] += 2; }
        Colonies.Add(new Colony { Planet = Planets.Count - 1, Owner = id, Facilities = facilities, Pops = [new PopGroup { Species = species, Amount = R.StartPops }] });
        var e = new Empire
        {
            Species = species, State = state, Capital = Colonies.Count - 1, Techs = new int[Content.Techs.Length], Surveyed = new bool[Systems.Count],
            Seen = new bool[Content.Finds.Length], Met = new bool[count], AtWar = new bool[count], PeaceOffer = new int[count], Pact = new int[count], PactOffer = new int[count], Stake = new int[count], Lost = new int[count], Helping = new int[count], Since = Enumerable.Repeat(-R.TruceDays, count).ToArray(), Regard = new int[count],
        };
        e.Stock[(int)Res.Power] = R.StartPower; e.Stock[(int)Res.Ore] = R.StartOre; if (EatsOre(species)) e.Stock[(int)Res.Ore] += R.StartFood / 2; else e.Stock[(int)Res.Food] = R.StartFood;
        e.Surveyed[system] = true;
        foreach (int next in home.Lanes) e.Surveyed[next] = true;
        Empires.Add(e);
    }

    // ---- questions -----------------------------------------------------------------------------------------------------------

    public int SystemOf(int colony) => Planets[Colonies[colony].Planet].System;
    public bool AtWar(int a, int b) => a >= 0 && b >= 0 && a != b && Empires[a].AtWar[b];
    public int JumpsFromCapital(int empire, int system) => _fromCapital[empire].Length == 0 ? 99 : _fromCapital[empire][system];

    public int Bonus(int empire, Effect effect)
    {
        int sum = 0; var levels = Empires[empire].Techs;
        for (int i = 0; i < levels.Length; i++) if (levels[i] > 0 && Content.Techs[i].Effect == effect) sum += levels[i] * Content.Techs[i].Percent;
        foreach (var b in Empires[empire].Boons) if (b.Effect == (int)effect && (b.Until == 0 || b.Until > Day)) sum += b.Percent;
        if (effect == Effect.Insight) { foreach (var r in Empires[empire].Regions) sum -= r.Council; sum += LeaveBonus(empire); }
        return sum + PeopleBonus(empire, effect) + StateBonus(empire, effect) + LawBonus(empire, effect) + DwellerBonus(empire, effect) + PastBonus(empire, effect);
    }

    /// <summary>Insight for the next level of a technology, or for the one after <paramref name="level"/>.</summary>
    public long TechCost(int empire, int tech, int level = -1)
    {
        if (tech == WorkResearch) return WorkInsight(empire);
        long cost = (long)Content.Techs[tech].Cost * Steep(level < 0 ? Empires[empire].Techs[tech] : level) / 10 * (100 + R.TechCostPerColonyPercent * Burden(empire)) / 100;
        if (Practised(empire, Content.Techs[tech].Practice)) cost = cost * (100 - R.PracticePercent) / 100;
        return Known(empire, tech) && Bonus(empire, Effect.Borrow) is var b and > 0 ? cost * (100 - b) / 100 : cost;
    }

    /// <summary>The last level of a technology is work for a generation: there is something to learn until the end begins.</summary>
    private int Steep(int level) => level >= 2 ? R.TechLast : 1 + level;

    /// <summary>The most an empire can keep of each resource. What does not fit is lost, so hoarding is never a plan.</summary>
    public long Storage(int empire) { long n = R.StorageBase; foreach (var c in Colonies) if (c.Owner == empire) n += R.StoragePerColony; return n; }

    public bool CanResearch(int empire, int tech) => tech == WorkResearch ? Empires[empire].Work is { Paid: true, Stage: < (int)WorkPart.Opening } : Empires[empire].Techs[tech] < Content.Techs[tech].Levels
        && (Content.SchoolOf[tech] is >= 0 and var s ? Empires[empire].Techs[s] >= R.SchoolLevel && Empires[empire].Techs[Content.Rival[tech]] == 0 : true) && Content.TechRequires[tech].All(r => Empires[empire].Techs[r] > 0);

    public long Housing(Colony c) => Planets[c.Planet].Size * 2000L * Planets[c.Planet].Habitability / 100 * (100 + Bonus(c.Owner, Effect.Housing)) / 100 * Roomy(c) / 100;

    public int FleetSize(Fleet f) { int n = 0; for (int i = 0; i < f.Ships.Length; i++) n += f.Ships[i] * Content.Ships[i].Size; return n; }
    /// <summary>Cost of the ships in ore: a simple measure of strength.</summary>
    public long FleetValue(Fleet f) { long n = 0; for (int i = 0; i < f.Ships.Length; i++) n += (long)f.Ships[i] * Content.Ships[i].Cost; return n; }

    public int[] Jumps(int from)
    {
        var d = new int[Systems.Count]; Array.Fill(d, 99);
        var q = new Queue<int>(); d[from] = 0; q.Enqueue(from);
        while (q.TryDequeue(out int u)) foreach (int v in Systems[u].Lanes) if (d[v] == 99) { d[v] = d[u] + 1; q.Enqueue(v); }
        return d;
    }

    /// <summary>Borders are closed in peace: a fleet may enter free space, its own systems and those of a partner or an enemy.</summary>
    public bool MayEnter(int empire, int system) { int o = Systems[system].Owner; return o < 0 || o == empire || AtWar(empire, o) || Allied(empire, o) || Carries(empire) || InForce(Motion.OpenRoads); }

    /// <summary>Shortest way by distance, without the start; null when there is none.</summary>
    public List<int>? Route(int empire, int from, int to)
    {
        if (from == to) return [];
        bool trapped = !MayEnter(empire, from); // a fleet caught behind a border by a peace may always leave
        var dist = new long[Systems.Count]; var prev = new int[Systems.Count]; Array.Fill(dist, long.MaxValue); Array.Fill(prev, -1);
        var q = new PriorityQueue<int, (long, int)>(); dist[from] = 0; q.Enqueue(from, (0, from));
        while (q.TryDequeue(out int u, out var key))
        {
            if (key.Item1 > dist[u]) continue;
            if (u == to) break;
            foreach (int v in Systems[u].Lanes)
            {
                if ((!trapped && !MayEnter(empire, v)) || (SwarmAwake && v == Swarm.Nest && v != to)) continue; // nobody passes the nest
                long d = dist[u] + Distance(u, v);
                if (d < dist[v]) { dist[v] = d; prev[v] = u; q.Enqueue(v, (d, v)); }
            }
        }
        if (prev[to] < 0) return null;
        var path = new List<int>(); for (int v = to; v != from; v = prev[v]) path.Add(v);
        path.Reverse(); return path;
    }

    public int Distance(int a, int b) { long dx = Systems[a].X - Systems[b].X, dy = Systems[a].Y - Systems[b].Y; return Math.Max(1, IntMath.Sqrt(dx * dx + dy * dy)); }

    /// <summary>Broken rules of the state itself; empty in a healthy world. For tests and long bot runs.</summary>
    public List<string> Problems()
    {
        var p = new List<string>();
        for (int i = 0; i < Empires.Count; i++)
        {
            var e = Empires[i];
            if (e.Stock.Any(s => s < 0)) p.Add($"empire {i} has a negative stock");
            if (e.Alive && Colonies[e.Capital].Owner != i) p.Add($"empire {i} does not own its capital");
            if (!e.Alive && (Systems.Any(s => s.Owner == i) || Fleets.Any(f => f.Owner == i))) p.Add($"fallen empire {i} still owns something");
            if (Loose(e) > MaxFinds || e.Tales.Count(t => t.Next >= 0 && !OfPast(t.Story)) > R.StoriesAtOnce || e.Tales.Select(t => t.Story).Distinct().Count() < e.Tales.Count || e.Finds.Select(f => f.System).Distinct().Count() < e.Finds.Count) p.Add($"empire {i} has too many finds");
            for (int t = 0; t < e.Techs.Length; t++) if (e.Techs[t] > 0 && Content.Rival[t] is >= 0 and var r && e.Techs[r] > 0) p.Add($"empire {i} follows two rival schools");
            if (e.Work.At >= 0 && Systems[e.Work.At].Owner != i) p.Add($"empire {i} builds in a system of another");
            if (e.Research == WorkResearch && !e.Work.Paid) p.Add($"empire {i} works on nothing");
            if (e.Work.Anchors.Exists(s => Systems[s].Owner != i) || e.Work.Anchors.Distinct().Count() < e.Work.Anchors.Count || e.Work.Anchors.Count > R.WorkAnchors || e.Work.Stage > R.WorkStages || e.Work.For.Intersect(e.Work.Against).Any() || (e.Work.At < 0 && e.Work.Stage > 0)) p.Add($"empire {i} has an impossible Threshold: at {e.Work.At} stage {e.Work.Stage} anchors {string.Join(",", e.Work.Anchors.Select(s => $"{s}/{Systems[s].Owner}"))} for {string.Join(",", e.Work.For)} against {string.Join(",", e.Work.Against)}");
            for (int j = 0; j < Empires.Count; j++) if (e.AtWar[j] != Empires[j].AtWar[i]) p.Add($"war between {i} and {j} is one-sided");
            for (int j = 0; j < Empires.Count; j++) if (e.Pact[j] != Empires[j].Pact[i] || (e.Pact[j] > 0 && (e.AtWar[j] || !e.Alive))) p.Add($"the pact between {i} and {j} is broken");
            if (new[] { e.AtWar.Length, e.PeaceOffer.Length, e.Pact.Length, e.PactOffer.Length, e.Stake.Length, e.Lost.Length, e.Helping.Length, e.Since.Length, e.Regard.Length }.Any(n => n != Empires.Count)) p.Add($"empire {i} does not know everybody");
            if (e.Regions.Any(r => r.Tension is < 0 or > 1000 || r.Asks >= Content.Demands.Length) || e.Regions.Select(r => r.Seat).Distinct().Count() < e.Regions.Count || (!e.Alive && e.Regions.Count > 0)) p.Add($"empire {i} has impossible regions");
            if (e.Glow is < 0 or > 2 || (e.Glow != 0 && !SwarmUp)) p.Add($"empire {i} has an impossible light");
            if (e.People.Select(p => p.Seat).Distinct().Count() < e.People.Count || e.People.Any(p => p.Trust is < 0 or > 100 || p.Skill is < 1 or > MaxSkill) || e.Hopefuls.Any(h => Seated(i, h.Seat) is not null) || (e.Quarrel.A >= 0 && (Seated(i, e.Quarrel.A) is null || Seated(i, e.Quarrel.B) is null)) || (!e.Alive && e.People.Count + e.Hopefuls.Count > 0)) p.Add($"empire {i} has an impossible table");
            if (e.Regard.Any(r => r is < -100 or > 100) || e.Vote is < 0 or > No || (!Voting && (e.Vote != 0 || e.Pledged)) || e.Bargains.Select(b => b.To).Distinct().Count() < e.Bargains.Count || (!e.Alive && e.Bargains.Count > 0)) p.Add($"empire {i} has impossible bargains or votes");
            if (e.Goals.Exists(g => !e.AtWar[g.Against] || g.Aim >= Content.Aims.Length || (g.Aim == (int)Aim.Border && g.Systems.Count == 0)) || e.Goals.Select(g => g.Against).Distinct().Count() < e.Goals.Count) p.Add($"empire {i} fights for something impossible");
            if (Pacts(i) > MaxPacts + 1) p.Add($"empire {i} has too many pacts");
        }
        if (Swarm.Flocks.Exists(f => f.Life <= 0) || Systems.Exists(s => s.Dim is < 0 or > 1000) || (SwarmAwake && (Swarm.Brood <= 0 || Systems[Swarm.Nest].Owner >= 0))) p.Add("the duskwings are impossible");
        if (Systems.Exists(s => s.Scar is < 0 or > 1000 || s.Wrecks < 0 || s.Fell > Day || s.Signed > Day)) p.Add("a system has impossible scars");
        if (Treaties.Exists(t => t.A == t.B || (t.Winner >= 0 && t.Winner != t.A && t.Winner != t.B)) || Treaties.Where(Stands).Select(t => (Math.Min(t.A, t.B), Math.Max(t.A, t.B))).GroupBy(t => t).Any(t => t.Count() > 1)) p.Add("the treaties are impossible");
        foreach (var d in Dwellers)
        {
            if (new[] { d.Trust.Length, d.Heard.Length, d.Safe.Length, d.Spoke.Length, d.Foe.Length }.Any(n => n != Empires.Count) || d.Trust.Any(t => t is < 0 or > 100) || d.Life < 0 || d.Party < 0 || d.Loot < 0) p.Add($"the inhabitants of {d.System} are impossible");
            if (d.Stage == (int)Dwelling.Free && Systems[d.System].Owner >= 0 && Of(d).Kind != DwellerKind.Guardian) p.Add($"somebody claimed the star of the inhabitants of {d.System}");
            if (d.Friend >= 0 && !Empires[d.Friend].Alive && Day % R.DaysPerMonth == 0) p.Add($"the inhabitants of {d.System} have a dead friend");
        }
        if (Moot.Laws.Count > R.LawRoom || Moot.Laws.Select(l => (l.Motion, l.Target)).Distinct().Count() < Moot.Laws.Count || (Voting && Moot.Motion < 0) || (Meeting && Moot.Chair < 0)) p.Add("the Moot is impossible");
        foreach (var c in Colonies)
        {
            if (c.Owner != Systems[Planets[c.Planet].System].Owner) p.Add($"colony on planet {c.Planet} and its system have different owners");
            if (c.Pops.Any(g => g.Amount <= 0) || c.Pops.Count == 0) p.Add($"colony on planet {c.Planet} has an empty group");
            if (c.Built > Planets[c.Planet].Size) p.Add($"colony on planet {c.Planet} is overbuilt");
        }
        foreach (var f in Fleets) if (f.Empty || f.Ships.Any(n => n < 0) || f.Damage.Any(d => d < 0)) p.Add($"fleet {f.Id} is damaged");
        for (int i = 0; i < Empires.Count; i++)
        {
            var all = Empires[i].Banners; if (all.Count > MaxBanners || all.Select(b => b.Id).Distinct().Count() < all.Count || all.Any(b => b.Id < 1 || b.Size is < MinBanner or > MaxBanner)) p.Add($"empire {i} has impossible banners");
            if (Fleets.Any(f => f.Owner == i && f.Banner != 0 && BannerOf(i, f.Banner) is null)) p.Add($"empire {i} has a fleet with an unknown banner");
        }
        return p;
    }
}
