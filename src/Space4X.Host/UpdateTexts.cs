namespace Space4X.Host;

/// <summary>What is said about newer versions.</summary>
public static class UpdateTexts
{
    public static readonly Dictionary<string, (string En, string Es)> All = new()
    {
        ["new.out"] = ("Version {0} is out", "Ya está la versión {0}"), ["new.see"] = ("See what is new", "Ver qué trae"), ["new.have"] = ("You have {0}", "Tienes la {0}"),
        ["new.news"] = ("What is new", "Novedades"), ["new.none"] = ("Its page tells what is new.", "En su página se cuentan las novedades."),
        ["new.keeps"] = ("Your saved games will open in it.", "Tus partidas guardadas se abrirán en ella."), ["new.breaks"] = ("Your saved games will not open in it. Finish them first if you want to.", "Tus partidas guardadas no se abrirán en ella. Si quieres, termínalas antes."),
        ["new.how"] = ("It downloads {0} MB, saves your game, installs and opens the game again.", "Descarga {0} MB, guarda tu partida, instala y vuelve a abrir el juego."), ["new.hand"] = ("This copy was not installed, so you update it by hand: download the new one and unpack it.", "Esta copia no está instalada, así que se actualiza a mano: descarga la nueva y descomprímela."),
        ["new.update"] = ("Update", "Actualizar"), ["new.page"] = ("Open its page", "Abrir su página"), ["new.later"] = ("Not now", "Ahora no"), ["new.stop"] = ("Stop", "Parar"), ["new.again"] = ("Try again", "Reintentar"),
        ["new.coming"] = ("Downloading", "Descargando"), ["new.much"] = ("{0} of {1} MB", "{0} de {1} MB"), ["new.ready"] = ("Installing. The game will close and open again.", "Instalando. El juego se cerrará y se volverá a abrir."),
        ["new.lost"] = ("The download did not arrive whole. Nothing has changed.", "La descarga no ha llegado bien. No ha cambiado nada."), ["new.refused"] = ("The installer could not start. Nothing has changed.", "No se ha podido abrir el instalador. No ha cambiado nada."), ["new.unsaved"] = ("Your game could not be saved, so nothing was installed.", "No se ha podido guardar tu partida, así que no se ha instalado nada."),
        ["new.done"] = ("Updated to {0}", "Actualizado a la {0}"), ["new.failed"] = ("Version {0} was not installed. You still have {1}.", "La versión {0} no se ha instalado. Sigues con la {1}."),
        ["new.title"] = ("Updates", "Actualizaciones"), ["new.start"] = ("Look on start", "Buscar al abrir"), ["new.start.tip"] = ("Asks GitHub for the newest version. It sends nothing about you or your games", "Pregunta a GitHub cuál es la última versión. No envía nada sobre ti ni tus partidas"), ["new.look"] = ("Look now", "Buscar ahora"),
        ["new.looking"] = ("Looking…", "Buscando…"), ["new.latest"] = ("You have the newest version, {0}", "Tienes la última versión, la {0}"), ["new.silent"] = ("Nobody answered. Try again later", "No ha habido respuesta. Prueba más tarde"),
    };
}
