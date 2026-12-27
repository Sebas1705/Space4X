using Space4X.Sim;

namespace Space4X.Host;

/// <summary>What the six characters are called, how they behave and what they say.</summary>
public static class TemperTexts
{
    /// <summary>When an empire speaks: at the first meeting, when it begins a war, offers a pact, leaves one, proposes a bargain or comes to help.</summary>
    public enum Moment { Meet, War, Pact, Leave, Deal, Help }

    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["temper.Hunter"] = ("Hunters", "Cazadores"), ["temper.Trader"] = ("Traders", "Mercaderes"), ["temper.Oathkeeper"] = ("Oathkeepers", "Juramentados"),
        ["temper.Schemer"] = ("Schemers", "Intrigantes"), ["temper.Recluse"] = ("Recluses", "Retirados"), ["temper.Reckoner"] = ("Reckoners", "Justicieros"),
        ["temper.Hunter.text"] = ("They look for the weakest neighbour and only sign when they are afraid.", "Buscan al vecino más débil y solo firman cuando tienen miedo."),
        ["temper.Trader.text"] = ("They would rather sell you something than fight you, and they give good prices.", "Prefieren venderte algo a pelear contigo, y dan buenos precios."),
        ["temper.Oathkeeper.text"] = ("They want one partner and never leave it. They only attack those who have wronged them.", "Quieren un solo socio y no lo dejan nunca. Solo atacan a quien les ha hecho daño."),
        ["temper.Schemer.text"] = ("They sign with the strong, leave the weak, and strike whoever is already at war.", "Firman con el fuerte, dejan al débil y golpean a quien ya está en guerra."),
        ["temper.Recluse.text"] = ("They never begin a war. They keep a large navy and ask a lot for anything.", "Nunca empiezan una guerra. Tienen una gran flota y piden mucho por cualquier cosa."),
        ["temper.Reckoner.text"] = ("They go against whoever has too much. If that is you, expect them.", "Van contra quien tiene demasiado. Si eres tú, cuenta con ellos."),
        ["temper.Hunter.tip"] = ("Keep a navy at your border.", "Ten una flota en vuestra frontera."), ["temper.Trader.tip"] = ("Bargain often: it pays.", "Negocia a menudo: sale a cuenta."),
        ["temper.Oathkeeper.tip"] = ("Be the first to offer them a pact, and do not take their friends' systems.", "Sé el primero en ofrecerles un pacto y no toques los sistemas de sus amigos."),
        ["temper.Schemer.tip"] = ("They stay while you are strong. Do not look weak.", "Se quedan mientras seas fuerte. Que no te vean débil."),
        ["temper.Recluse.tip"] = ("A safe border, unless you break it.", "Una frontera segura, si no la rompes tú."), ["temper.Reckoner.tip"] = ("Let somebody else be the largest, or be ready.", "Deja que otro sea el más grande, o prepárate."),

        ["met.title"] = ("First meeting", "Primer encuentro"), ["met.where"] = ("Your borders touch at {0}.", "Vuestras fronteras se tocan en {0}."), ["met.they"] = ("{0} are {1}", "{0}: {1}"), ["met.greet"] = ("Greet them", "Saludar"), ["met.look"] = ("See the border", "Ver la frontera"), ["met.talk"] = ("Talk business", "Hablar de negocios"),
        ["temper.is"] = ("Character: {0}", "Carácter: {0}"), ["ev.Met"] = ("{0} and {2} meet for the first time", "{0} y {2} se encuentran por primera vez"),

        ["say.Hunter.Meet.0"] = ("So there was somebody here. How many ships do you have? Only out of curiosity.", "Así que aquí había alguien. ¿Cuántas naves tenéis? Es pura curiosidad."),
        ["say.Hunter.Meet.1"] = ("We smelled your lights three systems away.", "Olimos vuestras luces a tres sistemas de distancia."),
        ["say.Hunter.War.0"] = ("You were slow. It is nothing personal.", "Erais los más lentos. No es nada personal."), ["say.Hunter.War.1"] = ("We have counted your ships. Twice.", "Hemos contado vuestras naves. Dos veces."),
        ["say.Hunter.Pact.0"] = ("There is something bigger than us out there. Run beside us for a while.", "Ahí fuera hay algo más grande que nosotros. Corred a nuestro lado un tiempo."), ["say.Hunter.Pact.1"] = ("Today we do not hunt you. Sign before we change our minds.", "Hoy no os cazamos. Firmad antes de que cambiemos de idea."),
        ["say.Hunter.Leave.0"] = ("The danger has passed. So have we.", "El peligro ha pasado. Nosotros también."), ["say.Hunter.Leave.1"] = ("We never said it was for ever.", "Nunca dijimos que fuera para siempre."),
        ["say.Hunter.Deal.0"] = ("Take it or leave it. We are in a hurry.", "Lo tomáis o lo dejáis. Tenemos prisa."), ["say.Hunter.Deal.1"] = ("We could take it. We are asking.", "Podríamos cogerlo. Estamos preguntando."),
        ["say.Hunter.Help.0"] = ("That one is ours too.", "Esa presa también es nuestra."), ["say.Hunter.Help.1"] = ("At last.", "Por fin."),

