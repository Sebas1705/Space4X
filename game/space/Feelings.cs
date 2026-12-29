using System;
using System.Linq;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>What the beings on the cards feel, always for a reason that the game knows.</summary>
public static class Feelings
{
    /// <summary>One of your own people, by how much they trust you. Below 15 they are about to go.</summary>
    public static Feeling Of(PersonView x) => x.Trust < 15 ? Feeling.Angry : x.Trust < 35 ? Feeling.Sad : x.Trust > 70 ? Feeling.Glad : Feeling.Calm;

    /// <summary>Another empire, by what it thinks of you, and your own people, by whether they are at war.</summary>
    public static Feeling Of(EmpireView e, int player) => e.Enemies.Contains(player) || e.Id == player && e.Enemies.Length > 0 ? Feeling.Angry : e.Id == player ? Feeling.Calm : e.Regard <= -50 ? Feeling.Angry : e.Regard <= -20 ? Feeling.Sad : e.Regard >= 30 ? Feeling.Glad : Feeling.Calm;

    /// <summary>At a first meeting nobody has done anything yet: it is their character that shows.</summary>
    public static Feeling Of(Temper t) => t switch { Temper.Hunter or Temper.Reckoner => Feeling.Angry, Temper.Trader or Temper.Schemer => Feeling.Glad, Temper.Recluse => Feeling.Sad, _ => Feeling.Calm };

    /// <summary>Before a bargain: <paramref name="lean"/> is above zero when it is good for them.</summary>
    public static Feeling Before(float lean, Feeling usual) => lean >= .02f ? Feeling.Glad : lean < -.55f ? Feeling.Angry : lean < -.02f ? usual == Feeling.Angry ? usual : Feeling.Sad : usual;

    public static Feeling Vote(int vote) => vote switch { 1 => Feeling.Glad, 2 => Feeling.Angry, _ => Feeling.Calm };
}
