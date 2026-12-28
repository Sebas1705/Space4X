using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Host;

/// <summary>What a step of the guide asks for: an order, handing an area to its adviser, starting the clock, or only patience.</summary>
public enum Ask { Order, Hand, Clock, Wait }

/// <param name="Id">Its texts are <c>guide.Id</c> and <c>guide.Id.text</c>.</param>
/// <param name="Order">The order that does it. When <paramref name="Free"/> is true any other answer is as good.</param>
/// <param name="Part">How far something has come, from 0 to 1, or -1.</param>
/// <param name="Args">What its text names.</param>
public sealed record Hint(string Id, Ask Ask, Command Order = default, Duties Hand = Duties.None, bool Free = false, double Part = -1, params object[] Args);

/// <summary>
/// The guide for a new player. It looks at the game as it is and says one thing to do next, so it needs no memory: a loaded game goes on where it was,
/// and whoever plays ahead of it is never sent back. First the player does each thing once, and then the guide offers an adviser for it.
/// </summary>
public static class Guide
{
    /// <summary>What a new player learns, in order. The page of help shows them.</summary>
    public static readonly string[] Lessons = ["research", "govern", "claim", "colonize", "banner", "expand", "pact", "work"];

    /// <param name="skipped">Steps that the player does not want now.</param>
    /// <param name="speed">Of the clock; 0 is stopped.</param>
    public static Hint? Next(Snapshot v, Content c, Func<string, bool> skipped, int speed)
    {
        if (v.Me is not { Alive: true } || v.Winner >= 0) return null;
        foreach (var h in Steps(v, c)) if (!skipped(h.Id)) return h;
        return speed == 0 ? new("clock", Ask.Clock) : Wait(v, c);
    }

    public static bool Learnt(Snapshot v, Content c, string lesson) => v.Me is { } me && lesson switch
    {
        "research" => me.Research >= 0 || me.Techs > 0, "govern" => v.Colonies.Any(x => x.Owner == me.Id && x.Policy != Policy.Direct), "claim" => me.Systems > 1, "colonize" => me.Colonies > 1,
        "banner" => me.Banners.Length > 0, "expand" => (v.Duties & Duties.Expand) != 0, "pact" => me.Pacts.Length > 0, _ => me.Work.At >= 0,
    };

    /// <summary>
    /// The answer that a careful ruler gives to a region: the least that soothes it, because the others hear of it.
    /// A promise is only for whoever cannot pay: it has to be kept.
    /// </summary>
    private static int Suit(Content c, RegionView r, Func<int, bool> can)
    {
        var answers = c.Demands[r.Asks].Answers; int best = -1;
        for (int i = 0; i < answers.Length; i++) if (answers[i] is { Relief: > 0, Promise: Promise.None } a && can(i) && (best < 0 || a.Precedent < answers[best].Precedent)) best = i;
        for (int i = 0; best < 0 && i < answers.Length; i++) if (can(i)) best = i;
        return best;
    }

