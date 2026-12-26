using Space4X.Sim;

namespace Space4X.Ai;

/// <param name="Delegate">Governors run the colonies; otherwise the bot orders every facility itself.</param>
/// <param name="Concentrate">Keep the whole navy in one pile; otherwise use up to three groups.</param>
/// <param name="Peaceful">Never declares a war (for measuring economies).</param>
/// <param name="Pacts">Looks for partners.</param>
/// <param name="Work">Builds the Threshold.</param>
/// <param name="Finds">How it answers finds (for measuring whether the answers matter).</param>
/// <param name="Techs">How it chooses what to research (for measuring whether the order matters).</param>
/// <param name="Regions">How it answers its regions (for measuring whether the answers matter).</param>
/// <param name="Avoid">A school it never takes (for measuring whether its rival is as good).</param>
public sealed record Style(bool Delegate = true, bool Concentrate = false, bool Peaceful = false, Answers Finds = Answers.Best, bool Pacts = true, bool Work = true, Studies Techs = Studies.Best, int Avoid = -1, Ears Regions = Ears.Best);
public enum Answers { Best, Random, Last }
/// <summary>How a bot treats its regions: by what they are worth, always giving in, or never listening.</summary>
public enum Ears { Best, Open, Deaf }
public enum Studies { Best, Random, Cheapest }

/// <summary>The areas of an empire that a bot can run. A player can hand over any of them.</summary>
[Flags]
public enum Duties { None = 0, Research = 1, Survey = 2, Expand = 4, Colonies = 8, Shipyards = 16, Diplomacy = 32, Fleets = 64, Finds = 128, Regions = 256, All = 511 }

/// <summary>
/// Plays one empire through the same commands as a person, with no hidden information or bonus. It keeps no memory of its own: every decision
/// comes from the state of the world, so a loaded game goes on exactly like the original.
/// </summary>
public sealed class Bot(int me, Style style, Duties duties = Duties.All)
{
    public Style Style => style;
    private bool On(Duties d) => (duties & d) != 0;

    private const int Economy = 10, Strategy = 90;
    private static readonly int[] Balanced = [3, 4, 3, 3];

    public void Act(World w)
    {
        if (!w.Empires[me].Alive) return;
        int turn = w.Day + me; // empires think on different days
        if (turn % Economy == 0) { if (On(Duties.Research)) Research(w); if (On(Duties.Finds)) Decide(w); if (On(Duties.Regions)) Hear(w); if (On(Duties.Survey)) Survey(w); if (On(Duties.Expand)) Expand(w); Build(w); }
        if (turn % Strategy == 0 && On(Duties.Diplomacy)) Diplomacy(w);
        if (turn % 5 == 0 && On(Duties.Fleets)) Command(w);
    }

    private void Do(World w, CommandKind k, int a, int b = 0, int c = 0) => w.Submit(new Command(k, me, a, b, c));

    private void Research(World w)
    {
        var e = w.Empires[me]; if (e.Research >= 0) return;
        if (style.Work && w.TechLevels(me) >= w.Content.Rules.WorkTechs) // the last great task comes before the last improvements
        {
            if (!w.Building(me)) Do(w, CommandKind.BeginWork, w.SystemOf(e.Capital)); else if (!e.Work.Paid) Do(w, CommandKind.RaiseWork, 0);
            if (w.CanResearch(me, w.WorkResearch)) { Do(w, CommandKind.Research, w.WorkResearch); return; }
        }
        int best = -1; long most = long.MinValue; var plan = style.Techs == Studies.Best ? new Appraisal(w, me, style) : null;
        for (int t = 0; t < w.Content.Techs.Length; t++)
        {
            if (t == style.Avoid) continue;
            int step = plan is null ? w.CanResearch(me, t) ? t : -1 : plan.FirstStep(t); if (step < 0) continue;
            long score = style.Techs switch { Studies.Random => Rng.Range(w.Seed, Rng.Flow.Ai, me * 64L + t, w.Day, 0, 1000), Studies.Cheapest => -w.TechCost(me, t), _ => plan!.Score };
            if (score > most) { best = step; most = score; }
        }
        if (best >= 0) Do(w, CommandKind.Research, best);
    }

