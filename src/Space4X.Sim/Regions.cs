namespace Space4X.Sim;

/// <summary>What a region can ask for. The first one that hurts most is asked first (see <see cref="World.Need"/>).</summary>
public enum Demand { Works, Shield, Levy, Voice }
/// <summary>What was promised: facilities built in the region, or ships that stand guard there.</summary>
public enum Promise { None, Works, Guard }

/// <summary>One answer to a demand. Points of tension go from 0 to 100.</summary>
/// <param name="Relief">Points of tension it takes away at once; a refusal adds them.</param>
/// <param name="Cost">Ore for each colony of the region.</param>
/// <param name="Facilities">Built at once in each colony with free ground.</param>
/// <param name="Ships">Joined to the navy at the seat, at the price of the yards.</param>
/// <param name="Share">Percent of what the region makes that stays there.</param>
/// <param name="Days">How long the share lasts, 0 for ever; or the time to keep the promise.</param>
/// <param name="Calm">Points less of pressure for ever; a refusal is remembered as points more.</param>
/// <param name="Council">Percent of the insight of the empire that its seat in the council costs.</param>
/// <param name="Precedent">Points that the other regions learn from it: more when much was given, less when it was refused.</param>
public sealed record AnswerDef(string Id, int Relief, int Cost = 0, int Facilities = 0, int Ships = 0, int Share = 0, int Days = 0, int Calm = 0, int Council = 0, Promise Promise = Promise.None, int Precedent = 0);
public sealed record DemandDef(Demand Id, AnswerDef[] Answers);

/// <summary>A far part of an empire with a voice of its own. Its seat is a system; it speaks for every system that is nearer to it than to the capital.</summary>
public sealed class Region : ISynced
{
    /// <summary>Thousandths of the tension at which it leaves.</summary>
    public int Tension;
    public int Seat, Since, Asks = -1, Until, Answered, LastAsk = -1, Asked;
    public bool Warned; // it has said that it will leave
    public int Share, ShareUntil, Calm, Council; // what it has got; ShareUntil 0 is for ever
    public int Promise, Due, Left; // Left: facilities the region must have, or months of guard still owed
    /// <summary>It rules itself or sits in the council.</summary>
    public bool HasVoice => Council > 0 || (Share > 0 && ShareUntil == 0);
    public void Sync(Archive a)
    {
        a.Sync(ref Tension); a.Sync(ref Seat); a.Sync(ref Since); a.Sync(ref Asks); a.Sync(ref Until); a.Sync(ref Answered); a.Sync(ref LastAsk); a.Sync(ref Asked); a.Sync(ref Warned);
        a.Sync(ref Share); a.Sync(ref ShareUntil); a.Sync(ref Calm); a.Sync(ref Council); a.Sync(ref Promise); a.Sync(ref Due); a.Sync(ref Left);
    }
}

/// <summary>
/// Regions. What lies far from the capital finds its own voice: it asks, bargains, remembers what was promised and leaves when nobody listens.
/// The pressure comes from how its people live; answers move the tension at once, and only a better life keeps it down.
/// </summary>
public sealed partial class World
{
    public const int MaxEmpires = 16;
    public const int GuardMonths = 12;

    private readonly Dictionary<int, int[]> _fromSeat = []; // derived: the lanes never change
    private int[] FromSeat(int seat) => _fromSeat.TryGetValue(seat, out var d) ? d : _fromSeat[seat] = Jumps(seat);

    /// <summary>The region that speaks for a system, or null for the lands of the capital.</summary>
    public Region? RegionOf(int system)
    {
        int owner = Systems[system].Owner; if (owner < 0) return null;
        Region? best = null; int near = JumpsFromCapital(owner, system);
        foreach (var r in Empires[owner].Regions) if (FromSeat(r.Seat)[system] is var d && d < near) { best = r; near = d; }
        return best;
    }

    public Region? RegionAt(int empire, int seat) { foreach (var r in Empires[empire].Regions) if (r.Seat == seat) return r; return null; }
    public List<int> SystemsOf(int empire, Region r) { var l = new List<int>(); for (int s = 0; s < Systems.Count; s++) if (Systems[s].Owner == empire && RegionOf(s) == r) l.Add(s); return l; }
    public List<Colony> ColoniesOf(int empire, Region r) { var l = new List<Colony>(); foreach (var c in Colonies) if (c.Owner == empire && RegionOf(Planets[c.Planet].System) == r) l.Add(c); return l; }