    /// <summary>Everything worth doing now, the most urgent first.</summary>
    private static IEnumerable<Hint> Steps(Snapshot v, Content c)
    {
        var me = v.Me!; int id = me.Id; var rules = c.Rules; long ore = me.Stock[(int)Res.Ore]; bool Has(Duties d) => (v.Duties & d) != 0; Command Do(CommandKind k, int a, int b = 0, int x = 0) => new(k, id, a, b, x); bool Can(Command o) => v.Can(o) == Refusal.None;
        string Name(int e) => Texts.Empire(v, e); string Place(int s) => Texts.SystemName(v.Seed, s);

        // Somebody waits for an answer
        if (!Has(Duties.Finds)) foreach (var f in me.Finds) if (f.Open) for (int i = 0; i < c.Finds[f.Def].Choices.Length; i++) if (Can(Do(CommandKind.Decide, f.System, i))) { yield return new("find", Ask.Order, Do(CommandKind.Decide, f.System, i), Free: true, Args: Place(f.System)); break; }
        if (!Has(Duties.Regions)) foreach (var r in me.Regions) if (r.Asks >= 0 && Suit(c, r, i => Can(Do(CommandKind.AnswerRegion, r.Seat, i))) is >= 0 and var a) yield return new("region", Ask.Order, Do(CommandKind.AnswerRegion, r.Seat, a), Free: true, Args: Place(r.Seat));
        if (me.Rule.State != State.Round && me.Regions.FirstOrDefault(r => r.Warned) is { } torn && Can(Do(CommandKind.Reform, (int)State.Round))) yield return new("reform", Ask.Order, Do(CommandKind.Reform, (int)State.Round), Free: true, Args: Place(torn.Seat));
        if (!Has(Duties.People))
        {
            for (int s = 0; s < c.Seats.Length; s++) if (Can(Do(CommandKind.Appoint, s)) && v.Options.ContainsKey(Do(CommandKind.Appoint, s))) { yield return new("seat", Ask.Order, Do(CommandKind.Appoint, s, Math.Max(0, me.Council.Advised[s])), Free: true, Args: PersonTexts.Office(s)); break; }
            if (me.Council.A >= 0) yield return new("quarrel", Ask.Order, Do(CommandKind.TakeSide, me.Council.Side), Free: true);
        }
        if (!Has(Duties.Diplomacy))
        {
            if (v.Swarm is not null && me.Light is { Glow: Glow.Steady, DaysLeft: 0 }) for (int g = 2; g > 0; g--) if (Can(Do(CommandKind.SetGlow, g))) { yield return new("glow", Ask.Order, Do(CommandKind.SetGlow, g), Free: true); break; }
            if (v.Moot is { Stage: MootStage.Voting } hall && hall.Votes[id] == 0 && !hall.Pledged[id]) yield return new("vote", Ask.Order, Do(CommandKind.Vote, hall.Leaning[id] < 0 ? World.No : World.Yes), Free: true, Args: DealTexts.Motion(v, hall.Motion, hall.Target));
            // Paying is worth it only when they would take more than they ask for and nobody can stop them
            for (int i = 0; i < v.Dwellers.Length; i++) if (v.Dwellers[i] is { Raid: { Homeward: false, Robbing: false } raid } d && v.Systems[raid.Goal].Owner == id && me.Navy * 100 < raid.Worth * 13 && me.Stock[(int)c.Dwellers[d.Def].Takes] * rules.RaidTake / 50 >= d.Ore[(int)Approach.Pay] && Can(Do(CommandKind.Approach, i, (int)Approach.Pay)))
                yield return new("raiders", Ask.Order, Do(CommandKind.Approach, i, (int)Approach.Pay), Free: true, Args: Place(raid.Goal));
            // Leave for friends only: a yes brings the end of the game nearer
            foreach (var e in v.Empires) if (e.Alive && e.Work.Asks(id)) { bool friend = me.Pacts.Any(p => p.With == e.Id) || e.Regard >= 40; if (Can(Do(CommandKind.GiveLeave, e.Id, friend ? World.Yes : World.No))) yield return new(friend ? "leave" : "leave.no", Ask.Order, Do(CommandKind.GiveLeave, e.Id, friend ? World.Yes : World.No), Free: true, Args: Name(e.Id)); }
            foreach (var e in v.Empires) if (e.Alive && e.OffersPeace && me.Enemies.Contains(e.Id)) yield return new("peace", Ask.Order, Do(CommandKind.OfferPeace, e.Id), Args: Name(e.Id));
            foreach (var w in me.Wars) if (w.Lost * 2 > w.Limit && !v.Empires[w.With].GotOffer) yield return new("peace.ask", Ask.Order, Do(CommandKind.OfferPeace, w.With), Args: Name(w.With));
            foreach (var e in v.Empires) if (e.Alive && e.Offers.Contains(id) && Can(Do(CommandKind.OfferPact, e.Id))) yield return new("pact.accept", Ask.Order, Do(CommandKind.OfferPact, e.Id), Args: Name(e.Id));
        }
        if (!Has(Duties.Fleets)) foreach (var b in me.Banners) if (b.Stance != Stance.Campaign) yield return new("campaign", Ask.Order, Do(CommandKind.OrderBanner, b.Id, (int)Stance.Campaign, b.Base), Args: BannerTexts.Name(b.Id));

        // The Threshold, once it is within reach
        var ring = me.Work;
        if (ring.At < 0 && me.Techs >= rules.WorkTechs && Can(Do(CommandKind.BeginWork, me.Capital))) yield return new("work", Ask.Order, Do(CommandKind.BeginWork, me.Capital));
        if (ring.At >= 0 && ring.Stage < rules.WorkStages)
        {
            if (ring.Best >= 0 && Can(Do(CommandKind.SetAnchor, ring.Best))) yield return new("work.anchor", Ask.Order, Do(CommandKind.SetAnchor, ring.Best), Args: Place(ring.Best));
            if (Can(Do(CommandKind.RaiseWork, 0))) yield return ring.Part == WorkPart.Opening ? new("work.open", Ask.Order, Do(CommandKind.RaiseWork, 0), Args: WorkTexts.Years(rules.HoldDays)) : new("work.raise", Ask.Order, Do(CommandKind.RaiseWork, 0), Args: ring.Stage + 1);
            if (ring.Paid && !ring.Active && Can(Do(CommandKind.Research, c.Techs.Length))) yield return new("work.on", Ask.Order, Do(CommandKind.Research, c.Techs.Length));
        }

        // One after another, what an empire needs
        if (!Has(Duties.Research) && me.Research < 0 && Study(v, c) is >= 0 and var tech) yield return new("research", Ask.Order, Do(CommandKind.Research, tech), Args: Texts.Get("tech." + c.Techs[tech].Id));
        var home = v.Colonies.FirstOrDefault(x => x.Owner == id && x.System == me.Capital);
        if (!Has(Duties.Colonies)) foreach (var x in v.Colonies) if (x.Owner == id && x.Policy == Policy.Direct) { yield return new(x == home ? "govern" : "govern.more", Ask.Order, Do(CommandKind.SetGovernor, x.Id, (int)Policy.Growth, 20_000), Args: Place(x.System)); break; }
        bool late = v.Day >= 5 * SimHost.Year; int busy = me.Projects.Count(p => p.Kind == ProjectKind.Claim), least = me.Life.Least; bool settling = me.Projects.Any(p => p.Kind == ProjectKind.Colonize), powered = me.Income[(int)Res.Power] > 2 * rules.SystemUpkeep;
        if (me.Banners.Length == 0 && !Has(Duties.Fleets) && (me.Systems >= 3 || late)) yield return new("banner", Ask.Order, Do(CommandKind.RaiseBanner, -1, 0, 20));
        if (!Has(Duties.Expand))
        {
            int world = Enumerable.Range(0, v.Planets.Length).Where(p => v.Planets[p].Colony < 0 && v.Planets[p].Habitability >= least && v.Systems[v.Planets[p].System] is { SiegeBy: < 0 } s && s.Owner == id).OrderByDescending(p => v.Planets[p].Habitability * v.Planets[p].Size).FirstOrDefault(-1);
            if (me.Colonies < 2 && !settling && world >= 0 && ore >= v.Terms!.ColonizeCost) yield return new("colonize", Ask.Order, Do(CommandKind.Colonize, world), Args: Place(v.Planets[world].System));
            bool more = me.Systems + busy < 3 || (me.Colonies < 2 && !settling && world < 0 && me.Systems < 8);
            int system = Next(v, c, least); if (more && busy == 0 && powered && ore >= rules.ClaimCost && system >= 0) yield return new("claim", Ask.Order, Do(CommandKind.Claim, system), Args: Place(system));
            if ((me.Systems >= 3 || late && system < 0) && (me.Colonies >= 2 || settling || late && world < 0)) yield return new("expand", Ask.Hand, Hand: Duties.Expand);
        }
        bool spare = me.Surveyed.Count(x => x) > 8 && me.Finds.All(f => f.Open); // an explorer who teaches or listens does not look for signals
        if (!Has(Duties.Diplomacy) && Neighbour(v, c) is (>= 0 and var folk, var near))
        {
            // The others send teachers too, and whoever is late wins nobody: teachers first, because they cost no ore, and presents once there is enough of it
            var d = v.Dwellers[folk]; object[] who = [Place(d.System), DwellerTexts.Name(d)]; bool woo = d.Friend != id || d.Trust < (near == 1 ? rules.FolkTrust : d.RivalTrust > d.Trust + 10 ? 90 : rules.FolkFriend);
            if (Can(Do(CommandKind.Approach, folk, (int)Approach.Welcome))) yield return new("welcome", Ask.Order, Do(CommandKind.Approach, folk, (int)Approach.Welcome), Args: who);
            else if (woo && spare && Can(Do(CommandKind.Approach, folk, (int)Approach.Teach))) yield return new("teach", Ask.Order, Do(CommandKind.Approach, folk, (int)Approach.Teach), Args: who);
            else if (woo && (me.Colonies >= 2 || late) && ore >= d.Ore[(int)Approach.Gift] * 2 && Can(Do(CommandKind.Approach, folk, (int)Approach.Gift))) yield return new("folk", Ask.Order, Do(CommandKind.Approach, folk, (int)Approach.Gift), Args: who);
        }
        if (!Has(Duties.Diplomacy) && spare)
        {
            var far = Jumps(v); for (int i = 0; i < v.Dwellers.Length; i++) if (v.Dwellers[i] is { Stage: Dwelling.Free, Known: true, Foe: false } d && c.Dwellers[d.Def].Kind == DwellerKind.Guardian && d.Heard < rules.GuardLessons && far[d.System] <= FolkReach && v.Systems[d.System].Owner < 0 && Can(Do(CommandKind.Approach, i, (int)Approach.Listen))) { yield return new("listen", Ask.Order, Do(CommandKind.Approach, i, (int)Approach.Listen), Args: [Place(d.System), DwellerTexts.Name(d), d.Heard, rules.GuardLessons]); break; }
        }
        if (!Has(Duties.Colonies) && me.Colonies >= 3) yield return new("colonies", Ask.Hand, Hand: Duties.Colonies);
        if (!Has(Duties.Research) && me.Techs >= 4) yield return new("science", Ask.Hand, Hand: Duties.Research);
        if (!Has(Duties.Diplomacy) && me.Pacts.Length == 0 && me.Offers.Length < 2 && v.Day >= rules.PactDay)
            foreach (int e in v.Empires.Where(e => e.Id != id && e.Alive && !me.Enemies.Contains(e.Id) && !me.Offers.Contains(e.Id)).OrderBy(e => Far(v, me.Capital, e.Capital)).Select(e => e.Id)) if (Can(Do(CommandKind.OfferPact, e))) { yield return new("pact", Ask.Order, Do(CommandKind.OfferPact, e), Args: Name(e)); break; }
        if (!Has(Duties.Diplomacy) && me.Banners.Length > 0 && v.Day >= 25 * SimHost.Year) yield return new("diplomacy", Ask.Hand, Hand: Duties.Diplomacy);
        if (!Has(Duties.Fleets) && me.Banners.Length is > 0 and < World.MaxBanners && ore >= rules.MusterReserve && Navy(v, c) - me.Banners.Sum(b => b.Size) is >= 20 and var lack) yield return new("banner.more", Ask.Order, Do(CommandKind.RaiseBanner, -1, 0, lack >= 80 ? 80 : lack >= 40 ? 40 : 20));
    }

