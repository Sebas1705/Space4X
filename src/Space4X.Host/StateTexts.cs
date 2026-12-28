using Space4X.Sim;

namespace Space4X.Host;

/// <summary>The four ways to rule an empire, in words.</summary>
public static class StateTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["state.Helm"] = ("The Helm", "El Timón"), ["state.Round"] = ("The Round", "La Ronda"), ["state.Ledger"] = ("The Ledger", "El Libro"), ["state.Watch"] = ("The Watch", "La Guardia"),
        ["state.Helm.text"] = ("One voice decides. The others are very good at their work.", "Decide una sola voz. Los demás son muy buenos en su trabajo."),
        ["state.Round.text"] = ("Every chair is the same height, and nobody leaves before all have spoken.", "Todas las sillas tienen la misma altura y nadie se va hasta que todos han hablado."),
        ["state.Ledger.text"] = ("Everything is written down, and what is written down grows.", "Todo queda apuntado, y lo que se apunta crece."),
        ["state.Watch.text"] = ("Somebody is always awake. It is hard to explain peace to them.", "Siempre hay alguien despierto. Cuesta explicarles la paz."),
        ["state.Helm.rule"] = ("The talents of your people count for {0} % more. Each time one of them leaves, you lose {1} % of stability for {2} years.", "El talento de tu gente cuenta un {0} % más. Cada vez que alguien se va, pierdes un {1} % de estabilidad durante {2} años."),
        ["state.Round.rule"] = ("Your regions are {0} points calmer, and you can have {1} partners. But you can never begin a war.", "Tus regiones están {0} puntos más tranquilas y puedes tener {1} socios. Pero nunca puedes empezar una guerra."),
        ["state.Ledger.rule"] = ("Each month your stores of power and ore earn {0} % of interest. Saving is a plan.", "Cada mes, tus reservas de energía y mineral rinden un {0} % de interés. Ahorrar es un plan."),
        ["state.Watch.rule"] = ("Each system you take brings {0} of ore, and as much again for each colony there. Your truces last {1} years, not {2}. After {3} years of peace you lose {4} % of stability.", "Cada sistema que tomas trae {0} de mineral, y otro tanto por cada colonia que tenga. Tus treguas duran {1} años, no {2}. Tras {3} años de paz pierdes un {4} % de estabilidad."),
        ["state.also"] = ("Also: {0}.", "Además: {0}."), ["state.gift.ShipCost.up"] = ("ships {0} % cheaper", "naves un {0} % más baratas"), ["state.gift.ShipCost.down"] = ("ships {0} % dearer", "naves un {0} % más caras"),
        ["state.gift.Reach.down"] = ("distance hurts {0} % more", "la distancia pesa un {0} % más"), ["state.gift.Welcome.up"] = ("autonomists weigh {0} % less", "los autonomistas pesan un {0} % menos"), ["state.gift.Bastion.up"] = ("defence at home +{0} %", "defensa en casa +{0} %"),
        ["state.choose"] = ("How will it be ruled?", "¿Cómo se gobernará?"), ["state.take"] = ("Rule like this", "Gobernar así"), ["state.how"] = ("How you rule", "Cómo gobiernas"), ["state.ruled"] = ("Ruled by {0}", "Gobierno: {0}"),
        ["state.change"] = ("Change how you rule", "Cambiar de gobierno"), ["state.keep"] = ("Leave it as it is", "Dejarlo como está"), ["state.sure"] = ("Yes, change", "Sí, cambiar"),
        ["state.price"] = ("For {0} years nothing of the old or the new works, and you lose {1} % of stability. You can change again {2} years after that. Whoever believes in the new way ({3}) trusts you more, and their rivals less.", "Durante {0} años no funciona nada de lo viejo ni de lo nuevo, y pierdes un {1} % de estabilidad. Podrás volver a cambiar {2} años después. Quien cree en lo nuevo ({3}) confía más en ti, y sus rivales menos."),
        ["state.turning"] = ("Everything is being arranged anew: {0} days left.", "Todo se está organizando de nuevo: faltan {0} días."), ["state.wait"] = ("You can change in {0} years.", "Podrás cambiar en {0} años."),
        ["state.now.interest"] = ("This month your stores earn {0} of power and {1} of ore.", "Este mes tus reservas rinden {0} de energía y {1} de mineral."), ["state.now.table"] = ("Your table gives {0} % more than it would elsewhere.", "Tu mesa da un {0} % más de lo que daría en otro sitio."),
        ["state.now.peace"] = ("The Watch bears peace for {0} years more.", "La Guardia aguanta {0} años más de paz."), ["state.now.restless"] = ("The Watch is restless: {0} % of stability until there is a war.", "La Guardia está inquieta: {0} % de estabilidad hasta que haya una guerra."), ["state.now.war"] = ("The Watch is where it wants to be.", "La Guardia está donde quiere estar."),
        ["state.now.room"] = ("You have {0} of {1} partners.", "Tienes {0} de {1} socios."),
        ["warn.restless"] = ("The Watch is restless", "La Guardia está inquieta"), ["no.round"] = ("The Round never begins a war", "La Ronda nunca empieza una guerra"), ["no.reform.busy"] = ("It is too soon to change again", "Es pronto para volver a cambiar"), ["no.reform.war"] = ("Nobody changes how they rule in the middle of a war", "Nadie cambia de gobierno en plena guerra"),
        ["ev.Reformed"] = ("{0} is now ruled by {1}", "{0} pasa a este gobierno: {1}"),
        ["guide.reform"] = ("Think about how you rule", "Piensa en cómo gobiernas"), ["guide.reform.text"] = ("{0} is about to leave you. The Round would calm your regions, but for two years nothing would work well. You may also leave things as they are.", "{0} está a punto de irse. La Ronda calmaría tus regiones, pero durante dos años nada iría bien. También puedes dejarlo todo como está."),
    };

    public static string Name(State s) => Texts.Get("state." + s);

    /// <summary>The rule of a state with its numbers.</summary>
    public static string Rule(Content c, State state)
    {
        var s = c.States[(int)state]; var r = c.Rules; string key = $"state.{state}.rule";
        return state switch
        {
            State.Helm => Texts.Get(key, s.Amount, s.Price, r.StateGrief / SimHost.Year), State.Round => Texts.Get(key, s.Amount, World.MaxPacts + 1),
            State.Ledger => Texts.Get(key, s.Amount % 10 == 0 ? $"{s.Amount / 10}" : Texts.Fine(s.Amount * 100)), _ => Texts.Get(key, s.Amount, r.TruceDays / 2 / SimHost.Year, r.TruceDays / SimHost.Year, r.StatePeace / SimHost.Year, s.Price),
        };
    }

    /// <summary>What it adds and takes away besides its rule.</summary>
    public static string Also(Content c, State state) => Also(c.States[(int)state].Gifts);
    internal static string Also(TalentDef[] gifts) => Texts.Get("state.also", string.Join(", ", gifts.Select(g => $"gift.{g.Effect}." + (g.Percent > 0 ? "up" : "down") is var end && (All.ContainsKey("state." + end) ? "state." + end : "past." + end) is var key && Texts.All.ContainsKey(key)
        ? Texts.Get(key, Math.Abs(g.Percent)) : $"{Texts.Get("effect." + g.Effect)} {(g.Percent > 0 ? "+" : "−")}{Math.Abs(g.Percent)} %")));

    /// <summary>What it does for an empire today.</summary>
    public static string Now(Content c, EmpireView e)
    {
        var r = e.Rule; if (r.Change > 0) return Texts.Get("state.turning", r.Change);
        return r.State switch
        {
            State.Helm => Texts.Get("state.now.table", c.States[0].Amount), State.Round => Texts.Get("state.now.room", e.Pacts.Length, r.PactRoom), State.Ledger => Texts.Get("state.now.interest", Texts.Fine(r.Power), Texts.Fine(r.Ore)),
            _ => r.Peace < 0 ? Texts.Get("state.now.war") : r.Peace == 0 ? Texts.Get("state.now.restless", $"−{c.States[3].Price}") : Texts.Get("state.now.peace", (r.Peace + SimHost.Year - 1) / SimHost.Year),
        };
    }
}
