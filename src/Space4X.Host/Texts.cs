using Space4X.Sim;

namespace Space4X.Host;

/// <summary>Every text on the screen, in English and Spanish.</summary>
public static class Texts
{
    public static readonly string[] Languages = ["en", "es"];
    public static string Language { get; set; } = "en";

    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["pause"] = ("Pause", "Pausa"), ["speed.1"] = ("Slow", "Lenta"), ["speed.2"] = ("Normal", "Normal"), ["speed.3"] = ("Fast", "Rápida"), ["speed.4"] = ("Maximum", "Máxima"), 
        ["new"] = ("New galaxy", "Nueva galaxia"), ["save"] = ("Save", "Guardar"), ["load"] = ("Load", "Cargar"), ["language"] = ("Español", "English"),
        ["date"] = ("Year {0}, month {1}, day {2}", "Año {0}, mes {1}, día {2}"), ["seed"] = ("Galaxy {0}", "Galaxia {0}"),
        ["empires"] = ("Empires", "Imperios"), ["news"] = ("News", "Noticias"), ["system"] = ("System", "Sistema"),
        ["col.empire"] = ("Empire", "Imperio"), ["col.systems"] = ("Systems", "Sistemas"), ["col.pop"] = ("People", "Población"), ["col.navy"] = ("Navy", "Flota"), ["col.tech"] = ("Tech", "Técnica"),
        ["empire.0"] = ("Sedari Concord", "Concordia Sedari"), ["empire.1"] = ("Okhul Combine", "Consorcio Okhul"), ["empire.2"] = ("Velim Reach", "Dominio Velim"), ["empire.3"] = ("Tarrow League", "Liga Tarrow"),
        ["fallen"] = ("fallen", "caído"), ["free"] = ("Unclaimed", "Sin dueño"), ["owner"] = ("Owner: {0}", "Dueño: {0}"), ["siege"] = ("Under siege by {0}: {1} %", "Asediado por {0}: {1} %"),
        ["galaxy"] = ("Galaxy", "Galaxia"), ["enter"] = ("Go in", "Entrar"), ["enter.tip"] = ("Or click the system twice", "O pulsa dos veces el sistema"), ["look"] = ("Click to go near", "Pulsa para acercarte"),
        ["m.housing"] = ("People", "Habitantes"), ["m.stability"] = ("Stability", "Estabilidad"), ["m.autonomists"] = ("Autonomists", "Autonomistas"), ["m.sites"] = ("Sites in use", "Solares ocupados"), ["m.supply"] = ("Supplies", "Suministros"), ["m.days"] = ("{0} days", "{0} días"), ["m.of"] = ("{0} of {1}", "{0} de {1}"), ["m.domination"] = ("Your part of the galaxy", "Tu parte de la galaxia"), ["idle"] = ("{0} people without work", "{0} habitantes sin trabajo"),
        ["kind.Ocean"] = ("Ocean world", "Mundo oceánico"), ["kind.Jungle"] = ("Jungle world", "Mundo selvático"), ["kind.Desert"] = ("Desert world", "Mundo desértico"), ["kind.Ice"] = ("Frozen world", "Mundo helado"), ["kind.Barren"] = ("Bare rock", "Roca desnuda"), ["kind.Lava"] = ("World of lava", "Mundo de lava"), ["kind.Toxic"] = ("Toxic world", "Mundo tóxico"), ["kind.Gas"] = ("Gas giant", "Gigante gaseoso"), ["kind.ColdGas"] = ("Cold gas giant", "Gigante gaseoso frío"),
        ["world"] = ("{0} · size {1} · {2} % habitable", "{0} · tamaño {1} · habitable al {2} %"),
        ["hint"] = ("Click a system to see it, and twice to go in. Drag to move, wheel to zoom, middle button to turn.", "Pulsa un sistema para verlo, y dos veces para entrar. Arrastra para moverte, usa la rueda para acercarte y el botón central para girar."),
        ["fleet"] = ("{0}: {1} needles, {2} arcs, {3} aegis. Supplies for {4} days", "{0}: {1} agujas, {2} arcos, {3} égidas. Suministros para {4} días"),
        ["ev.Claimed"] = ("{0} claims {1}", "{0} reclama {1}"), ["ev.Colonized"] = ("{0} founds a colony", "{0} funda una colonia"), ["ev.WarDeclared"] = ("{0} declares war on {2}", "{0} declara la guerra a {2}"),
        ["ev.PeaceSigned"] = ("{0} and {2} sign peace", "{0} y {2} firman la paz"), ["ev.SystemTaken"] = ("{0} takes {1} from {3}", "{0} arrebata {1} a {3}"), ["ev.EmpireFell"] = ("{0} has fallen", "Cae {0}"), ["ev.Victory"] = ("{0} dominates the galaxy", "{0} domina la galaxia"),
        ["ev.PactSigned"] = ("{0} and {2} sign a pact", "{0} y {2} firman un pacto"), ["ev.PactEnded"] = ("{0} leaves its pact with {2}", "{0} deja su pacto con {2}"), ["ev.Joined"] = ("{0} goes to war with {2} to defend {3}", "{0} entra en guerra con {2} para defender a {3}"), ["ev.PactOffered"] = ("{0} offers you a pact", "{0} te ofrece un pacto"),
        ["wars"] = ("At war with {0}", "En guerra con {0}"),
        // Resources, facilities, ships, technologies
        ["res.0"] = ("Power", "Energía"), ["res.1"] = ("Ore", "Mineral"), ["res.2"] = ("Food", "Comida"), ["res.3"] = ("Insight", "Saber"),
        ["res.tip.0"] = ("Pays for facilities, systems and ships. At zero, output falls and crews leave.", "Paga instalaciones, sistemas y naves. A cero, baja la producción y se van tripulaciones."),
        ["res.tip.1"] = ("Builds everything: facilities, ships, claims and colonies.", "Sirve para construirlo todo: instalaciones, naves, reclamaciones y colonias."),
        ["res.tip.2"] = ("Feeds your people. At zero, they stop growing and begin to die.", "Alimenta a tu gente. A cero, deja de crecer y empieza a morir."),
        ["res.tip.3"] = ("Goes into the technology you are researching.", "Se invierte en la tecnología que investigas."), ["res.store"] = ("Room for {0}", "Caben {0}"),
        ["fac.farm"] = ("Farm", "Granja"), ["fac.mine"] = ("Mine", "Mina"), ["fac.reactor"] = ("Reactor", "Reactor"), ["fac.institute"] = ("Institute", "Instituto"),
        ["ship.needle"] = ("Needle", "Aguja"), ["ship.arc"] = ("Arc", "Arco"), ["ship.aegis"] = ("Aegis", "Égida"),
        ["ship.tip"] = ("Attack {0}, hull {1}, size {2}, speed {3}. Strong against: {4}", "Ataque {0}, casco {1}, tamaño {2}, velocidad {3}. Fuerte contra: {4}"),
        ["cost"] = ("Costs {0} ore and {1} days", "Cuesta {0} de mineral y {1} días"),
        ["tech.closed_ecology"] = ("Closed ecology", "Ecología cerrada"), ["tech.deep_boring"] = ("Deep boring", "Perforación profunda"), ["tech.plasma_loops"] = ("Plasma loops", "Bucles de plasma"), ["tech.shared_archives"] = ("Shared archives", "Archivos comunes"),
        ["tech.gene_clinics"] = ("Gene clinics", "Clínicas genéticas"), ["tech.arcology_shells"] = ("Arcology shells", "Arcologías"), ["tech.swarm_foundries"] = ("Swarm foundries", "Fundiciones de enjambre"), ["tech.focused_optics"] = ("Focused optics", "Óptica concentrada"),
        ["tech.layered_hulls"] = ("Layered hulls", "Cascos en capas"), ["tech.relay_depots"] = ("Relay depots", "Depósitos de relevo"), ["tech.civic_charters"] = ("Civic charters", "Cartas cívicas"), ["tech.drift_drives"] = ("Drift drives", "Motores de deriva"),
        ["effect.Power"] = ("power", "energía"), ["effect.Ore"] = ("ore", "mineral"), ["effect.Food"] = ("food", "comida"), ["effect.Insight"] = ("insight", "saber"), ["effect.Growth"] = ("growth", "crecimiento"), ["effect.Housing"] = ("housing", "vivienda"),
        ["effect.Build"] = ("building speed", "velocidad de construcción"), ["effect.Attack"] = ("attack", "ataque"), ["effect.Hull"] = ("hull", "casco"), ["effect.Supply"] = ("fleet supply", "suministro de flotas"), ["effect.Stability"] = ("stability", "estabilidad"), ["effect.Speed"] = ("fleet speed", "velocidad de flotas"),
        // Tabs and warnings
        ["tab.System"] = ("System", "Sistema"), ["tab.Colonies"] = ("Colonies", "Colonias"), ["tab.Fleets"] = ("Fleets", "Flotas"), ["tab.Research"] = ("Research", "Investigación"), ["tab.Empires"] = ("Empires", "Imperios"),
        ["tab.Advisors"] = ("Advisors", "Asesores"), ["tab.News"] = ("News", "Noticias"), ["tab.Help"] = ("Help", "Ayuda"),
        ["warn.research"] = ("Nothing is being researched", "No investigas nada"), ["warn.power"] = ("Power is running out", "Se acaba la energía"), ["warn.food"] = ("Food is running out", "Se acaba la comida"),
        ["warn.full"] = ("The ore store is full", "El almacén de mineral está lleno"), ["warn.siege"] = ("{0} is under siege", "{0} está bajo asedio"), ["warn.pact"] = ("{0} offers a pact", "{0} ofrece un pacto"), ["warn.peace"] = ("{0} offers peace", "{0} ofrece la paz"),
        // System page
        ["unknown"] = ("Nobody of yours has surveyed this system.", "Aún no has explorado este sistema."), ["do.survey"] = ("Survey ({0} days)", "Explorar ({0} días)"), ["do.claim"] = ("Claim ({0} ore, {1} days)", "Reclamar ({0} de mineral, {1} días)"),
        ["do.colonize"] = ("Found a colony ({0} ore, {1} days)", "Fundar colonia ({0} de mineral, {1} días)"), ["proj.Survey"] = ("Surveying: {0} days left", "Explorando: quedan {0} días"), ["proj.Claim"] = ("Claiming: {0} days left", "Reclamando: quedan {0} días"), ["proj.Colonize"] = ("Settlers on their way: {0} days left", "Colonos en camino: quedan {0} días"),
        ["noplanets"] = ("There are no worlds here.", "Aquí no hay mundos."), ["planet"] = ("World {0}: size {1}, {2} % habitable", "Mundo {0}: tamaño {1}, habitable al {2} %"), ["rich"] = ("Richness: power {0} %, ore {1} %, food {2} %, insight {3} %", "Riqueza: energía {0} %, mineral {1} %, comida {2} %, saber {3} %"),
        ["hostile"] = ("Too hostile to live on.", "Demasiado hostil para vivir."), ["people"] = ("{0} people, room for {1}, {2} without work", "{0} habitantes, caben {1}, {2} sin trabajo"), ["mood"] = ("Stability {0} %, autonomists {1} %", "Estabilidad {0} %, autonomistas {1} %"),
        ["facilities"] = ("Farms {0}, mines {1}, reactors {2}, institutes {3} ({4} free sites)", "Granjas {0}, minas {1}, reactores {2}, institutos {3} ({4} solares libres)"), ["output"] = ("Makes each month: power {0}, ore {1}, food {2}, insight {3}", "Produce al mes: energía {0}, mineral {1}, comida {2}, saber {3}"),
        ["queue"] = ("Building: {0}", "En obras: {0}"), ["days"] = ("{0} ({1} days)", "{0} ({1} días)"), ["governor"] = ("Governor", "Gobernador"), ["budget"] = ("Ore per month", "Mineral al mes"), ["locked"] = ("Your advisor decides this. Take it back in Advisors.", "Lo decide tu asesor. Puedes recuperarlo en Asesores."),
        ["build"] = ("Build", "Construir"), ["ships"] = ("Ships", "Naves"), ["governed"] = ("The governor decides what to build.", "El gobernador decide qué construir."),
        ["policy.0"] = ("Yourself", "Tú"), ["policy.1"] = ("Growth", "Crecimiento"), ["policy.2"] = ("Industry", "Industria"), ["policy.3"] = ("Science", "Ciencia"),
        ["reason.0"] = ("No review yet", "Aún sin revisión"), ["reason.1"] = ("Built what the empire lacked", "Ha construido lo que faltaba al imperio"), ["reason.2"] = ("Built by priority", "Ha construido según su prioridad"),
        ["reason.3"] = ("Waiting for more workers", "Espera más trabajadores"), ["reason.4"] = ("Saving for the next building", "Ahorra para el próximo edificio"), ["reason.5"] = ("No room left", "No queda sitio"), ["reason.6"] = ("Building", "En obras"),
        // Colonies, fleets, research, empires, advisors
        ["col.colony"] = ("Colony", "Colonia"), ["col.mood"] = ("Stability", "Estabilidad"), ["col.governor"] = ("Governor", "Gobernador"), ["all"] = ("The same governor for all, now and later", "El mismo gobernador para todas, ahora y después"), ["sort"] = ("Click a heading to sort and a row to open it.", "Pulsa un título para ordenar y una fila para abrirla."),
        ["order.ships"] = ("Order ships in your best yards", "Encargar naves en tus mejores astilleros"), ["nofleets"] = ("You have no fleets.", "No tienes flotas."), ["fleethint"] = ("Choose fleets here or on the map and right-click a system to send them.", "Elige flotas aquí o en el mapa y pulsa un sistema con el botón derecho para enviarlas."),
        ["select"] = ("Choose", "Elegir"), ["select.all"] = ("Choose all", "Elegir todas"), ["select.none"] = ("Choose none", "No elegir ninguna"), ["merge"] = ("Join those together", "Unir las que coinciden"), ["split"] = ("Split in half", "Dividir por la mitad"),
        ["fleet.at"] = ("At {0}", "En {0}"), ["fleet.to"] = ("On its way to {0}", "De camino a {0}"), ["fleet.line"] = ("Size {0}: {1} needles, {2} arcs, {3} aegis", "Tamaño {0}: {1} agujas, {2} arcos, {3} égidas"),
        ["width"] = ("Only a size of {0} can fire at once. A system feeds a size of {1} beyond your border and {2} at a colony.", "Solo un tamaño de {0} puede disparar a la vez. Un sistema alimenta un tamaño de {1} al otro lado de tu frontera y {2} en una colonia."),
        ["researching"] = ("Researching {0}: {1} of {2}", "Investigando {0}: {1} de {2}"), ["insight"] = ("{0} insight a month", "{0} de saber al mes"), ["level"] = ("Level {0} of {1}", "Nivel {0} de {1}"), ["tech.line"] = ("{0}. Each level: +{1} % {2}", "{0}. Cada nivel: +{1} % de {2}"), ["research"] = ("Research ({0})", "Investigar ({0})"), ["done"] = ("Complete", "Completa"), ["needs"] = ("Needs {0}", "Requiere {0}"),
        ["goal"] = ("You hold {0} % of the galaxy. With {1} % you win.", "Tienes el {0} % de la galaxia. Con el {1} % ganas."), ["you"] = ("you", "tú"), ["rel.war"] = ("At war for {0} months", "En guerra desde hace {0} meses"), ["rel.peace"] = ("At peace", "En paz"), ["rel.truce"] = ("Truce for {0} more months", "Tregua durante {0} meses más"),
        ["war"] = ("Declare war", "Declarar la guerra"), ["war.sure"] = ("Yes, go to war", "Sí, ir a la guerra"), ["peace"] = ("Offer peace", "Ofrecer la paz"), ["peace.accept"] = ("Accept peace", "Aceptar la paz"), ["show"] = ("Show capital", "Ver capital"),
        // Pacts
        ["pact"] = ("Offer a pact", "Ofrecer un pacto"), ["pact.accept"] = ("Accept the pact", "Aceptar el pacto"), ["pact.undo"] = ("Take the offer back", "Retirar la oferta"), ["pact.leave"] = ("Leave the pact", "Dejar el pacto"), ["pact.leave.sure"] = ("Yes, leave the pact", "Sí, dejar el pacto"),
        ["pact.tip"] = ("Partners trade, open their borders to each other and defend each other: whoever attacks one is at war with both. You can have {0} partners.", "Los socios comercian, se abren las fronteras y se defienden: quien ataca a uno está en guerra con los dos. Puedes tener {0} socios."),
        ["pact.sent"] = ("Pact offered. They accept while they fear somebody stronger than you.", "Pacto ofrecido. Aceptarán mientras teman a alguien más fuerte que tú."), ["pact.asks"] = ("They offer you a pact.", "Te ofrecen un pacto."), ["rel.pact"] = ("Partners for {0} years", "Socios desde hace {0} años"), ["rel.pact.new"] = ("Partners since this year", "Socios desde este año"),
        ["m.trust"] = ("Trust", "Confianza"), ["pact.trade"] = ("Trade brings each of you +{0} power, +{0} ore and +{0} insight a month. It grows with trust and with your colonies.", "El comercio os da a cada uno +{0} de energía, +{0} de mineral y +{0} de saber al mes. Crece con la confianza y con vuestras colonias."),
        ["pact.cut"] = ("War or a siege has cut the way of your freighters: no trade.", "Una guerra o un asedio corta el paso a vuestros cargueros: no hay comercio."), ["pacts.also"] = ("Also partner of {0}", "También es socio de {0}"), ["pacts"] = ("Partner of {0}", "Socio de {0}"), ["war.defended"] = ("{0} would defend them.", "{0} saldría en su defensa."),
        ["war.limits"] = ("The war ends when you take {0} more systems, or lose {1} more.", "La guerra termina cuando tomes {0} sistemas más, o pierdas otros {1}."), ["war.helping"] = ("You are defending {0}. When they make peace, so do you.", "Defiendes a {0}. Cuando firme la paz, tú también."),
        ["al.PactOffered"] = ("{0} offers you a pact: trade, open borders and defending each other.", "{0} te ofrece un pacto: comercio, fronteras abiertas y defensa mutua."), ["al.PactEnded"] = ("{0} has left your pact. There is a truce of {1} years between you.", "{0} ha dejado vuestro pacto. Hay una tregua de {1} años entre vosotros."),
        ["al.Joined.me"] = ("{0} has attacked your partner {1}. You are at war with {0} as well.", "{0} ha atacado a tu socio {1}. Tú también estás en guerra con {0}."), ["al.Joined.them"] = ("{0} defends {1} and is now at war with you.", "{0} defiende a {1} y ahora está en guerra contigo."), ["not.now"] = ("Not now", "Ahora no"),
        ["no.pact"] = ("Pacts begin in year {0}, and only between empires at peace", "Los pactos empiezan el año {0}, y solo entre imperios en paz"), ["no.pact.full"] = ("You already have {0} partners", "Ya tienes {0} socios"),
        ["advisors"] = ("Hand over whatever you do not want to run yourself. Advisors use the same rules as you.", "Delega lo que no quieras llevar tú. Los asesores siguen las mismas reglas que tú."), ["autopause"] = ("Pause at important moments", "Pausar en los momentos importantes"),
        ["duty.Survey"] = ("Exploration: survey new systems and study signals", "Exploración: explorar sistemas nuevos y estudiar señales"), ["duty.Research"] = ("Science: choose the next technology and build the Threshold", "Ciencia: elegir la próxima tecnología y levantar el Umbral"), ["duty.Expand"] = ("Expansion: claim systems and found colonies", "Expansión: reclamar sistemas y fundar colonias"),
        ["duty.Colonies"] = ("Colonies: appoint governors and set budgets", "Colonias: nombrar gobernadores y fijar presupuestos"), ["duty.Shipyards"] = ("Shipyards: order ships", "Astilleros: encargar naves"), ["duty.Diplomacy"] = ("Diplomacy: war, peace and pacts", "Diplomacia: guerra, paz y pactos"), ["duty.Fleets"] = ("Navy: command the fleets", "Marina: dirigir las flotas"),
        ["duty.Finds"] = ("Finds: decide what to do with each one", "Hallazgos: decidir qué hacer con cada uno"), ["won"] = ("The galaxy has a ruler. You can play on for as long as you like.", "La galaxia ya tiene quien la domine. Puedes seguir jugando cuanto quieras."),
        // Finds
        ["signal"] = ("Unknown signal", "Señal desconocida"), ["signal.text"] = ("Something here is calling. An explorer can find out what it is. It will fade in {0} days.", "Algo llama desde aquí. Una nave exploradora puede averiguar qué es. Se apagará en {0} días."), ["do.study"] = ("Send an explorer ({0} days)", "Enviar una exploradora ({0} días)"), ["proj.Study"] = ("Studying the signal: {0} days", "Estudiando la señal: {0} días"),
        ["find.look"] = ("Go and see it", "Ir a verlo"), ["find.at"] = ("Found at {0} · {1} days to decide", "Hallado en {0} · {1} días para decidir"), ["find.cost"] = ("Costs {0} ore.", "Cuesta {0} de mineral."), ["find.odds"] = ("{0} %: {1}. If it goes wrong: {2}.", "{0} %: {1}. Si sale mal: {2}."), ["find.decide"] = ("Decide", "Decidir"),
        ["find.later"] = ("Decide later", "Decidir más tarde"), ["find.later.tip"] = ("The game asks again 30 days before the time is over. Then the last answer is taken.", "El juego vuelve a preguntar 30 días antes de que acabe el plazo. Después se toma la última respuesta."), ["warn.find"] = ("Decide: {0}", "Decide: {0}"), ["warn.signal"] = ("Signal at {0}", "Señal en {0}"), ["boons"] = ("From your finds", "Gracias a tus hallazgos"),
        ["out.gain"] = ("{0} {1}", "{0} de {1}"), ["out.for"] = ("{0} % {1} for {2} years", "{0} % de {1} durante {2} años"), ["out.ever"] = ("{0} % {1} for ever", "{0} % de {1} para siempre"), ["out.habitable"] = ("{0} % habitability here", "{0} % de habitabilidad aquí"), ["out.ships"] = ("{0} ships ({1}) at your capital", "{0} naves ({1}) en tu capital"),
        ["out.reveal"] = ("{0} systems added to your charts", "{0} sistemas más en tus cartas"), ["out.people"] = ("{0} people join your capital", "{0} habitantes se unen a tu capital"), ["out.unrest"] = ("{0} % of your capital turns autonomist", "el {0} % de tu capital se vuelve autonomista"), ["out.next"] = ("a trail to follow", "una pista que seguir"),
        ["ev.Signal"] = ("A signal comes from {1}", "Llega una señal de {1}"), ["ev.Found"] = ("Found at {1}: {2}", "Hallazgo en {1}: {2}"), ["ev.Decided"] = ("{2}: {3}", "{2}: {3}"),
        ["nonews"] = ("Nothing to tell yet.", "Aún no hay nada que contar."), ["ev.TechDone"] = ("New level of {1}", "Nuevo nivel de {1}"),
        ["help"] = ("1. Choose a technology in Research.\n2. Click a system next to yours: survey it and then claim it. A surveyed world that is at least {0} % habitable can become a colony. Explorers also find things and signals: decide what to do with each one.\n3. In your capital, build facilities or appoint a governor with a budget.\n4. Each system and ship costs power every month: build reactors before you grow.\n5. Order ships before your neighbours are stronger than you: they notice. Look for partners in Empires: they trade with you and defend you.\n6. In a war, right-click an enemy system next to your border. Several fleets of size {1} do more than one large one.\n7. Late in the game, the Threshold in Research is another way to win: everybody sees it, so defend its star.\n8. Hand over in Advisors whatever you do not enjoy.\n\nTwo clicks or the wheel take you into a system, and Esc takes you out.\nSpace: pause. 1 to 4: speed. C: your capital. Esc: menu.",
            "1. Elige una tecnología en Investigación.\n2. Pulsa un sistema vecino al tuyo: explóralo y después reclámalo. Un mundo explorado y habitable al {0} % como mínimo puede ser una colonia. Las exploradoras también encuentran cosas y señales: decide qué hacer con cada una.\n3. En tu capital, construye instalaciones o nombra un gobernador con presupuesto.\n4. Cada sistema y cada nave cuestan energía todos los meses: construye reactores antes de crecer.\n5. Encarga naves antes de que tus vecinos sean más fuertes que tú: se dan cuenta. Busca socios en Imperios: comercian contigo y te defienden.\n6. En una guerra, pulsa con el botón derecho un sistema enemigo junto a tu frontera. Varias flotas de tamaño {1} hacen más que una enorme.\n7. Al final de la partida, el Umbral, en Investigación, es otra forma de ganar: todos lo ven, así que defiende su estrella.\n8. Delega en Asesores lo que no te divierta.\n\nCon dos clics o con la rueda entras en un sistema, y con Esc sales.\nEspacio: pausa. 1 a 4: velocidad. C: tu capital. Esc: menú."),
        // Menu
        ["title"] = ("Space4X", "Space4X"), ["menu"] = ("Menu", "Menú"), ["choose"] = ("Choose your empire", "Elige tu imperio"), ["size"] = ("Systems", "Sistemas"), ["rivals"] = ("Rivals", "Rivales"), ["seed.label"] = ("Galaxy number", "Número de galaxia"), ["start"] = ("Start", "Empezar"), ["watch"] = ("Watch the bots", "Ver a los bots"),
        ["continue"] = ("Continue", "Continuar"), ["back"] = ("Back to the game", "Volver a la partida"), ["quit"] = ("Quit", "Salir"), ["autosaved"] = ("Your game is saved by itself. A new game replaces it.", "Tu partida se guarda sola. Una partida nueva la sustituye."),
        ["traits"] = ("Growth {0}, food {1}, ore {2}, power {3}, insight {4}", "Crecimiento {0}, comida {1}, mineral {2}, energía {3}, saber {4}"),
        // The Threshold
        ["work"] = ("The Threshold", "El Umbral"), ["work.label"] = ("Threshold {0}/{1}", "Umbral {0}/{1}"), ["work.text"] = ("A ring around a star that opens a way out of the galaxy. Whoever completes it wins.", "Un anillo alrededor de una estrella que abre una salida de la galaxia. Quien lo termina gana."),
        ["work.need"] = ("It needs {0} technology levels. You have {1}.", "Necesita {0} niveles de tecnología. Tienes {1}."), ["work.levels"] = ("Technology levels", "Niveles de tecnología"), ["work.stage"] = ("Stage {0} of {1}", "Etapa {0} de {1}"), ["work.done"] = ("The way is open", "El camino está abierto"),
        ["work.begin"] = ("Begin the Threshold ({0} ore)", "Empezar el Umbral ({0} de mineral)"), ["work.begin.tip"] = ("It rises in {0}. If you lose that system, you lose the work.", "Se levanta en {0}. Si pierdes ese sistema, pierdes la obra."), ["work.raise"] = ("Pay stage {0} ({1} ore)", "Pagar la etapa {0} ({1} de mineral)"),
        ["work.on"] = ("Give it your insight", "Dedicarle tu saber"), ["work.off"] = ("Nobody works on it: your insight goes elsewhere.", "Nadie trabaja en él: tu saber va a otra parte."), ["work.unpaid"] = ("The next stage waits for {0} ore.", "La próxima etapa espera {0} de mineral."), ["work.fire"] = ("Nobody works under fire.", "Nadie trabaja bajo el fuego."),
        ["work.pace"] = ("{0} insight each stage. Your partners make it {1} % faster.", "{0} de saber por etapa. Tus socios lo aceleran un {1} %."), ["work.cost"] = ("{0} insight each stage.", "{0} de saber por etapa."), ["work.theirs"] = ("Builds the Threshold in {0}: {1} of {2} stages.", "Levanta el Umbral en {0}: {1} de {2} etapas."),
        ["work.close"] = ("When it is complete, {0} wins. Take {1} to stop it.", "Cuando lo termine, {0} gana. Toma {1} para impedirlo."), ["work.see"] = ("See it", "Verlo"), ["warn.work"] = ("The Threshold waits", "El Umbral espera"), ["warn.close"] = ("{0} is about to win", "{0} está a punto de ganar"),
        ["ev.WorkBegun"] = ("{0} begins the Threshold in {1}", "{0} empieza el Umbral en {1}"), ["ev.WorkStage"] = ("{0} completes stage {4} of the Threshold in {1}", "{0} completa la etapa {4} del Umbral en {1}"), ["ev.WorkLost"] = ("{0} loses the Threshold in {1}", "{0} pierde el Umbral en {1}"),
        ["ev.Victory.1"] = ("{0} opens the Threshold and leaves the galaxy behind", "{0} abre el Umbral y deja atrás la galaxia"), ["al.win.1"] = ("The Threshold is open: your people go where nobody has been. You have won!", "El Umbral está abierto: tu gente va adonde nadie ha estado. ¡Has ganado!"),
        ["al.lose.1"] = ("{0} has opened the Threshold. You have lost, but you can play on.", "{0} ha abierto el Umbral. Has perdido, pero puedes seguir jugando."), ["al.WorkStage"] = ("{0} has {2} of the {3} stages of its Threshold in {1}. When it is complete, {0} wins. Take that system to stop it.", "{0} tiene {2} de las {3} etapas de su Umbral en {1}. Cuando lo termine, {0} gana. Toma ese sistema para impedirlo."),
        ["al.WorkLost"] = ("You have lost {1}, and the Threshold with it.", "Has perdido {1} y, con él, el Umbral."), ["no.work"] = ("You need {0} technology levels first", "Necesitas antes {0} niveles de tecnología"), ["no.work.place"] = ("It needs a system with a colony", "Necesita un sistema con una colonia"),
        ["ways"] = ("Two ways to win", "Dos formas de ganar"),