    /// <summary>The size of the navy that keeps the neighbours respectful: it grows with the colonies.</summary>
    private static int Navy(Snapshot v, Content c) { var me = v.Me!; return (int)((400_000L + me.Colonies * 200_000L) * (me.Enemies.Length > 0 ? 2 : 1) * c.Ships[0].Size / c.Ships[0].Cost); }

    private static long Far(Snapshot v, int a, int b) { long x = v.Systems[a].X - v.Systems[b].X, y = v.Systems[a].Y - v.Systems[b].Y; return x * x + y * y; }

    /// <summary>The cheapest technology that the empire is living through, or the cheapest of all.</summary>
    private static int Study(Snapshot v, Content c) => Enumerable.Range(0, c.Techs.Length).Where(t => v.Can(new(CommandKind.Research, v.Human, t)) == Refusal.None).OrderBy(t => v.Terms!.Practised[t] ? 0 : 1).ThenBy(t => v.Terms!.Techs[t]).ThenBy(t => t).FirstOrDefault(-1);

    /// <summary>The one people worth befriending, and how many jumps away it lives: the one that trusts this empire most, then the nearest. Presents for several at once win nobody, and nobody leaves a friend for less than 25 points.</summary>
    private static (int, int) Neighbour(Snapshot v, Content c)
    {
        var far = Jumps(v);
        return Enumerable.Range(0, v.Dwellers.Length).Where(i => v.Dwellers[i] is { Stage: Dwelling.Free, Known: true, Foe: false } d && c.Dwellers[d.Def].Kind == DwellerKind.Folk && far[d.System] <= FolkReach && (d.Friend == v.Human || d.Friend < 0 && d.RivalTrust <= d.Trust + 25))
            .OrderByDescending(i => v.Dwellers[i].Trust).ThenBy(i => far[v.Dwellers[i].System]).Select(i => (i, far[v.Dwellers[i].System])).DefaultIfEmpty((-1, 99)).First();
    }

