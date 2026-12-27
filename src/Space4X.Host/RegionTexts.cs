using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Everything that regions say and everything that is said about them.</summary>
public static class RegionTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["empire.free"] = ("Free {0}", "{0} Libre"),
        ["regions"] = ("Regions", "Regiones"), ["regions.none"] = ("Everything is near your capital. Colonies {0} jumps away find a voice of their own.", "Todo está cerca de tu capital. Las colonias a {0} saltos encuentran su propia voz."),
        ["region"] = ("Region of {0}", "Región de {0}"), ["region.line"] = ("{0} systems · {1} people · {2} % of your output", "{0} sistemas · {1} habitantes · {2} % de tu producción"),
        ["m.tension"] = ("Tension", "Tensión"), ["m.goal"] = ("{0} %, rising to {1} %", "{0} %, sube al {1} %"), ["m.goal.down"] = ("{0} %, falling to {1} %", "{0} %, baja al {1} %"),
        ["region.why"] = ("Why: stability {0} %, autonomists {1} %, {2} % of your people and {3} jumps from the capital.", "Por qué: estabilidad del {0} %, autonomistas el {1} %, es el {2} % de tu gente y está a {3} saltos de la capital."),
        ["region.withheld"] = ("Its people hold back {0} % of what they make.", "Su gente retiene el {0} % de lo que produce."), ["region.keeps"] = ("It keeps {0} % of what it makes, for {1} more years.", "Se queda con el {0} % de lo que produce, durante {1} años más."), ["region.keeps.ever"] = ("It rules itself and keeps {0} % of what it makes.", "Se gobierna sola y se queda con el {0} % de lo que produce."),
        ["region.council"] = ("It has a seat in your council: {0} % less insight for you.", "Tiene un asiento en tu consejo: {0} % menos de saber para ti."),
        ["region.owed.Works"] = ("You promised facilities: {0} of {1} stand. {2} days left.", "Prometiste instalaciones: hay {0} de {1}. Quedan {2} días."), ["region.owed.Guard"] = ("You promised a guard: ships of size {0} inside the region for {1} more months. {2} days left.", "Prometiste una guardia: naves de tamaño {0} dentro de la región durante {1} meses más. Quedan {2} días."),
        ["region.listen"] = ("Listen", "Escuchar"), ["region.see"] = ("Go to its seat", "Ir a su sede"), ["region.at"] = ("From {0} · {1} days to answer", "Desde {0} · {1} días para responder"), ["region.last"] = ("This is their last warning. If you refuse, they leave.", "Es su último aviso. Si te niegas, se van."),
        ["region.later.tip"] = ("The game asks again 30 days before the time is over. Silence counts as a refusal.", "El juego vuelve a preguntar 30 días antes de que acabe el plazo. El silencio cuenta como una negativa."),
        ["region.now"] = ("Tension {0} % → {1} %", "Tensión {0} % → {1} %"),
        ["ans.calmer"] = ("tension −{0}", "tensión −{0}"), ["ans.worse"] = ("tension +{0}", "tensión +{0}"), ["ans.calm"] = ("calmer for ever", "más calma para siempre"), ["ans.grudge"] = ("they will remember it", "lo recordarán"), ["ans.facilities"] = ("{0} facility in each colony at once", "{0} instalación en cada colonia al momento"),
        ["ans.ships"] = ("{0} needles for your navy, at its seat", "{0} agujas para tu marina, en su sede"), ["ans.share"] = ("it keeps {0} % of its output for {1} years", "se queda con el {0} % de su producción durante {1} años"), ["ans.share.ever"] = ("it keeps {0} % of its output for ever", "se queda con el {0} % de su producción para siempre"),
        ["ans.council"] = ("{0} % less insight in all your empire", "{0} % menos de saber en todo tu imperio"), ["ans.Works"] = ("one more facility for each colony within {0} years", "una instalación más por colonia antes de {0} años"), ["ans.Guard"] = ("ships of size {1} there for {2} months within {0} years", "naves de tamaño {1} allí durante {2} meses antes de {0} años"),
        ["ans.word"] = ("If you break your word: tension +{0}.", "Si no cumples: tensión +{0}."), ["ans.leaves"] = ("They leave your empire.", "Se van de tu imperio."),
        ["demand.Works"] = ("Work for idle hands", "Trabajo para manos ociosas"), ["demand.Works.text"] = ("People here have nothing to do while there is free ground on every world. They ask you to build.", "Aquí hay gente sin nada que hacer y sitio libre en cada mundo. Te piden que construyas."),
        ["demand.Works.build"] = ("Build at once", "Construir ya"), ["demand.Works.build.done"] = ("Cranes rise over the workshops. For once the capital was quick.", "Las grúas se alzan sobre los talleres. Por una vez la capital ha sido rápida."),
        ["demand.Works.promise"] = ("Promise it", "Prometerlo"), ["demand.Works.promise.done"] = ("They write down the date. They will count every roof.", "Apuntan la fecha. Contarán cada tejado."),
        ["demand.Works.refuse"] = ("There is no ore for that", "No hay mineral para eso"), ["demand.Works.refuse.done"] = ("The hall empties without a word.", "La sala se vacía sin una palabra."),
        ["demand.Shield"] = ("Somebody to guard us", "Alguien que nos guarde"), ["demand.Shield.text"] = ("Foreign ships pass close to these worlds and nobody watches over them. They ask for a guard.", "Pasan naves extrañas cerca de estos mundos y nadie los vigila. Piden una guardia."),
        ["demand.Shield.ships"] = ("Build them a squadron", "Formar una escuadra"), ["demand.Shield.ships.done"] = ("New needles light their engines over the seat. Children learn their names.", "Agujas nuevas encienden sus motores sobre la sede. Los niños aprenden sus nombres."),
        ["demand.Shield.promise"] = ("Promise a fleet", "Prometer una flota"), ["demand.Shield.promise.done"] = ("They keep a dock free for it, and look at it every night.", "Le reservan un muelle y lo miran cada noche."),
        ["demand.Shield.refuse"] = ("The fleet is needed elsewhere", "La flota hace falta en otro sitio"), ["demand.Shield.refuse.done"] = ("They understand: they are on their own.", "Lo entienden: están solos."),
        ["demand.Levy"] = ("A lighter levy", "Un tributo más ligero"), ["demand.Levy.text"] = ("Freighters leave full and come back empty. They want to keep a part of what they make.", "Los cargueros salen llenos y vuelven vacíos. Quieren quedarse con una parte de lo que producen."),
        ["demand.Levy.lighter"] = ("Grant all they ask", "Conceder lo que piden"), ["demand.Levy.lighter.done"] = ("The markets of the region stay open all night.", "Los mercados de la región abren toda la noche."),
        ["demand.Levy.half"] = ("Meet them halfway", "Ceder la mitad"), ["demand.Levy.half.done"] = ("Nobody is happy and everybody signs. That is what a bargain looks like.", "Nadie está contento y todos firman. Así es un trato."),
        ["demand.Levy.refuse"] = ("Everybody pays the same", "Todos pagan igual"), ["demand.Levy.refuse.done"] = ("The next freighter leaves late, and lighter than it should.", "El siguiente carguero sale tarde y más ligero de lo debido."),
        ["demand.Voice"] = ("A voice of our own", "Una voz propia"), ["demand.Voice.text"] = ("They were born here and have never seen the capital. They want to decide about their own worlds.", "Han nacido aquí y nunca han visto la capital. Quieren decidir sobre sus mundos."),
        ["demand.Voice.charter"] = ("Let them rule themselves", "Dejar que se gobiernen"), ["demand.Voice.charter.done"] = ("They raise two flags: yours and one that they made themselves.", "Izan dos banderas: la tuya y una que han hecho ellos."),
        ["demand.Voice.council"] = ("Give them a seat in the council", "Darles un asiento en el consejo"), ["demand.Voice.council.done"] = ("The council argues longer than before, and hears more.", "El consejo discute más que antes, y oye más."),
        ["demand.Voice.refuse"] = ("The capital decides", "Decide la capital"), ["demand.Voice.refuse.done"] = ("Outside the hall somebody paints a new star on a wall.", "Fuera de la sala alguien pinta una estrella nueva en un muro."),
        ["warn.region"] = ("{0} asks", "{0} pide algo"), ["warn.region.last"] = ("{0} is about to leave", "{0} está a punto de irse"), ["warn.owed"] = ("Promise to {0}: {1} days", "Promesa a {0}: {1} días"),
        ["ev.RegionAsked"] = ("The region of {1} asks to be heard", "La región de {1} pide que la escuchen"), ["ev.RegionWarned"] = ("The region of {1} gives a last warning", "La región de {1} da un último aviso"), ["ev.RegionAnswered"] = ("Region of {1}: {2}", "Región de {1}: {2}"),
        ["ev.PromiseKept"] = ("You kept your word in {1}", "Has cumplido tu palabra en {1}"), ["ev.PromiseBroken"] = ("You broke your word in {1}", "Has faltado a tu palabra en {1}"), ["ev.Seceded"] = ("{0} leaves {3} and becomes a state of its own", "{0} se separa de {3} y se convierte en un estado"),
        ["al.PromiseBroken"] = ("You have not kept your word in the region of {1}. Its people will not forget it.", "No has cumplido tu palabra en la región de {1}. Su gente no lo olvidará."),
        ["al.Seceded"] = ("The region of {1} has left you. It is now {0}, and you are at war. You can let it go or fight for it.", "La región de {1} se ha separado. Ahora es {0} y estáis en guerra. Puedes dejarla ir o luchar por ella."),
        ["free.let"] = ("Let them go", "Dejarlos ir"), ["free.let.tip"] = ("They sign peace at once and there is a truce.", "Firman la paz al momento y hay una tregua."), ["free.fight"] = ("Fight for it", "Luchar por ella"), ["free.was"] = ("It left {0}", "Se separó de {0}"), ["free.back"] = ("If you take all its systems, the region comes back whole.", "Si tomas todos sus sistemas, la región vuelve entera."),
        ["precedent"] = ("Precedent", "Precedente"), ["precedent.line"] = ("+{0} tension in every region, and the whole empire pays {1} % less.", "+{0} de tensión en todas las regiones, y todo el imperio paga un {1} % menos."),
        ["precedent.none"] = ("Nobody has seen yet that asking pays.", "Nadie ha visto aún que pedir compense."), ["precedent.tip"] = ("Every region hears what you give to the others and wants the same. A refusal and the years make them forget.", "Cada región se entera de lo que das a las demás y quiere lo mismo. Una negativa y los años lo hacen olvidar."),
        ["precedent.now"] = ("Precedent {0} % → {1} %", "Precedente {0} % → {1} %"), ["precedent.heard"] = ("The news flies to {0} more regions.", "La noticia vuela a otras {0} regiones."), ["precedent.heard.one"] = ("The news flies to another region.", "La noticia vuela a otra región."),
        ["ans.precedent"] = ("precedent +{0}", "precedente +{0}"), ["ans.firm"] = ("precedent −{0}", "precedente −{0}"),
        ["duty.Regions"] = ("Regions: hear what they ask and answer", "Regiones: escuchar lo que piden y responder"),
    };

    /// <summary>What a precedent in thousandths does: points of tension in every region, and percent that the whole empire stops paying.</summary>
    public static string Precedent(Content c, int precedent) => precedent < 10 ? Texts.Get("precedent.none") : Texts.Get("precedent.line", precedent * c.Rules.PrecedentWeight / 1000, precedent * c.Rules.PrecedentLevy / 1000);

    /// <summary>What an answer brings, in words.</summary>
    public static string Effects(Content c, AnswerDef a, bool last)
    {
        var s = new List<string>(); int years = a.Days / SimHost.Year; s.Add(Texts.Get(a.Relief >= 0 ? "ans.calmer" : "ans.worse", Math.Abs(a.Relief)));
        if (a.Facilities > 0) s.Add(Texts.Get("ans.facilities", a.Facilities)); if (a.Ships > 0) s.Add(Texts.Get("ans.ships", a.Ships));
        if (a.Share > 0) s.Add(a.Days > 0 ? Texts.Get("ans.share", a.Share, years) : Texts.Get("ans.share.ever", a.Share)); if (a.Council > 0) s.Add(Texts.Get("ans.council", a.Council));
        if (a.Promise != Promise.None) s.Add(Texts.Get("ans." + a.Promise, years, c.Rules.RegionGuard, World.GuardMonths)); if (a.Calm != 0) s.Add(Texts.Get(a.Calm > 0 ? "ans.calm" : "ans.grudge")); if (a.Precedent != 0) s.Add(Texts.Get(a.Precedent > 0 ? "ans.precedent" : "ans.firm", Math.Abs(a.Precedent)));
        string all = string.Join(" · ", s); return char.ToUpperInvariant(all[0]) + all[1..] + (a.Promise != Promise.None ? ". " + Texts.Get("ans.word", c.Rules.PromiseBroken) : last && a.Relief < 0 ? ". " + Texts.Get("ans.leaves") : "");
    }
}
