namespace Space4X.Sim;

/// <summary>What a war is fought for. Whoever begins it says it out loud, and it ends when that has been reached.</summary>
public enum Aim
{
    /// <summary>Some systems of the enemy, named one by one.</summary>
    Border,
    /// <summary>A part of what the other earns, for years.</summary>
    Tribute,
    /// <summary>The other begins no war, against anybody, for years.</summary>
    Silence,
}

/// <param name="Systems">Border: how many systems it can name.</param>
/// <param name="Percent">Percent of what the loser held that has to be taken to win; 0 when the named systems decide.</param>
/// <param name="Amount">Tribute: percent of its power and ore.</param>
/// <param name="Days">How long the treaty lasts.</param>
public sealed record AimDef(Aim Id, int Systems, int Percent, int Amount, int Days);

/// <summary>What an empire wants from the war it has begun against another.</summary>
public sealed class Goal : ISynced
{
    public int Against, Aim; public List<int> Systems = [];
    public void Sync(Archive a) { a.Sync(ref Against); a.Sync(ref Aim); a.Sync(Systems); }
}

/// <summary>How a war ended. Winner is -1 when nobody got what it wanted: then only the systems that changed hands are signed over. Broken: the day on which one of them began another war, or 0.</summary>
public sealed class Treaty : ISynced
{
    public int Winner = -1, A, B, Aim = -1, Since, Until, Broken; public List<int> Systems = [];
    public int Loser => Winner < 0 ? -1 : Winner == A ? B : A;
    public bool Between(int a, int b) => (A == a && B == b) || (A == b && B == a);
    public void Sync(Archive a) { a.Sync(ref Winner); a.Sync(ref A); a.Sync(ref B); a.Sync(ref Aim); a.Sync(ref Since); a.Sync(ref Until); a.Sync(ref Broken); a.Sync(Systems); }
}

/// <summary>Wars that leave a mark: a reason said aloud, a treaty that lasts, and systems that carry the scars and the wrecks of what happened there.</summary>
public sealed partial class World
{
    public List<Treaty> Treaties = [];

    public Goal? GoalOf(int empire, int against) { foreach (var g in Empires[empire].Goals) if (g.Against == against) return g; return null; }
    public bool Stands(Treaty t) => t.Broken == 0 && Day < t.Until;
    /// <summary>The treaty in force between two empires, or null.</summary>
    public Treaty? TreatyOf(int a, int b) { for (int i = Treaties.Count - 1; i >= 0; i--) if (Treaties[i].Between(a, b) && Stands(Treaties[i])) return Treaties[i]; return null; }
    /// <summary>The day until which an empire may begin no war, or 0.</summary>
    public int SilentUntil(int empire) { int day = 0; foreach (var t in Treaties) if (t.Aim == (int)Aim.Silence && t.Loser == empire && Stands(t)) day = Math.Max(day, t.Until); return day; }
    /// <summary>Percent of its power and ore that an empire pays to another.</summary>
    public int TributeOf(int loser, int winner) { foreach (var t in Treaties) if (t.Aim == (int)Aim.Tribute && t.Loser == loser && t.Winner == winner && Stands(t)) return Content.Aims[(int)Aim.Tribute].Amount; return 0; }

    /// <summary>Whether an empire has signed a system away, in a treaty or in a bargain, and the years of it are not over.</summary>
    public bool SignedAway(int system, int by) => Systems[system] is { Signed: > 0 } s && s.From == by && Day < s.Signed + R.SignedDays;

    /// <summary>Whether an empire may besiege a system of an enemy. What it has signed away it can only take back by saying so: in a war for the border that names it, from whoever wears the crown, or where a Threshold is being built.</summary>
    public bool MayBesiege(int system, int by) => !SignedAway(system, by) || Systems[system].Owner is var o && (o < 0 || Empires[o].Reign > 0 || Empires[o].Work.At == system || Empires[o].Work.Anchors.Contains(system) || GoalOf(by, o) is { } g && g.Systems.Contains(system));

    /// <summary>The systems that a war for the border would ask for: the named one, or the best on the border, and its best neighbours. Empty when nothing can be asked.</summary>
    public List<int> Named(int me, int other, int first = -1)
    {
        var l = new List<int>(); int seat = SystemOf(Empires[other].Capital), most = Content.Aims[(int)Aim.Border].Systems;
        long Worth(int s) { long n = 40 - JumpsFromCapital(me, s); foreach (int p in Systems[s].Planets) if (Planets[p].Colony >= 0) n += 30 + Colonies[Planets[p].Colony].Population / 1000; return SignedAway(s, me) ? n / 4 : n; }
        if (first >= 0) { if (Systems[first].Owner != other || first == seat) return l; l.Add(first); }
        while (l.Count < most)
        {
            int best = -1; long worth = long.MinValue;
            for (int s = 0; s < Systems.Count; s++)
                if (Systems[s].Owner == other && s != seat && !l.Contains(s) && Systems[s].Lanes.Exists(v => Systems[v].Owner == me || l.Contains(v)) && Worth(s) is var n && n > worth) { best = s; worth = n; }
            if (best < 0) break; l.Add(best);
        }
        return l;
    }

