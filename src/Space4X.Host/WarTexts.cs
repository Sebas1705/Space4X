using Space4X.Sim;

namespace Space4X.Host;

/// <summary>What wars are fought for, how they end and what they leave behind, in words.</summary>
public static class WarTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["aim.ask"] = ("What do you want from this war?", "¿Qué quieres de esta guerra?"),
        ["aim.Border"] = ("Their border", "Su frontera"), ["aim.Tribute"] = ("Tribute", "Tributo"), ["aim.Silence"] = ("Silence", "Silencio"),
        ["aim.Border.text"] = ("Take {0}. The moment you hold them all, they are signed over to you.", "Toma {0}. En cuanto los tengas todos, serán tuyos por tratado."),
        ["aim.Border.none"] = ("None of their systems touches yours.", "Ninguno de sus sistemas toca los tuyos."),
        ["aim.Tribute.text"] = ("Take {0} % of their systems. They pay you {1} % of their power and ore for {2} years.", "Toma el {0} % de sus sistemas. Te pagarán el {1} % de su energía y su mineral durante {2} años."),
        ["aim.Silence.text"] = ("Take {0} % of their systems. For {1} years they begin no war, against anybody.", "Toma el {0} % de sus sistemas. Durante {1} años no empezarán ninguna guerra, contra nadie."),
        ["aim.pick"] = ("To ask for another system, choose it on the map.", "Para pedir otro sistema, elígelo en el mapa."),
        ["aim.not"] = ("Not now", "Ahora no"),
        ["aim.break"] = ("You have a treaty with them for {0} more years. Whoever breaks one loses the trust of everybody.", "Tienes un tratado con ellos durante {0} años más. Quien rompe uno pierde la confianza de todos."),
        ["war.mine"] = ("You want: {0}", "Tú quieres: {0}"), ["war.theirs"] = ("They want: {0}", "Ellos quieren: {0}"), ["war.none"] = ("nothing, only to be left alone", "nada, solo que los dejen en paz"),
        ["war.taken"] = ("{0} of {1} systems", "{0} de {1} sistemas"),
        ["peace.yield"] = ("Give in", "Ceder"), ["peace.yield.sure"] = ("Yes, give in", "Sí, ceder"), ["peace.yield.tip"] = ("They get what they came for, and the war ends today.", "Consiguen lo que venían a buscar y la guerra acaba hoy."),
        ["treaty"] = ("Treaty with {0} · {1} years left", "Tratado con {0} · quedan {1} años"),
        ["treaty.pays"] = ("They pay you {0} % of their power and ore.", "Te pagan el {0} % de su energía y su mineral."), ["treaty.pay"] = ("You pay them {0} % of your power and ore.", "Les pagas el {0} % de tu energía y tu mineral."),
        ["treaty.quiet"] = ("They may begin no war.", "No pueden empezar ninguna guerra."), ["treaty.hush"] = ("You may begin no war, against anybody.", "No puedes empezar ninguna guerra, contra nadie."),
        ["treaty.border"] = ("The border is settled.", "La frontera está fijada."), ["treaty.even"] = ("Nobody won. Each keeps what it held.", "No ganó nadie. Cada uno se quedó con lo que tenía."), ["treaty.lands"] = ("Signed over: {0}", "Cedidos por tratado: {0}"),
        ["no.silent"] = ("A treaty forbids you to begin wars for {0} more years", "Un tratado te prohíbe empezar guerras durante {0} años más"),
        ["scar"] = ("In ruins", "En ruinas"), ["scar.text"] = ("It makes {0} % less until everything is built again.", "Produce un {0} % menos hasta que todo esté reconstruido."),
        ["wrecks"] = ("{0} ships were lost here. The last ones fell in year {1}.", "Aquí se perdieron {0} naves. Las últimas cayeron en el año {1}."), ["wrecks.one"] = ("One ship was lost here, in year {1}.", "Aquí se perdió una nave, en el año {1}."),
        ["signed.mine"] = ("{0} signed it over to you. For {1} more years they can only take it back in a war for this very system.", "{0} te lo cedió por tratado. Durante {1} años más solo pueden recuperarlo en una guerra por este mismo sistema."),
        ["signed.away"] = ("You signed it away to {0}. For {1} more years you can only take it back in a war for this very system.", "Se lo cediste a {0} por tratado. Durante {1} años más solo puedes recuperarlo en una guerra por este mismo sistema."),
        ["signed.other"] = ("{1} signed it over to {0}.", "{1} se lo cedió a {0} por tratado."),
        ["ev.WarDeclared.0"] = ("{0} declares war on {2} over their border", "{0} declara la guerra a {2} por su frontera"), ["ev.WarDeclared.1"] = ("{0} declares war on {2} and wants tribute", "{0} declara la guerra a {2} y quiere tributo"), ["ev.WarDeclared.2"] = ("{0} declares war on {2} to silence them", "{0} declara la guerra a {2} para que calle"),
        ["ev.TreatySigned.0"] = ("{0} wins the war against {2} and moves the border", "{0} gana la guerra a {2} y mueve la frontera"), ["ev.TreatySigned.1"] = ("{0} wins the war against {2}, who will pay tribute", "{0} gana la guerra a {2}, que pagará tributo"),
        ["ev.TreatySigned.2"] = ("{0} wins the war against {2}, who may begin no more wars for years", "{0} gana la guerra a {2}, que no podrá empezar otra en años"), ["ev.TreatySigned.even"] = ("{0} and {2} sign what each has taken", "{0} y {2} firman lo que cada uno ha tomado"),
        ["ev.TreatyBroken"] = ("{0} breaks its treaty with {2}. Everybody takes note", "{0} rompe su tratado con {2}. Todos toman nota"),
        ["al.WarDeclared.0"] = ("{0} has declared war on you. They want {1}.", "{0} te ha declarado la guerra. Quiere {1}."), ["al.WarDeclared.1"] = ("{0} has declared war on you. They want you to pay them for years.", "{0} te ha declarado la guerra. Quiere que le pagues durante años."), ["al.WarDeclared.2"] = ("{0} has declared war on you. They want you never to begin another one.", "{0} te ha declarado la guerra. Quiere que no vuelvas a empezar ninguna."),
        ["al.won"] = ("You have won the war against {0}.", "Has ganado la guerra contra {0}."), ["al.lost"] = ("You have lost the war against {0}.", "Has perdido la guerra contra {0}."), ["al.even"] = ("The war with {0} is over, and nobody has won it.", "La guerra con {0} ha terminado y no la ha ganado nadie."),
    };

    private static string T(string key, params object[] a) => Texts.Get(key, a);
    public static int Years(int days) => Math.Max(1, (days + SimHost.Year - 1) / SimHost.Year);

    /// <summary>Several names in one sentence.</summary>
    public static string Names(ulong seed, IEnumerable<int> systems)
    {
        var all = systems.Select(s => Texts.SystemName(seed, s)).ToArray(); string and = Texts.Language == "es" ? " y " : " and ";
        return all.Length < 2 ? string.Concat(all) : string.Join(", ", all[..^1]) + and + all[^1];
    }

    /// <summary>What a war for this asks for and brings.</summary>
    public static string About(Content c, Aim aim, ulong seed, int[] named)
    {
        var a = c.Aims[(int)aim];
        return aim switch { Sim.Aim.Border => named.Length == 0 ? T("aim.Border.none") : T("aim.Border.text", Names(seed, named)), Sim.Aim.Tribute => T("aim.Tribute.text", a.Percent, a.Amount, Years(a.Days)), _ => T("aim.Silence.text", a.Percent, Years(a.Days)) };
    }

    /// <summary>The aim of one side in a war that is on.</summary>
    public static string Aim(WarView w) => w.Aim is { } a ? T("aim." + a) : T("war.none");

    /// <summary>What a treaty means for the one who reads it.</summary>
    public static string Terms(Content c, TreatyView t) => t.Aim switch
    {
        null => T("treaty.even"), Sim.Aim.Border => T("treaty.border"),
        Sim.Aim.Tribute => T(t.Won ? "treaty.pays" : "treaty.pay", c.Aims[(int)Sim.Aim.Tribute].Amount), _ => T(t.Won ? "treaty.quiet" : "treaty.hush"),
    };

    /// <summary>The key of what the news say about a war or a treaty.</summary>
    public static string? Key(WorldEvent e) => e.Kind switch { EventKind.WarDeclared when e.B >= 0 => "ev.WarDeclared." + e.B, EventKind.TreatySigned => "ev.TreatySigned." + (e.B < 0 ? "even" : e.B), EventKind.TreatyBroken => "ev.TreatyBroken", _ => null };
}
