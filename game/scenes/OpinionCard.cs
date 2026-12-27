using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>Asks a player what the game was like and writes it to a file, with a diary of the session. Nothing leaves the computer.</summary>
public partial class Main
{
    private const double WorthAsking = 10; // minutes; whoever quits earlier was only looking
    private readonly Page _opinionPage = new(); private Control _opinion = null!; private Glass _opinionCard = null!; private readonly TextEdit _words = new() { CustomMinimumSize = new Vector2(0, 96), WrapMode = TextEdit.LineWrappingMode.Boundary, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Page _opinionEnd = new(); private readonly HashSet<int> _bored = []; private int _feel = -1, _opinionSpeed, _opinionFit; private bool _leaving, _said; private string _keptAt = "", _notKept = "";
    private Diary _diary = new(); private bool _wasAlive; private string OpinionFolder => System.IO.Path.Combine(_folder, "opinions");

    private void BuildOpinion()
    {
        _opinion = new ColorRect { Color = new Color(0, 0, .02f, .55f), Visible = false }; _opinion.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_opinion); var all = new VBoxContainer(); all.AddThemeConstantOverride("separation", 8); all.AddChild(_opinionPage); all.AddChild(_words); all.AddChild(_opinionEnd);
        _opinion.AddChild(_opinionCard = new Glass(all, 20, new Color("8cc3ff"), .88f)); _opinion.Resized += PlaceOpinion; _opinionCard.Resized += PlaceOpinion; _opinionPage.CustomMinimumSize = new Vector2(620, 0); _words.TextChanged += WriteOpinion;
        StyleBoxFlat Box(string line) { var b = new StyleBoxFlat { BgColor = new Color("0a0f1c"), BorderColor = new Color(line) }; b.SetBorderWidthAll(1); b.SetCornerRadiusAll(6); b.SetContentMarginAll(10); return b; }
        _words.AddThemeStyleboxOverride("normal", Box("33507f")); _words.AddThemeStyleboxOverride("focus", Box("8cc3ff")); _words.AddThemeColorOverride("font_placeholder_color", new Color("8494b5"));
    }

    private void PlaceOpinion() => _opinionCard.Position = ((_opinion.Size - _opinionCard.Size) / 2).Max(Vector2.Zero).Round();

    /// <param name="leaving">The player is about to quit, and does so after this card.</param>
    private void OpenOpinion(bool leaving = false)
    {
        if (_opinion.Visible) return; _leaving = leaving; _keptAt = _notKept = ""; _opinionSpeed = _host.Speed; _host.Speed = 0; _opinionPage.Arrive(); _opinion.Visible = true; WriteOpinion();
    }

    private void CloseOpinion() { _opinion.Visible = false; _words.ReleaseFocus(); if (_leaving) { Quit(); return; } if (!_shade.Visible && !_alert.Visible && !_find.Visible) _host.Speed = _opinionSpeed; }

    private void WriteOpinion()
    {
        var p = _opinionPage; p.Begin(); p.Title(T(_leaving && _keptAt.Length == 0 ? "say.quit" : "say.title")); _words.Visible = _keptAt.Length == 0; _opinionFit = 4;
        if (_keptAt.Length > 0)
        {
            p.Text(T("say.kept", _keptAt), Good, 16); p.End(); var end = _opinionEnd; end.Begin(); end.Buttons(new Act(T("say.open"), () => OS.ShellShowInFileManager(_keptAt)), new Act(T(_leaving ? "quit" : "say.close"), CloseOpinion, On: true)); end.End(); return;
        }
        p.Text(T("say.feel"), size: 16); p.Buttons([.. Enumerable.Range(0, OpinionTexts.Feels).Select(i => new Act(T("say.feel." + i), () => { _feel = i; WriteOpinion(); }, On: _feel == i))]);
        p.Text(T("say.bored"), size: 16); p.Buttons([.. Enumerable.Range(0, OpinionTexts.Reasons).Select(i => new Act(T("say.bored." + i), () => { Mark(i); WriteOpinion(); }, On: _bored.Contains(i)))]); p.Text(T("say.words"), size: 16); p.End();
        _words.PlaceholderText = T("say.hint"); var e = _opinionEnd; e.Begin(); e.Note(T("say.where")); if (_notKept.Length > 0) e.Text(T("say.failed", _notKept), Bad);
        e.Buttons(new Act(T("say.keep"), KeepOpinion, _feel >= 0 || _bored.Count > 0 || _words.Text.Trim().Length > 0, On: true), new Act(T(_leaving ? "say.leave" : "say.no"), CloseOpinion)); e.End();
    }

    /// <summary>"Nothing bored me" and a reason exclude each other.</summary>
    private void Mark(int reason) { const int Nothing = OpinionTexts.Reasons - 1; if (!_bored.Remove(reason)) { if (reason == Nothing) _bored.Clear(); else _bored.Remove(Nothing); _bored.Add(reason); } }

    private void KeepOpinion()
    {
        try
        {
            string version = ProjectSettings.GetSetting("application/config/version").AsString(); var facts = new List<string> { T("say.version", version), T("say.card", T("picture." + (int)Graphics.Now), RenderingServer.GetVideoAdapterName()) };
            if (_started && _shown?.Me is { } me) facts.Add(T("say.ended", _shown.Day / SimHost.Year, me.Systems, me.Colonies));
            System.IO.Directory.CreateDirectory(OpinionFolder); string path, name = "opinion-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss", System.Globalization.CultureInfo.InvariantCulture); int n = 1; do path = System.IO.Path.Combine(OpinionFolder, name + (n == 1 ? "" : "-" + n) + ".txt"); while (n++ < 100 && System.IO.File.Exists(path));
            System.IO.File.WriteAllText(path, _diary.Write(_feel, _bored, _words.Text, [.. facts]), new System.Text.UTF8Encoding(true)); _keptAt = System.IO.Path.GetFullPath(path); _said = true; _feel = -1; _bored.Clear(); _words.Text = ""; _audio.Press("ui.saved");
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { _notKept = e.Message; _audio.Press("ui.no"); }
        WriteOpinion();
    }

    /// <summary>Quits at once, or asks first whoever has played for a while and has not said anything yet.</summary>
    private void Leave() { if (_opinion.Visible && _leaving || _said || _diary.Minutes < WorthAsking) Quit(); else if (_opinion.Visible) { _leaving = true; WriteOpinion(); } else OpenOpinion(true); }

    // ---- the diary -----------------------------------------------------------------------------------------------------------

    private void KeepDiary(double delta, Snapshot now, bool other)
    {
        if (_opinionFit > 0) { _opinionFit--; _opinionCard.ResetSize(); PlaceOpinion(); }
        if (!_started || now.Me is not { } me) { _wasAlive = false; return; } int year = now.Day / SimHost.Year;
        if (other) { _diary.Begin(now.Day == 0 ? T("say.new", T("being." + C.Species[me.Species].Id), now.Systems.Length, now.Empires.Length - 1, now.Seed) : T("say.loaded", T("being." + C.Species[me.Species].Id))); _wasAlive = me.Alive; }
        if (_wasAlive && !me.Alive) { _wasAlive = false; _diary.Note(year, T("say.fell")); }
        _diary.Pass(delta, _shade.Visible || _opinion.Visible ? 0 : _host.Speed, _shade.Visible || _opinion.Visible ? T("menu") : T("tab." + _tab), year);
    }
}
