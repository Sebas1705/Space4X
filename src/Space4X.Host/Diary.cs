using System.Globalization;
using System.Text;

namespace Space4X.Host;

/// <summary>
/// What happened in the games of one evening, for whoever wants to know what bored a player: where the time went, and when nobody gave an order for long.
/// It holds nothing about the person or the computer beyond what is passed to <see cref="Write"/>, and it goes nowhere by itself.
/// </summary>
public sealed class Diary
{
    /// <summary>An event of the game that is worth a line, with the minute and the year.</summary>
    public readonly record struct Mark(double Minute, int Year, string What);
    /// <summary>A time in which the clock of the galaxy ran and the player ordered nothing.</summary>
    public readonly record struct Lull(double Seconds, int From, int To);

    private const int MostMarks = 60; private const double LongestPicture = 1; // a computer that sleeps does not play
    private double _still; private int _stillFrom = -1, _year; private Lull _longest;
    private readonly SortedDictionary<int, int> _orders = [];

    public double Seconds { get; private set; }
    public double Minutes => Seconds / 60;
    public int Orders { get; private set; }
    public double[] AtSpeed { get; } = new double[SimHost.Speeds.Length];
    public SortedDictionary<string, double> OnPage { get; } = new(StringComparer.Ordinal);
    public List<Mark> Marks { get; } = [];
    public IReadOnlyDictionary<int, int> OrdersByDecade => _orders;
    public Lull Longest => _still > _longest.Seconds ? new(_still, _stillFrom, _year) : _longest;

    /// <summary>Some real time of play went by.</summary>
    public void Pass(double seconds, int speed, string page, int year)
    {
        if (!(seconds > 0)) return; seconds = Math.Min(seconds, LongestPicture); _year = year;
        Seconds += seconds; AtSpeed[Math.Clamp(speed, 0, AtSpeed.Length - 1)] += seconds; OnPage[page] = OnPage.GetValueOrDefault(page) + seconds;
        if (speed > 0) { if (_stillFrom < 0) _stillFrom = year; _still += seconds; }
    }

    public void Order(int year) { _year = year; Orders++; int decade = year / 10 * 10; _orders[decade] = _orders.GetValueOrDefault(decade) + 1; Stir(); }

    /// <summary>Something worth a line. After many of them only the last one can still change, which is how the game ended.</summary>
    public void Note(int year, string what) { var m = new Mark(Minutes, year, what); if (Marks.Count < MostMarks) Marks.Add(m); else Marks[^1] = m; }

    /// <summary>Another galaxy: years start again, so a quiet time does not go on.</summary>
    public void Begin(string what) { Stir(); _year = 0; Note(0, what); }

    private void Stir() { if (_still > _longest.Seconds) _longest = new(_still, _stillFrom, _year); _still = 0; _stillFrom = -1; }

    /// <summary>The whole file: first what the player says, then the diary.</summary>
    /// <param name="feel">0 to 2, or -1 when it was not said.</param>
    /// <param name="bored">Numbers of the reasons that were marked.</param>
    /// <param name="facts">Lines about the game and the computer.</param>
    public string Write(int feel, IEnumerable<int> bored, string words, params string[] facts)
    {
        static string T(string key, params object[] args) => Texts.Get(key, args); static string Time(double s) => $"{(int)(s / 60)}:{(int)(s % 60):00}"; var b = new StringBuilder(); var why = bored.Order().Distinct().Select(i => T("say.bored." + i)).ToArray();
        b.AppendLine("Space4X · " + T("say.title")).AppendLine(); foreach (string f in facts) b.AppendLine(f); b.AppendLine();
        b.AppendLine(T("say.feel") + " " + (feel is >= 0 and <= 2 ? T("say.feel." + feel) : "-")); b.AppendLine(T("say.bored") + " " + (why.Length > 0 ? string.Join(", ", why) : "-"));
        b.AppendLine(T("say.words")).AppendLine(words.Trim().Length > 0 ? words.Trim() : "-").AppendLine();
        b.AppendLine("--- " + T("say.diary")).AppendLine(T("say.time") + " " + Time(Seconds)).AppendLine(T("say.orders") + " " + Orders.ToString(CultureInfo.InvariantCulture));
        var l = Longest; if (l.Seconds > 0) b.AppendLine(T("say.lull", Time(l.Seconds), l.From, l.To));
        for (int i = 0; i < AtSpeed.Length; i++) if (AtSpeed[i] > 0) b.AppendLine($"  {(i == 0 ? T("pause") : T("speed." + i))}: {Time(AtSpeed[i])}");
        b.AppendLine(T("say.pages")); foreach (var (page, s) in OnPage.OrderByDescending(p => p.Value)) b.AppendLine($"  {page}: {Time(s)}");
        if (_orders.Count > 0) { b.AppendLine(T("say.decades")); foreach (var (d, n) in _orders) b.AppendLine($"  {d}-{d + 9}: {n}"); }
        if (Marks.Count > 0) { b.AppendLine(T("say.marks")); foreach (var m in Marks) b.AppendLine($"  {Time(m.Minute * 60)} · {T("say.year", m.Year)} · {m.What}"); }
        return b.ToString();
    }
}