        ["say.Trader.Meet.0"] = ("Customers! We mean neighbours. We mean both.", "¡Clientes! Queremos decir, vecinos. Queremos decir las dos cosas."), ["say.Trader.Meet.1"] = ("Before anything else: what do you have too much of?", "Antes de nada: ¿qué os sobra?"),
        ["say.Trader.War.0"] = ("We have done the sums. We are very sorry about how they came out.", "Hemos hecho las cuentas. Sentimos mucho el resultado."), ["say.Trader.War.1"] = ("Our shop is closed to you until further notice.", "Nuestra tienda queda cerrada para vosotros hasta nuevo aviso."),
        ["say.Trader.Pact.0"] = ("Open roads, full holds. Shall we sign?", "Caminos abiertos y bodegas llenas. ¿Firmamos?"), ["say.Trader.Pact.1"] = ("Partners pay less. It is almost a gift.", "Los socios pagan menos. Es casi un regalo."),
        ["say.Trader.Leave.0"] = ("The numbers no longer add up. We keep the cups.", "Los números ya no salen. Las copas nos las quedamos."), ["say.Trader.Leave.1"] = ("Good business ends on time.", "Los buenos negocios acaban a su hora."),
        ["say.Trader.Deal.0"] = ("Look at it slowly. It is better than it seems, and it seems good.", "Miradlo despacio. Es mejor de lo que parece, y parece bueno."), ["say.Trader.Deal.1"] = ("For anybody else it would be double.", "A cualquier otro le pediríamos el doble."),
        ["say.Trader.Help.0"] = ("Nobody burns our partner's warehouses.", "Nadie quema los almacenes de un socio."), ["say.Trader.Help.1"] = ("We will send the bill to them.", "La factura se la mandaremos a ellos."),

        ["say.Oathkeeper.Meet.0"] = ("We say few things, and we do all of them.", "Decimos pocas cosas y las hacemos todas."), ["say.Oathkeeper.Meet.1"] = ("Our word is older than our ships. Be careful with yours.", "Nuestra palabra es más vieja que nuestras naves. Cuidad la vuestra."),
        ["say.Oathkeeper.War.0"] = ("You know what you did. We wrote it down.", "Sabéis lo que hicisteis. Lo apuntamos."), ["say.Oathkeeper.War.1"] = ("We waited for an apology. We are no longer waiting.", "Esperábamos una disculpa. Ya no esperamos."),
        ["say.Oathkeeper.Pact.0"] = ("We ask this of one people only. We are asking you.", "Esto se lo pedimos a un solo pueblo. Os lo pedimos a vosotros."), ["say.Oathkeeper.Pact.1"] = ("If you sign, our children will know your name.", "Si firmáis, nuestros hijos sabrán vuestro nombre."),
        ["say.Oathkeeper.Leave.0"] = ("It hurts to say it. You have gone too far for us to follow.", "Nos duele decirlo. Habéis ido demasiado lejos para seguiros."), ["say.Oathkeeper.Leave.1"] = ("We did not think we would ever write this letter.", "No pensábamos escribir nunca esta carta."),
        ["say.Oathkeeper.Deal.0"] = ("It is fair. We have checked it from your side of the table.", "Es justo. Lo hemos mirado desde vuestro lado de la mesa."), ["say.Oathkeeper.Deal.1"] = ("What is written here will be kept.", "Lo que aquí se escribe se cumple."),
        ["say.Oathkeeper.Help.0"] = ("We gave our word.", "Dimos nuestra palabra."), ["say.Oathkeeper.Help.1"] = ("Whoever touches them touches us.", "Quien los toca a ellos nos toca a nosotros."),

