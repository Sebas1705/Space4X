namespace Space4X.Sim;

/// <summary>Who lives in the galaxy without being an empire: a people without ships, a band that takes what others have, or something old that guards one place.</summary>
public enum DwellerKind { Folk, Raiders, Guardian }
/// <summary>What became of them. Joined: a people that lives under a flag. Broken: a people taken by force, a lair put out, a guardian killed.</summary>
public enum Dwelling { Free, Joined, Broken }
/// <summary>What wins the trust of a people twice as fast, or by itself.</summary>
public enum Fondness { None, Gifts, Lessons, Guard, Quiet }
/// <summary>What an empire can do about them. Gift, Teach and Welcome are for a people, Pay and Hire for raiders, Listen for a guardian, Defy and Relent for a people or a guardian: raiders need no declaration.</summary>
public enum Approach { Gift, Teach, Welcome, Pay, Hire, Listen, Defy, Relent }

/// <param name="Species">For a people: whose far relatives they are.</param>
/// <param name="Percent">Of <paramref name="Effect"/>: from a people to its best friend, from a guarded place to whoever owns it.</param>
/// <param name="Takes">What raiders take.</param>
public sealed record DwellerDef(string Id, DwellerKind Kind, Effect Effect = Effect.Power, int Percent = 0, Fondness Likes = Fondness.None, string Species = "", Res Takes = Res.Ore);

/// <summary>Raiders on their way. Life is hull in hundredths, like the damage of ships; Loot is in thousandths of what they take.</summary>
public sealed class Dweller : ISynced
{
    public int Def, System, Stage, Friend = -1, Next, Hirer = -1, Prey = -1; // Friend: the empire a people is closest to; Next: the day raiders go out; Prey: whom they were hired against
    public long Life, Hoard;
    public int[] Trust = [], Heard = [], Safe = [], Spoke = []; // for each empire: trust, lessons a guardian has given, the day its payment ends, and the day after its last gifts, or 0
    public bool[] Foe = [];
    // The party that is out, if there is one.
    public int At = -1, Goal = -1, DaysToNext, Stay; public long Party, Loot; public bool Homeward; public List<int> Path = [];
    public bool Out => Party > 0;
    public bool Moving => Path.Count > 0;
    public void Sync(Archive a)
    {
        a.Sync(ref Def); a.Sync(ref System); a.Sync(ref Stage); a.Sync(ref Friend); a.Sync(ref Next); a.Sync(ref Hirer); a.Sync(ref Prey); a.Sync(ref Life); a.Sync(ref Hoard); a.Sync(ref Trust); a.Sync(ref Heard); a.Sync(ref Safe); a.Sync(ref Spoke); a.Sync(ref Foe);
        a.Sync(ref At); a.Sync(ref Goal); a.Sync(ref DaysToNext); a.Sync(ref Stay); a.Sync(ref Party); a.Sync(ref Loot); a.Sync(ref Homeward); a.Sync(Path);
    }
}

/// <summary>
/// The inhabitants. A people is a friend, a province or a prey, and never two of them; raiders are a price, a weapon or a fight; a guardian gives its place whole to who
/// listens and in pieces to who breaks it. Nobody can claim a star where one of them lives.
/// </summary>
public sealed partial class World
{
    public readonly List<Dweller> Dwellers = [];
    public DwellerDef Of(Dweller d) => Content.Dwellers[d.Def];
    public int DwellerAt(int system) { for (int i = 0; i < Dwellers.Count; i++) if (Dwellers[i].System == system) return i; return -1; }

    // ---- where they live -------------------------------------------------------------------------------------------------