    /// <summary>Jumps from the nearest system of the player, or 99 when it is more than <see cref="FolkReach"/>.</summary>
    private static int[] Jumps(Snapshot v)
    {
        var far = new int[v.Systems.Length]; Array.Fill(far, 99); for (int s = 0; s < far.Length; s++) if (v.Systems[s].Owner == v.Human) far[s] = 0;
        for (int step = 1; step <= FolkReach; step++) foreach (var (a, b) in v.Lanes) { if (far[a] == step - 1 && far[b] > step) far[b] = step; if (far[b] == step - 1 && far[a] > step) far[a] = step; }
        return far;
    }

    private const int FolkReach = 4;

    /// <summary>The free neighbour with the best worlds.</summary>
    private static int Next(Snapshot v, Content c, int least)
    {
        var me = v.Me!; int best = -1; long most = -1;
        foreach (var (a, b) in v.Lanes) foreach (var (from, to) in new[] { (a, b), (b, a) })
        {
            if (v.Systems[from].Owner != me.Id || v.Systems[to].Owner >= 0 || !me.Surveyed[to] || v.Dwellers.Any(d => d.System == to && d.Stage == Dwelling.Free && !(DwellerTexts.Kind(d) == DwellerKind.Guardian && d.Heard >= c.Rules.GuardLessons))) continue; long worth = v.Systems[to].Planets.Sum(p => v.Planets[p].Habitability >= least ? 1000L + v.Planets[p].Habitability * v.Planets[p].Size : 1); if (worth > most || (worth == most && to < best)) { best = to; most = worth; }
        }
        return best;
    }

