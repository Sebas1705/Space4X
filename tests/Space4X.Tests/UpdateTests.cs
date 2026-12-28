using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Space4X.Host;
using Xunit;

namespace Space4X.Tests;

/// <summary>A newer version is found, fetched and checked, and nothing else is ever installed.</summary>
[Collection("Host")] // the language of the texts is shared
public class UpdateTests : IDisposable
{
    private static readonly byte[] Setup = [.. Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7))];
    private readonly HttpListener _server = new(); private readonly string _home, _folder = Directory.CreateTempSubdirectory("space4x-update").FullName;
    private readonly List<string> _asked = []; private readonly Dictionary<string, Func<HttpListenerResponse, Task>> _answers = []; private string? _agent; private int _headers;

    public UpdateTests()
    {
        using (var free = new TcpListener(IPAddress.Loopback, 0)) { free.Start(); _home = $"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}/"; }
        _server.Prefixes.Add(_home); _server.Start(); _ = Serve();
    }

    private async Task Serve()
    {
        try
        {
            while (true)
            {
                var c = await _server.GetContextAsync(); lock (_asked) { _asked.Add(c.Request.RawUrl!); _agent = c.Request.UserAgent; _headers = c.Request.Headers.Count; }
                _ = Task.Run(async () => { try { if (_answers.TryGetValue(c.Request.RawUrl!, out var a)) await a(c.Response); else c.Response.StatusCode = 404; c.Response.Close(); } catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { } });
            }
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { }
    }

    public void Dispose() { _server.Close(); Directory.Delete(_folder, true); }

    private static Update New(string version = "0.3.0") => new(version, Setup.Length, Convert.ToHexStringLower(SHA256.HashData(Setup)), "k", ["Better"], ["Mejor"]);
    private static byte[] Json(object o) => JsonSerializer.SerializeToUtf8Bytes(o);
    private void Give(string path, byte[] what) => _answers[path] = r => r.OutputStream.WriteAsync(what).AsTask();
    private const string Asked = "/latest/download/Space4X-update.json", Got = "/download/v0.3.0/Space4X-0.3.0-windows-setup.exe";
    private Updates Mine(string version = "0.2.0", double patience = 10) => new(version, _home) { Patience = TimeSpan.FromSeconds(patience) };

    [Theory]
    [InlineData("0.2.0", "0.2.0", false)] [InlineData("0.2.0", "0.1.9", false)] [InlineData("0.2.0", "0.2.1", true)] [InlineData("0.9.0", "0.10.0", true)] [InlineData("1.0.0", "0.99.99", false)]
    public void Only_a_higher_number_is_newer(string mine, string other, bool newer) { using var u = Mine(mine); Assert.Equal(newer, u.Read(Json(New(other))) is not null); }

    [Theory]
    [InlineData("")] [InlineData("{}")] [InlineData("[]")] [InlineData("null")] [InlineData("<html>")] [InlineData("{\"version\":5}")]
    public void Anything_else_is_refused(string text) { using var u = Mine(); Assert.Throws<InvalidDataException>(() => u.Read(Encoding.UTF8.GetBytes(text))); }

    [Theory]
    [InlineData("v0.3.0")] [InlineData("0.3")] [InlineData("0.3.0-beta.1")] [InlineData("0.3.0/../../x")] [InlineData("0.3.0\n")] [InlineData("00.3.0")] [InlineData("٠.٣.٠")] [InlineData("99999999999.0.0")]
    public void A_version_is_three_plain_numbers(string version) { using var u = Mine(); Assert.Null(Updates.Number(version)); Assert.Throws<InvalidDataException>(() => u.Read(Json(New(version)))); }

    [Fact] public void Its_numbers_must_make_sense()
    {
        using var u = Mine(); foreach (var bad in new[] { New() with { Size = 0 }, New() with { Size = long.MaxValue }, New() with { Sha256 = "abc" }, New() with { Sha256 = new string('A', 64) }, New() with { Sha256 = null! }, New() with { Saves = null! } }) Assert.Throws<InvalidDataException>(() => u.Read(Json(bad)));
        var few = u.Read(Json(New() with { En = null!, Es = [.. Enumerable.Repeat(new string('x', 5000), 50), " "] }))!; Assert.Empty(few.En); Assert.Equal(5, few.Es.Length); Assert.All(few.Es, x => Assert.True(x.Length < 150));
    }

    [Theory]
    [InlineData("http://example.com/")] [InlineData("https://example.com/")] [InlineData("http://127.0.0.1.example.com/")] [InlineData("file:///c:/")] [InlineData("http://localhost:1")]
    public void It_asks_nobody_else(string home) => Assert.Throws<ArgumentException>(() => new Updates("0.2.0", home));

    [Fact] public async Task It_looks_once_and_says_nothing_about_the_player()
    {
        Give(Asked, Json(New())); using var u = Mine(); var found = await u.Look(default); Assert.Equal("0.3.0", found!.Version); Assert.Equal([Asked], _asked); Assert.Equal("Space4X", _agent); Assert.True(_headers <= 2, $"{_headers} headers");
        Texts.Language = "es"; Assert.Equal(["Mejor"], found.News); Texts.Language = "en"; Assert.Equal(["Better"], found.News);
    }

    [Fact] public async Task No_news_is_not_an_error() { using var u = Mine(); Assert.Null(await u.Look(default)); }

    [Fact] public async Task Trouble_is_always_told_in_the_same_way()
    {
        using var u = Mine(patience: .5); _answers[Asked] = r => { r.StatusCode = 500; return Task.CompletedTask; }; await Assert.ThrowsAsync<IOException>(() => u.Look(default));
        Give(Asked, new byte[70_000]); await Assert.ThrowsAsync<IOException>(() => u.Look(default)); Give(Asked, "<html>"u8.ToArray()); await Assert.ThrowsAsync<IOException>(() => u.Look(default));
        _answers[Asked] = _ => Task.Delay(3000); await Assert.ThrowsAsync<IOException>(() => u.Look(default)); _server.Close(); await Assert.ThrowsAsync<IOException>(() => u.Look(default));
    }

    [Fact] public async Task The_installer_arrives_whole() { Give(Got, Setup); using var u = Mine(); string at = await u.Fetch(New(), Path.Combine(_folder, "ñ a"), default); Assert.Equal(Setup, File.ReadAllBytes(at)); Assert.Equal(Setup.Length, u.Got); Assert.Equal([Got], _asked); }

    [Fact] public async Task Any_other_file_is_thrown_away()
    {
        using var u = Mine(patience: .5); var other = Setup.ToArray(); other[^1]++;
        foreach (byte[] bad in new[] { other, Setup[..^1], [.. Setup, 0], [] }) { Give(Got, bad); await Assert.ThrowsAsync<IOException>(() => u.Fetch(New(), _folder, default)); Assert.Empty(Directory.GetFiles(_folder)); }
        _answers[Got] = async r => { await r.OutputStream.WriteAsync(Setup.AsMemory(0, 1000)); await r.OutputStream.FlushAsync(); await Task.Delay(3000); }; await Assert.ThrowsAsync<IOException>(() => u.Fetch(New(), _folder, default)); Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact] public async Task It_can_be_stopped()
    {
        using var u = Mine(); using var stop = new CancellationTokenSource(); _answers[Got] = async r => { await r.OutputStream.WriteAsync(Setup.AsMemory(0, 1000)); await r.OutputStream.FlushAsync(); await Task.Delay(3000); };
        var work = u.Fetch(New(), _folder, stop.Token); while (u.Got == 0 && !work.IsCompleted) await Task.Delay(10); stop.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => work); Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact] public void A_file_that_changed_is_not_started() { string at = Path.Combine(_folder, "x.exe"); File.WriteAllBytes(at, [1, 2, 3]); Assert.Throws<IOException>(() => Updates.Install(New(), at, _folder)); }

    [Fact] public void The_installer_gets_the_folder_of_the_game()
    {
        var how = Updates.Setup(Path.Combine(_folder, "s.exe"), "C:\\Juegos de Peña\\Space4X" + Path.DirectorySeparatorChar); Assert.Contains("/DIR=C:\\Juegos de Peña\\Space4X", how.ArgumentList); Assert.Contains("/relaunch=1", how.ArgumentList); Assert.False(how.UseShellExecute); Assert.False(Updates.Installed(_folder));
    }

    [Fact] public void Saves_open_only_with_the_same_key() { Assert.Matches(@"\A\d+\.\d+\.[0-9a-f]{16}\z", SimHost.SaveKey(Env.Content)); Assert.Equal(SimHost.SaveKey(Env.Content), SimHost.SaveKey(SimHost.LoadContent())); }

    [Fact] public void Everything_is_said_in_both_languages() => Assert.All(UpdateTexts.All, t => { Assert.False(string.IsNullOrWhiteSpace(t.Value.En)); Assert.False(string.IsNullOrWhiteSpace(t.Value.Es)); Assert.Equal(t.Value.En.Count(c => c == '{'), t.Value.Es.Count(c => c == '{')); });
}
