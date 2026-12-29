using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>One of the player's own people, who says what to do next, and a light that leads to it.</summary>
public partial class Main
{
    private bool _guide = true; private Glass _advice = null!; private readonly Showcase _speaker = new(); private readonly Label _saying = new(), _why = new(); private readonly Meter _progress = new(); private readonly ButtonRow _adviceButtons = new(); private readonly Beacon _beacon = new();
    private Hint? _hint; private readonly Dictionary<string, int> _later = []; private double _sinceHint; private string _aimed = ""; private bool _spoke; private Command? _given; private const int Postponed = 2 * SimHost.Year;

    private void BuildGuide()
    {
        var words = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; words.AddThemeConstantOverride("separation", 5); foreach (var l in new[] { _saying, _why }) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(250, 0); words.AddChild(l); }
        _saying.AddThemeFontOverride("font", Skin.Head); _saying.AddThemeFontSizeOverride("font_size", 20); _saying.AddThemeColorOverride("font_color", new Color("ffe2a8")); _why.AddThemeFontSizeOverride("font_size", 14); _why.AddThemeColorOverride("font_color", new Color("c3cde2")); words.AddChild(_progress); words.AddChild(_adviceButtons);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); _speaker.CustomMinimumSize = new Vector2(84, 96); _speaker.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; _speaker.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(_speaker); row.AddChild(words);
        _advice = new Glass(row, 12, Skin.Gold, .78f) { Visible = false }; AddChild(_advice); AddChild(_beacon); Resized += PlaceGuide; _advice.Resized += PlaceGuide;
    }

    /// <summary>At the bottom right of the map, or above when it would lie over what it speaks about.</summary>
    private Vector2 GuidePlace => new Vector2(_map.GlobalPosition.X + _map.Size.X - _advice.Size.X - 12, _above ? _map.GlobalPosition.Y + 96 : _map.GlobalPosition.Y + _map.Size.Y - _advice.Size.Y - 12).Round();
    private bool _above;
    private void PlaceGuide() { _advice.Position = GuidePlace; _status.OffsetRight = _advice.Visible ? -_advice.Size.X - 24 : -10; }

    private bool GuideFits => _guide && _started && !_shade.Visible && !_alert.Visible && !_find.Visible;
    private bool Postpones(string id) => _later.TryGetValue(id, out int until) && _shown!.Day < until;
    private void ForgetGuide() { _later.Clear(); _hint = null; _aimed = ""; _given = null; _spoke = false; }
    private void SetGuide(bool on) { _guide = on; _hint = null; if (on) _later.Clear(); KeepSettings(); if (_shown is not null && _started) WriteTexts(); if (_shade.Visible) _menu.Refresh(); }

    /// <summary>What the guide says now. A new thing is not said before the last one could be read, unless it has been done.</summary>
    private void WriteGuide()
    {
        var v = _shown!; bool room = GuideFits; var next = !_guide || !_started ? null : Guide.Next(v, C, Postpones, _host.Speed);
        bool done = _hint is { Ask: Ask.Order } h && _given is { } g && Fits(h, g) || _hint is { Ask: Ask.Hand } area && Has(area.Hand) || _hint is { Ask: Ask.Clock } && _host.Speed > 0, same = next is not null && _hint is not null && next.Id == _hint.Id && next.Order == _hint.Order;
        if (!same && !done && _hint is { Ask: not Ask.Wait } && next is not null && _sinceHint < 1.2 && _host.Speed > 0) next = _hint; else if (!same) { _sinceHint = 0; if (_above) { _above = false; PlaceGuide(); } if (done && _hint!.Ask != Ask.Clock) { _speaker.React(Good); _speaker.Feel(Feeling.Glad, 4); _audio.Press("ui.step"); } if (done || next is null || next.Ask != Ask.Order) _given = null; }
        if (_hint is null && next is not null && !_spoke) { _spoke = true; _audio.Say("voice." + C.Species[v.Me!.Species].Id, .6); }
        _hint = next; _advice.Visible = room && next is not null; if (!_advice.Visible) { _beacon.Rest(); PlaceGuide(); return; }
        _speaker.Meet(C.Species[v.Me!.Species].Id, v.Human); bool waits = next!.Ask == Ask.Wait; _saying.Text = T("guide." + next.Id, next.Args); _saying.AddThemeFontSizeOverride("font_size", waits ? 17 : 20); _why.Visible = !waits; if (!waits) _why.Text = T("guide." + next.Id + ".text", next.Args);
        _speaker.CustomMinimumSize = waits ? new Vector2(52, 58) : new Vector2(84, 96); _progress.Visible = next.Part >= 0; if (next.Part >= 0) _progress.Set("", "", (float)next.Part, Skin.Gold);
        var hide = new Act(T("guide.hide"), () => { SetGuide(false); Say(T("guide.hidden")); }, Icon: "close", Short: true); if (waits) _adviceButtons.Set(hide); else if (next.Ask == Ask.Clock) _adviceButtons.Set(new Act(T("guide.show"), () => { _host.Speed = 2; WriteSpeeds(); }, On: true), hide); else _adviceButtons.Set(new Act(T("guide.show"), () => Lead(next), On: true), new Act(T("guide.later"), () => { _later[next.Id] = _shown!.Day + Postponed; WriteTexts(); }), hide);
        var size = _advice.Size; Callable.From(() => { _advice.ResetSize(); if (_advice.Size != size) PlaceGuide(); }).CallDeferred();
    }

    private bool Fits(Hint h, Command c) => c.Kind == h.Order.Kind && c.Kind switch { CommandKind.RaiseBanner or CommandKind.RaiseWork or CommandKind.SetAnchor or CommandKind.SetGlow or CommandKind.TakeSide or CommandKind.Vote => true, CommandKind.Approach => c.A == h.Order.A, CommandKind.Decide or CommandKind.AnswerRegion or CommandKind.SetGovernor => c.A == h.Order.A, CommandKind.Research when h.Order.A < C.Techs.Length => c.A < C.Techs.Length, _ => c.A == h.Order.A };
    /// <summary>Whether a button is the one that the guide means, and not only one that would do.</summary>
    private static bool Means(Hint h, Act a) => h.Ask == Ask.Hand ? a.Hand == h.Hand : a.Order is { } c && c.Kind == h.Order.Kind && (c.Kind == CommandKind.Vote || (c.Kind == CommandKind.Approach && c.A == h.Order.A && c.B == h.Order.B) || c.Kind != CommandKind.Approach && ( (c.Kind == CommandKind.RaiseBanner ? c.A == h.Order.A && c.C == h.Order.C : c.A == h.Order.A && (h.Free || c.Kind == CommandKind.RaiseWork || c.B == h.Order.B))));

    /// <summary>The system where a step takes place, or -1.</summary>
    private int PlaceOf(Hint h) => h.Ask != Ask.Order ? -1 : h.Order.Kind switch { CommandKind.Claim => h.Order.A, CommandKind.Colonize => _shown!.Planets[h.Order.A].System, CommandKind.SetGovernor => _shown!.Colonies[h.Order.A].System, CommandKind.Approach => _shown!.Dwellers[h.Order.A].System, _ => -1 };
    private static Tab PageOf(Hint h) => h.Ask == Ask.Hand ? Tab.Advisors : h.Order.Kind switch { CommandKind.Research or CommandKind.BeginWork or CommandKind.RaiseWork or CommandKind.SetAnchor => Tab.Research, CommandKind.RaiseBanner or CommandKind.OrderBanner => Tab.Fleets, CommandKind.OfferPact or CommandKind.OfferPeace => Tab.Empires, _ => Tab.System };
    /// <summary>What the guide would do with one of the inhabitants now, or null. Its button in their card is the bright one, and the way to that card is where the light goes.</summary>
    private Command? Advised(int dweller) => _guide && _hint is { Ask: Ask.Order, Order: { Kind: CommandKind.Approach } o } && o.A == dweller ? o : null;
    private int SkyOf(int tech) => C.SchoolOf[tech] >= 0 ? C.SchoolOf[tech] : tech;

    /// <summary>Opens the place where the step is done; the player still does it.</summary>
    private void Lead(Hint h)
    {
        if (h.Order.Kind == CommandKind.Approach) { OpenDweller(h.Order.A); WriteTexts(); return; }
        if (h.Order.Kind == CommandKind.Decide && h.Free) { OpenFind(h.Order.A); WriteTexts(); return; } if (h.Order.Kind == CommandKind.AnswerRegion && h.Free) { OpenRegion(h.Order.A); WriteTexts(); return; } if (h.Order.Kind == CommandKind.Appoint) { OpenSeat(h.Order.A); WriteTexts(); return; } if (h.Order.Kind == CommandKind.TakeSide) { OpenQuarrel(); WriteTexts(); return; } if (h.Order.Kind == CommandKind.Vote) { OpenMoot(); WriteTexts(); return; } if (h.Order.Kind == CommandKind.SetGlow) { OpenSwarm(); WriteTexts(); return; } if (h.Order.Kind == CommandKind.GiveLeave) { OpenLeave(h.Order.A); WriteTexts(); return; }
        int place = PlaceOf(h); if (place >= 0) { if (_map.Inside >= 0 && _map.Inside != place) _map.Leave(); if (_map.Inside < 0) _map.Centre(place); Choose(place); SetTab(Tab.System); } else SetTab(PageOf(h));
        if (h.Order.Kind == CommandKind.Research && h.Ask == Ask.Order && h.Order.A < C.Techs.Length) _tech = SkyOf(h.Order.A); _aimed = ""; WriteTexts();
    }

    private static IEnumerable<ActButton> Shown(Node at) { foreach (var c in at.GetChildren()) if (c is CanvasItem { Visible: true }) { if (c is ActButton b) yield return b; else foreach (var x in Shown(c)) yield return x; } }

    /// <summary>What to press next for a step: a button if it is on the screen, or else the way to it.</summary>
    private (Rect2 At, bool Round)? Aim(Hint h)
    {
        (Rect2, bool)? Of(Control? c) => c is null ? null : (c.GetGlobalRect(), false); if (h.Ask == Ask.Clock) return Of(_speeds.GetChild<Control>(2)); if (h.Ask == Ask.Wait) return null;
        if (h.Free) return Of(Shown(_warnings).FirstOrDefault(b => b.Act is { } a && Means(h, a)));
        int place = PlaceOf(h); if (place >= 0 && _map.Selected != place) { if (_map.Inside >= 0) return Of(_back.GetChildOrNull<Control>(0)); return (new Rect2(_map.GlobalPosition + _map.PositionOf(place) - Vector2.One * 13, Vector2.One * 26), true); }
        var page = PageOf(h); if (_tab != page) return Of(_tabs.GetChildOrNull<Control>((int)page));
        if (Shown(_page).FirstOrDefault(b => b.Act is { } a && Means(h, a)) is { } button)
        {
            string key = h.Id + h.Order + button.GetInstanceId(); if (_aimed != key) { _aimed = key; Callable.From(() => { if (IsInstanceValid(button)) _scroll.EnsureControlVisible(button); }).CallDeferred(); } return Of(button);
        }
        if (h.Order.Kind == CommandKind.Research && h.Order.A < C.Techs.Length && _page.GetChildren().OfType<TechSky>().FirstOrDefault() is { } sky) { if (_aimed != "sky") { _aimed = "sky"; _scroll.ScrollVertical = 0; } return (new Rect2(sky.GlobalPosition + sky.Spot(SkyOf(h.Order.A)) - Vector2.One * 20, Vector2.One * 40), true); }
        return null;
    }

    private void PointGuide(double delta)
    {
        _sinceHint += delta; if (_hint is not null && GuideFits != _advice.Visible) WriteGuide(); if (!_advice.Visible || _shade.Visible || _hint is not { } h || Aim(h) is not { } aim) { if (_beacon.Lit) _beacon.Rest(); return; }
        // What lies outside its page or the map is shown at the edge.
        var all = _tab == PageOf(h) && !aim.Round && !h.Free && h.Ask != Ask.Clock && (PlaceOf(h) < 0 || PlaceOf(h) == _map.Selected) ? _scroll.GetGlobalRect() : aim.Round && PlaceOf(h) >= 0 && PlaceOf(h) != _map.Selected ? _map.GetGlobalRect() : GetGlobalRect();
        if (new Rect2(GuidePlace, _advice.Size).Grow(14).Intersects(aim.At)) _above = !_above;
        if (_advice.Position != GuidePlace) { var to = GuidePlace; var now = _advice.Position.Lerp(to, 1 - Mathf.Exp(-12 * (float)delta)); _advice.Position = now.DistanceTo(to) < 1 ? to : now; }
        var at = aim.At; var most = all.End - at.Size - Vector2.One * 6; at.Position = new Vector2(Mathf.Clamp(at.Position.X, all.Position.X + 6, Mathf.Max(all.Position.X + 6, most.X)), Mathf.Clamp(at.Position.Y, all.Position.Y + 6, Mathf.Max(all.Position.Y + 6, most.Y)));
        _beacon.Point(at, _speaker.GetGlobalRect().GetCenter(), aim.Round);
    }

    private void HelpPage(Page p, Snapshot v)
    {
        p.Title(T("tab.Help"));
        if (v.Me is { Alive: true })
        {
            p.Note(T("guide.about")); p.Buttons(new Act((_guide ? "✓ " : "") + T("guide.on"), () => SetGuide(!_guide), On: _guide)); p.Line(); p.Text(T("guide.learnt"), Colors.White, 17);
            foreach (string lesson in Guide.Lessons) { bool done = Guide.Learnt(v, C, lesson); p.Text((done ? "✓  " : "○  ") + T("lesson." + lesson), done ? Good : Skin.Mute); } p.Line();
        }
        p.Text(T("help", v.Me?.Life.Least ?? C.Rules.MinHabitability, C.Rules.CommandWidth));
    }
}
