namespace Space4X.Sim;

/// <summary>Pacts: two empires trade, open their borders to each other and defend each other. Both must want it, and an attack on one brings the other into the war.</summary>
public sealed partial class World
{
    public const int MaxPacts = 2;

    public bool Allied(int a, int b) => a >= 0 && b >= 0 && a != b && Empires[a].Pact[b] > 0;
    public int Pacts(int empire) { int n = 0; foreach (int day in Empires[empire].Pact) if (day > 0) n++; return n; }

    /// <summary>Percent of the full trade: a pact starts small and grows with the years it lasts.</summary>
    public int Trust(int a, int b) => Allied(a, b) ? Math.Min(100, R.TrustStart + (Day + 1 - Empires[a].Pact[b]) * (100 - R.TrustStart) / R.TrustDays) : 0;

    /// <summary>What each partner earns every month of power, ore and insight. The smaller partner sets the size, so both earn the same. Nothing while the way is cut.</summary>
    public long Trade(int a, int b)
    {
        if (!Allied(a, b) || InForce(Motion.Sanction, a) || InForce(Motion.Sanction, b) || TradeRoute(a, b) is null) return 0;
        int x = 0, y = 0; foreach (var c in Colonies) { if (c.Owner == a) x++; else if (c.Owner == b) y++; }
        return (long)R.TradePerColony * Math.Min(x, y) * Trust(a, b) / 100 * (100 + Law(Motion.OpenRoads)) / 100;
    }

    /// <summary>The way of the freighters between two capitals, both included: the fewest jumps that avoid the enemies of either and every siege. Null when there is none.</summary>
    public List<int>? TradeRoute(int a, int b)
    {
        int from = SystemOf(Empires[a].Capital), to = SystemOf(Empires[b].Capital);
        bool Open(int s) => Systems[s].SiegeBy < 0 && !AtWar(a, Systems[s].Owner) && !AtWar(b, Systems[s].Owner);
        if (!Open(from) || !Open(to)) return null;
        var prev = new int[Systems.Count]; Array.Fill(prev, -1); prev[from] = from;
        var q = new Queue<int>(); q.Enqueue(from);
        while (prev[to] < 0 && q.TryDequeue(out int u)) foreach (int v in Systems[u].Lanes) if (prev[v] < 0 && Open(v)) { prev[v] = u; q.Enqueue(v); }
        if (prev[to] < 0) return null;
        var way = new List<int> { to }; for (int v = to; v != from; v = prev[v]) way.Add(prev[v]);
        way.Reverse(); return way;
    }

    private void Exchange(int id)
    {
        var e = Empires[id];
        for (int o = 0; o < Empires.Count; o++) if (e.Pact[o] > 0 && Trade(id, o) is var n and > 0) { Gain(e, Res.Power, n); Gain(e, Res.Ore, n); Gain(e, Res.Insight, n); }
    }

    private void SetPact(int a, int b, bool on)
    {
        foreach (var (x, y) in new[] { (a, b), (b, a) }) { Empires[x].Pact[y] = on ? Day + 1 : 0; Empires[x].PactOffer[y] = 0; }
    }

    private void EndPact(int a, int b)
    {
        SetPact(a, b, false); Think(b, a, -R.PactRegard);
        Empires[a].Since[b] = Empires[b].Since[a] = Day; // the truce runs from here: nobody is attacked by a partner of yesterday
        Events.Add(new(Day, EventKind.PactEnded, a, b)); GoHome(a, b);
    }

    /// <summary>The partners of an attacked empire join its war. The attacker loses its pacts with them.</summary>
    private void CallPartners(int attacker, int victim)
    {
        for (int p = 0; p < Empires.Count; p++)
        {
            if (p == attacker || !Allied(p, victim) || AtWar(p, attacker)) continue;
            if (Allied(p, attacker)) SetPact(p, attacker, false);
            SetWar(p, attacker, true); Empires[p].Helping[attacker] = victim + 1; Think(victim, p, R.HelpRegard); Think(attacker, p, -R.HelpRegard);
            Events.Add(new(Day, EventKind.Joined, p, attacker, victim));
        }
    }

    /// <summary>Losing a war costs a part of the empire, not all of it: when that much has changed hands, the war is over.</summary>
    private void Tally(int winner, int loser)
    {
        if (!AtWar(winner, loser)) return;
        if (Empires[winner].Lost[loser] > 0) { Empires[winner].Lost[loser]--; return; } // taken back
        var e = Empires[loser]; e.Lost[winner]++;
        if (e.Lost[winner] >= WarLimit(loser, winner)) MakePeace(winner, loser, winner);
    }

    /// <summary>Systems an empire can lose to another in the war they are fighting.</summary>
    public int WarLimit(int loser, int winner) => Empires[loser].Parent == winner ? Systems.Count : // whoever left can be brought back whole
         Math.Max(R.WarLossMin, Empires[loser].Stake[winner] * R.WarLossPercent / 100);
}
