namespace Space4X.Sim;

/// <summary>What the Moot can decide. It binds everybody, also those who voted against it.</summary>
public enum Motion
{
    /// <summary>In peace every border is open, and partners trade more.</summary>
    OpenRoads,
    /// <summary>What another empire knows is cheaper to learn.</summary>
    SharedArchives,
    /// <summary>Every month a part of all stores of power and ore is shared out in equal parts.</summary>
    CommonChest,
    /// <summary>Warships cost more.</summary>
    DearShips,
    /// <summary>Nobody begins a war.</summary>
    LongTruce,
    /// <summary>One empire earns less power and ore and nobody trades with it.</summary>
    Sanction,
    /// <summary>Every stage of a Threshold costs more.</summary>
    SlowGate,
    /// <summary>Everybody hits the duskwings harder.</summary>
    CommonShield,
}

/// <param name="Amount">Percent, by the text of each <see cref="Motion"/>.</param>
/// <param name="Days">How long it is in force.</param>
public sealed record MotionDef(Motion Id, int Amount, int Days);

public enum MootStage { Unborn, Resting, Calling, Voting, Closed }

public sealed class Law : ISynced
{
    public int Motion, Target = -1, Until;
    public void Sync(Archive a) { a.Sync(ref Motion); a.Sync(ref Target); a.Sync(ref Until); }
}

/// <summary>The Moot: the table of all empires.</summary>
public sealed class Moot : ISynced
{
    public int Stage, Since, Chair = -1, Seat = -1, Motion = -1, Target = -1; public List<Law> Laws = []; public int[] Rests = []; // for each motion, the day until which nobody wants to hear of it
    public void Sync(Archive a) { a.Sync(ref Stage); a.Sync(ref Since); a.Sync(ref Chair); a.Sync(ref Seat); a.Sync(ref Motion); a.Sync(ref Target); a.Sync(Laws); a.Sync(ref Rests); }
}

/// <summary>
/// The Moot meets once the empires know each other. The chair goes round; whoever has it puts one motion to the vote, and then there is a year to talk, and to buy votes.
/// The bigger an empire the louder its voice, but never louder than half of all the others together.
/// </summary>
public sealed partial class World
{
    public const int Yes = 1, No = 2, LeastMoot = 3;
    public readonly Moot Moot = new();

    public bool Voting => Moot.Stage == (int)MootStage.Voting;
    public bool Meeting => Moot.Stage is > (int)MootStage.Unborn and < (int)MootStage.Closed;
    public bool InForce(Motion m, int target = -1) { foreach (var l in Moot.Laws) if (l.Motion == (int)m && l.Target == target) return true; return false; }
    /// <summary>Percent of a law that is in force, or 0.</summary>
    public int Law(Motion m, int target = -1) => Moot.Laws.Count > 0 && InForce(m, target) ? Content.Motions[(int)m].Amount : 0;

    private int Loudness(int empire) => Empires[empire].Alive ? 10 + Holds(empire) + TechLevels(empire) / 2 : 0;
    /// <summary>What the vote of each empire counts.</summary>
    public int[] Voices()
    {
        var raw = new int[Empires.Count]; int all = 0; for (int i = 0; i < raw.Length; i++) all += raw[i] = Loudness(i);
        var v = new int[raw.Length]; for (int i = 0; i < v.Length; i++) v[i] = Math.Min(raw[i], (all - raw[i]) / 2); return v;
    }
    /// <summary>Voices for and against, as things stand.</summary>
    public (int For, int Against) Count() { var v = Voices(); int yes = 0, no = 0; for (int i = 0; i < v.Length; i++) if (Empires[i].Vote == Yes) yes += v[i]; else if (Empires[i].Vote == No) no += v[i]; return (yes, no); }

