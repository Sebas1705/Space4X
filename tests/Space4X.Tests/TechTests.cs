using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")] // the language of the texts is shared
public class TechTests
{
    private static Content C => Env.Content;
    private static int Year => 12 * C.Rules.DaysPerMonth;
    private static IEnumerable<int> Schools => Enumerable.Range(0, C.Techs.Length).Where(t => C.Techs[t].IsSchool);
    private static int School(Effect effect) => Array.FindIndex(C.Techs, t => t.IsSchool && t.Effect == effect);
    private static int Learn(World w, Effect effect, int level = 1)
    {
        int t = School(effect); w.Empires[0].Techs[t] = level; return level * C.Techs[t].Percent;
    }

    [Fact] public void Each_school_has_one_mutual_rival_and_a_common_base()
    {
        Assert.NotEmpty(Schools);
        foreach (int t in Schools)
        {
            int s = C.SchoolOf[t], r = Assert.Single(Schools, i => i != t && C.Techs[i].School == C.Techs[t].School);
            Assert.False(C.Techs[s].IsSchool); Assert.Equal(C.Techs[t].School, C.Techs[s].Id);
            Assert.Equal(s, C.SchoolOf[r]); Assert.Equal(r, C.Rival[t]); Assert.Equal(t, C.Rival[r]);
        }
    }

    [Fact] public void A_school_opens_at_the_required_level()
    {
        var w = Env.New(); var levels = w.Empires[0].Techs;
        foreach (int t in Schools)
        {
            var order = new Command(CommandKind.Research, 0, t); int s = C.SchoolOf[t];
            levels[s] = C.Rules.SchoolLevel - 1; Assert.Equal(Refusal.BadTarget, w.Check(order));
            levels[s]++; Assert.Equal(Refusal.None, w.Check(order));
        }
    }

    [Fact] public void Research_can_switch_sides_until_one_school_is_learned()
    {
        foreach (int t in Schools)
        {
            var w = Env.New(); var e = w.Empires[0]; e.Techs[C.SchoolOf[t]] = C.Rules.SchoolLevel;
            var order = new Command(CommandKind.Research, 0, t); var rival = order with { A = C.Rival[t] };
            Assert.Equal(Refusal.None, w.Submit(order)); Assert.Equal(Refusal.None, w.Submit(rival));
            Assert.Equal(rival.A, e.Research); Assert.Equal(Refusal.None, w.Submit(order));
            e.Stock[(int)Res.Insight] = w.TechCost(0, t); w.Steps(C.Rules.DaysPerMonth);
            Assert.Equal(1, e.Techs[t]); Assert.Equal(Refusal.BadTarget, w.Check(rival));
            w.Steps(Year); Assert.Equal(Refusal.BadTarget, w.Submit(rival));
        }
    }

    [Fact] public void Following_both_schools_is_a_world_problem()
    {
        var w = Env.New(); int t = School(Effect.Settle); var levels = w.Empires[0].Techs;
        levels[C.SchoolOf[t]] = C.Rules.SchoolLevel; levels[t] = 1; Assert.Empty(w.Problems());
        levels[C.Rival[t]] = 1; Assert.Contains(w.Problems(), p => p.Contains("rival schools"));
    }

    [Theory, InlineData(Practice.War), InlineData(Practice.Hunger), InlineData(Practice.Mines), InlineData(Practice.Plants), InlineData(Practice.Archives)]
    public void Practice_saves_insight_only_while_it_lasts(Practice practice)
    {
        var w = Env.New(); var e = w.Empires[0]; int t = Array.FindIndex(C.Techs, d => d.Practice == practice);
        long cost = C.Techs[t].Cost / 10;
        void Check(bool active)
        {
            Assert.Equal(active, w.Practised(0, practice));
            Assert.Equal(active ? cost * (100 - C.Rules.PracticePercent) / 100 : cost, w.TechCost(0, t));
        }
        Check(false);
        if (practice == Practice.War) e.AtWar[1] = true;
        else if (practice == Practice.Hunger) e.Income[(int)Res.Food] = -1;
        else w.Colonies[e.Capital].Facilities[C.FacilityFor[(int)C.Techs[t].Effect]]++;
        Check(true);
        if (practice == Practice.War) e.AtWar[1] = false;
        else if (practice == Practice.Hunger) e.Income[(int)Res.Food] = 0;
        else w.Colonies[e.Capital].Facilities[C.FacilityFor[(int)C.Techs[t].Effect]]--;
        Check(false);
    }

