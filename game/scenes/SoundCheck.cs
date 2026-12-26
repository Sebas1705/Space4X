using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using Space4X.Sound;

namespace Space4X.Game;

/// <summary>The part of the self-check that listens. Nothing comes out of the loudspeakers: it reads what was played and records the mix, so that it can be measured.</summary>
public partial class Main
{
    private AudioEffectRecord? _tape;
    private void Record() { if (_out is null) return; if (_tape is null) AudioServer.AddBusEffect(0, _tape = new AudioEffectRecord()); _tape.SetRecordingActive(true); }
    private void Stop(string name) { if (_out is null || _tape is null) return; var s = _tape.GetRecording(); _tape.SetRecordingActive(false); Expect(s is not null && s.Data.Length > 0, $"a recording of {name}"); s?.SaveToWav($"{_out}/{name}.wav"); }

    private async Task Listen()
    {
        int Times(string cue) => _audio.Log.Count(x => x == cue); async Task Heard(string cue, string what, double seconds = 5) => await Until(() => Times(cue) > 0, $"{what} ({cue})", seconds);
        float Loud(string bus) => AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(bus)); HSlider Bar(int i) => All<Slide>(_menu).ElementAt(i).Bar; string File() => System.IO.File.Exists(SettingsPath) ? System.IO.File.ReadAllText(SettingsPath) : "";

