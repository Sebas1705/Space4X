namespace Space4X.Sim;

public sealed partial class World
{
    public const int MaxQueue = 5, MaxSurveys = 2, MaxClaims = 2, MaxColonizations = 2;

    /// <summary>
    /// Checks a command and applies it at once. A refused command changes nothing.
    /// SetGovernor: A colony, B policy, C ore per month. BuildFacility / BuildShip: A colony, B definition. Survey / Claim: A system. Colonize: A planet.
    /// Research: A tech. Move: A fleet, B system. Split: A fleet, B percent that leaves. Merge: A fleet that stays, B fleet that joins.
    /// DeclareWar: A empire, B an <see cref="Aim"/>, C 1 + the system a war for the border is about, or 0 for the best one. OfferPeace: A empire, B 1 to give it what it asks for. OfferPact: A empire. LeavePact: A empire; it also takes back an offer.
    /// BeginWork: A system with a colony. RaiseWork: gives the next stage what it asks for. SetAnchor: A system. GiveLeave: A who builds, B 1 yes or 2 no. Research with <see cref="WorkResearch"/>: work on it. Study: A system with a signal. Decide: A system with an open find, B answer.
    /// RaiseBanner: A fleet or -1 for a new one, B template, C size. PlanBanner: A banner, B template, C size. OrderBanner: A banner, B stance, C system to rest in or -1. DropBanner: A banner. SetGlow: A how it shows itself to the duskwings.
    /// Appoint: A seat, B which of its candidates. Dismiss: A seat. TakeSide: A 0 or 1 for one of the two who quarrel, 2 for neither. Reform: A the state it changes to.
    /// OfferBargain: A empire, B what I give, C what I ask, each a packed <see cref="Side"/>. AnswerBargain: A who offered, B 1 to accept or 0. TakeBack: A empire. Propose: A motion, B its target or -1. Vote: A 1 yes, 2 no, 0 neither. Approach: A which of the inhabitants, B an <see cref="Approach"/>, C the empire to rob when it hires raiders.
    /// </summary>
    public Refusal Submit(Command c)
    {
        if (c.Empire < 0 || c.Empire >= Empires.Count || !Empires[c.Empire].Alive) return Refusal.NotYours;
        var r = Apply(c, Empires[c.Empire], dry: false);
        if (r == Refusal.None) Log.Add((Day, c));
        return r;
    }

    /// <summary>What <see cref="Submit"/> would answer right now, without doing it.</summary>
    public Refusal Check(Command c) => c.Empire < 0 || c.Empire >= Empires.Count || !Empires[c.Empire].Alive ? Refusal.NotYours : Apply(c, Empires[c.Empire], dry: true);

    public Fleet? FindFleet(int id) { foreach (var f in Fleets) if (f.Id == id) return f; return null; }

