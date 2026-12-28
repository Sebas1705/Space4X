using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The card over the map that shows a find, asks what to do with it and then tells what came of it.</summary>
public partial class Main
{
    private int _findFit; private readonly Page _findPage = new() { CustomMinimumSize = new Vector2(480, 0) }; private Glass _find = null!; private int _findAt = -1; private WorldEvent? _findDone;

    private void BuildFind()
    {
        _find = new Glass(_findPage, 18, Skin.Gold, .84f) { Visible = false }; AddChild(_find); Resized += PlaceFind; _find.Resized += PlaceFind;
    }

    private void PlaceFind() => _find.Position = new Vector2(Mathf.Max(8, (_map.Size.X - _find.Size.X) / 2), Mathf.Max(8, Mathf.Min(_map.GlobalPosition.Y + 56, Size.Y - _find.Size.Y - 8))).Round();

    private FindView? _sample; // the self-check looks at every find with it
    private FindView? FindAt(int system) => _sample ?? _shown?.Me?.Finds.FirstOrDefault(f => f.System == system);

    private void OpenFind(int system) { if (FindAt(system) is not { Open: true }) return; ClearCard(); _findAt = system; _findDone = null; _findPage.Arrive(); _find.Visible = true; WriteFind(); }
    private void CloseFind(bool resume) { _find.Visible = false; ClearCard(); if (resume && _host.Alerts.IsEmpty) _host.Resume(); }

    /// <summary>What an answer brought.</summary>
    private void ShowDecided(WorldEvent e) { ClearCard(); _findAt = e.A; _findDone = e; _findPage.Arrive(); _find.Visible = true; WriteFind(); _findPage.React(e.B % 2 == 0 ? Good : Bad); }

    private void VisitFind(int system) { _map.Selected = system; SetTab(Tab.System); _map.VisitFind(system); WriteTexts(); }

