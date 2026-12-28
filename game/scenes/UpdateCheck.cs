using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>A server inside the game plays the part of the real one. Nothing is asked outside and nothing is installed.</summary>
public partial class Main
{
    private async Task Updated()
    {
        var size = GetWindow().Size; var file = new byte[3_500_000]; Random.Shared.NextBytes(file); int port; using (var free = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0)) { free.Start(); port = ((IPEndPoint)free.LocalEndpoint).Port; }
        string home = $"http://127.0.0.1:{port}/"; using var server = new HttpListener(); server.Prefixes.Add(home); server.Start(); byte[]? says = null; var gives = file; int slow = 0, asked = 0;
        _ = Task.Run(async () => { try { while (true) { var c = await server.GetContextAsync(); _ = Task.Run(async () => { try { byte[]? what = says; if (c.Request.RawUrl!.EndsWith(".json", StringComparison.Ordinal)) asked++; else what = gives; if (what is null) c.Response.StatusCode = 404; else for (int i = 0; i < what.Length; i += 100_000) { await c.Response.OutputStream.WriteAsync(what.AsMemory(i, Math.Min(100_000, what.Length - i))); if (slow > 0) await Task.Delay(slow); } c.Response.Close(); } catch (Exception e) when (e is HttpListenerException or InvalidOperationException) { } }); } } catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { } });
        bool Reads(Node at, string text) => All<Label>(at).Any(l => l.IsVisibleInTree() && l.Text.Contains(text)); bool Fits(Control at) => All<Control>(at).Where(c => c.IsVisibleInTree() && c is Label or Button).All(c => at.GetGlobalRect().Grow(1).Encloses(c.GetGlobalRect()));
        string[] en = ["Look for new versions from the menu, and update with one button", "Ships that were hit go home to be mended, and come back when they are whole", "The guide explains what a siege needs"], es = ["Busca versiones nuevas desde el menú y actualiza con un botón", "Las naves tocadas vuelven a casa a repararse y regresan cuando están enteras", "La guía explica qué hace falta para un asedio"];
        byte[] Version(string v, string saves) => JsonSerializer.SerializeToUtf8Bytes(new Update(v, file.Length, Convert.ToHexStringLower(SHA256.HashData(file)), saves, en, es)); string key = SimHost.SaveKey(C); Button? Named(string text) => All<Button>(_newShade).FirstOrDefault(b => b.IsVisibleInTree() && b.Text == text);
        int installed = 0; bool refuse = false; _install = (u, at, folder) => { if (refuse) throw new IOException("no"); if (File.Exists(at) && folder == GameFolder) installed++; }; _noQuit = true; _byHand = false;
        try
        {
            // Nothing new, nobody there, and something new
            Texts.Language = "es"; UseUpdates(home); if (!_shade.Visible) OpenMenu(); await Frames(3); Expect(asked == 0, "a check never asks outside"); await Push(_menu, T("new.look")); await Until(() => Reads(_menu, T("new.latest", VersionNow)), "it says that this is the newest"); await Picture("update-none");
            says = [1, 2]; await Push(_menu, T("new.look")); await Until(() => Reads(_menu, T("new.silent")), "or that nobody answered"); Expect(!Reads(_menu, T("new.see")) && _new is null, "and offers nothing");
            says = Version(VersionNow, key); await Push(_menu, T("new.look")); await Until(() => Reads(_menu, T("new.latest", VersionNow)), "the same version is not new"); says = Version("99.0.0", key); await LookForNew(false); await Frames(3); Expect(_menu.IsVisibleInTree() && All<Button>(_menu).Any(b => b.Text == T("new.see")), "a new one is told in the menu"); await Picture("update-menu");
            await Push(_menu, T("new.start")); var f = new ConfigFile(); f.Load(SettingsPath); Expect(!_lookOnStart && !f.GetValue("game", "updates").AsBool(), "looking on start can be turned off, and is kept"); _lookOnStart = true; ReadSettings(); Expect(!_lookOnStart, "and is read again"); await Push(_menu, T("new.start")); Expect(_lookOnStart, "and on");

            // The card, in every size and both languages, installed and not
            foreach (var s in new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) }) foreach (string language in Texts.Languages) foreach (bool hand in new[] { false, true })
            {
                GetWindow().Size = s; Texts.Language = language; _byHand = hand; says = Version("99.0.0", hand ? "other" : key); await LookForNew(false); _menu.Refresh(); await Frames(5); await Push(_menu, T("new.see")); await Frames(8); string at = $"{s.X}x{s.Y} in {language}, by hand {hand}";
                Expect(_newShade.Visible && GetViewportRect().Grow(1).Encloses(_newCard.GetGlobalRect()) && Fits(_newCard), $"the card fits {at}: {_newCard.Size}"); Expect(Reads(_newShade, (language == "es" ? es : en)[1]) && Reads(_newShade, T(hand ? "new.breaks" : "new.keeps")), "it tells what is new and what becomes of the saves"); Expect(Named(T("new.update")) is null == hand && Named(T("new.page")) is not null, "only an installed game updates itself"); await Frames(40); await Picture($"update-{s.X}-{language}{(hand ? "-hand" : "")}"); await Press(Key.Escape); Expect(!_newShade.Visible && _shade.Visible, "Esc closes only the card");
            }
            string wide = string.Concat(Enumerable.Repeat("palabras largas ", 20)); says = JsonSerializer.SerializeToUtf8Bytes(new Update("99.0.0", 9, new string('a', 64), "other", en, [.. Enumerable.Repeat(wide, 20)])); GetWindow().Size = new Vector2I(1024, 600); Texts.Language = "es"; _byHand = true; await LookForNew(false); await Push(_menu, T("new.see")); await Frames(8); Expect(GetViewportRect().Grow(1).Encloses(_newCard.GetGlobalRect()), $"even the longest news fit: {_newCard.Size}"); await Frames(40); await Picture("update-longest"); await Press(Key.Escape);
            GetWindow().Size = size; Texts.Language = "es"; _byHand = false; says = Version("99.0.0", key); await LookForNew(false);

            // Before any game: stopped, broken, refused, and then good
            slow = 40; await Push(_menu, T("new.see")); await Frames(8); await Push(_newShade, T("new.update")); await Until(() => _updates!.Got > 1_000_000 && _step == Step.Coming, "it downloads"); await Frames(6); await Picture("update-coming"); await Push(_newShade, T("new.stop")); await Until(() => !File.Exists(Path.Combine(NewFolder, Updates.SetupName("99.0.0"))), "stopping leaves nothing"); await Frames(20); Expect(_step == Step.Told && installed == 0 && Named(T("new.update")) is not null, "and it can begin again");
            slow = 0; gives = file[..^5]; await Push(_newShade, T("new.update")); await Until(() => _step == Step.Lost, "a broken download is told"); await Frames(6); await Picture("update-lost"); gives = file; refuse = true; await Push(_newShade, T("new.again")); await Until(() => _step == Step.Refused, "an installer that does not start is told"); Expect(_trying == "" && installed == 0, "and forgotten");
            refuse = false; await Push(_newShade, T("new.again")); await Until(() => installed == 1, "the installer gets a whole file"); await Frames(4); await Picture("update-ready"); f = new ConfigFile(); f.Load(SettingsPath); Expect(f.GetValue("game", "trying").AsString() == "99.0.0", "the next start will know"); Expect(!File.Exists(AutosavePath), "there was nothing to save"); await Press(Key.Escape); Expect(_newShade.Visible, "it cannot be left half way");

            // The next start tells how it went, once
            _step = Step.Told; CloseNew(); _trying = ""; ReadSettings(); StartUpdates(true); Expect(_menu.Message == T("new.failed", "99.0.0", VersionNow), "an update that did not happen is told: " + _menu.Message); ReadSettings(); Expect(_trying == "", "once"); _trying = VersionNow; StartUpdates(true); Expect(_menu.Message == T("new.done", VersionNow), "and one that did"); await Frames(3); await Picture("update-done"); _byHand = false; _menu.Message = "";

            // In a game: it is saved first, and a game that cannot be saved is not risked
            StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day == 0 && _shown == Now, "a game"); _host.AutoPause = false; _host.Speed = 3; await Until(() => Now.Day > 40, "that runs"); await LookForNew(false); Expect(_status.Text == T("new.out", "99.0.0"), "it is told in passing"); await Press(Key.Escape); await Frames(3); if (!_shade.Visible) await Press(Key.Escape); int day = Now.Day;
            File.Delete(AutosavePath); Directory.CreateDirectory(AutosavePath); await Push(_menu, T("new.see")); await Frames(8); await Push(_newShade, T("new.update")); await Until(() => _step == Step.Unsaved, "a game that cannot be saved stops it"); Expect(installed == 1, "nothing is installed"); Directory.Delete(AutosavePath);
            await Push(_newShade, T("new.again")); await Until(() => installed == 2, "with the game saved it goes on"); Expect(new FileInfo(AutosavePath).Length > 1000 && _menu.Message.Length == 0, "the game is on the disk"); _step = Step.Told; CloseNew(); Load(AutosavePath); await Until(() => !_loading && Now.Day == day, "and opens where it was");
        }
        finally { _noQuit = false; _install = Updates.Install; EndUpdates(); _new = null; server.Close(); GetWindow().Size = size; Texts.Language = "es"; _newShade.Visible = false; if (_shade.Visible) _menu.Refresh(); }
    }

    /// <summary>Asks the real place, once. Not part of the usual check.</summary>
    private async Task UpdatedOnline()
    {
        UseUpdates(Updates.Home); _looking = false; await Push(_menu, T("new.look")); await Until(() => !_looking && _looked != T("new.looking"), "an answer"); Expect(_new is not null || _looked == T("new.latest", VersionNow), _new is null ? _looked : T("new.out", _new.Version)); await Picture("update-online"); EndUpdates();
    }

    /// <summary>Updates an installed game for real, from a server that --updates names. Not part of the usual check.</summary>
    private async Task UpdatedForReal()
    {
        Expect(Updates.Installed(GameFolder), "this copy is installed"); await Until(() => _new is not null, "a newer version"); if (_new is null) return; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && _shown == Now, "a game"); await Press(Key.Escape); await Push(_menu, T("new.see")); await Frames(8); await Push(_newShade, T("new.update")); await Until(() => _step is not (Step.Told or Step.Coming), "it arrives"); Expect(_step == Step.Ready, "and is ready: " + _step); await Frames(120);
    }
}
