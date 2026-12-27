using Space4X.Sim;

namespace Space4X.Host;

/// <summary>A story that an empire is living or has lived.</summary>
/// <param name="Other">The other empire in it, or -1.</param>
/// <param name="Heard">Whether its first chapter has been seen: before, it is only a signal.</param>
public sealed record TaleView(int Story, int System, int Other, bool Over, bool Heard, PastView[] Past);
/// <param name="Def">The chapter, as a kind of find.</param>
public sealed record PastView(int Def, int Answer, bool Good, int Day);

/// <summary>The words of the stories. They live with their rules in <c>content/stories</c>, and here they get the keys of any other find.</summary>
public static class StoryTexts
{
    private static readonly Content Content = SimHost.LoadContent();
    internal static readonly Dictionary<string, (string En, string Es)> All = Read();

    private static Dictionary<string, (string, string)> Read()
    {
        var all = new Dictionary<string, (string, string)>(); void Add(string key, Phrase p) => all.Add(key, (p.En, p.Es));
        foreach (var s in Content.Stories)
        {
            Add("story." + s.Id, s.Name);
            foreach (var c in s.Chapters)
            {
                string k = $"find.{s.Id}.{c.Id}"; Add(k, c.Name); Add(k + ".text", c.Text);
                foreach (var a in c.Answers) { Add($"{k}.{a.Id}", a.Label); Add($"{k}.{a.Id}.good", a.GoodText); if (a.BadText is { } bad) Add($"{k}.{a.Id}.bad", bad); }
            }
        }
        return all;
    }

    private static Outcome Result(PastView p) { var c = Content.Finds[p.Def].Choices[p.Answer]; return p.Good ? c.Good : c.Bad!; }
    /// <summary>What left this mark, or null.</summary>
    public static PastView? Cause(EmpireView me, string mark) => me.Tales.SelectMany(t => t.Past).FirstOrDefault(p => Result(p).Mark == mark);
    public static bool CanAnswer(EmpireView me, ChoiceDef c) => c.Needs.Length == 0 || (c.Needs[0] == '!' ? Cause(me, c.Needs[1..]) is null : Cause(me, c.Needs) is not null);

    public static TaleView? TaleOf(EmpireView? me, int def) => Content.Finds[def].Story is >= 0 and var s ? me?.Tales.FirstOrDefault(t => t.Story == s) : null;
    /// <summary>A sentence of a find; in a story, {0} is the other empire.</summary>
    public static string Say(Snapshot s, EmpireView? me, int def, string rest = "") => Texts.Get("find." + Content.Finds[def].Id + rest, Content.Finds[def].Story < 0 ? [] : [TaleOf(me, def) is { Other: >= 0 } t ? Texts.Empire(s, t.Other) : Texts.Get("story.someone")]);

    /// <summary>What a chapter remembers of the ones before, or null.</summary>
    public static string? Recall(Snapshot s, EmpireView me, int def)
    {
        var f = Content.Finds[def]; if (f.Story < 0) return null; var story = Content.Stories[f.Story]; var r = story.Chapters[def - story.First].Recall?.FirstOrDefault(r => Cause(me, r.Mark) is not null); if (r is null) return null;
        string text = Texts.Language == "es" ? r.Es : r.En; return text.Replace("{0}", TaleOf(me, def) is { Other: >= 0 } t ? Texts.Empire(s, t.Other) : Texts.Get("story.someone"));
    }
}
