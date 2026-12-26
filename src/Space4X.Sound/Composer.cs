namespace Space4X.Sound;

/// <summary>One line of the music. The game sets how loud each one is, so a war can be heard at once and not only when the next phrase begins.</summary>
public enum Stem { Bed, Tune, War, Wonder }
public enum Mood { Title, Peace, War, Wonder }

/// <param name="Voice">Which instrument: see <see cref="Composer.Render"/>.</param>
public readonly record struct Note(Stem Stem, char Voice, double At, double Length, int Midi, double Gain, double Pan);

/// <summary>
/// Writes the music of a galaxy while it is played: its number gives the key, the scale and a tune of its own that comes back in many forms, and the mood gives the chords.
/// A phrase is one chord of eight seconds and rings into the next, so there is no loop to get tired of.
/// </summary>
public sealed class Composer
{
    public const double Phrase = 8, Tail = 5; public const int Rate = 32000;
    private static readonly int[] Dorian = [0, 2, 3, 5, 7, 9, 10], Aeolian = [0, 2, 3, 5, 7, 8, 10];
    public int Key { get; } public int[] Scale { get; } public int People { get; }
    private readonly int[] _tune, _beats; private ulong _state; private int _root, _count; private int[] _pads = [];

    /// <param name="people">The species of the player, which chooses who plays the tune.</param>
    public Composer(ulong galaxy, int people = 0)
    {
        _state = galaxy * 0x9E3779B97F4A7C15UL + 0x1234567; for (int i = 0; i < 4; i++) Next(2); Key = Next(12); Scale = Next(2) == 0 ? Dorian : Aeolian; People = people;
        _tune = new int[5]; int at = Next(3) + 2; for (int i = 0; i < 5; i++) { _tune[i] = at; at = Math.Clamp(at + (Next(2) == 0 ? 1 : -1) * (1 + Next(4) / 3), 0, 7); } // steps of a scale of five notes
        _beats = new[] { new[] { 0, 3, 4, 7, 10 }, [0, 2, 6, 8, 11], [1, 4, 6, 9, 12], [0, 4, 5, 8, 12] }[Next(4)];
    }

    private int Next(int n) { _state ^= _state << 13; _state ^= _state >> 7; _state ^= _state << 17; return (int)((_state >> 20) % (ulong)n); }

    /// <summary>Where the harmony may go from each chord. Diminished chords are never used.</summary>
    private int[] Ways(bool war) => (war, Scale == Dorian) switch
    {
        (true, true) => _root switch { 0 => [0, 6, 2], 6 => [0], 2 => [6, 0], _ => [0] }, (true, false) => _root switch { 0 => [0, 5, 6], 5 => [6, 0], 6 => [0], _ => [0] },
        (false, true) => _root switch { 0 => [3, 6, 2], 3 => [0, 6], 6 => [2, 3, 0], 2 => [3, 6], _ => [0] }, (false, false) => _root switch { 0 => [5, 3, 2], 5 => [2, 6, 3], 3 => [0, 6], 6 => [2, 0], 2 => [5, 3], _ => [0] },
    };

    private int Tone(int degree) => Key + Scale[(degree % 7 + 7) % 7];
    private static readonly int[] Five = [0, 3, 5, 7, 10];

