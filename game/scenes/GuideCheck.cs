using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Plays the beginning of a game with the mouse alone and presses only what the light of the guide surrounds.</summary>
public partial class Main
{
    private async Task Guided()
    {
        SetGuide(true); await FollowLight(new Setup(15), new Vector2I(1600, 900), "es", ["research", "govern", "claim", "colonize", "banner", "expand"], 70); if (_bad > 0) return;

        // It can be put off, hidden, remembered and brought back
        _host.Speed = 0; await Frames(10); _host.Alerts.Clear(); _alert.Visible = false; CloseFind(false); _later.Clear(); WriteTexts(); await Frames(5);
        for (int i = 0; i < 12 && _hint is { Ask: Ask.Order or Ask.Hand }; i++) { string id = _hint.Id; await Push(_adviceButtons, Texts.Get("guide.later")); Expect(_hint?.Id != id, $"\"{id}\" can wait"); }
        await Push(_adviceButtons, Texts.Get("guide.hide")); Expect(!_guide && !_advice.Visible && _status.Visible, "the guide can be hidden, and says where it waits"); await Frames(30); Expect(!_beacon.Lit, "and its light goes out");
        _guide = true; ReadSettings(); Expect(!_guide, "this is remembered"); await Push(_tabs, Texts.Get("tab.Help")); await Push(_page, Texts.Get("guide.on")); Expect(_guide && _advice.Visible && _hint is not null, "and Help brings it back"); await Picture("help");
        await Press(Key.Escape); if (_map.Inside < 0 && !_shade.Visible) await Press(Key.Escape); Expect(_shade.Visible && !_advice.Visible, "it is silent behind the menu"); await Push(_menu, Texts.Get("back")); await Frames(4); Expect(_advice.Visible, "and speaks again afterwards");

        SetGuide(false);
    }

    private async Task GuidedElsewhere()
    {
        SetGuide(true); await FollowLight(new Setup(7), new Vector2I(1024, 600), "en", ["research", "govern", "claim"], 25); await FollowLight(new Setup(4, 60, 4, 3), new Vector2I(2560, 1440), "en", ["research", "govern", "claim"], 25); GetWindow().Size = new Vector2I(1600, 900); Texts.Language = "es"; SetGuide(false);
    }

    private async Task Wait(double seconds) { ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); while (Time.GetTicksMsec() < end) await Frames(1); }

    private async Task FollowLight(Setup setup, Vector2I size, string language, string[] lessons, double seconds)
    {
        GetWindow().Size = size; Texts.Language = language; string name = $"{size.X}-{language}"; await Frames(4); StartGame(setup, true); await Until(() => Now.Human == 0 && Now.Seed == setup.Seed && Now.Day == 0 && _hint is not null, $"{name}: the guide speaks at once"); await Until(() => _map.Inside == Now.Me!.Capital && _map.Painter.Idle, "at home"); await Frames(10); await Picture($"{name}-0");
        var pressed = new Dictionary<string, int>(); var drawn = new HashSet<string>(); int astray = 0; ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000); bool Done() => lessons.All(l => Guide.Learnt(Now, C, l));
        while (!Done() && Time.GetTicksMsec() < end)
        {
            if (_alert.Visible) { await Click(_alertButtons.GetChildren().OfType<Button>().First(b => !b.Disabled).GetGlobalRect().GetCenter()); await Frames(3); continue; }
            if (_find.Visible) { var b = All<Button>(_findPage).First(x => x.IsVisibleInTree() && !x.Disabled); await Click(b.GetGlobalRect().GetCenter()); await Frames(4); if (_find.Visible && _findDone is null && _regionDone is null && FindAt(_findAt) is null) CloseFind(true); continue; }
            if (_hint is null || !_beacon.Lit) { if (_host.Speed is > 0 and < 3) _host.Speed = 3; await Frames(1); continue; }
            if (_host.Speed > 1) _host.Speed = 1; var h = _hint; await Frames(6); for (int i = 0; i < 200 && _advice.Position != GuidePlace; i++) await Frames(1); if (_hint != h && (_hint?.Id != h.Id || _hint.Order != h.Order) || !_beacon.Lit || _alert.Visible || _find.Visible) continue;
            var card = _advice.GetGlobalRect(); var at = _beacon.Target.GetCenter(); if (!GetViewportRect().Grow(1).Encloses(card) || !_map.GetGlobalRect().Grow(1).Encloses(card)) Expect(false, $"{name} {h.Id}: the card {card} leaves the map {_map.GetGlobalRect()}");
            if (card.HasPoint(at)) { Expect(false, $"{name} {h.Id}: the card lies over what it means"); return; }
            if (drawn.Add(h.Id + _tab + (_map.Selected == PlaceOf(h)))) { await Frames(40); await Picture($"{name}-{drawn.Count}-{h.Id}"); if (_hint?.Id != h.Id || !_beacon.Lit || _alert.Visible || _find.Visible) continue; at = _beacon.Target.GetCenter(); }
            var tab = _tab; int place = _map.Selected, tech = _tech, inside = _map.Inside, speed = _host.Speed; await Click(at); await Frames(8); pressed[h.Id] = pressed.GetValueOrDefault(h.Id) + 1;
            if (_hint is not null && _hint.Id == h.Id && _hint.Order == h.Order && tab == _tab && place == _map.Selected && tech == _tech && inside == _map.Inside && speed == _host.Speed && !_find.Visible && !_alert.Visible) { await Wait(.4); if (_hint?.Id == h.Id && _hint.Order == h.Order && ++astray > 3) { Expect(false, $"{name}: pressing the light for \"{h.Id}\" at {at} on {_tab} does nothing"); await Picture($"{name}-astray"); return; } } else astray = 0;
        }
        Expect(Done(), $"{name}: the light alone teaches {string.Join(", ", lessons.Where(l => Guide.Learnt(Now, C, l)))} by day {Now.Day}, with {pressed.Values.Sum()} presses ({string.Join(" ", pressed.Select(x => x.Key + ":" + x.Value))})"); await Frames(20); await Picture($"{name}-end");
    }
}