    /// <summary>Percent of its output that a region may keep by agreement.</summary>
    public int Share(Region r) => r.Share > 0 && (r.ShareUntil == 0 || r.ShareUntil > Day) ? r.Share : 0;
    /// <summary>Percent that never arrives because its people work against the capital: from the tension at which they ask.</summary>
    public int Withheld(Region r) => Math.Max(0, r.Tension / 10 - R.RegionAsk) * 2 / 3;
    /// <summary>Percent of its output that a colony does not send to the capital.</summary>
    public int KeptAt(int system) => (Systems[system].Owner is >= 0 and var o ? Lax(o) : 0) + (RegionOf(system) is { } r ? Share(r) + Withheld(r) : 0);
    /// <summary>Percent that nobody pays any more, in the whole empire, because asking works.</summary>
    public int Lax(int empire) => Empires[empire].Precedent * R.PrecedentLevy / 1000;

    /// <summary>Points of tension that every region gets from what the others were given, from 0 to the weight of the rule.</summary>
    public int Envy(int empire) => Empires[empire].Precedent * R.PrecedentWeight / 1000;
    /// <summary>Ore that an answer costs at once. Whoever always gives is asked for more: up to twice as much.</summary>
    public long AnswerCost(int empire, Region r, AnswerDef a) => ((long)a.Cost * ColoniesOf(empire, r).Count + (long)a.Ships * ShipCost(empire, 0)) * (1000 + Empires[empire].Precedent) / 1000;

    /// <summary>Points of tension that the life in the region tends to: 100 is the point where it leaves.</summary>
    public int Pressure(int empire, Region r)
    {
        long people = 0, mood = 0, apart = 0, all = 0, one = 0;
        foreach (var c in Colonies)
        {
            if (c.Owner != empire) continue; long n = c.Population; all += n;
            if (RegionOf(Planets[c.Planet].System) != r) continue;
            people += n; mood += n * c.Stability; foreach (var g in c.Pops) { if (g.Leaning == (int)Leaning.Autonomist) apart += g.Amount; if (OneMind(empire, g)) one += g.Amount; }
        }
        if (people == 0 || one * 2 > people) return 0; // one mind has nothing to ask of itself
        int p = R.RegionBase + (int)((100 - mood / people) * R.RegionMood / 100 + apart * R.RegionApart / people + people * R.RegionPride / Math.Max(1, all)) // the larger its part of the empire, the less it needs the rest
            + Math.Min(20, 2 * JumpsFromCapital(empire, r.Seat)) * (100 - Bonus(empire, Effect.Reach)) / 100 - r.Calm;
        p += Envy(empire) - Share(r) / 2; if (Ruled(empire, State.Round)) p -= StateOf(empire).Amount;
        return Math.Clamp(p, 0, 120);
    }

    /// <summary>Once a month: regions appear, grow restless, ask, remember and leave.</summary>
    private void HearRegions(int id)
    {
        var e = Empires[id]; if (e.Precedent > 0) e.Precedent -= Math.Max(1, e.Precedent / R.PrecedentMonths); // people forget
        for (int i = e.Regions.Count - 1; i >= 0; i--) if (Systems[e.Regions[i].Seat].Owner != id || JumpsFromCapital(id, e.Regions[i].Seat) < R.RegionJumps - 1) e.Regions.RemoveAt(i);
        foreach (var c in Colonies)
        {
            if (c.Owner != id) continue; int s = Planets[c.Planet].System;
            if (JumpsFromCapital(id, s) >= R.RegionJumps && e.Regions.TrueForAll(r => FromSeat(r.Seat)[s] >= R.RegionJumps)) e.Regions.Add(new Region { Seat = s, Since = Day, Answered = Day, Tension = 200 });
        }
        foreach (var r in e.Regions.ToArray())
        {
            var colonies = ColoniesOf(id, r); int goal = Pressure(id, r) * 10;
            r.Tension += (goal - r.Tension) / R.RegionMonths is var step && step != 0 ? step : Math.Sign(goal - r.Tension); r.Tension = Math.Min(1000, r.Tension);
            if (r.Warned && r.Tension < 600) r.Warned = false;
            if (r.Promise != 0) Remember(id, r, colonies);
            if (r.Asks >= 0) { if (Day >= r.Until) Answer(id, r, Content.Demands[r.Asks].Answers.Length - 1); }
            else if (colonies.Count >= R.RegionVoices)
            {
                if (r.Warned && r.Tension >= 1000) { Secede(id, r, colonies); continue; }
                bool last = !r.Warned && r.Tension >= R.RegionLast * 10;
                if (last || (r.Promise == 0 && r.Tension >= R.RegionAsk * 10 && Day - r.Answered >= R.RegionPause)) Ask(id, r, colonies, last);
            }
        }
    }