    /// <summary>One people near each empire, and half as many raiders and guardians. Never next to a capital, and never where the only way to somewhere else passes.</summary>
    internal void Populate()
    {
        int empires = Empires.Count, room = Systems.Count / 10; var homes = Empires.Select(e => Jumps(SystemOf(e.Capital))).ToArray(); int[] near = [.. Enumerable.Range(0, Systems.Count).Select(s => homes.Min(h => h[s]))];
        for (int turn = 0; turn < 3; turn++)
        {
            var kind = turn switch { 0 => DwellerKind.Folk, 1 => DwellerKind.Raiders, _ => DwellerKind.Guardian }; var defs = Enumerable.Range(0, Content.Dwellers.Length).Where(i => Content.Dwellers[i].Kind == kind).ToArray();
            int count = kind == DwellerKind.Folk ? empires : Math.Max(1, empires / 2), first = Rng.Range(Seed, Rng.Flow.Dweller, turn, 0, 0, defs.Length - 1);
            for (int n = 0; n < count && Dwellers.Count < room; n++)
            {
                int best = -1, most = int.MinValue, least = kind == DwellerKind.Folk ? 2 : 3;
                for (int s = 0; s < Systems.Count; s++)
                {
                    int far = kind == DwellerKind.Folk ? homes[n][s] : near[s];
                    if (near[s] < least || Systems[s].Owner >= 0 || far == 99 || Dwellers.Exists(d => d.System == s || Systems[s].Lanes.Contains(d.System)) || Bridge(s)) continue;
                    int score = -20 * Math.Abs(far - (kind == DwellerKind.Folk ? 3 : 4)) - (kind == DwellerKind.Folk ? 15 * Math.Max(0, far - near[s]) : 0) + Rng.Range(Seed, Rng.Flow.Dweller, 1000 * (turn + 1) + s, n, 0, 25); if (score > most) { best = s; most = score; }
                }
                if (best < 0) break;
                var d = new Dweller { Def = defs[(first + n) % defs.Length], System = best, Trust = new int[empires], Heard = new int[empires], Safe = new int[empires], Spoke = new int[empires], Foe = new bool[empires] }; Dwellers.Add(d); d.Life = Full(d);
                if (kind == DwellerKind.Raiders) d.Next = R.RaidYear * 360 + Rng.Range(Seed, Rng.Flow.Dweller, best, 1, 0, R.RaidDays);
                if (kind != DwellerKind.Folk) continue;
                for (int e = 0; e < empires; e++) d.Trust[e] = Rng.Range(Seed, Rng.Flow.Dweller, best * 16L + e, 2, 0, 15);
                var p = new Planet { System = best, Size = 14, Habitability = 90 }; for (int r = 0; r < 4; r++) p.Richness[r] = Rng.Range(Seed, Rng.Flow.Dweller, best * 16L + r, 3, 90, 125); p.Ground = GroundOf(p, Rng.Range(Seed, Rng.Flow.Dweller, best * 16L, 4, 0, 99));
                Systems[best].Planets.Insert(0, Planets.Count); Planets.Add(p);
            }
        }
    }

    /// <summary>Whether somewhere could not be reached without passing here.</summary>
    private bool Bridge(int system)
    {
        var seen = new bool[Systems.Count]; seen[system] = true; int from = system == 0 ? 1 : 0, n = 1; var q = new Queue<int>(); seen[from] = true; q.Enqueue(from);
        while (q.TryDequeue(out int u)) foreach (int v in Systems[u].Lanes) if (!seen[v]) { seen[v] = true; n++; q.Enqueue(v); }
        return n < Systems.Count - 1;
    }

    /// <summary>Whether somebody lives there who does not let this empire claim the star.</summary>
    public bool Inhabited(int empire, int system) => DwellerAt(system) is >= 0 and var i && Dwellers[i] is { Stage: (int)Dwelling.Free } d && !(Of(d).Kind == DwellerKind.Guardian && d.Heard[empire] >= R.GuardLessons);

    /// <summary>A new empire is remembered like the one it left.</summary>
    private void Inherit(int from)
    {
        foreach (var d in Dwellers)
        {
            int n = d.Trust.Length + 1; Array.Resize(ref d.Trust, n); Array.Resize(ref d.Heard, n); Array.Resize(ref d.Safe, n); Array.Resize(ref d.Spoke, n); Array.Resize(ref d.Foe, n);
            d.Trust[^1] = d.Trust[from] / 2; d.Heard[^1] = d.Heard[from]; d.Safe[^1] = d.Safe[from];
        }
    }

    // ---- how strong they are ---------------------------------------------------------------------------------------------

