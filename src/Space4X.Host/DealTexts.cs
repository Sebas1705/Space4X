using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Bargains and the Moot, in words.</summary>
public static class DealTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["ware.Nothing"] = ("nothing", "nada"), ["ware.Lesson"] = ("a lesson in {0}", "una lección de {0}"), ["ware.System"] = ("the system {0}", "el sistema {0}"), ["ware.Truce"] = ("{0} years of truce", "{0} años de tregua"),
        ["ware.Pact"] = ("a pact", "un pacto"), ["ware.Peace"] = ("peace", "la paz"), ["ware.War"] = ("a war on {0}", "una guerra contra {0}"), ["ware.Vote.1"] = ("a vote for the motion", "un voto a favor"), ["ware.Vote.0"] = ("a vote against the motion", "un voto en contra"),
        ["ware.stock"] = ("{0} of {1}", "{0} de {1}"),
        ["ware.tip.Lesson"] = ("One level of what they know better. Whoever learns needs {0} years before the next lesson.", "Un nivel de lo que saben mejor. Quien aprende necesita {0} años antes de otra lección."),
        ["ware.tip.System"] = ("Only systems without colonies: nobody sells people.", "Solo sistemas sin colonias: nadie vende personas."), ["ware.tip.Truce"] = ("Neither of you can attack the other meanwhile.", "Mientras tanto, ninguno puede atacar al otro."),
        ["ware.tip.Pact"] = ("You trade, open your borders and defend each other.", "Comerciáis, abrís las fronteras y os defendéis."), ["ware.tip.Peace"] = ("The war between you ends.", "Termina la guerra entre vosotros."), ["ware.tip.War"] = ("They join your war.", "Se une a tu guerra."),
        ["ware.tip.Vote"] = ("In the Moot, and it cannot be changed any more.", "En la Asamblea, y ya no se puede cambiar."), ["ware.tip.stock"] = ("What does not fit in the stores is lost.", "Lo que no cabe en el almacén se pierde."),
        ["deal"] = ("Bargain", "Negociar"), ["deal.with"] = ("Bargain with {0}", "Negociar con {0}"), ["deal.give"] = ("You give", "Tú das"), ["deal.ask"] = ("You ask for", "Tú pides"), ["deal.tip"] = ("One thing for one thing", "Una cosa a cambio de otra"),
        ["deal.choose"] = ("Put something on each side. The scales show how they see it.", "Pon algo en cada lado. La balanza muestra cómo lo ven."), ["deal.fair"] = ("What is fair?", "¿Qué es justo?"), ["deal.fair.tip"] = ("The amount at which they say yes", "La cantidad con la que dicen que sí"), ["deal.fair.no"] = ("No amount is right for them", "Ninguna cantidad les parece bien"),
        ["deal.send"] = ("Offer it", "Ofrecer"), ["deal.yes"] = ("They would say yes", "Dirían que sí"), ["deal.near"] = ("They want a little more", "Quieren un poco más"), ["deal.no"] = ("They would say no", "Dirían que no"), ["deal.never"] = ("They will never do that", "Nunca harán eso"), ["deal.love"] = ("They like it very much", "Les gusta mucho"),
        ["deal.gift"] = ("A gift: they will think better of you", "Un regalo: pensarán mejor de ti"), ["deal.asks"] = ("{0} offers {1} and asks for {2}.", "{0} ofrece {1} y pide {2}."), ["deal.accept"] = ("Accept", "Aceptar"), ["deal.refuse"] = ("Refuse", "Rechazar"), ["deal.other"] = ("Offer something else", "Ofrecer otra cosa"),
        ["deal.left"] = ("They wait {0} days for an answer.", "Esperan {0} días la respuesta."), ["deal.done"] = ("It is agreed", "Trato hecho"), ["deal.done.text"] = ("You give {0} and get {1}.", "Das {0} y recibes {1}."), ["deal.refused"] = ("{0} says no.", "{0} dice que no."), ["deal.again"] = ("Try again", "Probar otra vez"),
        ["deal.wait"] = ("You have just struck a bargain. You can strike another in {0} days.", "Acabáis de cerrar un trato. Podréis cerrar otro dentro de {0} días."), ["deal.void"] = ("It cannot be carried out any more: {0}.", "Ya no se puede cumplir: {0}."), ["deal.nothing"] = ("Nothing to offer now", "Ahora no hay nada que ofrecer"),
        ["regard"] = ("What they think of you", "Lo que piensan de ti"), ["regard.4"] = ("They would do almost anything for you", "Harían casi cualquier cosa por ti"), ["regard.3"] = ("They like you", "Les caes bien"), ["regard.2"] = ("They have no opinion of you", "No tienen opinión sobre ti"), ["regard.1"] = ("They do not trust you", "No se fían de ti"), ["regard.0"] = ("They cannot stand you", "No te soportan"),
        ["regard.tip"] = ("Bargains, gifts, pacts and votes make it better; wars and broken pacts make it worse. Friends give better prices.", "Los tratos, los regalos, los pactos y los votos la mejoran; las guerras y los pactos rotos la empeoran. Los amigos hacen mejores precios."),
        ["warn.deal"] = ("{0} offers you a bargain", "{0} te ofrece un trato"), ["warn.vote"] = ("The Moot votes: {0}", "La Asamblea vota: {0}"), ["warn.chair"] = ("You have the chair of the Moot", "Te toca presidir la Asamblea"),
        ["no.OfferBargain.NoFunds"] = ("Somebody does not have that much", "Alguien no tiene tanto"), ["no.OfferBargain.Busy"] = ("It is too soon for that", "Es pronto para eso"), ["no.OfferBargain.NotAllowed"] = ("That cannot be bargained for now", "Ahora no se puede negociar eso"), ["no.OfferBargain.OutOfReach"] = ("Your borders do not touch there", "Vuestras fronteras no se tocan ahí"),
        ["no.OfferBargain.Full"] = ("One of you has no room for another partner", "Uno de los dos no tiene sitio para otro socio"), ["no.OfferBargain.BadTarget"] = ("Put something on the scales", "Pon algo en la balanza"), ["no.war.long"] = ("The Moot has forbidden new wars", "La Asamblea ha prohibido las guerras nuevas"),

        ["moot"] = ("The Moot", "La Asamblea"), ["moot.text"] = ("The table of all empires. What it decides binds everybody, also those who voted against it.", "La mesa de todos los imperios. Lo que decide obliga a todos, también a quien votó en contra."), ["moot.unborn"] = ("The empires will meet for the first time in {0} years.", "Los imperios se reunirán por primera vez dentro de {0} años."),
        ["moot.closed"] = ("Too few empires are left. The hall is empty.", "Quedan muy pocos imperios. La sala está vacía."), ["moot.resting"] = ("It meets again in {0} days.", "Vuelve a reunirse dentro de {0} días."), ["moot.calling"] = ("{0} has the chair and {1} days to propose something.", "Preside {0}, que tiene {1} días para proponer algo."),
        ["moot.calling.me"] = ("You have the chair. In the next {0} days you can put one motion to the vote.", "Te toca presidir. Durante los próximos {0} días puedes someter una propuesta a votación."), ["moot.voting"] = ("{0} proposes: {1}", "{0} propone: {1}"), ["moot.days"] = ("{0} days left to vote", "Quedan {0} días para votar"),
        ["moot.for"] = ("For", "A favor"), ["moot.against"] = ("Against", "En contra"), ["moot.silent"] = ("Undecided", "Sin decidir"), ["moot.voices"] = ("{0} voices", "{0} votos"), ["moot.see"] = ("See the hall", "Ver la sala"), ["moot.open"] = ("Go to the Moot", "Ir a la Asamblea"), ["moot.laws"] = ("In force", "En vigor"), ["moot.nolaws"] = ("No law is in force.", "No hay ninguna ley en vigor."),
        ["moot.law"] = ("{0} · {1} years left", "{0} · quedan {1} años"), ["moot.yes"] = ("Vote for it", "Votar a favor"), ["moot.no"] = ("Vote against it", "Votar en contra"), ["moot.nothing"] = ("Stay out of it", "No votar"), ["moot.pledged"] = ("Your vote is promised.", "Tu voto está prometido."), ["moot.mine"] = ("It is your motion.", "Es tu propuesta."),
        ["moot.buy"] = ("You can bargain for the vote of any empire that has not promised it.", "Puedes negociar el voto de cualquier imperio que no lo haya prometido."), ["moot.forecast"] = ("As they think today: {0} for, {1} against", "Según lo que piensan hoy: {0} a favor, {1} en contra"), ["moot.move"] = ("Propose it", "Proponer"), ["moot.aim"] = ("Against {0}", "Contra {0}"),
        ["moot.each"] = ("The bigger an empire the more its vote counts, but never more than half of all the others together.", "Cuanto mayor es un imperio, más cuenta su voto, pero nunca más que la mitad de todos los demás juntos."), ["moot.opened"] = ("The empires know each other well enough to talk. From today they meet in {0}, in the middle of the galaxy, and what they decide binds everybody.", "Los imperios ya se conocen lo bastante para hablar. Desde hoy se reúnen en {0}, en el centro de la galaxia, y lo que decidan obliga a todos."),
        ["moot.passed"] = ("The Moot has said yes", "La Asamblea ha dicho que sí"), ["moot.failed"] = ("The Moot has said no", "La Asamblea ha dicho que no"), ["moot.skip"] = ("Propose nothing", "No proponer nada"),
        ["no.Propose.Busy"] = ("It is in force, or it was talked about not long ago", "Está en vigor o se habló de ello hace poco"), ["no.Propose.Full"] = ("There are already {0} laws in force", "Ya hay {0} leyes en vigor"), ["no.Propose.NotAllowed"] = ("Only while the duskwings fly", "Solo mientras vuelan las alanoches"), ["no.Vote"] = ("Your vote is promised", "Tu voto está prometido"),
        ["motion.OpenRoads"] = ("Open roads", "Caminos abiertos"), ["motion.OpenRoads.text"] = ("In peace every border is open, and partners trade {0} % more.", "En paz, todas las fronteras están abiertas y los socios comercian un {0} % más."),
        ["motion.SharedArchives"] = ("Shared archives", "Archivos comunes"), ["motion.SharedArchives.text"] = ("What another empire already knows costs {0} % less to learn.", "Aprender lo que otro imperio ya sabe cuesta un {0} % menos."),
        ["motion.CommonChest"] = ("The common chest", "El cofre común"), ["motion.CommonChest.text"] = ("Each month {0} % of all stores of power and ore is shared out in equal parts.", "Cada mes, el {0} % de todas las reservas de energía y mineral se reparte a partes iguales."),
        ["motion.DearShips"] = ("Dear warships", "Naves caras"), ["motion.DearShips.text"] = ("Every warship costs {0} % more.", "Cada nave de guerra cuesta un {0} % más."),
        ["motion.LongTruce"] = ("The long truce", "La tregua larga"), ["motion.LongTruce.text"] = ("Nobody can begin a war. Those that are being fought go on.", "Nadie puede empezar una guerra. Las que ya hay continúan."),
        ["motion.Sanction"] = ("Sanction", "Sanción"), ["motion.Sanction.of"] = ("Sanction on {0}", "Sanción a {0}"), ["motion.Sanction.text"] = ("One empire earns {0} % less power and ore, and nobody trades with it.", "Un imperio gana un {0} % menos de energía y mineral, y nadie comercia con él."),
        ["motion.SlowGate"] = ("Watched Thresholds", "Umbrales vigilados"), ["motion.SlowGate.text"] = ("Every stage of a Threshold costs {0} % more ore and insight.", "Cada etapa de un Umbral cuesta un {0} % más de mineral y saber."),
        ["motion.CommonShield"] = ("The common shield", "El escudo común"), ["motion.CommonShield.text"] = ("Every fleet hits the duskwings {0} % harder.", "Todas las flotas golpean a las alanoches un {0} % más fuerte."),
        ["ev.BargainStruck"] = ("You and {0} strike a bargain: {1} for {2}", "Tú y {0} cerráis un trato: {1} por {2}"), ["ev.SystemCeded"] = ("{0} hands {1} over to {3}", "{0} cede {1} a {3}"), ["ev.MootOpened"] = ("The empires meet in the Moot for the first time", "Los imperios se reúnen por primera vez en la Asamblea"), ["ev.MootClosed"] = ("The Moot closes its doors", "La Asamblea cierra sus puertas"),
        ["ev.MotionMoved"] = ("{0} proposes to the Moot: {1}", "{0} propone a la Asamblea: {1}"), ["ev.MotionPassed"] = ("The Moot decides: {1}", "La Asamblea lo aprueba: {1}"), ["ev.MotionFailed"] = ("The Moot refuses: {1}", "La Asamblea lo rechaza: {1}"), ["ev.LawEnded"] = ("No longer in force: {1}", "Deja de estar en vigor: {1}"), ["ev.ChairTaken"] = ("You have the chair of the Moot", "Te toca presidir la Asamblea"),
        ["kind.ware.Lesson"] = ("Lesson", "Lección"), ["kind.ware.System"] = ("System", "Sistema"), ["kind.ware.Truce"] = ("Truce", "Tregua"), ["kind.ware.Pact"] = ("Pact", "Pacto"), ["kind.ware.Peace"] = ("Peace", "Paz"), ["kind.ware.War"] = ("War", "Guerra"), ["kind.ware.Vote"] = ("Vote", "Voto"),
        ["deal.advice.yes"] = ("Your people think it is a good bargain.", "Tu gente cree que es un buen trato."), ["deal.advice.even"] = ("Your people think it is about even.", "Tu gente cree que está casi igualado."), ["deal.advice.no"] = ("Your people think you would lose by it.", "Tu gente cree que saldrías perdiendo."),
        ["moot.at"] = ("The Moot, in {0}", "La Asamblea, en {0}"), ["moot.leans.for"] = ("Thinks of yes", "Piensa en el sí"), ["moot.leans.against"] = ("Thinks of no", "Piensa en el no"), ["moot.chair"] = ("Has the chair", "Preside"), ["moot.ask"] = ("Bargain for its vote", "Negociar su voto"),
        ["guide.vote"] = ("Say what you think", "Di lo que piensas"), ["guide.vote.text"] = ("The Moot votes on this: {0}. It will bind you too. Vote, or stay out of it.", "La Asamblea vota esto: {0}. También te obligará a ti. Vota o quédate al margen."),
    };

    /// <summary>What lies on one side of the scales, in words.</summary>
    public static string Name(Snapshot v, Side s) => s.Ware switch
    {
        Ware.Power or Ware.Ore or Ware.Food => Texts.Get("ware.stock", Texts.Short(s.N), Texts.Get("effect." + s.Res)),
        Ware.Lesson => Texts.Get("ware.Lesson", Texts.Get("tech." + TechIds[s.N])), Ware.System => Texts.Get("ware.System", Texts.SystemName(v.Seed, s.N)), Ware.War => Texts.Get("ware.War", Texts.Empire(v, s.N)),
        Ware.Truce => Texts.Get("ware.Truce", Truce / SimHost.Year), Ware.Vote => Texts.Get("ware.Vote." + s.N), _ => Texts.Get("ware." + s.Ware),
    };
    public static string Tip(Side s) => s.IsStock ? Texts.Get("ware.tip.stock") : s.Ware == Ware.Lesson ? Texts.Get("ware.tip.Lesson", Lesson / SimHost.Year) : Texts.Get("ware.tip." + s.Ware);

    public static string Motion(Snapshot v, int motion, int target) => target >= 0 ? Texts.Get("motion.Sanction.of", Texts.Empire(v, target)) : Texts.Get("motion." + (Motion)motion);
    public static string About(Content c, int motion) { int n = c.Motions[motion].Amount; return Texts.Get($"motion.{(Motion)motion}.text", motion == (int)Sim.Motion.CommonChest ? n % 10 == 0 ? $"{n / 10}" : Texts.Fine(n * 100) : n); }
    /// <summary>0 for hate, 2 for no opinion, 4 for love.</summary>
    public static int Mood(int regard) => regard <= -45 ? 0 : regard <= -12 ? 1 : regard < 12 ? 2 : regard < 45 ? 3 : 4;

    /// <summary>What the scales say.</summary>
    public static string Verdict(TableView t) => t.Give.Ware == Ware.Nothing && t.Ask.Ware == Ware.Nothing ? "deal.choose" : t.Ask.Ware == Ware.Nothing ? "deal.gift" : t.Weigh >= 140 ? "deal.love" : t.Weigh >= 100 ? "deal.yes" : t.Weigh >= 75 ? "deal.near" : t.Weigh > 0 ? "deal.no" : t.Give.Ware == Ware.Nothing ? "deal.no" : "deal.never";

    public static string? News(Snapshot v, WorldEvent e)
    {
        switch (e.Kind)
        {
            case EventKind.MotionMoved or EventKind.MotionPassed or EventKind.MotionFailed or EventKind.LawEnded: return Texts.Get("ev." + e.Kind, e.Empire < 0 ? "" : Texts.Empire(v, e.Empire), Motion(v, e.A, e.B));
            case EventKind.MootOpened or EventKind.MootClosed or EventKind.ChairTaken: return Texts.Get("ev." + e.Kind);
            case EventKind.BargainStruck:
                bool mine = e.Empire == v.Human; int other = mine ? e.A : e.Empire; var b = v.Deals.FirstOrDefault(b => b.Day == e.Day && b.From == e.Empire && b.To == e.A); if (b.Day == 0) return null;
                return Texts.Get("ev.BargainStruck", Texts.Empire(v, other), Name(v, mine ? b.Give : b.Ask), Name(v, mine ? b.Ask : b.Give));
            default: return null;
        }
    }

    private static readonly string[] TechIds = [.. SimHost.LoadContent().Techs.Select(t => t.Id)];
    private static readonly int Truce = SimHost.LoadContent().Rules.TruceDays, Lesson = SimHost.LoadContent().Rules.LessonDays;
}