    private void Survey(World w)
    {
        var e = w.Empires[me];
        foreach (var f in e.Finds) if (!f.Open) Do(w, CommandKind.Study, f.System); // signals fade, unknown systems wait
        if (World.Explorers(e) < World.MaxSurveys)
        {
            int best = -1;
            for (int s = 0; s < w.Systems.Count; s++)
                if (!e.Surveyed[s] && !e.Projects.Exists(p => p.Kind == (int)ProjectKind.Survey && p.Target == s) && w.Systems[s].Lanes.Exists(v => e.Surveyed[v])
                    && (best < 0 || w.JumpsFromCapital(me, s) < w.JumpsFromCapital(me, best))) best = s;
            if (best >= 0) Do(w, CommandKind.Survey, best);
        }
    }

    private void Decide(World w)
    {
        var e = w.Empires[me]; var random = style.Finds == Answers.Random;
        foreach (var f in e.Finds.ToArray())
        {
            if (!f.Open) continue; var choices = w.Content.Finds[f.Def].Choices; int best = choices.Length - 1; long most = long.MinValue;
            if (style.Finds != Answers.Last) for (int c = 0; c < choices.Length; c++)
            {
                var x = choices[c]; long cost = w.FindCost(me, x); if (cost > e.Stock[(int)Res.Ore]) continue;
                long worth = random ? Rng.Range(w.Seed, Rng.Flow.Ai, f.System * 8L + c, f.Def, 0, 1000) : (Worth(w, x.Good) * x.Odds + (x.Bad is null ? 0 : Worth(w, x.Bad) * (100 - x.Odds))) / 100 - cost;
                if (worth > most) { best = c; most = worth; }
            }
            Do(w, CommandKind.Decide, f.System, best);
        }
    }

    /// <summary>A rough value in ore. It depends on the moment: a full store wants no ore, a war wants ships, and what lasts counts for the size the empire will have.</summary>
    private long Worth(World w, Outcome o)
    {
        var e = w.Empires[me]; int scale = w.FindScale(me); long room = w.Storage(me), n = 0; bool war = e.AtWar.Contains(true);
        foreach (var r in Enum.GetValues<Res>())
        {
            long x = (long)o.Of(r) * scale / 100; if (r != Res.Insight && x > 0) x = Math.Min(x, Math.Max(0, room - e.Stock[(int)r]));
            n += x * (r switch { Res.Ore => 100, Res.Insight => 110, Res.Power => e.Income[0] < 0 ? 160 : 90, _ => e.Income[2] < 0 ? 160 : 70 }) / 100;
        }
        if (o.Effect is { } effect) n += new Appraisal(w, me, style).Value(effect, o.Percent) * (o.Days == 0 ? 150 : Math.Min(150, o.Days / 30));
        if (o.Ships > 0) n += Math.Max(1, o.Ships * scale / 100) * (long)w.Content.Ships.First(s => s.Id == o.Ship).Cost * (war ? 3 : 2) / 2;
        return n + o.Habitability * 3000L + o.Reveal * 12_000L + (long)o.People * scale / 100 * 25 - o.Unrest * 1500L * scale / 100 + (o.Next.Length > 0 ? 110_000L * scale / 100 : 0);
    }