    /// <summary>The strength they come back to, in hundredths of hull.</summary>
    public long Full(Dweller d) { int year = Day / 360; return Of(d).Kind switch { DwellerKind.Folk => R.FolkLife + R.FolkLife * year / 50, DwellerKind.Raiders => R.RaidLife + R.RaidLife * Math.Min(year, 100) / 18, _ => R.GuardLife }; }

    /// <summary>Whether ships of this empire that rest there have to fight, and against how much.</summary>
    public long MenaceAt(int empire, int system)
    {
        long n = 0;
        foreach (var d in Dwellers)
        {
            if (d.System == system && Fights(d, empire)) n += d.Life;
            if (d.Out && !d.Moving && d.At == system && Robs(d, empire)) n += d.Party;
        }
        return n;
    }

    private bool Robs(Dweller d, int empire) => d.Safe[empire] <= Day && d.Hirer != empire;
    private bool Fights(Dweller d, int empire) => d.Stage == (int)Dwelling.Free && (Of(d).Kind == DwellerKind.Raiders ? Robs(d, empire) : d.Foe[empire]);

    private int DwellerBonus(int empire, Effect effect)
    {
        int sum = 0;
        foreach (var d in Dwellers)
        {
            var def = Content.Dwellers[d.Def]; if (def.Percent == 0 || def.Effect != effect) continue;
            if (def.Kind == DwellerKind.Folk) { if (d.Friend == empire && d.Stage == (int)Dwelling.Free) sum += def.Percent; }
            else if (Systems[d.System].Owner == empire) sum += d.Stage == (int)Dwelling.Broken ? def.Percent / 2 : def.Percent;
        }
        return sum;
    }

    // ---- what an empire can do ---------------------------------------------------------------------------------------------

    /// <summary>Everything gets dearer as the galaxy grows rich.</summary>
    public int ApproachCost(Approach a) => (a switch { Approach.Gift => R.FolkGift, Approach.Welcome => R.FolkWelcome, Approach.Pay => R.RaidPrice, Approach.Hire => R.RaidHire, Approach.Listen => R.GuardGear, _ => 0 }) / 100 * (100 + 2 * Math.Min(Day / 360, 100));

