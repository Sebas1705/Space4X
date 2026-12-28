using Space4X.Sim;

namespace Space4X.Ai;

public enum Bonds { Afraid, Always, Useful }

/// <summary>How a character decides. The numbers only move the choices that every bot makes: nobody gets anything for free.</summary>
/// <param name="Edge">Tenths of its own strength that a target may have before it is left alone; 0 never begins a war.</param>
/// <param name="Bored">Days of peace after which a tenth less of advantage is enough.</param>
/// <param name="Weary">Days of war after which it asks for peace.</param>
/// <param name="Bonds">Whom it wants as a partner, and <paramref name="Loyal"/> for how many days at least.</param>
/// <param name="Margin">Percent that it wants on top of a fair price.</param>
/// <param name="Grudge">Percent of weight that what it thinks of others has in its wars.</param>
/// <param name="Prey">Percent of its strength that an empire at war with somebody else seems to have.</param>
/// <param name="Greed">Percent that the strength of the largest empire seems to have; the others look as they are.</param>
/// <param name="Talk">Days between two proposals.</param>
/// <param name="Least">What a proposal must bring it, in thousandths of ore.</param>
/// <param name="Gentle">Votes for peace.</param>
/// <param name="Navy">Percent of the usual navy.</param>
/// <param name="Room">How many partners it wants at once.</param>
/// <param name="Word">Percent of its strength that an empire seems to have while a treaty with it is in force.</param>
/// <param name="Wronged">It only begins wars with those it has something against.</param>
public sealed record Nature(int Edge = 13, int Bored = 1800, int Weary = 1080, Bonds Bonds = Bonds.Afraid, int Loyal = 3600, int Margin = 0, int Grudge = 100, int Prey = 100, int Greed = 100, int Talk = 90, int Least = 80_000, bool Gentle = false, int Navy = 100, bool Wronged = false, int Room = 9, int Word = 300)
{
    private static readonly Nature[] All =
    [
        new(),
        new(Edge: 11, Bored: 900, Weary: 1800, Loyal: 720, Margin: 25, Grudge: 0, Talk: 540, Least: 500_000, Navy: 160, Word: 130),
        new(Edge: 17, Bored: 9000, Weary: 360, Bonds: Bonds.Always, Room: 1, Margin: -30, Talk: 45, Least: 30_000, Gentle: true, Wronged: true, Navy: 100),
        new(Edge: 13, Bonds: Bonds.Always, Loyal: int.MaxValue, Margin: -10, Grudge: 250, Wronged: true, Room: 1, Talk: 180, Navy: 70, Word: 100_000),
        new(Edge: 14, Weary: 360, Bonds: Bonds.Useful, Loyal: 1440, Grudge: 0, Prey: 55, Talk: 30, Least: 40_000),
        new(Edge: 0, Weary: 120, Bonds: Bonds.Always, Room: 1, Margin: 45, Talk: 720, Least: 700_000, Gentle: true, Navy: 125),
        new(Edge: 13, Weary: 1500, Bonds: Bonds.Afraid, Greed: 70, Talk: 120, Word: 170),
    ];
    public static Nature Of(World w, int empire) => All[w.Empires[empire].Temper];
}
