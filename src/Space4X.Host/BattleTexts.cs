namespace Space4X.Host;

/// <summary>What is said about a battle while it lasts.</summary>
public static class BattleTexts
{
    /// <summary>Under this percent of a fleet left, nobody can say who will win.</summary>
    public const int Even = 15;

    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["battle.win"] = ("You are winning", "Vas ganando"), ["battle.lose"] = ("You are losing", "Vas perdiendo"), ["battle.even"] = ("It can go either way", "Está muy igualada"), ["battle.other"] = ("{0} is winning", "Va ganando {0}"),
        ["battle.end.days"] = ("It ends in about {0} days if nobody else comes", "Acabará en unos {0} días si no llega nadie más"), ["battle.end.months"] = ("It ends in about {0} months if nobody else comes", "Acabará en unos {0} meses si no llega nadie más"), ["battle.end.long"] = ("Neither side can finish it alone", "Ningún bando puede acabarla solo"),
        ["battle.lost"] = ("Lost: {0}", "Perdidas: {0}"), ["battle.more"] = ("{0} and {1} more", "{0} y {1} más"),
        ["battle.tip"] = ("The bar shows how much of the strength on the field each side has. The front in space moves towards whoever is losing, and burning ships are the ones already hit. Press to look closer.", "La barra dice cuánta de la fuerza que hay en el campo tiene cada bando. En el espacio, el frente avanza hacia quien pierde, y las naves que arden son las ya tocadas. Pulsa para acercarte."),
        ["battle.siege"] = ("{0} besieges the system", "{0} asedia el sistema"), ["battle.siege.text"] = ("If nobody stops it, the system falls", "Si nadie lo impide, el sistema caerá"),
    };

    public static string Verdict(BattleView b, int human, Func<int, string> name) => b.Ahead < 0 || b.Left < Even ? Texts.Get("battle.even") : b.Sides[0].Empire != human ? Texts.Get("battle.other", name(b.Winner)) : Texts.Get(b.Ahead == 0 ? "battle.win" : "battle.lose");

    /// <summary>When it ends. Nobody knows it to the day, so it is said in steps of ten days or in months.</summary>
    public static string End(BattleView b) => b.Winner < 0 ? Texts.Get("battle.end.long") : b.Days <= 75 ? Texts.Get("battle.end.days", Math.Max(10, (b.Days + 5) / 10 * 10)) : Texts.Get("battle.end.months", (b.Days + 15) / 30);
}
