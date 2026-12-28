namespace Space4X.Sim;

/// <summary>What one side of a bargain puts on the table. Pact, Truce and Peace bind both, whoever puts them there.</summary>
public enum Ware
{
    Nothing, Power, Ore, Food,
    /// <summary>One level of a technology in which the giver is ahead.</summary>
    Lesson,
    /// <summary>A system without colonies: nobody sells people.</summary>
    System,
    /// <summary>Neither attacks the other for as long as after a war.</summary>
    Truce, Pact, Peace,
    /// <summary>The giver goes to war with an empire that the other is fighting.</summary>
    War,
    /// <summary>A vote in the Moot that cannot be changed any more.</summary>
    Vote,
}

/// <summary>One thing for one thing.</summary>
/// <param name="N">Power, Ore and Food: whole units. Lesson: the technology. System: the system. War: the enemy. Vote: 1 for yes, 0 for no.</param>
public readonly record struct Side(Ware Ware, int N = 0)
{
    private const int Each = 10_000_000;
    /// <summary>A side as one number, for <see cref="Command"/>.</summary>
    public int Packed => (int)Ware * Each + Math.Clamp(N, 0, Each - 1);
    public static Side Of(int packed) => packed < 0 || packed / Each > (int)Ware.Vote ? new((Ware)(-1)) : new((Ware)(packed / Each), packed % Each);
    public bool IsStock => Ware is Ware.Power or Ware.Ore or Ware.Food;
    public bool Mutual => Ware is Ware.Truce or Ware.Pact or Ware.Peace;
    public Res Res => (Res)((int)Ware - 1);
}

/// <summary>Something that an empire has proposed to another. It stays for a while after the answer, so that nobody hears the same every day.</summary>
public sealed class Bargain : ISynced
{
    public int To, Give, Ask, Until; public bool Closed, Struck;
    public void Sync(Archive a) { a.Sync(ref To); a.Sync(ref Give); a.Sync(ref Ask); a.Sync(ref Until); a.Sync(ref Closed); a.Sync(ref Struck); }
}

/// <summary>Bargains between two empires, and what they think of each other.</summary>
public sealed partial class World
{
    /// <summary>What an empire thinks of another, from -100 to 100. Deeds move it and time wears it away.</summary>
    public int Regard(int empire, int of) => Empires[empire].Regard[of];

    private void Think(int who, int of, int by) { if (who >= 0 && of >= 0 && who != of) Empires[who].Regard[of] = Math.Clamp(Empires[who].Regard[of] + by, -100, 100); }

    private void Forget(int id)
    {
        if ((Day / R.DaysPerMonth + id) % R.RegardFade != 0) return; var all = Empires[id].Regard;
        for (int o = 0; o < all.Length; o++) all[o] -= Math.Sign(all[o]);
    }

    /// <summary>What is on the table between two empires, or null.</summary>
    public Bargain? Offered(int from, int to) { foreach (var b in Empires[from].Bargains) if (b.To == to && !b.Closed) return b; return null; }
    /// <summary>Whether an empire has proposed something to another not long ago, whatever came of it.</summary>
    public bool Spoke(int from, int to) { foreach (var b in Empires[from].Bargains) if (b.To == to) return true; return false; }

    /// <summary>Days until two empires that have just struck a bargain can strike another. In a war they can always talk about peace.</summary>
    public int NextBargain(int a, int b)
    {
        if (AtWar(a, b)) return 0; int day = 0; foreach (var (x, y) in new[] { (a, b), (b, a) }) foreach (var g in Empires[x].Bargains) if (g.To == y && g.Struck) day = Math.Max(day, g.Until);
        return Math.Max(0, day - Day);
    }

    /// <summary>The first day on which somebody can be taught again: people need time to learn.</summary>
    public int NextLesson(int empire) => Empires[empire].Taught == 0 ? 0 : Empires[empire].Taught + R.LessonDays;

