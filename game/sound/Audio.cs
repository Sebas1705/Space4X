using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sound;

namespace Space4X.Game;

/// <summary>
/// Everything that can be heard. The sounds and the music are made while the game runs, in the key of the galaxy, by threads of their own; this only plays them,
/// decides what gives way when much happens at once, and moves the music between moods. Nothing here is read by the rules or kept in a save.
/// </summary>
public partial class Audio : Node
{
    public static Audio? Now { get; private set; }
    /// <summary>From 0 to 1, as the player chose them.</summary>
    public float Music = .7f, Effects = .7f; public bool Mute;
    /// <summary>For the self-check: the last sounds that were played, and the phrases of music so far.</summary>
    public readonly List<string> Log = []; public int Phrases { get; private set; }
    public Mood Mood { get; private set; } = Mood.Title;
    public bool Ready_ => _cues is not null;
    public int Key => _composer.Key;
    /// <summary>How late the music was at worst, in seconds. An ear hears a drum that is late by more than about .03.</summary>
    public double Late { get; private set; }

    private readonly bool _silent; private readonly Dictionary<string, AudioStreamWav> _made = []; private Dictionary<string, byte[]>? _cues; private byte[]? _star, _dark; private Task<(Dictionary<string, byte[]> Cues, byte[] Star, byte[] Dark, int Key)>? _making; private int _key = -1;
    private Composer _composer = new(1); private Task<byte[][]>? _next; private (ulong Seed, int People) _galaxy = (1, 0); private bool _changing; private double _due; private bool _begun; private int _turn;
    private readonly AudioStreamPlayer[,] _stems = new AudioStreamPlayer[4, 2]; private readonly float[] _level = new float[4]; private float _open, _duck, _inside; private bool _star_;
    private readonly List<AudioStreamPlayer> _events = [], _ui = [], _space = []; private AudioStreamPlayer _still = null!;
    private readonly Dictionary<string, double> _last = []; private readonly List<(string Cue, double At)> _waiting = [], _later = []; private string? _button; private double _eventAt = -9; private int _eventWeight;
    private readonly RandomNumberGenerator _dice = new();

    /// <param name="silent">Nothing leaves the loudspeakers, but everything is played, so a check can listen.</param>
    public Audio(bool silent) { _silent = silent; Now = this; Name = "Audio"; }