    private static Hint Wait(Snapshot v, Content c)
    {
        var me = v.Me!; double Of(long part, long all) => Math.Clamp(part / (double)Math.Max(1, all), 0, 1);
        if (me.Work is { At: >= 0, Open: true } open) return new("wait.open", Ask.Wait, Part: open.Percent / 100.0, Args: WorkTexts.Years(open.OpenDays)); if (me.Reign > 0) return new("wait.crown", Ask.Wait, Part: Of(me.Reign, c.Rules.HoldDays), Args: [WorkTexts.Years(c.Rules.HoldDays - me.Reign), c.Rules.DominationPercent]);
        if (me.Work.At >= 0) return new("wait.work", Ask.Wait, Part: (me.Work.Stage + me.Work.Percent / 100.0) / c.Rules.WorkStages, Args: [me.Work.Stage, c.Rules.WorkStages]);
        if (me.Enemies.Length > 0) return new("wait.war", Ask.Wait, Args: Texts.Empire(v, me.Enemies[0]));
        if (me.Colonies < 3 && me.Projects.Where(p => p.Kind is ProjectKind.Claim or ProjectKind.Colonize).OrderBy(p => p.DaysLeft).FirstOrDefault() is { } p) return new("wait." + p.Kind, Ask.Wait, Part: 1 - Of(p.DaysLeft, p.Days), Args: p.DaysLeft);
        if (me.Colonies < 2) return new("wait.ore", Ask.Wait, Part: Of(me.Stock[(int)Res.Ore], v.Terms!.ColonizeCost));
        if (me.Systems < 3 && (v.Duties & Duties.Expand) == 0) return new("wait.claim", Ask.Wait, Part: Of(me.Stock[(int)Res.Ore], c.Rules.ClaimCost));
        if (me.Techs >= c.Rules.WorkTechs && !v.WayKnown) return new("wait.way", Ask.Wait);
        return new("wait.goal", Ask.Wait, Part: Of(me.Techs, c.Rules.WorkTechs), Args: [Math.Min(me.Techs, c.Rules.WorkTechs), c.Rules.WorkTechs]);
    }
}