    /// <summary>Weighs what a region costs against what it is worth. Some governments are more patient than others.</summary>
    private void Hear(World w)
    {
        var e = w.Empires[me];
        foreach (var r in e.Regions.ToArray())
        {
            if (r.Asks < 0) continue; var answers = w.Content.Demands[r.Asks].Answers; int best = answers.Length - 1;
            if (style.Regions == Ears.Open) { for (int a = answers.Length - 1; a >= 0; a--) if (w.Check(new(CommandKind.AnswerRegion, me, r.Seat, a)) == Refusal.None) best = a; }
            else if (style.Regions == Ears.Best)
            {
                long income = 0, idle = 0, people = 0; foreach (var c in w.ColoniesOf(me, r)) { idle += c.Unemployed; people += c.Population; foreach (long n in c.LastOutput) income += n; }
                long most = long.MinValue, patience = Rng.Range(w.Seed, Rng.Flow.Ai, me, 7, 0, 120);
                for (int a = 0; a < answers.Length; a++)
                {
                    var x = answers[a]; if (w.Check(new(CommandKind.AnswerRegion, me, r.Seat, a)) != Refusal.None) continue;
                    if (x.Promise == Promise.Guard && (e.AtWar.Contains(true) || !w.Fleets.Exists(f => f.Owner == me && w.FleetSize(f) >= w.Content.Rules.RegionGuard))) continue; // never promise what cannot be kept
                    if (x.Promise == Promise.Works && idle * 10 < people) continue; // nobody would work there
                    int after = Math.Clamp(r.Tension / 10 - x.Relief, 0, 100); bool leaves = r.Warned && after >= 100; // the last answer before it goes
                    long months = x.Days == 0 ? 180 : x.Days / 30, worth = (-income * after * after / 300 + income * x.Calm * 3) * patience / 100 - (leaves ? income * 120 * patience / 100 : 0);
                    worth -= w.AnswerCost(me, r, x) * (x.Facilities > 0 || x.Ships > 0 ? 8 : 10) / 10 + (x.Promise == Promise.None ? income * x.Share / 100 * months : income / 2) + e.Income[(int)Res.Insight] * x.Council / 100 * 180;
                    if (worth > most) { best = a; most = worth; }
                }
            }
            Do(w, CommandKind.AnswerRegion, r.Seat, best);
        }
    }

    private void Expand(World w)
    {
        var e = w.Empires[me]; var r = w.Content.Rules; int least = w.MinHabitability(me);
        long ore = e.Stock[(int)Res.Ore];
        if (ore >= r.ColonizeCost && (e.Stock[(int)Res.Food] > 20_000 || w.EatsOre(e.Species)) && World.Count(e, ProjectKind.Colonize) == 0)
        {
            int best = -1;
            for (int p = 0; p < w.Planets.Count; p++)
                if (w.Planets[p].Colony < 0 && w.Planets[p].Habitability >= least && w.Systems[w.Planets[p].System].Owner == me && w.Systems[w.Planets[p].System].SiegeBy < 0
                    && (best < 0 || Value(w, p) > Value(w, best))) best = p;
            if (best >= 0) { Do(w, CommandKind.Colonize, best); ore = e.Stock[(int)Res.Ore]; }
        }
        if (ore >= r.ClaimCost && e.Income[(int)Res.Power] > 2 * r.SystemUpkeep && World.Count(e, ProjectKind.Claim) < World.MaxClaims)
        {
            int best = -1; long bestScore = long.MinValue;
            for (int s = 0; s < w.Systems.Count; s++)
            {
                if (w.Systems[s].Owner >= 0 || !e.Surveyed[s] || !w.Systems[s].Lanes.Exists(v => w.Systems[v].Owner == me) || e.Projects.Exists(p => p.Kind == (int)ProjectKind.Claim && p.Target == s)) continue;
                long score = -20L * w.JumpsFromCapital(me, s);
                foreach (int p in w.Systems[s].Planets) if (w.Planets[p].Habitability >= least) score += Value(w, p) / 10;
                if (score > bestScore) { best = s; bestScore = score; }
            }
            if (best >= 0) Do(w, CommandKind.Claim, best);
        }
    }

    private static int Value(World w, int planet) => w.Planets[planet].Size * w.Planets[planet].Habitability;

