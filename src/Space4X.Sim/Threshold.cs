namespace Space4X.Sim;

public enum Victory { Domination, Threshold }
/// <summary>The five stages of a Threshold, by what they ask for.</summary>
public enum WorkPart { Foundation, Anchors, Leave, Light, Opening }

/// <summary>What stops the work on a Threshold.</summary>
public enum Halt { None, Siege, Dusk, Anchor }

/// <summary>
/// The Threshold: a ring around a star that opens a way out of the galaxy, raised in five stages, and each one asks for something else. The foundation: ore. The anchors: three
/// of the maker's other systems. The leave: every other empire says yes or no. The light: power. The opening: years in which the whole galaxy can still stop it.
/// The first four then take the insight of the empire instead of its research. Everybody knows where it stands. Whoever loses the system loses the work, and the new owner keeps a part of it.
/// Holding most of the galaxy has an end like that too: the crown has to be worn for as long as the way has to stay open.
/// </summary>
public sealed partial class World
{
    /// <summary>The number that stands for the work in <see cref="CommandKind.Research"/>.</summary>
    public int WorkResearch => Content.Techs.Length;
    public bool Building(int empire) => Empires[empire].Work.At >= 0;

    private long WorkScale(int empire, long cost)
    {
        return cost * (100 + R.TechCostPerColonyPercent * Burden(empire)) / 100 * (100 + Law(Motion.SlowGate)) / 100;
    }

    /// <summary>Insight for one stage.</summary>
    public long WorkInsight(int empire) => WorkScale(empire, R.WorkInsight * 1000L);
    /// <summary>Ore for a stage that is paid in full. It always fits in the stores.</summary>
    public long WorkOre(int empire) => WorkScale(empire, R.WorkOre);
    /// <summary>Ore for one anchor: all of them together cost as much as a stage.</summary>
    public long AnchorOre(int empire) => WorkOre(empire) / R.WorkAnchors;

    /// <summary>What the next stage asks for before the work goes on. Who says no makes the third one dearer; who is asked and says yes, or nothing, does not.</summary>
    public (Res Res, long Amount) WorkPrice(int empire)
    {
        var w = Empires[empire].Work;
        return (WorkPart)w.Stage switch
        {
            WorkPart.Anchors => (Res.Ore, 0),
            WorkPart.Leave => (Res.Ore, WorkOre(empire) * w.Against.Count / Math.Max(1, Asked(empire))),
            WorkPart.Light => (Res.Power, WorkScale(empire, R.WorkPower)),
            _ => (Res.Ore, WorkOre(empire)),
        };
    }

    /// <summary>How many are asked for their leave.</summary>
    public int Asked(int empire) { int n = 0; for (int o = 0; o < Empires.Count; o++) if (o != empire && Empires[o].Alive) n++; return n; }

    /// <summary>Whether everybody has said something, or has had time to.</summary>
    public bool Heard(int empire)
    {
        var w = Empires[empire].Work; if (Day - w.Since >= R.LeaveDays) return true;
        for (int o = 0; o < Empires.Count; o++) if (o != empire && Empires[o].Alive && !w.For.Contains(o) && !w.Against.Contains(o)) return false;
        return true;
    }

    /// <summary>Whether an empire can still tell another what it thinks of its Threshold.</summary>
    public bool Asks(int maker, int whom) => maker != whom && Empires[whom].Alive && Empires[maker].Work is { At: >= 0, Stage: (int)WorkPart.Leave, Paid: false } w && !w.For.Contains(whom) && !w.Against.Contains(whom);

    /// <summary>Partners send their people, and so does whoever gave leave: percent of the insight that reaches the work.</summary>
    public int WorkPace(int empire)
    {
        int n = 100; for (int o = 0; o < Empires.Count; o++) n += R.WorkPartnerPercent * Trust(empire, o) / 100;
        foreach (int o in Empires[empire].Work.For) if (Empires[o].Alive) n += R.LeavePace;
        return n;
    }

    /// <summary>What whoever gives leave learns meanwhile: percent of insight.</summary>
    private int LeaveBonus(int empire) { int n = 0; foreach (var e in Empires) if (e.Work.For.Contains(empire)) n += R.LeaveInsight; return n; }

    /// <summary>Whether all anchors of a Threshold are in place.</summary>
    public bool Moored(int empire) => Empires[empire].Work.Anchors.Count >= R.WorkAnchors;

    /// <summary>Nobody works under fire, on a star that is being drunk or on a ring that is loose.</summary>
    public Halt Halted(int empire)
    {
        var w = Empires[empire].Work; if (w.At < 0) return Halt.None;
        if (Systems[w.At].SiegeBy >= 0) return Halt.Siege; if (FedOn(w.At)) return Halt.Dusk;
        return w.Stage >= (int)WorkPart.Anchors && (!Moored(empire) || w.Anchors.Exists(s => Systems[s].SiegeBy >= 0)) ? Halt.Anchor : Halt.None;
    }