    private Refusal Approached(int me, int which, int how, int whom, bool dry)
    {
        if (which < 0 || which >= Dwellers.Count || !Enum.IsDefined((Approach)how)) return Refusal.BadTarget;
        var d = Dwellers[which]; var e = Empires[me]; var kind = Of(d).Kind; var a = (Approach)how; if (d.Stage != (int)Dwelling.Free || !e.Surveyed[d.System]) return Refusal.BadTarget;
        bool fits = a switch { Approach.Gift or Approach.Teach or Approach.Welcome => kind == DwellerKind.Folk, Approach.Pay or Approach.Hire => kind == DwellerKind.Raiders, Approach.Listen => kind == DwellerKind.Guardian, _ => kind != DwellerKind.Raiders }; if (!fits) return Refusal.BadTarget;
        if (d.Foe[me] && a is not (Approach.Relent or Approach.Defy)) return Refusal.NotAllowed;
        switch (a)
        {
            case Approach.Gift: if (d.Trust[me] >= 100) return Refusal.Full; if (Resting(d, me) > 0) return Refusal.Busy; break;
            case Approach.Teach: if (d.Trust[me] >= 100) return Refusal.Full; if (Has(e, ProjectKind.Teach, d.System) || Explorers(e) >= MaxSurveys) return Refusal.Busy; break;
            case Approach.Welcome: if (d.Friend != me || d.Trust[me] < R.FolkTrust) return Refusal.NotAllowed; if (!Systems[d.System].Lanes.Exists(v => Systems[v].Owner == me)) return Refusal.OutOfReach; break;
            case Approach.Pay: if (d.Safe[me] - Day > R.RaidPeace / 2) return Refusal.Busy; break;
            case Approach.Hire: if (whom < 0 || whom >= Empires.Count || whom == me || !Empires[whom].Alive || !e.Met[whom]) return Refusal.BadTarget; if (d.Out || d.Prey >= 0) return Refusal.Busy; if (d.Safe[whom] > Day || Allied(me, whom) || Spoils(d, whom) < 0) return Refusal.NotAllowed; break;
            case Approach.Listen: if (d.Heard[me] >= R.GuardLessons) return Refusal.Full; if (Has(e, ProjectKind.Listen, d.System) || Explorers(e) >= MaxSurveys) return Refusal.Busy; break;
            case Approach.Defy: if (d.Foe[me]) return Refusal.Busy; break;
            case Approach.Relent: if (!d.Foe[me]) return Refusal.BadTarget; break;
        }
        if (!Pay(e, ApproachCost(a), dry)) return Refusal.NoFunds; if (dry) return Refusal.None;
        switch (a)
        {
            case Approach.Gift: d.Spoke[me] = Day + 1; Trusting(d, me, R.FolkGain * (Of(d).Likes == Fondness.Gifts ? 2 : 1)); break;
            case Approach.Teach: return Start(e, ProjectKind.Teach, d.System, StudyDays(me) * 2);
            case Approach.Listen: return Start(e, ProjectKind.Listen, d.System, StudyDays(me) * 3);
            case Approach.Welcome: Settled(d, me, force: false); break;
            case Approach.Pay: d.Safe[me] = Math.Max(Day, d.Safe[me]) + R.RaidPeace; if (d.Goal >= 0 && Systems[d.Goal].Owner == me && !d.Homeward) TurnBack(d); break;
            case Approach.Hire: d.Hirer = me; d.Prey = whom; d.Next = Day + 60; break;
            case Approach.Defy:
                d.Foe[me] = true; e.Projects.RemoveAll(p => p.Target == d.System && p.Kind is (int)ProjectKind.Teach or (int)ProjectKind.Listen);
                if (kind == DwellerKind.Folk)
                { // it is told everywhere
                    d.Trust[me] = 0; foreach (var o in Dwellers) if (o != d && Of(o).Kind == DwellerKind.Folk) Trusting(o, me, -R.FolkFear); for (int o = 0; o < Empires.Count; o++) if (o != me && Empires[o].Alive && Empires[o].Met[me]) Think(o, me, -R.FolkShame); if (d.Friend is >= 0 and var f && f != me) Think(f, me, -R.FolkShame);
                    Befriend(d);
                }
                Events.Add(new(Day, EventKind.Defied, me, which)); break;
            case Approach.Relent: d.Foe[me] = false; break;
        }
        return Refusal.None;
    }

    /// <summary>Days until this empire can send gifts again.</summary>
    public int Resting(Dweller d, int empire) => d.Spoke[empire] == 0 ? 0 : Math.Max(0, R.FolkRest - (Day - d.Spoke[empire] + 1));

    private static void Trusting(Dweller d, int empire, int by) => d.Trust[empire] = Math.Clamp(d.Trust[empire] + by, 0, 100);

    private void Taught(int id, int system) { if (DwellerAt(system) is >= 0 and var i && Dwellers[i] is { Stage: (int)Dwelling.Free } d && Of(d).Kind == DwellerKind.Folk && !d.Foe[id]) Trusting(d, id, R.FolkGain * (Of(d).Likes == Fondness.Lessons ? 2 : 1)); }
    private void Listened(int id, int system) { if (DwellerAt(system) is >= 0 and var i && Dwellers[i] is { Stage: (int)Dwelling.Free } d && Of(d).Kind == DwellerKind.Guardian && !d.Foe[id]) Events.Add(new(Day, EventKind.GuardianHeard, id, i, ++d.Heard[id])); }

    /// <summary>People that live at the star of a folk, more every year.</summary>
    public long FolkPeople() => R.FolkPeople + (long)R.FolkPeople * Math.Min(Day / 360, 80) / 80;