    private void Build(World w)
    {
        var e = w.Empires[me];
        int colonies = 0; foreach (var c in w.Colonies) if (c.Owner == me) colonies++;
        for (int i = 0; i < w.Colonies.Count; i++)
        {
            var c = w.Colonies[i];
            if (c.Owner != me || !On(Duties.Colonies)) continue;
            if (style.Delegate)
            {
                // One policy for each colony, by what its planet is good at; the budget follows the income.
                var rich = w.Planets[c.Planet].Richness;
                var policy = c.Built < 3 ? Policy.Growth : rich[(int)Res.Insight] >= rich[(int)Res.Ore] ? Policy.Science : Policy.Industry;
                int budget = (int)Math.Clamp(e.Income[(int)Res.Ore] * 2 / Math.Max(1, colonies), 8_000, 60_000);
                if (c.Policy != (int)policy || Math.Abs(c.Budget - budget) > budget / 4) Do(w, CommandKind.SetGovernor, i, (int)policy, budget);
            }
            else
            {
                if (c.Policy != (int)Policy.Direct) Do(w, CommandKind.SetGovernor, i);
                long jobs = 0; for (int f = 0; f < c.Facilities.Length; f++) jobs += (long)c.Facilities[f] * w.Content.Facilities[f].Jobs;
                if (w.FreeSites(c) > 0 && !c.Queue.Exists(o => !o.Ship) && c.Population >= jobs)
                    Do(w, CommandKind.BuildFacility, i, w.Content.FacilityFor[(int)w.Wanted(me, Balanced, c).Resource]);
            }
        }
        if (On(Duties.Shipyards)) Shipyards(w, colonies);
    }

    private void Shipyards(World w, int colonies)
    {
        var e = w.Empires[me];
        bool war = Array.IndexOf(e.AtWar, true) >= 0;
        long room = w.Storage(me); bool full = e.Stock[(int)Res.Ore] > room / 2; // a full store is better spent on ships
        long navy = Strength(w, me), wanted = (400_000L + colonies * 200_000L) * (war ? 2 : 1) * (full ? 2 : 1);
        if (w.Crews(me) is { Room: > 0 } crews) wanted = Math.Max(wanted, crews.Room * (long)w.Content.Ships[0].Cost / w.Content.Ships[0].Size); // ships that work at home pay for themselves
        long reserve = war ? 0 : 200_000;
        if (navy >= wanted || e.Income[(int)Res.Power] < 1500 || e.Stock[(int)Res.Power] < 40_000 || e.Stock[(int)Res.Ore] < reserve + w.Content.Ships[0].Cost) return;
        // Answer what the enemies have: build the type that is strong against their most common one.
        int types = w.Content.Ships.Length; var seen = new long[types]; var mine = new long[types];
        foreach (var f in w.Fleets) for (int t = 0; t < types; t++) { if (w.AtWar(me, f.Owner)) seen[t] += (long)f.Ships[t] * w.Content.Ships[t].Cost; if (f.Owner == me) mine[t] += (long)f.Ships[t] * w.Content.Ships[t].Cost; }
        int best = 0; long bestScore = long.MinValue;
        for (int t = 0; t < types; t++) { long score = (w.Content.Prey[t] >= 0 ? seen[w.Content.Prey[t]] : 0) - mine[t]; if (score > bestScore) { best = t; bestScore = score; } }
        // The most crowded colonies have the best yards; a richer empire uses more of them.
        var yards = new List<int>();
        for (int i = 0; i < w.Colonies.Count; i++)
        {
            var c = w.Colonies[i];
            if (c.Owner == me && c.Built >= 3 && c.Queue.Count < 2 && w.Systems[w.SystemOf(i)].SiegeBy < 0) yards.Add(i);
        }
        yards.Sort((a, b) => w.Colonies[a].Population != w.Colonies[b].Population ? w.Colonies[b].Population.CompareTo(w.Colonies[a].Population) : a.CompareTo(b));
        for (int i = 0; i < yards.Count && i <= colonies / 6 && e.Stock[(int)Res.Ore] >= reserve + w.Content.Ships[best].Cost; i++) Do(w, CommandKind.BuildShip, yards[i], best);
    }