    /// <summary>Days until the next thing happens in the Moot.</summary>
    public int MootLeft => Math.Max(0, (MootStage)Moot.Stage switch { MootStage.Unborn => R.MootDay, MootStage.Resting => Moot.Since + R.MootRest, MootStage.Calling => Moot.Since + R.MootCall, MootStage.Voting => Moot.Since + R.MootVote, _ => Day } - Day);

    /// <summary>Days until a motion can be moved again after it has failed or its law has ended.</summary>
    public int MotionRests(int motion) => Moot.Rests.Length == 0 ? 0 : Math.Max(0, Moot.Rests[motion] - Day);
    private void Rest(int motion) { if (Moot.Rests.Length == 0) Moot.Rests = new int[Content.Motions.Length]; Moot.Rests[motion] = Day + R.MotionPause; }

    /// <summary>Whether the chair may put this to the vote.</summary>
    public Refusal CanMove(int me, int motion, int target)
    {
        if (motion < 0 || motion >= Content.Motions.Length) return Refusal.BadTarget; bool aimed = motion == (int)Motion.Sanction;
        if (aimed ? target < 0 || target >= Empires.Count || target == me || !Empires[target].Alive : target != -1) return Refusal.BadTarget;
        if (Moot.Stage != (int)MootStage.Calling || Moot.Chair != me) return Refusal.NotAllowed;
        if (InForce((Motion)motion, target) || MotionRests(motion) > 0) return Refusal.Busy; if (Moot.Laws.Count >= R.LawRoom) return Refusal.Full;
        return motion == (int)Motion.CommonShield && !SwarmAwake ? Refusal.NotAllowed : Refusal.None;
    }

    private Refusal Move(int me, int motion, int target, bool dry)
    {
        if (CanMove(me, motion, target) is var no && no != Refusal.None) return no; if (dry) return Refusal.None;
        Moot.Stage = (int)MootStage.Voting; Moot.Since = Day; Moot.Motion = motion; Moot.Target = target;
        foreach (var e in Empires) { e.Vote = 0; e.Pledged = false; } Empires[me].Vote = Yes; Empires[me].Pledged = true;
        Events.Add(new(Day, EventKind.MotionMoved, me, motion, target)); return Refusal.None;
    }

    private Refusal CastVote(int me, int vote, bool dry)
    {
        if (vote is < 0 or > No || !Voting) return Refusal.BadTarget; if (Empires[me].Pledged) return Refusal.NotAllowed;
        if (!dry) Empires[me].Vote = vote; return Refusal.None;
    }

    private void Convene()
    {
        var m = Moot; if (m.Stage == (int)MootStage.Closed) return;
        for (int i = m.Laws.Count - 1; i >= 0; i--) if (m.Laws[i].Until <= Day || (m.Laws[i].Target >= 0 && !Empires[m.Laws[i].Target].Alive)) EndLaw(i);
        int alive = 0; foreach (var e in Empires) if (e.Alive) alive++;
        if (alive < LeastMoot) { if (m.Stage != (int)MootStage.Unborn) { while (m.Laws.Count > 0) EndLaw(m.Laws.Count - 1); Adjourn(MootStage.Closed); Events.Add(new(Day, EventKind.MootClosed, -1, m.Seat)); } return; }
        switch ((MootStage)m.Stage)
        {
            case MootStage.Unborn: if (MootLeft == 0) { m.Seat = Middle(); m.Stage = (int)MootStage.Calling; m.Since = Day; m.Chair = NextChair(-1); Events.Add(new(Day, EventKind.MootOpened, -1, m.Seat)); Events.Add(new(Day, EventKind.ChairTaken, m.Chair, m.Seat)); } break;
            case MootStage.Resting: if (MootLeft == 0) { m.Stage = (int)MootStage.Calling; m.Since = Day; m.Chair = NextChair(m.Chair); Events.Add(new(Day, EventKind.ChairTaken, m.Chair, m.Seat)); } break;
            case MootStage.Calling: if (!Empires[m.Chair].Alive) m.Chair = NextChair(m.Chair); if (MootLeft == 0) Adjourn(MootStage.Resting); break; // whoever stays silent loses the turn
            case MootStage.Voting: if (m.Target >= 0 && !Empires[m.Target].Alive) Adjourn(MootStage.Resting); else if (MootLeft == 0) Decide(); break;
        }
    }

