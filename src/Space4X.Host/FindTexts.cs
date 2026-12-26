namespace Space4X.Host;

/// <summary>The stories of the finds, in English and Spanish: name, what is there, each answer and what comes of it.</summary>
internal static class FindTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = [];

    private static void Add(string id, (string, string) name, (string, string) text, params (string Id, string En, string Es, string GoodEn, string GoodEs, string? BadEn, string? BadEs)[] answers)
    {
        string k = "find." + id; All[k] = name; All[k + ".text"] = text;
        foreach (var a in answers) { All[$"{k}.{a.Id}"] = (a.En, a.Es); All[$"{k}.{a.Id}.good"] = (a.GoodEn, a.GoodEs); if (a.BadEn is not null) All[$"{k}.{a.Id}.bad"] = (a.BadEn, a.BadEs!); }
    }

    static FindTexts()
    {
        Add("silent_hull", ("The silent hull", "El casco mudo"),
            ("Two warships drift nose to nose, their locks welded together from the inside. Nobody aboard. One of them still keeps its reactor warm.", "Dos naves de guerra derivan proa contra proa, con las esclusas soldadas por dentro. No hay nadie a bordo. Una aún mantiene caliente el reactor."),
            ("repair", "Repair them", "Repararlas", "They fly again. The crews say that the corridors hum at night.", "Vuelven a volar. Las tripulaciones dicen que los pasillos zumban de noche.", "The hulls break as soon as they are towed. A little metal is all that is left.", "Los cascos se parten al remolcarlos. Solo queda algo de metal."),
            ("log", "Read the log", "Leer la bitácora", "The last entry gives the way to the yard that built them.", "La última entrada indica el camino al astillero donde se construyeron.", null, null),
            ("salvage", "Cut them up", "Desguazarlas", "Old armour makes good plates.", "El blindaje viejo da buenas planchas.", null, null));
        Add("whispering_buoy", ("The whispering buoy", "La boya que susurra"),
            ("A buoy the size of a house repeats a short phrase. Every time it leaves a pause of the same length, as if it waited for an answer.", "Una boya del tamaño de una casa repite una frase corta. Cada vez deja la misma pausa, como si esperase respuesta."),
            ("answer", "Answer it", "Responder", "The pause fills. Somebody is on the way.", "La pausa se llena. Alguien viene de camino.", "It answers with your own voices, all at once, on every channel. People need years to forget it.", "Contesta con vuestras propias voces, todas a la vez y en todos los canales. La gente tarda años en olvidarlo."),
            ("open", "Open it", "Abrirla", "Inside there is no transmitter, and that is the interesting part.", "Dentro no hay ningún emisor, y eso es lo interesante.", null, null),
            ("silence", "Take its battery", "Quitarle la batería", "Silence. The battery is excellent.", "Silencio. La batería es excelente.", null, null));
        Add("seed_vault", ("The seed vault", "La cámara de semillas"),
            ("Under the ice of a world lie forty galleries of seeds, sorted by a kind of rain that has not fallen here for ages.", "Bajo el hielo de un mundo hay cuarenta galerías de semillas, ordenadas por un tipo de lluvia que aquí no cae desde hace eras."),
            ("plant", "Plant them here", "Plantarlas aquí", "The first green line can be seen from orbit.", "La primera línea verde se ve desde la órbita.", null, null),
            ("breed", "Cross them with your crops", "Cruzarlas con tus cultivos", "The new grain grows in half the time.", "El grano nuevo crece en la mitad de tiempo.", null, null),
            ("sell", "Sell them to collectors", "Venderlas a coleccionistas", "Each gallery finds a buyer.", "Cada galería encuentra comprador.", null, null));
        Add("glass_garden", ("The glass garden", "El jardín de vidrio"),
            ("Crystals grow in rows on a bare rock. They drink light by day and give it back at night, slowly, for no one.", "Unos cristales crecen en hileras sobre una roca desnuda. De día beben luz y de noche la devuelven, despacio, para nadie."),
            ("tend", "Tend the garden", "Cuidar el jardín", "With mirrors and patience it lights whole cities.", "Con espejos y paciencia, ilumina ciudades enteras.", null, null),
            ("grind", "Grind the crystals", "Moler los cristales", "The dust is worth more than its weight in ore.", "El polvo vale más que su peso en mineral.", null, null));
        Add("slow_storm", ("The slow storm", "La tormenta lenta"),
            ("A fold in space turns once every nine days. Probes that go in come out before they left.", "Un pliegue del espacio gira una vez cada nueve días. Las sondas que entran salen antes de haber partido."),
            ("enter", "Send a crew in", "Enviar una tripulación", "They come back young, tired and with a new way to bend a course.", "Vuelven jóvenes, cansados y con una nueva forma de curvar un rumbo.", "Only the recorder comes back. It holds eleven years of silence.", "Solo vuelve la grabadora. Contiene once años de silencio."),
            ("watch", "Watch from outside", "Observar desde fuera", "Nine days of data keep the institutes busy.", "Nueve días de datos mantienen ocupados a los institutos.", null, null));
        Add("buried_city", ("The city below", "La ciudad de abajo"),
            ("Streets, stairs and squares lie under two hundred metres of dust. All the doors are open.", "Hay calles, escaleras y plazas bajo doscientos metros de polvo. Todas las puertas están abiertas."),
            ("dig", "Dig it up", "Excavarla", "On the walls they wrote down everything they knew.", "En las paredes escribieron todo lo que sabían.", "The dust was holding something down. The digging lets out a bitter gas.", "El polvo contenía algo. La excavación libera un gas amargo."),
            ("restore", "Start its air pumps", "Arrancar sus bombas de aire", "The pumps cough, then breathe for the whole world.", "Las bombas tosen y después respiran por todo el mundo.", null, null),
            ("seal", "Close the doors", "Cerrar las puertas", "People speak well of an empire that lets the dead sleep.", "La gente habla bien de un imperio que deja dormir a los muertos.", null, null));
        Add("lost_colony", ("The ones who stayed", "Los que se quedaron"),
            ("A few thousand people live in the shell of a crashed ship. They ask politely which century it is.", "Unos miles de personas viven en el casco de una nave estrellada. Preguntan con educación en qué siglo están."),
            ("absorb", "Bring them to the capital", "Llevarlos a la capital", "They fill whole districts, and keep their own council.", "Llenan barrios enteros y conservan su propio consejo.", null, null),
            ("help", "Help them and leave them be", "Ayudarlos y respetarlos", "The story of the ship is told in every school.", "La historia de la nave se cuenta en todas las escuelas.", null, null),
            ("learn", "Learn how they survived", "Aprender cómo sobrevivieron", "They repaired everything with seven tools. You copy the tools.", "Lo reparaban todo con siete herramientas. Copiáis las herramientas.", null, null));
        Add("iron_comet", ("The iron comet", "El cometa de hierro"),
            ("A comet of nearly pure metal returns every eight hundred years. Somebody has painted a number on it.", "Un cometa de metal casi puro vuelve cada ochocientos años. Alguien le ha pintado un número."),
            ("divert", "Bring it into orbit", "Ponerlo en órbita", "The mines work on it day and night.", "Las minas lo trabajan día y noche.", "It breaks on the way in. The capital spends a month under a rain of iron and blames you.", "Se rompe al frenar. La capital pasa un mes bajo una lluvia de hierro y te culpa."),
            ("follow", "Follow its path", "Seguir su trayectoria", "It has passed close to many stars, and it shows you where.", "Ha pasado cerca de muchas estrellas y te enseña dónde.", null, null));
        Add("star_chart", ("A map without a centre", "Un mapa sin centro"),
            ("The probe holds a chart of the galaxy. Every star is there but one, and the gap has been left on purpose.", "La sonda guarda una carta de la galaxia. Están todas las estrellas menos una, y el hueco es intencionado."),
            ("follow", "Follow its routes", "Seguir sus rutas", "Your charts double in a week.", "Vuestras cartas se duplican en una semana.", null, null),
            ("decipher", "Study its notes", "Estudiar sus notas", "In the margins there is mathematics that your teachers do not know.", "En los márgenes hay unas matemáticas que vuestros maestros no conocen.", "The notes turn out to be a list of meals.", "Las notas resultan ser una lista de comidas."),
            ("sell", "Sell copies", "Vender copias", "Everybody wants the map with the gap.", "Todos quieren el mapa del hueco.", null, null));
        Add("sleeping_swarm", ("The sleeping swarm", "El enjambre dormido"),
            ("Small ships hang in the dark, folded like bats. Their guns are clean.", "Unas naves pequeñas cuelgan en la oscuridad, plegadas como murciélagos. Tienen los cañones limpios."),
            ("wake", "Wake them", "Despertarlas", "They unfold and wait for your orders.", "Se despliegan y esperan tus órdenes.", "They wake, and what they want is parts. They strip three yards before they can be stopped.", "Despiertan, y lo que quieren son piezas. Desmontan tres astilleros antes de que las paren."),
            ("melt", "Melt them while they sleep", "Fundirlas mientras duermen", "None of them wakes up. The metal is good.", "Ninguna despierta. El metal es bueno.", null, null));
        Add("mirror_dust", ("Mirror dust", "Polvo de espejo"),
            ("A cloud of bright dust closes wounds in minutes. It has also closed the airlock of the probe.", "Una nube de polvo brillante cierra heridas en minutos. También ha cerrado la esclusa de la sonda."),
            ("cure", "Make medicine from it", "Hacer medicina con él", "The clinics empty. The nurseries fill.", "Las clínicas se vacían. Las guarderías se llenan.", "It heals too much. It takes years to get it out of the water.", "Cura demasiado. Hacen falta años para sacarlo del agua."),
            ("burn", "Burn it and take notes", "Quemarlo y tomar notas", "It burns in colours that had no name.", "Arde en colores que no tenían nombre.", null, null));
        Add("singing_moon", ("The moon that sings", "La luna que canta"),
            ("The tides pull at a hollow moon and it gives a note, too low to hear. Everyone who comes near sleeps well.", "Las mareas tiran de una luna hueca y suena una nota, demasiado grave para oírla. Quien se acerca duerme bien."),
            ("listen", "Send its song home", "Emitir su canto", "Quarrels become shorter all over the empire.", "Las disputas se acortan en todo el imperio.", null, null),
            ("mine", "Mine it", "Explotarla", "Rich ore, and silence. Many had grown fond of the song.", "Mineral rico, y silencio. Muchos le habían cogido cariño al canto.", null, null),
            ("record", "Measure it", "Medirla", "A single note says a lot about the inside of worlds.", "Una sola nota dice mucho del interior de los mundos.", null, null));
        Add("dead_fleet", ("The last line", "La última línea"),
            ("Ninety ships keep their formation around nothing. Whatever they were defending is gone, and so are they.", "Noventa naves mantienen la formación alrededor de nada. Lo que defendían ya no está, y ellos tampoco."),
            ("study", "Study how they fought", "Estudiar cómo lucharon", "They hit harder than you with less. Now you know why.", "Golpeaban más fuerte que vosotros con menos. Ahora sabéis por qué.", null, null),
            ("honour", "Light their lamps", "Encender sus faros", "Ninety lights. People travel for weeks to see them.", "Noventa luces. La gente viaja semanas para verlas.", null, null),
            ("tow", "Tow them away", "Remolcarlas", "The line is broken after all this time, and it pays well.", "La línea se rompe después de tanto tiempo, y se paga bien.", null, null));
        Add("deep_well", ("The deep well", "El pozo hondo"),
            ("A point without light pulls gently at everything. Things that fall in come out somewhere else, usually whole.", "Un punto sin luz tira suavemente de todo. Lo que cae sale por otro sitio, casi siempre entero."),
            ("anchor", "Anchor a depot to it", "Anclarle un depósito", "Supplies fall in here and reach the fleets the same day.", "Los suministros caen aquí y llegan a las flotas el mismo día.", "The anchor holds. The depot does not.", "El ancla aguanta. El depósito, no."),
            ("map", "Find where it leads", "Averiguar adónde lleva", "The probes send pictures of skies that you did not know.", "Las sondas envían imágenes de cielos que no conocíais.", null, null));
        Add("warm_rock", ("The rock that stays warm", "La roca que no se enfría"),
            ("A splinter in the ground of a world is as warm as a hand. It has been so for longer than the world has had air.", "Una esquirla clavada en el suelo de un mundo está tibia como una mano. Lleva así más tiempo del que ese mundo ha tenido aire."),
            ("tap", "Take its heat", "Aprovechar su calor", "It does not cool down. Your engineers no longer ask why.", "No se enfría. Vuestros ingenieros ya no preguntan por qué.", null, null),
            ("wait", "Let it warm the ground", "Dejar que caliente el suelo", "The snow draws back, a little further every spring.", "La nieve se retira, un poco más cada primavera.", null, null));
        Add("archive_shard", ("A piece of an archive", "Un trozo de archivo"),
            ("One wall is left of a library that must have been as large as a moon. It is the section on questions.", "De una biblioteca que debió de ser grande como una luna queda una pared. Es la sección de preguntas."),
            ("copy", "Copy every line", "Copiar cada línea", "Good questions are half the work.", "Las buenas preguntas son la mitad del trabajo.", null, null),
            ("share", "Open it to everyone", "Abrirlo a todos", "There are queues, and people argue in them, and go home content.", "Hay colas, y en ellas la gente discute y vuelve a casa contenta.", null, null),
            ("sell", "Sell the wall", "Vender la pared", "A collector pays without asking anything.", "Un coleccionista paga sin preguntar nada.", null, null));
        Add("old_minefield", ("Someone's border", "La frontera de alguien"),
            ("Thousands of mines mark a border that no chart shows. They still let some ships through, and nobody knows by what rule.", "Miles de minas marcan una frontera que no sale en ninguna carta. Aún dejan pasar a algunas naves, y nadie sabe con qué regla."),
            ("sweep", "Take one apart", "Desmontar una", "Its shell stops everything. Now so do yours.", "Su coraza lo para todo. Ahora las vuestras también.", "The rule, it seems, was not to touch them.", "La regla, al parecer, era no tocarlas."),
            ("mark", "Use the safe lanes", "Usar los pasos seguros", "Behind the mines no one bothers your convoys.", "Detrás de las minas nadie molesta a vuestros convoyes.", null, null),
            ("harvest", "Collect the dead ones", "Recoger las muertas", "Heavy, harmless and well paid.", "Pesadas, inofensivas y bien pagadas.", null, null));
        Add("hollow_moon", ("The empty house", "La casa vacía"),
            ("Someone hollowed out an asteroid with care: baths, stairs, a theatre. The dust on the floor has no footprints.", "Alguien vació un asteroide con esmero: baños, escaleras, un teatro. El polvo del suelo no tiene huellas."),
            ("inhabit", "Learn to build like that", "Aprender a construir así", "Your cities grow inwards, and there is room for more.", "Vuestras ciudades crecen hacia dentro, y cabe más gente.", null, null),
            ("empty", "Empty it", "Vaciarla", "The stairs were made of very good metal.", "Las escaleras eran de un metal muy bueno.", null, null));
        Add("black_orchard", ("The black orchard", "El huerto negro"),
            ("Trees as black as coal cover a valley. They bear fruit all year, and no animal goes near.", "Árboles negros como el carbón cubren un valle. Dan fruto todo el año, y ningún animal se acerca."),
            ("harvest", "Pick the fruit", "Recoger la fruta", "It is delicious. The animals were wrong.", "Está deliciosa. Los animales se equivocaban.", null, null),
            ("graft", "Study what feeds them", "Estudiar de qué se nutren", "Their sap keeps cells young.", "Su savia mantiene jóvenes las células.", "It keeps people awake, and awake they think about who governs them.", "Mantiene despierta a la gente, y despierta piensa en quién la gobierna."),
            ("burn", "Burn it for power", "Quemarlo para dar energía", "It burns for a year.", "Arde durante un año.", null, null));
        Add("broken_ring", ("The broken ring", "El anillo roto"),
            ("A third of a ring as wide as a city turns around nothing. The break is clean, as if it had been cut to stop something.", "Un tercio de un anillo ancho como una ciudad gira alrededor de nada. La rotura es limpia, como si lo hubieran cortado para detener algo."),
            ("trace", "Look for the rest", "Buscar el resto", "The other pieces fell in one direction. You follow them.", "Los otros trozos cayeron en una dirección. La seguís.", null, null),
            ("dismantle", "Take it apart", "Desmontarlo", "It takes four hundred ships to carry the metal.", "Hacen falta cuatrocientas naves para llevarse el metal.", null, null));
        Add("cold_yard", ("The cold yard", "El astillero frío"),
            ("Here is the yard of the two silent ships. On the slip stands a third one, half built. The tools lie in order.", "Este es el astillero de las dos naves mudas. En la grada hay una tercera a medio hacer. Las herramientas están en orden."),
            ("restart", "Start the machines", "Poner en marcha las máquinas", "They build as if there were no tomorrow. You copy how.", "Construyen como si no hubiera mañana. Copiáis cómo.", "They finish the third ship, close its locks from the inside and stop for ever.", "Terminan la tercera nave, sueldan sus esclusas por dentro y se paran para siempre."),
            ("strip", "Take everything", "Llevárselo todo", "The yard is empty now. It already was.", "Ahora el astillero está vacío. Ya lo estaba.", null, null));
        Add("callers", ("The callers", "Los que llaman"),
            ("Nine old ships answer the buoy. They have been looking for someone who would talk back for three generations.", "Nueve naves viejas acuden a la boya. Llevan tres generaciones buscando a alguien que contestara."),
            ("welcome", "Offer them a home", "Ofrecerles un hogar", "They land singing. Not everyone in the capital sings along.", "Aterrizan cantando. No toda la capital canta con ellos.", null, null),
            ("trade", "Trade for their knowledge", "Comprar lo que saben", "They have seen a great deal, and they wrote it down.", "Han visto mucho, y lo tienen escrito.", null, null),
            ("part", "Swap charts and say goodbye", "Cambiar cartas y despedirse", "They leave you their maps. The buoy is quiet now.", "Os dejan sus mapas. La boya ya no habla.", null, null));
        Add("ring_heart", ("The heart of the ring", "El corazón del anillo"),
            ("The pieces lead to a wound in space that somebody closed in a hurry. Behind it there is light.", "Los trozos llevan a una herida del espacio que alguien cerró con prisa. Detrás hay luz."),
            ("light", "Open it a little", "Abrirla un poco", "A thread of light, for ever. It is enough.", "Un hilo de luz, para siempre. Es suficiente.", "It opens in the wrong direction and drinks. It takes years to close it again.", "Se abre hacia el lado equivocado y bebe. Hacen falta años para volver a cerrarla."),
            ("sleep", "Study it closed", "Estudiarla cerrada", "Whoever cut the ring was right, and left the reasons written down.", "Quien cortó el anillo tenía razón, y dejó escritos los motivos.", null, null));
    }
}
