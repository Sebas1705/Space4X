using Space4X.Sim;

namespace Space4X.Host;

/// <param name="At">The last system it reached.</param>
/// <param name="Goal">Where it goes: the system it will rob, or its lair when it is <paramref name="Homeward"/>.</param>
/// <param name="Worth">Compared with <see cref="EmpireView.Navy"/>, in tenths.</param>
/// <param name="Robbing">It is over a colony and nobody stops it.</param>
public sealed record RaidView(int At, int To, int DaysLeft, int Days, int Goal, bool Homeward, long Worth, bool Robbing, int[] Path);

/// <summary>Who lives in a system without being an empire, as the player sees them.</summary>
/// <param name="Known">An explorer has been there; before that only their raids are seen.</param>
/// <param name="Trust">Of the player; <paramref name="Rival"/> has the most among the others, or is -1.</param>
/// <param name="Heard">Lessons that the player has had.</param>
/// <param name="Safe">Days that the payment of the player still lasts.</param>
/// <param name="Foe">The player has defied them.</param>
/// <param name="Hired">Whom they will rob for the player, or -1.</param>
/// <param name="Rest">Days until the next gift.</param>
/// <param name="Life">Of their full strength, in percent.</param>
/// <param name="Ore">What each <see cref="Approach"/> costs.</param>
public sealed record DwellerView(int Def, int System, Dwelling Stage, bool Known, int Friend, int Trust, int Rival, int RivalTrust, int Heard, int Safe, bool Foe, int Hired, int Rest, int Life, long Worth, long People, int[] Ore, RaidView? Raid);

/// <summary>The inhabitants: who they are, what they like, what they teach and what became of them.</summary>
public static class DwellerTexts
{
    private static readonly DwellerDef[] Defs = SimHost.LoadContent().Dwellers;
    public static string Name(DwellerView d) => Texts.Get("dw." + Defs[d.Def].Id);
    public static DwellerKind Kind(DwellerView d) => Defs[d.Def].Kind;

    /// <summary>What happened among them, or null when it is not about them or the player has not seen it.</summary>
    public static string? News(Snapshot s, WorldEvent e)
    {
        if (!About(e.Kind) || e.A < 0 || e.A >= s.Dwellers.Length) return null; var d = s.Dwellers[e.A]; string who = Name(d), at = Texts.SystemName(s.Seed, d.System), empire = e.Empire < 0 ? "" : Texts.Empire(s, e.Empire); bool mine = e.Empire == s.Human;
        return e.Kind switch
        {
            EventKind.FolkFriend => e.Empire < 0 ? Texts.Get("ev.FolkFriend.none", who, Texts.Empire(s, e.B)) : Texts.Get("ev.FolkFriend", who, empire),
            EventKind.RaidSent => Texts.Get("ev.RaidSent", who, Texts.SystemName(s.Seed, e.B)), EventKind.Raided => Texts.Get("ev.Raided", who, e.B, Texts.Get("effect." + Defs[d.Def].Takes)), EventKind.RaidBeaten => Texts.Get("ev.RaidBeaten", who, Texts.SystemName(s.Seed, e.B)),
            EventKind.RaidSold => Texts.Get(mine ? "ev.RaidSold.me" : "ev.RaidSold", who, empire, Texts.Empire(s, e.B)), _ => Texts.Get("ev." + e.Kind, who, empire, at),
        };
    }

    public static bool About(EventKind k) => k is >= EventKind.DwellerMet and <= EventKind.GuardianBroken;

    /// <summary>Whether the player learns of it: what it did or suffered itself, and what becomes of a place for good.</summary>
    public static bool Told(WorldEvent e, int human) => human < 0 ? e.Kind is not (EventKind.DwellerMet or EventKind.GuardianHeard) : e.Empire == human || (e.B == human && e.Kind is EventKind.FolkFriend or EventKind.RaidSold && e.B == human) || e.Kind is EventKind.FolkJoined or EventKind.FolkTaken or EventKind.LairBroken or EventKind.GuardianBroken or EventKind.Defied;

    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["dw.Folk"] = ("A people without ships", "Un pueblo sin naves"), ["dw.Raiders"] = ("Raiders", "Saqueadores"), ["dw.Guardian"] = ("A guardian", "Un guardián"),
        ["dw.here"] = ("Nobody can claim this star while somebody lives here.", "Nadie puede reclamar esta estrella mientras aquí viva alguien."), ["dw.here.open"] = ("It lets you claim this star.", "Te deja reclamar esta estrella."), ["dw.open"] = ("Speak", "Hablar"), ["dw.see"] = ("Look closer", "Ver de cerca"), ["dw.close"] = ("Close", "Cerrar"),

