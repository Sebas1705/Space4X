using System.Collections.Concurrent;
using System.Diagnostics;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Host;

/// <param name="Dim">Percent of the light of its star that the duskwings have taken.</param>
public sealed record SystemView(int X, int Y, int Owner, int SiegeBy, int SiegePercent, int Colonies, long Population, int[] Planets, int Dim = 0)
{
    /// <summary>What wars have left here: percent in ruins and what that costs, ships lost for ever and the day of the last, and the one who signed it away with the days that still binds.</summary>
    public int Scar { get; init; } public int ScarCost { get; init; } public int Wrecks { get; init; } public int WreckDay { get; init; } public int SignedBy { get; init; } = -1; public int SignedDays { get; init; }
}
public sealed record PlanetView(int System, int Size, int Habitability, int[] Richness, int Colony, Ground Ground);
public sealed record OrderView(bool Ship, int Def, int DaysLeft);
public sealed record ColonyView(int Id, int Planet, int System, int Owner, int Species, int Size, int Habitability, long Population, long Housing, int Stability, int AutonomistPercent, long Unemployed,
    int[] Facilities, long[] Output, OrderView[] Queue, Policy Policy, long Budget, long Funds, GovernorReason Reason, GroundView Ground);
/// <param name="Accord">How well what is built fits the world, in percent.</param>
/// <param name="Yield">What the facilities make because of it, in percent.</param>
/// <param name="Wild">People who live off the forest.</param>
/// <param name="More">The accord with one facility more of each kind, counting what is ordered; <paramref name="Less"/> with one less.</param>
public sealed record GroundView(Ground Kind, int Accord, int Yield, long Wild, int[] More, int[] Less);
public sealed record ProjectView(ProjectKind Kind, int Target, int DaysLeft, int Days);
/// <param name="DaysLeft">Until its last answer is taken, or until the signal fades.</param>
public sealed record FindView(int System, int Def, bool Open, int DaysLeft);
/// <param name="Trade">What each of the two earns a month of power, ore and insight; 0 while the way is cut.</param>
public sealed record PactView(int With, int Trust, long Trade, int Days);
/// <param name="Way">The systems the freighters of two partners pass, both capitals included.</param>
public sealed record RouteView(int A, int B, int[] Way, long Trade);
/// <param name="Lost">Systems lost to that enemy in this war; at <paramref name="Limit"/> the war is over.</param>
/// <param name="Aim">What this empire wants from it, or null.</param>
/// <param name="Has">Systems it has of the <paramref name="Needs"/> that win the war.</param>
public sealed record WarView(int With, int Lost, int Limit, int HelpingWith, Aim? Aim, int Has, int Needs, int[] Named);
/// <summary>A treaty in force, seen by one of its two sides. Without an aim nobody won.</summary>
public sealed record TreatyView(int With, bool Won, Aim? Aim, int DaysLeft, int[] Systems);
/// <summary>What the player would ask for in a war over the border, beginning with the system it has chosen (1 + system, or 0).</summary>
public sealed record WantView(int First, int[] Systems);
/// <summary>The Threshold of an empire.</summary>
/// <param name="At">Its system, or -1 if there is none.</param>
/// <param name="Percent">Of the stage under way; 0 while nobody works on it. While the way is open, how much of its time it has stood.</param>
/// <param name="Ore">What a whole stage of ore costs; <paramref name="Price"/> is what the next one asks for, in <paramref name="Kind"/>, and <paramref name="Anchor"/> what one anchor costs.</param>
/// <param name="Pace">Percent of the insight that reaches it, with the help of partners.</param>
/// <param name="For">Who has given leave; <paramref name="Against"/> who has refused it.</param>
/// <param name="AnswerDays">Left for the others to answer; 0 when nobody is asked.</param>
/// <param name="OpenDays">Left until the way has stood open for long enough; 0 while it is closed.</param>
/// <param name="Halt">What stops it now.</param>
/// <param name="Best">Where the player could best set an anchor, or -1.</param>
public sealed record WorkView(int At, int Stage, bool Paid, bool Active, int Percent, long Ore, long Insight, int Pace, Res Kind, long Price, long Anchor, int[] Anchors, int[] For, int[] Against, int AnswerDays, int OpenDays, Halt Halt, int Best)
{
    public WorkPart Part => (WorkPart)Stage;
    public bool Open => OpenDays > 0;
    /// <summary>Whether this one can still be told yes or no by another empire.</summary>
    public bool Asks(int whom) => At >= 0 && Part == WorkPart.Leave && !Paid && !For.Contains(whom) && !Against.Contains(whom);
}
/// <summary>A region with a voice of its own, by the system of its seat.</summary>
/// <param name="Tension">0 to 100; there it leaves.</param>
/// <param name="Goal">Where the tension is heading with the life its people have.</param>
/// <param name="Asks">What it asks for, or -1.</param>
/// <param name="Kept">Percent of its output that it keeps by agreement; <paramref name="KeptDays"/> 0 is for ever.</param>
/// <param name="Left">Facilities that it must have, or months of guard still owed; <paramref name="Have"/> is what it has now.</param>
/// <param name="Costs">Ore for each answer.</param>
/// <param name="Systems">Everything it speaks for.</param>
public sealed record RegionView(int Seat, int Tension, int Goal, int Asks, int DaysLeft, bool Warned, int Stability, int AutonomistPercent, int PeoplePercent, long Population, int Kept, int KeptDays, int Withheld, bool HasVoice, int Council,
    Promise Promise, int PromiseDays, int Left, int Have, int ShareOfOutput, long[] Costs, int[] Systems);
/// <param name="Parent">The empire it left, or -1; <paramref name="Seat"/> is the system it is named after.</param>
/// <param name="Offers">Empires that this one has offered a pact.</param>
/// <param name="Regard">What it thinks of the player, from -100 to 100.</param>
/// <param name="Precedent">Thousandths: how much its regions have seen that asking works.</param>
public sealed record EmpireView(int Id, int Species, bool Alive, int Systems, int Colonies, long Population, int Techs, long Navy, long[] Stock, long[] Income, long Storage, int Capital, int[] Enemies,
    int[] TechLevels, int Research, long Progress, long ResearchCost, ProjectView[] Projects, bool[] Surveyed, int[] Since, bool OffersPeace, bool GotOffer, FindView[] Finds, int FindScale, (Effect Effect, int Percent, int DaysLeft)[] Boons,
    PactView[] Pacts, int[] Offers, WarView[] Wars, WorkView Work, RegionView[] Regions, int Parent, int Seat, LifeView Life, BannerView[] Banners, GlowView Light, CouncilView Council, RuleView Rule, int Regard, int Precedent, Temper Temper, bool Met, TaleView[] Tales, int Reign, OriginView Past)
{
    public TreatyView[] Treaties { get; init; } = []; public int SilentDays { get; init; } public WantView Want { get; init; } = new(0, []);
}

/// <summary>Something that lies on the table between the player and another empire.</summary>
/// <param name="Mine">The player has proposed it and waits for the answer.</param>
/// <param name="Give">What the one who proposed it gives; <paramref name="Ask"/> is what it wants.</param>
/// <param name="No">Why it cannot be carried out today.</param>
/// <param name="Advice">How it looks for the player, like <see cref="TableView.Weigh"/>.</param>
public sealed record OfferView(int With, bool Mine, Side Give, Side Ask, int DaysLeft, Refusal No, int Advice);
/// <summary>The scales between the player and another empire while the player puts things on them.</summary>
/// <param name="Mine">Everything the player could give, and <paramref name="Theirs"/> what it could ask for. Of power, ore and food N is all there is.</param>
/// <param name="Weigh">How it looks to the other: from 100 on it says yes, 200 is the most.</param>
/// <param name="Advice">The same for the player, as an adviser sees it.</param>
/// <param name="Fair">The amount at which the other says yes, when one side is a resource; 0 when there is none.</param>
/// <param name="Wait">Days until the two can strike another bargain.</param>
public sealed record TableView(int With, Side Give, Side Ask, Side[] Mine, Side[] Theirs, Refusal No, int Weigh, int Advice, int Fair, int Wait);
/// <summary>A bargain that the player has struck.</summary>
public readonly record struct DealView(int Day, int From, int To, Side Give, Side Ask);