    public static long Strength(World w, int empire) { long n = 0; foreach (var f in w.Fleets) if (f.Owner == empire) n += w.FleetValue(f); return n; }

    private void Diplomacy(World w)
    {
        var e = w.Empires[me]; long mine = Strength(w, me); bool war = false;
        for (int o = 0; o < w.Empires.Count; o++)
        {
            if (!w.AtWar(me, o)) continue;
            war = true;
            int days = w.Day - e.Since[o];
            if (style.Peaceful || e.Parent == o || (days > 360 && mine * 10 < Strength(w, o) * 7) || days > 1080) Do(w, CommandKind.OfferPeace, o);
        }
        if (style.Pacts) Partners(w, mine);
        if (war || style.Peaceful || mine < Threat || w.Day < 3600) return;
        int quiet = int.MaxValue; for (int o = 0; o < w.Empires.Count; o++) if (o != me) quiet = Math.Min(quiet, w.Day - Math.Max(0, e.Since[o]));
        // A clear advantage is worth a war; after decades of peace an even chance is enough.
        int target = -1; long weakest = mine * 10 / Math.Max(9, 13 - quiet / 1800);
        for (int o = 0; o < w.Empires.Count; o++)
            if (o != me && w.Empires[o].Alive && w.Day - e.Since[o] >= w.Content.Rules.TruceDays && Touches(w, o) && !w.Allied(me, o) && (Close(w, o) ? Defence(w, o) * 6 / 10 : Defence(w, o)) is var s && s < weakest) { target = o; weakest = s; }
        if (target >= 0) Do(w, CommandKind.DeclareWar, target);
    }

    /// <summary>Two stages from the end of the Threshold.</summary>
    private static bool Close(World w, int empire) => w.Winner < 0 && w.Empires[empire].Work is { At: >= 0 } x && x.Stage >= w.Content.Rules.WorkStages - 2;

    /// <summary>What an attacker of an empire would meet: its ships and a part of its partners', who come late and guard their own homes too.</summary>
    private long Defence(World w, int empire) { long n = Strength(w, empire); for (int p = 0; p < w.Empires.Count; p++) if (p != me && w.Allied(empire, p)) n += Strength(w, p) * 3 / 10; return n; }

    private const long Threat = 500_000; // a navy that can start a war
    private const int Loyal = 3600; // a signature is worth ten years, unless the partner is about to take the galaxy

    /// <summary>Peaceful empires always want partners. The others want them while somebody is far stronger than they are, and never that one.</summary>
    private void Partners(World w, long mine)
    {
        var e = w.Empires[me]; int first = me; long most = mine;
        for (int o = 0; o < w.Empires.Count; o++) if (w.Empires[o].Alive && Strength(w, o) is var s && s > most) { first = o; most = s; }
        bool afraid = first != me && most >= Threat && most * 10 > mine * 16;
        for (int o = 0; o < w.Empires.Count; o++)
        {
            if (o == me || !w.Empires[o].Alive || w.AtWar(me, o)) continue;
            bool big = w.Holds(o) * 100 > w.Systems.Count * 40 || (!style.Peaceful && Close(w, o)); // whoever is about to win has no friends
            bool want = !big && (style.Peaceful || (afraid && o != first));
            if (w.Allied(me, o)) { if (!want && (big || w.Day - e.Pact[o] >= Loyal)) Do(w, CommandKind.LeavePact, o); }
            else if (want && e.PactOffer[o] == 0) Do(w, CommandKind.OfferPact, o);
            else if (!want && e.PactOffer[o] == 1) Do(w, CommandKind.LeavePact, o);
        }
    }

    private bool Touches(World w, int other)
    {
        foreach (var s in w.Systems) if (s.Owner == me) foreach (int v in s.Lanes) if (w.Systems[v].Owner == other) return true;
        return false;
    }

    // ---- fleets --------------------------------------------------------------------------------------------------------------

