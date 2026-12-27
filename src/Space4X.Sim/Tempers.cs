namespace Space4X.Sim;

/// <summary>What an empire is like to deal with. It gives no bonus: only the ones who play it look at it. A player has none.</summary>
public enum Temper
{
    None,
    /// <summary>Looks for the weakest neighbour and signs with nobody.</summary>
    Hunter,
    /// <summary>Prefers a bargain to a battle.</summary>
    Trader,
    /// <summary>Never leaves a partner, and only fights those who have wronged it.</summary>
    Oathkeeper,
    /// <summary>Signs with the strong, leaves the weak, and strikes whoever is already at war.</summary>
    Schemer,
    /// <summary>Wants to be left alone.</summary>
    Recluse,
    /// <summary>Goes against whoever has too much.</summary>
    Reckoner,
}

public sealed partial class World
{
    public const int Tempers = 6;

    /// <summary>Each empire but the player gets a character; nobody shares one until all of them are taken.</summary>
    internal void GiveTempers(int player)
    {
        var bag = new List<int>(); int turn = 0;
        for (int e = 0; e < Empires.Count; e++)
        {
            if (e == player) continue; if (bag.Count == 0) for (int t = 1; t <= Tempers; t++) bag.Add(t);
            int at = Rng.Range(Seed, Rng.Flow.Home, turn++, 7, 0, bag.Count - 1); Give(e, bag[at]); bag.RemoveAt(at);
        }
    }

    /// <summary>Gives an empire a character. Those who live from war are never ruled in a way that forbids it to them.</summary>
    public void Give(int empire, int temper)
    {
        var e = Empires[empire]; e.Temper = temper; if (e.State != (int)State.Round || (Temper)temper is not (Temper.Hunter or Temper.Schemer or Temper.Reckoner)) return;
        e.State = (int)((Temper)temper switch { Temper.Hunter => State.Watch, Temper.Schemer => State.Ledger, _ => State.Helm });
    }

    /// <summary>Whoever leaves an empire is of another character.</summary>
    private int OtherTemper(int empire) => (Empires[empire].Temper + Rng.Range(Seed, Rng.Flow.Home, Empires.Count, 8, 0, Tempers - 2)) % Tempers + 1;

    /// <summary>Two empires meet when their borders touch.</summary>
    private void Encounters()
    {
        for (int s = 0; s < Systems.Count; s++)
        {
            int a = Systems[s].Owner; if (a < 0) continue;
            foreach (int v in Systems[s].Lanes) if (v > s && Systems[v].Owner is var b && b >= 0 && b != a && !Empires[a].Met[b]) { Empires[a].Met[b] = Empires[b].Met[a] = true; Events.Add(new(Day, EventKind.Met, Math.Min(a, b), Math.Max(a, b), Systems[s].Owner == Math.Min(a, b) ? v : s)); }
        }
    }
}
