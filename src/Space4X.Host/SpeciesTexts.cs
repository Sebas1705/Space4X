namespace Space4X.Host;

/// <summary>Who the species are and what only they do.</summary>
public static class SpeciesTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["being.sedari"] = ("Sedari", "Sedari"), ["being.okhul"] = ("Okhul", "Okhul"), ["being.velim"] = ("Velim", "Velim"), ["being.tarrow"] = ("Tarrow", "Tarrow"),
        ["being.sedari.text"] = ("Bells that float, and one thought in all of them.", "Campanas que flotan, y un solo pensamiento en todas ellas."),
        ["being.okhul.text"] = ("Slow giants with a furnace for a stomach.", "Gigantes lentos con un horno por estómago."),
        ["being.velim.text"] = ("Seeds that learned to walk, and never stopped.", "Semillas que aprendieron a andar y no pararon."),
        ["being.tarrow.text"] = ("Born between two stars, in a hull that is still flying.", "Nacidos entre dos estrellas, en un casco que aún vuela."),
        ["rule.OneMind"] = ("One mind", "Una sola mente"), ["rule.OreEaters"] = ("Ore eaters", "Comedores de mineral"), ["rule.AnyWorld"] = ("At home anywhere", "En casa en cualquier sitio"), ["rule.Shipborn"] = ("Shipborn", "Nacidos a bordo"),
        ["rule.OneMind.text"] = ("Your people never turn autonomist and their regions ask for nothing. But all of them feel each system you lose: −{0} % stability everywhere for {1} years.", "Tu gente nunca se vuelve autonomista y sus regiones no piden nada. Pero todos sienten cada sistema que pierdes: −{0} % de estabilidad en todas partes durante {1} años."),
        ["rule.OreEaters.text"] = ("They eat ore, {0} % of what others eat in food. You need no farms, but your meals and your ships come from the same store.", "Comen mineral, el {0} % de lo que otros comen en comida. No necesitas granjas, pero tus comidas y tus naves salen del mismo almacén."),
        ["rule.AnyWorld.text"] = ("They settle worlds from {0} % habitability; others need {1} %. Those harsh worlds do not make technology or the Threshold dearer.", "Se instalan en mundos desde el {0} % de habitabilidad; los demás necesitan un {1} %. Esos mundos duros no encarecen la tecnología ni el Umbral."),
        ["rule.Shipborn.text"] = ("Ships that rest inside your border mine: {0} ore a month for each point of size, up to {1} points for each system. At war you must choose.", "Las naves que descansan dentro de tu frontera extraen mineral: {0} al mes por punto de tamaño, hasta {1} puntos por sistema. En la guerra tienes que elegir."),
        ["rule.mourning"] = ("They mourn a lost system: {0} % stability, {1} days more.", "Lloran un sistema perdido: {0} % de estabilidad, {1} días más."), ["rule.whole"] = ("Nobody is missing. All are calm.", "No falta nadie. Todos están en calma."),
        ["rule.meals"] = ("Your people eat {0} ore and {1} food a month.", "Tu gente come {0} de mineral y {1} de comida al mes."), ["rule.harsh"] = ("{0} of your {1} colonies are on worlds that nobody else wants.", "{0} de tus {1} colonias están en mundos que nadie más quiere."),
        ["rule.crews"] = ("Crews at work", "Tripulaciones trabajando"), ["rule.crews.gain"] = ("They bring {0} ore a month.", "Traen {0} de mineral al mes."),
        ["harsh"] = ("Harsh, but home enough for your people.", "Duro, pero tu gente puede vivir aquí."), ["warn.meals"] = ("The ore that your people eat is running out", "Se acaba el mineral que come tu gente"),
    };

    /// <summary>The rule of a species in words.</summary>
    public static string Rule(Sim.Content c, int species)
    {
        var s = c.Species[species]; var r = c.Rules; string key = "rule." + s.Trait + ".text";
        return s.Trait switch
        {
            Sim.Trait.OneMind => Texts.Get(key, s.Amount, r.MourningDays / SimHost.Year), Sim.Trait.OreEaters => Texts.Get(key, s.Amount), Sim.Trait.AnyWorld => Texts.Get(key, s.Amount, r.MinHabitability),
            Sim.Trait.Shipborn => Texts.Get(key, Texts.Fine(s.Amount), r.CrewsPerSystem), _ => "",
        };
    }
}