    private const int SmallGroup = 12;

    private void Command(World w)
    {
        var mine = Mine(w);
        if (mine.Count == 0) return;
        var e = w.Empires[me];
        bool war = Array.IndexOf(e.AtWar, true) >= 0;
        int home = w.SystemOf(e.Capital), width = w.Content.Rules.CommandWidth;
        int total = 0; foreach (var f in mine) total += w.FleetSize(f);
        int groups = style.Concentrate ? 1 : Math.Clamp(total / width, 1, 6);

        // Keep groups separate if they cannot be fed together.
        for (int i = 0; i < mine.Count; i++) for (int j = mine.Count - 1; j > i; j--)
            if (!mine[i].Moving && !mine[j].Moving && mine[i].System == mine[j].System
                && (w.Systems[mine[i].System].Owner != me || w.FleetSize(mine[i]) + w.FleetSize(mine[j]) <= w.SupplyLimit(me, mine[i].System))
                && (Groups(w, mine) > groups || w.FleetSize(mine[j]) < SmallGroup || w.FleetSize(mine[i]) < SmallGroup))
            { Do(w, CommandKind.Merge, mine[i].Id, mine[j].Id); mine.RemoveAt(j); }
        // More than can fire together is worth more as two groups.
        foreach (var f in mine) if (!f.Moving && w.FleetSize(f) > width * 3 / 2 && !Fighting(w, f)
            && (Groups(w, mine) < groups || (w.Systems[f.System].Owner == me && w.FleetSize(f) > w.SupplyLimit(me, f.System))))
        { Do(w, CommandKind.Split, f.Id, 50); mine = Mine(w); break; }
        mine.Sort((a, b) => w.FleetValue(a) != w.FleetValue(b) ? w.FleetValue(b).CompareTo(w.FleetValue(a)) : a.Id.CompareTo(b.Id));

        var taken = new HashSet<int>();
        for (int i = 0; i < mine.Count; i++)
        {
            var f = mine[i];
            if (f.Moving || Fighting(w, f)) continue;
            bool own = w.Systems[f.System].Owner == me;
            int size = w.FleetSize(f);
            if (size < SmallGroup || (style.Concentrate && i > 0))
            {
                int gather = Room(w, home, f) >= size ? home : Haven(w, f, gather: true);
                if (gather != f.System) Do(w, CommandKind.Move, f.Id, gather);
                continue;
            }
            if (!war && f.Supply >= 30 && w.Empires[me].Regions.Find(r => r.Promise == (int)Promise.Guard && w.SupplyLimit(me, r.Seat) >= size && (w.RegionOf(f.System) == r || !w.Guarded(me, r)) && taken.Add(r.Seat)) is { } word)
            {
                if (w.RegionOf(f.System) != word) Do(w, CommandKind.Move, f.Id, word.Seat); // a promise is a promise
                continue;
            }
            if (f.Supply < 30 || !war)
            {
                if (own ? Room(w, f.System, f) < size : f.Supply < 30 || w.SupplyLimit(me, f.System) < size)
                {
                    int post = Haven(w, f);
                    if (post != f.System) Do(w, CommandKind.Move, f.Id, post);
                }
                continue;
            }
            if (own && f.Supply < 90) continue;
            if (!own && w.AtWar(me, w.Systems[f.System].Owner)) { taken.Add(f.System); continue; } // keep the siege going
            // The single pile picks up its reinforcements when they are worth the trip.
            if (style.Concentrate && mine.Count > 1 && mine[1].System == home && !mine[1].Moving && w.FleetSize(mine[1]) * 3 > size && Room(w, home, f) >= size) { Do(w, CommandKind.Move, f.Id, home); continue; }
            int target = Target(w, f, taken);
            if (target >= 0) { taken.Add(target); if (target != f.System) Do(w, CommandKind.Move, f.Id, target); }
        }
    }

