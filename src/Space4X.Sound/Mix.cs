namespace Space4X.Sound;

/// <summary>How loud each line of the music is in each mood. The game moves between them slowly.</summary>
public static class Mix
{
    public static double Volume(Mood mood, Stem stem) => (mood, stem) switch
    {
        (Mood.Title, Stem.Bed) => .9, (Mood.Title, Stem.Tune) => 1, (Mood.Title, Stem.Wonder) => .25,
        (Mood.Peace, Stem.Bed) => .9, (Mood.Peace, Stem.Tune) => .75,
        (Mood.War, Stem.Bed) => .8, (Mood.War, Stem.Tune) => .45, (Mood.War, Stem.War) => 1,
        (Mood.Wonder, Stem.Bed) => 1, (Mood.Wonder, Stem.Tune) => .6, (Mood.Wonder, Stem.Wonder) => .9,
        _ => 0,
    };
}
