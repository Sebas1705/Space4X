using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Space4X.Host;

/// <summary>A newer version of the game.</summary>
/// <param name="Size">Bytes of its installer.</param>
/// <param name="Saves">Which saves it opens: the <see cref="SimHost.SaveKey"/> of that version.</param>
public sealed record Update(string Version, long Size, string Sha256, string Saves, string[] En, string[] Es)
{
    public string[] News => Texts.Language == "es" ? Es : En;
}

/// <summary>
/// Looks for a newer version, fetches its installer and starts it. It asks for one small file and sends nothing about the player or the game.
/// Every address is made here from the version, so the file that is read cannot send the game anywhere else.
/// </summary>
public sealed partial class Updates : IDisposable
{
    public const string Home = "https://github.com/Sebas1705/Space4X/releases/", Manifest = "Space4X-update.json";
    /// <summary>Held by the game while it runs: the installer waits for it.</summary>
    public const string Running = "Space4X.Running";
    private const int MaxManifest = 64 * 1024, MaxNews = 5, MaxLine = 140; private const long MaxSetup = 1L << 30;

    private readonly HttpClient _web; private readonly string _home; private readonly Version _mine; private long _got;
    public string Current { get; } public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(20);
    /// <summary>Bytes of the installer that have arrived.</summary>
    public long Got => Interlocked.Read(ref _got);