    /// <summary>A people comes under a flag, because it wants to or because it must.</summary>
    private void Settled(Dweller d, int me, bool force)
    {
        int which = Dwellers.IndexOf(d), planet = Systems[d.System].Planets[0]; long people = force ? FolkPeople() / 2 : FolkPeople(); d.Stage = (int)(force ? Dwelling.Broken : Dwelling.Joined); d.Friend = -1;
        Systems[d.System].Owner = me; Systems[d.System].Siege = 0; Systems[d.System].SiegeBy = -1; int species = Array.FindIndex(Content.Species, s => s.Id == Of(d).Species); var made = new int[Content.Facilities.Length];
        foreach (Res r in Enum.GetValues<Res>()) made[Content.FacilityFor[(int)(r == Res.Food && EatsOre(species) ? Res.Ore : r)]] += r == Res.Insight ? 1 : 2;
        Planets[planet].Colony = Colonies.Count; var c = new Colony { Planet = planet, Owner = me, Facilities = made, Pops = [new PopGroup { Species = species, Amount = people }] }; Colonies.Add(c);
        Shift(c, c.Pops[0], Leaning.Autonomist, people * (force ? 80 : 20) / 100); Events.Add(new(Day, force ? EventKind.FolkTaken : EventKind.FolkJoined, me, which)); Stir(me, force ? Deed.Conquest : Deed.Colony);
    }

    // ---- month by month --------------------------------------------------------------------------------------------------------

    private void Dwell()
    {
        foreach (var d in Dwellers) { if (d.Out) Roam(d); if (d.Stage == (int)Dwelling.Free || d.Out) Resist(d); }
        if (Day % R.DaysPerMonth != 0) return;
        foreach (var d in Dwellers)
        {
            if (d.Stage != (int)Dwelling.Free) continue; long full = Full(d); if (!Attacked(d)) d.Life = Math.Min(full, d.Life + full / 40);
            switch (Of(d).Kind)
            {
                case DwellerKind.Folk: Judge(d); break;
                case DwellerKind.Raiders: if (Day >= d.Next && !d.Out) SetOut(d); break;
            }
        }
    }

    private bool Attacked(Dweller d) { foreach (var f in Fleets) if (!f.Moving && f.System == d.System && Fights(d, f.Owner)) return true; return false; }

    /// <summary>A people forgets slowly, and some like to be watched over or left in peace more than any present.</summary>
    private void Judge(Dweller d)
    {
        var likes = Of(d).Likes; int month = Day / R.DaysPerMonth;
        for (int e = 0; e < Empires.Count; e++)
        {
            if (!Empires[e].Alive) { d.Trust[e] = 0; continue; }
            int size = 0; foreach (var f in Fleets) if (f.Owner == e && !f.Moving && f.System == d.System) size += FleetSize(f);
            if (month % 4 == 0) Trusting(d, e, -1);
            if (likes == Fondness.Guard && size >= R.RegionGuard && !d.Foe[e]) Trusting(d, e, 3);
            if (likes == Fondness.Quiet) Trusting(d, e, size > 0 ? -4 : Empires[e].Surveyed[d.System] && month % 2 == 0 && d.Trust[e] < R.FolkTrust ? 1 : 0);
        }
        Befriend(d);
    }

    /// <summary>The friend of a people is whoever it trusts most, and it does not change for a trifle.</summary>
    private void Befriend(Dweller d)
    {
        int best = -1; for (int e = 0; e < Empires.Count; e++) if (Empires[e].Alive && !d.Foe[e] && d.Trust[e] >= R.FolkFriend && (best < 0 || d.Trust[e] > d.Trust[best])) best = e;
        if (d.Friend >= 0 && Empires[d.Friend].Alive && !d.Foe[d.Friend] && d.Trust[d.Friend] >= R.FolkFriend - 10 && (best < 0 || d.Trust[best] < d.Trust[d.Friend] + 25)) best = d.Friend;
        if (best == d.Friend) return; int old = d.Friend; d.Friend = best; Events.Add(new(Day, EventKind.FolkFriend, best, Dwellers.IndexOf(d), old));
    }

    // ---- raids -----------------------------------------------------------------------------------------------------------------

    /// <summary>The best system of an empire to rob, or -1: near, rich and with nobody at home.</summary>
    private int Spoils(Dweller d, int empire)
    {
        var far = Jumps(d.System); int best = -1; long most = 0;
        for (int s = 0; s < Systems.Count; s++)
        {
            if (Systems[s].Owner != empire || far[s] > R.RaidReach) continue; long people = 0; foreach (int p in Systems[s].Planets) if (Planets[p].Colony >= 0) people += Colonies[Planets[p].Colony].Population; if (people == 0) continue;
            long score = (people + 3000) * (Held(empire, s) * 10 > SwarmValue(d.Life) * 4 ? 1 : 4) / (2 + far[s]); if (score > most) { best = s; most = score; }
        }
        return best;
    }

