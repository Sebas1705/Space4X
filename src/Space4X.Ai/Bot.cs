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
/// <param name="Glow">What it always is to the duskwings (for measuring whether the choice matters); null to choose by itself.</param>
/// <param name="People">How it chooses who sits at its table (for measuring whether that matters).</param>
/// <param name="Deals">Bargains with others.</param>
/// <param name="Votes">Puts motions to the Moot and votes there.</param>
/// <param name="Dwellers">How it treats the inhabitants.</param>
/// <param name="Standing">Leads its navy with banners and hardly any other order (for measuring whether they are as good as orders by hand).</param>
public sealed record Style(bool Delegate = true, bool Concentrate = false, bool Peaceful = false, Answers Finds = Answers.Best, bool Pacts = true, bool Work = true, Studies Techs = Studies.Best, int Avoid = -1, Ears Regions = Ears.Best, bool Standing = false, int Only = -1, Glow? Glow = null, Picks People = Picks.Best, bool Deals = true, bool Votes = true, Manners Dwellers = Manners.Best);
/// <summary>How a bot fills its table: by what the people are worth to it, by chance, or badly on purpose.</summary>
public enum Picks { Best, Random, Worst }
public enum Answers { Best, Random, Last }
/// <summary>How a bot treats its regions: by what they are worth, always giving in, or never listening.</summary>
public enum Ears { Best, Open, Deaf }
public enum Studies { Best, Random, Cheapest }

/// <summary>The areas of an empire that a bot can run. A player can hand over any of them.</summary>
[Flags]
public enum Duties { None = 0, Research = 1, Survey = 2, Expand = 4, Colonies = 8, Shipyards = 16, Diplomacy = 32, Fleets = 64, Finds = 128, Regions = 256, People = 512, All = 1023 }

/// <summary>
/// Plays one empire through the same commands as a person, with no hidden information or bonus. It keeps no memory of its own: every decision
/// comes from the state of the world, so a loaded game goes on exactly like the original.
/// </summary>
public sealed partial class Bot(int me, Style style, Duties duties = Duties.All)
{
    public Style Style => style;
    private Nature Its(World w) => Nature.Of(w, me);
    private bool On(Duties d) => (duties & d) != 0;

    private const int Economy = 10, Strategy = 90;
    private static readonly int[] Balanced = [3, 4, 3, 3];

    public void Act(World w)
    {
        if (!w.Empires[me].Alive) return;
        int turn = w.Day + me; // empires think on different days
        if (turn % Economy == 0) { if (On(Duties.Research)) Research(w); if (On(Duties.People)) Appoint(w); if (On(Duties.Finds)) Decide(w); if (On(Duties.Regions)) Hear(w); if (On(Duties.Survey)) Survey(w); if (On(Duties.Expand)) Expand(w); Build(w); }
        if (turn % (3 * Economy) == 0 && w.SwarmUp && On(Duties.Diplomacy)) Shine(w);
        if (turn % Economy == 0 && On(Duties.Diplomacy)) { Answer(w); Meet(w); }
        if (turn % (3 * Economy) == 0 && On(Duties.Diplomacy)) Mingle(w);
        if (turn % Strategy == 0 && On(Duties.Diplomacy)) Diplomacy(w);
        if (turn % (Lacks(w, me) ? Math.Min(90, Its(w).Talk) : Its(w).Talk) == 0 && On(Duties.Diplomacy)) Propose(w);
        if (style.Standing) { if (turn % (3 * Economy) == 0 && On(Duties.Fleets)) Banners(w); }
        else if (turn % 5 == 0 && On(Duties.Fleets)) Command(w);
    }

    /// <summary>Some governments only think of themselves: they fight the duskwings when it is their own star that goes out.</summary>
    private bool Selfish(World w) => !style.Peaceful && Rng.Range(w.Seed, Rng.Flow.Ai, me, 11, 0, 99) < 30;