    [Fact] public void Schools_without_practice_keep_the_full_price_even_in_unrest()
    {
        var w = Env.New(); w.Colonies[0].Pops[0].Leaning = (int)Leaning.Autonomist;
        Assert.False(w.Practised(0, Practice.None));
        foreach (int t in Schools) Assert.Equal(C.Techs[t].Cost / 10L, w.TechCost(0, t));
    }

    [Theory, InlineData(0), InlineData(1)]
    public void Settlers_arrive_on_time_and_in_the_right_numbers(int level)
    {
        var w = Env.New(); var r = C.Rules; int b = Learn(w, Effect.Settle, level);
        int p = w.Planets.FindIndex(x => x.Colony < 0 && x.Habitability >= r.MinHabitability && w.Systems[x.System].Owner < 0);
        w.Systems[w.Planets[p].System].Owner = 0;
        int days = r.ColonizeDays * 100 / (100 + b); Assert.Equal(days, w.ColonizeDays(0));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Colonize, 0, p)));
        w.Steps(days - 1); Assert.Equal(-1, w.Planets[p].Colony); w.Step();
        Assert.Equal(r.ColonyPops * (100L + 2 * b) / 100, w.Colonies[w.Planets[p].Colony].Population);
    }

    [Fact] public void Harvest_pays_for_empty_systems_only()
    {
        var w = Env.New().Alike(State.Watch); var plain = Env.New().Alike(State.Watch); int month = C.Rules.DaysPerMonth;
        int empty = w.Systems.FindIndex(s => s.Owner < 0);
        w.Systems[empty].Owner = plain.Systems[empty].Owner = 0;
        Assert.Equal(0, w.SystemHarvest(0)); int each = C.Rules.ColonyBaseOre * Learn(w, Effect.Harvest) / 100;
        Assert.Equal(each, w.SystemHarvest(0)); w.Steps(month); plain.Steps(month);
        Assert.Equal(plain.Empires[0].Income[(int)Res.Ore] + each, w.Empires[0].Income[(int)Res.Ore]);
    }

    [Fact] public void Lanes_cut_the_bill_for_systems_and_ships()
    {
        var w = Env.New(); var f = w.AddFleet(0, w.CapitalSystem(0), 2, 1, 0);
        long bill = C.Rules.SystemUpkeep + f.Ships.Select((n, i) => (long)n * C.Ships[i].Upkeep).Sum();
        Assert.Equal(bill, w.Bill(0)); int b = Learn(w, Effect.Lanes);
        Assert.Equal(bill * (100 - b) / 100, w.Bill(0));
    }

    [Fact] public void Borrow_only_discounts_levels_a_living_neighbour_has_reached()
    {
        var w = Env.New(); int t = Array.FindIndex(C.Techs, d => d.Practice == Practice.Hunger);
        var other = w.Empires[1]; other.Techs[t] = 1; long cost = C.Techs[t].Cost / 10;
        Assert.Equal(cost, w.TechCost(0, t)); int b = Learn(w, Effect.Borrow);
        Assert.Equal(cost * (100 - b) / 100, w.TechCost(0, t));
        other.Alive = false; Assert.Equal(cost, w.TechCost(0, t)); other.Alive = true;
        w.Empires[0].Techs[t] = 1; Assert.Equal(2 * cost, w.TechCost(0, t));
        other.Techs[t]++; Assert.Equal(2 * cost * (100 - b) / 100, w.TechCost(0, t));
    }

    [Theory, InlineData(Effect.ShipCost), InlineData(Effect.SiteCost)]
    public void Construction_charges_the_discounted_quote(Effect effect)
    {
        var w = Env.New().Alike(State.Round); var e = w.Empires[0]; bool ship = effect == Effect.ShipCost;
        int Quote() => ship ? w.ShipCost(0, 0) : w.FacilityCost(0, 0);
        int full = ship ? C.Ships[0].Cost : C.Facilities[0].Cost; Assert.Equal(full, Quote());
        int cost = full * (100 - Learn(w, effect)) / 100; Assert.Equal(cost, Quote());
        var order = new Command(ship ? CommandKind.BuildShip : CommandKind.BuildFacility, 0, e.Capital);
        e.Stock[(int)Res.Ore] = cost - 1; Assert.Equal(Refusal.NoFunds, w.Check(order));
        e.Stock[(int)Res.Ore]++; Assert.Equal(Refusal.None, w.Submit(order)); Assert.Equal(0L, e.Stock[(int)Res.Ore]);
    }

    [Fact] public void Research_spends_exactly_the_quoted_insight()
    {
        var w = Env.New(); var e = w.Empires[0]; int t = Array.FindIndex(C.Techs, d => d.Practice == Practice.Hunger);
        Learn(w, Effect.Borrow); w.Empires[1].Techs[t] = 1;
        w.Colonies[e.Capital].Facilities[C.FacilityFor[(int)Res.Insight]] = 0;
        long cost = w.TechCost(0, t); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Research, 0, t)));
        e.Stock[(int)Res.Insight] = cost - 1; w.Steps(C.Rules.DaysPerMonth);
        Assert.Equal(0, e.Techs[t]); Assert.Equal(cost - 1, e.Progress);
        e.Stock[(int)Res.Insight] = 1; w.Steps(C.Rules.DaysPerMonth);
        Assert.Equal(1, e.Techs[t]); Assert.Equal(0L, e.Progress); Assert.Equal(0L, e.Stock[(int)Res.Insight]);
    }

    [Fact] public void Scouting_shortens_surveys_and_studies_and_increases_find_rewards()
    {
        var w = Env.New(); var r = C.Rules; int scale = w.FindScale(0);
        Assert.Equal(r.SurveyDays, w.SurveyDays(0)); Assert.Equal(r.StudyDays, w.StudyDays(0)); Assert.Equal(scale, w.FindGain(0));
        int b = Learn(w, Effect.Scouting);
        Assert.Equal(r.SurveyDays * 100 / (100 + b), w.SurveyDays(0)); Assert.Equal(r.StudyDays * 100 / (100 + b), w.StudyDays(0));
        Assert.Equal(scale * (100 + b) / 100, w.FindGain(0));
    }

    private static (Fleet Mine, Fleet Enemy) Battle(World w, int system)
    {
        w.War(0, 1); int n = C.Rules.CommandWidth / C.Ships[0].Size;
        var mine = w.AddFleet(0, system, n, 0, 0); var enemy = w.AddFleet(1, system, n, 0, 0);
        w.Step(); return (mine, enemy);
    }

    [Theory, InlineData(0), InlineData(1)]
    public void Salvage_recovers_ore_from_both_fleets(int level)
    {
        var w = Env.New(); int b = Learn(w, Effect.Salvage, level); long ore = w.Empires[0].Stock[(int)Res.Ore], theirs = w.Empires[1].Stock[(int)Res.Ore];
        var (mine, enemy) = Battle(w, w.CapitalSystem(1)); int n = C.Rules.CommandWidth / C.Ships[0].Size;
        Assert.True(mine.Ships[0] < n && enemy.Ships[0] < n);
        long wrecks = (2 * n - mine.Ships[0] - enemy.Ships[0]) * (long)C.Ships[0].Cost;
        Assert.Equal(ore + wrecks * b / 100, w.Empires[0].Stock[(int)Res.Ore]);
        Assert.Equal(theirs, w.Empires[1].Stock[(int)Res.Ore]);
    }

    [Fact] public void Bastions_prolong_only_friendly_sieges()
    {
        var w = Env.New(); int home = w.CapitalSystem(0), away = w.CapitalSystem(1);
        long need = w.SiegeNeeded(home), other = w.SiegeNeeded(away); int b = Learn(w, Effect.Bastion);
        Assert.Equal(need * (100 + b) / 100, w.SiegeNeeded(home)); Assert.Equal(other, w.SiegeNeeded(away));
    }

    [Theory, InlineData(Effect.Raid, false), InlineData(Effect.Raid, true), InlineData(Effect.Bastion, false), InlineData(Effect.Bastion, true)]
    public void Raiders_fire_harder_away_and_bastions_at_home(Effect effect, bool home)
    {
        var r = C.Rules; var ship = C.Ships[0];
        foreach (int level in new[] { 0, 1 })
        {
            var w = Env.New(); int b = Learn(w, effect, level), place = w.CapitalSystem(home ? 0 : 1);
            var (_, enemy) = Battle(w, place); int n = r.CommandWidth / ship.Size;
            int luck = Rng.Range(w.Seed, Rng.Flow.Battle, place * 64L, w.Day, 80, 120);
            int factor = (100 + (effect == Effect.Raid && !home ? b : 0)) * luck / 100;
            if (home) factor = factor * (r.DefenderPercent * (100 + (effect == Effect.Bastion ? b : 0)) / 100) / 100;
            long damage = (n - enemy.Ships[0]) * ship.Hull * 100L + enemy.Damage[0];
            Assert.Equal((long)n * ship.Attack * factor * r.FirePercent / 100, damage);
        }
    }

    [Theory, InlineData(0), InlineData(1)]
    public void Welcome_reduces_resistance_at_conquest_and_its_cost_in_stability(int level)
    {
        var w = Env.New(); int b = Learn(w, Effect.Welcome, level), site = w.CapitalSystem(1);
        var c = w.Colonies[w.Empires[1].Capital]; w.War(0, 1); w.AddFleet(0, site, 1, 0, 0);
        w.Systems[site].SiegeBy = 0; w.Systems[site].Siege = w.SiegeNeeded(site) - 1; w.Step();
        Assert.Equal(0, c.Owner); long rebels = C.Rules.StartPops * (100L - b) / 200;
        Assert.Equal(rebels, Assert.Single(c.Pops, g => g.Leaning == (int)Leaning.Autonomist).Amount);
        var planet = w.Planets[c.Planet]; planet.Size = (int)(planet.Size * c.Population / w.Housing(c)); // Keep the groups from growing before the review.
        w.Steps(C.Rules.DaysPerMonth - 2);
        int distance = Math.Min(40, 3 * w.JumpsFromCapital(0, site));
        Assert.Equal(100 - (int)(rebels * 50 / c.Population) * (100 - b) / 100 - distance, c.Stability);
    }

    [Theory, InlineData(0), InlineData(1)]
    public void Reach_reduces_the_stability_loss_far_from_home(int level)
    {
        var w = Env.New(); int b = Learn(w, Effect.Reach, level), site = w.CapitalSystem(1);
        var c = w.Colonies[w.Empires[1].Capital]; c.Owner = w.Systems[site].Owner = 0;
        int distance = Math.Min(40, 3 * w.JumpsFromCapital(0, site)); Assert.True(distance > 0);
        w.Steps(C.Rules.DaysPerMonth - 1);
        Assert.Equal(100 - distance * (100 - b) / 100, c.Stability);
    }

    [Fact] public void Saving_schools_preserves_the_next_year()
    {
        var w = Env.New(); foreach (var effect in new[] { Effect.Harvest, Effect.Lanes })
        {
            w.Empires[0].Techs[C.SchoolOf[School(effect)]] = C.Rules.SchoolLevel; Learn(w, effect);
        }
        using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var loaded = SaveGame.Read(m, C);
        Assert.Equal(w.Checksum(), loaded.Checksum());
        Assert.Equal(Game.Play(w, Game.Bots(2), Year).Checksum(), Game.Play(loaded, Game.Bots(2), Year).Checksum());
    }

    [Fact] public void Rival_choices_change_the_course_of_the_game()
    {
        ulong Play(int t)
        {
            var w = Env.New(); var e = w.Empires[0]; e.Techs[C.SchoolOf[t]] = C.Rules.SchoolLevel;
            e.Stock[(int)Res.Insight] = w.TechCost(0, t); Assert.Equal(Refusal.None, w.Submit(new(CommandKind.Research, 0, t)));
            Game.Play(w, Game.Bots(2), 5 * Year); Assert.Equal(1, e.Techs[t]);
            e.Techs[t] = 0; return w.Checksum(); // The choice alone must not account for the difference.
        }
        int school = School(Effect.Harvest); Assert.NotEqual(Play(school), Play(C.Rival[school]));
    }

    [Fact] public void Bots_specialize_without_ever_taking_both_rivals()
    {
        foreach (ulong seed in new ulong[] { 1, 3 })
        {
            var w = Env.Played(90 * Year, seed, 200, 4); int alive = 0, specialized = 0;
            foreach (var e in w.Empires)
            {
                var learned = Schools.Where(t => e.Techs[t] > 0).ToArray();
                foreach (int t in learned) Assert.Equal(0, e.Techs[C.Rival[t]]);
                if (!e.Alive) continue;
                alive++; if (learned.Length >= 2) specialized++;
            }
            Assert.True(2 * specialized > alive, $"Seed {seed}: {specialized} of {alive} living empires follow two or more schools");
        }
    }

    [Fact] public void Appraisal_only_suggests_legal_steps_and_skips_rivals()
    {
        var w = Env.New(); var e = w.Empires[0];
        void CheckPlans()
        {
            var plan = new Appraisal(w, 0, new Style());
            for (int t = 0; t < C.Techs.Length; t++)
            {
                int step = plan.FirstStep(t);
                if (e.Techs[t] == C.Techs[t].Levels || C.Rival[t] >= 0 && e.Techs[C.Rival[t]] > 0) Assert.Equal(-1, step);
                else Assert.Equal(Refusal.None, w.Check(new(CommandKind.Research, 0, step)));
            }
        }
        CheckPlans();
        foreach (int t in Enumerable.Range(0, C.Techs.Length).Where(t => !C.Techs[t].IsSchool)) e.Techs[t] = 1;
        CheckPlans();
        foreach (int t in Schools.Where(t => t < C.Rival[t])) { e.Techs[C.SchoolOf[t]] = C.Rules.SchoolLevel; e.Techs[t] = 1; }
        CheckPlans();
    }

    [Fact] public void Every_school_and_practice_is_explained_in_both_languages()
    {
        try
        {
            foreach (string language in Texts.Languages)
            {
                Texts.Language = language;
                foreach (int t in Schools)
                {
                    string text = Texts.About(C, t); Assert.DoesNotContain("about.", text); Assert.DoesNotContain("{", text);
                    if (C.Techs[t].Effect != Effect.Harvest) Assert.Contains(C.Techs[t].Percent.ToString(System.Globalization.CultureInfo.InvariantCulture), text);
                }
                foreach (var p in Enum.GetValues<Practice>().Where(p => p != Practice.None)) Assert.NotEqual("practice." + p, Texts.Get("practice." + p));
            }
        }
        finally { Texts.Language = "en"; }
    }
}
