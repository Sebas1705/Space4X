using System.Text.Json;

namespace Space4X.Sim;

public enum Res { Power, Ore, Food, Insight }
public enum Effect { Power, Ore, Food, Insight, Growth, Housing, Build, Attack, Hull, Supply, Stability, Speed,
    // What only the schools do: each of these changes a rule (see Schools.cs).
    Settle, Harvest, Lanes, Raid, Borrow, ShipCost, SiteCost, Salvage, Bastion, Welcome, Reach, Scouting }

/// <summary>What an empire can be living through; the technology about it costs less meanwhile (see Schools.cs).</summary>
public enum Practice { None, Hunger, Mines, Plants, Archives, YoungWorlds, Crowding, Building, War, Menace, FarFleets, Unrest, Exploring }

public sealed record FacilityDef(string Id, Res Output, int PerWorker, int Jobs, int Cost, int Days, int Upkeep);
public sealed record ShipDef(string Id, int Attack, int Hull, int Cost, int Days, int Upkeep, int Size, int Speed, string StrongAgainst, int Siege, int Cover = 0);
public sealed record SpeciesDef(string Id, int Growth, int Food, int Ore, int Power, int Insight, Trait Trait, int Amount)
{
    public int Percent(Res r) => r switch { Res.Power => Power, Res.Ore => Ore, Res.Food => Food, _ => Insight };
}
public sealed record TechDef(string Id, int Cost, int Levels, string[] Requires, Effect Effect, int Percent, string School = "", Practice Practice = Practice.None)
{
    /// <summary>A school belongs to a technology and has a rival: whoever takes one gives up the other for ever.</summary>
    public bool IsSchool => School.Length > 0;
}
public sealed record RulesDef(
    int DaysPerMonth, int StartOre, int StartPower, int StartFood, int StartPops, int SurveyDays, int ClaimDays, int ClaimCost, int ColonizeDays,
    int ColonizeCost, int ColonyPops, int SystemUpkeep, int ColonyBaseOre, int StorageBase, int StoragePerColony, int FoodPerPop, int GrowthPerMille, int MinHabitability, int NatureLow, int NatureHigh, int HarshHigh, int HeatReach, int ForestLeave, int ForestPeople, int ForestPercent, int TechCostPerColonyPercent, int TechLast,
    int CommandWidth, int FirePercent, int CoverPercent, int SystemSupply, int SupplyDays, int SiegeBase, int TruceDays, int MaxWarDays, int DefenderPercent, int HungerPerMille, int DominationPercent,
    int FindPercent, int SignalPercent, int StudyDays, int FindDays, int FindGrowthPercent, int FindDeck, int StoryDeck, int StoriesAtOnce, int StoryYear, int StoryPercent, int PastYear,
    int PactDay, int TradePerColony, int TrustStart, int TrustDays, int WarLossPercent, int WarLossMin, int ScarTaken, int ScarBattle, int ScarFade, int ScarCost, int SignedDays, int BreakRegard,
    int WorkTechs, int WorkStages, int WorkInsight, int WorkOre, int WorkPartnerPercent, int WorkAnchors, int AnchorJumps, int WorkPower, int LeaveDays, int LeavePace, int LeaveInsight, int LeaveRegard, int HoldDays,
    int SchoolLevel, int PracticePercent,
    int RegionJumps, int RegionVoices, int RegionMonths, int RegionBase, int RegionMood, int RegionApart, int RegionPride, int RegionAsk, int RegionLast, int RegionPause, int RegionDays, int RegionGuard, int RegionMilitia, int RegionExample, int RegionGrudge, int PrecedentWeight, int PrecedentMonths, int PrecedentLevy,
    int PromiseKept, int PromiseBroken,
    int MourningDays, int CrewsPerSystem,
    int MusterReserve, int MusterPower,
    int SwarmYear, int SwarmRoll, int SwarmEarly, int SwarmHold, int SwarmWarn, int SwarmRing, int SwarmLife, int SwarmGrow, int SwarmYears, int SwarmBrood, int SwarmLoss, int SwarmBite, int SwarmSpeed, int SwarmBreed, int SwarmFlocks, int SwarmFeed, int SwarmFed, int SwarmHeal,
    int SwarmDark, int SwarmRally, int SwarmShare, int SwarmPrize, int SwarmGlass, int SwarmGlassDays, int VeilCost, int VeilLight, int BeaconLight, int BeaconAttack, int GlowDays,
    int SeatDays, int PersonDays, int PersonGrudge, int PersonMerit, int PersonYoung, int PersonOld, int PersonLeast, int PersonMost, int TrustFade, int QuarrelDays, int QuarrelPause, int QuarrelBoon, int QuarrelWon, int QuarrelLost, int QuarrelNeither,
    int StateDays, int StateChange, int StateUnrest, int StatePeace, int StateGrief,
    int BargainDays, int LessonDays, int BargainRegard, int PactRegard, int WarRegard, int HelpRegard, int LossRegard, int VoteRegard, int RegardFade,
    int MootDay, int MootRest, int MootCall, int MootVote, int LawRoom, int MotionPause,
    int FolkLife, int FolkGift, int FolkGain, int FolkRest, int FolkFriend, int FolkTrust, int FolkWelcome, int FolkPeople, int FolkFear, int FolkShame,
    int RaidYear, int RaidDays, int RaidLife, int RaidReach, int RaidStay, int RaidTake, int RaidPrice, int RaidPeace, int RaidHire, int RaidTalk, int RaidPrize, int GuardLife, int GuardLessons, int GuardGear, int GuardPrize);