    /// <summary>Whether a war can be declared for this. <paramref name="first"/> is 1 + the system that a war for the border is about, or 0 for the best one.</summary>
    public Refusal MayAsk(int me, int other, int aim, int first) =>
        aim < 0 || aim >= Content.Aims.Length || first < 0 || first > Systems.Count ? Refusal.BadTarget : aim == (int)Aim.Border && Named(me, other, first - 1).Count == 0 ? Refusal.OutOfReach : Refusal.None;

    /// <summary>What an empire asks for when somebody else brought it into the war.</summary>
    private int UsualAim(int me, int other) => Named(me, other).Count > 0 ? (int)Aim.Border : (int)Aim.Tribute;

    private void SetGoal(int me, int other, int aim, int first)
    {
        Empires[me].Goals.RemoveAll(g => g.Against == other);
        Empires[me].Goals.Add(new Goal { Against = other, Aim = aim, Systems = aim == (int)Aim.Border ? Named(me, other, first - 1) : [] });
        if (GoalOf(other, me) is null && Empires[other].Parent != me) Empires[other].Goals.Add(new Goal { Against = me, Aim = (int)Aim.Tribute }); // whoever is attacked and wins gets paid
    }

    /// <summary>Systems that must be taken from the other to win, for the wars that are not about named ones.</summary>
    public int GoalNeeds(Goal g, int me) => g.Aim == (int)Aim.Border ? g.Systems.Count : Math.Max(2, Empires[g.Against].Stake[me] * Content.Aims[g.Aim].Percent / 100);
    /// <summary>How many of them it has.</summary>
    public int GoalHas(Goal g, int me) { if (g.Aim != (int)Aim.Border) return Empires[g.Against].Lost[me]; int n = 0; foreach (int s in g.Systems) if (Systems[s].Owner == me) n++; return n; }

    private void CheckGoal(int me, int other) { if (AtWar(me, other) && GoalOf(me, other) is { } g && GoalHas(g, me) >= GoalNeeds(g, me)) MakePeace(me, other, me); }

    /// <summary>Writes down how a war ended: who won, what for, and which systems are signed over. Called while the war is still on.</summary>
    private void Sign(int a, int b, int winner)
    {
        int since = Empires[a].Since[b], loser = winner == a ? b : a; var goal = winner < 0 ? null : GoalOf(winner, loser);
        if (goal is { Aim: (int)Aim.Border }) foreach (int s in goal.Systems) if (Systems[s].Owner == loser && s != SystemOf(Empires[loser].Capital)) { Pass(s, winner); Empires[loser].Finds.RemoveAll(f => f.System == s); } // the rest of what was asked for is handed over at the table
        var t = new Treaty { A = a, B = b, Winner = winner, Aim = winner < 0 ? -1 : goal?.Aim ?? (int)Aim.Tribute, Since = Day };
        t.Until = Day + (t.Aim < 0 ? R.TruceDays : Content.Aims[t.Aim].Days);
        for (int i = 0; i < Systems.Count; i++) if (Systems[i] is var s && s.Fell >= since && s.Fell > 0 && ((s.Owner == a && s.From == b) || (s.Owner == b && s.From == a))) { s.Signed = Day; t.Systems.Add(i); }
        if (winner < 0 && t.Systems.Count == 0) return; // nothing happened, nothing to write down
        foreach (var old in Treaties) if (old.Between(a, b) && Stands(old)) old.Broken = Day; // the new one takes its place
        Treaties.Add(t); Events.Add(new(Day, EventKind.TreatySigned, winner < 0 ? a : winner, winner < 0 ? b : loser, t.Aim));
    }

    /// <summary>Beginning a war in the years of a treaty is breaking a word, and everybody hears of it. Nobody minds when it stops somebody who is about to win.</summary>
    private void BreakTreaty(int me, int other)
    {
        if (TreatyOf(me, other) is not { } t) return; t.Broken = Day; if (Exposed(other, me)) return; Events.Add(new(Day, EventKind.TreatyBroken, me, other));
        for (int o = 0; o < Empires.Count; o++) if (o != me && Empires[o].Alive) Think(o, me, -R.BreakRegard);
    }

    private void PayTribute(int id)
    {
        for (int o = 0; o < Empires.Count; o++) if (o != id && Empires[o].Alive && TributeOf(id, o) is > 0 and var part)
            foreach (var r in (ReadOnlySpan<Res>)[Res.Power, Res.Ore]) if (Math.Min(Empires[id].Stock[(int)r], Empires[id].Income[(int)r] * part / 100) is > 0 and var n) { Gain(Empires[id], r, -n); Gain(Empires[o], r, n); }
    }

    /// <summary>Percent of what is made in a system that its scars take away.</summary>
    public int ScarCost(int system) => Systems[system].Scar * R.ScarCost / 1000;
    private void Scar(int system, int by) => Systems[system].Scar = Math.Min(1000, Systems[system].Scar + by);
    /// <summary>Once a month: what was destroyed is built again, but never while the guns are there. The wrecks stay for ever.</summary>
    private void Heal() { foreach (var s in Systems) if (s.Scar > 0 && s.SiegeBy < 0) s.Scar = Math.Max(0, s.Scar - R.ScarFade); }
}
