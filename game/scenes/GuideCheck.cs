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
        SetGuide(true); await FollowLight(new Setup(7), new Vector2I(1024, 600), "en", ["research", "govern", "claim"], 25); await FollowLight(new Setup(4, 60, 4, 3), new Vector2I(2560, 1440), "en", ["research", "govern", "claim"], 25); await GuidedToThem(new Vector2I(1024, 600), "en"); await GuidedToThem(new Vector2I(1600, 900), "es"); GetWindow().Size = new Vector2I(1600, 900); Texts.Language = "es"; SetGuide(false);
    }

    /// <summary>The light leads to who lives in the galaxy: to their star, to their card and to the one button that the guide means.</summary>
    private async Task GuidedToThem(Vector2I size, string language)
    {
        GetWindow().Size = size; Texts.Language = language; string name = $"{size.X}-{language}"; _host.AutoPause = false; StartGame(new Setup(431), true); await Until(() => Now.Human == 0 && Now.Seed == 431 && Now.Day < 60, "a game with neighbours"); _host.Speed = 0; await Frames(10); int home = Now.Me!.Capital;
        int folk = Array.FindIndex(Now.Dwellers, d => DwellerTexts.Kind(d) == DwellerKind.Folk), old = Array.FindIndex(Now.Dwellers, d => DwellerTexts.Kind(d) == DwellerKind.Guardian);
        foreach (var (step, who, press) in new[] { ("teach", folk, "dw.Teach"), ("listen", old, "dw.Listen"), ("welcome", folk, "dw.Welcome") })
        {
            await Stage(w =>
            {
                var me = w.Empires[0]; for (int s = 0; s < w.Systems.Count; s++) me.Surveyed[s] = true; me.Finds.Clear(); me.Projects.Clear(); me.Stock[(int)Space4X.Sim.Res.Ore] = 900_000; w.Systems[w.Systems[w.Dwellers[who].System].Lanes[0]].Owner = 0;
                foreach (var d in w.Dwellers) if (w.Of(d).Kind == DwellerKind.Folk) { d.Friend = step == "teach" ? -1 : w.Dwellers.IndexOf(d) == folk && step == "welcome" ? 0 : 1; d.Trust[0] = step == "welcome" ? 90 : 0; d.Trust[1] = d.Friend == 1 ? 90 : 0; }
            });
            _host.Alerts.Clear(); CloseFind(false); _map.Leave(); _later.Clear(); await Until(() => Now.Dwellers.All(d => d.Known), "all are known"); WriteTexts(); await Frames(4);
            for (int i = 0; i < 30 && _hint is { } h && h.Id != step; i++) { _later[h.Id] = 999_999; WriteTexts(); await Frames(2); }
            Expect(!(_saying.Text + _why.Text).Contains('{'), $"{name} {step}: every gap of its text is filled"); Expect(_hint?.Id == step, $"{name}: the guide speaks of \"{step}\", {_hint?.Id}"); if (_hint?.Id != step) return; int whom = _hint.Order.A; await Until(() => _beacon.Lit, $"{name} {step}: a light goes on"); await Frames(40); await Picture($"{name}-{step}");
            for (int i = 0; i < 6 && !_find.Visible; i++) { for (int k = 0; k < 200 && _advice.Position != GuidePlace; k++) await Frames(1); await Until(() => _beacon.Lit || _find.Visible, $"{name} {step}: the light stays on"); if (_find.Visible) break; await Click(_beacon.Target.GetCenter()); await Frames(30); }
            Expect(_find.Visible && _dweller == whom, $"{name} {step}: the light alone leads to their card"); if (!_find.Visible) return; await Until(() => _findPage.Settled, "the card is there"); WriteTexts(); await Frames(6);
            var bright = Shown(_findPage).Where(b => b.Act is { On: true, Order: not null }).ToArray(); Expect(bright.Length == 1 && bright[0].Act!.Text == Texts.Get(press), $"{name} {step}: one button is bright"); await Picture($"{name}-{step}-card"); if (bright.Length != 1) return;
            await Click(bright[0].GetGlobalRect().GetCenter()); await Until(() => step == "welcome" ? Now.Systems[Now.Dwellers[whom].System].Owner == 0 : Now.Me!.Projects.Any(p => p.Kind == (step == "teach" ? ProjectKind.Teach : ProjectKind.Listen)), $"{name} {step}: and pressing it does it");
        }
        CloseFind(false); _later.Clear();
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
            if ((_saying.Text + _why.Text).Contains('{')) Expect(false, $"{name} {h.Id}: a gap of its text is empty"); if (card.HasPoint(at)) { Expect(false, $"{name} {h.Id}: the card lies over what it means"); return; }
            if (drawn.Add(h.Id + _tab + (_map.Selected == PlaceOf(h)))) { await Frames(40); await Picture($"{name}-{drawn.Count}-{h.Id}"); if (_hint?.Id != h.Id || !_beacon.Lit || _alert.Visible || _find.Visible) continue; at = _beacon.Target.GetCenter(); }
            var tab = _tab; int place = _map.Selected, tech = _tech, inside = _map.Inside, speed = _host.Speed; await Click(at); await Frames(8); pressed[h.Id] = pressed.GetValueOrDefault(h.Id) + 1;
            if (_hint is not null && _hint.Id == h.Id && _hint.Order == h.Order && tab == _tab && place == _map.Selected && tech == _tech && inside == _map.Inside && speed == _host.Speed && !_find.Visible && !_alert.Visible) { await Wait(.4); if (_hint?.Id == h.Id && _hint.Order == h.Order && ++astray > 3) { Expect(false, $"{name}: pressing the light for \"{h.Id}\" at {at} on {_tab} does nothing"); await Picture($"{name}-astray"); return; } } else astray = 0;
        }
        Expect(Done(), $"{name}: the light alone teaches {string.Join(", ", lessons.Where(l => Guide.Learnt(Now, C, l)))} by day {Now.Day}, with {pressed.Values.Sum()} presses ({string.Join(" ", pressed.Select(x => x.Key + ":" + x.Value))})"); await Frames(20); await Picture($"{name}-end");
    }
}
