using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>Tells about a newer version and, when the player wants it, fetches it, saves the game and hands over to the installer.</summary>
public partial class Main
{
    private enum Step { Told, Coming, Ready, Lost, Unsaved, Refused }
    private readonly Page _newPage = new(); private Control _newShade = null!; private Glass _newCard = null!; private int _newFit; private Step _step;
    private Updates? _updates; private Update? _new; private CancellationTokenSource? _newStop; private bool _lookOnStart = true, _looking, _savingFirst, _byHand; private string _looked = "", _trying = "", _setup = ""; private long _toldAt = -1;
    private Action<Update, string, string> _install = Updates.Install; private static System.Threading.Mutex? _running;
    private static string VersionNow => ProjectSettings.GetSetting("application/config/version").AsString();
    private static string GameFolder => Path.GetDirectoryName(OS.GetExecutablePath())!;
    private static string NewFolder => Path.Combine(Path.GetTempPath(), "Space4X-update");

    private void BuildUpdate()
    {
        _newShade = new ColorRect { Color = new Color(0, 0, .02f, .55f), Visible = false }; _newShade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_newShade);
        _newShade.AddChild(_newCard = new Glass(_newPage, 20, new Color("8cc3ff"), .88f)); _newShade.Resized += PlaceNew; _newCard.Resized += PlaceNew; _newPage.CustomMinimumSize = new Vector2(600, 0);
        _menu.Notice = NoticeNew; _menu.Settings = SetNew;
    }

    private void PlaceNew() => _newCard.Position = ((_newShade.Size - _newCard.Size) / 2).Max(Vector2.Zero).Round();

    /// <summary>Only a packaged game looks by itself. The argument --updates lets a server on this computer play the part of the real one.</summary>
    private void StartUpdates(bool test)
    {
        bool packaged = OS.HasFeature("template"); string home = Arg("--updates", ""); if (packaged) _running ??= new System.Threading.Mutex(false, Updates.Running); _byHand = !Updates.Installed(GameFolder);
        if (_trying.Length > 0) { _menu.Message = _trying == VersionNow ? T("new.done", VersionNow) : T("new.failed", _trying, VersionNow); _trying = ""; KeepSettings(); _menu.Refresh(); }
        if (!test) try { if (Directory.Exists(NewFolder)) foreach (string old in Directory.GetFiles(NewFolder, Updates.SetupName("*"))) File.Delete(old); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // the installer may still be closing
        if (home.Length == 0 && (test || !packaged)) return; UseUpdates(home.Length > 0 ? home : Updates.Home); if (_lookOnStart) _ = LookForNew(false);
    }

    private void UseUpdates(string home) { _updates?.Dispose(); _updates = new Updates(VersionNow, home); }
    private void EndUpdates() { _newStop?.Cancel(); _updates?.Dispose(); _updates = null; }

    /// <param name="asked">The player wants an answer in any case. On start, silence is fine.</param>
    private async Task LookForNew(bool asked)
    {
        if (_looking) return; if (_updates is null) UseUpdates(Updates.Home); var with = _updates!; _looking = true; _looked = T("new.looking"); if (asked) _menu.Refresh(); string said = "";
        try { _new = await with.Look(CancellationToken.None); if (asked && _new is null) said = "new.latest"; } catch (IOException) { if (asked) said = "new.silent"; } catch (ObjectDisposedException) { return; } finally { _looking = false; }
        if (_updates != with) return; _looked = said.Length > 0 ? T(said, VersionNow) : ""; if (_shade.Visible) _menu.Refresh(); else if (_new is not null) Say(T("new.out", _new.Version));
    }

    // ---- in the menu ---------------------------------------------------------------------------------------------------------

    private void NoticeNew(Page p) { if (_new is null) return; p.Text(T("new.out", _new.Version), Skin.Gold, 17); p.Buttons(new Act(T("new.see"), OpenNew, On: true)); }

    private void SetNew(Page p)
    {
        p.Text(T("new.title") + " · " + VersionNow); p.Buttons(new Act(T("new.start"), () => { _lookOnStart = !_lookOnStart; KeepSettings(); _menu.Refresh(); }, On: _lookOnStart, Tip: T("new.start.tip")), new Act(T("new.look"), () => _ = LookForNew(true), !_looking, Tip: T("new.start.tip")));
        if (_looked.Length > 0) p.Note(_looked);
    }

    // ---- the card ------------------------------------------------------------------------------------------------------------

    private void OpenNew() { if (_new is null || _newShade.Visible) return; _step = Step.Told; _newPage.Arrive(); _newShade.Visible = true; WriteNew(); }
    private void CloseNew() { if (_step == Step.Ready) return; _newStop?.Cancel(); _newShade.Visible = false; }
    private static string Mega(long bytes) => (bytes / 1_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private void WriteNew()
    {
        if (_new is not { } u) return; var p = _newPage; p.Begin(); p.Title(T("new.out", u.Version)); p.Note(T("new.have", VersionNow)); p.Model("explorer", 130, 0);
        if (_step is Step.Coming or Step.Ready)
        {
            long got = _step == Step.Ready ? u.Size : _updates!.Got; _toldAt = got / 1_000_000; p.Bar(T("new.coming"), T("new.much", Mega(got), Mega(u.Size)), got / (double)u.Size, Skin.Gold); if (_step == Step.Ready) p.Text(T("new.ready"), Skin.Gold); else p.Buttons(new Act(T("new.stop"), StopNew));
        }
        else
        {
            p.Text(T("new.news"), Skin.Gold, 17); if (u.News.Length == 0) p.Note(T("new.none")); foreach (string line in u.News) p.Text("• " + line); bool opens = u.Saves == SimHost.SaveKey(C); p.Text(T(opens ? "new.keeps" : "new.breaks"), opens ? Good : Bad);
            p.Note(_byHand ? T("new.hand") : T("new.how", Mega(u.Size))); if (_step != Step.Told) p.Text(T(_step switch { Step.Lost => "new.lost", Step.Unsaved => "new.unsaved", _ => "new.refused" }), Bad);
            var page = new Act(T("new.page"), () => OS.ShellOpen(Updates.PageOf(u.Version)), On: _byHand); var later = new Act(T("new.later"), CloseNew); p.Buttons(_byHand ? [page, later] : [new Act(T(_step == Step.Told ? "new.update" : "new.again"), () => _ = FetchNew(), On: true), page, later]);
        }
        p.End(); _newFit = 4;
    }

    private void WatchNew() { if (_newFit > 0) { _newFit--; _newCard.ResetSize(); PlaceNew(); } if (_newShade.Visible && _step == Step.Coming && _updates is { } u && u.Got / 1_000_000 != _toldAt) WriteNew(); }
    private void StopNew() { _newStop?.Cancel(); _step = Step.Told; WriteNew(); }

    private async Task FetchNew()
    {
        if (_new is not { } u || _updates is not { } with || _step is Step.Coming or Step.Ready) return; using var stop = _newStop = new CancellationTokenSource(); _step = Step.Coming; WriteNew();
        try { _setup = await with.Fetch(u, NewFolder, stop.Token); }
        catch (OperationCanceledException) { return; }
        catch (Exception e) when (e is IOException or ObjectDisposedException) { if (!IsInsideTree() || stop.IsCancellationRequested) return; _step = Step.Lost; WriteNew(); return; }
        finally { if (_newStop == stop) _newStop = null; }
        if (stop.IsCancellationRequested) return; _step = Step.Ready; WriteNew(); if (_started && _shown is { Human: >= 0 }) { _savingFirst = true; _host.Save(AutosavePath); } else InstallNew();
    }

    /// <summary>Takes the answer about the game that is saved before installing.</summary>
    private bool SavedFirst(SimHost.Notice what)
    {
        if (!_savingFirst || what == SimHost.Notice.LoadFailed) return false; _savingFirst = false; if (what == SimHost.Notice.Saved) InstallNew(); else { _step = Step.Unsaved; WriteNew(); } return true;
    }

    private void InstallNew()
    {
        try { _trying = _new!.Version; KeepSettings(); _install(_new, _setup, GameFolder); Quit(); }
        catch (IOException e) { GD.PushWarning("The installer did not start: " + e.Message); _trying = ""; KeepSettings(); _step = Step.Refused; WriteNew(); }
    }
}
