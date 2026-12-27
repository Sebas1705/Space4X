using System;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>What the player has set, kept beside the saves. A file that is missing or damaged only means the usual values.</summary>
public partial class Main
{
    private Audio _audio = null!;
    private string SettingsPath => System.IO.Path.Combine(_folder, "settings.cfg");

    private void ReadSettings()
    {
        var f = new ConfigFile(); if (f.Load(SettingsPath) != Error.Ok) return;
        float Volume(string key, float usual) { var v = f.GetValue("sound", key, usual); float x = v.VariantType is Variant.Type.Float or Variant.Type.Int ? v.AsSingle() : usual; return float.IsFinite(x) ? Mathf.Clamp(x, 0, 1) : usual; }
        _audio.Music = Volume("music", _audio.Music); _audio.Effects = Volume("effects", _audio.Effects); var mute = f.GetValue("sound", "mute", false); _audio.Mute = mute.VariantType == Variant.Type.Bool && mute.AsBool();
        string language = f.GetValue("game", "language", "").ToString(); if (language is "es" or "en") Texts.Language = language;
        var guide = f.GetValue("game", "guide", true); _guide = guide.VariantType != Variant.Type.Bool || guide.AsBool();
        int Level(string key) { var v = f.GetValue("picture", key, -1); return v.VariantType == Variant.Type.Int && v.AsInt32() is >= 0 and <= 2 and var n ? n : -1; }
        _quality = Level("quality"); _found = f.GetValue("picture", "card", "").ToString() == RenderingServer.GetVideoAdapterName() ? Level("found") : -1; var full = f.GetValue("picture", "full", false); _full = full.VariantType == Variant.Type.Bool && full.AsBool();
    }

    private void KeepSettings()
    {
        var f = new ConfigFile(); f.SetValue("sound", "music", _audio.Music); f.SetValue("sound", "effects", _audio.Effects); f.SetValue("sound", "mute", _audio.Mute); f.SetValue("game", "language", Texts.Language); f.SetValue("game", "guide", _guide);
        f.SetValue("picture", "quality", _quality); f.SetValue("picture", "found", _found); f.SetValue("picture", "card", RenderingServer.GetVideoAdapterName()); f.SetValue("picture", "full", _full);
        if (f.Save(SettingsPath) is var e && e != Error.Ok) GD.PushWarning("The settings were not kept: " + e);
    }

    // ---- the picture ---------------------------------------------------------------------------------------------------------

    private int _quality = -1, _found = -1; private bool _full, _watch; private readonly Pace _pace = new(); // -1: the game chooses
    private void SetPicture() => Graphics.Set(GetViewport(), _quality >= 0 ? (Graphics.Level)_quality : _found >= 0 ? (Graphics.Level)_found : Graphics.Guess);
    private void SetQuality(int level) { _quality = level; if (level < 0) _found = -1; SetPicture(); KeepSettings(); _menu.Refresh(); }
    private void SetFull(bool full) { _full = full; GetWindow().Mode = full ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed; }

    /// <summary>Goes one level down when this computer is too slow for the one the game chose.</summary>
    private void WatchPace(double delta)
    {
        if (!_watch || _quality >= 0 || Graphics.Now == Graphics.Level.Low || _loading || GetWindow().Mode == Window.ModeEnum.Minimized || !GetWindow().HasFocus()) return;
        if (!_pace.TooSlow(delta, DisplayServer.ScreenGetRefreshRate())) return;
        _found = (int)Graphics.Now - 1; SetPicture(); KeepSettings(); Say(Texts.Get("picture.less")); if (_shade.Visible) _menu.Refresh();
    }

    /// <summary>Before 0.15 the games were in the folder that Godot gives to projects. They are copied once, and nothing is removed there.</summary>
    private static void Move(string to)
    {
        try
        {
            string from = System.IO.Path.Combine(OS.GetDataDir(), "Godot", "app_userdata", "Space4X"); if (!System.IO.Directory.Exists(from)) return;
            foreach (string name in new[] { "game.sav", "autosave.sav", "settings.cfg" }) { string old = System.IO.Path.Combine(from, name), now = System.IO.Path.Combine(to, name); if (System.IO.File.Exists(old) && !System.IO.File.Exists(now)) System.IO.File.Copy(old, now); }
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning("The older games were not copied: " + e.Message); }
    }
}

/// <summary>A name, a bar to drag and how much it is.</summary>
public partial class Slide : HBoxContainer
{
    private readonly Label _name = new() { CustomMinimumSize = new Vector2(110, 0) }, _much = new() { CustomMinimumSize = new Vector2(64, 0), HorizontalAlignment = HorizontalAlignment.Right };
    private readonly HSlider _bar = new() { MinValue = 0, MaxValue = 100, Step = 5, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(160, 24) };
    private System.Action<float>? _set; public HSlider Bar => _bar;

    public Slide()
    {
        AddThemeConstantOverride("separation", 12); AddChild(_name); AddChild(_bar); AddChild(_much); AddChild(new Control { CustomMinimumSize = new Vector2(4, 0) });
        StyleBoxFlat Box(string c) { var b = new StyleBoxFlat { BgColor = new Color(c), ContentMarginTop = 3, ContentMarginBottom = 3 }; b.SetCornerRadiusAll(3); return b; }
        _bar.AddThemeStyleboxOverride("slider", Box("22304e")); _bar.AddThemeStyleboxOverride("grabber_area", Box("4f8fdc")); _bar.AddThemeStyleboxOverride("grabber_area_highlight", Box("8cc3ff")); _bar.ValueChanged += v => { _much.Text = $"{v:0} %"; _set?.Invoke((float)v / 100); };
    }

    public void Set(string name, float value, System.Action<float> set) { _set = null; _name.Text = name; _bar.Value = System.Math.Round(value * 100); _much.Text = $"{_bar.Value:0} %"; _set = set; }
}