    /// <summary>The way is open and only has to stay so.</summary>
    public bool Opening(int empire) => Empires[empire].Work is { At: >= 0, Stage: (int)WorkPart.Opening, Paid: true };

    /// <summary>No truce and no law protects whoever is about to win from anybody, nor whoever builds a Threshold from those who said no.</summary>
    public bool Exposed(int empire, int to) => Winner < 0 && (Empires[empire].Reign > 0 || Opening(empire) || Empires[empire].Work.Against.Contains(to));

    public int TechLevels(int empire) { int n = 0; foreach (int l in Empires[empire].Techs) n += l; return n; }

    /// <summary>Nobody knows that there is a way out before something comes in by it.</summary>
    public bool WayKnown => Swarm.Stage != (int)SwarmStage.Asleep;

    private Refusal BeginWork(int me, int system, bool dry)
    {
        var e = Empires[me];
        if (system < 0 || system >= Systems.Count) return Refusal.BadTarget;
        if (Systems[system].Owner != me) return Refusal.NotYours;
        if (e.Work.At >= 0) return Refusal.Busy;
        if (!Systems[system].Planets.Exists(p => Planets[p].Colony >= 0)) return Refusal.BadTarget;
        if (TechLevels(me) < R.WorkTechs || !WayKnown) return Refusal.NotAllowed;
        if (!Pay(e, WorkOre(me), dry)) return Refusal.NoFunds;
        if (dry) return Refusal.None;
        e.Work = new Work { At = system, Paid = true };
        Events.Add(new(Day, EventKind.WorkBegun, me, system)); return Refusal.None;
    }

    /// <summary>Whether a system can hold an anchor: far enough from the ring to pull at it.</summary>
    private Refusal MayAnchor(int me, int system, int[]? far = null)
    {
        var w = Empires[me].Work; if (w.At < 0 || system < 0 || system >= Systems.Count) return Refusal.BadTarget;
        if (Systems[system].Owner != me) return Refusal.NotYours;
        if (w.Stage < (int)WorkPart.Anchors) return Refusal.NotAllowed;
        if (Moored(me)) return Refusal.Full;
        if (w.Anchors.Contains(system) || (far ?? Jumps(w.At))[system] < R.AnchorJumps) return Refusal.BadTarget;
        return Systems[system].SiegeBy >= 0 ? Refusal.NotAllowed : Refusal.None;
    }

    private Refusal SetAnchor(int me, int system, bool dry)
    {
        if (MayAnchor(me, system) is var no && no != Refusal.None) return no;
        var e = Empires[me]; if (!Pay(e, AnchorOre(me), dry)) return Refusal.NoFunds; if (dry) return Refusal.None;
        e.Work.Anchors.Add(system); Events.Add(new(Day, EventKind.AnchorSet, me, system, e.Work.Anchors.Count));
        if (e.Work.Stage == (int)WorkPart.Anchors && Moored(me)) e.Work.Paid = true;
        return Refusal.None;
    }

    /// <summary>Systems of an empire where an anchor could stand if the ring were at <paramref name="ring"/>.</summary>
    public int AnchorRoom(int empire, int ring) { var far = Jumps(ring); int n = 0; for (int s = 0; s < Systems.Count; s++) if (Systems[s].Owner == empire && far[s] >= R.AnchorJumps && far[s] < 99) n++; return n; }

    /// <summary>Where an anchor is hardest to reach for the others, or -1.</summary>
    public int BestAnchor(int me)
    {
        if (Empires[me].Work.At < 0) return -1;
        var ring = Jumps(Empires[me].Work.At); var far = new int[Systems.Count]; Array.Fill(far, 99); var q = new Queue<int>();
        for (int s = 0; s < Systems.Count; s++) if (Systems[s].Owner != me && Systems[s].Owner >= 0) { far[s] = 0; q.Enqueue(s); }
        while (q.TryDequeue(out int u)) foreach (int v in Systems[u].Lanes) if (far[v] == 99) { far[v] = far[u] + 1; q.Enqueue(v); }
        int best = -1; for (int s = 0; s < Systems.Count; s++) if (MayAnchor(me, s, ring) == Refusal.None && (best < 0 || far[s] > far[best])) best = s;
        return best;
    }

    private Refusal GiveLeave(int me, int maker, int answer, bool dry)
    {
        if (maker < 0 || maker >= Empires.Count || answer is not (Yes or No) || !Asks(maker, me)) return Refusal.BadTarget; if (dry) return Refusal.None;
        var w = Empires[maker].Work; (answer == Yes ? w.For : w.Against).Add(me); Think(maker, me, answer == Yes ? R.LeaveRegard : -R.LeaveRegard);
        Events.Add(new(Day, answer == Yes ? EventKind.LeaveGiven : EventKind.LeaveRefused, me, maker, w.At)); return Refusal.None;
    }