        // The menu: its music, its volumes and the voices of the peoples
        await Until(() => _audio.Ready_ && _audio.Phrases > 0, "the sounds are made and the music begins"); Record(); Expect(_audio.Mood == Mood.Title, "with the mood of the title");
        foreach (string language in new[] { "en", "es" }) { Texts.Language = language; _menu.Refresh(); await Frames(3); Expect(All<Label>(_menu).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("music")) && All<Label>(_menu).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("effects")), $"both volumes have a name in {language}"); } await Picture("menu");
        var r = Bar(0).GetGlobalRect(); await Click(new Vector2(r.Position.X + r.Size.X * .3f, r.GetCenter().Y)); Expect(_audio.Music is > .15f and < .45f && File().Contains("music="), $"a click on the bar sets the music to {_audio.Music:P0} and it is kept"); await Until(() => Math.Abs(Loud("Music") - 20 * Mathf.Log(_audio.Music * _audio.Music) / Mathf.Log(10)) < 1, "and it sounds so");
        Bar(0).Value = 0; await Frames(3); Expect(Loud("Music") <= -79 && Loud("Effects") > -79, "without music the effects go on"); Bar(0).Value = 70; Bar(1).Value = 0; await Frames(3); Expect(Loud("Effects") <= -79 && Loud("Music") > -79, "and the other way round"); Bar(1).Value = 70; await Frames(3);
        await Press(Key.M); Expect(_audio.Mute && Loud("Music") <= -79 && Loud("Effects") <= -79 && File().Contains("mute=true"), "M silences everything and it is kept"); await Press(Key.M); Expect(!_audio.Mute && Loud("Effects") > -79, "and M brings it back");
        await Press(Key.M); Bar(1).Value = 65; await Frames(4); Expect(!_audio.Mute && Mathf.IsEqualApprox(_audio.Effects, .65f), "moving a volume ends the silence"); Bar(1).Value = 70;
        for (int i = 1; i < C.Species.Length; i++) { await Push(_menu, Texts.Get("being." + C.Species[i].Id)); await Heard("voice." + C.Species[i].Id, "a people speaks when it is chosen"); } await Push(_menu, Texts.Get("being." + C.Species[0].Id)); await Heard("voice." + C.Species[0].Id, "and so does the first"); await Settle(6); Stop("title");
        _audio.Music = .4f; KeepSettings(); _audio.Music = .9f; ReadSettings(); Expect(Mathf.IsEqualApprox(_audio.Music, .4f), "what was kept comes back"); foreach (string bad in new[] { "not a file of settings", "[sound]\nmusic=\"loud\"\neffects=nan\nmute=7\n", "[sound]\nmusic=900\n" }) { System.IO.File.WriteAllText(SettingsPath, bad); _audio.Music = _audio.Effects = .7f; ReadSettings(); Expect(_audio.Music is >= 0 and <= 1 && _audio.Effects is >= 0 and <= 1, "damaged settings do no harm"); }
        _audio.Music = _audio.Effects = .7f; _audio.Mute = false; KeepSettings();

        // A game: buttons, orders, refusals and the clock
        int phrases = _audio.Phrases; _host.AutoPause = false; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); await Until(() => _audio.Key == new Composer(15).Key && _audio.Phrases > phrases, "with music of its own"); await Until(() => _audio.Mood == Mood.Peace, "of peace"); await Heard("ui.dive", "going into a system");
        await Until(() => _audio.Ready_ && _map.Inside == Now.Me!.Capital, "at home"); Record(); int home = Now.Me!.Capital; await Outside(); await Heard("ui.rise", "and out of it"); int next = Now.Lanes.Select(l => l.A == home ? l.B : l.B == home ? l.A : -1).First(x => x >= 0);
        await ClickSystem(next); await Heard("ui.star", "a system answers"); await Push(_tabs, Texts.Get("tab.Research")); await Heard("ui.tab", "a page too"); await Press(Key.Space); await Heard("ui.go", "the clock starts"); await Press(Key.Key3); await Heard("ui.faster", "goes faster"); await Press(Key.Space); await Heard("ui.pause", "and stops");
        await Push(_tabs, Texts.Get("tab.System")); await Push(_page, Texts.Get("do.claim", C.Rules.ClaimCost / 1000, C.Rules.ClaimDays)); await Heard("order.Claim", "an order is answered"); await Heard("ui.click", "and its button clicks"); int no = Times("ui.no"); Order(CommandKind.Claim, home); await Until(() => Times("ui.no") > no, "an order that is refused sounds different"); Expect(Times("order.Claim") == 1, "and is not answered");
        _host.OrderShips(0, 1); await Heard("order.BuildShip", "ships that are ordered from the navy page"); await Settle(12); Stop("peace");

        // A battle and a siege at home
        await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 0, home, 24, 14, 10); Put(w, 1, home, 24, 14, 6); }); await Visit(home); Record(); Expect(_audio.Mood == Mood.War, "war changes the music"); await Until(() => Loud("War") > -8, "and the drums come in", 6); _host.Speed = 1; foreach (string gun in new[] { "needle", "arc", "skin" }) await Heard("space." + gun, "the battle can be heard", 15); await Heard("event.Battle", "and is told", 10); await Settle(5);
        _map.Leave(); await Until(() => _map.Inside < 0, "from far away"); await Frames(5); int shots = _audio.Log.Count(x => x.StartsWith("space.")); await Settle(2); Expect(_audio.Log.Count(x => x.StartsWith("space.")) == shots, "it is silent"); _host.Speed = 0; await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 1, home, 8, 4, 6); w.Systems[home].SiegeBy = 1; }); await Visit(home); _host.Speed = 1; await Heard("space.throw", "a siege throws", 15); await Heard("space.land", "and it lands", 15); _host.Speed = 0; await Settle(2); shots = _audio.Log.Count(x => x.StartsWith("space.")); await Settle(2); Expect(_audio.Log.Count(x => x.StartsWith("space.")) == shots, "nothing new is fired while the clock stands"); Stop("war");

        // Everything has a voice, and full speed is not a noise
        foreach (var cue in Cues.All) { int n = Times(cue.Id); _audio.Say(cue.Id); await Frames(2); if (Times(cue.Id) <= n) Expect(false, $"{cue.Id} can be played"); } Expect(true, $"{Cues.All.Length} sounds can be played");
        await Stage(w => { w.Fleets.Clear(); foreach (var e in w.Empires) { Array.Clear(e.AtWar); } }); _host.Delegate(Duties.All, true); await Settle(1.5); Record(); int before = _audio.Log.Count(x => x.StartsWith("event.")), day = Now.Day; _host.Speed = 4; await Settle(20); int told = _audio.Log.Count(x => x.StartsWith("event.")) - before; _host.Speed = 0; /* news keep 2.5 s apart and alarms .9, but a graver one may interrupt */ Expect(told is >= 3 and <= 30, $"{(Now.Day - day) / 360} years in 20 seconds bring {told} sounds of events"); Stop("fast");
        await Until(() => _host.Heard.IsEmpty, "nothing is left to be told"); Expect(_audio.Late < .05, FormattableString.Invariant($"the music was never later than {_audio.Late * 1000:F0} ms ({_audio.Phrases} phrases)"));
        _audio.Hear("event.Victory"); await Heard("event.Victory", "a victory"); await Frames(3); Expect(Loud("Music") < 20 * Mathf.Log(.49f) / Mathf.Log(10) - 3, "makes the music step back");
    }
}
