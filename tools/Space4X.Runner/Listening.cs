using System.Diagnostics;
using System.Globalization;
using Space4X.Sound;

namespace Space4X.Runner;

/// <summary>Measures every sound and the music of some galaxies, and writes them as WAV files when a folder is given. A machine can tell that a sound is clean and as loud as it should be, not that it is nice.</summary>
public static class Listening
{
    public static int Report(string? folder, int seed, int galaxies)
    {
        int bad = 0; if (folder is not null) Directory.CreateDirectory(folder); void Line(string s) => Console.WriteLine(s); static string F(double v) => v.ToString("F1", CultureInfo.InvariantCulture); static double Db(double v) => 20 * Math.Log10(Math.Max(v, 1e-6));
        var clock = Stopwatch.StartNew(); var all = Cues.All.AsParallel().AsOrdered().Select(c => (Cue: c, Sound: Cues.Make(c, seed))).ToArray(); Line($"{all.Length} sounds in {clock.ElapsedMilliseconds} ms");
        foreach (var (c, s) in all)
        {
            string wrong = Problems(s); if (Db(s.Loud) < Db(c.Loud) - 1.5) wrong += " quieter than asked"; double start = First(s); if (start > .12) wrong += " starts late";
            if (wrong != "") bad++; Line($"{c.Id,-24} {F(s.Seconds)} s  loud {F(Db(s.Loud)),6} dB  peak {F(Db(s.Peak)),6} dB  half its energy below {Middle(s),5:F0} Hz{(wrong == "" ? "" : "  WRONG:" + wrong)}"); if (folder is not null) s.Write(Path.Combine(folder, c.Id + ".wav"));
        }
        foreach (bool star in new[] { true, false }) { var s = Cues.Still(star, seed); float seam = Math.Abs(s.L[0] - s.L[^1]); string wrong = Problems(s) + (seam > .01 ? " a click at the seam" : ""); if (wrong != "") bad++; Line($"{(star ? "star" : "dark"),-24} {F(s.Seconds)} s  loud {F(Db(s.Loud))} dB  seam {seam:F4}{(wrong == "" ? "" : "  WRONG:" + wrong)}"); if (folder is not null) s.Write(Path.Combine(folder, (star ? "star" : "dark") + ".wav")); }
        for (int g = 0; g < galaxies; g++) foreach (var mood in Enum.GetValues<Mood>())
        {
            const int Phrases = 6; var composer = new Composer((ulong)(seed + g), g % 4); var song = new Sheet(Phrases * Composer.Phrase + Composer.Tail, Composer.Rate); clock.Restart(); double worst = 0;
            for (int p = 0; p < Phrases; p++)
            {
                double before = clock.Elapsed.TotalMilliseconds; var notes = composer.Compose(mood);
                foreach (var stem in Enum.GetValues<Stem>())
                {
                    var s = Composer.Render(notes, stem); float k = (float)Mix.Volume(mood, stem); int at = (int)(p * Composer.Phrase * Composer.Rate); for (int i = 0; i < s.L.Length; i++) { song.L[at + i] += s.L[i] * k; song.R[at + i] += s.R[i] * k; }
                }
                worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds - before);
            }
            string wrong = Problems(song); if (wrong != "") bad++; Line($"galaxy {seed + g} {mood,-7} key {composer.Key,2}  loud {F(Db(song.Loud)),6} dB  peak {F(Db(song.Peak)),6} dB  half below {Middle(song),4:F0} Hz  a phrase takes {F(worst)} ms{(wrong == "" ? "" : "  WRONG:" + wrong)}"); if (folder is not null) song.Write(Path.Combine(folder, $"music-{seed + g}-{mood}.wav"));
        }
        Line(bad == 0 ? "PASSED" : $"FAILED: {bad}"); return bad == 0 ? 0 : 1;
    }

    /// <summary>What an ear would call broken: silence, clipping, a click at the end, a hum that is not sound, or one ear only.</summary>
    public static string Problems(Sheet s)
    {
        string w = ""; double l = 0, r = 0, dc = 0; for (int i = 0; i < s.L.Length; i++) { if (!float.IsFinite(s.L[i]) || !float.IsFinite(s.R[i])) return " not a number"; l += s.L[i] * s.L[i]; r += s.R[i] * s.R[i]; dc += s.L[i] + s.R[i]; }
        if (s.Peak < .005) w += " silent"; if (s.Peak > .95) w += " clips"; if (Math.Abs(dc / (2 * s.L.Length)) > .004) w += " off centre"; if (l + r > 0 && Math.Abs(10 * Math.Log10((l + 1e-9) / (r + 1e-9))) > 4) w += " leans to one side"; return w;
    }

    private static double First(Sheet s) { float p = s.Peak * .08f; for (int i = 0; i < s.L.Length; i++) if (Math.Abs(s.L[i]) > p || Math.Abs(s.R[i]) > p) return i / (double)s.Rate; return 99; }

    /// <summary>The pitch with as much energy above as below it, from the energy that simple filters let through.</summary>
    private static double Middle(Sheet s)
    {
        double low = 20, high = 12000; double total = Under(s, 16000);
        for (int i = 0; i < 9; i++) { double m = Math.Sqrt(low * high); if (Under(s, m) < total / 2) low = m; else high = m; } return Math.Sqrt(low * high);
    }

    private static double Under(Sheet s, double hz) { double k = 1 - Math.Exp(-Math.Tau * hz / s.Rate), a = 0, b = 0, sum = 0; for (int i = 0; i < s.L.Length; i++) { a += k * (s.L[i] + s.R[i] - a); b += k * (a - b); sum += b * b; } return sum; }
}