    /// <summary>Carries a light with a navy that counts, hides when it is hunted without one, and else goes on as always.</summary>
    private void Shine(World w)
    {
        if (style.Glow is { } always) { if ((int)always != w.Empires[me].Glow) Do(w, CommandKind.SetGlow, (int)always); return; }
        long navy = Strength(w, me), need = w.Alliance().Need, flock = 0; foreach (var f in w.Swarm.Flocks) flock = Math.Max(flock, World.SwarmValue(f.Life)); bool hunted = w.Hunted(me);
        var want = w.SwarmAwake && navy * 6 >= need && (hunted || !Selfish(w)) ? Glow.Beacon : hunted && navy < flock / 2 ? Glow.Veiled : Glow.Steady;
        if (want == Glow.Steady && w.Empires[me].Glow == (int)Glow.Veiled && !hunted && w.Day - w.Empires[me].GlowSince < 5 * 360) return;
        if ((int)want != w.Empires[me].Glow) Do(w, CommandKind.SetGlow, (int)want);
    }

    private bool Do(World w, CommandKind k, int a, int b = 0, int c = 0) => w.Submit(new Command(k, me, a, b, c)) == Refusal.None;

    private void Research(World w)
    {
        var e = w.Empires[me]; if (style.Work && e.Work.Stage >= (int)WorkPart.Anchors && !w.Moored(me) && w.BestAnchor(me) is >= 0 and var anchor) Do(w, CommandKind.SetAnchor, anchor);
        if (style.Work && e.Work is { Stage: (int)WorkPart.Opening, Paid: false }) Do(w, CommandKind.RaiseWork, 0);
        if (e.Research >= 0) return;
        if (style.Work && w.WayKnown && w.TechLevels(me) >= w.Content.Rules.WorkTechs) // the last great task comes before the last improvements
        {
            int home = w.SystemOf(e.Capital);
            if (!w.Building(me)) { if (w.AnchorRoom(me, home) >= w.Content.Rules.WorkAnchors) Do(w, CommandKind.BeginWork, home); }
            else if (!e.Work.Paid) Do(w, CommandKind.RaiseWork, 0);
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

    /// <summary>Weighs what each candidate brings over the years they have left against their fault, and in a quarrel takes the side that is worth more.</summary>
    private void Appoint(World w)
    {
        var e = w.Empires[me]; if (e.Hopefuls.Count == 0 && e.Quarrel.A < 0) return; var plan = new Appraisal(w, me, style);
        for (int s = 0; s < w.Content.Seats.Length; s++)
        {
            int best = -1, i = 0; long most = long.MinValue;
            foreach (var p in e.Hopefuls) if (p.Seat == s)
            {
                long worth = plan.Promise(w, p);
                long score = style.People switch { Picks.Random => Rng.Range(w.Seed, Rng.Flow.Ai, me * 64L + s * 8 + i, w.Day, 0, 1000), Picks.Worst => -worth, _ => worth }; if (score > most) { best = i; most = score; } i++;
            }
            if (best >= 0) Do(w, CommandKind.Appoint, s, best);
        }
        if (e.Quarrel.A < 0) return; var a = w.Seated(me, e.Quarrel.A)!; var b = w.Seated(me, e.Quarrel.B)!;
        Do(w, CommandKind.TakeSide, plan.Siding(w, a, b) >= plan.Siding(w, b, a) ? 0 : 1);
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
                var x = choices[c]; if (!w.CanAnswer(me, x)) continue; long cost = w.FindCost(me, x); if (cost > e.Stock[(int)Res.Ore]) continue;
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
        return n + o.Habitability * 3000L + o.Reveal * 12_000L + (long)o.People * scale / 100 * 25 - o.Unrest * 1500L * scale / 100 + (o.Next.Length > 0 ? 110_000L * scale / 100 : 0) + o.Regard * 1500L * scale / 100;
    }

    /// <summary>Weighs what a region costs against what it is worth. Some governments are more patient than others.</summary>
    private void Hear(World w)
    {
        var e = w.Empires[me];
        foreach (var r in e.Regions.ToArray())
        {
            if (r.Asks < 0) continue; long realm = 0; foreach (var c in w.Colonies) if (c.Owner == me) foreach (long n in c.LastOutput) realm += n; var answers = w.Content.Demands[r.Asks].Answers; int best = answers.Length - 1;
            if (style.Regions == Ears.Open) { for (int a = answers.Length - 1; a >= 0; a--) if (w.Check(new(CommandKind.AnswerRegion, me, r.Seat, a)) == Refusal.None) best = a; }
            else if (style.Regions == Ears.Best)
            {
                long income = 0, idle = 0, people = 0; foreach (var c in w.ColoniesOf(me, r)) { idle += c.Unemployed; people += c.Population; foreach (long n in c.LastOutput) income += n; }
                long most = long.MinValue, patience = Rng.Range(w.Seed, Rng.Flow.Ai, me, 7, 60, 120);
                for (int a = 0; a < answers.Length; a++)
                {
                    var x = answers[a]; if (w.Check(new(CommandKind.AnswerRegion, me, r.Seat, a)) != Refusal.None) continue;
                    if (x.Promise == Promise.Guard && (e.AtWar.Contains(true) || !w.Fleets.Exists(f => f.Owner == me && w.FleetSize(f) >= w.Content.Rules.RegionGuard))) continue; // never promise what cannot be kept
                    if (x.Promise == Promise.Works && (idle * 10 < people || w.ColoniesOf(me, r).Count(c => w.FreeSites(c) > 0 && c.Unemployed > 0) * 2 < w.ColoniesOf(me, r).Count)) continue; // governors build only where somebody would work
                    long worth = -Loss(w, r, x, income, realm, patience) - w.AnswerCost(me, r, x) * (x.Facilities > 0 || x.Ships > 0 ? 8 : 10) / 10 - (x.Promise == Promise.None ? 0 : income / 2);
                    if (worth > most) { best = a; most = worth; }
                }
            }
            Do(w, CommandKind.AnswerRegion, r.Seat, best);
        }
    }

    /// <summary>What an answer costs in the ten years after it: what the region keeps and holds back, what everybody stops paying, and the region itself when it goes.</summary>
    private long Loss(World w, Region r, AnswerDef x, long income, long realm, long patience)
    {
        const int months = 120; var c = w.Content.Rules; var e = w.Empires[me]; long loss = 0, insight = e.Income[(int)Res.Insight];
        int tension = Math.Clamp(r.Tension - x.Relief * 10, 0, 1000), goal = (w.Pressure(me, r) - x.Calm - x.Share / 2) * 10, known = Math.Clamp(e.Precedent + x.Precedent * 10, 0, 1000) - e.Precedent;
        for (int m = 0; m < months; m++)
        {
            tension += (Math.Clamp(goal + known * c.PrecedentWeight / 100, 0, 1200) - tension) / c.RegionMonths;
            loss += income * Math.Max(0, tension / 10 - c.RegionAsk) * 2 / 300 * patience / 100 + (x.Days == 0 || m * 30 < x.Days ? income * x.Share / 100 : 0) + insight * x.Council / 100;
            loss += realm * known * c.PrecedentLevy / 100_000 + realm * known * c.PrecedentWeight / 600_000; known -= known / c.PrecedentMonths; // everybody pays less, and the other regions want the same
            if (x.Promise != Promise.None && m == x.Days / 30) tension = Math.Max(0, tension - c.PromiseKept * 5); // nearly all of them are kept
            if (tension >= 995) return loss + income * (4 * months - m) * patience / (r.Warned ? 100 : 200); // it is gone for good, but before the last warning there will be another chance
        }
        return loss + income * 2 * months * Math.Max(0, tension - 600) / 400 * patience / 100;
    }

    private void Expand(World w)
    {
        var e = w.Empires[me]; var r = w.Content.Rules; int least = w.MinHabitability(me);
        long ore = e.Stock[(int)Res.Ore];
        if (ore >= w.ColonizeCost(me) && (e.Stock[(int)Res.Food] > 20_000 || w.EatsOre(e.Species)) && World.Count(e, ProjectKind.Colonize) == 0)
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
                if (w.Systems[s].Owner >= 0 || !e.Surveyed[s] || w.Inhabited(me, s) || !w.Systems[s].Lanes.Exists(v => w.Systems[v].Owner == me) || e.Projects.Exists(p => p.Kind == (int)ProjectKind.Claim && p.Target == s)) continue;
                long score = -20L * w.JumpsFromCapital(me, s);
                foreach (int p in w.Systems[s].Planets) if (w.Planets[p].Habitability >= least) score += Value(w, p) / 10;
                if (w.DwellerAt(s) >= 0) score += 200; // a guarded place is worth more than it looks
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
                int budget = (int)Math.Clamp(e.Income[(int)Res.Ore] * 2 / Math.Max(1, colonies), 8_000, 60_000); if (w.RegionOf(w.Planets[c.Planet].System) is { Promise: (int)Promise.Works }) budget = 60_000; // a promise is a promise
                if (c.Policy != (int)policy || Math.Abs(c.Budget - budget) > budget / 4) Do(w, CommandKind.SetGovernor, i, (int)policy, budget);
            }
            else
            {
                if (c.Policy != (int)Policy.Direct) Do(w, CommandKind.SetGovernor, i);
                long jobs = 0; for (int f = 0; f < c.Facilities.Length; f++) jobs += w.JobsAt(c, f);
                if (w.FreeSites(c) > 0 && !w.LeaveWild(c) && !c.Queue.Exists(o => !o.Ship) && c.Population >= jobs)
                    Do(w, CommandKind.BuildFacility, i, w.Content.FacilityFor[(int)w.Wanted(me, Balanced, c).Resource]);
            }
        }
        if (On(Duties.Shipyards) && !style.Standing) Shipyards(w, colonies);
    }

