using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Who the people around the table are: names, offices, creeds and what they say.</summary>
public static class PersonTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["council"] = ("The people who run your empire", "La gente que dirige tu imperio"),
        ["council.text"] = ("Each brings a talent that grows with the years. What you do wins or loses their trust, and trust decides how much of the talent you get. You can also leave their work to them.",
            "Cada cual aporta un talento que crece con los años. Lo que haces gana o pierde su confianza, y de la confianza depende cuánto talento recibes. También puedes dejarles hacer su trabajo."),
        ["seat.Steward"] = ("Stores", "Hacienda"), ["seat.Pathfinder"] = ("Routes", "Rutas"), ["seat.Scholar"] = ("Archive", "Archivo"), ["seat.Voice"] = ("Voice", "Voz"), ["seat.Admiral"] = ("Navy", "Armada"),
        ["seat.Steward.text"] = ("Somebody has to know what comes in and what goes out.", "Alguien tiene que saber qué entra y qué sale."),
        ["seat.Pathfinder.text"] = ("There are more stars than names. Somebody has to choose the way.", "Hay más estrellas que nombres. Alguien tiene que elegir el camino."),
        ["seat.Scholar.text"] = ("Your people learn faster than they can write it down.", "Tu gente aprende más deprisa de lo que puede anotar."),
        ["seat.Voice.text"] = ("Your worlds are far apart. Somebody has to speak for all of them.", "Tus mundos están lejos unos de otros. Alguien tiene que hablar por todos."),
        ["seat.Admiral.text"] = ("The neighbours have noticed you. Somebody has to be ready.", "Los vecinos se han fijado en ti. Hay que estar a punto."),
        ["seat.choose"] = ("Who takes the chair of the {0}?", "¿Quién ocupará la silla de {0}?"), ["seat.days"] = ("{0} days to choose. After that, the first of the three takes the chair.", "{0} días para elegir. Después se sentará la primera persona de las tres."),
        ["seat.take"] = ("Appoint", "Nombrar"), ["seat.advised"] = ("The guide would choose {0}. You may know better.", "La guía elegiría a {0}. Quizá tú sepas algo más."), ["seat.empty"] = ("The chair is empty", "La silla está vacía"), ["seat.see"] = ("Meet the three", "Conocer a las tres"), ["seat.opens"] = ("This chair opens in year {0}.", "Esta silla se abre en el año {0}."),
        ["left.Age"] = ("{0} leaves the table after a long life of work.", "{0} deja la mesa después de una larga vida de trabajo."), ["left.Anger"] = ("{0} has lost all trust in you and gets up from the table.", "{0} ha perdido toda la confianza en ti y se levanta de la mesa."), ["left.Dismissed"] = ("{0} leaves the table because you asked.", "{0} deja la mesa porque se lo has pedido."),
        ["person.age"] = ("{0} · {1} years old", "{0} · {1} años"), ["person.skill"] = ("Skill", "Destreza"), ["person.trust"] = ("Trust in you", "Confianza en ti"),
        ["person.gives"] = ("+{0} % {1}", "+{0} % {1}"), ["person.costs"] = ("−{0} % {1}", "−{0} % {1}"), ["person.next"] = ("One level more in about {0} years", "Un nivel más en unos {0} años"), ["person.best"] = ("Knows all there is to know", "Sabe todo lo que hay que saber"),
        ["person.likes"] = ("Likes: {0}.", "Le gusta: {0}."), ["person.hates"] = ("Hates: {0}.", "Odia: {0}."), ["person.old"] = ("Thinks of leaving soon.", "Piensa en dejarlo pronto."), ["person.angry"] = ("About to get up from the table.", "A punto de levantarse de la mesa."),
        ["person.dismiss"] = ("Say goodbye", "Despedir"), ["person.dismiss.tip"] = ("The chair opens again with three new people. Whoever shares this creed will trust you less.", "La silla se abre otra vez con tres personas nuevas. Quien comparta su credo confiará menos en ti."), ["person.dismiss.new"] = ("Nobody can be judged before two years at the table.", "No se puede juzgar a nadie antes de dos años en la mesa."),
        ["creed.Blade"] = ("Creed of the blade", "Credo del filo"), ["creed.Hand"] = ("Creed of the open hand", "Credo de la mano abierta"), ["creed.Horizon"] = ("Creed of the horizon", "Credo del horizonte"), ["creed.Roots"] = ("Creed of the roots", "Credo de las raíces"),
        ["creed.Blade.0"] = ("“What we do not guard belongs to somebody else.”", "«Lo que no guardamos ya es de otros.»"), ["creed.Blade.1"] = ("“Nobody argues with a full fleet.”", "«Con una flota completa no discute nadie.»"),
        ["creed.Hand.0"] = ("“A neighbour costs less than an enemy.”", "«Un vecino sale más barato que un enemigo.»"), ["creed.Hand.1"] = ("“Every war ends at a table. Let us start there.”", "«Todas las guerras acaban en una mesa. Empecemos por ahí.»"),
        ["creed.Horizon.0"] = ("“There is a light nobody has visited yet.”", "«Queda una luz que nadie ha visitado.»"), ["creed.Horizon.1"] = ("“Whoever stands still is already going back.”", "«Quien se queda quieto ya está retrocediendo.»"),
        ["creed.Roots.0"] = ("“First those who are here. Then the stars.”", "«Primero, quienes están aquí. Luego, las estrellas.»"), ["creed.Roots.1"] = ("“A world is not a dot on a map.”", "«Un mundo no es un punto en un mapa.»"),
        ["deed.War"] = ("declaring war", "declarar guerras"), ["deed.Peace"] = ("making peace", "firmar la paz"), ["deed.Pact"] = ("pacts", "los pactos"), ["deed.Conquest"] = ("taking systems", "tomar sistemas"), ["deed.Loss"] = ("losing systems", "perder sistemas"),
        ["deed.Claim"] = ("claiming systems", "reclamar sistemas"), ["deed.Colony"] = ("new colonies", "las colonias nuevas"), ["deed.Granted"] = ("giving regions what they ask", "dar a las regiones lo que piden"), ["deed.Refused"] = ("refusing your regions", "negarse a las regiones"),
        ["quarrel"] = ("Raised voices at the table", "Voces en la mesa"), ["quarrel.days"] = ("{0} days to decide. If you say nothing, both will trust you less.", "{0} días para decidir. Si no dices nada, las dos partes confiarán menos en ti."),
        ["quarrel.0.0"] = ("Half of the yards stand idle. {0} wants them to work for the navy. {1} has already promised them to the traders.", "La mitad de los astilleros está parada. {0} quiere que trabajen para la armada. {1} ya se los ha prometido a los comerciantes."),
        ["quarrel.0.1"] = ("A foreign ship has crossed the border by night. {0} wants to answer with guns, and {1} with an invitation.", "Una nave extranjera ha cruzado la frontera de noche. {0} quiere responder con cañones, y {1} con una invitación."),
        ["quarrel.1.0"] = ("There is ore for one thing. {0} asks for settler ships, and {1} for homes on the worlds you already have.", "Hay mineral para una sola cosa. {0} pide naves de colonos, y {1} casas en los mundos que ya tienes."),
        ["quarrel.1.1"] = ("The young are leaving the old worlds. {0} calls it a beginning, and {1} an abandonment.", "La juventud se marcha de los mundos viejos. {0} lo llama un comienzo, y {1} un abandono."),
        ["quarrel.side"] = ("{0} is right", "{0} tiene razón"), ["quarrel.neither"] = ("Neither of them", "Ni una parte ni la otra"), ["quarrel.gain"] = ("+{0} % {1} for {2} years, and trust +{3}. The other: −{4}.", "+{0} % {1} durante {2} años, y confianza +{3}. La otra parte: −{4}."), ["quarrel.neither.note"] = ("Both lose {0} of trust.", "Ambas partes pierden {0} de confianza."),
        ["warn.seat"] = ("{0}: an empty chair", "{0}: una silla vacía"), ["warn.quarrel"] = ("A quarrel at the table", "Una disputa en la mesa"), ["warn.person"] = ("{0} is about to leave you", "{0} está a punto de dejarte"),
        ["duty.People"] = ("People: appoint them and settle their quarrels", "Personas: nombrarlas y resolver sus disputas"),
        ["ev.SeatOpen"] = ("{0}: three people would take the chair", "{0}: tres personas quieren ocupar la silla"), ["ev.PersonGrew"] = ("{0}: {1} reaches level {2}", "{0}: {1} llega al nivel {2}"), ["ev.Quarrelled"] = ("{0} and {1} quarrel at your table", "{0} y {1} discuten en tu mesa"),
        ["guide.seat"] = ("Choose who will help you", "Elige quién te ayudará"), ["guide.seat.text"] = ("Three people would take the chair of the {0}. Look at what each one brings and at what they believe in: it should fit what you mean to do.", "Tres personas quieren ocupar la silla de {0}. Mira qué aporta cada cual y en qué cree: debería encajar con lo que piensas hacer."),
        ["guide.quarrel"] = ("Settle a quarrel", "Resuelve una disputa"), ["guide.quarrel.text"] = ("Two of your people want opposite things. You cannot please both, but silence pleases neither.", "Dos de tus personas quieren cosas opuestas. No puedes contentar a ambas, pero callar no contenta a ninguna."),
    };

    // Each species has names of its own: they sing them, growl them, chirp them, or call them over a radio.
    private static readonly (string[] Heads, string[] Tails)[] Names =
    [
        (["Olu", "Ama", "Io", "Suu", "Lia", "Eo", "Nau", "Uli"], ["mei", "lune", "sao", "ria", "noa", "vei", "li", "don"]), (["Brok", "Gor", "Thum", "Dag", "Ork", "Hurn", "Mog", "Kard"], ["ath", "un", "oll", "ug", "marn", "eth", "ok", "dur"]),
        (["Pip", "Tisk", "Vri", "Sef", "Chi", "Nil", "Lif", "Rik"], ["et", "ili", "ka", "orn", "wen", "is", "ti", "ay"]), (["Cass", "Jor", "Wel", "Hal", "Dene", "Mar", "Ry", "Tam"], [" Voss", " Kell", " Ardry", " Quill", " Sonn", " Brae", " Holt", " Ness"]),
    ];

    public static string Name(int species, int face) { var (heads, tails) = Names[species % Names.Length]; return heads[face & 7] + tails[(face >> 3) & 7]; }
    public static string Name(PersonView p) => Name(p.Species, p.Face);
    public static string Office(int seat) => Texts.Get("seat." + (Seat)seat);
    public static string Says(PersonView p) => Texts.Get($"creed.{p.Creed}.{(p.Face >> 6) & 1}");
    public static string Gives(PersonView p) => Texts.Get("person.gives", p.Gives, Texts.Get("effect." + p.Effect));
    public static string Costs(PersonView p) => p.Fault is { } f ? Texts.Get("person.costs", p.Costs, Texts.Get("effect." + f)) : "";
    private static string Deeds(IEnumerable<int> all) => string.Join(", ", all.Select(d => Texts.Get("deed." + (Deed)d)));
    /// <summary>The two things a creed likes most, and the two it can bear least.</summary>
    public static string Likes(Content c, Creed creed) { var l = c.Creeds[(int)creed].Likes; return Texts.Get("person.likes", Deeds(Enumerable.Range(0, l.Length).Where(i => l[i] > 0).OrderByDescending(i => l[i]).Take(2))); }
    public static string Hates(Content c, Creed creed) { var l = c.Creeds[(int)creed].Likes; return Texts.Get("person.hates", Deeds(Enumerable.Range(0, l.Length).Where(i => l[i] < 0).OrderBy(i => l[i]).Take(2))); }
    /// <summary>What the two of a quarrel want; the one with the lower creed is named first.</summary>
    public static string Matter(PersonView a, PersonView b) { var (x, y) = a.Creed < b.Creed ? (a, b) : (b, a); return Texts.Get($"quarrel.{(int)x.Creed / 2}.{(x.Face + y.Face) & 1}", Name(x), Name(y)); }
    public static string Left(int b) { var (species, face, why) = World.Gone(b); return Texts.Get("left." + why, Name(species, face)); }

    public static string? News(Snapshot s, WorldEvent e)
    {
        string Who(int seat) => s.Empires[e.Empire].Council.People.FirstOrDefault(p => p.Seat == seat) is { } p ? Name(p) : Office(seat);
        return e.Kind switch { EventKind.PersonLeft => Left(e.B), EventKind.SeatOpen => Texts.Get("ev.SeatOpen", Office(e.A)), EventKind.PersonGrew => Texts.Get("ev.PersonGrew", Office(e.A), Who(e.A), e.B), EventKind.Quarrelled => Texts.Get("ev.Quarrelled", Who(e.A), Who(e.B)), _ => null };
    }
}
