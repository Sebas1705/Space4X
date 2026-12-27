using Space4X.Sim;

namespace Space4X.Ai;

/// <summary>How a bot treats who lives in the galaxy without an empire (for measuring whether the choice matters): by what they are worth to it, not at all, never by force, or always by force.</summary>
public enum Manners { Best, Ignore, Gentle, Rough }

public sealed partial class Bot
{
    private const int Near = 6;

    /// <summary>Once a month: presents, teachers, payments, hired raiders and declarations. The fleets follow by themselves: see World.Lead.</summary>
    private void Mingle(World w)
    {
        if (style.Dwellers == Manners.Ignore) return; var e = w.Empires[me]; var r = w.Content.Rules; bool war = Array.IndexOf(e.AtWar, true) >= 0; long navy = Strength(w, me), spare = e.Stock[(int)Res.Ore] - (war ? 250_000 : 120_000); var its = Its(w);
        for (int i = 0; i < w.Dwellers.Count; i++)
        {
            var d = w.Dwellers[i]; if (d.Stage != (int)Dwelling.Free || !e.Surveyed[d.System]) continue; int far = Away(w, d.System); if (far > Near) continue;
            bool Can(Approach a, int whom = -1) => w.ApproachCost(a) <= Math.Max(0, spare) && w.Check(new(CommandKind.Approach, me, i, (int)a, whom)) == Refusal.None;
            void Go(Approach a, int whom = -1) { Do(w, CommandKind.Approach, i, (int)a, whom); spare = Math.Min(spare, e.Stock[(int)Res.Ore] - 120_000); }
            long life = World.SwarmValue(d.Life); bool rough = style.Dwellers == Manners.Rough || (style.Dwellers == Manners.Best && !style.Peaceful && (Temper)e.Temper is Temper.Hunter);
            switch (w.Of(d).Kind)
            {
                case DwellerKind.Folk:
                    if (d.Foe[me]) { if (navy < life && far > 1) Go(Approach.Relent); break; }
                    if (rough && !war && far <= 3 && navy > life * 5 / 2 && Can(Approach.Defy)) { Go(Approach.Defy); break; }
                    // To a small empire a province is worth more than a friend; what a friend gives grows with the empire.
                    if (Can(Approach.Welcome)) { if (Own(w) < (its.Gentle ? 8 : 16)) Go(Approach.Welcome); break; }
                    int rival = 0; for (int o = 0; o < d.Trust.Length; o++) if (o != me) rival = Math.Max(rival, d.Trust[o]);
                    if (rough || d.Trust[me] >= 90 || (d.Friend == me && d.Trust[me] >= r.FolkTrust && far > 1) || rival > d.Trust[me] + 45) break;
                    if (Can(Approach.Gift)) Go(Approach.Gift); if (e.Surveyed.Count(x => x) > 6 && e.Finds.TrueForAll(f => f.Open) && Can(Approach.Teach)) Go(Approach.Teach); break;
                case DwellerKind.Raiders:
                    if (style.Dwellers != Manners.Gentle && ((Temper)e.Temper is Temper.Schemer or Temper.Hunter || war && !its.Gentle))
                    {
                        int prey = -1; for (int o = 0; o < w.Empires.Count; o++) if (o != me && w.Empires[o].Alive && !w.Allied(me, o) && (w.AtWar(me, o) || w.Regard(me, o) < -10) && (prey < 0 || w.Regard(me, o) < w.Regard(me, prey)) && Can(Approach.Hire, o)) prey = o;
                        if (prey >= 0) { Go(Approach.Hire, prey); break; }
                    }
                    if (!rough && w.Day > (r.RaidYear - 1) * 360 && d.Safe[me] < w.Day + 90 && (war || navy < life * 13 / 10) && Can(Approach.Pay)) Go(Approach.Pay); break;
                default:
                    if (d.Foe[me]) { if (navy < life && far > 1) Go(Approach.Relent); break; }
                    if (w.Systems[d.System].Owner >= 0) break;
                    if (rough && !war && navy > life * 14 / 10 && far <= 5 && Can(Approach.Defy)) Go(Approach.Defy); else if (style.Dwellers != Manners.Rough && e.Surveyed.Count(x => x) > 8 && e.Finds.TrueForAll(f => f.Open) && Can(Approach.Listen)) Go(Approach.Listen); break;
            }
        }
    }

    private int Own(World w) { int n = 0; foreach (var c in w.Colonies) if (c.Owner == me) n++; return n; }

    /// <summary>Jumps from the nearest system of this empire.</summary>
    private int Away(World w, int system) { var d = w.Jumps(system); int n = 99; for (int s = 0; s < d.Length; s++) if (w.Systems[s].Owner == me) n = Math.Min(n, d[s]); return n; }
}