/// <summary>The rules as data. Amounts are thousandths; durations are days; everything else is whole numbers or percentages.</summary>
public sealed class Content
{
    public required FacilityDef[] Facilities { get; init; }
    public required ShipDef[] Ships { get; init; }
    public required SpeciesDef[] Species { get; init; }
    public required TechDef[] Techs { get; init; }
    public required FindDef[] Finds { get; set; }
    /// <summary>The stories; their chapters are also the last <see cref="Finds"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public StoryDef[] Stories { get; private set; } = [];
    public required DemandDef[] Demands { get; init; }
    public required TemplateDef[] Templates { get; init; }
    public required SeatDef[] Seats { get; init; }
    public required TalentDef[] Faults { get; init; }
    public required CreedDef[] Creeds { get; init; }
    public required StateDef[] States { get; init; }
    public required AimDef[] Aims { get; init; }
    public required PastDef[] Pasts { get; init; }
    public required MotionDef[] Motions { get; init; }
    public required DwellerDef[] Dwellers { get; init; }
    public required RulesDef Rules { get; init; }
    public ulong Hash { get; private set; }

    /// <summary>Index of the facility that makes each resource.</summary>
    public int[] FacilityFor { get; private set; } = [];
    /// <summary>For each ship, the ship it is strong against, or -1.</summary>
    public int[] Prey { get; private set; } = [];

    /// <summary>How much of a force its own ships shelter, in thousandths: each ship covers a number of sizes, itself among them.</summary>
    public int Sheltered(int size, int[] ships)
    {
        long covered = 0; for (int t = 0; t < Ships.Length; t++) covered += (long)ships[t] * Ships[t].Cover;
        return size <= 0 ? 0 : (int)(Math.Min(size, covered) * 1000 / size);
    }
    public int[][] TechRequires { get; private set; } = [];
    /// <summary>For each school, its technology and the school it excludes; -1 for anything else.</summary>
    public int[] SchoolOf { get; private set; } = [];
    public int[] Rival { get; private set; } = [];
    /// <summary>For each past, its story, or -1.</summary>
    public int[] StoryOf { get; private set; } = [];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>Reads the rules, and the stories in the folder beside them.</summary>
    /// <param name="change">Changes the text of the rules first, for an experiment.</param>
    public static Content FromFile(string path, Func<string, string>? change = null) => FromJson(change?.Invoke(File.ReadAllText(path)) ?? File.ReadAllText(path), [.. Directory.GetFiles(Path.Combine(Path.GetDirectoryName(path)!, "stories"), "*.json").OrderBy(Path.GetFileName, StringComparer.Ordinal).Select(File.ReadAllText)]);

    public static Content FromJson(string json, params string[] stories)
    {
        Content c;
        try { c = JsonSerializer.Deserialize<Content>(json, Options) ?? throw new InvalidDataException("Empty content."); c.Stories = [.. stories.Select(s => JsonSerializer.Deserialize<StoryDef>(s, Options) ?? throw new InvalidDataException("Empty story."))]; }
        catch (JsonException e) { throw new InvalidDataException("Invalid content: " + e.Message, e); }
        c.AddChapters(); c.Validate();
        // Hash the parsed rules, not the text: line endings and spacing do not matter.
        c.Hash = IntMath.Hash(JsonSerializer.SerializeToUtf8Bytes(new { c.Facilities, c.Ships, c.Species, c.Techs, c.Finds, c.Demands, c.Templates, c.Seats, c.Faults, c.Creeds, c.States, c.Aims, c.Pasts, c.Motions, c.Dwellers, c.Rules, Waits = c.Finds.Select(f => new { f.Story, f.From, f.To, f.Other, f.At }) }));
        return c;
    }

