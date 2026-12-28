using Space4X.Sim;

namespace Space4X.Host;

/// <summary>What each kind of world asks from whoever builds on it.</summary>
public static class GroundTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["ground.Cradle"] = ("A cradle", "Una cuna"), ["ground.Cradle.text"] = ("Your people were born here. It asks for nothing: build what you need.", "Tu gente nació aquí. No pide nada: construye lo que te haga falta."),
        ["ground.Ocean"] = ("The currents", "Las corrientes"), ["ground.Ocean.text"] = ("The sea carries what one facility leaves over to the next. Mix them: no kind should pass 40 % of the total.", "El mar lleva a cada instalación lo que le sobra a otra. Mézclalas: ninguna clase debería pasar del 40 % del total."),
        ["ground.Jungle"] = ("The wild ground", "La tierra salvaje"), ["ground.Jungle.text"] = ("People without a facility live off the forest: they bring food and learn, and cost no power. Build little: each facility fells ground that feeds {0} people.", "Quien no tiene instalación vive del bosque: trae comida y aprende, y no gasta energía. Construye poco: cada instalación tala suelo que mantiene a {0} personas."),
        ["ground.Desert"] = ("One single work", "Una sola obra"), ["ground.Desert.text"] = ("Nothing stands in the way for a thousand miles. Choose one kind of facility and repeat it until it is 85 % of all.", "Nada estorba en mil kilómetros. Elige una clase de instalación y repítela hasta que sea el 85 % del total."),
        ["ground.Ice"] = ("The warmth", "El calor"), ["ground.Ice.text"] = ("What is not warm works badly. Each reactor warms {0} more facilities.", "Lo que está frío trabaja mal. Cada reactor calienta otras {0} instalaciones."),
        ["ground.Rock"] = ("The deep", "Lo profundo"), ["ground.Rock.text"] = ("There is nothing above, and everything is below. Mines should be 60 % of the total.", "Arriba no hay nada y abajo está todo. Las minas deberían ser el 60 % del total."),
        ["ground.Lava"] = ("The open vein", "La vena abierta"), ["ground.Lava.text"] = ("Heat and metal come up by themselves. Reactors and mines together should be 80 % of the total.", "El calor y el metal suben solos. Entre reactores y minas deberían sumar el 80 % del total."),
        ["ground.Toxic"] = ("The strange air", "El aire extraño"), ["ground.Toxic.text"] = ("Nobody would live here except to understand it. Half of the facilities should be institutes.", "Nadie viviría aquí si no fuera para entenderlo. La mitad de las instalaciones deberían ser institutos."),
        ["ground.Gas"] = ("The storm", "La tormenta"), ["ground.Gas.text"] = ("Cities hang from the wind. Reactors and institutes together should be 80 % of the total.", "Las ciudades cuelgan del viento. Entre reactores e institutos deberían sumar el 80 % del total."),
        ["ground.accord"] = ("Accord with this world", "Acuerdo con este mundo"), ["ground.young"] = ("With {0} facilities this world will begin to answer.", "Con {0} instalaciones este mundo empezará a responder."),
        ["ground.gives"] = ("Its facilities make {0} % because of it.", "Por eso sus instalaciones rinden un {0} %."), ["ground.wild"] = ("{0} people live off the forest.", "{0} personas viven del bosque."),
        ["ground.then"] = ("Accord: {0} → {1} %", "Acuerdo: {0} → {1} %"), ["ground.clear"] = ("Take down (nothing is paid back)", "Derribar (no se devuelve nada)"), ["reason.7"] = ("Leaves the rest of the forest standing", "Deja en pie el resto del bosque"),
        ["no.clear"] = ("A colony keeps at least one facility", "Una colonia conserva al menos una instalación"),
    };

    public static string Text(Ground ground, RulesDef r) => Texts.Get($"ground.{ground}.text", ground == Ground.Jungle ? r.ForestPeople : r.HeatReach);
}
