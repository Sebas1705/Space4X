namespace Space4X.Sim;

public sealed record Phrase(string En, string Es);
/// <summary>A sentence that is only told to whoever has the mark.</summary>
public sealed record RecallDef(string Mark, string En, string Es);
/// <param name="Needs">A mark: only who has it gets this answer. With "!" in front, only who does not.</param>
public sealed record ReplyDef(string Id, Phrase Label, Outcome Good, Phrase GoodText, Outcome? Bad = null, Phrase? BadText = null, int Odds = 100, int Cost = 0, string Needs = "");
/// <param name="From">Years to wait after the chapter before, at least; <paramref name="To"/> at most.</param>
/// <param name="Other">It speaks of another empire: {0} in the texts is its name.</param>
/// <param name="At">Where it happens: here, away or home.</param>
public sealed record ChapterDef(string Id, Phrase Name, Phrase Text, ReplyDef[] Answers, int From = 0, int To = 0, string Look = "", bool World = false, bool Other = false, Place At = Place.Here, RecallDef[]? Recall = null);
/// <summary>A story in chapters, years apart. Each file of <c>content/stories</c> is one; the first chapter begins it and an outcome names the next.</summary>
/// <param name="Past">Only a people with this past lives it.</param>
public sealed record StoryDef(string Id, string Look, Phrase Name, ChapterDef[] Chapters, Past? Past = null)
{
    /// <summary>The kind of find of its first chapter; the others follow it.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int First { get; internal set; }
}
public enum Place { Here, Away, Home }

/// <summary>A story that an empire is living, or has lived.</summary>
public sealed class Tale : ISynced
{
    /// <summary>The chapter that is open or comes next, as a kind of find; -1 when the story is over.</summary>
    public int Story, Next, Due, System, Other = -1;
    /// <summary>What happened, three numbers for each chapter: kind of find, answer * 2 + 1 if it went wrong, and day.</summary>
    public List<int> Past = [];
    public void Sync(Archive a) { a.Sync(ref Story); a.Sync(ref Next); a.Sync(ref Due); a.Sync(ref System); a.Sync(ref Other); a.Sync(Past); }
}

/// <summary>
/// Stories that last. A signal begins one; its chapters come years apart, remember what was answered, and open answers that nobody else has.
/// A chapter is a <see cref="Find"/>, so it is shown, decided and saved like one.
/// </summary>
public sealed partial class World
{
    public Tale? TaleOf(int empire, int story) { foreach (var t in Empires[empire].Tales) if (t.Story == story) return t; return null; }

    private bool OfPast(int story) => Content.Stories[story].Past is not null;

    /// <summary>Whether something that an empire did in one of its stories left this mark.</summary>
    public bool Marked(int empire, string mark)
    {
        foreach (var t in Empires[empire].Tales) for (int i = 0; i < t.Past.Count; i += 3) if (Result(t.Past[i], t.Past[i + 1]).Mark == mark) return true;
        return false;
    }
    private Outcome Result(int def, int how) { var c = Content.Finds[def].Choices[how / 2]; return how % 2 == 0 ? c.Good : c.Bad!; }

    /// <summary>Whether an empire may give this answer: some need something it did before.</summary>
    public bool CanAnswer(int empire, ChoiceDef c) => c.Needs.Length == 0 || (c.Needs[0] == '!' ? !Marked(empire, c.Needs[1..]) : Marked(empire, c.Needs));

    /// <summary>Which finds an empire can come across in this game: some are never there, so two games are not the same.</summary>
    internal void DealFinds()
    {
        for (int id = 0; id < Empires.Count; id++)
        {
            var left = new List<int>(); for (int d = 0; d < Content.Finds.Length; d++) if (!Content.Finds[d].Chain && Content.Finds[d].Story < 0) left.Add(d);
            for (int turn = 0; left.Count > R.FindDeck; turn++) { int at = Rng.Range(Seed, Rng.Flow.Find, 5_000_000L + id, turn, 0, left.Count - 1); Empires[id].Seen[left[at]] = true; left.RemoveAt(at); }
            left = [.. Content.Stories.Where(s => s.Past is null).Select(s => s.First)];
            for (int turn = 0; left.Count > R.StoryDeck; turn++) { int at = Rng.Range(Seed, Rng.Flow.Find, 12_000_000L + id, turn, 0, left.Count - 1); Empires[id].Seen[left[at]] = true; left.RemoveAt(at); }
        }
    }