    /// <param name="home">Only the real one, or a server on this computer for tests.</param>
    public Updates(string current, string home = Home)
    {
        if (home != Home && !(Uri.TryCreate(home, UriKind.Absolute, out var u) && u is { Scheme: "http", IsLoopback: true } && home.EndsWith('/'))) throw new ArgumentException("Not a place for updates.", nameof(home));
        _mine = Number(current) ?? throw new ArgumentException("Not a version.", nameof(current)); Current = current; _home = home;
        _web = new HttpClient(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(8), UseCookies = false, MaxAutomaticRedirections = 5 }) { Timeout = Timeout.InfiniteTimeSpan }; _web.DefaultRequestHeaders.UserAgent.ParseAdd("Space4X");
    }

    public void Dispose() => _web.Dispose();

    /// <summary>Three plain numbers, or nothing.</summary>
    public static Version? Number(string? text) => text is not null && Plain().IsMatch(text) && Version.TryParse(text, out var v) ? v : null;
    [GeneratedRegex(@"\A(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\z")] private static partial Regex Plain();
    [GeneratedRegex(@"\A[0-9a-f]{64}\z")] private static partial Regex Sum();

    public static string SetupName(string version) => $"Space4X-{version}-windows-setup.exe";
    /// <summary>Where a person can read about it and get it by hand.</summary>
    public static string PageOf(string version) => Home + "tag/v" + version;

    /// <summary>What the file says, or nothing when it is no newer than this game.</summary>
    public Update? Read(ReadOnlySpan<byte> json)
    {
        try
        {
            var u = JsonSerializer.Deserialize<Update>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Empty.");
            if (Number(u.Version) is not { } v || u.Size is <= 0 or > MaxSetup || u.Sha256 is null || !Sum().IsMatch(u.Sha256) || u.Saves is null) throw new InvalidDataException("It does not describe a version.");
            static string[] Lines(string[]? all) => [.. (all ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Take(MaxNews).Select(x => x.Length > MaxLine ? x[..MaxLine] + "…" : x)];
            return v > _mine ? u with { En = Lines(u.En), Es = Lines(u.Es) } : null;
        }
        catch (JsonException e) { throw new InvalidDataException(e.Message); }
    }

    /// <summary>The newest version, or nothing when this is it. Throws <see cref="IOException"/> or a relative when nobody answers.</summary>
    public Task<Update?> Look(CancellationToken stop) => Tidy(async () =>
    {
        using var late = CancellationTokenSource.CreateLinkedTokenSource(stop); late.CancelAfter(Patience);
        using var answer = await _web.GetAsync(_home + "latest/download/" + Manifest, HttpCompletionOption.ResponseHeadersRead, late.Token).ConfigureAwait(false);
        if (answer.StatusCode == HttpStatusCode.NotFound) return null; // the newest one was published without this file
        answer.EnsureSuccessStatusCode(); await using var from = await answer.Content.ReadAsStreamAsync(late.Token).ConfigureAwait(false);
        var all = new byte[MaxManifest + 1]; int n = await from.ReadAtLeastAsync(all, all.Length, false, late.Token).ConfigureAwait(false);
        return n > MaxManifest ? throw new InvalidDataException("Too long.") : Read(all.AsSpan(0, n));
    }, stop);

    /// <summary>Brings the installer to this folder and checks it. A file that is not the promised one is removed.</summary>
    public Task<string> Fetch(Update u, string folder, CancellationToken stop) => Tidy(async () =>
    {
        Interlocked.Exchange(ref _got, 0); Directory.CreateDirectory(folder); string path = Path.Combine(folder, SetupName(u.Version)); bool good = false;
        try
        {
            using var late = CancellationTokenSource.CreateLinkedTokenSource(stop); late.CancelAfter(Patience);
            using var answer = await _web.GetAsync($"{_home}download/v{u.Version}/{SetupName(u.Version)}", HttpCompletionOption.ResponseHeadersRead, late.Token).ConfigureAwait(false); answer.EnsureSuccessStatusCode();
            await using (var from = await answer.Content.ReadAsStreamAsync(late.Token).ConfigureAwait(false)) await using (var to = File.Create(path))
            {
                using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var part = new byte[128 * 1024];
                while (true)
                {
                    late.CancelAfter(Patience); int n = await from.ReadAsync(part, late.Token).ConfigureAwait(false); if (n == 0) break; // slow is fine, silent is not
                    if (Interlocked.Add(ref _got, n) > u.Size) throw new InvalidDataException("It is longer than it should be.");
                    sum.AppendData(part, 0, n); await to.WriteAsync(part.AsMemory(0, n), late.Token).ConfigureAwait(false);
                }
                if (Got != u.Size || Convert.ToHexStringLower(sum.GetHashAndReset()) != u.Sha256) throw new InvalidDataException("It is not the file that was promised.");
            }
            good = true; return path;
        }
        finally { if (!good) try { File.Delete(path); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }, stop);

    /// <summary>Whoever gives up gets a cancellation, and everything else that can go wrong outside is an <see cref="IOException"/>.</summary>
    private static async Task<T> Tidy<T>(Func<Task<T>> work, CancellationToken stop)
    {
        try { return await work().ConfigureAwait(false); }
        catch (Exception) when (stop.IsCancellationRequested) { throw new OperationCanceledException(stop); }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or UnauthorizedAccessException or InvalidDataException) { throw new IOException(e.Message, e); }
    }

    /// <summary>Whether the installer put the game in this folder. Another copy cannot be updated by it.</summary>
    public static bool Installed(string folder) => OperatingSystem.IsWindows() && File.Exists(Path.Combine(folder, "unins000.exe"));

    /// <summary>How the installer is started: it shows how far it is, asks nothing, waits for the game to end and opens it again.</summary>
    public static ProcessStartInfo Setup(string file, string folder)
    {
        var how = new ProcessStartInfo(file) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(file)! };
        foreach (string a in new[] { "/SILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/CURRENTUSER", "/DIR=" + Path.TrimEndingDirectorySeparator(folder), "/relaunch=1" }) how.ArgumentList.Add(a); return how;
    }

    /// <summary>Checks the file once more and starts it, without letting anybody change it in between.</summary>
    public static void Install(Update u, string file, string folder)
    {
        using var held = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (Convert.ToHexStringLower(SHA256.HashData(held)) != u.Sha256) throw new IOException("It is not the file that was promised.");
        try { using var p = Process.Start(Setup(file, folder)); } catch (System.ComponentModel.Win32Exception e) { throw new IOException(e.Message, e); }
    }
}