        ["dw.kiln"] = ("The Kilnwrights", "Los Horneros"), ["dw.kiln.text"] = ("They stayed inside this moon when the other okhul left, because the core was still warm. They have worked the same fire for nine thousand years and want to know what others have learnt about it.",
            "Se quedaron dentro de esta luna cuando los demás okhul se fueron, porque el núcleo aún estaba caliente. Llevan nueve mil años con el mismo fuego y quieren saber qué han aprendido otros sobre él."),
        ["dw.tideglass"] = ("The Stillwater", "Los de Aguamansa"), ["dw.tideglass.text"] = ("Sedari who grew tired of noise. They poured a sea into a glass and hung it in the dark. An engine nearby hurts them like a scream.",
            "Sedari que se cansaron del ruido. Vertieron un mar en un cristal y lo colgaron en la oscuridad. Un motor cercano les duele como un grito."),
        ["dw.loom"] = ("The Loomfolk", "Los del Telar"), ["dw.loom.text"] = ("Velim who weave cables strong enough to moor a moon. Everything they own was once a present, and they remember who gave each thread.",
            "Velim que tejen cables capaces de amarrar una luna. Todo lo que tienen fue un regalo alguna vez, y recuerdan quién les dio cada hilo."),
        ["dw.choir"] = ("The Moored Choir", "El Coro Amarrado"), ["dw.choir.text"] = ("Eight tarrow ships that ran out of fuel together and tied themselves nose to tail. They sing on every frequency at once, so as not to be alone, and they are afraid of who may hear them.",
            "Ocho naves tarrow que se quedaron sin combustible a la vez y se ataron unas a otras. Cantan en todas las frecuencias para no estar solas, y les da miedo quién pueda oírlas."),
        ["dw.rust"] = ("The Rust Court", "La Corte del Óxido"), ["dw.rust.text"] = ("Deserters of six wars who crowned a scrap dealer. They take ore from whoever has much and guards it badly, and call it a tax.",
            "Desertores de seis guerras que coronaron a un chatarrero. Le quitan mineral a quien tiene mucho y lo guarda mal, y lo llaman impuesto."),
        ["dw.tally"] = ("The Tallymen", "Los Cobradores"), ["dw.tally.text"] = ("They say that everybody owes them power, and they can show you the sum. The account is always open, and they work for others if the price is right.",
            "Dicen que todo el mundo les debe energía, y pueden enseñarte la cuenta. La cuenta nunca se cierra, y trabajan para otros si el precio es bueno."),
        ["dw.well"] = ("The Tortoise of the Well", "La Tortuga del Pozo"), ["dw.well.text"] = ("It curls around a shaft of light that has no bottom. Moss has grown on its back since before there were stars with names. One eye has opened, and it waits for you to say something.",
            "Se enrosca alrededor de un pozo de luz que no tiene fondo. Le crece musgo en la espalda desde antes de que las estrellas tuvieran nombre. Ha abierto un ojo y espera a que digas algo."),
        ["dw.bell"] = ("The Slow Bell", "La Campana Lenta"), ["dw.bell.text"] = ("It strikes once in eleven years. Between one stroke and the next there is a voice in the metal, too slow for any ear, and it has not finished its first sentence.",
            "Suena una vez cada once años. Entre un toque y el siguiente hay una voz en el metal, demasiado lenta para cualquier oído, y aún no ha terminado su primera frase."),
        ["dw.gardener"] = ("The Last Gardener", "El Último Jardinero"), ["dw.gardener.text"] = ("Its makers are dust. It still waters what they planted under a broken dome, and it has bred seeds that grow where nothing should. It would like to hand over the garden, but not to anybody.",
            "Quienes lo hicieron son polvo. Aún riega lo que plantaron bajo una cúpula rota, y ha criado semillas que crecen donde nada debería. Querría dejar el jardín a alguien, pero no a cualquiera."),