public sealed record LawView(int Motion, int Target, int DaysLeft);
/// <summary>A motion that the player could put to the vote.</summary>
/// <param name="For">Voices that it would get today; <paramref name="Against"/> those against it.</param>
/// <param name="Rests">Days until it can be moved again.</param>
public sealed record MotionView(int Motion, int Target, Refusal No, int For, int Against, int Rests);
/// <summary>The hall where all empires meet.</summary>
/// <param name="Voices">What the vote of each empire counts.</param>
/// <param name="Votes">1 for, 2 against, 0 neither.</param>
/// <param name="Pledged">Whose vote cannot be changed any more.</param>
/// <param name="Leaning">How those who have not voted think of it today: 1, -1 or 0.</param>
/// <param name="Choices">Filled while the player has the chair.</param>
public sealed record MootView(MootStage Stage, int DaysLeft, int Chair, int Seat, int Motion, int Target, int[] Voices, int[] Votes, bool[] Pledged, int[] Leaning, int For, int Against, LawView[] Laws, MotionView[] Choices);

/// <summary>How an empire is ruled.</summary>
/// <param name="Change">Days without either way of ruling that are left after a change; <paramref name="Wait"/> is the days until it can change again.</param>
/// <param name="Peace">Days of peace that a Watch still bears, 0 when it is restless, or -1 when it does not count.</param>
/// <param name="Truce">Days between two wars with the same empire.</param>
/// <param name="Power">Interest of this month; so is <paramref name="Ore"/>.</param>
/// <param name="From">Where it comes from, or null for a region that has become an empire.</param>
/// <param name="Room">Percent more people that its home has room and work for.</param>
/// <param name="Echo">Insight that each system without colonies brings in a month, and <paramref name="Empty"/> how many there are.</param>
/// <param name="Saved">Power that its ships save in a month by being at home.</param>
public sealed record OriginView(Past? From, int Twin, bool Together, int Room, int Echo, int Empty, int Colony, long Saved);
public sealed record RuleView(State State, int Change, int Wait, int Peace, long Power, long Ore, int PactRoom, int Truce);

/// <summary>Somebody at the table, or somebody who would like to be.</summary>
/// <param name="Face">Decides the name and the looks.</param>
/// <param name="Gives">Percent of <paramref name="Effect"/> today; <paramref name="Costs"/> percent of <paramref name="Fault"/>.</param>
/// <param name="Years">At the table; <paramref name="Next"/> is the years until another level of skill, or 0.</param>
/// <param name="Old">Will leave within three years.</param>
public sealed record PersonView(int Species, int Face, int Seat, Effect Effect, int Gives, Effect? Fault, int Costs, Creed Creed, int Skill, int Trust, int Age, int Years, int Next, bool Old);
/// <summary>The table of an empire.</summary>
/// <param name="Waits">For each chair, the days left to choose, or -1 when nobody has to.</param>
/// <param name="A">The seats of the two who quarrel, or -1.</param>
/// <param name="Advised">For each chair, which of the three an adviser would take, or -1; <paramref name="Side"/> is the side it would take.</param>
public sealed record CouncilView(PersonView[] People, PersonView[] Hopefuls, int[] Waits, int A, int B, int DaysLeft, int[] Advised, int Side);

/// <summary>A flock of duskwings.</summary>
/// <param name="Target">Where it wants to drink, or -1.</param>
/// <param name="Worth">What it is worth in ore, like the navy of an empire.</param>
public sealed record FlockView(int Id, int From, int To, int DaysLeft, int Days, int Target, long Worth);
/// <summary>The duskwings, from the day they stir until the last one is gone.</summary>
/// <param name="DaysLeft">Until they fly out, or until they leave by themselves.</param>
/// <param name="Life">Percent of its strength that the nest still has.</param>
/// <param name="Have">Fleets of everybody who carries a beacon, in ore; <paramref name="Need"/> is what it takes to go for the nest.</param>
public sealed record SwarmView(SwarmStage Stage, int Nest, int DaysLeft, int Life, long Have, long Need, FlockView[] Flocks);
/// <summary>How an empire shows itself to the duskwings.</summary>
/// <param name="DaysLeft">Until it can change again.</param>
/// <param name="Seen">What they see of it.</param>
public sealed record GlowView(Glow Glow, int DaysLeft, long Seen, bool Hunted);

/// <summary>What the species of an empire makes different.</summary>
/// <param name="Working">Size of the ships that work at home, and <paramref name="Room"/> how much finds work there.</param>
/// <param name="Least">The least habitable world that it settles.</param>
public sealed record LifeView(int Working, int Room, long CrewOre, long EatsFood, long EatsOre, int Least);
public sealed record FleetView(int Id, int Owner, int From, int To, int DaysLeft, int Days, int[] Ships, int Size, int Supply, int[] Path, int Banner);

/// <summary>A standing plan for a fleet, as the player sees it.</summary>
/// <param name="With">Size of the ships that are with it; <paramref name="Coming"/> on their way and <paramref name="Building"/> in the yards.</param>
/// <param name="Mix">Percent of each kind of ship it is building towards.</param>
public sealed record BannerView(int Id, int Template, int Size, Stance Stance, int Base, int Fleet, int Errand, int With, int Coming, int Building, Muster Muster, int[] Mix, int[] Have);

/// <summary>What things cost the player today: the schools change it.</summary>
/// <param name="Supply">Fleet size that a system next to the border feeds.</param>
/// <param name="FindGain">Percent of the written amounts that a find brings.</param>
/// <param name="Practised">For each technology, whether the empire is living through what it is about.</param>
/// <param name="Known">For each technology, whether another empire is ahead in it.</param>
public sealed record TermsView(int[] Ships, int[] Facilities, int SurveyDays, int StudyDays, int ColonizeDays, int ColonizeCost, int Supply, int FindGain, long[] Techs, bool[] Practised, bool[] Known);

/// <summary>An immutable picture of the world. The screen only ever sees these, so it can never disturb or slow down the simulation.</summary>
/// <param name="Human">The empire of the player, or -1 when only bots play.</param>
/// <param name="Table">The scales the player has asked for with <see cref="SimHost.Lay"/>.</param>
/// <param name="Options">What the player could order now, with the answer the simulation would give.</param>
/// <summary>One empire in a battle.</summary>
/// <param name="Camp">0 on the side of the player or of whoever owns the system, 1 on the other.</param>
/// <param name="Lost">Ships that it has lost here since the battle began, or since the game was loaded.</param>
/// <param name="Might">Percent of all the strength that is left on the field.</param>
public sealed record SideView(int Empire, int Camp, int[] Ships, int[] Lost, int Size, int Might);
/// <param name="Winner">Who would win if nobody else came, or -1; <paramref name="Days"/> until then, and <paramref name="Left"/> the percent of its fleet that it would keep.</param>
public sealed record BattleView(int System, int Since, SideView[] Sides, int Winner, int Days, int Left)
{
    /// <summary>The camp that is winning, or -1.</summary>
    public int Ahead => Winner < 0 ? -1 : Array.Find(Sides, s => s.Empire == Winner)!.Camp;
    public int Might(int camp) => Sides.Where(s => s.Camp == camp).Sum(s => s.Might);
    /// <summary>From -100, when the second camp is about to win, to 100, when the first one is.</summary>
    public int Edge => Ahead < 0 ? 0 : (Ahead == 0 ? 1 : -1) * Left;
}

public sealed record Snapshot(int Game, ulong Seed, int Day, int Winner, Victory WonBy, int Human, Duties Duties, SystemView[] Systems, (int A, int B)[] Lanes, PlanetView[] Planets, ColonyView[] Colonies, EmpireView[] Empires,
    FleetView[] Fleets, WorldEvent[] News, TermsView? Terms, IReadOnlyDictionary<Command, Refusal> Options, RouteView[] Routes, SwarmView? Swarm, MootView Moot, OfferView[] Offers, TableView? Table, DealView[] Deals, DwellerView[] Dwellers, bool WayKnown)
{
    /// <summary>Every battle between fleets that goes on today.</summary>
    public BattleView[] Battles { get; init; } = [];
    public EmpireView? Me => Human < 0 ? null : Empires[Human];
    public Refusal Can(Command c) => Options.TryGetValue(c, out var r) ? r : Refusal.None;
}