    private void Shipyards(World w, int colonies)
    {
        var e = w.Empires[me];
        bool war = Array.IndexOf(e.AtWar, true) >= 0 || (w.SwarmUp && !Selfish(w));
        long room = w.Storage(me); bool full = e.Stock[(int)Res.Ore] > room / 2; // a full store is better spent on ships
        long navy = Strength(w, me), wanted = (400_000L + colonies * 200_000L) * (war ? 2 : 1) * (full ? 2 : 1) * Its(w).Navy / 100 * (w.Comes(me, Past.Closed) ? 150 : 100) / 100; // whoever keeps ships for little keeps many
        if (w.Crews(me) is { Room: > 0 } crews) wanted = Math.Max(wanted, crews.Room * (long)w.Content.Ships[0].Cost / w.Content.Ships[0].Size); // ships that work at home pay for themselves
        long reserve = war ? 0 : 200_000;
        if (navy >= wanted || e.Income[(int)Res.Power] < 1500 || e.Stock[(int)Res.Power] < 40_000 || e.Stock[(int)Res.Ore] < reserve + w.Content.Ships[0].Cost) return;
        // Answer what the enemies have: build the type that is strong against their most common one.
        int types = w.Content.Ships.Length; var seen = new long[types]; var mine = new long[types];
        foreach (var f in w.Fleets) for (int t = 0; t < types; t++) { if (w.AtWar(me, f.Owner)) seen[t] += (long)f.Ships[t] * w.Content.Ships[t].Cost; if (f.Owner == me) mine[t] += (long)f.Ships[t] * w.Content.Ships[t].Cost; }
        int best = 0; long bestScore = long.MinValue;
        for (int t = 0; t < types; t++) { long score = (w.Content.Prey[t] >= 0 ? seen[w.Content.Prey[t]] : 0) - mine[t]; if (score > bestScore) { best = t; bestScore = score; } }
        if (style.Only >= 0) best = style.Only;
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
        var e = w.Empires[me]; var its = Its(w); long mine = Strength(w, me); bool war = false, late = false; for (int o = 0; o < w.Empires.Count; o++) late |= o != me && Last(w, o); // when somebody is about to win, everything else can wait
        for (int o = 0; o < w.Empires.Count; o++)
        {
            if (!w.AtWar(me, o)) continue;
            war = true;
            int days = w.Day - e.Since[o]; if (Yields(w, o, mine, days)) { Do(w, CommandKind.OfferPeace, o, 1); continue; }
            if (style.Peaceful || (late && !Last(w, o)) || (w.SwarmAwake && !Selfish(w)) || e.Parent == o || (days > 360 && mine * 10 < Strength(w, o) * 7) || days > its.Weary) Do(w, CommandKind.OfferPeace, o);
        }
        if (style.Pacts) Partners(w, mine);
        if ((war && !late) || style.Peaceful || (w.SwarmAwake && !Selfish(w)) || mine < Threat || w.Day < 3600 || its.Edge == 0) return;
        int quiet = int.MaxValue; for (int o = 0; o < w.Empires.Count; o++) if (o != me) quiet = Math.Min(quiet, w.Day - Math.Max(0, e.Since[o]));
        // Against whoever is about to win, every character needs the same advantage.
        // A clear advantage is worth a war; after decades of peace an even chance is enough.
        int largest = Largest(w), target = -1; long weakest = mine * 10 / Math.Max(9, its.Edge - (w.Ruled(me, State.Watch) ? 1 : 0) - quiet / its.Bored);
        for (int o = 0; o < w.Empires.Count; o++)
            if (o != me && w.Empires[o].Alive && (!late || Last(w, o)) && !w.AtWar(me, o) && w.MayAttack(me, o) == Refusal.None && Touches(w, o) && (!its.Wronged || w.Regard(me, o) < 0 || Close(w, o)) && (Last(w, o) ? Defence(w, o) * 4 / its.Edge : Close(w, o) ? Defence(w, o) * 8 / its.Edge : Defence(w, o)) * (100 + w.Regard(me, o) * its.Grudge / 300) / 100 * (Array.IndexOf(w.Empires[o].AtWar, true) >= 0 ? its.Prey : 100) / 100 * (o == largest ? its.Greed : 100) / 100 * (w.TreatyOf(me, o) is not null && !Close(w, o) ? its.Word : 100) / 100 is var s && s < weakest) { target = o; weakest = s; }
        if (target >= 0 && Wish(w, target) is var (aim, first) && !Do(w, CommandKind.DeclareWar, target, aim, first)) Do(w, CommandKind.DeclareWar, target, (int)Aim.Tribute);
    }