    /// <summary>Every case checks everything first; with <paramref name="dry"/> it stops there.</summary>
    private Refusal Apply(Command c, Empire e, bool dry)
    {
        int me = c.Empire;
        switch (c.Kind)
        {
            case CommandKind.SetGovernor:
            {
                if (OwnColony(c.A, me, out var colony) is var no && no != Refusal.None) return no;
                if (c.B < 0 || c.B > (int)Policy.Science || c.C is < 0 or > 1_000_000) return Refusal.BadTarget;
                if (dry) return Refusal.None;
                colony.Policy = c.B; colony.Budget = c.C;
                if (c.B == (int)Policy.Direct) { e.Stock[(int)Res.Ore] += colony.Funds; colony.Funds = 0; colony.Budget = 0; }
                return Refusal.None;
            }
            case CommandKind.BuildFacility:
            {
                if (OwnColony(c.A, me, out var colony) is var no && no != Refusal.None) return no;
                if (c.B < 0 || c.B >= Content.Facilities.Length) return Refusal.BadTarget;
                if (colony.Policy != (int)Policy.Direct) return Refusal.NotAllowed; // the governor decides here
                if (colony.Queue.Count >= MaxQueue) return Refusal.Busy;
                if (FreeSites(colony) <= 0) return Refusal.Full;
                if (!Pay(e, FacilityCost(me, c.B), dry)) return Refusal.NoFunds;
                if (dry) return Refusal.None;
                Enqueue(colony, ship: false, c.B); return Refusal.None;
            }
            case CommandKind.ClearSite: return OwnColony(c.A, me, out var cleared) is var bad && bad != Refusal.None ? bad : Clear(cleared, c.B, dry);
            case CommandKind.BuildShip:
            {
                if (OwnColony(c.A, me, out var colony) is var no && no != Refusal.None) return no;
                if (c.B < 0 || c.B >= Content.Ships.Length) return Refusal.BadTarget;
                if (colony.Built < 3) return Refusal.NotAllowed;
                if (colony.Queue.Count >= MaxQueue) return Refusal.Busy;
                if (!Pay(e, ShipCost(me, c.B), dry)) return Refusal.NoFunds;
                if (dry) return Refusal.None;
                Enqueue(colony, ship: true, c.B); return Refusal.None;
            }
            case CommandKind.Survey:
                if (c.A < 0 || c.A >= Systems.Count || e.Surveyed[c.A]) return Refusal.BadTarget;
                if (Has(e, ProjectKind.Survey, c.A) || Explorers(e) >= MaxSurveys) return Refusal.Busy;
                if (!Systems[c.A].Lanes.Exists(v => e.Surveyed[v])) return Refusal.OutOfReach;
                return dry ? Refusal.None : Start(e, ProjectKind.Survey, c.A, SurveyDays(me));
            case CommandKind.Claim:
                if (c.A < 0 || c.A >= Systems.Count || Systems[c.A].Owner >= 0 || !e.Surveyed[c.A] || (SwarmUp && c.A == Swarm.Nest)) return Refusal.BadTarget;
                if (Inhabited(me, c.A)) return Refusal.NotAllowed;
                if (Has(e, ProjectKind.Claim, c.A) || Count(e, ProjectKind.Claim) >= MaxClaims) return Refusal.Busy;
                if (!Systems[c.A].Lanes.Exists(v => Systems[v].Owner == me)) return Refusal.OutOfReach;
                if (!Pay(e, R.ClaimCost, dry)) return Refusal.NoFunds;
                return dry ? Refusal.None : Start(e, ProjectKind.Claim, c.A, R.ClaimDays);
            case CommandKind.Colonize:
                if (c.A < 0 || c.A >= Planets.Count || Planets[c.A].Colony >= 0 || Planets[c.A].Habitability < MinHabitability(me)) return Refusal.BadTarget;
                if (Systems[Planets[c.A].System].Owner != me) return Refusal.NotYours;
                if (Has(e, ProjectKind.Colonize, c.A) || Count(e, ProjectKind.Colonize) >= MaxColonizations) return Refusal.Busy;
                if (!Pay(e, ColonizeCost(me), dry)) return Refusal.NoFunds;
                return dry ? Refusal.None : Start(e, ProjectKind.Colonize, c.A, ColonizeDays(me));
            case CommandKind.Research:
                if (c.A < 0 || c.A > Content.Techs.Length || !CanResearch(me, c.A)) return Refusal.BadTarget;
                if (!dry) e.Research = c.A;
                return Refusal.None;
            case CommandKind.Move:
            {
                if (OwnFleet(c.A, me, out var f) is var no && no != Refusal.None) return no;
                if (c.B < 0 || c.B >= Systems.Count) return Refusal.BadTarget;
                // A fleet between two systems first arrives; the new way starts there.
                bool under = f.Moving && f.DaysToNext > 0; int from = under ? f.Path[0] : f.System;
                var way = Route(me, from, c.B);
                if (way is null) return Refusal.OutOfReach;
                if (dry) return Refusal.None;
                if (under) way.Insert(0, from); else f.DaysToNext = 0;
                f.Path = way; Sent(f, c.B); return Refusal.None;
            }
            case CommandKind.Split:
            {
                if (OwnFleet(c.A, me, out var f) is var no && no != Refusal.None) return no;
                if (c.B is < 1 or > 99) return Refusal.BadTarget;
                if (f.Moving) return Refusal.Busy;
                var part = new int[f.Ships.Length]; int moved = 0, all = 0;
                for (int i = 0; i < part.Length; i++) { part[i] = f.Ships[i] * c.B / 100; moved += part[i]; all += f.Ships[i]; }
                if (moved == 0 || moved == all) return Refusal.BadTarget;
                if (dry) return Refusal.None;
                for (int i = 0; i < part.Length; i++) f.Ships[i] -= part[i];
                for (int i = 0; i < part.Length; i++) if (f.Ships[i] == 0) f.Damage[i] = 0;
                Fleets.Add(new Fleet { Id = NextFleet++, Owner = me, System = f.System, Supply = f.Supply, Ships = part, Damage = new long[part.Length] });
                return Refusal.None;
            }
            case CommandKind.Merge:
            {
                if (OwnFleet(c.A, me, out var a) is var no && no != Refusal.None) return no;
                if (OwnFleet(c.B, me, out var b) is var no2 && no2 != Refusal.None) return no2;
                if (a == b || a.System != b.System || a.Moving || b.Moving) return Refusal.BadTarget;
                if (dry) return Refusal.None;
                Join(a, b); Unite(a, b);
                Fleets.Remove(b); return Refusal.None;
            }
            case CommandKind.DeclareWar:
                if (c.A < 0 || c.A >= Empires.Count || c.A == me || !Empires[c.A].Alive || e.AtWar[c.A]) return Refusal.BadTarget;
                if (MayAttack(me, c.A) is var peace && peace != Refusal.None) return peace;
                if (MayAsk(me, c.A, c.B, c.C) is var ask && ask != Refusal.None) return ask;
                if (dry) return Refusal.None;
                Attack(me, c.A, c.B, c.C); return Refusal.None;
            case CommandKind.OfferPeace:
                if (c.A < 0 || c.A >= Empires.Count || !AtWar(me, c.A)) return Refusal.BadTarget;
                if (c.B is < 0 or > 1 || (c.B == 1 && GoalOf(c.A, me) is null)) return Refusal.BadTarget;
                if (dry) return Refusal.None;
                if (c.B == 1) { MakePeace(me, c.A, c.A); return Refusal.None; }
                e.PeaceOffer[c.A] = 1;
                if (Empires[c.A].PeaceOffer[me] == 1) MakePeace(me, c.A);
                return Refusal.None;
            case CommandKind.BeginWork: return BeginWork(me, c.A, dry);
            case CommandKind.AnswerRegion: return AnswerRegion(me, c.A, c.B, dry);
            case CommandKind.RaiseBanner: return RaiseBanner(c, e, dry);
            case CommandKind.PlanBanner: return PlanBanner(c, dry);
            case CommandKind.OrderBanner: return OrderBanner(c, dry);
            case CommandKind.DropBanner: return DropBanner(c, e, dry);
            case CommandKind.SetGlow: return SetGlow(me, c.A, dry);
            case CommandKind.Appoint: return Appoint(me, c.A, c.B, dry);
            case CommandKind.Dismiss: return Dismiss(me, c.A, dry);
            case CommandKind.TakeSide: return TakeSide(me, c.A, dry);
            case CommandKind.Reform: return Reform(me, c.A, dry);
            case CommandKind.OfferBargain: return OfferBargain(me, c.A, c.B, c.C, dry);
            case CommandKind.AnswerBargain: return AnswerBargain(me, c.A, c.B, dry);
            case CommandKind.TakeBack: return TakeBack(me, c.A, dry);
            case CommandKind.Propose: return Move(me, c.A, c.B, dry);
            case CommandKind.Vote: return CastVote(me, c.A, dry);
            case CommandKind.Approach: return Approached(me, c.A, c.B, c.C, dry);
            case CommandKind.RaiseWork: return RaiseWork(me, dry);
            case CommandKind.SetAnchor: return SetAnchor(me, c.A, dry);
            case CommandKind.GiveLeave: return GiveLeave(me, c.A, c.B, dry);
            case CommandKind.OfferPact:
                if (c.A < 0 || c.A >= Empires.Count || c.A == me || !Empires[c.A].Alive || Allied(me, c.A)) return Refusal.BadTarget;
                if (AtWar(me, c.A) || Day < R.PactDay) return Refusal.NotAllowed;
                if (Pacts(me) >= PactRoom(me)) return Refusal.Full;
                if (e.PactOffer[c.A] == 1) return Refusal.Busy;
                if (dry) return Refusal.None;
                e.PactOffer[c.A] = 1;
                if (Empires[c.A].PactOffer[me] == 1 && Pacts(c.A) < PactRoom(c.A)) Sign(me, c.A);
                else Events.Add(new(Day, EventKind.PactOffered, me, c.A));
                return Refusal.None;
            case CommandKind.LeavePact:
                if (c.A < 0 || c.A >= Empires.Count || c.A == me || (!Allied(me, c.A) && e.PactOffer[c.A] == 0)) return Refusal.BadTarget;
                if (dry) return Refusal.None;
                if (Allied(me, c.A)) EndPact(me, c.A); else e.PactOffer[c.A] = 0;
                return Refusal.None;
            case CommandKind.Study:
            {
                if (FindAt(me, c.A) is not { Open: false }) return Refusal.BadTarget;
                if (Has(e, ProjectKind.Study, c.A) || Explorers(e) >= MaxSurveys) return Refusal.Busy;
                return dry ? Refusal.None : Start(e, ProjectKind.Study, c.A, StudyDays(me));
            }
            case CommandKind.Decide:
            {
                if (FindAt(me, c.A) is not { Open: true } f || c.B < 0 || c.B >= Content.Finds[f.Def].Choices.Length) return Refusal.BadTarget;
                if (!CanAnswer(me, Content.Finds[f.Def].Choices[c.B])) return Refusal.NotAllowed;
                if (!Pay(e, FindCost(me, Content.Finds[f.Def].Choices[c.B]), dry)) return Refusal.NoFunds;
                if (!dry) Decide(me, f, c.B);
                return Refusal.None;
            }
            default: return Refusal.BadTarget;
        }
    }