/// <summary>Runs a game on its own thread. Orders go in through a queue; snapshots come out through one reference.</summary>
public sealed class SimHost : IDisposable
{
    public const int Year = 360, MaxNews = 80;
    /// <summary>What became of saving and loading. LoadFailed: the file is missing, damaged or from another version.</summary>
    public enum Notice { Saved, SaveFailed, LoadFailed }
    public ConcurrentQueue<Notice> Notices { get; } = new();
    private const uint Magic = 0x50583453; // "S4XP": a game with a player, followed by the save of the simulation
    private const int FormatVersion = 7;
    /// <summary>Days per second for each speed; the last one has no limit.</summary>
    public static readonly int[] Speeds = [0, 5, 15, 60, int.MaxValue];

    /// <summary>Two versions with the same key open each other's saves: it has both formats and the rules.</summary>
    public static string SaveKey(Content rules) => $"{FormatVersion}.{SaveGame.FormatVersion}.{rules.Hash:x16}";

    public static Content LoadContent()
    {
        using var s = typeof(SimHost).Assembly.GetManifestResourceStream("core.json")!; using var r = new StreamReader(s);
        var all = typeof(SimHost).Assembly; string[] stories = [.. all.GetManifestResourceNames().Where(n => n.StartsWith("stories/", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(n => { using var one = new StreamReader(all.GetManifestResourceStream(n)!); return one.ReadToEnd(); })];
        return Content.FromJson(r.ReadToEnd(), stories);
    }

    public Content Content { get; } = LoadContent();
    public Snapshot Current => _current;
    /// <summary>What went wrong last, or null.</summary>
    public string? Error => _error;
    /// <summary>Orders of the player that were refused, for the screen to report.</summary>
    public ConcurrentQueue<(Command Command, Refusal Refusal)> Refused { get; } = new();
    /// <summary>Important moments for the player. Whoever sees one here and reads <see cref="Current"/> afterwards finds in it what the alert tells. The game pauses itself at each of them when <see cref="AutoPause"/> is on.</summary>
    public ConcurrentQueue<WorldEvent> Alerts { get; } = new();
    public volatile bool AutoPause = true;
    /// <summary>What the player hears, by the names of <see cref="Hearing"/>. It never holds more than a few: at full speed a year goes by in a moment.</summary>
    public ConcurrentQueue<string> Heard { get; } = new();
    private void Sound(string? cue) { if (cue is not null && Heard.Count < (Hearing.Weight(cue) > 6 ? 48 : 32)) Heard.Enqueue(cue); }

    private readonly ConcurrentQueue<Action> _requests = new();
    private readonly List<WorldEvent> _news = [], _due = []; private bool _pause; // alerts that wait for the snapshot that shows what they tell
    private readonly Thread? _thread;
    private readonly string? _autosave;
    private volatile Snapshot _current;
    private volatile string? _error;
    private volatile int _speed, _held;
    private volatile bool _stop;
    private World _world = null!;
    private List<Bot> _bots = [];
    private (int, int)[] _lanes = [];
    private int _with = -1; private Side _give, _ask; private readonly List<DealView> _deals = [];
    private int _game, _human = -1, _focus = -1, _lossDay = -Year, _darkDay = -Year;
    private Duties _duties;
    private Policy _newPolicy; private int _newBudget; // for colonies the player founds or takes
    private long _savedAt = Stopwatch.GetTimestamp();

    /// <param name="human">0 to play as the first empire, -1 to watch.</param>
    /// <param name="autosave">File to keep the game of a player in; null for none.</param>
    public SimHost(Setup setup, int human = -1, Duties duties = Duties.None, string? autosave = null)
    {
        _autosave = autosave; Start(new World(Content, setup with { Player = human }), human, duties, Policy.Direct, 0); _current = Take();
        _thread = new Thread(Loop) { IsBackground = true, Name = "Simulation" }; _thread.Start();
    }

    /// <summary>A game without a clock or a thread of its own, for tests and measurements: it only moves with <see cref="Advance"/>.</summary>
    public static SimHost ByHand(Setup setup, int human, Duties duties = Duties.None) => new(new World(LoadContent(), setup with { Player = human }), human, duties);
    /// <summary>The same with a world that is already there.</summary>
    public static SimHost ByHand(World world, int human, Duties duties = Duties.None) => new(world, human, duties);
    private SimHost(World world, int human, Duties duties) { Start(world, human, duties, Policy.Direct, 0); _current = Take(); }

    /// <summary>Carries out what was asked for and then lets some days go by. Only for a game made with <see cref="ByHand"/>.</summary>
    public void Advance(int days)
    {
        if (_thread is not null) throw new InvalidOperationException("This game has a clock of its own.");
        while (_requests.TryDequeue(out var request)) request(); for (; days > 0; days--) Live(); _current = Take(); foreach (var e in _due) Alerts.Enqueue(e); _due.Clear(); _pause = false;
    }

    private void Live() { Ai.Game.Join(_world, _bots); foreach (var b in _bots) b.Act(_world); _world.Step(); Flush(); LastCall(); }

    public int Speed { get => _speed; set { _held = 0; _speed = Math.Clamp(value, 0, Speeds.Length - 1); } }
    /// <summary>Goes on at the speed from before the last automatic pause, unless the player has chosen another since.</summary>
    public void Resume() { if (_speed == 0 && _held > 0) Speed = _held; }
    public void NewGame(Setup setup, int human = -1, Duties duties = Duties.None) => _requests.Enqueue(() => Start(new World(Content, setup with { Player = human }), human, duties, Policy.Direct, 0));
    public void Submit(Command c) => _requests.Enqueue(() => { if (_world.Submit(c) is var r && r != Refusal.None) { Refused.Enqueue((c, r)); return; } if (!_world.Events.Any(e => Hears(e) is not null)) Sound(Hearing.Of(c.Kind)); Flush(); }); // the player sees at once what an order did, even while paused
    /// <summary>Puts the scales on the table: <see cref="Snapshot.Table"/> tells how the other sees it. -1 takes them away.</summary>
    public void Lay(int with, Side give, Side ask) => _requests.Enqueue(() => { _with = with; _give = give; _ask = ask; });
    /// <summary>Proposes a bargain. The other answers at once, even while the game is paused, and an alert tells what it said.</summary>
    public void Offer(int with, Side give, Side ask) => _requests.Enqueue(() =>
    {
        var c = new Command(CommandKind.OfferBargain, _human, with, give.Packed, ask.Packed); if (_world.Submit(c) is var r && r != Refusal.None) { Refused.Enqueue((c, r)); return; }
        Ai.Game.Join(_world, _bots); _bots[with].Answer(_world); Flush();
    });
    /// <summary>Hands over some areas or takes them back; the others stay as they are.</summary>
    public void Delegate(Duties areas, bool on) => _requests.Enqueue(() => { _duties = on ? _duties | areas : _duties & ~areas; MakeBots(); Sound(Hearing.Of(CommandKind.SetGovernor)); });
    /// <summary>The system whose options the player wants to see.</summary>
    public void Focus(int system) => _requests.Enqueue(() => _focus = system);
    public void Save(string path) => _requests.Enqueue(() => { try { Write(path); Notices.Enqueue(Notice.Saved); } catch (Exception e) { _error = e.Message; Notices.Enqueue(Notice.SaveFailed); } });
    public void Load(string path) => _requests.Enqueue(() => { try { Read(path); } catch (Exception e) { _error = e.Message; Notices.Enqueue(Notice.LoadFailed); } });

    /// <summary>Gives every colony of the player the same governor, and the ones that come later too.</summary>
    public void GovernAll(Policy policy, int budget) => _requests.Enqueue(() =>
    {
        _newPolicy = policy; _newBudget = budget;
        for (int i = 0; i < _world.Colonies.Count; i++) if (_world.Colonies[i].Owner == _human) _world.Submit(new(CommandKind.SetGovernor, _human, i, (int)policy, budget));
    });

    /// <summary>Orders ships in the yards with the most people and room in their queue.</summary>
    public void OrderShips(int ship, int count) => _requests.Enqueue(() =>
    {
        var last = Refusal.Busy; int asked = count;
        var yards = Enumerable.Range(0, _world.Colonies.Count).Where(i => _world.Colonies[i].Owner == _human).OrderBy(i => _world.Colonies[i].Queue.Count).ThenByDescending(i => _world.Colonies[i].Population).ToArray();
        for (int round = 0; round < World.MaxQueue && count > 0; round++) foreach (int y in yards)
            if (count > 0) { var r = _world.Submit(new(CommandKind.BuildShip, _human, y, ship)); if (r == Refusal.None) count--; else if (last != Refusal.NoFunds) last = r; }
        if (count < asked) Sound(Hearing.Of(CommandKind.BuildShip));
        if (count > 0) Refused.Enqueue((new(CommandKind.BuildShip, _human, -1, ship), last));
    });

    private void Start(World world, int human, Duties duties, Policy policy, int budget)
    {
        if (human >= world.Empires.Count) throw new InvalidDataException("Damaged save: unknown player.");
        _world = world; _human = human; _duties = duties; _newPolicy = policy; _newBudget = budget; MakeBots();
        _game++; _news.Clear(); _due.Clear(); _offerDay.Clear(); _dealDay.Clear(); _deals.Clear(); _with = -1; _give = _ask = default; _pause = false; Alerts.Clear(); Refused.Clear(); Heard.Clear(); _focus = human < 0 ? -1 : world.SystemOf(world.Empires[human].Capital); _lossDay = _darkDay = -Year;
        _lanes = world.Systems.SelectMany((s, i) => s.Lanes.Where(v => v > i).Select(v => (i, v))).ToArray();
    }

    private void MakeBots() => _bots = Enumerable.Range(0, _world.Empires.Count).Select(i => new Bot(i, new Style(), i == _human ? _duties : Duties.All)).ToList();

    private void Write(string path)
    {
        string temp = path + ".tmp";
        using (var file = File.Create(temp))
        {
            using (var w = new BinaryWriter(file, System.Text.Encoding.UTF8, leaveOpen: true)) { w.Write(Magic); w.Write(FormatVersion); w.Write(_human); w.Write((int)_duties); w.Write((int)_newPolicy); w.Write(_newBudget); }
            SaveGame.Write(file, _world);
        }
        File.Move(temp, path, overwrite: true); _savedAt = Stopwatch.GetTimestamp();
    }

    private void Read(string path)
    {
        using var file = File.OpenRead(path); using var r = new BinaryReader(file);
        if (r.ReadUInt32() != Magic || r.ReadInt32() != FormatVersion) throw new InvalidDataException("Not a save file of this version.");
        int human = r.ReadInt32(); var duties = (Duties)r.ReadInt32() & Duties.All; int policy = r.ReadInt32(), budget = r.ReadInt32();
        if (human < -1 || !Enum.IsDefined((Policy)policy)) throw new InvalidDataException("Damaged save.");
        Start(SaveGame.Read(file, Content), human, duties, (Policy)policy, budget);
    }

    private void Loop()
    {
        double owed = 0; long last = Stopwatch.GetTimestamp();
        while (!_stop)
        {
            long now = Stopwatch.GetTimestamp(); double seconds = Math.Min(0.25, Stopwatch.GetElapsedTime(last, now).TotalSeconds); last = now;
            bool changed = false;
            while (_requests.TryDequeue(out var request))
            {
                changed = true;
                try { _error = null; request(); } catch (Exception e) { _error = e.Message; } // the game that was running goes on
            }
            int rate = Speeds[_speed]; owed = rate == 0 ? 0 : owed + seconds * Math.Min(rate, 1_000_000);
            try
            {
                while (owed >= 1 && !_stop && _speed > 0 && !_pause && Stopwatch.GetElapsedTime(now).TotalMilliseconds < 25)
                {
                    Live(); owed--; changed = true;
                }
                if (owed > 1000) owed = 1000; // a slow computer runs slower; it does not fall behind for ever
                if (_human >= 0 && _autosave is not null && changed && _speed > 0 && Stopwatch.GetElapsedTime(_savedAt).TotalSeconds > 20)
                    try { Write(_autosave); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _savedAt = now; Notices.Enqueue(Notice.SaveFailed); } // the game goes on
            }
            catch (Exception e) { _error = e.Message; _speed = 0; owed = 0; _savedAt = now; }
            if (changed) _current = Take();
            foreach (var e in _due) Alerts.Enqueue(e); _due.Clear();
            if (_pause) { _pause = false; if (_speed > 0) { _held = _speed; _speed = 0; } owed = 0; }
            if (_speed < Speeds.Length - 1) Thread.Sleep(8);
        }
        if (_human >= 0 && _autosave is not null) try { Write(_autosave); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private void Flush()
    {
        foreach (var e in _world.Events) Report(e);
        if (_news.Count > MaxNews) _news.RemoveRange(0, _news.Count - MaxNews);
        _world.Events.Clear(); _world.Log.Clear();
    }

    public const int LastCallDays = 30;
    /// <summary>At high speed the time to decide is over in a moment, so the game asks once more before it takes the last answer.</summary>
    private void LastCall()
    {
        if (_human < 0) return;
        if ((_duties & Duties.Regions) == 0) foreach (var r in _world.Empires[_human].Regions) if (r.Asks >= 0 && r.Until - _world.Day == LastCallDays) { _due.Add(new(_world.Day, EventKind.RegionAsked, _human, r.Seat, r.Asks)); _pause |= AutoPause; }
        if ((_duties & Duties.People) == 0)
        {
            var e = _world.Empires[_human]; for (int s = 0; s < e.Vacant.Length; s++) if (e.Vacant[s] > 0 && e.Vacant[s] + Content.Rules.SeatDays - _world.Day == LastCallDays) { _due.Add(new(_world.Day, EventKind.SeatOpen, _human, s)); _pause |= AutoPause; }
            if (e.Quarrel.A >= 0 && e.Quarrel.Until - _world.Day == LastCallDays) { _due.Add(new(_world.Day, EventKind.Quarrelled, _human, e.Quarrel.A, e.Quarrel.B)); _pause |= AutoPause; }
        }
        if ((_duties & Duties.Diplomacy) == 0 && _world.Empires[_human].Alive && _world.MootLeft == LastCallDays && Meeting(out var ask)) { _due.Add(ask); _pause |= AutoPause; }
        if ((_duties & Duties.Finds) != 0) return;
        foreach (var f in _world.Empires[_human].Finds) if (f.Open && f.Until - _world.Day == LastCallDays) { _due.Add(new(_world.Day, EventKind.Found, _human, f.System, f.Def)); _pause |= AutoPause; }
    }

    /// <summary>Whether the Moot waits for the player, who has the chair or has not voted yet.</summary>
    private bool Meeting(out WorldEvent ask)
    {
        var m = _world.Moot; ask = m.Stage == (int)MootStage.Calling ? new(_world.Day, EventKind.ChairTaken, _human, m.Seat) : new(_world.Day, EventKind.MotionMoved, m.Chair, m.Motion, m.Target);
        return m.Stage == (int)MootStage.Calling ? m.Chair == _human : _world.Voting && _world.Empires[_human] is { Pledged: false, Vote: 0 };
    }

    private string? Hears(WorldEvent e) => Hearing.Of(e, _human, e.Kind == EventKind.Battle && _human >= 0 && (_world.Systems[e.A].Owner == _human || _world.Fleets.Any(f => f.Owner == _human && f.System == e.A && !f.Moving)));

    private const int OfferPause = 5 * Year; private readonly Dictionary<int, int> _offerDay = [], _dealDay = []; // the same empire does not interrupt again and again
    private void Report(WorldEvent e)
    {
        bool mine = e.Empire == _human, talks = (_duties & Duties.Diplomacy) == 0; Sound(Hears(e));
        if (e.Kind == EventKind.BargainStruck && _human >= 0 && (mine || e.A == _human) && _world.Empires[e.Empire].Bargains.Find(b => b.To == e.A) is { } deal) { _deals.Add(new(e.Day, e.Empire, e.A, Side.Of(deal.Give), Side.Of(deal.Ask))); if (_deals.Count > MaxNews) _deals.RemoveAt(0); }
        if (DwellerTexts.About(e.Kind) ? DwellerTexts.Told(e, _human) : e.Kind == EventKind.Met ? mine || e.A == _human : e.Kind is not (EventKind.Battle or EventKind.Surveyed or EventKind.TechDone or EventKind.Signal or EventKind.Found or EventKind.Decided or EventKind.PactOffered or EventKind.RegionAsked or EventKind.RegionWarned or EventKind.RegionAnswered or EventKind.PromiseKept or EventKind.PromiseBroken or EventKind.SeatOpen or EventKind.PersonGrew or EventKind.PersonLeft or EventKind.Quarrelled or EventKind.BargainOffered or EventKind.BargainRefused or EventKind.BargainStruck or EventKind.ChairTaken) && !(e.Kind == EventKind.GlowChanged && e.A == 0) || (e.Kind is EventKind.PactOffered or EventKind.BargainStruck && e.A == _human) || (mine && e.Kind is not (EventKind.Battle or EventKind.Surveyed or EventKind.PactOffered or EventKind.BargainOffered or EventKind.BargainRefused))) _news.Add(e);
        if (_human < 0) return;
        if (e.Kind is EventKind.Colonized or EventKind.SystemTaken && mine && _newPolicy != Policy.Direct && (_duties & Duties.Colonies) == 0)
            for (int i = 0; i < _world.Colonies.Count; i++) if (_world.Colonies[i].Owner == _human && _world.Colonies[i].Policy == (int)Policy.Direct && (e.Kind == EventKind.Colonized ? _world.Colonies[i].Planet == e.A : _world.SystemOf(i) == e.A))
                _world.Submit(new(CommandKind.SetGovernor, _human, i, (int)_newPolicy, _newBudget));
        bool alert = e.Kind switch
        {
            EventKind.WarDeclared => e.A == _human, EventKind.TreatySigned => mine || e.A == _human, EventKind.Joined => mine || e.A == _human, EventKind.PactEnded => e.A == _human,
            EventKind.PactOffered => e.A == _human && (_duties & Duties.Diplomacy) == 0 && e.Day - _offerDay.GetValueOrDefault(e.Empire, -OfferPause) >= OfferPause, EventKind.EmpireFell => mine, EventKind.Found or EventKind.Decided => mine && (_duties & Duties.Finds) == 0, EventKind.Victory => true,
            EventKind.SwarmStirred or EventKind.SwarmWoke or EventKind.SwarmEnded => _world.Empires[_human].Alive, EventKind.StarDark => mine && e.Day - _darkDay >= Year,
            EventKind.WorkStage => !mine && e.B == Content.Rules.WorkStages - 2, EventKind.WorkLost or EventKind.AnchorLost or EventKind.CrownLost => mine,
            EventKind.LeaveAsked => !mine && talks && _world.Asks(e.Empire, _human), EventKind.WayOpening or EventKind.CrownTaken => _world.Empires[_human].Alive,
            EventKind.RegionAsked or EventKind.RegionWarned or EventKind.RegionAnswered or EventKind.PromiseBroken => mine && (_duties & Duties.Regions) == 0, EventKind.Seceded => e.B == _human, // the last chance to stop it
            EventKind.DwellerMet or EventKind.GuardianHeard or EventKind.RaidSent or EventKind.FolkJoined or EventKind.FolkTaken or EventKind.LairBroken or EventKind.GuardianBroken => mine && talks, EventKind.RaidSold => e.B == _human && talks,
            EventKind.Met => mine || e.A == _human, EventKind.SeatOpen or EventKind.Quarrelled => mine && (_duties & Duties.People) == 0,
            EventKind.BargainOffered => e.A == _human && talks && e.Day - _dealDay.GetValueOrDefault(e.Empire, -OfferPause) >= OfferPause && e.Day - _dealDay.GetValueOrDefault(-1, -Year) >= Year, // the rest waits over the map
            EventKind.BargainStruck => mine && talks, EventKind.BargainRefused => e.A == _human && talks,
            EventKind.MootOpened => _world.Empires[_human].Alive, EventKind.ChairTaken => mine && talks && !_due.Exists(d => d.Kind == EventKind.MootOpened), EventKind.MotionMoved => !mine && talks && _world.Empires[_human].Alive,
            EventKind.MotionPassed or EventKind.MotionFailed => (mine && talks) || (e.B == _human && e.Kind == EventKind.MotionPassed),
            EventKind.SystemTaken => e.B == _human && e.Day - _lossDay >= Year, // once a year is enough in a bad war
            _ => false,
        };
        if (!alert) return;
        if (e.Kind == EventKind.SystemTaken) _lossDay = e.Day; if (e.Kind == EventKind.StarDark) _darkDay = e.Day; if (e.Kind == EventKind.PactOffered) _offerDay[e.Empire] = e.Day; if (e.Kind == EventKind.BargainOffered) _dealDay[e.Empire] = _dealDay[-1] = e.Day;
        _due.Add(e); _pause |= AutoPause;
    }

    /// <summary>The system a war over the border would begin with, as commands say it: the one the player looks at, if it can be asked for, or 0 for the best one.</summary>
    private int First(int other) => _focus >= 0 && _focus < _world.Systems.Count && _world.Systems[_focus].Owner == other && _world.Named(_human, other, _focus).Count > 0 ? _focus + 1 : 0;

    private Dictionary<Command, Refusal> Options()
    {
        var o = new Dictionary<Command, Refusal>(); if (_human < 0) return o;
        void Ask(CommandKind k, int a, int b = 0, int x = 0) { var c = new Command(k, _human, a, b, x); o[c] = _world.Check(c); }
        for (int t = 0; t <= Content.Techs.Length; t++) Ask(CommandKind.Research, t);
        if (_world.SwarmUp) for (int g = 0; g < 3; g++) Ask(CommandKind.SetGlow, g);
        Ask(CommandKind.RaiseWork, 0); Ask(CommandKind.BeginWork, _world.SystemOf(_world.Empires[_human].Capital)); if (_world.BestAnchor(_human) is >= 0 and var tie) Ask(CommandKind.SetAnchor, tie);
        for (int e = 0; e < _world.Empires.Count; e++) if (_world.Asks(e, _human)) { Ask(CommandKind.GiveLeave, e, World.Yes); Ask(CommandKind.GiveLeave, e, World.No); }
        for (int e = 0; e < _world.Empires.Count; e++) if (e != _human) { foreach (var aim in Content.Aims) Ask(CommandKind.DeclareWar, e, (int)aim.Id, aim.Id == Aim.Border ? First(e) : 0); Ask(CommandKind.OfferPeace, e); Ask(CommandKind.OfferPeace, e, 1); Ask(CommandKind.OfferPact, e); Ask(CommandKind.LeavePact, e); }
        foreach (var f in _world.Empires[_human].Finds)
        {
            if (!f.Open) { Ask(CommandKind.Study, f.System); continue; }
            for (int i = 0; i < Content.Finds[f.Def].Choices.Length; i++) Ask(CommandKind.Decide, f.System, i);
        }
        foreach (var r in _world.Empires[_human].Regions) if (r.Asks >= 0) for (int i = 0; i < Content.Demands[r.Asks].Answers.Length; i++) Ask(CommandKind.AnswerRegion, r.Seat, i);
        for (int s = 0; s < Content.Seats.Length; s++) if (_world.Seated(_human, s) is not null) Ask(CommandKind.Dismiss, s); else if (_world.Empires[_human].Hopefuls.Exists(p => p.Seat == s)) for (int i = 0; i < World.Candidates; i++) Ask(CommandKind.Appoint, s, i);
        for (int s = 0; s < Content.States.Length; s++) Ask(CommandKind.Reform, s);
        if (_world.Voting) for (int i = 0; i < 3; i++) Ask(CommandKind.Vote, i);
        if (_world.Moot.Chair == _human && _world.Moot.Stage == (int)MootStage.Calling) for (int k = 0; k < Content.Motions.Length; k++) if (k != (int)Motion.Sanction) Ask(CommandKind.Propose, k, -1); else for (int t = 0; t < _world.Empires.Count; t++) if (t != _human) Ask(CommandKind.Propose, k, t);
        for (int e = 0; e < _world.Empires.Count; e++) if (e != _human && _world.Offered(e, _human) is not null) { Ask(CommandKind.AnswerBargain, e, 1); Ask(CommandKind.AnswerBargain, e, 0); }
        if (_world.Empires[_human].Quarrel.A >= 0) for (int i = 0; i < 3; i++) Ask(CommandKind.TakeSide, i);
        for (int i = 0; i < _world.Dwellers.Count; i++)
        {
            var d = _world.Dwellers[i]; if (d.Stage != (int)Dwelling.Free || !_world.Empires[_human].Surveyed[d.System]) continue;
            foreach (var a in Enum.GetValues<Approach>()) if (a != Approach.Hire) Ask(CommandKind.Approach, i, (int)a); else for (int e = 0; e < _world.Empires.Count; e++) if (e != _human) Ask(CommandKind.Approach, i, (int)a, e);
        }
        if (_focus < 0 || _focus >= _world.Systems.Count) return o;
        Ask(CommandKind.Survey, _focus); Ask(CommandKind.Claim, _focus); Ask(CommandKind.BeginWork, _focus); if (_world.Building(_human)) Ask(CommandKind.SetAnchor, _focus);
        foreach (int p in _world.Systems[_focus].Planets)
        {
            Ask(CommandKind.Colonize, p); int c = _world.Planets[p].Colony;
            if (c < 0) continue;
            for (int f = 0; f < Content.Facilities.Length; f++) { Ask(CommandKind.BuildFacility, c, f); Ask(CommandKind.ClearSite, c, f); }
            for (int s = 0; s < Content.Ships.Length; s++) Ask(CommandKind.BuildShip, c, s);
        }
        return o;
    }

    private Snapshot Take()
    {
        var w = _world; Haggle? scales = null; Haggle Haggle() => scales ??= new Haggle(w);
        var systems = w.Systems.Select((s, i) =>
        {
            int n = 0; long people = 0; foreach (int p in s.Planets) if (w.Planets[p].Colony >= 0) { n++; people += w.Colonies[w.Planets[p].Colony].Population; }
            return new SystemView(s.X, s.Y, s.Owner, s.SiegeBy, s.Siege == 0 ? 0 : (int)(s.Siege * 100 / w.SiegeNeeded(i)), n, people, [.. s.Planets], s.Dim / 10) { Scar = s.Scar / 10, ScarCost = w.ScarCost(i), Wrecks = s.Wrecks, WreckDay = s.WreckDay, SignedBy = s.From >= 0 && s.Owner >= 0 && w.SignedAway(i, s.From) ? s.From : -1, SignedDays = Math.Max(0, s.Signed + Content.Rules.SignedDays - w.Day) };
        }).ToArray();
        var planets = w.Planets.Select(p => new PlanetView(p.System, p.Size, p.Habitability, p.Richness, p.Colony, (Ground)p.Ground)).ToArray();
        var colonies = w.Colonies.Select((c, i) =>
        {
            var p = w.Planets[c.Planet]; long all = c.Population;
            return new ColonyView(i, c.Planet, p.System, c.Owner, c.Pops.MaxBy(g => g.Amount)!.Species, p.Size, p.Habitability, all, w.Housing(c), c.Stability,
                (int)(c.Pops.Where(g => g.Leaning == (int)Leaning.Autonomist).Sum(g => g.Amount) * 100 / all), c.Unemployed, [.. c.Facilities], [.. c.LastOutput],
                c.Queue.Select(q => new OrderView(q.Ship, q.Def, q.DaysLeft)).ToArray(), (Policy)c.Policy, c.Budget, c.Funds, (GovernorReason)c.LastReason,
                new((Ground)p.Ground, w.Accord(c), w.Yield(c), w.Foresters(c), Each(Content.Facilities.Length, f => w.AccordWith(c, f)), Each(Content.Facilities.Length, f => w.AccordWith(c, f, -1))));
        }).ToArray();
        var empires = w.Empires.Select((e, i) => new EmpireView(i, e.Species, e.Alive, systems.Count(s => s.Owner == i), colonies.Count(c => c.Owner == i),
            colonies.Where(c => c.Owner == i).Sum(c => c.Population), e.Techs.Sum(), Bot.Strength(w, i), [.. e.Stock], [.. e.Income], w.Storage(i), w.SystemOf(e.Capital),
            Enumerable.Range(0, w.Empires.Count).Where(o => e.AtWar[o]).ToArray(), [.. e.Techs], e.Research, e.Progress, e.Research < 0 ? 0 : w.TechCost(i, e.Research),
            e.Projects.Select(p => new ProjectView((ProjectKind)p.Kind, p.Target, p.DaysLeft, p.Days)).ToArray(), [.. e.Surveyed], [.. e.Since], _human >= 0 && e.PeaceOffer[_human] == 1, _human >= 0 && w.Empires[_human].PeaceOffer[i] == 1,
            e.Finds.Select(f => new FindView(f.System, f.Def, f.Open, Math.Max(0, f.Until - w.Day))).ToArray(), w.FindScale(i), e.Boons.Select(b => ((Effect)b.Effect, b.Percent, b.Until == 0 ? 0 : Math.Max(1, b.Until - w.Day))).ToArray(),
            Others(o => e.Pact[o] > 0).Select(o => new PactView(o, w.Trust(i, o), w.Trade(i, o), w.Day + 1 - e.Pact[o])).ToArray(), Others(o => e.PactOffer[o] == 1).ToArray(),
            Others(o => e.AtWar[o]).Select(o => War(i, o, e)).ToArray(), Work(i, e), e.Regions.Select(r => Region(i, e, r)).ToArray(), e.Parent, e.Seat, Life(i), e.Banners.Select(b => Banner(i, b)).ToArray(), new GlowView((Glow)e.Glow, e.GlowSince == 0 ? 0 : Math.Max(0, Content.Rules.GlowDays - (w.Day - e.GlowSince)), w.SwarmUp ? w.LightOf(i) : 0, w.SwarmUp && w.Hunted(i)), Council(i, e), new((State)e.State, Math.Max(0, e.Settled - w.Day), Math.Max(0, w.NextReform(i) - w.Day), w.PeaceLeft(i), w.Interest(i, Res.Power), w.Interest(i, Res.Ore), w.PactRoom(i), w.Truce(i)), _human < 0 || i == _human ? 0 : w.Regard(i, _human), e.Precedent, (Temper)e.Temper, _human >= 0 && e.Met[_human], e.Tales.Select(t => new TaleView(t.Story, t.System, t.Other, t.Next < 0, t.Past.Count > 0 || !e.Finds.Exists(f => f.Def == t.Next && !f.Open), [.. Enumerable.Range(0, t.Past.Count / 3).Select(k => new PastView(t.Past[k * 3], t.Past[k * 3 + 1] / 2, t.Past[k * 3 + 1] % 2 == 0, t.Past[k * 3 + 2]))])).ToArray(), e.Reign, PastOf(i, e))
        {
            Treaties = [.. w.Treaties.Where(t => w.Stands(t) && (t.A == i || t.B == i)).Select(t => new TreatyView(t.A == i ? t.B : t.A, t.Winner == i, t.Aim < 0 ? null : (Aim)t.Aim, t.Until - w.Day, [.. t.Systems]))], SilentDays = Math.Max(0, w.SilentUntil(i) - w.Day), Want = Want(i),
        }).ToArray();
        WarView War(int i, int o, Empire e) { var g = w.GoalOf(i, o); return new(o, e.Lost[o], w.WarLimit(i, o), e.Helping[o] - 1, g is null ? null : (Aim)g.Aim, g is null ? 0 : w.GoalHas(g, i), g is null ? 0 : w.GoalNeeds(g, i), g is null ? [] : [.. g.Systems]); }
        WantView Want(int i) { if (_human < 0 || i == _human || !w.Empires[i].Alive || !w.Empires[_human].Alive || w.AtWar(_human, i)) return new(0, []); int first = First(i); return new(first, [.. w.Named(_human, i, first - 1)]); }
        PersonView Someone(int i, Person p) { var t = w.TalentOf(p); int fault = p.Fault; return new(p.Species, p.Face, p.Seat, t.Effect, w.Gives(i, p), fault < 0 ? null : Content.Faults[fault].Effect, fault < 0 ? 0 : Content.Faults[fault].Percent, (Creed)p.Creed, p.Skill, p.Trust, w.Age(p), (w.Day - p.Since) / Year, p.Skill >= World.MaxSkill ? 0 : Math.Max(1, (Content.Rules.PersonMerit - p.Merit) / (50 + p.Trust) / 12), p.Until - w.Day < 3 * Year); }
        (int[], int) Advice(int i, Empire e)
        {
            var best = new int[Content.Seats.Length]; Array.Fill(best, -1); if (i != _human || (e.Hopefuls.Count == 0 && e.Quarrel.A < 0)) return (best, 0); var plan = new Appraisal(w, i, new Style());
            for (int s = 0; s < best.Length; s++) { int n = 0; long most = long.MinValue; foreach (var p in e.Hopefuls) if (p.Seat == s) { if (plan.Promise(w, p) is var x && x > most) (best[s], most) = (n, x); n++; } }
            return (best, e.Quarrel.A >= 0 && w.Seated(i, e.Quarrel.A) is { } a && w.Seated(i, e.Quarrel.B) is { } b && plan.Siding(w, a, b) < plan.Siding(w, b, a) ? 1 : 0);
        }
        CouncilView Council(int i, Empire e) { var (best, side) = Advice(i, e); return new(e.People.OrderBy(p => p.Seat).Select(p => Someone(i, p)).ToArray(), i == _human ? e.Hopefuls.Select(p => Someone(i, p)).ToArray() : [], Enumerable.Range(0, Content.Seats.Length).Select(s => e.Vacant.Length > 0 && e.Vacant[s] > 0 ? Math.Max(0, Content.Rules.SeatDays - (w.Day - e.Vacant[s])) : -1).ToArray(), e.Quarrel.A, e.Quarrel.B, e.Quarrel.A < 0 ? 0 : Math.Max(0, e.Quarrel.Until - w.Day), best, side); }
        BannerView Banner(int i, Banner b)
        {
            var (with, coming, building) = w.Strength(i, b); var have = new int[Content.Ships.Length]; foreach (var f in w.Fleets) if (f.Owner == i && f.Banner == b.Id) for (int s = 0; s < have.Length; s++) have[s] += f.Ships[s];
            return new(b.Id, b.Template, b.Size, (Stance)b.Stance, b.Base, b.Fleet, b.Errand, with, coming, building, (Muster)b.Muster, [.. w.Mix(i, b.Template)], have);
        }
        LifeView Life(int i) { long food = 0, ore = 0; foreach (var c in w.Colonies) if (c.Owner == i) { var (f, o) = w.Meals(c); food += f; ore += o; } var (working, room) = w.Crews(i); return new(working, room, w.CrewOre(i), food, ore, w.MinHabitability(i)); }
        RegionView Region(int i, Empire e, Region r)
        {
            var mine = w.ColoniesOf(i, r); long people = Math.Max(1, mine.Sum(c => c.Population)), all = Math.Max(1, w.Colonies.Where(c => c.Owner == i).Sum(c => c.Population)), made = Math.Max(1, w.Colonies.Where(c => c.Owner == i).Sum(c => c.LastOutput.Sum())); int share = w.Share(r);
            return new(r.Seat, r.Tension / 10, Math.Min(100, w.Pressure(i, r)), r.Asks, r.Asks < 0 ? 0 : Math.Max(0, r.Until - w.Day), r.Warned, (int)(mine.Sum(c => c.Population * c.Stability) / people), (int)(mine.Sum(c => c.Pops.Where(g => g.Leaning == (int)Leaning.Autonomist).Sum(g => g.Amount)) * 100 / people),
                (int)(people * 100 / all), people, share, share == 0 || r.ShareUntil == 0 ? 0 : r.ShareUntil - w.Day, w.Withheld(r), r.HasVoice, r.Council, (Promise)r.Promise, r.Promise == 0 ? 0 : Math.Max(0, r.Due - w.Day), r.Left, mine.Sum(c => c.Built), (int)(mine.Sum(c => c.LastOutput.Sum()) * 100 / made),
                r.Asks < 0 || i != _human ? [] : Content.Demands[r.Asks].Answers.Select(a => w.AnswerCost(i, r, a)).ToArray(), [.. w.SystemsOf(i, r)]);
        }
        DwellerView[] Dwellers() => [.. w.Dwellers.Select(d =>
        {
            int me = _human, r = -1; for (int i = 0; me >= 0 && i < d.Trust.Length; i++) if (i != me && w.Empires[i].Alive && d.Trust[i] > 0 && (r < 0 || d.Trust[i] > d.Trust[r])) r = i; RaidView? raid = null;
            if (d.Out) { int to = d.Moving ? d.Path[0] : d.At; raid = new(d.At, to, d.Moving ? d.DaysToNext : 0, to == d.At ? 0 : w.FlockDays(d.At, to), d.Goal, d.Homeward, World.SwarmValue(d.Party), !d.Moving && !d.Homeward, [.. d.Path]); }
            bool mine = me >= 0; long full = w.Full(d);
            return new DwellerView(d.Def, d.System, (Dwelling)d.Stage, !mine || w.Empires[me].Surveyed[d.System], d.Friend, mine ? d.Trust[me] : 0, r, r < 0 ? 0 : d.Trust[r], mine ? Math.Min(d.Heard[me], Content.Rules.GuardLessons) : 0, mine ? Math.Max(0, d.Safe[me] - w.Day) : 0, mine && d.Foe[me], mine && d.Hirer == me ? d.Prey : -1,
                mine ? w.Resting(d, me) : 0, (int)Math.Clamp(d.Life * 100 / Math.Max(1, full), 0, 100), World.SwarmValue(d.Life), w.FolkPeople(), [.. Enum.GetValues<Approach>().Select(w.ApproachCost)], raid);
        })];

        SwarmView? Swarm()
        {
            var s = w.Swarm; if (s.Stage == (int)SwarmStage.Asleep || (s.Stage == (int)SwarmStage.Over && s.Flocks.Count == 0)) return null; var (have, need) = w.SwarmAwake ? w.Alliance() : (0, 0); int all = s.Stage == (int)SwarmStage.Stirring ? Content.Rules.SwarmWarn : Content.Rules.SwarmYears * Year;
            var flocks = s.Flocks.Select(f => { int to = f.Moving ? f.Path[0] : f.System; return new FlockView(f.Id, f.System, to, f.DaysToNext, to == f.System ? 0 : w.FlockDays(f.System, to), f.Target, World.SwarmValue(f.Life)); }).ToArray();
            return new((SwarmStage)s.Stage, s.Nest, s.Stage == (int)SwarmStage.Over ? 0 : Math.Max(0, all - (w.Day - s.Since)), s.BroodFull == 0 ? 100 : (int)Math.Clamp((s.Brood * 100 + s.BroodFull - 1) / s.BroodFull, 0, 100), have, need, flocks);
        }
        WorkView Work(int i, Empire e)
        {
            var r = Content.Rules; var x = e.Work; bool on = e.Research == w.WorkResearch, open = w.Opening(i), asks = x is { At: >= 0, Stage: (int)WorkPart.Leave, Paid: false }; long all = w.WorkInsight(i); var (kind, price) = w.WorkPrice(i);
            return new(x.At, x.Stage, x.Paid, on || open, open ? Math.Min(99, x.Held * 100 / r.HoldDays) : on ? (int)Math.Min(99, e.Progress * 100 / all) : 0, w.WorkOre(i), all, w.WorkPace(i), kind, price, w.AnchorOre(i), [.. x.Anchors], [.. x.For], [.. x.Against],
                asks && !w.Heard(i) ? r.LeaveDays - (w.Day - x.Since) : 0, open ? r.HoldDays - x.Held : 0, w.Halted(i), i == _human ? w.BestAnchor(i) : -1);
        }
        MootView Moot()
        {
            var m = w.Moot; var table = Haggle(); var (yes, no) = w.Voting ? w.Count() : (0, 0); var choices = new List<MotionView>(); bool chair = _human >= 0 && m.Stage == (int)MootStage.Calling && m.Chair == _human;
            if (chair) for (int k = 0; k < Content.Motions.Length; k++) for (int t = k == (int)Motion.Sanction ? 0 : -1; t < (k == (int)Motion.Sanction ? w.Empires.Count : 0); t++) if (t < 0 || (t != _human && w.Empires[t].Alive)) { var (a, b) = table.Forecast(k, t, _human); choices.Add(new(k, t, w.CanMove(_human, k, t), a, b, w.MotionRests(k))); }
            return new((MootStage)m.Stage, w.MootLeft, m.Chair, m.Seat, m.Motion, m.Target, w.Voices(), [.. w.Empires.Select(e => e.Vote)], [.. w.Empires.Select(e => e.Pledged)], [.. w.Empires.Select((e, i) => w.Voting && e.Alive ? table.Leaning(i) : 0)], yes, no, [.. m.Laws.Select(l => new LawView(l.Motion, l.Target, l.Until - w.Day))], [.. choices]);
        }
        OfferView[] Offers()
        {
            if (_human < 0 || !w.Empires[_human].Alive) return []; var l = new List<OfferView>();
            for (int o = 0; o < w.Empires.Count; o++) if (o != _human) foreach (var (from, to) in new[] { (o, _human), (_human, o) }) if (w.Offered(from, to) is { } b)
            {
                Side g = Side.Of(b.Give), a = Side.Of(b.Ask); bool mine = from == _human; l.Add(new(o, mine, g, a, b.Until - w.Day, w.CanBargain(from, to, g, a), mine ? 0 : Haggle().Weigh(_human, o, g, a)));
            }
            return [.. l];
        }
        TableView? Table()
        {
            if (_human < 0 || _with < 0 || _with >= w.Empires.Count || _with == _human || !w.Empires[_human].Alive || !w.Empires[_with].Alive) return null; var table = Haggle(); int o = _with; bool war = w.AtWar(_human, o);
            Side[] Wares(int from, int to)
            {
                var l = new List<Side>(); foreach (var r in new[] { Res.Power, Res.Ore, Res.Food }) if (w.Empires[from].Stock[(int)r] >= 1000) l.Add(new((Ware)((int)r + 1), (int)Math.Min(w.Empires[from].Stock[(int)r] / 1000, 9_999_999)));
                if (!war) for (int t = 0; t < Content.Techs.Length; t++) if (w.CanGive(from, to, new(Ware.Lesson, t)) is Refusal.None or Refusal.Busy) l.Add(new(Ware.Lesson, t));
                if (!war) for (int s = 0; s < w.Systems.Count; s++) if (w.Systems[s].Owner == from && w.CanGive(from, to, new(Ware.System, s)) == Refusal.None) l.Add(new(Ware.System, s));
                foreach (var k in new[] { Ware.Truce, Ware.Pact, Ware.Peace }) if (w.CanGive(from, to, new(k)) == Refusal.None) l.Add(new(k));
                if (!war) for (int x = 0; x < w.Empires.Count; x++) if (w.CanGive(from, to, new(Ware.War, x)) == Refusal.None) l.Add(new(Ware.War, x));
                if (!war) for (int y = 1; y >= 0; y--) if (w.CanGive(from, to, new(Ware.Vote, y)) == Refusal.None) l.Add(new(Ware.Vote, y)); return [.. l];
            }
            Side g = _give, a = _ask; var no = w.CanBargain(_human, o, g, a);
            int fair = g.IsStock && a.Ware != Ware.Nothing ? table.Price(o, _human, g.Res, a) : a.IsStock && g.Ware != Ware.Nothing ? table.Worth(o, _human, g, a.Res) : 0;
            return new(o, g, a, Wares(_human, o), Wares(o, _human), no, a.Ware == Ware.Nothing && g.Ware != Ware.Nothing ? 200 : table.Weigh(o, _human, g, a), table.Weigh(_human, o, a, g), fair, w.NextBargain(_human, o));
        }
        IEnumerable<int> Others(Func<int, bool> which) => Enumerable.Range(0, w.Empires.Count).Where(which);
        var routes = new List<RouteView>(); foreach (var e in empires) foreach (var p in e.Pacts) if (p.With > e.Id && w.TradeRoute(e.Id, p.With) is { } way) routes.Add(new(e.Id, p.With, [.. way], p.Trade));
        var fleets = w.Fleets.Select(f =>
        {
            int to = f.Moving && f.DaysToNext > 0 ? f.Path[0] : f.System;
            return new FleetView(f.Id, f.Owner, f.System, to, f.DaysToNext, to == f.System ? 0 : w.TravelDays(f, f.System, to), [.. f.Ships], w.FleetSize(f), f.Supply, [.. f.Path], f.Banner);
        }).ToArray();
        OriginView PastOf(int i, Empire e) => new(e.Past < 0 ? null : (Past)e.Past, e.Twin, w.Together(i), e.Alive ? w.Roomy(w.Colonies[e.Capital]) - 100 : 0, w.Echoes(i), w.Systems.Count(s => s.Owner == i && s.SiegeBy < 0 && !s.Planets.Exists(p => w.Planets[p].Colony >= 0)), w.ColonizeCost(i), w.SavedAtHome(i));
        T[] Each<T>(int n, Func<int, T> of) => [.. Enumerable.Range(0, n).Select(of)]; int techs = Content.Techs.Length;
        var terms = _human < 0 ? null : new TermsView(Each(Content.Ships.Length, i => w.ShipCost(_human, i)), Each(Content.Facilities.Length, i => w.FacilityCost(_human, i)), w.SurveyDays(_human), w.StudyDays(_human), w.ColonizeDays(_human), w.ColonizeCost(_human),
            Content.Rules.SystemSupply * (100 + w.Bonus(_human, Effect.Supply)) / 100, w.FindGain(_human), Each(techs, t => w.TechCost(_human, t)), Each(techs, t => w.Practised(_human, Content.Techs[t].Practice)), Each(techs, t => w.Known(_human, t)));
        return new Snapshot(_game, w.Seed, w.Day, w.Winner, (Victory)w.WonBy, _human, _duties, systems, _lanes, planets, colonies, empires, fleets, [.. _news], terms, Options(), [.. routes], Swarm(), Moot(), Offers(), Table(), [.. _deals], Dwellers(), w.WayKnown) { Battles = Battles() };
    }

    private BattleView[] Battles()
    {
        var w = _world; var l = new List<BattleView>();
        foreach (var here in w.Fleets.Where(f => !f.Moving).GroupBy(f => f.System).OrderBy(g => g.Key))
        {
            var who = here.Select(f => f.Owner).Distinct().Order().ToArray(); if (who.Length < 2 || !who.Any(a => who.Any(b => w.AtWar(a, b))) || w.Foresee(here.Key) is not { } end) continue;
            var fighting = who.Where(a => who.Any(b => w.AtWar(a, b))).ToArray(); int lead = fighting.Contains(_human) ? _human : fighting.Contains(w.Systems[here.Key].Owner) ? w.Systems[here.Key].Owner : fighting[0]; w.Clashes.TryGetValue(here.Key, out var clash);
            double Might(int a) => Math.Sqrt((double)end.Hull[a] * end.Fire[a]); double all = Math.Max(1, fighting.Sum(Might));
            l.Add(new(here.Key, clash?.Since ?? w.Day, [.. fighting.Select(a => { var ships = new int[w.Content.Ships.Length]; foreach (var f in here) if (f.Owner == a) for (int t = 0; t < ships.Length; t++) ships[t] += f.Ships[t]; return new SideView(a, w.AtWar(lead, a) ? 1 : 0, ships, [.. Enumerable.Range(0, ships.Length).Select(t => clash?.Lost[a, t] ?? 0)], here.Where(f => f.Owner == a).Sum(w.FleetSize), (int)Math.Round(Might(a) / all * 100)); }).OrderBy(s => s.Camp).ThenBy(s => s.Empire != lead)], end.Winner, end.Days, end.Left));
        }
        return [.. l];
    }

    public void Dispose() { _stop = true; _thread?.Join(5000); }
}
