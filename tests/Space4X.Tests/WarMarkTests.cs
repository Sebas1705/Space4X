using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Xunit;

namespace Space4X.Tests;

/// <summary>What a war is for, how it is signed and what it leaves behind.</summary>
public class WarMarkTests
{
    private static RulesDef R => Env.Content.Rules;
    private static AimDef Def(Aim a) => Env.Content.Aims[(int)a];

    /// <summary>Two empires with some systems of the second one in a row, the first of them next to the first empire.</summary>
    private static (World W, int[] Its) Border(int systems = 6)
    {
        var w = Env.New(1, 60, 3); int mine = w.CapitalSystem(0); var its = new List<int>(); var open = new Queue<int>([mine]);
        while (its.Count < systems && open.TryDequeue(out int s)) foreach (int v in w.Systems[s].Lanes) if (w.Systems[v].Owner < 0 && !its.Contains(v) && w.DwellerAt(v) < 0) { its.Add(v); open.Enqueue(v); if (its.Count == systems) break; }
        Assert.Equal(systems, its.Count); foreach (int s in its) w.Systems[s].Owner = 1; w.Fleets.Clear(); return (w, [.. its]);
    }

    private static void Declare(World w, int a, int b, Aim aim, int first = -1) => Assert.Equal(Refusal.None, w.Submit(new(CommandKind.DeclareWar, a, b, (int)aim, first + 1)));

    private static void Take(World w, int by, int s)
    {
        var f = w.AddFleet(by, s, R.CommandWidth, 0, 0); w.Systems[s].SiegeBy = by; w.Systems[s].Siege = w.SiegeNeeded(s) - 1;
        w.Step(); Assert.Equal(by, w.Systems[s].Owner); w.Fleets.Remove(f);
    }

    /// <summary>Whether a fleet that waits there can take it.</summary>
    private static bool Falls(World w, int by, int s)
    {
        var f = w.AddFleet(by, s, R.CommandWidth, 0, 0); for (int d = 0; d < 400 && w.Systems[s].Owner != by; d++) { f.Supply = R.SupplyDays; w.Step(); }
        w.Fleets.Remove(f); return w.Systems[s].Owner == by;
    }

    [Fact] public void A_war_for_the_border_names_systems_that_can_be_reached_and_never_the_capital()
    {
        var (w, its) = Border(); var named = w.Named(0, 1); Assert.Equal(Def(Aim.Border).Systems, named.Count); Assert.All(named, s => Assert.Contains(s, its));
        Assert.Contains(w.Systems[named[0]].Lanes, v => w.Systems[v].Owner == 0); Assert.Empty(w.Named(0, 1, w.CapitalSystem(1))); Assert.Empty(w.Named(0, 1, w.CapitalSystem(0)));
        Assert.Equal(its[^1], w.Named(0, 1, its[^1])[0]);
    }

    [Fact] public void What_cannot_be_asked_is_refused_and_changes_nothing()
    {
        var w = Env.New(); ulong before = w.Checksum(); Refusal Ask(int aim, int first) => w.Submit(new(CommandKind.DeclareWar, 0, 1, aim, first));
        Assert.Equal(Refusal.OutOfReach, Ask(0, 0)); Assert.Equal(Refusal.BadTarget, Ask(-1, 0)); Assert.Equal(Refusal.BadTarget, Ask(3, 0)); Assert.Equal(Refusal.BadTarget, Ask(0, w.Systems.Count + 1)); Assert.Equal(Refusal.BadTarget, Ask(1, -1));
        Assert.Equal(before, w.Checksum());
    }