    private Refusal OwnColony(int id, int me, out Colony c) { c = null!; if (id < 0 || id >= Colonies.Count) return Refusal.BadTarget; c = Colonies[id]; return c.Owner == me ? Refusal.None : Refusal.NotYours; }
    private Refusal OwnFleet(int id, int me, out Fleet f) { f = FindFleet(id)!; return f is null ? Refusal.BadTarget : f.Owner == me ? Refusal.None : Refusal.NotYours; }
    private static bool Has(Empire e, ProjectKind k, int target) => e.Projects.Exists(p => p.Kind == (int)k && p.Target == target);
    public static int Count(Empire e, ProjectKind k) { int n = 0; foreach (var p in e.Projects) if (p.Kind == (int)k) n++; return n; }
    /// <summary>Explorers at work: they survey, study, teach and listen.</summary>
    public static int Explorers(Empire e) => Count(e, ProjectKind.Survey) + Count(e, ProjectKind.Study) + Count(e, ProjectKind.Teach) + Count(e, ProjectKind.Listen);
    private static Refusal Start(Empire e, ProjectKind k, int target, int days) { e.Projects.Add(new Project { Kind = (int)k, Target = target, DaysLeft = days, Days = days }); return Refusal.None; }
    private static bool Pay(Empire e, long ore, bool dry) { if (e.Stock[(int)Res.Ore] < ore) return false; if (!dry) e.Stock[(int)Res.Ore] -= ore; return true; }