    /// <summary>Whether one empire can give this to another today.</summary>
    public Refusal CanGive(int from, int to, Side s)
    {
        var e = Empires[from]; var o = Empires[to];
        switch (s.Ware)
        {
            case Ware.Nothing: return Refusal.None;
            case Ware.Power or Ware.Ore or Ware.Food: return s.N <= 0 ? Refusal.BadTarget : e.Stock[(int)s.Res] < s.N * 1000L ? Refusal.NoFunds : Refusal.None;
            case Ware.Lesson:
                if (s.N >= Content.Techs.Length || Content.SchoolOf[s.N] >= 0 || e.Techs[s.N] <= o.Techs[s.N]) return Refusal.BadTarget;
                return !CanResearch(to, s.N) ? Refusal.NotAllowed : Day < NextLesson(to) ? Refusal.Busy : Refusal.None;
            case Ware.System:
                if (s.N >= Systems.Count || Systems[s.N].Owner != from) return Refusal.BadTarget;
                if (Systems[s.N].SiegeBy >= 0 || s.N == e.Work.At || e.Work.Anchors.Contains(s.N) || Systems[s.N].Planets.Exists(p => Planets[p].Colony >= 0)) return Refusal.NotAllowed;
                if (SignedAway(s.N, to)) return Refusal.NotAllowed; // what was given away is not asked back
                return Systems[s.N].Lanes.Exists(v => Systems[v].Owner == to) ? Refusal.None : Refusal.OutOfReach;
            case Ware.Truce: return AtWar(from, to) || Allied(from, to) || Day - e.Since[to] < R.TruceDays / 2 ? Refusal.NotAllowed : Refusal.None;
            case Ware.Pact: return Allied(from, to) ? Refusal.BadTarget : AtWar(from, to) || Day < R.PactDay ? Refusal.NotAllowed : Pacts(from) >= PactRoom(from) || Pacts(to) >= PactRoom(to) ? Refusal.Full : Refusal.None;
            case Ware.Peace: return AtWar(from, to) ? Refusal.None : Refusal.BadTarget;
            case Ware.War: return s.N >= Empires.Count || s.N == from || s.N == to || !AtWar(to, s.N) || AtWar(from, s.N) ? Refusal.BadTarget : MayAttack(from, s.N);
            case Ware.Vote: return s.N > 1 || !Voting || e.Pledged ? Refusal.BadTarget : Refusal.None;
            default: return Refusal.BadTarget;
        }
    }

    /// <summary>Whether a whole bargain could be carried out today.</summary>
    public Refusal CanBargain(int from, int to, Side give, Side ask)
    {
        if (to < 0 || to >= Empires.Count || to == from || !Empires[to].Alive || !Empires[from].Alive) return Refusal.BadTarget;
        if (give.Ware == Ware.Nothing && ask.Ware == Ware.Nothing || (give.Ware == ask.Ware && give.Ware != Ware.Lesson && give.Ware != Ware.System)) return Refusal.BadTarget;
        if (AtWar(from, to) && give.Ware != Ware.Peace && ask.Ware != Ware.Peace) return Refusal.NotAllowed; // while the guns speak there is only one thing to talk about
        if (NextBargain(from, to) > 0) return Refusal.Busy;
        if (give.Mutual && ask.Mutual) return Refusal.BadTarget;
        return CanGive(from, to, give) is var no && no != Refusal.None ? no : CanGive(to, from, ask);
    }

    private Refusal OfferBargain(int me, int to, int give, int ask, bool dry)
    {
        Side g = Side.Of(give), a = Side.Of(ask);
        if (CanBargain(me, to, g, a) is var no && no != Refusal.None) return no; if (dry) return Refusal.None;
        var mine = Empires[me].Bargains; mine.RemoveAll(b => b.To == to);
        mine.Add(new Bargain { To = to, Give = give, Ask = ask, Until = Day + R.BargainDays });
        Events.Add(new(Day, EventKind.BargainOffered, me, to)); return Refusal.None;
    }