    /// <summary>Whether it gives the enemy what it asks for: after a year and a half of a war that it cannot win, and never to somebody who is about to win the galaxy.</summary>
    private bool Yields(World w, int o, long mine, int days) => days > 540 && w.GoalOf(o, me) is not null && w.Empires[me].Helping[o] == 0 && !Last(w, o) && w.Winner < 0 && mine * 10 < Strength(w, o) * 4;

    /// <summary>What a character fights for. Whoever is about to win is stopped where it is building.</summary>
    private (int Aim, int First) Wish(World w, int other)
    {
        var its = w.Empires[other]; if (Last(w, other) && its.Work.At >= 0 && w.SystemOf(its.Capital) != its.Work.At) return ((int)Aim.Border, its.Work.At + 1);
        return (Temper)w.Empires[me].Temper switch { Temper.Reckoner => ((int)Aim.Tribute, 0), Temper.Oathkeeper or Temper.Recluse => ((int)Aim.Silence, 0), Temper.Hunter when Last(w, other) => ((int)Aim.Silence, 0), _ => ((int)Aim.Border, 0) };
    }

    /// <summary>The empire with the most systems, or -1 while nobody has clearly more than its share.</summary>
    internal static int Largest(World w)
    {
        int first = -1, most = 0, all = 0, alive = 0; for (int o = 0; o < w.Empires.Count; o++) if (w.Empires[o].Alive) { int n = w.Holds(o); all += n; alive++; if (n > most) (first, most) = (o, n); }
        return most * alive * 10 > all * 12 ? first : -1;
    }