    /// <summary>Building sites left, counting what is already in the queue.</summary>
    public int FreeSites(Colony c) { int n = Planets[c.Planet].Size - c.Built; foreach (var o in c.Queue) if (!o.Ship) n--; return n; }

    private void Enqueue(Colony c, bool ship, int def)
    {
        int days = ship ? Content.Ships[def].Days : Content.Facilities[def].Days;
        c.Queue.Add(new Order { Ship = ship, Def = def, DaysLeft = Math.Max(1, days * 100 / (100 + Bonus(c.Owner, Effect.Build))) });
    }

    private void SetWar(int a, int b, bool war)
    {
        foreach (var (x, y) in new[] { (a, b), (b, a) }) { Empires[x].AtWar[y] = war; Empires[x].Since[y] = Day; Empires[x].PeaceOffer[y] = 0; Empires[x].PactOffer[y] = 0; Empires[x].Helping[y] = 0; Empires[x].Lost[y] = 0; Empires[x].Stake[y] = war ? Holds(x) : 0; Empires[x].Goals.RemoveAll(g => g.Against == y); }
    }

    public int Holds(int empire) { int n = 0; foreach (var s in Systems) if (s.Owner == empire) n++; return n; }

    private void MakePeace(int a, int b, int winner = -1)
    {
        Sign(a, b, winner);
        SetWar(a, b, false);
        Events.Add(new(Day, EventKind.PeaceSigned, a, b)); Stir(a, Deed.Peace); Stir(b, Deed.Peace); GoHome(a, b);
        // Whoever only came to help goes home as well.
        for (int h = 0; h < Empires.Count; h++) { if (AtWar(h, a) && Empires[h].Helping[a] == b + 1) MakePeace(h, a); if (AtWar(h, b) && Empires[h].Helping[b] == a + 1) MakePeace(h, b); }
    }

    private void GoHome(int a, int b)
    {
        foreach (var f in Fleets) if (f.Owner == a || f.Owner == b)
        {
            // Nobody stays inside a border that has just closed, and no planned way crosses one.
            if (MayEnter(f.Owner, f.System) && f.Path.TrueForAll(s => MayEnter(f.Owner, s))) continue;
            bool under = f.Moving && f.DaysToNext > 0; int from = under ? f.Path[0] : f.System;
            f.Path = Route(f.Owner, from, SystemOf(Empires[f.Owner].Capital)) ?? [];
            if (under) f.Path.Insert(0, from); else f.DaysToNext = 0;
        }
    }
}