    private void Ask(int id, Region r, List<Colony> colonies, bool last)
    {
        int best = 0, most = int.MinValue; for (int d = 0; d < Content.Demands.Length; d++) if (Need(id, r, colonies, (Demand)d) is var n && n > most) { best = d; most = n; }
        if (last) r.Warned = true;
        r.Asks = best; r.LastAsk = best; r.Asked++; r.Until = Day + R.RegionDays;
        Events.Add(new(Day, last ? EventKind.RegionWarned : EventKind.RegionAsked, id, r.Seat, best));
    }

    /// <summary>How much a region wants something. It follows from what really happens there; the same thing is seldom asked twice in a row.</summary>
    public int Need(int id, Region r, List<Colony> colonies, Demand d)
    {
        int again = r.LastAsk == (int)d ? 40 : 0;
        switch (d)
        {
            case Demand.Works:
            {
                long idle = 0, people = 0; int free = 0; foreach (var c in colonies) { idle += c.Unemployed; people += c.Population; if (FreeSites(c) > 0) free++; }
                return free == 0 || r.Promise == (int)Promise.Works ? -100 : (int)(idle * 300 / Math.Max(1, people)) - again;
            }
            case Demand.Shield:
            {
                bool near = false, border = false; foreach (int s in SystemsOf(id, r)) { near |= Systems[s].SiegeBy >= 0; foreach (int v in Systems[s].Lanes) { int o = Systems[v].Owner; near |= AtWar(id, o); border |= o >= 0 && o != id && !Allied(id, o); } }
                return (!near && !border) || r.Promise == (int)Promise.Guard ? -100 : Guarded(id, r) ? 0 : (near ? 90 : 35) - again;
            }
            case Demand.Levy: return Share(r) > 0 ? -100 : 45 - again;
            default: return r.HasVoice ? -90 : 15 + r.Asked * 15 + (r.Warned ? 40 : 0) - again;
        }
    }

    /// <summary>True while ships of the empire wait inside the region.</summary>
    public bool Guarded(int id, Region r) { int size = 0; foreach (var f in Fleets) if (f.Owner == id && !f.Moving && Systems[f.System].Owner == id && RegionOf(f.System) == r) size += FleetSize(f); return size >= R.RegionGuard; }

    private Refusal AnswerRegion(int me, int seat, int answer, bool dry)
    {
        if (RegionAt(me, seat) is not { Asks: >= 0 } r || answer < 0 || answer >= Content.Demands[r.Asks].Answers.Length) return Refusal.BadTarget;
        var a = Content.Demands[r.Asks].Answers[answer];
        if (a.Promise != Promise.None && r.Promise != 0) return Refusal.Busy;
        if (!Pay(Empires[me], AnswerCost(me, r, a), dry)) return Refusal.NoFunds;
        if (!dry) Answer(me, r, answer);
        return Refusal.None;
    }

    /// <summary>The cost has been paid already.</summary>
    private void Answer(int id, Region r, int answer)
    {
        int demand = r.Asks; var a = Content.Demands[demand].Answers[answer]; var colonies = ColoniesOf(id, r);
        r.Asks = -1; r.Answered = Day; Ease(r, a.Relief);
        for (int n = 0; n < a.Facilities; n++) foreach (var c in colonies) if (FreeSites(c) > 0) c.Facilities[Content.FacilityFor[(int)Wanted(id, PolicyWeights[c.Policy], c).Resource]]++;
        if (a.Ships > 0) Launch(id, r.Seat, 0, a.Ships);
        if (a.Share > 0) { r.Share = a.Share; r.ShareUntil = a.Days == 0 ? 0 : Day + a.Days; }
        r.Calm = Math.Max(-R.RegionGrudge, r.Calm + a.Calm); r.Council += a.Council; Empires[id].Precedent = Math.Clamp(Empires[id].Precedent + a.Precedent * 10, 0, 1000);
        if (a.Promise != Promise.None)
        {
            int built = 0, room = 0; foreach (var c in colonies) { built += c.Built; room += Planets[c.Planet].Size; }
            r.Promise = (int)a.Promise; r.Due = Day + a.Days; r.Left = a.Promise == Promise.Guard ? GuardMonths : Math.Min(room, built + colonies.Count);
        }
        Events.Add(new(Day, EventKind.RegionAnswered, id, r.Seat, demand * 100 + answer)); Stir(id, Content.Demands[demand].Answers[answer].Relief >= 0 ? Deed.Granted : Deed.Refused);
    }

