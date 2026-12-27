namespace Space4X.Sim;

/// <summary>The chairs around an empire's table. They open one after the other, so a new player meets one person at a time.</summary>
public enum Seat { Steward, Pathfinder, Scholar, Voice, Admiral }
/// <summary>What a person believes an empire is for. Each creed has a rival.</summary>
public enum Creed { Blade, Hand, Horizon, Roots }
/// <summary>What an empire does that its people have an opinion about.</summary>
public enum Deed { War, Peace, Pact, Conquest, Loss, Claim, Colony, Granted, Refused }
/// <summary>Why somebody left the table.</summary>
public enum Farewell { Age, Anger, Dismissed }

/// <param name="Percent">For each level of skill.</param>
public sealed record TalentDef(Effect Effect, int Percent);
/// <param name="Opens">The day from which somebody can sit there.</param>
public sealed record SeatDef(Seat Id, int Opens, TalentDef[] Talents);
/// <param name="Likes">Trust gained or lost with each <see cref="Deed"/>, in order.</param>
/// <param name="Boon">What the empire gets for some years when it takes the side of this creed in a quarrel.</param>
public sealed record CreedDef(Creed Id, Creed Rival, int[] Likes, TalentDef Boon);

/// <summary>Somebody who helps to run an empire, or would like to.</summary>
public sealed class Person : ISynced
{
    public int Species, Face, Seat, Talent, Fault = -1, Creed, Skill, Merit, Trust = 50, Born, Until, Since;
    public void Sync(Archive a)
    {
        a.Sync(ref Species); a.Sync(ref Face); a.Sync(ref Seat); a.Sync(ref Talent); a.Sync(ref Fault); a.Sync(ref Creed); a.Sync(ref Skill); a.Sync(ref Merit); a.Sync(ref Trust); a.Sync(ref Born); a.Sync(ref Until); a.Sync(ref Since);
    }
}

/// <summary>Two people of one table who want opposite things. A and B are seats; -1 while there is peace.</summary>
public sealed class Quarrel : ISynced
{
    public int A = -1, B = -1, Until, Next;
    public void Sync(Archive a) { a.Sync(ref A); a.Sync(ref B); a.Sync(ref Until); a.Sync(ref Next); }
}

/// <summary>
/// The people who run an empire. Each brings a talent that grows with the years, sometimes a fault, and a creed: what the empire does wins or loses their trust,
/// and trust decides how much of the talent it gets. They grow old, quarrel and leave.
/// </summary>
public sealed partial class World
{
    public const int MaxSkill = 5, Candidates = 3, FaceKinds = 100_000;

    public Person? Seated(int empire, int seat) { foreach (var p in Empires[empire].People) if (p.Seat == seat) return p; return null; }
    public TalentDef TalentOf(Person p) => Content.Seats[p.Seat].Talents[p.Talent];
    /// <summary>What a person adds to the empire today; the fault does not depend on trust.</summary>
    public int Gives(int empire, Person p) => TalentOf(p).Percent * p.Skill * (50 + p.Trust) * (Ruled(empire, State.Helm) ? 100 + StateOf(empire).Amount : 100) / 10_000;
    public int Age(Person p) => (Day - p.Born) / 360;
    /// <summary>What a WorldEvent carries of somebody who left.</summary>
    public static (int Species, int Face, Farewell Why) Gone(int b) => (b / 10 % 10, b / 100, (Farewell)(b % 10));

    private int PeopleBonus(int empire, Effect effect)
    {
        int sum = 0;
        foreach (var p in Empires[empire].People) { if (TalentOf(p).Effect == effect) sum += Gives(empire, p); if (p.Fault >= 0 && Content.Faults[p.Fault].Effect == effect) sum -= Content.Faults[p.Fault].Percent; }
        return sum;
    }

    private void Stir(int empire, Deed deed) { foreach (var p in Empires[empire].People) Move(p, Content.Creeds[p.Creed].Likes[(int)deed]); }
    private static void Move(Person p, int by) => p.Trust = Math.Clamp(p.Trust + by, 0, 100);

    // ---- orders --------------------------------------------------------------------------------------------------------------

    private Refusal Appoint(int me, int seat, int which, bool dry)
    {
        var e = Empires[me]; if (seat < 0 || seat >= Content.Seats.Length || which is < 0 or >= Candidates) return Refusal.BadTarget;
        if (Seated(me, seat) is not null) return Refusal.Busy; int n = 0; Person? chosen = null; foreach (var p in e.Hopefuls) if (p.Seat == seat && n++ == which) chosen = p;
        if (chosen is null) return Refusal.BadTarget; if (dry) return Refusal.None;
        TakeSeat(e, chosen); return Refusal.None;
    }

    private void TakeSeat(Empire e, Person p) { e.Hopefuls.RemoveAll(h => h.Seat == p.Seat); p.Since = Day; e.People.Add(p); e.Vacant[p.Seat] = 0; }

    private Refusal Dismiss(int me, int seat, bool dry)
    {
        if (seat < 0 || seat >= Content.Seats.Length || Seated(me, seat) is not { } p) return Refusal.BadTarget;
        if (Day - p.Since < R.PersonDays) return Refusal.Busy; if (dry) return Refusal.None;
        Leave(me, p, Farewell.Dismissed); foreach (var o in Empires[me].People) if (o.Creed == p.Creed) Move(o, -R.PersonGrudge); return Refusal.None;
    }

