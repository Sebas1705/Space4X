using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The quality of the picture, the window, and the card that asks for an opinion.</summary>
public partial class Main
{
    private async Task Pictures()
    {
        var size = GetWindow().Size; GetWindow().Size = new Vector2I(1600, 900); StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day == 0 && _shown == Now, "a game"); _host.AutoPause = false; await Until(() => _map.Painter.Idle, "it is painted"); await Frames(30); string glass = GD.Load<Shader>("res://shaders/glass.gdshader").Code;
        await Outside(); await Press(Key.Escape); Expect(_shade.Visible, "the menu opens"); await Frames(40);
        foreach (int level in new[] { 0, 1, 2 })
        {
            await Push(_menu, Texts.Get("picture." + level)); await Frames(3); var view = GetViewport(); Expect((int)Graphics.Now == level && _quality == level && (view.Msaa3D == Viewport.Msaa.Disabled) == (level == 0) && (view.Scaling3DScale < 1) == (level == 0), $"level {level} is set: space at {view.Scaling3DScale:F2}, edges {view.Msaa3D}");
            var f = new ConfigFile(); f.Load(SettingsPath); Expect(f.GetValue("picture", "quality").AsInt32() == level, "and it is kept"); await Push(_menu, Texts.Get("back")); await Frames(40); Expect(All<Showcase>(this).Where(s => s.IsVisibleInTree()).All(s => s.GetChild<SubViewport>(0).Msaa3D == Graphics.Edges), "the small pictures follow"); await Picture("level-" + level); await Press(Key.Escape); await Frames(3);
        }
        Expect(GD.Load<Shader>("res://shaders/glass.gdshader").Code == glass, "the glass is as before"); GetWindow().Size = new Vector2I(1600, 1200); _quality = 0; SetPicture(); await Frames(3); float tall = GetViewport().Scaling3DScale; GetWindow().Size = new Vector2I(1600, 900); await Frames(3); Expect(GetViewport().Scaling3DScale > tall, "a larger window does not cost more"); _quality = 2; SetPicture(); _menu.Refresh();