    /// <summary>Whether something runs out: then even those who like nobody talk business.</summary>
    public static bool Lacks(World w, int empire) { var e = w.Empires[empire]; foreach (var r in new[] { Res.Power, Res.Ore, Res.Food }) if (e.Stock[(int)r] < 20_000 && e.Income[(int)r] < 0) return true; return false; }

    /// <summary>Whoever wears the crown or has only the light and the opening of its Threshold before it.</summary>
    private static bool Close(World w, int empire) => w.Winner < 0 && (w.Empires[empire].Reign > 0 || w.Empires[empire].Work is { At: >= 0, Stage: >= (int)WorkPart.Light });

    /// <summary>In its last years: the crown is on, or the way is open.</summary>
    internal static bool Last(World w, int empire) => w.Winner < 0 && (w.Empires[empire].Reign > 0 || w.Opening(empire));

    /// <summary>
    /// What an empire thinks of the Threshold of another; from zero on it gives leave. Friends say yes, and so does whoever fears the maker; whoever is ahead with its own, or could still win by itself, says no.
    /// </summary>
    public static int Favour(World w, int me, int maker)
    {
        var e = w.Empires[me]; int n = w.Regard(me, maker) + (w.Allied(me, maker) ? 40 : 0) + 8; if (w.AtWar(me, maker)) return -100;
        if (e.Work.Stage >= (int)WorkPart.Anchors) n -= 30; if (Strength(w, maker) * 10 > Strength(w, me) * 16) n += 15; if (Largest(w) == maker) n -= 20;
        return n + (Temper)e.Temper switch { Temper.Hunter => -25, Temper.Trader => 20, Temper.Oathkeeper => w.Regard(me, maker), Temper.Recluse => 10, Temper.Reckoner => -20, _ => 0 };
    }

