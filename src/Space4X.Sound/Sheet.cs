using System.Collections.Concurrent;

namespace Space4X.Sound;

/// <summary>A timbre: the strength of each harmonic. Harmonics that the sample rate cannot carry are left out.</summary>
public sealed class Wave(params double[] partials)
{
    private const int Size = 2048; private readonly ConcurrentDictionary<int, float[]> _tables = new();

    public float[] For(double pitch, int rate) => _tables.GetOrAdd(Math.Clamp((int)(rate * .45 / pitch), 1, partials.Length), n =>
    {
        var t = new float[Size + 1]; double sum = partials.Sum(Math.Abs);
        for (int i = 0; i <= Size; i++) { double s = 0; for (int k = 0; k < n; k++) s += partials[k] * Math.Sin(Math.Tau * (k + 1) * i / Size + k * k * .7); t[i] = (float)(s / sum); }
        return t;
    });

    public static float At(float[] table, double phase) { double x = phase * Size; int i = (int)x; float f = (float)(x - i); return table[i] + (table[i + 1] - table[i]) * f; }

    public static readonly Wave Sine = new(1), Pad = new(1, .42, .26, .15, .08, .05), Choir = new(1, .55, .62, .18, .22, .10, .04), Horn = new(1, .80, .62, .45, .30, .20, .13, .08, .05), Reed = new(1, .10, .55, .08, .28, .05, .12), Low = new(1, .60, .32, .14, .06);
}

/// <summary>A short piece of stereo sound that is being made. Everything comes from sums and from its own noise, so the same calls always give the same sound.</summary>
public sealed class Sheet
{
    public readonly int Rate; public readonly float[] L, R; private uint _noise;

    public Sheet(double seconds, int rate = 44100, uint seed = 1) { Rate = rate; L = new float[(int)(seconds * rate)]; R = new float[L.Length]; _noise = seed * 2654435761u | 1; }

    public double Seconds => L.Length / (double)Rate;
    private float Hiss() { _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5; return _noise / 2147483648f - 1; }
    private static (float L, float R) Sides(double gain, double pan) { double a = (Math.Clamp(pan, -1, 1) + 1) * Math.PI / 4; return ((float)(gain * Math.Cos(a)), (float)(gain * Math.Sin(a))); }
    public static double Pitch(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);

    /// <summary>A held note: it swells for <paramref name="rise"/>, holds until <paramref name="length"/> and dies away in <paramref name="fall"/>.</summary>
    public void Hold(Wave wave, double at, double length, double pitch, double gain, double rise, double fall, double pan = 0, double shake = 0, double bend = 0)
    {
        var table = wave.For(pitch * (bend > 0 ? Math.Pow(2, bend / 12) : 1), Rate); var (l, r) = Sides(gain, pan); int from = (int)(at * Rate), n = (int)((length + fall) * Rate); double phase = (at * 7.31 + pitch * .137) % 1, step = pitch / Rate;
        for (int i = 0; i < n && from + i < L.Length; i++)
        {
            double t = i / (double)Rate, env = t < rise ? .5 - .5 * Math.Cos(Math.PI * t / rise) : 1; if (t > length) { double k = 1 - (t - length) / fall; env *= k * k; }
            double s = step; if (bend != 0) s *= Math.Pow(2, bend * Math.Min(1, t / length) / 12); if (shake > 0) s *= 1 + shake * Math.Sin(t * 32) * Math.Min(1, t);
            phase += s; phase -= (int)phase; if (from + i < 0) continue; float v = (float)(Wave.At(table, phase) * env); L[from + i] += v * l; R[from + i] += v * r;
        }
    }

