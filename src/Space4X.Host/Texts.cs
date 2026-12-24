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
        ["hint"] = ("Click a system to see its colonies and fleets. Drag to move, wheel to zoom.", "Pulsa un sistema para ver sus colonias y flotas. Arrastra para moverte y usa la rueda para acercarte."),
        ["nocolonies"] = ("No colonies", "Sin colonias"), ["colony"] = ("{0} people on a world of size {1}, {2} % habitable", "{0} habitantes en un mundo de tamaño {1}, habitable al {2} %"),
        ["mood"] = ("Stability {0} %, autonomists {1} %", "Estabilidad {0} %, autonomistas {1} %"), ["facilities"] = ("Farms {0}, mines {1}, reactors {2}, institutes {3}", "Granjas {0}, minas {1}, reactores {2}, institutos {3}"),
        ["governor"] = ("Governor: {0}. {1}", "Gobernador: {0}. {1}"),
        ["policy.0"] = ("direct orders", "órdenes directas"), ["policy.1"] = ("growth", "crecimiento"), ["policy.2"] = ("industry", "industria"), ["policy.3"] = ("science", "ciencia"),
        ["reason.0"] = ("No review yet", "Aún sin revisión"), ["reason.1"] = ("Built what the empire lacked", "Ha construido lo que faltaba al imperio"), ["reason.2"] = ("Built by priority", "Ha construido según su prioridad"),
        ["reason.3"] = ("Waiting for more workers", "Espera más trabajadores"), ["reason.4"] = ("Saving for the next building", "Ahorra para el próximo edificio"), ["reason.5"] = ("No room left", "No queda sitio"), ["reason.6"] = ("Building", "En obras"),
        ["fleet"] = ("{0}: {1} needles, {2} arcs, {3} aegis. Supplies for {4} days", "{0}: {1} agujas, {2} arcos, {3} égidas. Suministros para {4} días"),
        ["stock"] = ("Power {0}, ore {1}, food {2}", "Energía {0}, mineral {1}, comida {2}"), ["wars"] = ("At war with {0}", "En guerra con {0}"),
        ["ev.Claimed"] = ("{0} claims {1}", "{0} reclama {1}"), ["ev.Colonized"] = ("{0} founds a colony", "{0} funda una colonia"), ["ev.WarDeclared"] = ("{0} declares war on {2}", "{0} declara la guerra a {2}"),
        ["ev.PeaceSigned"] = ("{0} and {2} sign peace", "{0} y {2} firman la paz"), ["ev.SystemTaken"] = ("{0} takes {1} from {3}", "{0} arrebata {1} a {3}"), ["ev.EmpireFell"] = ("{0} has fallen", "Cae {0}"), ["ev.Victory"] = ("{0} dominates the galaxy", "{0} domina la galaxia"),
        ["saved"] = ("Game saved", "Partida guardada"), ["loaded"] = ("Game loaded", "Partida cargada"), ["error"] = ("It did not work: {0}", "No ha funcionado: {0}"),
    };

    public static string Get(string key, params object[] args) { var (en, es) = All[key]; string s = Language == "es" ? es : en; return args.Length == 0 ? s : string.Format(System.Globalization.CultureInfo.InvariantCulture, s, args); }

    /// <summary>Thousandths of a unit as a short number: 950, 12k, 3.4M (3,4M in Spanish).</summary>
    public static string Short(long v)
    {
        string sign = v < 0 ? "-" : ""; v = Math.Abs(v);
        if (v < 1000) return sign + v; if (v < 1_000_000) return $"{sign}{v / 1000}k";
        return $"{sign}{v / 1_000_000}{(Language == "es" ? ',' : '.')}{v / 100_000 % 10}M";
    }

    public static string Empire(Snapshot s, int id) { if (id < 0) return Get("free"); int n = id / 4; return Get("empire." + s.Empires[id].Species) + (n > 0 ? " " + (n + 1) : ""); }

    private static readonly string[] Heads = ["Ka", "Ve", "Or", "Thu", "Mi", "Sar", "Ne", "Dro", "Il", "Pha", "Ru", "Zel", "Bo", "Ash", "Cy", "Tol"], Tails = ["ra", "dune", "lis", "mar", "vek", "non", "thys", "gal", "rion", "bor", "sha", "quil", "den", "pos", "wyn", "ket"];
    /// <summary>A made-up name for each system, different inside a galaxy of up to 256; larger ones add a number.</summary>
    public static string SystemName(ulong seed, int i) { int k = (int)((ulong)(i * 77 + 13) + seed % 256) & 255; return Heads[k & 15] + Tails[k >> 4] + (i > 255 ? " " + (i / 256 + 1) : ""); }

    public static string? News(Snapshot s, WorldEvent e)
    {
        string key = "ev." + e.Kind; if (!All.ContainsKey(key)) return null;
        string system = e.Kind is EventKind.Claimed or EventKind.SystemTaken ? SystemName(s.Seed, e.A) : "";
        return Get(key, Empire(s, e.Empire), system, e.Kind is EventKind.WarDeclared or EventKind.PeaceSigned ? Empire(s, e.A) : "", e.B >= 0 ? Empire(s, e.B) : "");
    }
}