    /// <summary>What an attacker of an empire would meet: its ships and a part of its partners', who come late and guard their own homes too.</summary>
    private long Defence(World w, int empire) { long n = Strength(w, empire); for (int p = 0; p < w.Empires.Count; p++) if (p != me && w.Allied(empire, p)) n += Strength(w, p) * 3 / 10; return n; }

    private const long Threat = 500_000; // a navy that can start a war

    /// <summary>Says yes or no to everything that has been proposed to it.</summary>
    public void Answer(World w)
    {
        for (int o = 0; o < w.Empires.Count; o++) if (w.Asks(o, me)) Do(w, CommandKind.GiveLeave, o, Favour(w, me, o) >= 0 ? World.Yes : World.No);
        Haggle? table = null;
        for (int o = 0; o < w.Empires.Count; o++)
        {
            if (o == me || w.Offered(o, me) is not { } b) continue; Side give = Side.Of(b.Give), ask = Side.Of(b.Ask);
            bool yes = style.Deals && w.CanBargain(o, me, give, ask) == Refusal.None && (table ??= new Haggle(w)).Weigh(me, o, give, ask) >= 100; Do(w, CommandKind.AnswerBargain, o, yes ? 1 : 0); if (yes) table = null;
        }
    }

    /// <summary>One proposal at a time, to whoever it brings the most with.</summary>
    private void Propose(World w)
    {
        if (!style.Deals || w.Day < 1800) return; var table = new Haggle(w); int to = -1; (Side Give, Side Ask, long Gain) best = default;
        for (int o = 0; o < w.Empires.Count; o++) if (o != me && w.Empires[o].Alive && !w.Spoke(me, o) && w.Offered(o, me) is null && w.Regard(me, o) > -60 && table.Best(me, o) is { } x && x.Gain > best.Gain) { best = x; to = o; }
        if (to >= 0) Do(w, CommandKind.OfferBargain, to, best.Give.Packed, best.Ask.Packed);
    }

    /// <summary>In the chair it moves what brings it the most and can win; else it votes by what it gains.</summary>
    private void Meet(World w)
    {
        if (!style.Votes) return; var m = w.Moot;
        if (m.Stage == (int)MootStage.Calling && m.Chair == me)
        {
            var table = new Haggle(w); int motion = -1, target = -1; long most = Haggle.Mild;
            for (int k = 0; k < w.Content.Motions.Length; k++) for (int t = -1; t < (k == (int)Motion.Sanction ? w.Empires.Count : 0); t++)
            {
                if (w.CanMove(me, k, t) != Refusal.None) continue; long s = table.Stand(me, k, t); if (s <= 0) continue; var (yes, no) = table.Forecast(k, t, me); if (yes <= no) s /= 4;
                if (s > most) { most = s; motion = k; target = t; }
            }
            if (motion >= 0) Do(w, CommandKind.Propose, motion, target);
        }
        else if (w.Voting && !w.Empires[me].Pledged)
        {
            long s = new Haggle(w).Stand(me, m.Motion, m.Target); int vote = s > Haggle.Mild ? World.Yes : s < -Haggle.Mild ? World.No : 0; if (vote != w.Empires[me].Vote) Do(w, CommandKind.Vote, vote);
        }
    }

    /// <summary>Whether an empire would sign a pact with another: never with whoever is about to win.</summary>
    internal static bool Welcome(World w, int me, int o, Style style) => !(w.Holds(o) * 100 > w.Systems.Count * 40 || (!style.Peaceful && Close(w, o))) && w.Regard(me, o) > -30;