        // Refusals and alerts
        ["no.BadTarget"] = ("That is not possible there", "Eso no es posible ahí"), ["no.NotYours"] = ("That is not yours", "Eso no es tuyo"), ["no.NoFunds"] = ("Not enough ore", "Falta mineral"), ["no.Busy"] = ("Already busy with that; wait until it ends", "Ya hay algo así en marcha; espera a que termine"),
        ["no.OutOfReach"] = ("Out of reach", "Está fuera de alcance"), ["no.Full"] = ("No room left", "No queda sitio"), ["no.NotAllowed"] = ("Not allowed now", "Ahora no está permitido"), ["no.truce"] = ("There is a truce", "Hay una tregua"), ["no.reach.Survey"] = ("Survey a system next to it first", "Explora antes un sistema vecino"),
        ["no.reach.Claim"] = ("You must own a system next to it", "Debes tener un sistema vecino"), ["no.reach.Move"] = ("There is no way: only partners open their borders in peace", "No hay camino: en paz solo los socios abren sus fronteras"), ["no.build.ship"] = ("It needs three facilities first", "Necesita antes tres instalaciones"),
        ["al.WarDeclared"] = ("{0} has declared war on you.", "{0} te ha declarado la guerra."), ["al.SystemTaken"] = ("{0} has taken {1} from you.", "{0} te ha arrebatado {1}."), ["al.EmpireFell"] = ("Your empire has fallen. You can keep watching or start again.", "Tu imperio ha caído. Puedes seguir mirando o empezar de nuevo."),
        ["al.win"] = ("You dominate the galaxy. You have won!", "Dominas la galaxia. ¡Has ganado!"), ["al.lose"] = ("{0} dominates the galaxy. You have lost, but you can play on.", "{0} domina la galaxia. Has perdido, pero puedes seguir jugando."), ["ok"] = ("Understood", "Entendido"),
        ["nosave"] = ("The game could not be saved. Check the free space on the disk.", "No se ha podido guardar la partida. Comprueba el espacio libre del disco."),
        ["badsave"] = ("That game cannot be opened: the file is missing, damaged or from another version", "No se puede abrir esa partida: el archivo falta, está dañado o es de otra versión"), ["peace.sent"] = ("Offer sent. They accept when the war no longer suits them.", "Oferta enviada. Aceptarán cuando la guerra ya no les convenga."),
        ["saved"] = ("Game saved", "Partida guardada"), ["loaded"] = ("Game loaded", "Partida cargada"), ["error"] = ("It did not work: {0}", "No ha funcionado: {0}"),
    };

    static Texts() { foreach (var (k, t) in FindTexts.All) All.Add(k, t); }

    public static string Get(string key, params object[] args) { var (en, es) = All[key]; string s = Language == "es" ? es : en; return args.Length == 0 ? s : string.Format(System.Globalization.CultureInfo.InvariantCulture, s, args); }

    /// <summary>Thousandths of a unit as a short number: 950, 12k, 3.4M (3,4M in Spanish).</summary>
    /// <summary>Thousandths with one decimal, for small numbers.</summary>
    public static string Fine(long thousandths) => thousandths >= 100_000 ? Short(thousandths / 1000) : $"{thousandths / 1000}{(Language == "es" ? ',' : '.')}{thousandths / 100 % 10}";
    public static string Short(long v)
    {
        string sign = v < 0 ? "-" : ""; v = Math.Abs(v);
        if (v < 1000) return sign + v; char point = Language == "es" ? ',' : '.';
        if (v < 10_000) return $"{sign}{v / 1000}{point}{v / 100 % 10}k"; if (v < 1_000_000) return $"{sign}{v / 1000}k";
        return $"{sign}{v / 1_000_000}{point}{v / 100_000 % 10}M";
    }

    public static string Empire(Snapshot s, int id) { if (id < 0) return Get("free"); int n = id / 4; return Get("empire." + s.Empires[id].Species) + (n > 0 ? " " + (n + 1) : ""); }

    private static readonly string[] Heads = ["Ka", "Ve", "Or", "Thu", "Mi", "Sar", "Ne", "Dro", "Il", "Pha", "Ru", "Zel", "Bo", "Ash", "Cy", "Tol"], Tails = ["ra", "dune", "lis", "mar", "vek", "non", "thys", "gal", "rion", "bor", "sha", "quil", "den", "pos", "wyn", "ket"];
    /// <summary>A made-up name for each system, different inside a galaxy of up to 256; larger ones add a number.</summary>
    public static string SystemName(ulong seed, int i) { int k = (int)((ulong)(i * 77 + 13) + seed % 256) & 255; return Heads[k & 15] + Tails[k >> 4] + (i > 255 ? " " + (i / 256 + 1) : ""); }

    private static readonly string[] TechIds = SimHost.LoadContent().Techs.Select(t => t.Id).ToArray();

    /// <summary>What an answer to a find brings, in words.</summary>
    public static string Effects(Content c, Outcome o, int scale)
    {
        static string Sign(int v) => v > 0 ? "+" + v : v.ToString(System.Globalization.CultureInfo.InvariantCulture); var s = new List<string>();
        foreach (var r in Enum.GetValues<Res>()) if (o.Of(r) != 0) s.Add(Get("out.gain", Sign((int)((long)o.Of(r) * scale / 100_000)), Get("effect." + r)));
        if (o.Effect is { } e) s.Add(o.Days > 0 ? Get("out.for", Sign(o.Percent), Get("effect." + e), o.Days / SimHost.Year) : Get("out.ever", Sign(o.Percent), Get("effect." + e)));
        if (o.Habitability != 0) s.Add(Get("out.habitable", Sign(o.Habitability))); if (o.Ships > 0) s.Add(Get("out.ships", Math.Max(1, o.Ships * scale / 100), Get("ship." + o.Ship))); if (o.Reveal > 0) s.Add(Get("out.reveal", o.Reveal));
        if (o.People > 0) s.Add(Get("out.people", Short((long)o.People * scale / 100))); if (o.Unrest > 0) s.Add(Get("out.unrest", o.Unrest)); if (o.Next.Length > 0) s.Add(Get("out.next"));
        return string.Join(" · ", s);
    }

    private static readonly FindDef[] Finds = SimHost.LoadContent().Finds;

    public static string? News(Snapshot s, WorldEvent e)
    {
        string key = e is { Kind: EventKind.Victory, B: 1 } ? "ev.Victory.1" : "ev." + e.Kind; if (!All.ContainsKey(key)) return null;
        if (e.Kind is EventKind.Signal or EventKind.Found or EventKind.Decided)
        {
            var f = Finds[e.Kind == EventKind.Decided ? e.B / 100 : e.B]; return Get(key, "", SystemName(s.Seed, e.A), Get("find." + f.Id), e.Kind == EventKind.Decided ? Get($"find.{f.Id}.{f.Choices[e.B % 100 / 2].Id}") : "");
        }
        string system = e.Kind == EventKind.TechDone ? Get("tech." + TechIds[e.A]) : e.Kind is EventKind.Claimed or EventKind.SystemTaken or EventKind.WorkBegun or EventKind.WorkStage or EventKind.WorkLost ? SystemName(s.Seed, e.A) : "";
        return Get(key, Empire(s, e.Empire), system, e.Kind is EventKind.WarDeclared or EventKind.PeaceSigned or EventKind.PactSigned or EventKind.PactEnded or EventKind.Joined ? Empire(s, e.A) : "", e.B >= 0 && e.B < s.Empires.Length ? Empire(s, e.B) : "", e.B);
    }
}