    /// <summary>Something that is struck and rings: each part has a ratio to the pitch, a strength and the seconds it takes to fade.</summary>
    public void Strike(double at, double pitch, double gain, double pan, params ReadOnlySpan<(double Ratio, double Gain, double Fade)> parts)
    {
        var (l, r) = Sides(gain, pan); int from = (int)(at * Rate);
        foreach (var (ratio, strong, fade) in parts)
        {
            double w = Math.Tau * pitch * ratio / Rate; if (w > 2.8) continue; double k = Math.Exp(-5 / (fade * Rate)), a = 2 * k * Math.Cos(w), b = -k * k, y1 = 0, y2 = -Math.Sin(w) / k; int n = (int)(fade * 1.4 * Rate), soft = Rate / 500;
            for (int i = 0; i < n && from + i < L.Length; i++) { double y = a * y1 + b * y2; y2 = y1; y1 = y; float v = (float)(y * strong * Math.Min(1, i / (double)soft)); L[from + i] += v * l; R[from + i] += v * r; }
        }
    }

    /// <summary>A drum: its pitch falls as it is hit.</summary>
    public void Drum(double at, double high, double low, double fade, double gain, double pan = 0)
    {
        var (l, r) = Sides(gain, pan); int from = (int)(at * Rate), n = (int)(fade * 1.4 * Rate); double phase = 0;
        for (int i = 0; i < n && from + i < L.Length; i++) { double t = i / (double)Rate; phase += (low + (high - low) * Math.Exp(-t * 28)) / Rate; float v = (float)(Math.Sin(Math.Tau * phase) * Math.Exp(-5 * t / fade) * Math.Min(1, t * 400)); L[from + i] += v * l; R[from + i] += v * r; }
    }

    /// <summary>Air: noise in a band that moves from one pitch to another.</summary>
    public void Air(double at, double length, double from, double to, double width, double gain, double rise = .02, double pan = 0, double drift = 0)
    {
        int first = (int)(at * Rate), n = (int)(length * Rate); double low = 0, band = 0; double end = pan + drift;
        for (int i = 0; i < n && first + i < L.Length; i++)
        {
            double t = i / (double)n, f = from * Math.Pow(to / from, t), g = 2 * Math.Sin(Math.PI * Math.Min(f, Rate * .16) / Rate); double high = Hiss() - low - width * band; band += g * high; low += g * band;
            double s = t * length, env = Math.Min(1, s / rise) * (1 - t) * (1 - t) * (1 + 2 * t); var (l, r) = Sides(gain * env * width, pan + (end - pan) * t); L[first + i] += (float)(band * l); R[first + i] += (float)(band * r);
        }
    }

    /// <summary>The room: a few echoes that lose their edge, wider than the sound itself.</summary>
    public void Room(double wet, double long_ = .80, double dull = .45)
    {
        double scale = Rate / 44100.0; int[] combs = [1557, 1617, 1491, 1422, 1277, 1356], passes = [225, 556, 441]; var dryL = (float[])L.Clone(); var dryR = (float[])R.Clone();
        var rooms = new float[2][]; var power = new double[2];
        for (int side = 0; side < 2; side++)
        {
            var goal = side == 0 ? L : R; var sum = new float[goal.Length]; int skew = side * 23;
            foreach (int c in combs) { var line = new float[(int)((c + skew) * scale)]; float last = 0; int p = 0; for (int i = 0; i < sum.Length; i++) { float o = line[p]; last = (float)(o * (1 - dull) + last * dull); line[p] = (dryL[i] + dryR[i]) * .5f + (float)(last * long_); if (++p == line.Length) p = 0; sum[i] += o; } }
            foreach (int c in passes) { var line = new float[(int)((c + skew) * scale)]; int p = 0; for (int i = 0; i < sum.Length; i++) { float o = line[p], x = sum[i]; line[p] = x + o * .5f; sum[i] = o - x * .5f; if (++p == line.Length) p = 0; } }
            rooms[side] = sum; foreach (float x in sum) power[side] += x * x;
        }
        // A note can ring much more in one ear than in the other; both get the same.
        for (int side = 0; side < 2; side++) { var goal = side == 0 ? L : R; double k = wet * .22 * Math.Sqrt((power[0] + power[1]) / 2 / Math.Max(1e-12, power[side])); for (int i = 0; i < goal.Length; i++) goal[i] += (float)(rooms[side][i] * k); }
    }