    private int NextChair(int after) { for (int i = 1; i <= Empires.Count; i++) if (Empires[(after + i) % Empires.Count].Alive) return (after + i) % Empires.Count; return -1; }

    private void Decide()
    {
        var m = Moot; var (yes, no) = Count(); bool passed = yes > no; int chair = m.Chair;
        for (int v = 0; v < Empires.Count; v++)
        {
            if (v == chair || !Empires[v].Alive || Empires[v].Vote == 0) continue; bool with = Empires[v].Vote == Yes;
            Think(chair, v, with ? R.VoteRegard : -R.VoteRegard); if (m.Target >= 0) Think(m.Target, v, with ? -2 * R.VoteRegard : R.VoteRegard);
        }
        if (m.Target >= 0) Think(m.Target, chair, -4 * R.VoteRegard);
        if (passed) m.Laws.Add(new Law { Motion = m.Motion, Target = m.Target, Until = Day + Content.Motions[m.Motion].Days });
        else Rest(m.Motion);
        Events.Add(new(Day, passed ? EventKind.MotionPassed : EventKind.MotionFailed, chair, m.Motion, m.Target)); Adjourn(MootStage.Resting);
    }

    private void Adjourn(MootStage to) { Moot.Stage = (int)to; Moot.Since = Day; Moot.Motion = Moot.Target = -1; foreach (var e in Empires) { e.Vote = 0; e.Pledged = false; } }

    private void EndLaw(int i)
    {
        var l = Moot.Laws[i]; Moot.Laws.RemoveAt(i); Rest(l.Motion); Events.Add(new(Day, EventKind.LawEnded, -1, l.Motion, l.Target));
        if (l.Motion == (int)Motion.OpenRoads) for (int e = 0; e < Empires.Count; e++) GoHome(e, e); // the borders close behind them
    }

    /// <summary>The Moot meets where the galaxy has its middle, away from every home.</summary>
    private int Middle()
    {
        long x = 0, y = 0; foreach (var s in Systems) { x += s.X; y += s.Y; } x /= Systems.Count; y /= Systems.Count; int best = -1; long near = long.MaxValue;
        for (int i = 0; i < Systems.Count; i++)
        {
            if (Empires.Exists(e => e.Alive && SystemOf(e.Capital) == i)) continue; long dx = Systems[i].X - x, dy = Systems[i].Y - y;
            if (dx * dx + dy * dy is var d && d < near) { near = d; best = i; }
        }
        return best;
    }

    /// <summary>What an empire puts into the chest each month of a resource.</summary>
    public long Dues(int empire, Res r) => Empires[empire].Stock[(int)r] * Law(Motion.CommonChest) / 1000;

    private void ShareOut()
    {
        if (!InForce(Motion.CommonChest)) return; int alive = 0; foreach (var e in Empires) if (e.Alive) alive++;
        foreach (var r in (ReadOnlySpan<Res>)[Res.Power, Res.Ore])
        {
            long chest = 0; for (int i = 0; i < Empires.Count; i++) if (Empires[i].Alive) { long due = Dues(i, r); Empires[i].Stock[(int)r] -= due; chest += due; }
            long each = chest / alive, rest = chest % alive; foreach (var e in Empires) if (e.Alive) e.Stock[(int)r] += each + (rest-- > 0 ? 1 : 0);
        }
    }

    private int LawBonus(int empire, Effect effect)
    {
        if (Moot.Laws.Count == 0) return 0;
        return effect switch
        {
            Effect.Borrow => Law(Motion.SharedArchives), Effect.ShipCost => -Law(Motion.DearShips),
            Effect.Power or Effect.Ore => -Law(Motion.Sanction, empire), _ => 0,
        };
    }
}