    /// <summary>What the fleets of an empire that rest in a system are worth.</summary>
    private long Held(int empire, int system) { long n = 0; foreach (var f in Fleets) if (f.Owner == empire && !f.Moving && f.System == system) n += FleetValue(f); return n; }

    /// <summary>Whoever is badly guarded comes first. How full a store is counts only up to a point: else they would always rob the one who does best.</summary>
    private void SetOut(Dweller d)
    {
        int goal = -1; long most = 0; bool hired = d.Prey >= 0 && Empires[d.Prey].Alive && d.Safe[d.Prey] <= Day;
        for (int e = 0; e < Empires.Count; e++)
        {
            if (!Empires[e].Alive || !Robs(d, e) || (hired && e != d.Prey) || Spoils(d, e) is not (>= 0 and var s)) continue;
            long score = (Math.Min(100, Empires[e].Stock[(int)Of(d).Takes] / 1000) + 50 + Rng.Range(Seed, Rng.Flow.Dweller, d.System * 16L + e, Day, 0, 250)) * (Held(e, s) * 10 > SwarmValue(d.Life) * 4 ? 1 : 3); if (score > most) { goal = s; most = score; }
        }
        d.Next = Day + R.RaidDays + Rng.Range(Seed, Rng.Flow.Dweller, d.System, Day, 0, R.RaidDays / 2); int hirer = d.Hirer; d.Prey = -1; d.Hirer = -1; if (goal < 0) return;
        int prey = Systems[goal].Owner; d.Party = d.Life * (hired ? 60 : 40) / 100; d.Life -= d.Party; d.At = d.System; d.Goal = goal; d.Homeward = false; d.Stay = 0; d.Loot = 0; d.Path = Flight(d.System, goal); d.DaysToNext = FlockDays(d.At, d.Path[0]);
        Events.Add(new(Day, EventKind.RaidSent, prey, Dwellers.IndexOf(d), goal));
        if (hired && hirer >= 0 && Rng.Range(Seed, Rng.Flow.Dweller, d.System, Day, 1, 100) <= R.RaidTalk) { Think(prey, hirer, -R.FolkShame); Events.Add(new(Day, EventKind.RaidSold, hirer, Dwellers.IndexOf(d), prey)); } // they drink, and they talk
    }

    private void TurnBack(Dweller d)
    {
        bool under = d.Moving; int from = under ? d.Path[0] : d.At; d.Homeward = true; d.Goal = d.System; d.Path = Flight(from, d.System); if (under) d.Path.Insert(0, from); else if (d.Path.Count > 0) d.DaysToNext = FlockDays(from, d.Path[0]); else Home(d);
    }

    private void Home(Dweller d)
    {
        d.Hoard += d.Loot; if (d.Stage == (int)Dwelling.Free) d.Life = Math.Min(Full(d), d.Life + d.Party); d.Party = d.Loot = 0; d.At = d.Goal = -1; d.Homeward = false; d.Path.Clear();
    }

    private void Roam(Dweller d)
    {
        if (d.Moving)
        {
            if (--d.DaysToNext > 0) return; d.At = d.Path[0]; d.Path.RemoveAt(0); if (d.Moving) { d.DaysToNext = FlockDays(d.At, d.Path[0]); return; } if (d.Homeward) { Home(d); return; }
        }
        int owner = Systems[d.At].Owner; if (owner < 0 || !Robs(d, owner)) { TurnBack(d); return; }
        foreach (var f in Fleets) if (!f.Moving && f.System == d.At && Robs(d, f.Owner)) return; // somebody is at home
        if (++d.Stay < R.RaidStay) return;
        int r = (int)Of(d).Takes; var e = Empires[owner]; d.Loot = e.Stock[r] * R.RaidTake / 100; e.Stock[r] -= d.Loot; Events.Add(new(Day, EventKind.Raided, owner, Dwellers.IndexOf(d), (int)(d.Loot / 1000))); TurnBack(d);
    }