    private void AddChapters()
    {
        static Outcome Inside(StoryDef s, Outcome o) => o.Next.Length == 0 ? o : o with { Next = s.Id + "." + o.Next };
        var all = Finds.ToList();
        for (int n = 0; n < Stories.Length; n++)
        {
            var s = Stories[n]; s.First = all.Count;
            foreach (var c in s.Chapters)
                all.Add(new FindDef(s.Id + "." + c.Id, c.Look.Length > 0 ? c.Look : s.Look, [.. c.Answers.Select(a => new ChoiceDef(a.Id, Inside(s, a.Good), a.Bad is null ? null : Inside(s, a.Bad), a.Odds, a.Cost, a.Needs))], c.World) { Story = n, From = c.From, To = c.To, Other = c.Other, At = c.At });
        }
        Finds = [.. all];
    }

    private void Validate()
    {
        static void Need(bool ok, string message) { if (!ok) throw new InvalidDataException("Invalid content: " + message); }
        static void Unique(IEnumerable<string> ids, string kind) => Need(ids.All(i => i.Length > 0) && ids.Distinct().Count() == ids.Count(), $"empty or repeated {kind} id");
        Unique(Facilities.Select(f => f.Id), "facility"); Unique(Ships.Select(s => s.Id), "ship"); Unique(Species.Select(s => s.Id), "species"); Unique(Techs.Select(t => t.Id), "tech");
        FacilityFor = Enum.GetValues<Res>().Select(r => Array.FindIndex(Facilities, f => f.Output == r)).ToArray();
        Need(FacilityFor.All(i => i >= 0), "every resource needs a facility");
        Need(Facilities.All(f => f is { PerWorker: > 0, Jobs: > 0, Cost: > 0, Days: > 0, Upkeep: >= 0 }), "facility values must be positive");
        Need(Aims.Length == Enum.GetValues<Aim>().Length && Aims.Select((a, i) => (int)a.Id == i && a.Days > 0 && a.Amount is >= 0 and <= 50 && (a.Systems > 0) == (a.Id == Aim.Border)).All(x => x), "every aim of a war must be there, in order");
        Need(Rules.ScarCost <= 60 && Rules.ScarFade > 0, "a scar heals and never takes everything");
        Need(Rules.CoverPercent < 100, "sheltered ships must still take damage");
        Need(Ships.Length > 0 && Ships.All(s => s is { Attack: > 0, Hull: > 0, Cost: > 0, Days: > 0, Size: > 0, Speed: > 0, Upkeep: >= 0, Siege: > 0, Cover: >= 0 }), "ship values must be positive");
        Need(Species.Length > 0 && Species.All(s => s is { Growth: > 0, Food: > 0, Ore: > 0, Power: > 0, Insight: > 0 } && (s.Trait == Trait.None) == (s.Amount == 0) && s.Amount is >= 0 and < 5000 && (s.Trait != Trait.AnyWorld || s.Amount < Rules.MinHabitability) && (s.Trait != Trait.OneMind || s.Amount <= 100)), "species values must be positive, and a trait needs an amount");
        Need(Techs.All(t => t is { Cost: > 0, Levels: > 0, Percent: > 0 }), "tech values must be positive");
        Unique(Finds.Select(f => f.Id), "find"); Need(Finds.Any(f => f is { Chain: false, World: false }), "some find must fit everywhere");
        var marks = Finds.SelectMany(f => f.Choices).SelectMany(c => new[] { c.Good.Mark, c.Bad?.Mark ?? "" }).ToHashSet(); Unique(Stories.Select(s => s.Id), "story");
        foreach (var s in Stories)
        {
            Need(s.Id.IndexOf('.') < 0 && s.Chapters.Length > 1 && s.Chapters.All(c => c.Id.IndexOf('.') < 0 && c.From >= 0 && c.To >= c.From), $"story {s.Id} needs chapters with dates");
            Need(s.Chapters.SelectMany(c => c.Recall ?? []).All(r => marks.Contains(r.Mark)), $"story {s.Id} recalls what never happens");
            Need(s.Chapters.All(c => c.Answers.All(a => (a.Bad is null) == (a.BadText is null))), $"story {s.Id} has a result without words");
            for (int i = 0; i < s.Chapters.Length; i++)
            {
                string id = s.Id + "." + s.Chapters[i].Id; bool Leads(Outcome? o) => o?.Next == id;
                Need(i == 0 || Finds.Skip(s.First).Take(i).Any(f => f.Choices.Any(c => Leads(c.Good) || Leads(c.Bad))), $"nothing leads to {id}, or only a later chapter does");
                Need(!Finds.Skip(s.First + i).Take(s.Chapters.Length - i).Any(f => f.Choices.Any(c => Leads(c.Good) || Leads(c.Bad))), $"story {s.Id} goes back to {id}");
            }
        }
        foreach (var f in Finds)
        {
            Need(f.Choices[^1].Needs.Length == 0 && f.Choices.Count(c => c.Needs.Length == 0) >= 2 && f.Choices.All(c => c.Needs.Length == 0 || marks.Contains(c.Needs.TrimStart('!'))), $"find {f.Id} asks for a mark that nothing leaves, or leaves too few answers without it");
            Unique(f.Choices.Select(c => c.Id), $"answer of {f.Id}"); Need(f.Choices.Length >= 2 && f.Choices[^1].Cost == 0, $"find {f.Id} needs two answers, and the last one free: it is taken when nobody decides");
            foreach (var c in f.Choices)
            {
                Need(c.Cost >= 0 && c.Odds is > 0 and <= 100 && (c.Bad is null) == (c.Odds == 100), $"answer {f.Id}.{c.Id} needs odds and a bad outcome together");
                foreach (var o in new[] { c.Good, c.Bad }) if (o is not null)
                    Need((o.Effect is null) == (o.Percent == 0) && o.Days >= 0 && o.Reveal >= 0 && o.People >= 0 && o.Unrest is >= 0 and <= 100 && o.Ships >= 0 && (o.Ships > 0) == Ships.Any(s => s.Id == o.Ship)
                        && (o.Next.Length == 0 || Finds.Any(x => x.Id == o.Next && (x.Chain || (f.Story >= 0 && x.Story == f.Story)))) && (f.Story >= 0 || (o.Mark.Length == 0 && o.Regard == 0)) && o.Regard is >= -100 and <= 100 && (o.Habitability == 0 || f.World), $"answer {f.Id}.{c.Id} has an impossible outcome");
            }
        }
        Need(Demands.Length == Enum.GetValues<Demand>().Length && Demands.Select((d, i) => (int)d.Id == i).All(x => x), "every demand must be there, in order");
        foreach (var d in Demands)
        {
            Unique(d.Answers.Select(a => a.Id), $"answer to {d.Id}");
            Need(d.Answers.Length >= 2 && d.Answers[^1] is { Relief: < 0, Cost: 0, Ships: 0, Promise: Promise.None }, $"demand {d.Id} needs two answers, and the last one is a free refusal: it is taken when nobody answers");
            Need(d.Answers.All(a => a is { Cost: >= 0, Facilities: >= 0, Ships: >= 0, Share: >= 0 and < 100, Days: >= 0, Calm: > -100, Council: >= 0 and < 100 } && (a.Promise == Promise.None || a.Days > 0)), $"demand {d.Id} has an impossible answer");
        }
        Unique(Templates.Select(t => t.Id), "template"); Need(Templates.Length > 0 && Templates.All(t => t.Mix.Length == Ships.Length && t.Mix.All(n => n >= 0) && (t.Answers || t.Mix.Sum() == 100)), "a template shares out 100 percent among all ships, or nothing");
        Need(Seats.Length == Enum.GetValues<Seat>().Length && Seats.Select((s, i) => (int)s.Id == i && s.Opens >= 0 && s.Talents.Length >= World.Candidates && s.Talents.All(t => t.Percent > 0)).All(x => x), "every seat must be there, in order, with a talent for each candidate");
        Need(Faults.Length > 1 && Faults.Select(f => f.Effect).Distinct().Count() == Faults.Length && Faults.All(f => f.Percent > 0), "faults must be different");
        Need(Creeds.Length == Enum.GetValues<Creed>().Length && Creeds.Select((c, i) => (int)c.Id == i && c.Rival != c.Id && Creeds[(int)c.Rival].Rival == c.Id && c.Likes.Length == Enum.GetValues<Deed>().Length && c.Boon.Percent > 0).All(x => x), "every creed must be there, in order, with a rival that answers");
        Need(States.Length == Enum.GetValues<State>().Length && States.Select((s, i) => (int)s.Id == i && s.Amount > 0 && s.Price >= 0 && s.Gifts.All(g => g.Percent is not 0 and > -100)).All(x => x), "every state must be there, in order");
        Need(Pasts.Length == Enum.GetValues<Past>().Length && Pasts.Select((p, i) => (int)p.Id == i && p is { Size: > 0, People: > 1000, Amount: > 0, Price: >= 0, Known: >= 0 } && (p.Id is not (Past.Convoy or Past.Closed) || p.Amount < 100) && p.Ships.Length == Ships.Length && p.Ships.All(n => n >= 0) && p.Gifts.All(g => g.Percent is not 0 and > -100)).All(x => x), "every past must be there, in order");
        Need(Stories.Where(s => s.Past is not null).GroupBy(s => s.Past).All(g => g.Count() == 1) && Stories.Where(s => s.Past is not null).All(s => s.Chapters.All(c => c is { At: Place.Home, Other: false })), "a past has one story, and it happens at home");
        StoryOf = [.. Pasts.Select(p => Array.FindIndex(Stories, s => s.Past == p.Id))];
        Need(Motions.Length == Enum.GetValues<Motion>().Length && Motions.Select((m, i) => (int)m.Id == i && m.Amount is > 0 and < 100 && m.Days > 0).All(x => x), "every motion must be there, in order");
        Unique(Dwellers.Select(d => d.Id), "inhabitant"); Need(Enum.GetValues<DwellerKind>().All(k => Dwellers.Any(d => d.Kind == k)) && Dwellers.All(d => d.Kind == DwellerKind.Raiders ? d.Percent == 0 : d.Percent > 0) && Dwellers.All(d => (d.Kind == DwellerKind.Folk) == (d.Likes != Fondness.None) && (d.Kind == DwellerKind.Folk) == Species.Any(s => s.Id == d.Species)), "a people needs relatives and something it likes, and only raiders give nothing");
        Need(Rules.PersonOld < Rules.PersonLeast && Rules.PersonYoung <= Rules.PersonOld && Rules.PersonLeast <= Rules.PersonMost, "people must sit before they are old");
        Need(Rules.PrecedentWeight <= 100 && Rules.PrecedentLevy <= 40, "a precedent weighs up to 100 points and frees nobody from more than 40 percent");
        Need(Rules.RegionAsk < Rules.RegionLast && Rules.RegionLast < 100 && Rules.RegionJumps > 1, "a region asks before it warns, and warns before it leaves");
        Need(typeof(RulesDef).GetProperties().All(p => p.PropertyType != typeof(int) || (int)p.GetValue(Rules)! > 0), "rules must be positive");
        Prey = Ships.Select(s => s.StrongAgainst.Length == 0 ? -1 : Array.FindIndex(Ships, o => o.Id == s.StrongAgainst)).ToArray();
        for (int i = 0; i < Ships.Length; i++) Need(Prey[i] >= 0 || Ships[i].StrongAgainst.Length == 0, $"ship {Ships[i].Id} names an unknown ship");
        TechRequires = Techs.Select(t => t.Requires.Select(r => Array.FindIndex(Techs, o => o.Id == r)).ToArray()).ToArray();
        for (int i = 0; i < Techs.Length; i++) Need(TechRequires[i].All(r => r >= 0 && r < i), $"tech {Techs[i].Id} must require techs listed before it");
        SchoolOf = Techs.Select(t => t.IsSchool ? Array.FindIndex(Techs, o => o.Id == t.School) : -1).ToArray();
        Rival = Techs.Select((t, i) => t.IsSchool ? Array.FindIndex(Techs, o => o.School == t.School && o.Id != t.Id) : -1).ToArray();
        for (int i = 0; i < Techs.Length; i++) if (Techs[i].IsSchool)
            Need(SchoolOf[i] is >= 0 && !Techs[SchoolOf[i]].IsSchool && Techs[SchoolOf[i]].Levels >= Rules.SchoolLevel && Techs[i] is { Levels: 1, Requires.Length: 0 } && Techs.Count(o => o.School == Techs[i].School) == 2, $"school {Techs[i].Id} needs one rival and a technology with enough levels");
    }
}
