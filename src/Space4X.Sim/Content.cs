using System.Text.Json;

namespace Space4X.Sim;

public enum Res { Power, Ore, Food, Insight }
public enum Effect { Power, Ore, Food, Insight, Growth, Housing, Build, Attack, Hull, Supply, Stability, Speed }

public sealed record FacilityDef(string Id, Res Output, int PerWorker, int Jobs, int Cost, int Days, int Upkeep);
public sealed record ShipDef(string Id, int Attack, int Hull, int Cost, int Days, int Upkeep, int Size, int Speed, string StrongAgainst);
public sealed record SpeciesDef(string Id, int Growth, int Food, int Ore, int Power, int Insight)
{
    public int Percent(Res r) => r switch { Res.Power => Power, Res.Ore => Ore, Res.Food => Food, _ => Insight };
}
public sealed record TechDef(string Id, int Cost, int Levels, string[] Requires, Effect Effect, int Percent);
public sealed record RulesDef(
    int DaysPerMonth, int StartOre, int StartPower, int StartFood, int StartPops, int SurveyDays, int ClaimDays, int ClaimCost, int ColonizeDays,
    int ColonizeCost, int ColonyPops, int SystemUpkeep, int ColonyBaseOre, int StorageBase, int StoragePerColony, int FoodPerPop, int GrowthPerMille, int MinHabitability, int TechCostPerColonyPercent,
    int CommandWidth, int FirePercent, int SystemSupply, int SupplyDays, int SiegeBase, int TruceDays, int MaxWarDays, int DefenderPercent, int HungerPerMille, int DominationPercent);

/// <summary>The rules as data. Amounts are thousandths; durations are days; everything else is whole numbers or percentages.</summary>
public sealed class Content
{
    public required FacilityDef[] Facilities { get; init; }
    public required ShipDef[] Ships { get; init; }
    public required SpeciesDef[] Species { get; init; }
    public required TechDef[] Techs { get; init; }
    public required RulesDef Rules { get; init; }
    public ulong Hash { get; private set; }

    /// <summary>Index of the facility that makes each resource.</summary>
    public int[] FacilityFor { get; private set; } = [];
    /// <summary>For each ship, the ship it is strong against, or -1.</summary>
    public int[] Prey { get; private set; } = [];
    public int[][] TechRequires { get; private set; } = [];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static Content FromFile(string path) => FromJson(File.ReadAllText(path));

    public static Content FromJson(string json)
    {
        Content c;
        try { c = JsonSerializer.Deserialize<Content>(json, Options) ?? throw new InvalidDataException("Empty content."); }
        catch (JsonException e) { throw new InvalidDataException("Invalid content: " + e.Message, e); }
        c.Validate();
        // Hash the parsed rules, not the text: line endings and spacing do not matter.
        c.Hash = IntMath.Hash(JsonSerializer.SerializeToUtf8Bytes(new { c.Facilities, c.Ships, c.Species, c.Techs, c.Rules }));
        return c;
    }

    private void Validate()
    {
        static void Need(bool ok, string message) { if (!ok) throw new InvalidDataException("Invalid content: " + message); }
        static void Unique(IEnumerable<string> ids, string kind) => Need(ids.All(i => i.Length > 0) && ids.Distinct().Count() == ids.Count(), $"empty or repeated {kind} id");
        Unique(Facilities.Select(f => f.Id), "facility"); Unique(Ships.Select(s => s.Id), "ship"); Unique(Species.Select(s => s.Id), "species"); Unique(Techs.Select(t => t.Id), "tech");
        FacilityFor = Enum.GetValues<Res>().Select(r => Array.FindIndex(Facilities, f => f.Output == r)).ToArray();
        Need(FacilityFor.All(i => i >= 0), "every resource needs a facility");
        Need(Facilities.All(f => f is { PerWorker: > 0, Jobs: > 0, Cost: > 0, Days: > 0, Upkeep: >= 0 }), "facility values must be positive");
        Need(Ships.Length > 0 && Ships.All(s => s is { Attack: > 0, Hull: > 0, Cost: > 0, Days: > 0, Size: > 0, Speed: > 0, Upkeep: >= 0 }), "ship values must be positive");
        Need(Species.Length > 0 && Species.All(s => s is { Growth: > 0, Food: > 0, Ore: > 0, Power: > 0, Insight: > 0 }), "species values must be positive");
        Need(Techs.All(t => t is { Cost: > 0, Levels: > 0, Percent: > 0 }), "tech values must be positive");
        Need(typeof(RulesDef).GetProperties().All(p => p.PropertyType != typeof(int) || (int)p.GetValue(Rules)! > 0), "rules must be positive");
        Prey = Ships.Select(s => s.StrongAgainst.Length == 0 ? -1 : Array.FindIndex(Ships, o => o.Id == s.StrongAgainst)).ToArray();
        for (int i = 0; i < Ships.Length; i++) Need(Prey[i] >= 0 || Ships[i].StrongAgainst.Length == 0, $"ship {Ships[i].Id} names an unknown ship");
        TechRequires = Techs.Select(t => t.Requires.Select(r => Array.FindIndex(Techs, o => o.Id == r)).ToArray()).ToArray();
        for (int i = 0; i < Techs.Length; i++) Need(TechRequires[i].All(r => r >= 0 && r < i), $"tech {Techs[i].Id} must require techs listed before it");
    }
}