        // The game chooses, and steps down when the computer is slow
        await Push(_menu, Texts.Get("picture.-1")); Expect(_quality == -1 && Graphics.Now == Graphics.Guess, $"automatic begins at {Graphics.Guess}"); await Push(_menu, Texts.Get("back")); Graphics.Set(GetViewport(), Graphics.Level.High); _watch = true; _pace.Reset();
        for (int i = 0; i < 2000 && Graphics.Now == Graphics.Level.High; i++) WatchPace(.05); Expect(Graphics.Now == Graphics.Level.Medium && _found == 1 && _status.Text == Texts.Get("picture.less"), "a slow computer gets an easier picture and is told"); for (int i = 0; i < 2000; i++) WatchPace(.05); Expect(Graphics.Now == Graphics.Level.Low, "and an even easier one"); for (int i = 0; i < 2000; i++) WatchPace(.004); Expect(Graphics.Now == Graphics.Level.Low, "it does not come and go");
        _quality = _found = -1; ReadSettings(); Expect(_found == 0, "the next time it begins there"); _watch = false; _quality = 2; SetPicture();
        Texts.Language = "es"; await Press(Key.F11); Expect(_full && GetWindow().Mode == Window.ModeEnum.Fullscreen, "F11 fills the screen"); await Press(Key.F11); Expect(!_full && GetWindow().Mode == Window.ModeEnum.Windowed, "and gives the window back");
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900) }) foreach (string language in Texts.Languages) { GetWindow().Size = s; Texts.Language = language; if (!_shade.Visible) await Press(Key.Escape); _menu.Refresh(); await Frames(5); var b = All<Button>(_menu).First(x => x.Text == Texts.Get("picture.0")); Expect(b.GetGlobalRect().Size.X >= b.GetMinimumSize().X - 1 && _menu.GetGlobalRect().Grow(1).Encloses(new Rect2(b.GetGlobalRect().Position.X, _menu.GetGlobalRect().Position.Y, b.Size.X, 10)), $"the menu holds it at {s.X}x{s.Y} in {language}"); }
        var begin = All<Button>(_menu).First(x => x.Text == Texts.Get("start")); foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900) }) { GetWindow().Size = s; await Frames(5); Expect(GetViewportRect().Encloses(begin.GetGlobalRect()) && _menu.GetGlobalRect().Encloses(begin.GetGlobalRect()), $"the button that begins is in sight at {s.X}x{s.Y}"); await Picture("menu-" + s.X); } Texts.Language = "es"; GetWindow().Size = size; await Frames(4); if (_shade.Visible) await Push(_menu, Texts.Get("back"));
    }

    private async Task Opinions()
    {
        var size = GetWindow().Size; string words = "Me aburrí esperando a que llegara la flota. ¿Y si…? 100 %"; _said = false; _diary = new Diary(); StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day == 0 && _shown == Now, "a game"); _host.AutoPause = false; _host.Speed = 2; await Until(() => _diary.AtSpeed[2] > .2, "the diary runs"); Expect(_diary.Marks.Count == 1 && _diary.Marks[0].What.Contains("100"), "it knows which game this is: " + _diary.Marks.FirstOrDefault().What);
        int orders = _diary.Orders; Order(CommandKind.Research, 0, 0); await Frames(3); Expect(_diary.Orders == orders + 1, "it counts the orders"); await Outside(); await Press(Key.Escape);
        foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages)
        {
            GetWindow().Size = s; Texts.Language = language; _menu.Refresh(); await Frames(5); await Push(_menu, Texts.Get("say")); await Frames(8); var card = _opinionCard.GetGlobalRect(); Expect(_opinion.Visible && GetViewportRect().Grow(1).Encloses(card), $"the card fits {s.X}x{s.Y} in {language}: {card.Size}"); await Picture($"opinion-{s.X}-{language}"); await Press(Key.Escape); Expect(!_opinion.Visible && _shade.Visible, "Esc closes only the card");
        }
        GetWindow().Size = size; Texts.Language = "es"; _menu.Refresh(); await Frames(5); await Push(_menu, Texts.Get("say")); await Frames(8); Button Named(string key) => All<Button>(_opinion).First(b => b.Text == Texts.Get(key)); Expect(Named("say.keep").Disabled, "nothing to save yet");
        await Push(_opinion, Texts.Get("say.bored.6")); await Push(_opinion, Texts.Get("say.bored.0")); Expect(_bored.SetEquals([0]), "a reason takes away \"nothing\""); await Push(_opinion, Texts.Get("say.feel.0")); await Frames(5); await Click(_words.GetGlobalRect().GetCenter()); bool mute = _audio.Mute;
        foreach (char c in "m 1") { foreach (bool down in new[] { true, false }) GetViewport().PushInput(new InputEventKey { Unicode = down ? c : 0, Keycode = c == 'm' ? Key.M : c == ' ' ? Key.Space : Key.Key1, Pressed = down }, true); await Frames(2); } Expect(_words.Text == "m 1" && _audio.Mute == mute && _host.Speed == 0, $"typing is only typing: \"{_words.Text}\""); _words.Text = words; WriteOpinion(); await Frames(5); await Picture("opinion-filled");
        await Push(_opinion, Texts.Get("say.keep")); await Frames(8); Expect(System.IO.File.Exists(_keptAt), "it is written: " + _keptAt); string text = System.IO.File.ReadAllText(_keptAt); foreach (string part in new[] { words, Texts.Get("say.bored.0"), Texts.Get("say.feel.0"), Texts.Get("say.diary"), ProjectSettings.GetSetting("application/config/version").AsString() }) Expect(text.Contains(part), "it says: " + part);
        Expect(!text.Contains(OS.GetEnvironment("USERNAME"), StringComparison.OrdinalIgnoreCase) && !text.Contains(_folder), "and not who wrote it"); await Picture("opinion-kept"); await Push(_opinion, Texts.Get("say.close")); Expect(!_opinion.Visible, "it closes");
        // Quitting asks once, and only after a while
        _said = false; _diary = new Diary(); for (int i = 0; i < 700; i++) _diary.Pass(1, 1, "x", 3); Leave(); await Frames(6); Expect(_opinion.Visible && _leaving && All<Button>(_opinion).Any(b => b.Text == Texts.Get("say.leave")), "whoever leaves after a while is asked"); await Picture("opinion-leaving"); _leaving = false; CloseOpinion();
        string folder = _folder; _folder = System.IO.Path.Combine(folder, "settings.cfg"); System.IO.File.WriteAllText(_folder, ""); OpenOpinion(); _feel = 1; KeepOpinion(); await Frames(4); Expect(_opinion.Visible && _notKept.Length > 0 && _keptAt.Length == 0, "a folder that cannot be written is told: " + _notKept); _folder = folder; CloseOpinion(); if (_shade.Visible) await Push(_menu, Texts.Get("back"));
        // The end of a game offers it
        _host.Alerts.Clear(); _alert.Visible = false; _host.Alerts.Enqueue(new WorldEvent(Now.Day, EventKind.Victory, 0, -1, 0)); await Until(() => _alert.Visible, "an end"); await Frames(5); await Picture("opinion-end"); await Push(_alertButtons, Texts.Get("say")); Expect(_opinion.Visible, "the end of a game offers it"); CloseOpinion(); _host.Alerts.Clear(); _said = true;
    }
}