        ["dw.likes.Gifts"] = ("They value gifts twice as much as anything else.", "Valoran los regalos el doble que cualquier otra cosa."), ["dw.likes.Lessons"] = ("They value teachers twice as much as anything else.", "Valoran a los maestros el doble que cualquier otra cosa."),
        ["dw.likes.Guard"] = ("They trust whoever keeps a fleet of size {0} or more over them.", "Confían en quien mantiene sobre ellos una flota de tamaño {0} o más."), ["dw.likes.Quiet"] = ("They want quiet: ships that rest here cost you trust, and leaving them alone earns it.", "Quieren silencio: las naves que paran aquí te quitan confianza, y dejarlos en paz te la da."),
        ["dw.gives"] = ("Their best friend gets +{0} % {1}.", "Su mejor amigo recibe +{0} % de {1}."), ["dw.place"] = ("Whoever owns this place gets +{0} % {1}. If the guardian is killed, half of it.", "Quien posea este lugar recibe +{0} % de {1}. Si se mata al guardián, la mitad."), ["dw.place.half"] = ("This place gives +{0} % {1} to its owner.", "Este lugar da +{0} % de {1} a su dueño."),
        ["dw.trust"] = ("Trust in you", "Confianza en ti"), ["dw.trust.rival"] = ("Trust in {0}", "Confianza en {0}"), ["dw.friend.me"] = ("You are their best friend.", "Eres su mejor amigo."), ["dw.friend.other"] = ("Their best friend is {0}.", "Su mejor amigo es {0}."), ["dw.friend.none"] = ("They have no friend yet. It takes {0} % trust.", "Aún no tienen amigo. Hace falta un {0} % de confianza."),
        ["dw.heard"] = ("What you have understood", "Lo que has entendido"), ["dw.strength"] = ("Their strength against your navy", "Su fuerza frente a tu marina"), ["dw.foe"] = ("You have defied them. A fleet that rests here fights them.", "Los has desafiado. Una flota que pare aquí lucha con ellos."),
        ["dw.raid.how"] = ("They rob the colonies that are near, rich and unguarded. A fleet at home stops a raid, and a fleet that rests at their lair fights them.", "Roban las colonias cercanas, ricas y sin defensa. Una flota en casa detiene un saqueo, y una flota que pare en su guarida lucha con ellos."),
        ["dw.safe"] = ("They leave you alone for {0} more days.", "Te dejarán en paz {0} días más."), ["dw.hired"] = ("You have hired them against {0}.", "Los has contratado contra {0}."), ["dw.takes"] = ("They want {0}, and take {1} % of what you have stored.", "Quieren {0}, y se llevan un {1} % de lo que tengas guardado."),