    private List<Fleet> Mine(World w) { var l = new List<Fleet>(); foreach (var f in w.Fleets) if (f.Owner == me) l.Add(f); return l; }
    private static int Groups(World w, List<Fleet> fleets) { int n = 0; foreach (var f in fleets) if (w.FleetSize(f) >= SmallGroup) n++; return n; }

    private static bool Fighting(World w, Fleet f) { foreach (var o in w.Fleets) if (!o.Moving && o.System == f.System && w.AtWar(f.Owner, o.Owner)) return true; return false; }

    // Count each fleet at its destination as soon as it gets orders.
    private int Room(World w, int system, Fleet f)
    {
        int left = w.SupplyLimit(me, system);
        foreach (var o in w.Fleets) if (o.Owner == me && o != f && (o.Moving ? o.Path[^1] : o.System) == system) left -= w.FleetSize(o);
        return left;
    }

    /// <summary>The nearest own system that can feed this fleet next to those already there, or the best one there is. To gather, near the capital: the same place from every yard.</summary>
    private int Haven(World w, Fleet f, bool gather = false)
    {
        var d = w.Jumps(f.System); int best = w.SystemOf(w.Empires[me].Capital); long bestScore = long.MinValue; int size = w.FleetSize(f);
        for (int s = 0; s < d.Length; s++)
        {
            if (w.Systems[s].Owner != me) continue;
            int left = Room(w, s, f);
            long score = Math.Min(0, left - size) * 100L - (gather ? w.JumpsFromCapital(me, s) : d[s]);
            if (score > bestScore) { best = s; bestScore = score; }
        }
        return best;
    }

    /// <summary>Free a besieged system first; else attack the nearest enemy system on the border that this fleet can win.</summary>
    private int Target(World w, Fleet f, HashSet<int> taken)
    {
        var d = w.Jumps(f.System); int best = -1; long bestScore = long.MinValue; long mine = w.FleetValue(f);
        for (int s = 0; s < w.Systems.Count; s++)
        {
            var sys = w.Systems[s];
            bool defend = sys.SiegeBy >= 0 && (sys.Owner == me || (w.Allied(me, sys.Owner) && w.AtWar(me, sys.SiegeBy))), attack = w.AtWar(me, sys.Owner);
            if ((!defend && !attack) || taken.Contains(s) || d[s] == 99) continue;
            if (attack && !sys.Lanes.Exists(v => w.Systems[v].Owner == me)) continue; // stay within reach of supply
            long enemy = 0; foreach (var o in w.Fleets) if (o.System == s && w.AtWar(me, o.Owner)) enemy += w.FleetValue(o);
            if (enemy * 11 > mine * 10) continue;
            long score = (defend ? sys.Owner == me ? 300 : 100 : 0) - 40L * d[s];
            foreach (int p in sys.Planets) if (w.Planets[p].Colony >= 0) score += 60 + w.Colonies[w.Planets[p].Colony].Population / 500;
            if (attack && w.Empires[sys.Owner].Work.At == s) score += 400;
            if (score > bestScore) { best = s; bestScore = score; }
        }
        return best;
    }
}

public static class Game
{
    /// <summary>Runs bots until a day. <paramref name="onDay"/> sees the world after every step.</summary>
    public static World Play(World w, IReadOnlyList<Bot> bots, int untilDay, Action<World>? onDay = null)
    {
        var all = bots.ToList();
        while (w.Day < untilDay)
        {
            Join(w, all); foreach (var b in all) b.Act(w);
            w.Step(); w.Events.Clear(); onDay?.Invoke(w);
        }
        return w;
    }

    /// <summary>Gives every new empire a bot that plays like the one of the empire it left.</summary>
    public static void Join(World w, List<Bot> bots) { while (bots.Count > 0 && bots.Count < w.Empires.Count) bots.Add(new Bot(bots.Count, bots[w.Empires[bots.Count].Parent].Style)); }

    public static Bot[] Bots(int count, Style? style = null) => Enumerable.Range(0, count).Select(i => new Bot(i, style ?? new Style())).ToArray();
}