    // ---- fights ----------------------------------------------------------------------------------------------------------------

    private void Resist(Dweller d)
    {
        if (d.Stage == (int)Dwelling.Free && Clash(d.System, d.Life, e => Fights(d, e)) is (> 0 and var dealt, var first)) { d.Life -= dealt; if (d.Life <= 0) Broken(d, first); }
        if (d.Out && !d.Moving && Clash(d.At, d.Party, e => Robs(d, e)) is (> 0 and var hurt, var who))
        {
            d.Party -= hurt; if (d.Party > 0) return; int r = (int)Of(d).Takes; Empires[who].Stock[r] = Math.Min(Storage(who), Empires[who].Stock[r] + d.Loot); Events.Add(new(Day, EventKind.RaidBeaten, who, Dwellers.IndexOf(d), d.At)); d.Party = d.Loot = 0; d.At = d.Goal = -1; d.Path.Clear();
        }
    }

    /// <summary>One day of battle between the fleets that rest in a place and one body of life. It says how much of that life is gone, and who did most of it.</summary>
    private (long Dealt, int First) Clash(int place, long life, Func<int, bool> fights)
    {
        int n = Empires.Count, types = Content.Ships.Length; int[,]? ships = null; var size = new int[n]; var hungry = new int[n]; long hull = 0;
        foreach (var f in Fleets) if (!f.Moving && f.System == place && fights(f.Owner))
            { ships ??= new int[n, types]; for (int t = 0; t < types; t++) { int s = f.Ships[t] * Content.Ships[t].Size; ships[f.Owner, t] += f.Ships[t]; size[f.Owner] += s; if (f.Supply == 0) hungry[f.Owner] += s; hull += f.Ships[t] * HullOf(f.Owner, t); } }
        if (ships is null || hull == 0) return (0, -1); long dealt = 0;
        for (int a = 0; a < n; a++) if (size[a] > 0)
            { long factor = Force(a, place, size[a], hungry[a]); for (int t = 0; t < types; t++) dealt += (long)ships[a, t] * Content.Ships[t].Attack * factor * Math.Min(size[a], R.CommandWidth) / size[a] * R.FirePercent / 100; }
        long bite = life * R.SwarmBite / 1000 * Rng.Range(Seed, Rng.Flow.Dweller, 100_000 + place, Day, 80, 120) / 100;
        foreach (var f in Fleets) if (!f.Moving && f.System == place && fights(f.Owner))
            { int cover = Content.Sheltered(size[f.Owner], Row(ships, f.Owner)); for (int t = 0; t < types; t++) if (f.Ships[t] > 0) Hurt(f, t, (long)((Int128)bite * (f.Ships[t] * HullOf(f.Owner, t)) / hull) * (1000 - cover * R.CoverPercent / 100) / 1000); }
        RemoveEmptyFleets(); if (Day % 10 == 0) Events.Add(new(Day, EventKind.Battle, -1, place)); return (Math.Min(life, dealt), First(size));
    }

    private void Broken(Dweller d, int by)
    {
        d.Life = 0; int which = Dwellers.IndexOf(d); var e = Empires[by]; long Fits(int r, long n) => Math.Min(Storage(by), e.Stock[r] + n);
        switch (Of(d).Kind)
        {
            case DwellerKind.Folk: if (e.Alive) Settled(d, by, force: true); break;
            case DwellerKind.Raiders: d.Stage = (int)Dwelling.Broken; int r = (int)Of(d).Takes; e.Stock[r] = Fits(r, d.Hoard); e.Stock[(int)Res.Ore] = Fits((int)Res.Ore, R.RaidPrize); d.Hoard = 0; Events.Add(new(Day, EventKind.LairBroken, by, which)); for (int o = 0; o < Empires.Count; o++) if (o != by && Empires[o].Alive && Empires[o].Met[by]) Think(o, by, R.FolkShame / 2); break;
            default: d.Stage = (int)Dwelling.Broken; e.Stock[(int)Res.Ore] = Fits((int)Res.Ore, R.GuardPrize); Events.Add(new(Day, EventKind.GuardianBroken, by, which)); break;
        }
    }
}
