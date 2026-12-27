using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Side = Space4X.Sim.Side;

namespace Space4X.Game;

/// <summary>Bargains and the Moot on the screen: the scales, an offer from another, the hall on the map and near, a motion from the chair to its law.</summary>
public partial class Main
{
    private Task Dealt() => Tables(false);
    private Task Met() => Tables(true);
    private async Task Tables(bool moot)
    {
        var size = GetWindow().Size; var sizes = new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) };
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text);
        bool Inside(Control page) { var view = GetViewportRect(); return All<Control>(page).Where(c => c.IsVisibleInTree() && c is Label or Button or HSlider).All(c => c.GetGlobalRect().End.X <= page.GetGlobalRect().End.X + 1 && c.GetGlobalRect().Position.X >= page.GetGlobalRect().Position.X - 1) && page.GetGlobalRect().End.X <= view.End.X + 1 && page.GetGlobalRect().Position.Y >= -1 && page.GetGlobalRect().End.Y <= view.End.Y + 1; }
        Button Find(Node where, string text) => All<Button>(where).First(b => b.IsVisibleInTree() && (b.Text == text || b.Text == "" && b.TooltipText == text)); Showcase Scene() => All<Showcase>(_findPage).First(s => s.IsVisibleInTree());
        async Task Everywhere(string name, string what) { foreach (var s in sizes) foreach (string language in Texts.Languages) { GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(10); Expect(Inside(_find), $"{what} fits {s.X} in {language}"); await Frames(36); await Picture($"{name}-{s.X}-{language}"); } GetWindow().Size = size; Texts.Language = "en"; await Frames(4); WriteTexts(); await Frames(6); }

        Texts.Language = "en"; _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); _host.Delegate(Duties.All & ~Duties.Diplomacy, true); _host.Delegate(Duties.Diplomacy, false); await Until(() => (Now.Duties & Duties.Diplomacy) == 0, "we speak for ourselves"); _host.Speed = 0;
        void Rich(World w) { w.Day = Math.Max(w.Day, 4000); foreach (var e in w.Empires) { for (int r = 0; r < 3; r++) e.Stock[r] = r == 1 ? 500_000 : e == w.Empires[0] ? 1_000_000 : 400_000; for (int o = 0; o < w.Empires.Count; o++) { e.AtWar[o] = false; e.Since[o] = -9000; } e.Bargains.Clear(); e.Taught = 0; } w.Empires[0].Techs[0] = 3; w.Empires[1].Techs[0] = 1; w.Empires[0].Techs[1] = 0; w.Empires[1].Techs[1] = 3; w.Empires[1].Regard[0] = 20; }

        if (moot) { await Moots(); return; }

        // From the page of the empires to the scales
        await Stage(Rich); SetTab(Tab.Empires); WriteTexts(); await Frames(4); Expect(All<Button>(_page).Count(b => b.IsVisibleInTree() && b.Text == Texts.Get("deal")) == Now.Empires.Count(e => e.Alive) - 1 && Reads(_page, Texts.Get("regard")), "every empire says what it thinks of us, and can be talked to"); await Picture("page"); await Push(_page, Texts.Get("deal"));
        await Until(() => _find.Visible && _deal == 1 && _table is { With: 1 }, "the scales come out"); await Frames(20); Expect(Scene().Laid == ("", "") && Find(_findPage, Texts.Get("deal.send")).Disabled, "nothing lies on them yet"); await Everywhere("empty", "an empty table");
        await Push(_findPage, Texts.Get("res.0")); await Until(() => _table!.Give.Ware == Ware.Power, "power is put on one side"); await Push(_findPage, Texts.Get("kind.ware.Lesson"), 1); await Until(() => _table!.Ask.Ware == Ware.Lesson, "and a lesson is asked for"); await Frames(60);
        Expect(Scene().Laid.Left == "ware_power" && Scene().Laid.Right.StartsWith("ware_lesson"), "both lie on the scales"); Expect(Reads(_findPage, Texts.Get(DealTexts.Verdict(_table!))), "and it is told what the other thinks"); await Everywhere("little", "a poor offer"); Expect(Scene().Lean < 0 == _table!.Weigh < 100, "the scales lean the right way");
        await Push(_findPage, Texts.Get("deal.fair")); await Until(() => _table!.Give == _give && _give.N > 1 && _table.Weigh >= 100, "the fair price is enough"); await Until(() => Scene().Lean >= -.02f, "and the scales are even"); await Everywhere("fair", "a fair offer");
        var bar = All<HSlider>(_findPage).First(b => b.IsVisibleInTree()); int fair = _give.N; bar.Value = 5; await Until(() => _table!.Give == _give && _give.N < fair, "the slider changes how much"); await Frames(4); Expect(_table!.Weigh < 100, "and less is not enough"); await Push(_findPage, Texts.Get("deal.fair")); await Until(() => _table!.Give == _give && _give.N == fair, "back to fair");
        int knew = Now.Empires[0].Techs; await Push(_findPage, Texts.Get("deal.send")); await Until(() => _dealDone is { Kind: EventKind.BargainStruck }, "it is struck at once, while the game stands still"); await Frames(6); Expect(Now.Empires[0].Techs == knew + 1 && Reads(_findPage, Texts.Get("deal.done")), "and the lesson is learnt"); await Everywhere("struck", "what came of it"); await Push(_findPage, Texts.Get("ok")); await Frames(4); Expect(!_find.Visible, "and the card is put away");
        OpenDeal(1, true); await Until(() => _table is { Wait: > 0 }, "the same two cannot bargain again at once"); await Frames(6); Expect(Reads(_findPage, Texts.Get("deal.wait", _table!.Wait)), "and it is told"); await Picture("wait"); CloseFind(false);

        // Something that nobody would take is refused, and it can be tried again
        await Stage(Rich); OpenDeal(1, true, new(Ware.Power, 1), new(Ware.Lesson, 1)); await Until(() => _table is { Weigh: < 100 } t && t.Ask == _ask && t.No == Refusal.None, "a coin for a lesson"); await Frames(6); await Push(_findPage, Texts.Get("deal.send")); await Until(() => _dealDone is { Kind: EventKind.BargainRefused }, "is refused"); await Frames(40); Expect(Reads(_findPage, Texts.Get("deal.refused", Texts.Empire(Now, 1))), "and it is told"); await Picture("refused"); await Push(_findPage, Texts.Get("deal.again")); await Until(() => _dealDone is null && _table is not null, "and we can think again"); CloseFind(false);

        // In a war only peace is talked about
        await Stage(w => { Rich(w); Enemies(w, 1); }); OpenDeal(1, true, new(Ware.Power, 500), new(Ware.Peace)); await Until(() => _table is { } t && t.Ask == _ask, "peace can be bought"); await Frames(40); Expect(!_table!.Theirs.Any(s => s.Ware is Ware.Lesson or Ware.System or Ware.Vote or Ware.Pact) && _table.Theirs.Any(s => s.Ware == Ware.Peace), "and nothing else"); await Picture("war"); CloseFind(false);

        // An offer from another: a button over the map, a card, and the answer
        void Offered(World w) { Rich(w); w.Empires[1].Bargains.Add(new Bargain { To = 0, Give = new Side(Ware.Ore, 450).Packed, Ask = new Side(Ware.Power, 150).Packed, Until = w.Day + 200 }); }
        await Stage(Offered); WriteTexts(); await Frames(4); string call = Texts.Get("warn.deal", Texts.Empire(Now, 1)); Expect(_warnings.GetChildren().OfType<Button>().Any(b => b.IsVisibleInTree() && b.Text == call), "an offer waits over the map"); await Push(_warnings, call); await Frames(60); Expect(_deal == 1 && !_drafting && Reads(_findPage, Texts.Get("deal.advice.yes")), "it can be looked at"); await Everywhere("offer", "an offer");
        await Push(_findPage, Texts.Get("deal.other")); await Until(() => _drafting && _table is { } t && t.Give == new Side(Ware.Power, 150) && t.Ask == new Side(Ware.Ore, 450), "and answered with another"); CloseFind(false); OpenDeal(1); await Frames(6); long ore = Now.Me!.Stock[1]; await Push(_findPage, Texts.Get("deal.accept")); await Until(() => Now.Me!.Stock[1] > ore, "or taken"); await Frames(3); Expect(!_find.Visible && Now.Offers.Length == 0, "and it is gone");

        async Task Moots()
        {
        // The hall on the map and near, with its laws
        void Moot(World w, MootStage stage, int chair) { Rich(w); w.Day = 12000; var m = w.Moot; m.Stage = (int)stage; m.Since = w.Day; m.Chair = chair; m.Seat = Enumerable.Range(0, w.Systems.Count).First(s => w.Systems[s].Owner < 0); m.Laws.Clear(); m.Laws.Add(new Law { Motion = (int)Motion.OpenRoads, Until = w.Day + 3000 }); m.Laws.Add(new Law { Motion = (int)Motion.Sanction, Target = 2, Until = w.Day + 1500 }); foreach (var e in w.Empires) { e.Vote = 0; e.Pledged = false; } }
        await Stage(w => Moot(w, MootStage.Resting, 1)); _map.Leave(); await Until(() => _map.Inside < 0, "out to the map"); await Frames(60); Expect(All<GalaxyStage>(_map).First().HasAssembly, "the hall of the Moot stands on the map"); await Picture("map"); SetTab(Tab.Empires); WriteTexts(); await Frames(60); Expect(Reads(_page, Texts.Get("moot")) && Reads(_page, Texts.Get("moot.law", DealTexts.Motion(Now, 0, -1), 9)), "the page tells what is in force"); _scroll.ScrollVertical = 0; await Picture("page-moot");
        await Push(_page, Texts.Get("moot.see")); await Until(() => _map.Inside == Now.Moot.Seat && _map.Painter.Idle, "it can be visited"); await Frames(150); var there = All<SystemStage>(_map).First(); Expect(there.AssemblyAt is not null && there.AtAssembly == (2, Now.Empires.Count(e => e.Alive)), "with a ring for each law and a ship of each empire"); await Picture("hall"); _map.Leave(); await Until(() => _map.Inside < 0, "and left");

        // Our turn in the chair
        await Stage(w => { Moot(w, MootStage.Calling, 0); }); WriteTexts(); await Frames(4); await Push(_warnings, Texts.Get("warn.chair")); await Frames(60); Expect(_hall && Scene().Votes.Length == Now.Empires.Count(e => e.Alive), "everybody is in the hall"); await Everywhere("chair", "the choice of a motion"); await Push(_findPage, Texts.Get("motion.Sanction")); await Frames(4); Expect(All<Button>(_findPage).Count(b => b.IsVisibleInTree() && Now.Empires.Any(e => e.Id != 0 && b.Text == Texts.Get("moot.aim", Texts.Empire(Now, e.Id)))) == Now.Empires.Count(e => e.Alive) - 1, "a sanction needs a target"); await Everywhere("sanction", "the choice of a target");
        await Push(_findPage, Texts.Get("motion.DearShips")); await Push(_findPage, Texts.Get("moot.move")); await Until(() => Now.Moot is { Stage: MootStage.Voting, Motion: (int)Motion.DearShips }, "the motion is moved"); await Frames(60); Expect(Reads(_findPage, Texts.Get("moot.mine")), "our own vote is given"); await Everywhere("moved", "the vote on our motion");

        // Somebody else's motion: we vote, change our mind, and buy a vote
        await Stage(w => { Moot(w, MootStage.Voting, 1); w.Moot.Motion = (int)Motion.CommonChest; w.Moot.Target = -1; w.Empires[1].Vote = World.Yes; w.Empires[1].Pledged = true; w.Empires[2].Vote = World.No; }); WriteTexts(); await Frames(4); await Push(_warnings, Texts.Get("warn.vote", DealTexts.Motion(Now, (int)Motion.CommonChest, -1))); await Frames(60); await Everywhere("vote", "a vote"); int against = Now.Moot.Against;
        await Push(_findPage, Texts.Get("moot.no")); await Until(() => Now.Moot.Votes[0] == 2, "we vote no"); await Frames(6); Expect(Now.Moot.Against > against && Scene().Votes[0] == 2, "it counts, and is seen"); await Push(_findPage, Texts.Get("moot.yes")); await Until(() => Now.Moot.Votes[0] == 1, "and change our mind"); await Frames(4); _map.Leave(); CloseFind(false); await Frames(80); await Picture("map-vote"); OpenMoot(); await Frames(6);
        await Push(_findPage, Texts.Get("moot.ask")); await Until(() => _deal > 0 && _table is { Ask.Ware: Ware.Vote }, "a vote can be asked for"); int whose = _deal; Lay(new(Ware.Power, 1), _ask); await Until(() => _table is { Give.Ware: Ware.Power, Fair: > 0 }, "for a price"); await Frames(4); await Push(_findPage, Texts.Get("deal.fair")); await Until(() => _table!.Give == _give && _table.Weigh >= 100, "a fair one"); await Frames(60); await Picture("bribe"); await Push(_findPage, Texts.Get("deal.send")); await Until(() => Now.Moot.Pledged[whose] && Now.Moot.Votes[whose] == 1, "and it is given for good"); CloseFind(false);

        // It is decided, and told
        await Stage(w => { Moot(w, MootStage.Voting, 1); w.Moot.Laws.Clear(); w.Moot.Motion = (int)Motion.Sanction; w.Moot.Target = 0; w.Moot.Since = w.Day - w.Content.Rules.MootVote + 3; for (int i = 0; i < w.Empires.Count; i++) { w.Empires[i].Vote = i == 0 ? World.No : World.Yes; w.Empires[i].Pledged = i != 0; } }); if (_find.Visible) CloseFind(false); _host.AutoPause = true; _host.Speed = 1; await Until(() => _hallDone is { Kind: EventKind.MotionPassed } || Skip(), "it passes against us, and we are told"); _host.AutoPause = false; _host.Speed = 0; await Everywhere("passed", "the result"); Expect(Now.Moot.Laws.Any(l => l.Motion == (int)Motion.Sanction && l.Target == 0), "it is in force"); await Push(_findPage, Texts.Get("ok"));
        bool Skip() { _alert.Visible = false; if (_find.Visible && !_hall) CloseFind(false); if (_host.Speed == 0) _host.Speed = 1; return false; }

        // Whoever leaves diplomacy to others only looks
        await Stage(w => Moot(w, MootStage.Calling, 0)); _host.Delegate(Duties.Diplomacy, true); await Until(() => (Now.Duties & Duties.Diplomacy) != 0, "others speak for us"); SetTab(Tab.Empires); WriteTexts(); await Frames(4); Expect(Find(_page, Texts.Get("deal")).Disabled && !_warnings.GetChildren().OfType<Button>().Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("warn.chair")), "nothing asks for us then"); OpenMoot(); await Frames(6); Expect(!All<Button>(_findPage).Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("moot.move") && !b.Disabled), "and no motion can be moved"); CloseFind(false);
        }
    }
}
