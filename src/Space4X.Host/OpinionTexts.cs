namespace Space4X.Host;

/// <summary>The card that asks a player what the game was like, and the file it writes.</summary>
public static class OpinionTexts
{
    public const int Feels = 3, Reasons = 7;
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["say"] = ("Tell us what you think", "Dar tu opinión"), ["say.title"] = ("Your opinion", "Tu opinión"), ["say.quit"] = ("Before you go: how was it?", "Antes de irte: ¿qué tal ha ido?"),
        ["say.feel"] = ("How was the game?", "¿Qué tal la partida?"), ["say.feel.0"] = ("It bored me", "Me aburrió"), ["say.feel.1"] = ("It was all right", "Bien, sin más"), ["say.feel.2"] = ("I want to play again", "Quiero jugar otra"),
        ["say.bored"] = ("What bored you?", "¿Qué te aburrió?"),
        ["say.bored.0"] = ("Waiting", "Esperar"), ["say.bored.1"] = ("Too many clicks", "Demasiados clics"), ["say.bored.2"] = ("Not knowing what to do", "No saber qué hacer"), ["say.bored.3"] = ("Too much to read", "Demasiado que leer"),
        ["say.bored.4"] = ("The wars", "Las guerras"), ["say.bored.5"] = ("My choices changed nothing", "Mis decisiones no cambiaban nada"), ["say.bored.6"] = ("Nothing", "Nada"),
        ["say.words"] = ("In your own words:", "Con tus palabras:"), ["say.hint"] = ("The moment you wanted to stop, something that did not work, something you missed…", "El momento en que quisiste dejarlo, algo que no funcionó, algo que echaste en falta…"),
        ["say.where"] = ("It is written to a file on this computer, with how you spent the time in the game. Nothing is sent: give the file to whoever gave you the game.", "Se guarda en un archivo de este equipo, junto con en qué se te fue el tiempo de juego. No se envía nada: dale el archivo a quien te pasó el juego."),
        ["say.keep"] = ("Save my opinion", "Guardar mi opinión"), ["say.no"] = ("Not now", "Ahora no"), ["say.leave"] = ("Quit without it", "Salir sin opinar"), ["say.kept"] = ("Thank you! It is in {0}", "¡Gracias! Está en {0}"), ["say.failed"] = ("The file could not be written: {0}", "No se ha podido guardar el archivo: {0}"),
        ["say.open"] = ("Open the folder", "Abrir la carpeta"), ["say.close"] = ("Close", "Cerrar"),
        ["say.diary"] = ("Diary of this session", "Diario de esta sesión"), ["say.time"] = ("Time played:", "Tiempo de juego:"), ["say.orders"] = ("Orders given:", "Órdenes dadas:"), ["say.lull"] = ("Longest time without an order: {0} (years {1} to {2})", "Rato más largo sin dar una orden: {0} (años {1} a {2})"),
        ["say.pages"] = ("Time on each page:", "Tiempo en cada página:"), ["say.decades"] = ("Orders by years:", "Órdenes por años:"), ["say.marks"] = ("What happened:", "Qué pasó:"), ["say.year"] = ("year {0}", "año {0}"),
        ["say.new"] = ("New game: {0}, {1} systems, {2} rivals, number {3}", "Partida nueva: {0}, {1} sistemas, {2} rivales, número {3}"), ["say.loaded"] = ("A saved game goes on: {0}", "Continúa una partida guardada: {0}"), ["say.fell"] = ("The empire of the player fell", "Cayó el imperio del jugador"),
        ["say.version"] = ("Version {0}", "Versión {0}"), ["say.card"] = ("Picture: {0} on {1}", "Imagen: {0} en {1}"), ["say.ended"] = ("Year {0}: {1} systems, {2} colonies", "Año {0}: {1} sistemas, {2} colonias"),
    };
}