    private static void Ease(Region r, int points) => r.Tension = Math.Clamp(r.Tension - points * 10, 0, 1000);

    private void Remember(int id, Region r, List<Colony> colonies)
    {
        bool kept;
        if (r.Promise == (int)Promise.Guard) { if (Guarded(id, r)) r.Left--; kept = r.Left <= 0; }
        else { int built = 0; foreach (var c in colonies) built += c.Built; kept = built >= r.Left; }
        if (!kept && Day < r.Due) return;
        r.Promise = 0; r.Answered = Day; Ease(r, kept ? R.PromiseKept : -R.PromiseBroken);
        Events.Add(new(Day, kept ? EventKind.PromiseKept : EventKind.PromiseBroken, id, r.Seat));
    }

    /// <summary>The region becomes a state of its own, with its worlds, its share of the stores and everything its people have learned. The empire it leaves may fight for it or let it go.</summary>
    private void Secede(int id, Region r, List<Colony> colonies)
    {
        if (Empires.Count >= MaxEmpires) return;
        var old = Empires[id]; int born = Empires.Count; var systems = SystemsOf(id, r);
        int capital = -1; long people = 0, all = 0;
        for (int i = 0; i < Colonies.Count; i++)
        {
            if (Colonies[i].Owner != id) continue; all += Colonies[i].Population; if (!colonies.Contains(Colonies[i])) continue;
            people += Colonies[i].Population; if (capital < 0 || Colonies[i].Population > Colonies[capital].Population) capital = i;
        }
        PopGroup main = Colonies[capital].Pops[0]; foreach (var g in Colonies[capital].Pops) if (g.Amount > main.Amount) main = g;
        foreach (var e in Empires)
        {
            Array.Resize(ref e.AtWar, born + 1); Array.Resize(ref e.PeaceOffer, born + 1); Array.Resize(ref e.Pact, born + 1); Array.Resize(ref e.PactOffer, born + 1);
            Array.Resize(ref e.Stake, born + 1); Array.Resize(ref e.Lost, born + 1); Array.Resize(ref e.Helping, born + 1); Array.Resize(ref e.Since, born + 1); Array.Resize(ref e.Regard, born + 1); Array.Resize(ref e.Met, born + 1); e.Since[born] = Day;
        }
        int count = born + 1;
        var free = new Empire
        {
            Species = main.Species, Capital = capital, State = OtherState(id), Settled = Day, Parent = id, Seat = r.Seat, Techs = [.. old.Techs], Surveyed = [.. old.Surveyed], Seen = [.. old.Seen], AtWar = new bool[count], PeaceOffer = new int[count],
            Pact = new int[count], PactOffer = new int[count], Stake = new int[count], Lost = new int[count], Helping = new int[count], Since = Enumerable.Repeat(Day, count).ToArray(), Regard = new int[count], Taught = old.Taught, Temper = OtherTemper(id), Met = [.. old.Met],
        };
        for (int s = 0; s < 4; s++) { long part = old.Stock[s] * people / Math.Max(1, all); old.Stock[s] -= part; free.Stock[s] = part; }
        Empires.Add(free); Give(born, free.Temper); for (int o = 0; o < born; o++) Empires[o].Met[born] = old.Met[o]; old.Regions.Remove(r);
        foreach (int s in systems)
        {
            Systems[s].Owner = born; Systems[s].Siege = 0; Systems[s].SiegeBy = -1; LoseWork(s, id, -1);
        }
        foreach (var c in colonies)
        {
            c.Owner = born; c.Queue.RemoveAll(o => o.Ship);
            foreach (var g in c.Pops.ToArray()) if (g.Leaning == (int)Leaning.Autonomist) Shift(c, g, Leaning.Loyal, g.Amount); // at last among their own
            c.Pops.RemoveAll(g => g.Amount == 0);
        }
        Inherit(id); Array.Resize(ref _fromCapital, count); _fromCapital[born] = Jumps(SystemOf(capital));
        for (int t = 0; t < Content.Ships.Length; t++) Launch(born, SystemOf(capital), t, Math.Max(1, R.RegionMilitia * colonies.Count / Content.Ships.Length));
        foreach (var other in old.Regions) Ease(other, -R.RegionExample); // the others have seen that it can be done
        old.Met[born] = free.Met[id] = true; SetWar(id, born, true); Think(id, born, -R.WarRegard); Think(born, id, -R.WarRegard); free.PeaceOffer[id] = 1; GoHome(id, born); // they only want to be left alone
        Events.Add(new(Day, EventKind.Seceded, born, r.Seat, id));
    }
}
