using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The four ways to rule on the screen: the choice at the start, the page, the change, and the seat over the capital.</summary>
public partial class Main
{
    private async Task Ruled()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text); var size = GetWindow().Size; var sizes = new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) };
        bool Fits(Control page) => All<Control>(page).Where(c => c.IsVisibleInTree()).All(c => c.GetGlobalRect().End.X <= GetViewportRect().End.X + 1);

        // The menu offers all four, each with its seat, and says what the chosen one does
        Expect(_shade.Visible, "the menu is open");
        foreach (var s in sizes) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; _menu.Refresh(); await Frames(8); var take = All<Button>(_menu).Where(b => b.IsVisibleInTree() && b.Text == Texts.Get("state.take")).ToArray(); Expect(take.Length == 4, $"four ways to rule at {s.X} in {language}");
            for (int i = 0; i < 4; i++) { await Push(_menu, Texts.Get("state.take"), i); await Frames(2); Expect(Reads(_menu, StateTexts.Rule(C, (State)i)) && Reads(_menu, StateTexts.Also(C, (State)i)), $"{(State)i} is explained in {language}"); }
            Expect(Fits(_menu), "nothing leaves the menu"); if (All<ScrollContainer>(_menu).FirstOrDefault() is { } roll) { roll.EnsureControlVisible(take[0]); await Frames(2); roll.ScrollVertical += 90; } await Frames(40); await Picture($"menu-{s.X}-{language}");
        }
        GetWindow().Size = size; await Push(_menu, Texts.Get("state.take"), 3); All<LineEdit>(_menu).First().Text = "15"; await Push(_menu, Texts.Get("start")); await Until(() => Now.Human == 0 && Now.Day < 60 && !_shade.Visible, "a game begins"); Expect(Now.Me!.Rule.State == State.Watch, "ruled as it was chosen"); _host.AutoPause = false; _host.Speed = 0;

        // The seat stands over the capital, in each state
        await Until(() => _map.Painter.Idle, "it is painted"); int home = Now.Me!.Systems > 0 ? Array.FindIndex(Now.Systems, x => x.Owner == 0) : 0;
        for (int i = 0; i < 4; i++)
        {
            int to = i; await Stage(w => { w.Empires[0].State = to; w.Empires[0].Settled = 0; }); await Frames(6); Choose(home); _map.Enter(home); await Until(() => _map.Painter.Idle, "painted"); await Frames(120);
            Expect(_map.Near.Schools.Count(x => x.Id.Contains("_seat")) == 1 && _map.Near.Schools.Any(x => x.Id == States.Model((State)to)), $"the seat of {(State)to} stands over the capital"); await Picture($"seat-{(State)to}"); _map.Follow(_map.Near.Main(Now)!.Planet); await Frames(100); await Picture($"close-{(State)to}");
        }

        // The page: every state at every size, in both languages
        for (int i = 0; i < 4; i++)
        {
            int to = i; await Stage(w => { w.Day = Math.Max(w.Day, 4000); w.Empires[0].State = to; w.Empires[0].Settled = 0; w.Empires[0].Stock[0] = 2_345_000; w.Empires[0].Stock[1] = 1_200_000; }); SetTab(Tab.Advisors); _reform = false;
            foreach (var s in sizes) foreach (string language in Texts.Languages)
            {
                GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); _scroll.ScrollVertical = 0; await Frames(6); Expect(Reads(_page, StateTexts.Name((State)to)) && Reads(_page, StateTexts.Rule(C, (State)to)) && Reads(_page, StateTexts.Now(C, Now.Me!)), $"the page of {(State)to} at {s.X} in {language}"); Expect(Fits(_page), "and it fits"); if (s.X != 1600 || to == 2) { await Frames(20); await Picture($"page-{(State)to}-{s.X}-{language}"); }
            }
        }
        GetWindow().Size = size; await Frames(6);

        // A Watch without a war gets restless, and a button over the map says so
        Expect(Now.Me!.Rule.Peace == 0 == _warnings.GetChildren().OfType<Button>().Any(b => b.Text == Texts.Get("warn.restless")), "the warning follows the peace"); await Stage(w => { w.Day = 9000; foreach (var e in w.Empires) e.Settled = 0; }); WriteTexts(); await Frames(4); Expect(Now.Me!.Rule.Peace == 0 && _warnings.GetChildren().OfType<Button>().Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("warn.restless")), "a restless Watch is a warning");

        // A change asks twice, costs what it says, and ends
        await Push(_page, Texts.Get("state.change")); await Frames(4); Expect(All<Button>(_page).Count(b => b.IsVisibleInTree() && b.Text == Texts.Get("state.take")) == 3, "three others to choose from"); await Push(_page, Texts.Get("state.take"), 1); await Frames(4); Expect(Now.Me!.Rule.State == State.Watch, "one press changes nothing");
        foreach (var s in sizes) foreach (string language in Texts.Languages) { GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(4); var sure = All<Button>(_page).First(b => b.IsVisibleInTree() && b.Text == Texts.Get("state.sure")); _scroll.EnsureControlVisible(sure); await Frames(30); Expect(Fits(_page), $"the price fits {s.X} in {language}"); await Picture($"price-{s.X}-{language}"); }
        GetWindow().Size = size; await Frames(4); await Push(_page, Texts.Get("state.sure")); await Until(() => Now.Me!.Rule.State == State.Round, "the second press does"); await Frames(4); WriteTexts(); _scroll.ScrollVertical = 0; Expect(Now.Me!.Rule.Change > 0 && Reads(_page, StateTexts.Now(C, Now.Me!)) && !All<Button>(_page).Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("state.change")), "everything is being arranged, and it cannot be changed again");
        Expect(Now.News.Any(n => n.Kind == EventKind.Reformed && n.Empire == 0) || Now.Day == 9000, "it is news"); Choose(home); _map.Enter(home); await ToSignal(GetTree().CreateTimer(2.6), SceneTreeTimer.SignalName.Timeout); Expect(_map.Near.Schools.Any(x => x.Id == "round_seat~"), "the seat is only light while it changes"); await Picture("changing"); _map.Follow(_map.Near.Main(Now)!.Planet); await Frames(100); await Picture("changing-close");
        await Stage(w => w.Day = w.Empires[0].Settled - 2); _host.Speed = 1; await Until(() => { _alert.Visible = false; if (_find.Visible) CloseFind(false); if (_host.Speed == 0) _host.Speed = 1; return Now.Me!.Rule.Change == 0; }, "it ends"); _host.Speed = 0; await Frames(20); Expect(_map.Near.Schools.Any(x => x.Id == "round_seat"), "and the seat is built");

        // A Round begins no war, and the page of the others says how each is ruled
        _host.Delegate(Duties.All, true); await Until(() => Now.Duties == Duties.All, "the rest is handed over"); if (_find.Visible) CloseFind(false); _host.Speed = 0; SetTab(Tab.Empires); WriteTexts(); await Frames(90); Expect(v0(), "a Round is told why it cannot begin a war"); await Picture("empires"); bool v0() => Why(new(CommandKind.DeclareWar, 0, 1), Refusal.NotAllowed) == Texts.Get("no.round");
        Expect(Now.Empires.Where(e => e.Alive && e.Id != 0 && All<Label>(_page).Any(l => l.IsVisibleInTree() && l.Text.Contains(Texts.Empire(Now, e.Id)))).All(e => Reads(_page, Texts.Get("state.ruled", StateTexts.Name(e.Rule.State)))), "every rival shows how it is ruled");
    }
}