        ["dw.Gift"] = ("Send gifts", "Enviar regalos"), ["dw.Gift.note"] = ("{0}k ore. +{1} trust. Once a year.", "{0}k de mineral. +{1} de confianza. Una vez al año."), ["dw.Teach"] = ("Send a teacher", "Enviar un maestro"), ["dw.Teach.note"] = ("One of your explorers for {0} days. +{1} trust.", "Uno de tus exploradores durante {0} días. +{1} de confianza."),
        ["dw.Welcome"] = ("Welcome them", "Acogerlos"), ["dw.Welcome.note"] = ("{0}k ore. They join you with their star and {1} people. You need to be their best friend, {2} % trust and a border here.", "{0}k de mineral. Se unen a ti con su estrella y {1} habitantes. Hace falta ser su mejor amigo, un {2} % de confianza y tener frontera aquí."),
        ["dw.Pay"] = ("Pay them", "Pagarles"), ["dw.Pay.note"] = ("{0}k ore. They leave you alone for {1} years.", "{0}k de mineral. Te dejan en paz {1} años."), ["dw.Hire"] = ("Hire them against {0}", "Contratarlos contra {0}"), ["dw.Hire.note"] = ("Set them on a rival for {0}k ore. They may tell who paid.", "Lánzalos contra un rival por {0}k de mineral. Puede que cuenten quién pagó."), ["dw.Hire.head"] = ("Work for you", "Trabajar para ti"),
        ["dw.Listen"] = ("Listen", "Escuchar"), ["dw.Listen.note"] = ("One of your explorers for {0} days and {1}k ore. After {2} times you understand it, and it lets you claim this star.", "Uno de tus exploradores durante {0} días y {1}k de mineral. Tras {2} veces lo entiendes, y te deja reclamar esta estrella."),
        ["dw.Defy"] = ("Defy them", "Desafiarlos"), ["dw.Defy.Folk.note"] = ("Your fleets can take them by force. You get half of the people, and they will want to leave. Everybody will think worse of you.", "Tus flotas podrán someterlos. Consigues la mitad de la gente, y querrá marcharse. Todos pensarán peor de ti."),
        ["dw.Defy.Guardian.note"] = ("Your fleets can kill it. It is far stronger than it looks, and its place will give only half.", "Tus flotas podrán matarlo. Es mucho más fuerte de lo que parece, y su lugar dará solo la mitad."), ["dw.Relent"] = ("Leave them in peace", "Dejarlos en paz"), ["dw.Relent.note"] = ("Your fleets stop fighting them.", "Tus flotas dejan de luchar con ellos."),

        ["no.dw.rest"] = ("They are still counting the last gifts: {0} more days", "Aún están contando los últimos regalos: {0} días más"), ["no.dw.busy"] = ("All your explorers are at work", "Todos tus exploradores están ocupados"), ["no.dw.full"] = ("There is nothing left to win", "Ya no queda nada que ganar"), ["no.dw.friend"] = ("They do not trust you enough", "No confían bastante en ti"), ["no.dw.border"] = ("You need a system next to theirs", "Necesitas un sistema junto al suyo"),
        ["no.dw.safe"] = ("They are paid already", "Ya están pagados"), ["no.dw.hire"] = ("They cannot: it has paid them, is your partner or has nothing near", "No pueden: les ha pagado, es tu socio o no tiene nada cerca"), ["no.dw.out"] = ("They are busy with somebody already", "Ya están ocupados con alguien"), ["no.dw.claim"] = ("Somebody lives here", "Aquí vive alguien"),

        ["dw.well.1"] = ("“You are quick,” it says, after a month. “Quick things look down. Look down.” Your people look, and see that the light in the shaft comes from the other side of something.", "«Sois rápidos», dice, al cabo de un mes. «Lo rápido mira hacia abajo. Mirad.» Tu gente mira y ve que la luz del pozo viene del otro lado de algo."),
        ["dw.well.2"] = ("It tells of those who came before you. They drank until the light went out, and it had to wait forty thousand years for the first spark. It does not sound angry. It sounds like a nurse.", "Cuenta de los que vinieron antes. Bebieron hasta que la luz se apagó, y tuvo que esperar cuarenta mil años a la primera chispa. No suena enfadada. Suena a enfermera."),
        ["dw.well.3"] = ("“Take a cup,” it says, “never a jar.” Then it uncurls, one plate after another, and leaves a gap as wide as a ship. It seems that this was the whole test.", "«Llevaos una taza», dice, «nunca una tinaja.» Entonces se desenrosca, placa a placa, y deja un hueco del ancho de una nave. Parece que esa era toda la prueba."),
        ["dw.bell.1"] = ("Your people play the recording ten thousand times faster. It is a voice, and it says: “Before I begin—”", "Tu gente pone la grabación diez mil veces más rápido. Es una voz, y dice: «Antes de empezar…»"),
        ["dw.bell.2"] = ("Someone has the idea of answering just as slowly. It takes half a year to say good morning. The bell is silent for a whole day, and then rings outside its hour.", "A alguien se le ocurre contestar igual de despacio. Decir buenos días lleva medio año. La campana calla un día entero y luego suena fuera de hora."),
        ["dw.bell.3"] = ("It is a list. Every mistake made by those who built it, in order, so that nobody repeats them. “You are the first who stayed to listen,” it says. “Stay near. There is more.”", "Es una lista. Todos los errores de quienes la hicieron, en orden, para que nadie los repita. «Sois los primeros que os quedáis a escuchar», dice. «Quedaos cerca. Hay más.»"),
        ["dw.gardener.1"] = ("It does not look up. It gives your explorer a tool, points at a bed of black soil and goes on working. They work until night, and nobody says a word.", "No levanta la vista. Le da una herramienta a tu explorador, señala un bancal de tierra negra y sigue a lo suyo. Trabajan hasta la noche y nadie dice una palabra."),
        ["dw.gardener.2"] = ("Today it speaks: names of plants, and after each one the name of who planted it. It asks your explorer for a name too, and writes it on a small stone.", "Hoy habla: nombres de plantas y, tras cada uno, el nombre de quien la plantó. También le pide un nombre a tu explorador, y lo escribe en una piedrecita."),
        ["dw.gardener.3"] = ("There is a second lantern on the bench, lit. “I have waited for hands,” it says. “I did not think they would be so small. They will do.”", "Hay un segundo farol sobre el banco, encendido. «He esperado unas manos», dice. «No pensé que fueran tan pequeñas. Servirán.»"),