    /// <summary>0 for the first of the two, 1 for the second, 2 for neither.</summary>
    private Refusal TakeSide(int me, int side, bool dry)
    {
        var e = Empires[me]; if (e.Quarrel.A < 0 || side is < 0 or > 2) return Refusal.BadTarget; if (dry) return Refusal.None;
        var a = Seated(me, e.Quarrel.A)!; var b = Seated(me, e.Quarrel.B)!; EndQuarrel(e);
        if (side == 2) { Move(a, -R.QuarrelNeither); Move(b, -R.QuarrelNeither); return Refusal.None; }
        var (won, lost) = side == 0 ? (a, b) : (b, a); Move(won, R.QuarrelWon); Move(lost, -R.QuarrelLost); var boon = Content.Creeds[won.Creed].Boon;
        e.Boons.Add(new Boon { Effect = (int)boon.Effect, Percent = boon.Percent, Until = Day + R.QuarrelBoon }); return Refusal.None;
    }

    private void EndQuarrel(Empire e) { e.Quarrel.A = e.Quarrel.B = -1; e.Quarrel.Next = Day + R.QuarrelPause; }

    private void Leave(int id, Person p, Farewell why)
    {
        var e = Empires[id]; e.People.Remove(p); if (e.Quarrel.A == p.Seat || e.Quarrel.B == p.Seat) EndQuarrel(e); Bereave(id);
        Events.Add(new(Day, EventKind.PersonLeft, id, p.Seat, p.Face * 100 + p.Species * 10 + (int)why));
    }

    // ---- month by month ------------------------------------------------------------------------------------------------------

    private void Govern(int id)
    {
        var e = Empires[id]; if (e.Vacant.Length == 0) e.Vacant = new int[Content.Seats.Length]; int month = Day / R.DaysPerMonth;
        foreach (var p in e.People.ToArray())
        {
            if (p.Trust == 0) { Leave(id, p, Farewell.Anger); continue; }
            if (Day >= p.Until) { Leave(id, p, Farewell.Age); continue; }
            if (month % R.TrustFade == 0) p.Trust -= Math.Sign(p.Trust - 50);
            if (p.Skill < MaxSkill && (p.Merit += 50 + p.Trust) >= R.PersonMerit) { p.Merit = 0; p.Skill++; Events.Add(new(Day, EventKind.PersonGrew, id, p.Seat, p.Skill)); }
        }
        for (int s = 0; s < Content.Seats.Length; s++)
        {
            if (Day < Content.Seats[s].Opens || Seated(id, s) is not null) continue;
            if (e.Vacant[s] == 0) { e.Vacant[s] = Day; for (int i = 0; i < Candidates; i++) e.Hopefuls.Add(Hopeful(id, s, i)); Events.Add(new(Day, EventKind.SeatOpen, id, s)); }
            else if (Day - e.Vacant[s] >= R.SeatDays) TakeSeat(e, e.Hopefuls.Find(p => p.Seat == s)!); // nobody decided, so whoever came first sits down
        }
        var q = e.Quarrel; if (q.A >= 0) { if (Day >= q.Until) TakeSide(id, 2, dry: false); return; }
        if (Day < q.Next || month % 12 != 0) return;
        foreach (var a in e.People) foreach (var b in e.People)
            if (a.Seat < b.Seat && (int)Content.Creeds[a.Creed].Rival == b.Creed && Day - Math.Max(a.Since, b.Since) >= R.PersonDays)
            { q.A = a.Seat; q.B = b.Seat; q.Until = Day + R.QuarrelDays; Events.Add(new(Day, EventKind.Quarrelled, id, q.A, q.B)); return; }
    }

    /// <summary>Somebody who would take a chair. The three of a chair never share a talent, and whoever is best at the start has a fault.</summary>
    private Person Hopeful(int id, int seat, int which)
    {
        int Roll(int what, int from, int to) => Rng.Range(Seed, Rng.Flow.Person, id * 100_000L + seat * 1000 + which * 100 + what, Day, from, to);
        int talents = Content.Seats[seat].Talents.Length, talent = (Rng.Range(Seed, Rng.Flow.Person, id * 100_000L + seat * 1000 + 999, Day, 0, talents - 1) + which) % talents, skill = Roll(1, 1, 3), age = Roll(2, R.PersonYoung, R.PersonOld), fault = -1;
        if (skill == 3 || (skill == 2 && Roll(3, 0, 1) == 0)) { fault = Roll(4, 0, Content.Faults.Length - 1); if (Content.Faults[fault].Effect == Content.Seats[seat].Talents[talent].Effect) fault = (fault + 1) % Content.Faults.Length; }
        return new Person
        {
            Species = SomeSpecies(id, Roll(5, 0, 999)), Face = Roll(6, 0, FaceKinds - 1), Seat = seat, Talent = talent, Fault = fault, Creed = Roll(7, 0, Content.Creeds.Length - 1), Skill = skill,
            Born = Day - age * 360 - Roll(8, 0, 359), Until = Day + (Roll(9, R.PersonLeast, R.PersonMost) - age) * 360,
        };
    }

    /// <summary>One of the species that live in the empire, by how many they are: subjects sit at the table too.</summary>
    private int SomeSpecies(int id, int thousandth)
    {
        var people = new long[Content.Species.Length]; long all = 0; foreach (var c in Colonies) if (c.Owner == id) foreach (var g in c.Pops) { people[g.Species] += g.Amount; all += g.Amount; }
        long at = all * thousandth / 1000; for (int s = 0; s < people.Length; s++) if ((at -= people[s]) < 0) return s;
        return Empires[id].Species;
    }
}
