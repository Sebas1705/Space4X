namespace Space4X.Sim;

/// <summary>How an empire is ruled. Each one changes a rule of the game and asks for something in return.</summary>
public enum State
{
    /// <summary>One voice: the talents of the people at the table count for more, and whoever goes leaves a hole.</summary>
    Helm,
    /// <summary>Everybody has a chair: regions are calmer and there is room for one more partner, but it never begins a war.</summary>
    Round,
    /// <summary>What is saved earns interest; ships are dear.</summary>
    Ledger,
    /// <summary>What it conquers pays and its truces are short; a long peace makes it restless.</summary>
    Watch,
}

/// <param name="Amount">Helm: percent more of each talent. Round: points less of pressure in the regions. Ledger: thousandths of the stores earned each month. Watch: ore for each system taken, and as much again for each colony there.</param>
/// <param name="Price">Helm: stability lost when somebody leaves the table. Watch: stability lost in a long peace. The others pay with their gifts or with a rule.</param>
/// <param name="Creed">Who likes to live like this.</param>
/// <param name="Gifts">What it adds or, below zero, takes away.</param>
public sealed record StateDef(State Id, Creed Creed, int Amount, int Price, TalentDef[] Gifts);

public sealed partial class World
{
    public StateDef StateOf(int empire) => Content.States[Empires[empire].State];
    /// <summary>Between two ways of ruling there is a time without either.</summary>
    public bool Settled(int empire) => Day >= Empires[empire].Settled;
    public bool Ruled(int empire, State by) => Empires[empire].State == (int)by && Settled(empire);
    /// <summary>The first day on which an empire may change again how it is ruled.</summary>
    public int NextReform(int empire) => Empires[empire].Settled + R.StateDays;
    /// <summary>Days between two wars with the same empire that this one begins. A Watch waits half as long.</summary>
    public int Truce(int empire) => R.TruceDays / (Ruled(empire, State.Watch) ? 2 : 1);
    public int PactRoom(int empire) => MaxPacts + (Ruled(empire, State.Round) ? 1 : 0);

    /// <summary>Days of peace that a Watch still bears: 0 when it is restless, -1 when it is at war or peace does not matter.</summary>
    public int PeaceLeft(int empire)
    {
        if (!Ruled(empire, State.Watch)) return -1; var e = Empires[empire]; int last = e.Settled;
        for (int o = 0; o < Empires.Count; o++) { if (e.AtWar[o]) return -1; last = Math.Max(last, e.Since[o]); }
        return Math.Max(0, R.StatePeace - (Day - last));
    }
    public bool Restless(int empire) => PeaceLeft(empire) == 0;

    /// <summary>What the stores of a Ledger earn in a month.</summary>
    public long Interest(int empire, Res r) => r is Res.Power or Res.Ore && Ruled(empire, State.Ledger) ? Empires[empire].Stock[(int)r] * StateOf(empire).Amount / 1000 : 0;

    private int StateBonus(int empire, Effect effect)
    {
        if (!Settled(empire)) return effect == Effect.Stability ? -R.StateUnrest : 0;
        var s = StateOf(empire); int sum = 0; foreach (var g in s.Gifts) if (g.Effect == effect) sum += g.Percent;
        return effect == Effect.Stability && s.Id == State.Watch && Restless(empire) ? sum - s.Price : sum;
    }

    private Refusal Reform(int me, int to, bool dry)
    {
        var e = Empires[me]; if (to < 0 || to >= Content.States.Length || to == e.State) return Refusal.BadTarget;
        if (Array.IndexOf(e.AtWar, true) >= 0) return Refusal.NotAllowed; if (Day < NextReform(me)) return Refusal.Busy; if (dry) return Refusal.None;
        e.State = to; e.Settled = Day + R.StateChange; var creed = Content.Creeds[(int)Content.States[to].Creed];
        foreach (var p in e.People) if (p.Creed == (int)creed.Id) Move(p, R.QuarrelWon); else if (p.Creed == (int)creed.Rival) Move(p, -R.QuarrelLost);
        Events.Add(new(Day, EventKind.Reformed, me, to)); return Refusal.None;
    }

    /// <summary>Somebody has left the table of a Helm.</summary>
    private void Bereave(int empire)
    {
        if (!Ruled(empire, State.Helm)) return; int much = -StateOf(empire).Price; var boons = Empires[empire].Boons;
        boons.RemoveAll(b => b.Effect == (int)Effect.Stability && b.Percent == much && b.Until > 0); boons.Add(new Boon { Effect = (int)Effect.Stability, Percent = much, Until = Day + R.StateGrief });
    }

    private void Loot(int by, int system)
    {
        if (!Ruled(by, State.Watch)) return; long n = 1; foreach (int p in Systems[system].Planets) if (Planets[p].Colony >= 0) n++;
        Empires[by].Stock[(int)Res.Ore] += n * StateOf(by).Amount * 1000L; // not income: it comes only once
    }

    /// <summary>Whoever leaves an empire does not want to live as before.</summary>
    private int OtherState(int empire) => (Empires[empire].State + Rng.Range(Seed, Rng.Flow.Home, Empires.Count, 3, 1, Content.States.Length - 1)) % Content.States.Length;
}
