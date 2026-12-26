using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Banners: what they are called, what they are for and what they are doing.</summary>
public static class BannerTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["banner.1"] = ("Dawn Banner", "Estandarte del Alba"), ["banner.2"] = ("Tide Banner", "Estandarte de la Marea"), ["banner.3"] = ("Ember Banner", "Estandarte de la Brasa"), ["banner.4"] = ("Frost Banner", "Estandarte de la Escarcha"),
        ["banner.5"] = ("Thunder Banner", "Estandarte del Trueno"), ["banner.6"] = ("Lantern Banner", "Estandarte del Farol"), ["banner.7"] = ("Thorn Banner", "Estandarte de la Espina"), ["banner.8"] = ("Dusk Banner", "Estandarte del Ocaso"),
        ["banners"] = ("Banners", "Estandartes"),
        ["banners.text"] = ("A banner is a fleet with a plan. Your yards build its ships and replace the ones it loses, and new ships find their own way to it.", "Un estandarte es una flota con un plan. Tus astilleros construyen sus naves y reponen las que pierde, y las nuevas llegan solas."),
        ["banners.more"] = ("Raise another banner", "Levantar otro estandarte"), ["banners.first"] = ("Raise your first banner", "Levanta tu primer estandarte"), ["banners.full"] = ("You already have {0} banners, the most there can be.", "Ya tienes {0} estandartes, el máximo."),
        ["banners.raise"] = ("Size {0}", "Tamaño {0}"), ["banners.raise.tip"] = ("About {0} ore in all. Only a size of {1} can fire at once.", "Unos {0} de mineral en total. Solo un tamaño de {1} puede disparar a la vez."),
        ["banners.advisor"] = ("Your advisor leads the ships without a banner. These follow your plan.", "Tu asesor dirige las naves sin estandarte. Estos siguen tu plan."),
        ["template.answer"] = ("Answer", "Réplica"), ["template.answer.text"] = ("Builds what beats the ships your enemies have most of. At peace, a bit of everything.", "Construye lo que vence a las naves que más tienen tus enemigos. En paz, un poco de todo."),
        ["template.swarm"] = ("Swarm", "Enjambre"), ["template.swarm.text"] = ("Mostly needles: fast to build and to arrive, and strong against arcs.", "Sobre todo agujas: rápidas de construir y de llegar, fuertes contra arcos."),
        ["template.lances"] = ("Lances", "Lanzas"), ["template.lances.text"] = ("Mostly arcs: the hardest hitters for their size, and strong against aegis.", "Sobre todo arcos: los que más pegan para su tamaño, fuertes contra égidas."),
        ["template.wall"] = ("Wall", "Muralla"), ["template.wall.text"] = ("Mostly aegis: slow and strong against needles. They shelter the whole fleet and take systems fast.", "Sobre todo égidas: lentas y fuertes contra agujas. Cobijan a toda la flota y toman sistemas deprisa."),
        ["stance.Hold"] = ("Wait", "Esperar"), ["stance.Hold.tip"] = ("Stays where it is and moves only when you say so.", "Se queda donde está y solo se mueve cuando tú lo dices."),
        ["stance.Guard"] = ("Guard", "Guardar"), ["stance.Guard.tip"] = ("Frees your besieged systems, and those of your partners, when it can win. It never attacks.", "Libera tus sistemas asediados, y los de tus socios, si puede ganar. Nunca ataca."),
        ["stance.Campaign"] = ("Campaign", "Campaña"), ["stance.Campaign.tip"] = ("In a war it also takes systems from the enemy, one after another, and comes home when supplies run low. It never begins a war.", "En guerra también toma sistemas al enemigo, uno tras otro, y vuelve a casa cuando faltan suministros. Nunca empieza una guerra."),
        ["banner.strength"] = ("Ships", "Naves"), ["banner.coming"] = ("{0} on their way", "{0} en camino"), ["banner.building"] = ("{0} in the yards", "{0} en los astilleros"),
        ["muster.Ore"] = ("New ships wait for ore.", "Las naves nuevas esperan mineral."), ["muster.Ore.peace"] = ("New ships wait: in peace {0} ore is kept for other things.", "Las naves nuevas esperan: en paz se guardan {0} de mineral para lo demás."),
        ["muster.Power"] = ("New ships wait: you have too little power to feed more.", "Las naves nuevas esperan: te falta energía para mantener más."), ["muster.Yards"] = ("New ships wait for a free yard: a colony with three facilities.", "Las naves nuevas esperan un astillero libre: una colonia con tres instalaciones."),
        ["doing.none"] = ("Its first ships are still in the yards.", "Sus primeras naves siguen en los astilleros."), ["doing.rest"] = ("Resting at {0}", "Descansa en {0}"), ["doing.fight"] = ("Fighting at {0}", "Combate en {0}"),
        ["doing.siege"] = ("Besieging {0}", "Asedia {0}"), ["doing.attack"] = ("On its way to attack {0}", "De camino a atacar {0}"), ["doing.free"] = ("On its way to free {0}", "De camino a liberar {0}"), ["doing.home"] = ("Going to rest at {0}", "Va a descansar a {0}"), ["doing.go"] = ("On its way to {0}", "De camino a {0}"),
        ["banner.adjust"] = ("Adjust", "Ajustar"), ["banner.see"] = ("See it", "Verlo"), ["banner.less"] = ("Smaller", "Menor"), ["banner.more"] = ("Larger", "Mayor"),
        ["banner.base"] = ("Rests at {0}", "Descansa en {0}"), ["banner.base.any"] = ("Rests where it is best fed", "Descansa donde mejor la alimentan"), ["banner.base.here"] = ("Rest at {0}", "Descansar en {0}"), ["banner.base.free"] = ("Let it choose", "Que elija"),
        ["banner.drop"] = ("Retire", "Retirar"), ["banner.drop.sure"] = ("Retire: are you sure?", "Retirar: ¿seguro?"), ["banner.drop.tip"] = ("Its ships stay, without a plan.", "Sus naves se quedan, sin plan."),
        ["banner.give"] = ("Give it a banner", "Darle un estandarte"), ["banner.give.tip"] = ("The yards will complete it to the size of {0}.", "Los astilleros la completarán hasta el tamaño {0}."),
        ["banner.byhand"] = ("Choose it and right-click a system to send it yourself: inside your border it stays there, outside it comes back when it is done.", "Elígelo y pulsa con el botón derecho en un sistema para enviarlo tú: dentro de tu frontera se queda allí; fuera, vuelve al terminar."),
        ["loose"] = ("Ships without a banner", "Naves sin estandarte"), ["loose.none"] = ("All your ships follow a banner.", "Todas tus naves siguen un estandarte."),
    };

    public static string Name(int id) => Texts.Get("banner." + id);

    /// <summary>What a banner is doing now, in one line.</summary>
    public static string Doing(Snapshot v, BannerView b)
    {
        string At(int s) => Texts.SystemName(v.Seed, s);
        if (v.Fleets.FirstOrDefault(f => f.Id == b.Fleet) is not { } f) return Texts.Get("doing.none");
        var me = v.Empires[v.Human]; int to = f.Path.Length > 0 ? f.Path[^1] : f.From; var goal = v.Systems[to]; bool enemy = goal.Owner >= 0 && me.Enemies.Contains(goal.Owner);
        if (f.Path.Length == 0 && v.Fleets.Any(o => o.From == f.From && o.To == o.From && me.Enemies.Contains(o.Owner))) return Texts.Get("doing.fight", At(f.From));
        if (f.Path.Length == 0) return Texts.Get(enemy ? "doing.siege" : "doing.rest", At(f.From));
        return Texts.Get(enemy ? "doing.attack" : goal.SiegeBy >= 0 ? "doing.free" : goal.Owner == v.Human ? "doing.home" : "doing.go", At(to));
    }
}
