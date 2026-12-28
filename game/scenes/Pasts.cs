using System.Linq;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

public static class Pasts
{
    /// <summary>The great old thing that every past has left behind.</summary>
    public static string Model(Past p) => "past_" + p.ToString().ToLowerInvariant();
}

/// <summary>Where the empire comes from, on the page of its people.</summary>
public partial class Main
{
    private void PastPart(Page p, EmpireView me)
    {
        p.Title(T("past.how")); if (me.Past.From is not { } from) { p.Text(PastTexts.Name(null), Skin.Gold, 19); p.Note(PastTexts.About(null)); p.Line(); return; }
        p.Model(Pasts.Model(from), 170, me.Id); p.Text(PastTexts.Name(from), Skin.Gold, 19); p.Note(PastTexts.About(from)); p.Text(PastTexts.Rule(C, from)); if (PastTexts.Also(C, from) is { Length: > 0 } also) p.Note(also);
        p.Text(PastTexts.Now(C, me), from == Past.Cradles && !me.Past.Together ? me.Past.Twin < 0 ? Warm : Bad : Good);
        if (!me.Tales.Any(t => t.Heard && C.Stories[t.Story].Past == from)) p.Note(PastTexts.Story(C, from)); p.Line();
    }

    /// <summary>What a past has to do with one system.</summary>
    private void PastHere(Page p, Snapshot v, SystemView s)
    {
        if (v.Me is not { Alive: true } me || s.Owner != me.Id) return;
        if (me.Past.Echo > 0 && s.Colonies == 0) p.Note(T("past.echo", Fine(me.Past.Echo)));
        if (me.Past.Twin >= 0 && me.Past.Together && (s.Planets.Contains(me.Past.Twin) || me.Capital == v.Planets[s.Planets.FirstOrDefault(me.Past.Twin)].System)) p.Note(T("past.twin"));
    }
}