    [Fact] public void A_war_for_the_border_ends_when_the_named_systems_are_taken()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); var g = w.GoalOf(0, 1)!; var named = g.Systems.ToArray();
        for (int i = 0; i < named.Length; i++) { Assert.True(w.AtWar(0, 1)); Assert.Equal(i, w.GoalHas(g, 0)); Take(w, 0, named[i]); }
        Assert.False(w.AtWar(0, 1)); Assert.Null(w.GoalOf(0, 1)); var t = w.TreatyOf(1, 0)!; Assert.Equal((0, 1, (int)Aim.Border), (t.Winner, t.Loser, t.Aim)); Assert.Equal(named.Order(), t.Systems.Order());
        Assert.All(named, s => Assert.True(w.SignedAway(s, 1))); Assert.Contains(w.Events, e => e.Kind == EventKind.TreatySigned && e.Empire == 0 && e.A == 1); Assert.Empty(w.Problems());
    }

    [Fact] public void What_was_named_and_not_taken_is_handed_over_when_the_other_can_lose_no_more()
    {
        var (w, its) = Border(9); Declare(w, 0, 1, Aim.Border); var named = w.GoalOf(0, 1)!.Systems.ToArray(); int limit = w.WarLimit(1, 0); Assert.Equal(4, limit);
        foreach (int s in its.Except(named).Take(limit)) Take(w, 0, s);
        Assert.False(w.AtWar(0, 1)); Assert.All(named, s => Assert.Equal(0, w.Systems[s].Owner)); Assert.All(named, s => Assert.Equal(0, w.Systems[s].Scar)); Assert.Empty(w.Problems());
    }

    [Fact] public void What_was_signed_away_is_only_taken_back_by_saying_so()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); var named = w.GoalOf(0, 1)!.Systems.ToArray(); foreach (int s in named) Take(w, 0, s);
        w.Steps(w.Truce(1)); int lost = named[0]; Declare(w, 1, 0, Aim.Silence); Assert.False(w.MayBesiege(lost, 1)); Assert.False(Falls(w, 1, lost));
        while (w.AtWar(0, 1)) w.Step(); w.Steps(w.Truce(1)); Declare(w, 1, 0, Aim.Border, lost); Assert.Contains(lost, w.GoalOf(1, 0)!.Systems); Assert.True(w.MayBesiege(lost, 1)); Assert.True(Falls(w, 1, lost));
    }

    [Fact] public void After_enough_years_nobody_remembers_the_signature()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); int s = w.GoalOf(0, 1)!.Systems[0]; foreach (int n in w.GoalOf(0, 1)!.Systems.ToArray()) Take(w, 0, n);
        w.Day = w.Systems[s].Signed + R.SignedDays - 1; Assert.True(w.SignedAway(s, 1)); w.Day++; Assert.False(w.SignedAway(s, 1)); Assert.True(w.MayBesiege(s, 1));
    }

    [Fact] public void Who_wears_the_crown_or_builds_there_is_not_protected_by_a_signature()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); int s = w.GoalOf(0, 1)!.Systems[0]; foreach (int n in w.GoalOf(0, 1)!.Systems.ToArray()) Take(w, 0, n);
        Assert.False(w.MayBesiege(s, 1)); w.Empires[0].Work.At = s; Assert.True(w.MayBesiege(s, 1)); w.Empires[0].Work.At = -1; w.Empires[0].Work.Anchors.Add(s); Assert.True(w.MayBesiege(s, 1));
        w.Empires[0].Work.Anchors.Clear(); w.Empires[0].Reign = 1; Assert.True(w.MayBesiege(s, 1));
    }

    [Fact] public void Tribute_moves_a_part_of_the_income_until_it_ends()
    {
        var (w, its) = Border(); Declare(w, 0, 1, Aim.Tribute); var g = w.GoalOf(0, 1)!; int need = w.GoalNeeds(g, 0); Assert.Equal(2, need); for (int i = 0; i < need; i++) Take(w, 0, its[i]);
        Assert.False(w.AtWar(0, 1)); Assert.Equal(Def(Aim.Tribute).Amount, w.TributeOf(1, 0)); Assert.Equal(0, w.TributeOf(0, 1));
        World Year(bool pays) { using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var x = SaveGame.Read(m, w.Content); if (!pays) x.Treaties.Clear(); foreach (var e in x.Empires) { Array.Fill(e.Stock, 200_000); Array.Fill(e.Income, 100_000); } x.Steps(R.DaysPerMonth); return x; }
        var with = Year(true); var without = Year(false); long gain = with.Empires[0].Stock[(int)Res.Ore] - without.Empires[0].Stock[(int)Res.Ore], loss = without.Empires[1].Stock[(int)Res.Ore] - with.Empires[1].Stock[(int)Res.Ore];
        int part = 1000 * Def(Aim.Tribute).Amount; Assert.InRange(gain, part, part * 102 / 100); Assert.InRange(loss, part, part * 102 / 100); // the rest is the interest of the Ledger
        w.Day = w.TreatyOf(0, 1)!.Until; Assert.Equal(0, w.TributeOf(1, 0));
    }

    [Fact] public void Silence_keeps_the_loser_from_beginning_wars_but_not_from_being_attacked()
    {
        var (w, its) = Border(); Declare(w, 0, 1, Aim.Silence); foreach (int s in its.Take(w.GoalNeeds(w.GoalOf(0, 1)!, 0))) Take(w, 0, s);
        Assert.False(w.AtWar(0, 1)); Assert.Equal(w.Day + Def(Aim.Silence).Days, w.SilentUntil(1)); Assert.Equal(0, w.SilentUntil(0));
        Assert.Equal(Refusal.NotAllowed, w.MayAttack(1, 2)); Assert.Equal(Refusal.None, w.MayAttack(2, 1)); Assert.Equal(Refusal.None, w.MayAttack(0, 2));
        w.Day = w.SilentUntil(1); Assert.Equal(Refusal.None, w.MayAttack(1, 2));
    }

    [Fact] public void Whoever_was_attacked_and_wins_gets_paid()
    {
        var (w, _) = Border(); var mine = Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Owner < 0 && w.DwellerAt(s) < 0).Take(4).ToArray(); foreach (int s in mine) w.Systems[s].Owner = 0;
        Declare(w, 0, 1, Aim.Silence); var g = w.GoalOf(1, 0)!; Assert.Equal((int)Aim.Tribute, g.Aim); foreach (int s in mine.Take(w.GoalNeeds(g, 1))) Take(w, 1, s);
        Assert.False(w.AtWar(0, 1)); var t = w.TreatyOf(0, 1)!; Assert.Equal((1, (int)Aim.Tribute), (t.Winner, t.Aim)); Assert.True(w.TributeOf(0, 1) > 0); Assert.Equal(0, w.SilentUntil(1));
    }

    [Fact] public void Giving_in_hands_over_what_was_asked_for_at_once()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); var named = w.GoalOf(0, 1)!.Systems.ToArray(); Assert.Equal(Refusal.BadTarget, w.Submit(new(CommandKind.OfferPeace, 1, 0, 2)));
        Assert.Equal(Refusal.None, w.Submit(new(CommandKind.OfferPeace, 1, 0, 1))); Assert.False(w.AtWar(0, 1)); Assert.All(named, s => Assert.Equal(0, w.Systems[s].Owner)); Assert.Equal(0, w.TreatyOf(0, 1)!.Winner); Assert.Empty(w.Problems());
        var (q, _) = Border(); q.War(0, 1); Assert.Equal(Refusal.BadTarget, q.Submit(new(CommandKind.OfferPeace, 1, 0, 1))); Assert.True(q.AtWar(0, 1));
    }

    [Fact] public void Stopping_somebody_who_is_about_to_win_breaks_no_word()
    {
        var (w, _) = Border(); w.Day = 10; Declare(w, 1, 0, Aim.Silence); w.Submit(new(CommandKind.OfferPeace, 0, 1, 1)); w.Empires[1].Reign = 1; int before = w.Regard(2, 0);
        Declare(w, 0, 1, Aim.Silence); Assert.Equal(before, w.Regard(2, 0)); Assert.DoesNotContain(w.Events, e => e.Kind == EventKind.TreatyBroken); Assert.Null(w.TreatyOf(0, 1));
    }

    [Fact] public void Peace_without_a_winner_signs_over_what_fell_and_nothing_else()
    {
        var (w, its) = Border(); w.War(0, 1); Take(w, 0, its[0]); foreach (int a in new[] { 0, 1 }) w.Submit(new(CommandKind.OfferPeace, a, 1 - a));
        var t = Assert.Single(w.Treaties); Assert.Equal((-1, -1), (t.Winner, t.Aim)); Assert.Equal([its[0]], t.Systems); Assert.True(w.SignedAway(its[0], 1)); Assert.False(w.SignedAway(its[1], 1));
        var (q, _) = Border(); q.War(0, 1); foreach (int a in new[] { 0, 1 }) q.Submit(new(CommandKind.OfferPeace, a, 1 - a)); Assert.False(q.AtWar(0, 1)); Assert.Empty(q.Treaties);
    }

    [Fact] public void Breaking_a_treaty_costs_the_regard_of_everybody()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Border); foreach (int s in w.GoalOf(0, 1)!.Systems.ToArray()) Take(w, 0, s); w.Steps(w.Truce(0)); Assert.NotNull(w.TreatyOf(0, 1));
        int before = w.Regard(2, 0); Declare(w, 0, 1, Aim.Silence); Assert.Equal(before - R.BreakRegard, w.Regard(2, 0)); Assert.Null(w.TreatyOf(0, 1)); Assert.Contains(w.Events, e => e.Kind == EventKind.TreatyBroken && e.Empire == 0 && e.A == 1);
        Assert.Equal(w.Day, w.Treaties[0].Broken); Assert.Equal(before - R.BreakRegard, w.Regard(2, 0));
    }

    [Fact] public void A_system_given_in_a_bargain_is_not_asked_back()
    {
        var (w, its) = Border(); w.Day = 3600; foreach (var e in w.Empires) Array.Fill(e.Met, true); int s = its[0]; var give = new Side(Ware.System, s); Assert.Equal(Refusal.None, w.CanGive(1, 0, give));
        w.Submit(new(CommandKind.OfferBargain, 1, 0, give.Packed, new Side(Ware.Nothing, 0).Packed)); w.Submit(new(CommandKind.AnswerBargain, 0, 1, 1)); Assert.Equal(0, w.Systems[s].Owner);
        Assert.Equal(Refusal.NotAllowed, w.CanGive(0, 1, give)); w.Day += R.SignedDays; Assert.NotEqual(Refusal.NotAllowed, w.CanGive(0, 1, give));
    }

    [Fact] public void Ruins_cost_output_and_heal_but_wrecks_stay()
    {
        var w = Env.New(); int home = w.CapitalSystem(0); var s = w.Systems[home]; s.Scar = 1000; s.Wrecks = 12; Assert.Equal(R.ScarCost, w.ScarCost(home));
        s.SiegeBy = 1; s.Siege = 1_000_000; w.Steps(R.DaysPerMonth); Assert.Equal(1000, s.Scar); s.Siege = 0; s.SiegeBy = -1; int months = (1000 + R.ScarFade - 1) / R.ScarFade; for (int m = 0; m < months; m++) w.Steps(R.DaysPerMonth);
        Assert.Equal(0, s.Scar); Assert.Equal(12, s.Wrecks);
    }

    [Fact] public void A_battle_leaves_as_many_wrecks_as_ships_were_lost()
    {
        var (w, its) = Border(); w.War(0, 1); int at = its[0]; w.AddFleet(0, at, 40, 0, 0); w.AddFleet(1, at, 40, 0, 0); int Ships() => w.Fleets.Sum(f => f.Ships.Sum());
        w.Steps(20); Assert.True(w.Systems[at].Wrecks > 0); Assert.Equal(80 - Ships(), w.Systems[at].Wrecks); Assert.True(w.Systems[at].Scar >= R.ScarBattle); Assert.InRange(w.Systems[at].WreckDay, 1, w.Day);
    }

    [Fact] public void Marks_survive_a_save_and_the_game_goes_on_the_same()
    {
        var w = Env.Played(60 * 360, 3, 80, 4); Assert.NotEmpty(w.Treaties); Assert.Contains(w.Systems, s => s.Wrecks > 0); using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var x = SaveGame.Read(m, w.Content);
        Assert.Equal(w.Checksum(), x.Checksum()); Assert.Equal(Game.Play(w, Game.Bots(w.Empires.Count), w.Day + 720).Checksum(), Game.Play(x, Game.Bots(x.Empires.Count), x.Day + 720).Checksum());
    }

    [Fact] public void Every_aim_is_reached_by_somebody_and_the_world_stays_sound()
    {
        var seen = new System.Collections.Concurrent.ConcurrentDictionary<int, bool>(); Parallel.For(1, 9, new ParallelOptions { MaxDegreeOfParallelism = 4 }, seed => { var w = Env.Played(100 * 360, (ulong)seed, 100, 4); Assert.Empty(w.Problems()); foreach (var t in w.Treaties) if (t.Winner >= 0) seen[t.Aim] = true; });
        Assert.Equal([0, 1, 2], seen.Keys.Order());
    }

    [Fact] public void A_bot_gives_in_when_it_cannot_win_and_not_before()
    {
        var (w, _) = Border(); Declare(w, 0, 1, Aim.Tribute); for (int i = 0; i < 12; i++) w.AddFleet(0, w.CapitalSystem(0), R.CommandWidth, 0, 0); var bot = new Bot(1, new Style());
        w.Empires[0].Since[1] = w.Empires[1].Since[0] = w.Day; for (int i = 0; i < 200; i++) { w.Day++; bot.Act(w); } Assert.True(w.AtWar(0, 1)); // it is too soon
        w.Empires[0].Since[1] = w.Empires[1].Since[0] = w.Day - 720; for (int i = 0; i < 200 && w.AtWar(0, 1); i++) { w.Day++; bot.Act(w); } Assert.False(w.AtWar(0, 1)); var t = w.TreatyOf(0, 1); Assert.NotNull(t); Assert.Equal((0, (int)Aim.Tribute), (t.Winner, t.Aim));
    }

    [Fact] public void Every_war_and_treaty_is_told_in_both_languages()
    {
        foreach (string language in Texts.Languages) foreach (var kind in new[] { EventKind.WarDeclared, EventKind.TreatySigned, EventKind.TreatyBroken })
            for (int aim = kind == EventKind.TreatySigned ? -1 : 0; aim < Env.Content.Aims.Length; aim++) { string key = WarTexts.Key(new(1, kind, 0, 1, aim))!; Assert.Contains(key, Texts.All.Keys); }
        string before = Texts.Language;
        try
        {
            Texts.Language = "es"; foreach (var aim in Enum.GetValues<Aim>()) foreach (bool won in new[] { true, false }) Assert.DoesNotContain("{", WarTexts.Terms(Env.Content, new(1, won, aim, 720, [])));
            Assert.NotEqual(WarTexts.Terms(Env.Content, new(1, true, Aim.Tribute, 1, [])), WarTexts.Terms(Env.Content, new(1, false, Aim.Tribute, 1, []))); string both = WarTexts.Names(1, [3, 4]); Assert.Contains(" y ", both); Assert.Contains(both.Split(" y ")[1], WarTexts.About(Env.Content, Aim.Border, 1, [3, 4]));
            Assert.Equal(1, WarTexts.Years(1)); Assert.Equal(1, WarTexts.Years(360)); Assert.Equal(2, WarTexts.Years(361));
        }
        finally { Texts.Language = before; }
    }
}
