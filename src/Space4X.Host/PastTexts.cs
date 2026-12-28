using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Where each people comes from, in words.</summary>
public static class PastTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["past.Hearth"] = ("Those who stayed", "Los que se quedaron"), ["past.Cradles"] = ("Two cradles", "Dos cunas"), ["past.Convoy"] = ("The long convoy", "El largo convoy"), ["past.Ember"] = ("The second time", "La segunda vez"), ["past.Closed"] = ("The closed sky", "El cielo cerrado"),
        ["past.Hearth.text"] = ("Nobody ever saw a good reason to leave. They built one more floor instead.", "Nadie vio nunca un buen motivo para irse. En vez de eso, hicieron otra planta."),
        ["past.Cradles.text"] = ("They grew up on two worlds at once, and have never agreed which one is home.", "Crecieron en dos mundos a la vez y nunca se han puesto de acuerdo en cuál es su casa."),
        ["past.Convoy.text"] = ("They came from very far away with everything they own. Half of it is still packed.", "Vinieron de muy lejos con todo lo que tenían. La mitad sigue sin desembalar."),
        ["past.Ember.text"] = ("They had already been out among the stars once. Nobody remembers how it ended.", "Ya habían estado una vez entre las estrellas. Nadie recuerda cómo acabó."),
        ["past.Closed.text"] = ("For two hundred years the guns overhead let nothing leave. Then, one day, they stopped.", "Durante doscientos años los cañones de ahí arriba no dejaron salir nada. Un día pararon."),
        ["past.Hearth.rule"] = ("Your home world has {0} sites and its facilities make {1} % more. Each year, for a century, it finds room and work for {2} % more people.", "Tu mundo natal tiene {0} solares y sus instalaciones producen un {1} % más. Cada año, durante un siglo, encuentra sitio y trabajo para un {2} % más de gente."),
        ["past.Cradles.rule"] = ("You begin with two worlds. While you hold both, insight +{0} %. If you lose one, −{1} % of stability until it is yours again. Each year, for a century, both find room and work for {2} % more people.", "Empiezas con dos mundos. Mientras tengas los dos, saber +{0} %. Si pierdes uno, −{1} % de estabilidad hasta que lo recuperes. Cada año, durante un siglo, los dos encuentran sitio y trabajo para un {2} % más de gente."),
        ["past.Convoy.rule"] = ("A new colony costs you {0} % less ore, is ready sooner and gets far more settlers.", "Fundar una colonia te cuesta un {0} % menos de mineral, tarda menos y lleva a mucha más gente."),
        ["past.Ember.rule"] = ("Each system of yours without colonies brings {0} of insight a month, and {1} more for each year that passes, for a century. You begin with {2} technologies and know the systems around you.", "Cada sistema tuyo sin colonias trae {0} de saber al mes, y {1} más por cada año que pasa, durante un siglo. Empiezas con {2} tecnologías y conoces los sistemas que te rodean."),
        ["past.Closed.rule"] = ("Your ships cost {0} % less power while they are in your own systems. You begin with {1} needles.", "Tus naves gastan un {0} % menos de energía mientras están en tus sistemas. Empiezas con {1} agujas."),
        ["past.gift.Settle.up"] = ("colonies ready sooner and with more settlers (+{0} %)", "colonias más rápidas y con más gente (+{0} %)"), ["past.gift.Settle.down"] = ("colonies slower and with fewer settlers (−{0} %)", "colonias más lentas y con menos gente (−{0} %)"),
        ["past.gift.SiteCost.up"] = ("facilities {0} % cheaper", "instalaciones un {0} % más baratas"),
        ["past.choose"] = ("Where do they come from?", "¿De dónde vienen?"), ["past.take"] = ("From here", "De aquí"), ["past.how"] = ("Where you come from", "De dónde vienes"), ["past.of"] = ("They come from: {0}", "Vienen de: {0}"),
        ["past.none"] = ("Still to be written", "Está por escribir"), ["past.none.text"] = ("They have only just become a people. Whatever they will tell about themselves is still to happen.", "Acaban de convertirse en un pueblo. Lo que contarán de sí mismos aún no ha pasado."),
        ["past.story"] = ("A story that only this people lives begins in the third year: {0}.", "En el tercer año empieza una historia que solo vive este pueblo: {0}."),
        ["past.now.Hearth"] = ("Today your home world has room and work for {0} % more people than any other of its size.", "Hoy tu mundo natal tiene sitio y trabajo para un {0} % más de gente que cualquier otro de su tamaño."),
        ["past.now.Cradles"] = ("You hold both. Today each has room and work for {0} % more people than any other world of its size.", "Tienes los dos. Hoy cada uno tiene sitio y trabajo para un {0} % más de gente que cualquier otro mundo de su tamaño."),
        ["past.now.lost"] = ("One of the two cradles is in other hands. Nobody sleeps well.", "Una de las dos cunas está en otras manos. Nadie duerme bien."), ["past.now.alone"] = ("There was no room for a second cradle beside this one.", "Junto a esta no había sitio para una segunda cuna."),
        ["past.now.Convoy"] = ("A colony costs you {0} of ore, and not {1}.", "Una colonia te cuesta {0} de mineral, y no {1}."),
        ["past.now.Ember"] = ("You have {0} systems without colonies. Each brings {1} of insight a month.", "Tienes {0} sistemas sin colonias. Cada uno trae {1} de saber al mes."),
        ["past.now.Closed"] = ("Today this saves you {0} of power a month.", "Hoy te ahorra {0} de energía al mes."),
        ["past.twin"] = ("One of your two cradles. While you hold both, all your people think better.", "Una de tus dos cunas. Mientras tengas las dos, toda tu gente piensa mejor."),
        ["past.echo"] = ("You were here once before. What is left still teaches you {0} of insight a month.", "Ya estuvisteis aquí una vez. Lo que queda aún os enseña {0} de saber al mes."),
    };

    public static string Name(Past? p) => Texts.Get(p is null ? "past.none" : "past." + p);
    public static string About(Past? p) => Texts.Get(p is null ? "past.none.text" : $"past.{p}.text");

    /// <summary>The rule of a past with its numbers.</summary>
    public static string Rule(Content c, Past past)
    {
        var p = c.Pasts[(int)past]; string key = $"past.{past}.rule";
        return past switch
        {
            Past.Hearth => Texts.Get(key, p.Size, p.Amount, p.Deepen), Past.Cradles => Texts.Get(key, p.Amount, p.Price, p.Deepen), Past.Convoy => Texts.Get(key, p.Amount),
            Past.Ember => Texts.Get(key, Texts.Fine(p.Amount), Texts.Fine(p.Deepen), p.Known), _ => Texts.Get(key, p.Amount, p.Ships[0]),
        };
    }

    /// <summary>What it adds and takes away besides its rule; empty when there is nothing.</summary>
    public static string Also(Content c, Past past) => c.Pasts[(int)past].Gifts is { Length: > 0 } g ? StateTexts.Also(g) : "";
    /// <summary>The name of the story that only this past has.</summary>
    public static string Story(Content c, Past past) => Texts.Get("past.story", Texts.Get("story." + c.Stories[c.StoryOf[(int)past]].Id));

    /// <summary>What it does for an empire today.</summary>
    public static string Now(Content c, EmpireView e)
    {
        var p = e.Past; if (p.From is not { } from) return About(null);
        return from switch
        {
            Past.Hearth => Texts.Get("past.now.Hearth", p.Room), Past.Cradles => p.Twin < 0 ? Texts.Get("past.now.alone") : p.Together ? Texts.Get("past.now.Cradles", p.Room) : Texts.Get("past.now.lost"),
            Past.Convoy => Texts.Get("past.now.Convoy", Texts.Fine(p.Colony), Texts.Fine(c.Rules.ColonizeCost)), Past.Ember => Texts.Get("past.now.Ember", p.Empty, Texts.Fine(p.Echo)), _ => Texts.Get("past.now.Closed", Texts.Fine(p.Saved)),
        };
    }
}
