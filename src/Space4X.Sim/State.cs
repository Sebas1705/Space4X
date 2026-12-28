namespace Space4X.Sim;

public enum Policy { Direct, Growth, Industry, Science }
public enum Leaning { Loyal, Autonomist }
public enum ProjectKind { Survey, Claim, Colonize, Study, Teach, Listen }
/// <summary>Why a governor did what it did in its last review.</summary>
public enum GovernorReason { None, Shortage, Priority, NoWorkers, NoBudget, Full, Busy, Wild }

public sealed class StarSystem : ISynced
{
    public int X, Y, Owner = -1, SiegeBy = -1, Dim; // Dim: thousandths of its light that the duskwings have taken
    public int Scar, Wrecks, WreckDay, From = -1, Fell, Signed; // thousandths of it that lie in ruins, the ships that died here and the day of the last one; who had it before the last conquest, the day it fell and the day it was signed over
    public long Siege;
    public List<int> Lanes = [], Planets = [];
    public void Sync(Archive a) { a.Sync(ref X); a.Sync(ref Y); a.Sync(ref Owner); a.Sync(ref SiegeBy); a.Sync(ref Dim); a.Sync(ref Scar); a.Sync(ref Wrecks); a.Sync(ref WreckDay); a.Sync(ref From); a.Sync(ref Fell); a.Sync(ref Signed); a.Sync(ref Siege); a.Sync(Lanes); a.Sync(Planets); }
}

public sealed class Planet : ISynced
{
    public int System, Size, Habitability, Colony = -1, Ground; // see Ground
    public int[] Richness = new int[4]; // percent, by resource
    public void Sync(Archive a) { a.Sync(ref System); a.Sync(ref Size); a.Sync(ref Habitability); a.Sync(ref Colony); a.Sync(ref Ground); a.Sync(ref Richness); }
}

/// <summary>Many people who share species and leaning. Cost depends on the number of groups, not on how many people there are.</summary>
public sealed class PopGroup : ISynced
{
    public int Species, Leaning;
    public long Amount;
    public void Sync(Archive a) { a.Sync(ref Species); a.Sync(ref Leaning); a.Sync(ref Amount); }
}

public sealed class Order : ISynced
{
    public bool Ship; public int Def, DaysLeft, Banner; // Banner: the plan a ship is built for, or 0
    public void Sync(Archive a) { a.Sync(ref Ship); a.Sync(ref Def); a.Sync(ref DaysLeft); a.Sync(ref Banner); }
}

public sealed class Colony : ISynced
{
    public int Planet, Owner, Policy, Stability = 100, LastBuilt = -1, LastReason;
    public long Budget, Funds, Unemployed;
    public int[] Facilities = new int[4];
    public long[] LastOutput = new long[4]; // net of nothing: gross production of the last review, for reports
    public List<PopGroup> Pops = [];
    public List<Order> Queue = [];
    public long Population { get { long n = 0; foreach (var p in Pops) n += p.Amount; return n; } }
    public int Built { get { int n = 0; foreach (int f in Facilities) n += f; return n; } }
    public void Sync(Archive a)
    {
        a.Sync(ref Planet); a.Sync(ref Owner); a.Sync(ref Policy); a.Sync(ref Stability); a.Sync(ref LastBuilt); a.Sync(ref LastReason);
        a.Sync(ref Budget); a.Sync(ref Funds); a.Sync(ref Unemployed); a.Sync(ref Facilities); a.Sync(ref LastOutput); a.Sync(Pops); a.Sync(Queue);
    }
}

public sealed class Project : ISynced
{
    public int Kind, Target, DaysLeft, Days;
    public void Sync(Archive a) { a.Sync(ref Kind); a.Sync(ref Target); a.Sync(ref DaysLeft); a.Sync(ref Days); }
}

/// <summary>
/// The Threshold of an empire: where it stands (-1 for nowhere), the stages it has and whether the next one has what it asked for; the systems with an anchor, the day on which
/// the others were asked, who said yes and who said no, and for how many days the way has been open.
/// </summary>
public sealed class Work : ISynced
{
    public int At = -1, Stage, Since, Held; public bool Paid; public List<int> Anchors = [], For = [], Against = [];
    public void Sync(Archive a) { a.Sync(ref At); a.Sync(ref Stage); a.Sync(ref Paid); a.Sync(ref Since); a.Sync(ref Held); a.Sync(Anchors); a.Sync(For); a.Sync(Against); }
}