    private Refusal RaiseWork(int me, bool dry)
    {
        var e = Empires[me]; var w = e.Work;
        if (w.At < 0) return Refusal.BadTarget;
        if (w.Paid || w.Stage >= R.WorkStages) return Refusal.Busy;
        if (w.Stage >= (int)WorkPart.Anchors && !Moored(me)) return Refusal.NotAllowed;
        if (w.Stage == (int)WorkPart.Leave && !Heard(me)) return Refusal.Busy;
        var (res, price) = WorkPrice(me); if (e.Stock[(int)res] < price) return Refusal.NoFunds; if (dry) return Refusal.None;
        e.Stock[(int)res] -= price; w.Paid = true; if (Opening(me)) Events.Add(new(Day, EventKind.WayOpening, me, w.At));
        return Refusal.None;
    }

    private void CompleteStage(int me)
    {
        var w = Empires[me].Work; w.Stage++; w.Paid = false; w.Held = 0;
        Events.Add(new(Day, EventKind.WorkStage, me, w.At, w.Stage));
        if (w.Stage == (int)WorkPart.Anchors && Moored(me)) w.Paid = true;
        if (w.Stage == (int)WorkPart.Leave) { w.Since = Day; w.For.Clear(); w.Against.Clear(); Events.Add(new(Day, EventKind.LeaveAsked, me, w.At)); }
        if (w.Stage >= R.WorkStages && Winner < 0) Win(me, Victory.Threshold);
    }

    /// <summary>A month in which the way is open. It counts only while nobody stops it.</summary>
    private void HoldOpen(int me)
    {
        if (!Opening(me) || Halted(me) != Halt.None) return;
        var w = Empires[me].Work; w.Held += R.DaysPerMonth; if (w.Held >= R.HoldDays) CompleteStage(me);
    }

    private void Win(int empire, Victory way) { Winner = empire; WonBy = (int)way; Events.Add(new(Day, EventKind.Victory, empire, -1, (int)way)); }

    /// <summary>A system changes hands. The conqueror of the ring goes on with it if it has none of its own, two stages behind and without its anchors; an anchor is gone for both.</summary>
    private void LoseWork(int system, int old, int by)
    {
        var w = Empires[old].Work; if (w.Anchors.Remove(system)) { Events.Add(new(Day, EventKind.AnchorLost, old, system, by)); if (w.Stage == (int)WorkPart.Anchors) { w.Paid = false; if (Empires[old].Research == WorkResearch) Empires[old].Research = -1; } }
        if (w.At != system) return;
        int stage = w.Stage; DropWork(old); Events.Add(new(Day, EventKind.WorkLost, old, system, by));
        if (by >= 0 && Empires[by].Work.At < 0)
        {
            var n = Empires[by].Work = new Work { At = system, Stage = Math.Max(0, Math.Min(stage, R.WorkStages - 1) - 2), Since = Day };
            if (n.Stage == (int)WorkPart.Leave) Events.Add(new(Day, EventKind.LeaveAsked, by, system)); // nobody has given leave to this one
        }
    }

    private void DropWork(int empire)
    {
        var e = Empires[empire]; e.Work = new Work(); if (e.Research == WorkResearch) { e.Research = -1; e.Progress = 0; }
    }

    /// <summary>
    /// Whoever holds most of the galaxy wears the crown, and wins when it has worn it long enough. While the duskwings are awake nobody counts the days.
    /// The last one alive has nobody to wait for.
    /// </summary>
    private void CheckVictory()
    {
        var owned = new int[Empires.Count]; int alive = 0, last = -1;
        foreach (var s in Systems) if (s.Owner >= 0) owned[s.Owner]++;
        for (int i = 0; i < Empires.Count; i++) if (Empires[i].Alive) { alive++; last = i; }
        if (alive == 1 && Empires.Count > 1) { Win(last, Victory.Domination); return; }
        for (int i = 0; i < owned.Length; i++)
        {
            var e = Empires[i]; bool most = e.Alive && owned[i] * 100 >= Systems.Count * R.DominationPercent;
            if (!most) { if (e.Reign > 0) { e.Reign = 0; Events.Add(new(Day, EventKind.CrownLost, i, -1)); } continue; }
            if (SwarmAwake) continue; if (e.Reign == 0) Events.Add(new(Day, EventKind.CrownTaken, i, -1));
            e.Reign += R.DaysPerMonth; if (e.Reign >= R.HoldDays) { Win(i, Victory.Domination); return; }
        }
    }
}
