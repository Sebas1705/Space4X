namespace Space4X.Sim;

public enum Victory { Domination, Threshold }

/// <summary>
/// The Threshold: a ring around a star that opens a way out of the galaxy. It is raised in stages; each one is paid in ore and then takes the insight of the empire
/// instead of its research. Everybody knows where it stands. Who completes it wins; who loses the system loses the work, and the new owner keeps a part of it.
/// </summary>
public sealed partial class World
{
    /// <summary>The number that stands for the work in <see cref="CommandKind.Research"/>.</summary>
    public int WorkResearch => Content.Techs.Length;
    public bool Building(int empire) => Empires[empire].Work.At >= 0;

    private long WorkScale(int empire, long cost)
    {
        int colonies = 0; foreach (var c in Colonies) if (c.Owner == empire) colonies++;
        return cost * (100 + R.TechCostPerColonyPercent * Math.Max(0, colonies - 1)) / 100;
    }

    /// <summary>Insight for one stage.</summary>
    public long WorkInsight(int empire) => WorkScale(empire, R.WorkInsight * 1000L);
    /// <summary>Ore for one stage. It always fits in the stores.</summary>
    public long WorkOre(int empire) => WorkScale(empire, R.WorkOre);

    /// <summary>Partners send their people too: percent of the insight that reaches the work.</summary>
    public int WorkPace(int empire)
    {
        int n = 100; for (int o = 0; o < Empires.Count; o++) n += R.WorkPartnerPercent * Trust(empire, o) / 100;
        return n;
    }

    public int TechLevels(int empire) { int n = 0; foreach (int l in Empires[empire].Techs) n += l; return n; }

    private Refusal BeginWork(int me, int system, bool dry)
    {
        var e = Empires[me];
        if (system < 0 || system >= Systems.Count) return Refusal.BadTarget;
        if (Systems[system].Owner != me) return Refusal.NotYours;
        if (e.Work.At >= 0) return Refusal.Busy;
        if (!Systems[system].Planets.Exists(p => Planets[p].Colony >= 0)) return Refusal.BadTarget;
        if (TechLevels(me) < R.WorkTechs) return Refusal.NotAllowed;
        if (!Pay(e, WorkOre(me), dry)) return Refusal.NoFunds;
        if (dry) return Refusal.None;
        e.Work.At = system; e.Work.Stage = 0; e.Work.Paid = true;
        Events.Add(new(Day, EventKind.WorkBegun, me, system)); return Refusal.None;
    }

    private Refusal RaiseWork(int me, bool dry)
    {
        var e = Empires[me];
        if (e.Work.At < 0) return Refusal.BadTarget;
        if (e.Work.Paid || e.Work.Stage >= R.WorkStages) return Refusal.Busy;
        if (!Pay(e, WorkOre(me), dry)) return Refusal.NoFunds;
        if (!dry) e.Work.Paid = true;
        return Refusal.None;
    }

    private void CompleteStage(int me)
    {
        var w = Empires[me].Work; w.Stage++; w.Paid = false;
        Events.Add(new(Day, EventKind.WorkStage, me, w.At, w.Stage));
        if (w.Stage >= R.WorkStages && Winner < 0) Win(me, Victory.Threshold);
    }

    private void Win(int empire, Victory way) { Winner = empire; WonBy = (int)way; Events.Add(new(Day, EventKind.Victory, empire, -1, (int)way)); }

    /// <summary>The conqueror of the site goes on with it if it has none of its own, two stages behind.</summary>
    private void LoseWork(int system, int old, int by)
    {
        var w = Empires[old].Work; if (w.At != system) return;
        int stage = w.Stage; DropWork(old); Events.Add(new(Day, EventKind.WorkLost, old, system, by));
        if (by >= 0 && Empires[by].Work.At < 0) { var n = Empires[by].Work; n.At = system; n.Stage = Math.Max(0, Math.Min(stage, R.WorkStages - 1) - 2); n.Paid = false; }
    }

    private void DropWork(int empire)
    {
        var e = Empires[empire]; e.Work = new Work(); if (e.Research == WorkResearch) { e.Research = -1; e.Progress = 0; }
    }
}