        ["dw.met"] = ("Somebody lives here", "Aquí vive alguien"), ["dw.lesson"] = ("Lesson {0} of {1}", "Lección {0} de {1}"), ["dw.lesson.end"] = ("You understand it. It lets you claim this star.", "Lo entiendes. Te deja reclamar esta estrella."),
        ["dw.FolkJoined"] = ("{0} join you", "Se te une un pueblo: {0}"), ["dw.FolkJoined.text"] = ("They sent one ship, the first they have ever built, and it carried only a door. “It is ours,” they said. “It opens from your side too.”", "Enviaron una nave, la primera que han construido, y solo llevaba una puerta. «Es nuestra», dijeron. «También se abre desde vuestro lado.»"),
        ["dw.FolkTaken"] = ("{0} surrender", "Se rinde un pueblo: {0}"), ["dw.FolkTaken.text"] = ("They had nothing to fight with except the place itself, and they used it. Those who are left do what they are told, and do not look at your people.", "No tenían nada con que luchar salvo el propio lugar, y lo usaron. Los que quedan hacen lo que se les dice y no miran a tu gente."),
        ["dw.LairBroken"] = ("The lair is dark", "La guarida está a oscuras"), ["dw.LairBroken.text"] = ("In the hold you find ore with the seals of half the galaxy. A few boats got away without lights. They will not call it a tax again.", "En la bodega encuentras mineral con los sellos de media galaxia. Unos cuantos botes escaparon sin luces. No volverán a llamarlo impuesto."),
        ["dw.GuardianBroken"] = ("The guardian is dead", "El guardián ha muerto"), ["dw.GuardianBroken.text"] = ("It did not defend itself at first. It seemed to be waiting for you to notice what you were doing. The place still works, but nobody is left who knows how to look after it.", "Al principio no se defendió. Parecía esperar a que os dierais cuenta de lo que hacíais. El lugar aún funciona, pero no queda nadie que sepa cuidarlo."),
        ["dw.RaidSent"] = ("Raid on {0}", "Saqueo a {0}"), ["dw.RaidSent.text"] = ("{0} are on their way to {1} and arrive in about {2} days. Without a fleet there, they will take {3} % of your {4}.", "Las naves de {0} van hacia {1} y llegan en unos {2} días. Si no hay una flota allí, se llevarán un {3} % de tu {4}."),
        ["dw.RaidSold"] = ("They talk", "Se van de la lengua"), ["dw.RaidSold.text"] = ("One of them drank too much in your port and told who had paid for the last raid: {0}.", "Uno de ellos bebió de más en tu puerto y contó quién había pagado el último saqueo: {0}."), ["dw.raid.go"] = ("See it", "Verlo"),