public sealed class Empire : ISynced
{
    public int Species, Capital, Research = -1;
    public bool Alive = true;
    public long Progress;
    public long[] Stock = new long[4], Income = new long[4], Accumulating = new long[4];
    public int[] Techs = [], PeaceOffer = [];
    public bool[] Surveyed = [], AtWar = [];
    public int[] Since = []; // the day of the last change between war and peace with each empire
    public int[] Pact = [], PactOffer = []; // with each empire: the day after it was signed, or 0
    public int[] Stake = [], Lost = [], Helping = []; // for each war: systems when it began, systems lost to that enemy, and 1 + the partner it is fought for
    public List<Goal> Goals = []; // what it wants from the wars it has begun
    public Work Work = new(); public int Reign; // days for which it has held most of the galaxy
    public bool[] Seen = []; // kinds of finds
    public List<Project> Projects = []; public List<Find> Finds = []; public List<Boon> Boons = []; public List<Tale> Tales = []; public List<Region> Regions = []; public List<Banner> Banners = [];
    public int Glow, GlowSince; public long Deed; // how it shows itself to the duskwings, since when, and the damage it has done to them
    public List<Person> People = [], Hopefuls = []; public int[] Vacant = []; public Quarrel Quarrel = new(); public int State, Settled; // who runs it, who would like to, and since when each chair is empty; how it is ruled, and from which day
    public int[] Regard = []; public List<Bargain> Bargains = []; public int Taught, Vote; public bool Pledged; // what it thinks of each empire, what it has proposed, the day of its last lesson, and its vote in the Moot
    public int Temper; public bool[] Met = []; // its character, and whom it has met
    public int Precedent; // thousandths: how much its regions have seen that whoever asks is given
    public int Past = World.NoPast, Twin = -1; // where its people come from, and the planet of the second cradle
    public int Parent = -1, Seat = -1; // the empire it left and the seat of the region it was, or -1
    public void Sync(Archive a)
    {
        a.Sync(ref Species); a.Sync(ref Capital); a.Sync(ref Research); a.Sync(ref Alive); a.Sync(ref Progress); a.Sync(ref Stock); a.Sync(ref Income);
        a.Sync(ref Accumulating); a.Sync(ref Techs); a.Sync(ref PeaceOffer); a.Sync(ref Surveyed); a.Sync(ref AtWar); a.Sync(ref Since); a.Sync(Projects);
        a.Sync(ref Seen); a.Sync(Finds); a.Sync(Boons); a.Sync(ref Pact); a.Sync(ref PactOffer); a.Sync(ref Stake); a.Sync(ref Lost); a.Sync(ref Helping); Work.Sync(a); a.Sync(ref Reign);
        a.Sync(Regions); a.Sync(ref Parent); a.Sync(ref Seat); a.Sync(Banners); a.Sync(ref Glow); a.Sync(ref GlowSince); a.Sync(ref Deed);
        a.Sync(People); a.Sync(Hopefuls); a.Sync(ref Vacant); Quarrel.Sync(a); a.Sync(ref State); a.Sync(ref Settled);
        a.Sync(ref Regard); a.Sync(Bargains); a.Sync(ref Taught); a.Sync(ref Vote); a.Sync(ref Pledged); a.Sync(ref Precedent); a.Sync(ref Temper); a.Sync(ref Met); a.Sync(Tales); a.Sync(ref Past); a.Sync(ref Twin); a.Sync(Goals);
    }
}

public sealed class Fleet : ISynced
{
    public int Id, Owner, System, DaysToNext, Supply, Banner; // Banner: the plan it belongs to, or 0
    public int[] Ships = [];
    public long[] Damage = []; // hull points already lost, by ship type; always less than one ship
    public List<int> Path = [];
    public bool Moving => Path.Count > 0;
    public bool Empty { get { foreach (int n in Ships) if (n > 0) return false; return true; } }
    public void Sync(Archive a) { a.Sync(ref Id); a.Sync(ref Owner); a.Sync(ref System); a.Sync(ref DaysToNext); a.Sync(ref Supply); a.Sync(ref Banner); a.Sync(ref Ships); a.Sync(ref Damage); a.Sync(Path); }
}

public enum CommandKind { SetGovernor, BuildFacility, BuildShip, Survey, Claim, Colonize, Research, Move, Split, Merge, DeclareWar, OfferPeace, Study, Decide, OfferPact, LeavePact, BeginWork, RaiseWork, AnswerRegion, RaiseBanner, PlanBanner, OrderBanner, DropBanner, SetGlow, Appoint, Dismiss, TakeSide, Reform, OfferBargain, AnswerBargain, TakeBack, Propose, Vote, Approach, SetAnchor, GiveLeave, ClearSite }

/// <summary>The only way to change the world. The meaning of A, B and C is documented in <see cref="World.Submit"/>.</summary>
public readonly record struct Command(CommandKind Kind, int Empire, int A = 0, int B = 0, int C = 0);

public enum Refusal { None, BadTarget, NotYours, NoFunds, Busy, OutOfReach, Full, NotAllowed }