    /// <summary>Takes away what nobody hears and only pushes the loudspeaker: everything far below the lowest note.</summary>
    public void Centre(double hz = 28)
    {
        double k = Math.Exp(-Math.Tau * hz / Rate); foreach (var s in new[] { L, R }) for (int pass = 0; pass < 2; pass++) { double x1 = 0, y = 0; for (int i = 0; i < s.Length; i++) { double x = s[i]; y = k * (y + x - x1); x1 = x; s[i] = (float)y; } }
    }

    /// <summary>Notes may come from the left and the right, but the whole sound stands in the middle.</summary>
    public void Even() { double l = 1e-12, r = 1e-12; foreach (float x in L) l += x * x; foreach (float x in R) r += x * x; double m = (l + r) / 2; float a = (float)Math.Sqrt(m / l), b = (float)Math.Sqrt(m / r); for (int i = 0; i < L.Length; i++) { L[i] *= a; R[i] *= b; } }

    /// <summary>No sound ends with a click.</summary>
    public void Close(double seconds = .05) { int n = Math.Min(L.Length, (int)(seconds * Rate)); for (int i = 0; i < n; i++) { float k = i / (float)n; L[L.Length - 1 - i] *= k; R[R.Length - 1 - i] *= k; } }

    /// <summary>The end runs into the beginning, so that it can be played for ever. The sound loses that many seconds.</summary>
    public Sheet Ring(double seconds)
    {
        int n = (int)(seconds * Rate), all = L.Length - n; var s = new Sheet(all / (double)Rate, Rate); all = s.L.Length;
        for (int i = 0; i < all; i++) { float k = i < n ? (float)Math.Sin(Math.PI / 2 * i / n) : 1, o = i < n ? (float)Math.Cos(Math.PI / 2 * i / n) : 0; s.L[i] = L[i] * k + (i < n ? L[all + i] * o : 0); s.R[i] = R[i] * k + (i < n ? R[all + i] * o : 0); }
        return s;
    }

    public float Peak { get { float m = 0; for (int i = 0; i < L.Length; i++) m = Math.Max(m, Math.Max(Math.Abs(L[i]), Math.Abs(R[i]))); return m; } }

    /// <summary>Loudness of its loudest fifth of a second: what an ear takes for how loud a short sound is.</summary>
    public double Loud
    {
        get
        {
            int n = Math.Max(1, Math.Min(L.Length, Rate / 5)); double sum = 0, best = 0;
            for (int i = 0; i < L.Length; i++) { sum += L[i] * L[i] + R[i] * R[i]; if (i >= n) sum -= L[i - n] * L[i - n] + R[i - n] * R[i - n]; best = Math.Max(best, sum); }
            return Math.Sqrt(best / (2 * n));
        }
    }

    /// <summary>Brings it to a loudness, and never lets a peak through.</summary>
    public Sheet Level(double loud, double peak = .89) { double k = Math.Min(loud / Math.Max(1e-9, Loud), peak / Math.Max(1e-9, (double)Peak)); Scale(k); return this; }
    public void Scale(double k) { for (int i = 0; i < L.Length; i++) { L[i] *= (float)k; R[i] *= (float)k; } }

    /// <summary>Samples of 16 bits, left and right in turn: what Godot and a WAV file take.</summary>
    public byte[] Bytes()
    {
        var b = new byte[L.Length * 4];
        for (int i = 0; i < L.Length; i++) { short l = (short)Math.Round(Math.Clamp(L[i], -1, 1) * 32767), r = (short)Math.Round(Math.Clamp(R[i], -1, 1) * 32767); b[i * 4] = (byte)l; b[i * 4 + 1] = (byte)(l >> 8); b[i * 4 + 2] = (byte)r; b[i * 4 + 3] = (byte)(r >> 8); }
        return b;
    }

    public void Write(string path)
    {
        var data = Bytes(); using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8); w.Write(36 + data.Length); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data"u8); w.Write(data.Length); w.Write(data);
    }
}