    /// <summary>Somebody whom an empire knows, or -1.</summary>
    private int Neighbour(int id)
    {
        var known = new List<int>(); for (int o = 0; o < Empires.Count; o++) if (o != id && Empires[o].Alive && Empires[id].Met[o]) known.Add(o);
        return known.Count == 0 ? -1 : known[Rng.Range(Seed, Rng.Flow.Find, 6_000_000L + id, Day, 0, known.Count - 1)];
    }

    /// <summary>Where something can happen to an empire: its own systems and the free ones beside them.</summary>
    private List<int> Places(int id)
    {
        var e = Empires[id]; var places = new List<int>();
        for (int s = 0; s < Systems.Count; s++)
            if (e.Surveyed[s] && !Taken(s) && (Systems[s].Owner == id || (Systems[s].Owner < 0 && Systems[s].Lanes.Exists(v => Systems[v].Owner == id)))) places.Add(s);
        return places;
    }

    /// <summary>Once a month: begins stories and brings the chapters whose time has come.</summary>
    private void TellStories(int id)
    {
        TellPast(id); var e = Empires[id]; int open = 0;
        foreach (var t in e.Tales)
        {
            if (t.Next < 0) continue; if (!OfPast(t.Story)) open++;
            if (Day < t.Due || e.Finds.Exists(f => f.Def == t.Next)) continue;
            var def = Content.Finds[t.Next];
            if (def.Other && (t.Other < 0 || !Empires[t.Other].Alive) && (t.Other = Neighbour(id)) < 0) continue;
            var places = Places(id); if (def.World) places.RemoveAll(s => Systems[s].Planets.Count == 0);
            int home = SystemOf(e.Capital), at = def.At == Place.Home ? home : t.System; if (def.At == Place.Away) places.Remove(t.System);
            if (def.At == Place.Home ? Taken(home) : def.At == Place.Away || !places.Contains(at))
            {
                if (def.At == Place.Home || places.Count == 0) continue; // next month
                at = places[Rng.Range(Seed, Rng.Flow.Find, 7_000_000L + id * 1000L + t.Story, Day, 0, places.Count - 1)];
            }
            if (def.At != Place.Home) t.System = at;
            Open(id, at, t.Next, t.Past.Count > 0);
        }
        if (open >= R.StoriesAtOnce || Content.Stories.Length == 0 || Day < R.StoryYear * 360 || Rng.Range(Seed, Rng.Flow.Find, 8_000_000L + id, Day, 1, 1200) > R.StoryPercent) return;
        var fresh = new List<int>(); int other = Neighbour(id); var spots = Places(id);
        for (int s = 0; s < Content.Stories.Length; s++) if (!OfPast(s) && TaleOf(id, s) is null && !e.Seen[Content.Stories[s].First] && (other >= 0 || !Content.Stories[s].Chapters.Any(c => c.Other))) fresh.Add(s);
        if (fresh.Count == 0) return;
        int story = fresh[Rng.Range(Seed, Rng.Flow.Find, 9_000_000L + id, Day, 0, fresh.Count - 1)], first = Content.Stories[story].First;
        if (Content.Finds[first].World) spots.RemoveAll(s => Systems[s].Planets.Count == 0); if (spots.Count == 0) return;
        int spot = spots[Rng.Range(Seed, Rng.Flow.Find, 10_000_000L + id, Day, 0, spots.Count - 1)];
        e.Tales.Add(new Tale { Story = story, Next = first, Due = Day, System = spot, Other = other }); Open(id, spot, first, false);
    }

    /// <summary>What follows an answer: the next chapter, some years later, or the end.</summary>
    private void Follow(int id, int def, int how)
    {
        if (TaleOf(id, Content.Finds[def].Story) is not { } t) return; t.Past.Add(def); t.Past.Add(how); t.Past.Add(Day);
        var o = Result(def, how); if (o.Regard != 0) Think(t.Other, id, o.Regard);
        t.Next = o.Next.Length == 0 ? -1 : Array.FindIndex(Content.Finds, d => d.Id == o.Next); if (t.Next < 0) return;
        var next = Content.Finds[t.Next]; t.Due = Day + Rng.Range(Seed, Rng.Flow.Find, 11_000_000L + id * 1000L + t.Story, t.Past.Count, next.From * 360, next.To * 360);
    }
}
