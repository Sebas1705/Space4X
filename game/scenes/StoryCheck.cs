using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Stories that last: a chapter, what it remembers, what only some can answer, and the page where they can be read again.</summary>
public partial class Main
{
    private async Task Tales()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text.Contains(text)); var size = GetWindow().Size; int Def(string id) => Array.FindIndex(C.Finds, f => f.Id == id);
        int Reply(string id, string answer) => Array.FindIndex(C.Finds[Def(id)].Choices, c => c.Id == answer) * 2;
        _host.AutoPause = false; StartGame(new Setup(21), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); int home = Now.Me!.Capital; _host.Speed = 0; _host.Delegate(Duties.All, false);
        Expect(!Now.Me.Tales.Any(), "no story has begun"); SetTab(Tab.News); WriteTexts(); await Frames(5); Expect(Reads(_page, Texts.Get("stories.none")), "and the page says how they begin");
        async Task Open(string id, params int[] past) { if (_find.Visible) CloseFind(false); await Stage(w => { var e = w.Empires[0]; e.Stock[(int)Space4X.Sim.Res.Ore] = 900_000; e.Finds.Clear(); e.Tales.Clear(); e.Tales.Add(new Tale { Story = C.Finds[Def(id)].Story, Next = Def(id), Due = w.Day, System = home, Other = 1, Past = [.. past] }); e.Finds.Add(new Find { System = home, Def = Def(id), Open = true, Until = w.Day + 300 }); }); await Until(() => FindAt(home)?.Def == Def(id), "the chapter is here"); OpenFind(home); await Settle(.8); }
        await Open("sleeper.cradle"); Expect(_find.Visible && Reads(_findPage, StoryTexts.Say(Now, Now.Me, Def("sleeper.cradle"), ".text")), "the first chapter is told"); await Picture("cradle");
        await Push(_findPage, Texts.Get("find.sleeper.cradle.wake")); await Until(() => _findDone is not null, "it is answered"); await Frames(50); Expect(Reads(_findPage, Texts.Get("story.years")), "years will pass"); await Picture("cradle-done"); await Push(_findPage, Texts.Get("ok"));
        await Open("sleeper.fleet"); Expect(!All<Button>(_findPage).Any(b => b.IsVisibleInTree() && b.Text.Contains(Texts.Get("find.sleeper.fleet.nemi"))), "an answer that needs a past is not shown without it");
        int[] past = [Def("sleeper.cradle"), Reply("sleeper.cradle", "wake"), 40 * 360, Def("sleeper.school"), Reply("sleeper.school", "pilot"), 48 * 360, Def("sleeper.order"), Reply("sleeper.order", "back"), 59 * 360]; await Open("sleeper.fleet", past);
        Expect(Reads(_findPage, Texts.Get("story.because", 60, Texts.Get("find.sleeper.order.back"))), "with it, the card says why it is there"); Expect(StoryTexts.Recall(Now, Now.Me!, Def("sleeper.fleet")) is { } r && Reads(_findPage, r), "and remembers"); await Picture("fleet");
        CloseFind(false); SetTab(Tab.News); WriteTexts(); await Frames(40); Expect(Reads(_page, Texts.Get("story.sleeper")), "the page of the news has the story"); await Push(_page, Texts.Get("stories.read")); await Frames(30); Expect(Reads(_page, Texts.Get("find.sleeper.order.back.good")), "and all of it can be read again"); await Picture("page"); await Push(_page, Texts.Get("stories.close"));
        foreach (string look in C.Stories.Select(s => s.Look).Concat(C.Stories.SelectMany(s => s.Chapters).Select(c => c.Look)).Where(l => l.Length > 0).Distinct().Order())
        {
            int d = Array.FindIndex(C.Finds, f => f.Story >= 0 && f.Look == look); await Open(C.Finds[d].Id); await Picture("look-" + look); if (look is not ("rift" or "relic" or "wreck" or "probe" or "crystal")) { CloseFind(false); VisitFind(home); await Settle(2.5); await Picture("space-" + look); await Outside(); }
        }
        // The longest card: every chapter with everything that it can remember and every answer.
        await Stage(w =>
        {
            var e = w.Empires[0]; e.Finds.Clear(); e.Tales.Clear(); for (int n = 0; n < C.Stories.Length; n++)
            {
                var t = new Tale { Story = n, Next = -1, System = home, Other = 1 }; e.Tales.Add(t); // it did everything that can be done
                for (int c = 0; c < C.Stories[n].Chapters.Length; c++) for (int a = 0; a < C.Finds[C.Stories[n].First + c].Choices.Length; a++) t.Past.AddRange([C.Stories[n].First + c, a * 2, (30 + c * 12) * 360]);
            }
        });
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1280, 720), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); float tall = 0; int worst = 0; _sample = new FindView(home, C.Stories[0].First, true, 300); OpenFind(home); await Frames(12); _sample = null; CloseFind(false);
            for (int d = C.Stories[0].First; d < C.Finds.Length; d++)
            {
                _sample = new FindView(home, d, true, 300); OpenFind(home); await Frames(3); var box = _find.GetGlobalRect(); if (box.Size.Y > tall) (tall, worst) = (box.Size.Y, d); if (!GetViewportRect().Grow(1).Encloses(box)) Expect(false, $"{C.Finds[d].Id} does not fit {s.X} in {language}: {box}"); _sample = null; CloseFind(false);
            }
            _sample = new FindView(home, worst, true, 300); OpenFind(home); await Settle(1); await Picture($"longest-{s.X}-{language}"); _sample = null; CloseFind(false); Expect(true, $"every chapter fits {s.X} in {language}; the longest is {C.Finds[worst].Id}, {tall:0} high");
        }
        GetWindow().Size = size; Texts.Language = "es"; await Frames(6);
    }
}
