using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Rivals with a character: the first meeting, what they say, and the frame of each species.</summary>
public partial class Main
{
    private async Task Tempered()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text.Contains(text)); var size = GetWindow().Size;
        if (!_started) for (int s = 0; s < C.Species.Length; s++) { _menu.Pick(s); await Frames(50); Expect(Skin.Species == s, $"the frame is that of {C.Species[s].Id}"); await Picture("menu-" + C.Species[s].Id); }
        _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); Expect(Now.Me!.Temper == Temper.None && Now.Empires.Skip(1).Select(e => e.Temper).Distinct().Count() == Now.Empires.Length - 1, "every rival has a character of its own, and the player none"); await Picture("start");
        _host.Delegate(Duties.All, true); _host.Speed = 4; await Until(() => { _alert.Visible = false; if (_find.Visible) CloseFind(false); _host.Alerts.Clear(); return Now.Empires.Skip(1).Any(e => e.Met); }, "somebody is met", 60); _host.Speed = 0; await Frames(5); int them = Now.Empires.Skip(1).First(e => e.Met).Id;
        _host.AutoPause = true; await Stage(w => { foreach (var e in w.Empires) Array.Clear(e.Met); w.Empires[0].Met[them] = false; }); _host.Alerts.Clear(); _host.Speed = 1; await Until(() => _find.Visible && _meeting >= 0, "the game stops when two empires meet", 20); Expect(_host.Speed == 0, "and waits");
        int seen = _meeting; foreach (var t in Enum.GetValues<Temper>().Skip(1))
        {
            await Stage(w => w.Empires[seen].Temper = (int)t); OpenMeeting(seen, Now.Me!.Capital); await Frames(40); Expect(Reads(_findPage, TemperTexts.Name(t)) && Reads(_findPage, Texts.Get($"temper.{t}.text")), $"{t} introduce themselves"); if (t is Temper.Hunter or Temper.Schemer) await Picture("meet-" + t);
        }
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(10); Expect(GetViewportRect().Grow(1).Encloses(_find.GetGlobalRect()), $"the meeting fits {s.X} in {language}: {_find.GetGlobalRect().Size}"); await Picture($"meet-{s.X}-{language}");
        }
        GetWindow().Size = size; Texts.Language = "es"; await Frames(6); _host.Delegate(Duties.Diplomacy, false); await Until(() => !Has(Duties.Diplomacy), "we speak for ourselves"); WriteTexts(); await Frames(3); await Push(_findPage, Texts.Get("met.talk")); await Frames(30); Expect(_deal == seen && _meeting < 0, "one press goes to the scales"); CloseFind(false);
        foreach (var kind in new[] { EventKind.WarDeclared, EventKind.PactEnded }) { ShowAlert(new(Now.Day, kind, seen, 0)); await Frames(30); Expect(_alertText.Text.StartsWith('«') && _alertText.Text.Contains(Texts.Get("al." + kind, Texts.Empire(Now, seen), Now.Me!.Rule.Truce / SimHost.Year)), $"they speak: {kind}"); await Picture("says-" + kind); _alert.Visible = false; }
        SetTab(Tab.Empires); WriteTexts(); await Frames(60); Expect(Reads(_page, Texts.Get("temper.is", TemperTexts.Name(Now.Empires[seen].Temper))), "the page of the empires tells what they are like"); await Picture("empires");
        foreach (var t in Enum.GetValues<Tab>()) { SetTab(t); WriteTexts(); await Frames(45); await Picture("tab-" + t); }
    }
}