        ["say.Schemer.Meet.0"] = ("What a pleasure. We already knew so much about you.", "Qué placer. Ya sabíamos tantas cosas de vosotros."), ["say.Schemer.Meet.1"] = ("We are going to be great friends. For now.", "Vamos a ser grandes amigos. De momento."),
        ["say.Schemer.War.0"] = ("You looked so busy that we did not want to bother you with a warning.", "Se os veía tan ocupados que no quisimos molestar avisando."), ["say.Schemer.War.1"] = ("Friends told us that this was a good day.", "Unos amigos nos dijeron que hoy era un buen día."),
        ["say.Schemer.Pact.0"] = ("Together we are stronger. Especially you.", "Juntos somos más fuertes. Sobre todo vosotros."), ["say.Schemer.Pact.1"] = ("Sign here. The small letters are only decoration.", "Firmad aquí. La letra pequeña es solo un adorno."),
        ["say.Schemer.Leave.0"] = ("It is not you. It is your navy.", "No sois vosotros. Es vuestra flota."), ["say.Schemer.Leave.1"] = ("We have met somebody more interesting.", "Hemos conocido a alguien más interesante."),
        ["say.Schemer.Deal.0"] = ("This stays between us, naturally.", "Esto queda entre nosotros, por supuesto."), ["say.Schemer.Deal.1"] = ("You win, we win. Somebody else loses.", "Ganáis vosotros y ganamos nosotros. Pierde otro."),
        ["say.Schemer.Help.0"] = ("We were on our way there anyway.", "Íbamos hacia allí de todos modos."), ["say.Schemer.Help.1"] = ("Remember this when we divide things up.", "Acordaos de esto cuando haya que repartir."),

        ["say.Recluse.Meet.0"] = ("You have seen us. Good. Now each to their own side.", "Ya nos habéis visto. Bien. Ahora cada uno a su lado."), ["say.Recluse.Meet.1"] = ("The border is where the light ends. Please do not test it.", "La frontera está donde acaba la luz. No la pongáis a prueba, por favor."),
        ["say.Recluse.War.0"] = ("We only wanted silence.", "Solo queríamos silencio."), ["say.Recluse.War.1"] = ("We only wanted silence.", "Solo queríamos silencio."),
        ["say.Recluse.Pact.0"] = ("We do not like company. We like what is coming even less.", "No nos gusta la compañía. Lo que viene nos gusta menos."), ["say.Recluse.Pact.1"] = ("Guard that side. We will guard this one. There is no need to talk.", "Guardad ese lado. Nosotros guardamos este. No hace falta hablar."),
        ["say.Recluse.Leave.0"] = ("Thank you. We would like to be alone again.", "Gracias. Queremos volver a estar solos."), ["say.Recluse.Leave.1"] = ("It is quiet once more. Let us keep it that way.", "Vuelve a haber calma. Que siga así."),
        ["say.Recluse.Deal.0"] = ("Leave it at the border and go.", "Dejadlo en la frontera y marchaos."), ["say.Recluse.Deal.1"] = ("We ask once a year. This is the time.", "Pedimos algo una vez al año. Toca hoy."),
        ["say.Recluse.Help.0"] = ("They were making noise.", "Estaban haciendo ruido."), ["say.Recluse.Help.1"] = ("We will come out. Only this time.", "Saldremos. Solo esta vez."),

        ["say.Reckoner.Meet.0"] = ("How much of the sky do you think you need?", "¿Cuánto cielo creéis que necesitáis?"), ["say.Reckoner.Meet.1"] = ("We watch the large ones. For now you are not one of them.", "Vigilamos a los grandes. De momento no sois de esos."),
        ["say.Reckoner.War.0"] = ("Nobody should have so much. We have come for the rest.", "Nadie debería tener tanto. Venimos a por lo que sobra."), ["say.Reckoner.War.1"] = ("The scales have been crooked long enough.", "La balanza lleva demasiado tiempo torcida."),
        ["say.Reckoner.Pact.0"] = ("Somebody is growing too fast. Alone we cannot stop them.", "Alguien está creciendo demasiado. Solos no podemos pararlo."), ["say.Reckoner.Pact.1"] = ("Stand with the small ones, while you are one of them.", "Poneos del lado de los pequeños mientras lo seáis."),
        ["say.Reckoner.Leave.0"] = ("There is balance again. We are no longer needed here.", "Vuelve a haber equilibrio. Ya no hacemos falta aquí."), ["say.Reckoner.Leave.1"] = ("You are beginning to look like those we fight.", "Empezáis a pareceros a aquellos contra los que luchamos."),
        ["say.Reckoner.Deal.0"] = ("The same weight on both plates. Look for yourselves.", "El mismo peso en los dos platos. Miradlo vosotros."), ["say.Reckoner.Deal.1"] = ("It is what is fair, no more and no less.", "Es lo justo, ni más ni menos."),
        ["say.Reckoner.Help.0"] = ("Somebody had to come.", "Alguien tenía que venir."), ["say.Reckoner.Help.1"] = ("We know that sort of attacker well.", "Conocemos bien a esa clase de atacantes."),
    };

    public static string Name(Temper t) => Texts.Get("temper." + t);

    /// <summary>What an empire says, in quotation marks, or nothing when it has no character. It says the same all day long.</summary>
    public static string Say(EmpireView e, Moment when, int day)
    {
        if (e.Temper == Temper.None) return ""; string text = Texts.Get($"say.{e.Temper}.{when}.{(day / 30 + e.Id) % 2}"); return Texts.Language == "es" ? $"«{text}»" : $"“{text}”";
    }
}