    /// <summary>The notes of the next eight seconds, for all the lines.</summary>
    public Note[] Compose(Mood mood)
    {
        var notes = new List<Note>(); bool war = mood == Mood.War; if (_count > 0) { var ways = Ways(war); _root = ways[Next(ways.Length)]; } if (_count % 8 == 7) _root = 0;
        int[] chord = [_root, _root + 2, _root + 4, war ? _root + 7 : _root + (Next(2) == 0 ? 1 : 6)];
        // Each voice of the chord goes to the nearest place, so the pads move and never jump.
        var pads = new int[4]; for (int i = 0; i < 4; i++) { int m = 48 + Tone(chord[i]) % 12, goal = _pads.Length == 0 ? 52 + i * 4 : _pads[i]; while (m < goal - 6) m += 12; while (m > goal + 6) m -= 12; pads[i] = Math.Clamp(m, 45, 74) == m ? m : m < 45 ? m + 12 : m - 12; }
        _pads = pads; for (int i = 0; i < 4; i++) notes.Add(new(Stem.Bed, i == 3 ? 'c' : 'p', 0, Phrase - .5, pads[i], i == 3 ? .5 : .8, -.6 + .4 * i));
        int bass = 36 + Tone(_root) % 12; if (bass > 43) bass -= 12; notes.Add(new(Stem.Bed, 'b', 0, Phrase - .8, bass, 1, 0)); if (Next(3) == 0) notes.Add(new(Stem.Bed, 'b', Phrase / 2, 3, bass + 12, .4, 0));

        // The tune rests two times of five; it comes back higher, turned over or cut short.
        if (mood == Mood.Title || _count % 5 is not (1 or 4))
        {
            int shape = Next(4), up = Next(2) * 5, last = shape == 3 ? 3 : 5; char who = People switch { 0 => 'v', 1 => 'm', 2 => 'q', _ => 'h' };
            for (int i = 0; i < last; i++)
            {
                int step = (shape == 1 ? 8 - _tune[i] : _tune[i]) + up; int midi = 60 + Key % 12 + Five[step % 5] + step / 5 * 12; while (midi > 84) midi -= 12;
                if (i == last - 1) midi = Nearest(midi, chord); notes.Add(new(Stem.Tune, who, _beats[i] * .5, i == last - 1 ? 2.5 : .5 * Math.Max(1, (i + 1 < 5 ? _beats[i + 1] : 14) - _beats[i]) * .9, midi, .75 + .25 * (i % 2), .35 * Math.Sin(i * 1.9 + shape)));
            }
        }
        // Drums and a low pulse, sixteen beats in a phrase.
        const string hit = "x..x..x.x..x.xx."; int turn = Next(3);
        for (int i = 0; i < 16; i++) { double t = i * .5; if (hit[(i + turn * 8) % 16] == 'x') notes.Add(new(Stem.War, 'd', t, .5, 36, i % 8 == 0 ? 1 : .7, i % 3 * .3 - .3)); foreach (double half in new[] { 0, .25 }) notes.Add(new(Stem.War, 's', t + half, .16, bass + (i % 4 == 3 && half > 0 ? 7 : 0) + (bass < 36 ? 12 : 0), i % 4 == 0 && half == 0 ? .9 : .5, half > 0 ? .3 : -.3)); if (i % 8 == 4) notes.Add(new(Stem.War, 't', t, .3, 60, .5, .4)); }
        // The Threshold: light that climbs the chord.
        for (int i = 0; i < 20; i++) { int k = i % 8 < 5 ? i % 8 : 8 - i % 8; int m = 72 + Tone(chord[k % 3]) % 12 + k / 3 * 12; notes.Add(new(Stem.Wonder, 'g', i * .4, 1, Math.Min(m, 96), .35 + .3 * (k / 4.0), .7 * Math.Sin(i * .8))); }
        _count++; return [.. notes.Where(n => n.At < Phrase)];
    }

    private int Nearest(int midi, int[] chord) { for (int d = 0; d < 7; d++) foreach (int m in new[] { midi - d, midi + d }) if (chord.Take(3).Any(c => (Tone(c) - m) % 12 == 0)) return m; return midi; }

    private static readonly (double, double, double)[] Bell = [(1, 1, 3.4), (2.0, .30, 2.2), (2.76, .22, 1.4), (5.4, .07, .6)], Bowl = [(1, 1, 4), (1.004, .6, 4), (2.71, .30, 2.2), (4.9, .10, 1)], Harp = [(1, 1, 2.4), (2, .45, 1.5), (3, .22, 1), (4, .10, .7), (5, .05, .4)];

    /// <summary>Plays one line of a phrase. It lasts <see cref="Phrase"/> and <see cref="Tail"/>, because the last notes are still ringing when the next phrase begins.</summary>
    public static Sheet Render(IEnumerable<Note> notes, Stem stem)
    {
        var s = new Sheet(Phrase + Tail, Rate, (uint)stem + 3);
        foreach (var n in notes) if (n.Stem == stem)
        {
            double f = Sheet.Pitch(n.Midi);
            switch (n.Voice)
            {
                case 'p': foreach (var (d, p) in new[] { (.9965, -.3), (1.0035, .3) }) s.Hold(Wave.Pad, n.At, n.Length, f * d, n.Gain * .11, 2.2, 4.2, n.Pan + p); break;
                case 'c': s.Hold(Wave.Choir, n.At, n.Length, f, n.Gain * .10, 3, 4, n.Pan, .003); break;
                case 'b': s.Hold(Wave.Low, n.At, n.Length, f, n.Gain * .26, .9, 2.5); break;
                case 'v': foreach (double d in new[] { .997, 1.003 }) s.Hold(Wave.Choir, n.At, n.Length, f * d, n.Gain * .12, .18, 1.2, n.Pan, .005); break;
                case 'm': s.Strike(n.At, f, n.Gain * .22, n.Pan, Bowl); break;
                case 'q': s.Strike(n.At, f, n.Gain * .24, n.Pan, Harp); break;
                case 'h': s.Hold(Wave.Horn, n.At, n.Length, f / 2, n.Gain * .20, .14, .9, n.Pan, .003); break;
                case 'g': s.Strike(n.At, f, n.Gain * .16, n.Pan, Bell); break;
                case 'd': s.Drum(n.At, 150, 56, .7, n.Gain * .45, n.Pan * .4); s.Air(n.At, .15, 900, 240, 1.2, n.Gain * .4); break;
                case 's': s.Hold(Wave.Horn, n.At, n.Length * .5, f, n.Gain * .15, .012, .16, n.Pan); break;
                case 't': s.Air(n.At, .30, 1800, 700, .8, n.Gain * .5, .003, n.Pan); break;
            }
        }
        s.Room(stem switch { Stem.War => .35, Stem.Bed => .6, _ => 1.0 }, .86, .5); s.Centre(); s.Close(.4);
        s.Scale(stem switch { Stem.Bed => .62, Stem.Tune => .62, Stem.War => .60, _ => .60 }); return s;
    }
}