    private static double Clock => Time.GetTicksUsec() / 1e6;
    private static float Db(double v) => v < .0005 ? -80 : (float)(20 * Math.Log10(v));
    private static int Bus(string name, string to)
    {
        int i = AudioServer.GetBusIndex(name); if (i >= 0) return i; AudioServer.AddBus(); i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, name); AudioServer.SetBusSend(i, to); return i;
    }

    private AudioStreamPlayer Player(string bus) { var p = new AudioStreamPlayer { Bus = bus }; AddChild(p); return p; }

    public override void _Ready()
    {
        Bus("Music", "Master"); Bus("Effects", "Master"); foreach (var s in Enum.GetValues<Stem>()) { Bus(s.ToString(), "Music"); for (int i = 0; i < 2; i++) _stems[(int)s, i] = Player(s.ToString()); }
        foreach (var (name, pan) in new[] { ("Left", -.7f), ("Middle", 0f), ("Right", .7f) }) { int b = Bus(name, "Effects"); if (AudioServer.GetBusEffectCount(b) == 0) AudioServer.AddBusEffect(b, new AudioEffectPanner { Pan = pan }); }
        if (AudioServer.GetBusEffectCount(0) == 0) AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1 }); if (_silent) AudioServer.SetBusVolumeDb(0, -80); // the effects of a bus come before its volume, so a recording still hears everything
        for (int i = 0; i < 4; i++) _events.Add(Player("Effects")); for (int i = 0; i < 4; i++) _ui.Add(Player("Effects")); for (int i = 0; i < 10; i++) _space.Add(Player("Middle")); _still = Player("Effects"); Make();
    }

    /// <summary>Stops everything, and is done when the engine has let go of it.</summary>
    public async Task End() { SetProcess(false); foreach (var p in GetChildren().OfType<AudioStreamPlayer>()) p.Stop(); ulong end = Time.GetTicksMsec() + 80; while (Time.GetTicksMsec() < end) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    public override void _ExitTree() { if (Now == this) Now = null; foreach (var p in GetChildren().OfType<AudioStreamPlayer>()) { p.Stop(); p.Stream = null; } _made.Clear(); }

    // ---- what is made in the background ----------------------------------------------------------------------------------------

    /// <summary>The galaxy gives the key and the tune, and the species of the player who plays it.</summary>
    public void Galaxy(ulong seed, int people) { if (_galaxy == (seed, people)) return; _galaxy = (seed, people); _changing = true; }

    private void Make()
    {
        var composer = _composer = new Composer(_galaxy.Seed, _galaxy.People); _next = Write(composer, Mood); _begun = false; int key = composer.Key; if (key == _key) return; _key = key;
        _making = Task.Run(() =>
        {
            var made = new Dictionary<string, byte[]>(); Parallel.ForEach(Cues.All, new ParallelOptions { MaxDegreeOfParallelism = 4 }, c => { var b = Cues.Make(c, key).Bytes(); lock (made) made[c.Id] = b; }); return (made, Cues.Still(true, key).Bytes(), Cues.Still(false, key).Bytes(), key);
        });
    }

    private static Task<byte[][]> Write(Composer c, Mood mood) => Task.Run(() => { var notes = c.Compose(mood); return Enum.GetValues<Stem>().Select(s => { var sound = Composer.Render(notes, s).Bytes(); int before = (int)(Lead * Composer.Rate) * 4; var data = new byte[before + sound.Length]; sound.CopyTo(data, before); return data; }).ToArray(); });
    private const double Lead = 1; // each phrase starts with silence, so that a frame that takes long does not delay the music
    private static AudioStreamWav Stream(byte[] data, int rate) => new() { Data = data, Format = AudioStreamWav.FormatEnum.Format16Bits, Stereo = true, MixRate = rate };

    // ---- what is asked for ----------------------------------------------------------------------------------------------------

    /// <summary>A button or a choice. One is heard in a frame, and the last to come says the most.</summary>
    public void Press(string cue) { if (_button is null || cue != "ui.click") _button = cue; }
    /// <summary>Something that <see cref="Hearing"/> lets the player hear.</summary>
    public void Hear(string cue) { if (_waiting.Count < 32) _waiting.Add((cue, Clock)); }
    /// <summary>Later, when what is heard now has made room for it.</summary>
    public void Say(string cue, double after = 0) => _later.Add((cue, Clock + after));
    /// <summary>Near a battle: from the left or the right, and louder when it is close.</summary>
    public void Near(string cue, float pan, float loud)
    {
        if (loud < .05f || !Rested(cue, .07)) return; Play(_space, cue, loud, pan < -.33f ? "Left" : pan > .33f ? "Right" : "Middle", _dice.RandfRange(.92f, 1.09f));
    }

    private bool Rested(string cue, double seconds) { double now = Clock; if (now - _last.GetValueOrDefault(cue, -99) < seconds) return false; _last[cue] = now; return true; }

    private bool Play(List<AudioStreamPlayer> from, string cue, float loud = 1, string bus = "Effects", float pitch = 1)
    {
        if (_cues is null || !_cues.TryGetValue(cue, out var data)) return false; if (from.FirstOrDefault(x => !x.Playing) is not { } p) { if (from == _space) return false; p = from.MaxBy(x => x.GetPlaybackPosition())!; }
        if (!_made.TryGetValue(cue, out var stream)) _made[cue] = stream = Stream(data, 44100); p.Bus = bus; p.Stream = stream; p.VolumeDb = Db(loud); p.PitchScale = pitch; p.Play(); if (Log.Count > 4000) Log.RemoveRange(0, 2000); Log.Add(cue); return true;
    }

    /// <summary>The mood follows the snapshot: a war of the player, the light of a Threshold, or peace.</summary>
    public void Follow(Snapshot v, bool started, int inside, int speed)
    {
        _speed = speed; _inside = inside >= 0 ? 1 : 0; var me = v.Me; bool ring = v.Empires.Any(e => e.Work.Stage > 0 && e.Work.At >= 0 && (e.Id == v.Human || e.Work.At == inside || e.Work.Stage >= 3));
        Mood = !started ? Mood.Title : me is { Alive: true } && me.Enemies.Any(e => v.Empires[e].Alive) ? Mood.War : ring ? Mood.Wonder : Mood.Peace;
        _heat = Mood != Mood.War ? 0 : v.Systems.Any(s => s.SiegePercent > 0 && (s.Owner == v.Human || s.SiegeBy == v.Human)) ? 1 : .6f; // a war far away is only a pulse
    }
    private int _speed; private float _heat;

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, .1); double now = Clock;
        if (_making is { IsCompleted: true } done) { _making = null; if (done.IsFaulted) GD.PushError(done.Exception!.ToString()); else { var (cues, star, dark, _) = done.Result; _cues = cues; _star = star; _dark = dark; _made.Clear(); _still.Stop(); } }
        for (int i = _later.Count - 1; i >= 0; i--) if (_later[i].At <= now) { Play(_events, _later[i].Cue); _later.RemoveAt(i); }
        if (_button is { } b && Rested("ui", .03)) { Play(_ui, b); _button = null; }
        Choose(now); Compose(now);

        // Everything moves slowly to where it should be.
        _open = Mathf.MoveToward(_open, _changing ? 0 : 1, dt * (_changing ? 1.6f : .8f)); _duck = Mathf.MoveToward(_duck, 0, dt * .45f);
        foreach (var s in Enum.GetValues<Stem>()) { float goal = (float)Mix.Volume(Mood, s) * (s == Stem.War ? _heat : 1); _level[(int)s] = Mathf.MoveToward(_level[(int)s], goal, dt * .45f); AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(s.ToString()), Db(_level[(int)s])); }
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Music"), Db(Mute ? 0 : Music * Music * _open * (1 - .55f * Mathf.Min(1, _duck)))); AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Effects"), Db(Mute ? 0 : Effects * Effects * 1.4f));
        if (_star is not null) { bool star = _inside > 0; if (!_still.Playing || star != _star_) { _calm = _still.Playing ? Mathf.MoveToward(_calm, 0, dt) : 0; if (_calm <= 0) { _star_ = star; byte[] d = star ? _star : _dark!; var loop = Stream(d, 32000); loop.LoopMode = AudioStreamWav.LoopModeEnum.Forward; loop.LoopEnd = d.Length / 4; _still.Stream = loop; _still.Play(); } } else _calm = Mathf.MoveToward(_calm, 1, dt * .7f); _still.VolumeDb = Db(_calm); }
    }
    private float _calm;

    /// <summary>The most important thing first; what had to wait too long is old news and is dropped, and so nothing piles up at full speed.</summary>
    private void Choose(double now)
    {
        if (_waiting.Count == 0) return; _waiting.RemoveAll(x => now - x.At > 1.2); var best = _waiting.OrderByDescending(x => Hearing.Weight(x.Cue)).ThenBy(x => x.At).FirstOrDefault(); if (best.Cue is null) return; int weight = Hearing.Weight(best.Cue);
        if (weight == 1) { foreach (var x in _waiting.Select(x => x.Cue).Distinct().Take(1)) if (Rested(x, .09)) Play(_ui, x); _waiting.Clear(); return; } // an order answers at once
        double gap = weight > _eventWeight ? .25 : weight >= 6 ? .9 : _speed >= 4 ? 2.5 : .7; if (now - _eventAt < gap) return;
        if (Rested(best.Cue, weight >= 6 ? 1.5 : _speed >= 3 ? 4 : 1.2) && Play(_events, best.Cue)) { _eventAt = now; _eventWeight = weight; if (weight >= 6) _duck = 1.6f; } _waiting.RemoveAll(x => x.Cue == best.Cue || Hearing.Weight(x.Cue) == 1);
    }

    /// <summary>One phrase after the other. Each begins when the one before is eight seconds old, however long the frame took, and rings into it.</summary>
    private void Compose(double now)
    {
        if (_changing) { if (_open > 0) return; foreach (var p in _stems) p.Stop(); _changing = false; Make(); return; }
        if (_next is not { IsCompleted: true } || now < _due - (_begun ? Lead : 0)) return; if (_next.IsFaulted) { GD.PushError(_next.Exception!.ToString()); _next = null; return; }
        if (!_begun || now - _due > 1) _due = now; Late = Math.Max(Late, now - _due); _begun = true; var data = _next.Result; _turn ^= 1;
        for (int s = 0; s < 4; s++) { var p = _stems[s, _turn]; p.Stream = Stream(data[s], Composer.Rate); p.Play((float)(now - _due + Lead)); }
        Phrases++; _due += Composer.Phrase; _next = Write(_composer, Mood);
    }
}