        ["dw.raid.label"] = ("Raid", "Saqueo"), ["warn.raid"] = ("Raid on {0}", "Saqueo a {0}"), ["warn.robbed"] = ("{0} is being robbed", "Están saqueando {0}"), ["dw.raid.here"] = ("Raiders are robbing this system. A fleet here can stop them.", "Los saqueadores están robando en este sistema. Una flota aquí puede detenerlos."), ["dw.raid.stand"] = ("The raid has {0} % of the strength of your whole navy.", "El saqueo tiene un {0} % de la fuerza de toda tu marina."),
        ["proj.Teach"] = ("A teacher is with them: {0} days", "Un maestro está con ellos: {0} días"), ["proj.Listen"] = ("Your people listen: {0} days", "Tu gente escucha: {0} días"),
        ["ev.DwellerMet"] = ("Your explorers find {0} at {2}", "Tus exploradores encuentran en {2}: {0}"), ["ev.FolkFriend"] = ("The best friend of {0} is now {1}", "El mejor amigo de {0} es ahora {1}"), ["ev.FolkFriend.none"] = ("{0} are no longer friends of {1}", "{0} ya no son amigos de {1}"),
        ["ev.FolkJoined"] = ("{0} join {1} with the star of {2}", "{0} se unen a {1} con la estrella de {2}"), ["ev.FolkTaken"] = ("{1} takes {0} by force at {2}", "{1} somete por la fuerza en {2}: {0}"), ["ev.Defied"] = ("{1} defies {0} at {2}", "{1} desafía en {2}: {0}"),
        ["ev.RaidSent"] = ("Raiders on their way to {1}: {0}", "Saqueadores hacia {1}: {0}"), ["ev.Raided"] = ("{0} rob you of {1}k {2}", "{0} te roban {1}k de {2}"), ["ev.RaidBeaten"] = ("You beat a raid at {1}: {0}", "Rechazas un saqueo en {1}: {0}"), ["ev.RaidSold"] = ("{1} hired raiders against {2}: {0}", "{1} contrató saqueadores contra {2}: {0}"), ["ev.RaidSold.me"] = ("{2} knows that you hired raiders against it: {0}", "{2} sabe que contrataste saqueadores en su contra: {0}"),
        ["ev.LairBroken"] = ("{1} puts out the lair at {2}: {0}", "{1} acaba con la guarida de {2}: {0}"), ["ev.GuardianHeard"] = ("{0} speaks to your people at {2}", "{0} habla con tu gente en {2}"), ["ev.GuardianBroken"] = ("{1} kills the guardian of {2}: {0}", "{1} mata al guardián de {2}: {0}"),
        ["guide.folk"] = ("Neighbours without ships", "Vecinos sin naves"), ["guide.folk.text"] = ("{1} live at {0}. Win their trust before somebody else does: their best friend gets a gift that lasts, and one day they may join.", "{1} viven en {0}. Gánate su confianza antes que otros: su mejor amigo recibe algo que dura, y un día pueden unirse."),
        ["guide.teach"] = ("Send a teacher to {0}", "Envía un maestro a {0}"), ["guide.teach.text"] = ("{1} live there. Their best friend gets a gift that lasts. A teacher costs no ore, only the time of an explorer, and your rivals will send theirs.", "Allí viven {1}. Su mejor amigo recibe algo que dura. Un maestro no cuesta mineral, solo el tiempo de un explorador, y tus rivales enviarán a los suyos."),
        ["guide.welcome"] = ("{1} would join you", "{1} se unirían a ti"), ["guide.welcome.text"] = ("The people of {0} trust you more than anybody. Welcome them: they bring their star and all their people.", "En {0} confían en ti más que en nadie. Acógelos: traen su estrella y a toda su gente."),
        ["guide.listen"] = ("Listen to {1}", "Escucha a {1}"), ["guide.listen.text"] = ("It lives at {0} and lets nobody in. Send an explorer to listen: {2} of {3} lessons learnt. Then you may claim its star, and the place gives a bonus.", "Vive en {0} y no deja entrar a nadie. Envía a un explorador a escuchar: llevas {2} de {3} lecciones. Después podrás reclamar su estrella, y el lugar da una ventaja."),
        ["guide.raiders"] = ("A raid is coming", "Viene un saqueo"), ["guide.raiders.text"] = ("Raiders fly to {0}. Pay them, or have a fleet there when they arrive.", "Los saqueadores van hacia {0}. Págales, o ten allí una flota cuando lleguen."),
    };
}