    /// <summary>Peaceful empires always want partners. The others want them while somebody is far stronger than they are, and never that one.</summary>
    private void Partners(World w, long mine)
    {
        var e = w.Empires[me]; int feared = Feared(me, [.. Enumerable.Range(0, w.Empires.Count).Select(o => o == me ? mine : Strength(w, o))]);
        for (int o = 0; o < w.Empires.Count; o++)
        {
            if (o == me || !w.Empires[o].Alive || w.AtWar(me, o)) continue;
            bool big = w.Holds(o) * 100 > w.Systems.Count * 40 || (!style.Peaceful && Close(w, o)); // whoever is about to win has no friends
            bool want = !big && Seeks(w, me, o, feared, style);
            if (w.Allied(me, o)) { if (!want && (big || w.Day - e.Pact[o] >= Its(w).Loyal)) Do(w, CommandKind.LeavePact, o); }
            else if (want && e.PactOffer[o] == 0) Do(w, CommandKind.OfferPact, o);
            else if (!want && e.PactOffer[o] == 1) Do(w, CommandKind.LeavePact, o);
        }
    }

    /// <summary>The strongest empire when it is far stronger than this one, or -1.</summary>
    internal static int Feared(int me, long[] navy) { int first = me; for (int o = 0; o < navy.Length; o++) if (navy[o] > navy[first]) first = o; return first != me && navy[first] >= Threat && navy[first] * 10 > navy[me] * 16 ? first : -1; }
    internal static bool Seeks(World w, int me, int o, int feared, Style style) => style.Peaceful || Nature.Of(w, me).Bonds switch
    {
        Bonds.Always => w.Allied(me, o) || w.Pacts(me) < Nature.Of(w, me).Room,
        Bonds.Useful => (feared >= 0 && o != feared) || Strength(w, o) * 10 > Strength(w, me) * 9, // as long as the other is worth more as a friend
        _ => w.Ruled(me, State.Round) || (feared >= 0 && o != feared),
    };

    private bool Touches(World w, int other)
    {
        foreach (var s in w.Systems) if (s.Owner == me) foreach (int v in s.Lanes) if (w.Systems[v].Owner == other) return true;
        return false;
    }

    // ---- fleets --------------------------------------------------------------------------------------------------------------

    private void Command(World w)
    {
        if (Mine(w) is { Count: > 0 }) w.Lead(me, () => Mine(w), style.Concentrate, attack: true, (k, a, b) => Do(w, k, a, b));
    }

    /// <summary>Plans the same navy as <see cref="Shipyards"/> and leaves the rest to the banners.</summary>
    private void Banners(World w)
    {
        var e = w.Empires[me]; int width = w.Content.Rules.CommandWidth, colonies = 0; foreach (var c in w.Colonies) if (c.Owner == me) colonies++;
        bool war = Array.IndexOf(e.AtWar, true) >= 0 || (w.SwarmUp && !Selfish(w)), full = e.Stock[(int)Res.Ore] > w.Storage(me) / 2;
        long wanted = (400_000L + colonies * 200_000L) * (war ? 2 : 1) * (full ? 2 : 1); int size = (int)(wanted * w.Content.Ships[0].Size / w.Content.Ships[0].Cost);
        int count = Math.Clamp(size * 2 / (width * 3), 1, 6), each = Math.Clamp(size / count / 10 * 10, World.MinBanner, World.MaxBanner);
        while (e.Banners.Count < count)
        {
            var free = Mine(w).Find(f => !f.Moving); Do(w, CommandKind.RaiseBanner, free?.Id ?? -1, 0, each); Do(w, CommandKind.OrderBanner, e.Banners[^1].Id, (int)Stance.Campaign, -1);
        }
        foreach (var b in e.Banners.ToArray()) if (b.Size * 6 < each * 5) Do(w, CommandKind.PlanBanner, b.Id, b.Template, each);
    }

    private List<Fleet> Mine(World w) { var l = new List<Fleet>(); foreach (var f in w.Fleets) if (f.Owner == me && f.Banner == 0) l.Add(f); return l; }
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