    private void WriteFind()
    {
        _findPage.CustomMinimumSize = new Vector2(_leave >= 0 ? 720 : _dweller >= 0 ? _dwellerDone is null ? 860 : 620 : _meeting >= 0 ? 560 : _warWith >= 0 ? 860 : _swarm && _swarmDone is null || _seat >= 0 || _quarrel || _deal >= 0 || _hall ? 860 : _regionAt >= 0 ? Low ? 740 : 620 : C.Finds[_findDone is { } told ? told.B / 100 : FindAt(_findAt)?.Def ?? 0].Story >= 0 ? Tight ? 860 : 620 : 480, 0); if (!_find.Visible) return; if (_leave >= 0 || _dweller >= 0 || _meeting >= 0 || _warWith >= 0) { if (_leave >= 0) WriteLeave(); else if (_dweller >= 0) WriteDweller(); else if (_warWith >= 0) WriteWar(); else WriteMeeting(); _findFit = 4; Callable.From(() => { _find.ResetSize(); PlaceFind(); }).CallDeferred(); return; } if (_deal >= 0 || _hall) { if (_deal >= 0) WriteDeal(); else WriteMoot(); _findFit = 4; Callable.From(() => { _find.ResetSize(); PlaceFind(); }).CallDeferred(); return; } if (_swarm || _regionAt >= 0 || _seat >= 0 || _quarrel) { if (_seat >= 0 || _quarrel) { if (_quarrel) WriteQuarrel(); else WriteSeat(); _findFit = 4; } else if (_swarm) { WriteSwarm(); _findFit = 4; } else { WriteRegion(); _findFit = 4; } Callable.From(() => { _find.ResetSize(); PlaceFind(); }).CallDeferred(); return; } var v = _shown!; var p = _findPage; int at = _findAt; string place = Texts.SystemName(v.Seed, at);
        if (_findDone is { } done)
        {
            int d = done.B / 100; var def = C.Finds[d]; var c = def.Choices[done.B % 100 / 2]; bool good = done.B % 2 == 0; var o = good ? c.Good : c.Bad!; p.Begin();
            p.Model(def.Look, 170); p.Title(StoryTexts.Say(v, v.Me, d), Skin.Gold); p.Note($"{place} · {StoryTexts.Say(v, v.Me, d, "." + c.Id)}"); p.Text(StoryTexts.Say(v, v.Me, d, $".{c.Id}.{(good ? "good" : "bad")}"), size: 17);
            string got = Texts.Effects(C, o with { Next = def.Story >= 0 ? "" : o.Next }, v.Terms?.FindGain ?? 100); if (got.Length > 0) p.Text(got, good ? Good : Bad); if (def.Story >= 0) { Spin(p, v, d, false); p.Note(T(o.Next.Length > 0 ? "story.years" : "story.end")); }
            p.Buttons(new Act(T("ok"), () => CloseFind(true), On: true)); p.End();
        }
        else
        {
            if (FindAt(at) is not { Open: true } f) { CloseFind(false); return; } // decided by an adviser, or the empire is gone
            var def = C.Finds[f.Def]; bool story = def.Story >= 0; p.Begin(); bool tight = story && Tight; p.Model(def.Look, story && Low ? 74 : tight ? 170 : story ? 230 : Low ? 130 : 190); p.Title(StoryTexts.Say(v, v.Me, f.Def), Skin.Gold); p.Note(T(story ? "story.at" : "find.at", place, f.DaysLeft)); if (story) Spin(p, v, f.Def, true);
            p.Text(StoryTexts.Say(v, v.Me, f.Def, ".text"), size: story && Low ? 16 : 17); if (v.Me is { } own && StoryTexts.Recall(v, own, f.Def) is { } past) p.Text(past, Skin.Title, 15); if (!tight) p.Line(); var all = new System.Collections.Generic.List<(Act, string, string)>();
            for (int i = 0; i < def.Choices.Length; i++)
            {
                var c = def.Choices[i]; int answer = i; if (_sample is null && !StoryTexts.CanAnswer(v.Me!, c)) continue; string good = Texts.Effects(C, Told(c.Good), v.Terms!.FindGain), because = "";
                if (c.Needs.Length > 0 && c.Needs[0] != '!' && StoryTexts.Cause(v.Me!, c.Needs) is { } reason) because = T("story.because", reason.Day / SimHost.Year + 1, StoryTexts.Say(v, v.Me, reason.Def, "." + C.Finds[reason.Def].Choices[reason.Answer].Id));
                all.Add((Try(StoryTexts.Say(v, v.Me, f.Def, "." + c.Id), CommandKind.Decide, at, answer), because, (c.Cost > 0 ? T("find.cost", (long)c.Cost * v.Me!.FindScale / 100_000) + " " : "") + (c.Bad is null ? good : T("find.odds", c.Odds, good, Texts.Effects(C, Told(c.Bad), v.Terms.FindGain)))));
            }
            // Side by side on a low screen, so that the longest chapter with all it remembers still fits.
            if (tight) for (int i = 0; i < all.Count; i += 2) p.Choices(all.Skip(i).Take(2).ToArray());
            else foreach (var (act, because, note) in all) { p.Buttons(act); if (because.Length > 0) p.Text(because, Skin.Title, 14); p.Note(note); }
            if (!tight) p.Line(); p.Buttons(new Act(T("find.later"), () => CloseFind(true), Tip: T("find.later.tip")), new Act(T("find.look"), () => { CloseFind(false); VisitFind(at); }, Icon: "enter")); p.End();
        }
        Callable.From(() => { _find.ResetSize(); PlaceFind(); }).CallDeferred();
    }

    /// <summary>Whether the longest chapter would not fit with its answers one below the other.</summary>
    private bool Tight => GetViewportRect().Size.Y < 960;

    /// <summary>What an answer brings, without saying that the story goes on: every answer but an ending does.</summary>
    private static Outcome Told(Outcome o) => o.Next.IndexOf('.') > 0 && o != new Outcome(Next: o.Next, Mark: o.Mark) ? o with { Next = "" } : o;

    /// <summary>The thread of the story of a chapter.</summary>
    private void Spin(Page p, Snapshot v, int def, bool now) { if (StoryTexts.TaleOf(v.Me, def) is { } t) p.Thread([.. t.Past.Select(x => Knot(v, x))], now, !now && t.Over); }
    private (string, string, bool) Knot(Snapshot v, PastView x) => ((x.Day / SimHost.Year + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), $"{StoryTexts.Say(v, v.Me, x.Def)}: {StoryTexts.Say(v, v.Me, x.Def, "." + C.Finds[x.Def].Choices[x.Answer].Id)}", x.Good);
}