    private Refusal AnswerBargain(int me, int from, int yes, bool dry)
    {
        if (from < 0 || from >= Empires.Count || from == me || yes is < 0 or > 1 || Offered(from, me) is not { } b) return Refusal.BadTarget;
        Side g = Side.Of(b.Give), a = Side.Of(b.Ask);
        if (yes == 1 && CanBargain(from, me, g, a) is var no && no != Refusal.None) return no; if (dry) return Refusal.None;
        b.Closed = true; b.Until = Day + R.BargainDays;
        if (yes == 0) { Events.Add(new(Day, EventKind.BargainRefused, me, from)); return Refusal.None; }
        b.Struck = true; Events.Add(new(Day, EventKind.BargainStruck, from, me)); // first of all, so that whoever listens knows why the rest happens
        Hand(from, me, g); Hand(me, from, a);
        Think(me, from, a.Ware == Ware.Nothing ? GiftRegard(from, me, g) : R.BargainRegard); Think(from, me, g.Ware == Ware.Nothing ? GiftRegard(me, from, a) : R.BargainRegard);
        return Refusal.None;
    }

    /// <summary>How much better an empire thinks of whoever gives it something for nothing.</summary>
    public int GiftRegard(int from, int to, Side s) => s.IsStock ? (int)Math.Clamp(s.N * 1000L * 100 / Storage(to), 1, 25) : s.Ware is Ware.Lesson or Ware.System or Ware.War ? 15 : R.BargainRegard;

    private Refusal TakeBack(int me, int to, bool dry)
    {
        if (to < 0 || to >= Empires.Count || Offered(me, to) is not { } b) return Refusal.BadTarget;
        if (!dry) Empires[me].Bargains.Remove(b); return Refusal.None;
    }

    private void Hand(int from, int to, Side s)
    {
        var e = Empires[from]; var o = Empires[to];
        switch (s.Ware)
        {
            case Ware.Power or Ware.Ore or Ware.Food: e.Stock[(int)s.Res] -= s.N * 1000L; o.Stock[(int)s.Res] = Math.Max(o.Stock[(int)s.Res], Math.Min(Storage(to), o.Stock[(int)s.Res] + s.N * 1000L)); break; // not income: it comes only once
            case Ware.Lesson:
                o.Techs[s.N]++; o.Taught = Day; Events.Add(new(Day, EventKind.TechDone, to, s.N, o.Techs[s.N]));
                if (o.Research == s.N && !CanResearch(to, s.N)) o.Research = -1; break;
            case Ware.System:
                Systems[s.N].Owner = to; Systems[s.N].From = from; Systems[s.N].Fell = Systems[s.N].Signed = Day; o.Surveyed[s.N] = true; e.Finds.RemoveAll(f => f.System == s.N); Events.Add(new(Day, EventKind.SystemCeded, from, s.N, to)); GoHome(from, to); break;
            case Ware.Truce: e.Since[to] = o.Since[from] = Day; break;
            case Ware.Pact: Sign(from, to); break;
            case Ware.Peace: MakePeace(from, to); break;
            case Ware.War: Attack(from, s.N, UsualAim(from, s.N), 0); break;
            case Ware.Vote: e.Vote = s.N == 1 ? Yes : No; e.Pledged = true; break;
        }
    }

    private void Sign(int a, int b) { SetPact(a, b, true); Events.Add(new(Day, EventKind.PactSigned, a, b)); Stir(a, Deed.Pact); Stir(b, Deed.Pact); Think(a, b, R.PactRegard); Think(b, a, R.PactRegard); }

    /// <summary>Whether an empire may begin a war with another today.</summary>
    public Refusal MayAttack(int me, int other) => Ruled(me, State.Round) || Allied(me, other) || !Exposed(other, me) && (SilentUntil(me) > 0 || InForce(Motion.LongTruce) || Day - Empires[me].Since[other] < Truce(me)) ? Refusal.NotAllowed : Refusal.None;

    private void Attack(int me, int other, int aim, int first)
    {
        BreakTreaty(me, other); SetWar(me, other, true); SetGoal(me, other, aim, first); Events.Add(new(Day, EventKind.WarDeclared, me, other, aim)); Stir(me, Deed.War);
        Think(other, me, -R.WarRegard); for (int p = 0; p < Empires.Count; p++) if (p != me && Allied(p, other)) Think(p, me, -R.WarRegard / 2);
        CallPartners(me, other);
    }

    private void Lapse(int id) => Empires[id].Bargains.RemoveAll(b => b.Until <= Day || !Empires[b.To].Alive);
}
