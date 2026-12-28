using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Where a people comes from, on the screen: the choice at the start, the page, the thing over the capital and the story that nobody else lives.</summary>
public partial class Main
{
    private async Task Remembered()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text); var size = GetWindow().Size; var sizes = new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) };
        bool Fits(Control page) => All<Control>(page).Where(c => c.IsVisibleInTree()).All(c => c.GetGlobalRect().End.X <= GetViewportRect().End.X + 1); int kinds = C.Pasts.Length; if (!_shade.Visible) { _host.Speed = 0; await Outside(); await Press(Key.Escape); await Frames(4); }

        // The menu offers all five, and says what the chosen one does and which story it brings
        foreach (var s in sizes) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; _menu.Refresh(); await Frames(8); var take = All<Button>(_menu).Where(b => b.IsVisibleInTree() && b.Text == Texts.Get("past.take")).ToArray(); Expect(take.Length == kinds, $"{kinds} pasts at {s.X} in {language}, there are {take.Length}");
            for (int i = 0; i < kinds; i++) { await Push(_menu, Texts.Get("past.take"), i); await Frames(2); Expect(Reads(_menu, PastTexts.Rule(C, (Past)i)) && Reads(_menu, PastTexts.Story(C, (Past)i)), $"{(Past)i} is explained in {language}"); }
            Expect(Fits(_menu), $"nothing leaves the menu at {s.X} in {language}"); if (All<ScrollContainer>(_menu).FirstOrDefault() is { } roll) { roll.EnsureControlVisible(take[0]); await Frames(2); roll.ScrollVertical += 90; } await Frames(40); await Picture($"menu-{s.X}-{language}");
        }
        GetWindow().Size = size;

        // Each one begins as it was chosen; what it brought stands over the capital, and its page says what it does today
        for (int i = 0; i < kinds; i++)
        {
            var past = (Past)i; if (!_shade.Visible) { _host.Speed = 0; await Outside(); await Press(Key.Escape); await Frames(4); } _host.AutoPause = false; await Push(_menu, Texts.Get("past.take"), i); All<LineEdit>(_menu).First().Text = "15"; await Push(_menu, Texts.Get("start")); await Until(() => Now.Human == 0 && Now.Day < 60 && !_shade.Visible && Now.Me!.Past.From == past, $"a game of {past} begins"); _host.Speed = 0;
            await Stage(w => { w.Day = 60 * 360; }); int home = Now.Me!.Capital; Choose(home); _map.Enter(home); await Until(() => _map.Painter.Idle, "painted"); await Frames(120); Expect(_map.Near.PastAt is { } old && old.Model == Pasts.Model(past), $"{past} has left something over the capital"); await Picture($"home-{past}");
            _map.Follow(_map.Near.Main(Now)!.Planet); await Frames(100); await Picture($"close-{past}"); SetTab(Tab.Advisors);
            foreach (var s in sizes) foreach (string language in Texts.Languages)
            {
                GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(6); Expect(Reads(_page, PastTexts.Name(past)) && Reads(_page, PastTexts.Rule(C, past)) && Reads(_page, PastTexts.Now(C, Now.Me!)), $"the page of {past} at {s.X} in {language}"); Expect(Fits(_page), $"the page of {past} fits at {s.X} in {language}");
                if (All<Label>(_page).FirstOrDefault(l => l.IsVisibleInTree() && l.Text == PastTexts.Now(C, Now.Me!)) is { } line) { _scroll.EnsureControlVisible(line); await Frames(3); } if (s.X != 2560) await Picture($"page-{past}-{s.X}-{language}");
            }
            GetWindow().Size = size; Texts.Language = "es"; WriteTexts();
            if (past == Past.Cradles) { int other = Now.Planets[Now.Me!.Past.Twin].System; Choose(other); _map.Enter(other); await Until(() => _map.Painter.Idle, "painted"); await Frames(60); Expect(_map.Near.PastAt is not null, "the other cradle has it too"); SetTab(Tab.System); WriteTexts(); await Frames(4); Expect(Reads(_page, Texts.Get("past.twin")), "its page says that it is a cradle"); await Picture("twin"); }
            if (past == Past.Ember)
            {
                int empty = -1; await Stage(w => { empty = Enumerable.Range(0, w.Systems.Count).First(x => w.Systems[x].Owner < 0 && w.Systems[x].Lanes.Exists(v => w.Systems[v].Owner == 0) && !w.Dwellers.Exists(d => d.System == x)); w.Systems[empty].Owner = 0; w.Empires[0].Surveyed[empty] = true; });
                Choose(empty); _map.Enter(empty); await Until(() => _map.Painter.Idle, "painted"); await Frames(60); SetTab(Tab.System); WriteTexts(); await Frames(4); Expect(_map.Near.PastAt is not null && Reads(_page, Texts.Get("past.echo", Texts.Fine(Now.Me!.Past.Echo))), "an empty system shows what is left and what it teaches"); await Picture("echo");
            }
            // Its story comes home by itself
            await Stage(w => { w.Empires[0].Finds.Clear(); w.Empires[0].Tales.Clear(); w.Day = C.Rules.PastYear * 360 + 1; }); _host.Speed = 1; int first = C.Stories[C.StoryOf[i]].First; await Until(() => { _alert.Visible = false; if (_find.Visible) CloseFind(false); if (_host.Speed == 0) _host.Speed = 1; return Now.Me!.Finds.Any(f => f.Def == first); }, $"the story of {past} begins"); _host.Speed = 0;
            _host.Alerts.Clear(); _alert.Visible = false; if (_find.Visible) CloseFind(false); await Until(() => FindAt(home)?.Def == first, "it is at home"); OpenFind(home); await Frames(60); Expect(_find.Visible && All<Label>(_find).Any(l => l.Text == StoryTexts.Say(Now, Now.Me!, first, ".text")), $"{past} tells its story"); await Picture($"story-{past}"); CloseFind(false);
        }

        // The others say where they come from, and a region that has just left has still everything to live
        await Stage(w => { w.Empires[1].Past = World.NoPast; for (int o = 1; o < w.Empires.Count; o++) w.Empires[0].Met[o] = w.Empires[o].Met[0] = true; }); SetTab(Tab.Empires); WriteTexts(); await Frames(60);
        Expect(Reads(_page, Texts.Get("past.of", PastTexts.Name(null))) && Reads(_page, PastTexts.About(null)), "a young people says that its past is still to be written"); Expect(Reads(_page, Texts.Get("past.of", PastTexts.Name(Now.Empires[2].Past.From))), "a rival says where it comes from"); await Picture("empires"); GetWindow().Size = size;
    }
}
