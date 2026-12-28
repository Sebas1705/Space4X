using System.Globalization;
using System.Diagnostics;
using Space4X.Ai;
using Space4X.Sim;

namespace Space4X.Runner;

/// <summary>Headless games. Every check exits with 1 when its criterion is not met.</summary>
public static class Program
{
    private const int Year = 360;

    public static int Main(string[] args)
    {
        string mode = args.Length > 0 && !args[0].StartsWith('-') ? args[0] : "run";
        int Arg(string name, int fallback) { int i = Array.IndexOf(args, "--" + name); return i >= 0 && i + 1 < args.Length ? int.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture) : fallback; }
        var content = Content.FromFile(Path.Combine(AppContext.BaseDirectory, "content", "core.json"));
        int games = Arg("games", 1), years = Arg("years", 200), systems = Arg("systems", 100), empires = Arg("empires", 4), seed = Arg("seed", 1), threads = Arg("threads", Math.Max(1, Environment.ProcessorCount / 4));
        var many = new ParallelOptions { MaxDegreeOfParallelism = threads };
        switch (mode)
        {
            case "run": return Run(); case "save-key": Console.WriteLine(Space4X.Host.SimHost.SaveKey(Space4X.Host.SimHost.LoadContent())); return 0;
            case "delegation": return Delegation();
            case "fleets": return FleetTest();
            case "banners": return BannerTest();
            case "ships": return ShipTest();
            case "finds": return Finds(); case "stories": return Telling.Run(content, games, seed, systems, empires, many); case "dwellers": return Neighbouring.Run(content, games, seed, systems, empires, many);
            case "peace": return Peace(); case "seat": return Peace(false);
            case "research": return Research();
            case "schools": return Schools();
            case "regions": return Regions();
            case "species": return Species();
            case "bench": return Bench();
            case "leaders": return Leading.Report(seed, games, years, systems, empires, threads, content);
            case "glow": return Leading.Glows(seed, games, years, systems, empires, threads, content);
            case "people": return Table.Report(seed, games, years, systems, empires, threads, content);
            case "wars": return Warring.Report(content, seed, games, years, systems, empires, threads, args.Contains("--whole"));
            case "pasts": return Remembering.Report(content, seed, games, args.Contains("--years") ? years : 80, systems, empires, threads);
            case "states": return Ruling.Report(seed, games, years, systems, empires, threads, content);
            case "bargains": return Dealing.Report(seed, games, years, systems, empires, threads, content);
            case "tempers": return Dispositions.Report(seed, games, years, systems, empires, threads, content);
            case "guide": return Following.Report(seed, games, years, systems, empires, threads, args.SkipWhile(a => a != "--without").Skip(1).FirstOrDefault()?.Split(',') ?? []);
            case "natures": return Building.Report(content, Building.Plain(Path.Combine(AppContext.BaseDirectory, "content", "core.json")), seed, games, args.Contains("--years") ? years : 80, systems, empires, threads);
            case "ends": return Ending.Report(seed, games, years, threads, content);
            case "sounds": return Listening.Report(args.SkipWhile(a => a != "--out").Skip(1).FirstOrDefault(), seed, games);
            default: Console.Error.WriteLine("Modes: run, delegation, fleets, banners, ships, finds, peace, research, schools, regions, species, wars, bench, sounds, guide, leaders, glow, people, states, pasts, bargains, tempers, seat, stories, natures, ends. Options: --games --years --systems --empires --seed --threads, and for guide --without step,step"); return 2;
        }

        int Run()
        {
            var lines = new string[games]; int bad = 0; var ends = new (int Year, int Way)[games]; int begun = 0, lost = 0;
            Parallel.For(0, games, many, g =>
            {
                var problems = new List<string>(); int won = 0, stuck = 0, taken = 0, late = 0, wars = 0; World? w = null; var dry = new HashSet<int>();
                try
                {
                    w = new World(content, new Setup((ulong)(seed + g), systems, empires));
                    var bots = Game.Bots(empires); var owner = w.Systems.Select(s => s.Owner).ToArray(); var war = new bool[empires * empires];
                    var at = new int[empires]; Array.Fill(at, -1);
                    Game.Play(w, bots, years * Year, x =>
                    {
                        if (x.Day % 30 != 0) return;
                        for (int i = 0; i < empires; i++) if (x.Empires[i].Work.At is var now && now != at[i]) { if (x.Winner < 0) { if (at[i] < 0) Interlocked.Increment(ref begun); else Interlocked.Increment(ref lost); } at[i] = now; }
                        if (won == 0 && x.Winner >= 0) { won = x.Day / Year; ends[g] = (won, x.WonBy); }
                        for (int s = 0; s < owner.Length; s++) { if (owner[s] >= 0 && x.Systems[s].Owner >= 0 && owner[s] != x.Systems[s].Owner) { taken++; if (x.Day > (years - 50) * Year) late++; } owner[s] = x.Systems[s].Owner; }
                        for (int a = 0; a < empires; a++) for (int b = a + 1; b < empires; b++) { bool now = x.AtWar(a, b); if (now && !war[a * empires + b]) wars++; war[a * empires + b] = now; }
                        if (x.Day % Year != 0) return;
                        problems.AddRange(x.Problems().Select(p => $"day {x.Day}: {p}"));
                        // Blocked: no ore, no ore income and nothing under way.
                        for (int i = 0; i < x.Empires.Count; i++) { var e = x.Empires[i]; if (!(e.Alive && e.Stock[(int)Res.Ore] < 1000 && e.Income[(int)Res.Ore] <= 0)) dry.Remove(i); else if (!dry.Add(i)) { stuck++; if (Environment.GetEnvironmentVariable("WHY") is not null) Console.WriteLine($"seed {seed + g} year {x.Day / Year} empire {i} {(Temper)e.Temper} species {e.Species} parent {e.Parent} stock {string.Join("/", e.Stock)} income {string.Join("/", e.Income)} systems {x.Systems.Count(s => s.Owner == i)} colonies {x.Colonies.Count(c => c.Owner == i)} fleets {x.Fleets.Where(f => f.Owner == i).Sum(x.FleetSize)} wars {e.AtWar.Count(a => a)}"); } } // twice in a row: it does not come out by itself
                    });
                }
                catch (Exception e) { problems.Add($"day {w?.Day}: {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
                if (w is null) { lines[g] = $"seed {seed + g} FAILED {problems[0]}"; Interlocked.Increment(ref bad); return; }
                bool ok = problems.Count == 0 && stuck == 0; if (!ok) Interlocked.Increment(ref bad);
                var own = Enumerable.Range(0, w.Empires.Count).Select(i => w.Systems.Count(s => s.Owner == i));
                lines[g] = $"seed {seed + g,4} {(ok ? "ok    " : "FAILED")} systems {string.Join('/', own),-14} pop {w.Colonies.Sum(c => c.Population) / 1000,5} colonies {w.Colonies.Count,3} techs {string.Join('/', w.Empires.Select(e => e.Techs.Sum())),-12} wars {wars,3} taken {taken,4} (last 50 years {late,3}) winner {w.Winner,2} year {won,3} sum {w.Checksum():X16}"
                    + (stuck > 0 ? $" stuck {stuck}" : "") + (problems.Count > 0 ? $" problems {problems.Count}: {problems[0]}" : "");
            });
            foreach (var l in lines) Console.WriteLine(l);
            foreach (int way in new[] { 0, 1 }) { var y = ends.Where(e => e.Year > 0 && e.Way == way).Select(e => e.Year).Order().ToArray(); Console.WriteLine($"won by {(Victory)way,-11}{y.Length * 100 / games,3} %, years {(y.Length > 0 ? $"{y[0]} / {y[y.Length / 2]} / {y[^1]}" : "-")} (first / median / last)"); }
            Console.WriteLine($"thresholds begun {begun}, lost to an enemy {lost}");
            Console.WriteLine($"{games - bad} of {games} games of {years} years finished without problems"); return bad == 0 ? 0 : 1;
        }

        // The same peaceful empires twice: once ordering everything, once through governors.
        int Delegation()
        {
            var ratio = new long[games];
            Parallel.For(0, games, many, g =>
            {
                long Score(bool delegated)
                {
                    var w = new World(content, new Setup((ulong)(seed + g), systems, empires));
                    Game.Play(w, Game.Bots(empires, new Style(Delegate: delegated, Peaceful: true, Pacts: false, Work: false)), years * Year);
                    long total = w.Colonies.Sum(c => c.LastOutput.Sum());
                    foreach (var e in w.Empires) for (int t = 0; t < e.Techs.Length; t++) total += e.Techs[t] * 5000L;
                    return total;
                }
                ratio[g] = Score(true) * 100 / Score(false);
            });
            Array.Sort(ratio); long mean = ratio.Sum() / games;
            Console.WriteLine($"delegated / direct output after {years} years over {games} seeds: mean {mean} %, worst {ratio[0]} %, best {ratio[^1]} %"); return mean >= 80 ? 0 : 1;
        }

        // Two equal empires grow in peace until year 40 and then fight one war of five years; they differ only in how they group their ships.
        // Every seed is played from both sides, so a better start does not count. The war is decided by who holds more systems than before.
        int FleetTest()
        {
            int pile = 0, split = 0, even = 0;
            Parallel.For(0, games * 2, many, g =>
            {
                int side = g % 2, start = 40 * Year;
                var w = new World(content, new Setup((ulong)(seed + g / 2), systems, 2));
                Game.Play(w, Game.Bots(2, new Style(Peaceful: true, Pacts: false)), start);
                int before = w.Systems.Count(s => s.Owner == side) - w.Systems.Count(s => s.Owner == 1 - side);
                w.Submit(new Command(CommandKind.DeclareWar, side, 1 - side));
                Game.Play(w, [new Bot(0, new Style(Concentrate: side == 0, Pacts: false)), new Bot(1, new Style(Concentrate: side == 1, Pacts: false))], start + 5 * Year);
                int gain = w.Systems.Count(s => s.Owner == side) - w.Systems.Count(s => s.Owner == 1 - side) - before;
                if (Math.Abs(gain) <= 2) Interlocked.Increment(ref even); else if (gain > 0) Interlocked.Increment(ref pile); else Interlocked.Increment(ref split);
            });
            int share = pile * 100 / Math.Max(1, pile + split);
            Console.WriteLine($"one war of five years: single pile won {pile}, several fleets won {split}, even {even}: the pile wins {share} % of the decided wars"); return share <= 60 ? 0 : 1;
        }

        // The same war as in `fleets`, between an empire that gives every order by hand and one that leads its navy with banners.
        int BannerTest()
        {
            int banners = 0, hand = 0, even = 0; long[] orders = new long[2], calm = new long[2]; long fleetYears = 0, value = 0, other = 0;
            Parallel.For(0, games * 2, many, g =>
            {
                int side = g % 2, start = 40 * Year; var ways = new[] { new Style(Peaceful: true, Pacts: false, Standing: side == 0), new Style(Peaceful: true, Pacts: false, Standing: side == 1) };
                var w = new World(content, new Setup((ulong)(seed + g / 2), systems, 2)); foreach (var e in w.Empires) e.Temper = 0; /* two ways for a player to give orders, and a player has no character */ Game.Play(w, [new Bot(0, ways[0]), new Bot(1, ways[1])], start);
                int Lead() => w.Systems.Count(s => s.Owner == side) - w.Systems.Count(s => s.Owner == 1 - side);
                bool Naval(CommandKind k) => k is CommandKind.BuildShip or CommandKind.Move or CommandKind.Merge or CommandKind.Split or CommandKind.RaiseBanner or CommandKind.PlanBanner or CommandKind.OrderBanner or CommandKind.DropBanner;
                int before = Lead(); Interlocked.Add(ref value, Bot.Strength(w, side)); Interlocked.Add(ref other, Bot.Strength(w, 1 - side));
                w.Submit(new Command(CommandKind.DeclareWar, side, 1 - side)); int end = start + 5 * Year;
                Game.Play(w, [new Bot(0, ways[0] with { Peaceful = false }), new Bot(1, ways[1] with { Peaceful = false })], end);
                foreach (var (day, c) in w.Log) if (Naval(c.Kind)) Interlocked.Increment(ref (day > start ? orders : calm)[c.Empire == side ? 0 : 1]);
                if (w.Problems() is { Count: > 0 } p) Console.WriteLine($"seed {seed + g / 2}: {p[0]}");
                Interlocked.Add(ref fleetYears, 5); int gain = Lead() - before;
                if (Math.Abs(gain) <= 2) Interlocked.Increment(ref even); else if (gain > 0) Interlocked.Increment(ref banners); else Interlocked.Increment(ref hand);
            });
            int share = banners * 100 / Math.Max(1, banners + hand); double per = orders[0] / (double)fleetYears, by = orders[1] / (double)fleetYears; int n = games * 2;
            Console.WriteLine($"one war of five years: banners won {banners}, orders by hand won {hand}, even {even}: banners win {share} % of the decided wars");
            Console.WriteLine($"orders to ships in a year of war: {per:0.0} with banners, {by:0.0} by hand; in a year of peace {calm[0] / 40.0 / n:0.0} and {calm[1] / 40.0 / n:0.0}");
            Console.WriteLine($"navy when the war begins: {value * 100 / Math.Max(1, other)} % of the other one"); return share is >= 40 and <= 65 && per < 10 ? 0 : 1;
        }

        // Four empires that differ only in the ships they build: one type each, and one that answers its enemies with all of them.
        // First, equal prices meet in open space, to see who beats whom.
        int ShipTest()
        {
            int kinds = content.Ships.Length; string Name(int k) => k < kinds ? content.Ships[k].Id : "all";
            int[] Navy(int kind, int size) => Enumerable.Range(0, kinds).Select(t => (kind == t ? size : kind == kinds ? size / kinds : 0) / content.Ships[t].Size).ToArray();
            foreach (int size in new[] { 36, 120 }) for (int a = 0; a <= kinds; a++) for (int b = a + 1; b <= kinds; b++)
            {
                int won = 0, left = 0, days = 0; const int Duels = 40;
                for (int d = 0; d < Duels; d++)
                {
                    var w = new World(content, new Setup((ulong)(seed + d), 40, 2)); int place = w.Systems.FindIndex(s => s.Owner < 0 && s.Lanes.All(l => w.Systems[l].Owner < 0)), first = d % 2;
                    foreach (var (owner, kind) in new[] { (first, a), (1 - first, b) }) w.Fleets.Add(new Fleet { Id = w.NextFleet++, Owner = owner, System = place, Supply = 120, Ships = Navy(kind, size), Damage = new long[kinds] });
                    int day = 0; void Fight() { w.Empires[0].AtWar[1] = w.Empires[1].AtWar[0] = true; foreach (var f in w.Fleets) f.Supply = 120; } // to the end, without hunger or a truce
                    for (Fight(); w.Fleets.Count == 2 && day < 400; day++) { w.Step(); Fight(); }
                    days += day;
                    if (w.Fleets.Count == 1) { bool win = w.Fleets[0].Owner == first; if (win) won++; left += w.FleetSize(w.Fleets[0]) * (win ? 100 : -100) / size; }
                }
                Console.WriteLine($"size {size,3}: {Name(a),-6} against {Name(b),-6} wins {won * 100 / Duels,3} %, keeps {left / Duels,4} % of its ships (below zero: the other one does), {days / Duels} days");
            }
            var wins = new int[kinds + 1]; int[] half = new int[kinds + 1], lead = new int[kinds + 1], alive = new int[kinds + 1], sum = new int[kinds + 1];
            Parallel.For(0, games, many, g =>
            {
                int Kind(int e) => (e + g) % (kinds + 1); var w = new World(content, new Setup((ulong)(seed + g / (kinds + 1)), systems, kinds + 1));
                int Best() => Enumerable.Range(0, kinds + 1).MaxBy(e => w.Systems.Count(s => s.Owner == e));
                Game.Play(w, Enumerable.Range(0, kinds + 1).Select(e => new Bot(e, new Style(Only: Kind(e) < kinds ? Kind(e) : -1))).ToArray(), years * Year, x => { if (x.Day == years * Year / 2) Interlocked.Increment(ref half[Kind(Best())]); });
                if (w.Winner >= 0) Interlocked.Increment(ref wins[Kind(w.Winner)]); Interlocked.Increment(ref lead[Kind(Best())]);
                for (int e = 0; e <= kinds; e++) { if (w.Empires[e].Alive) Interlocked.Increment(ref alive[Kind(e)]); Interlocked.Add(ref sum[Kind(e)], w.Systems.Count(s => s.Owner == e)); }
            });
            for (int k = 0; k <= kinds; k++) Console.WriteLine($"{Name(k),-6} wins {wins[k] * 100 / games,3} %, leads {half[k] * 100 / games,3} % in year {years / 2} and {lead[k] * 100 / games,3} % in year {years}; alive {alive[k] * 100 / games,3} %, systems {sum[k] / (double)games:0.0}");
            return Enumerable.Range(0, kinds).All(k => lead[k] * 100 / games is >= 20 and <= 30) ? 0 : 1;
        }

        int Finds()
        {
            int surveys = 0, found = 0, decade = 10 * Year;
            var opened = new int[(years + 9) / 10]; var alive = new int[opened.Length];
            var chosen = content.Finds.Select(f => new int[f.Choices.Length]).ToArray();
            var bad = content.Finds.Select(f => new int[f.Choices.Length]).ToArray();
            var wins = new int[3];
            foreach (var style in new[] { Answers.Best, Answers.Random, Answers.Last })
            {
                Parallel.For(0, games, many, g =>
                {
                    int me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires));
                    var bots = Game.Bots(empires);
                    if (style != Answers.Best)
                    {
                        bots[me] = new Bot(me, new Style(Finds: style)); Game.Play(w, bots, years * Year);
                    }
                    else
                    {
                        var known = new bool[systems]; var all = bots.ToList();
                        void Remember(Empire e) { for (int s = 0; s < systems; s++) known[s] |= e.Surveyed[s]; }
                        foreach (var e in w.Empires) Remember(e);
                        while (w.Day < years * Year)
                        {
                            int d = w.Day / decade;
                            if (w.Day % decade == 0) Interlocked.Add(ref alive[d], w.Empires.Count(e => e.Alive));
                            Game.Join(w, all); foreach (var b in all) b.Act(w);
                            foreach (var x in w.Events) if (x.Kind == EventKind.Decided) Remember(w.Empires[x.Empire]);
                            w.Step();
                            foreach (var x in w.Events)
                            {
                                if (x.Kind == EventKind.Surveyed && !known[x.A]) { Interlocked.Increment(ref surveys); if (w.Events.Any(y => y.Kind == EventKind.Found && y.Empire == x.Empire && y.A == x.A)) Interlocked.Increment(ref found); }
                                if (x.Kind == EventKind.Found) Interlocked.Increment(ref opened[d]);
                                if (x.Kind == EventKind.Decided) { Interlocked.Increment(ref chosen[x.B / 100][x.B % 100 / 2]); if (x.B % 2 == 1) Interlocked.Increment(ref bad[x.B / 100][x.B % 100 / 2]); }
                            }
                            foreach (var e in w.Empires) Remember(e);
                            w.Events.Clear(); w.Log.Clear();
                        }
                    }
                    int Held(int e) => w.Systems.Count(s => s.Owner == e); int mine = Held(me);
                    if (mine > 0 && Enumerable.Range(0, w.Empires.Count).All(e => Held(e) <= mine)) Interlocked.Increment(ref wins[(int)style]);
                });
            }
            int share = surveys == 0 ? 0 : found * 100 / surveys; double[] each = [.. opened.Select((n, d) => n / (double)Math.Max(1, alive[d]))];
            Console.WriteLine($"first surveys with a find: {share} % of {surveys}\nfinds for each living empire, by decade: {string.Join("  ", each.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}");
            for (int f = 0; f < chosen.Length; f++) { int all = Math.Max(1, chosen[f].Sum()); Console.WriteLine($"  {content.Finds[f].Id,-16}{chosen[f].Sum(),6}  {string.Join("   ", content.Finds[f].Choices.Select((c, i) => $"{c.Id} {chosen[f][i] * 100 / all} %" + (c.Bad is null ? "" : $" (wrong {bad[f][i] * 100 / Math.Max(1, chosen[f][i])} %)")))}"); }
            Console.WriteLine($"holds most systems at the end, of {games} games: best answers {wins[0]}, random {wins[1]}, always the last {wins[2]}");
            return share is >= 25 and <= 41 && each.Length >= 4 && each[3] >= 1 ? 0 : 1;
        }

        // One empire that never declares a war, among empires that do.
        int Peace(bool calm = true)
        {
            int marks = years / 50; var led = new int[marks]; var alive = new int[marks]; var share = new long[marks]; var ended = new int[games]; int own = 0;
            Parallel.For(0, games, many, g =>
            {
                int me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires, Player: me));
                var bots = Game.Bots(empires); if (calm) bots[me] = new Bot(me, new Style(Peaceful: true));
                Game.Play(w, bots, marks * 50 * Year, x =>
                {
                    if (ended[g] == 0 && x.Winner >= 0) { ended[g] = x.Day / Year; if (x.Winner == me) Interlocked.Increment(ref own); }
                    if (x.Day % (50 * Year) != 0) return;
                    int m = x.Day / (50 * Year) - 1; int Held(int e) => x.Systems.Count(s => s.Owner == e); int mine = Held(me);
                    if (x.Empires[me].Alive) Interlocked.Increment(ref alive[m]); Interlocked.Add(ref share[m], mine * 100 / systems);
                    if (mine > 0 && Enumerable.Range(0, x.Empires.Count).All(e => Held(e) <= mine)) Interlocked.Increment(ref led[m]);
                });
            });
            for (int m = 0; m < marks; m++) Console.WriteLine($"year {(m + 1) * 50,3}: the peaceful empire is alive in {alive[m] * 100 / games} %, leads in {led[m] * 100 / games} %, holds {share[m] / games} % of the galaxy");
            var won = ended.Where(y => y > 0).Order().ToArray(); Console.WriteLine($"games with a winner {won.Length * 100 / games} %, half of them before year {(won.Length > 0 ? won[won.Length / 2] : 0)}; the peaceful empire wins {own * 100 / games} %");
            int fair = own * 100 / games; return fair is >= 15 and <= 35 ? 0 : 1; // one empire of four: 25 is fair, and luck moves 100 games by about 5
        }

        // The same empire in the same galaxy, once for each way to choose its research; the others always choose well.
        int Research()
        {
            var styles = Enum.GetValues<Studies>(); var first = new string[games]; int mid = 50 * Year; var output = new long[styles.Length, games]; var levels = new long[styles.Length]; var lands = new long[styles.Length]; var led = new int[styles.Length]; var won = new int[styles.Length];
            Parallel.For(0, games * styles.Length, many, i =>
            {
                int g = i / styles.Length, k = i % styles.Length, me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires));
                var bots = Game.Bots(empires); bots[me] = new Bot(me, new Style(Techs: styles[k]));
                Game.Play(w, bots, mid); if (k == 0) first[g] = string.Join(" > ", w.Log.Where(x => x.Command.Kind == CommandKind.Research && x.Command.Empire == me).Take(3).Select(x => content.Techs[x.Command.A].Id)); output[k, g] = Output(w, me); Interlocked.Add(ref levels[k], w.TechLevels(me)); Interlocked.Add(ref lands[k], w.Holds(me));
                if (years * Year <= mid) return;
                Game.Play(w, bots, years * Year); if (w.Winner == me) Interlocked.Increment(ref won[k]); int mine = w.Holds(me);
                if (mine > 0 && Enumerable.Range(0, w.Empires.Count).All(e => w.Holds(e) <= mine)) Interlocked.Increment(ref led[k]);
            });
            var openings = first.GroupBy(x => x).OrderByDescending(x => x.Count()).ToArray(); Console.WriteLine($"openings of the best choice (first 3): {openings.Length} kinds in {games} games, the most common {openings[0].Count() * 100 / games} %: {openings[0].Key}");
            Console.WriteLine($"first of all: {string.Join(", ", first.GroupBy(x => x.Split(' ')[0]).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count() * 100 / games} %"))}");
            long[] Ratio(int k) => [.. Enumerable.Range(0, games).Select(g => output[k, g] * 100 / Math.Max(1, output[0, g])).Order()];
            for (int k = 0; k < styles.Length; k++) { var r = Ratio(k); Console.WriteLine($"{styles[k],-9} year 50: output {Enumerable.Range(0, games).Sum(g => output[k, g]) * 100 / Enumerable.Range(0, games).Sum(g => output[0, g]),3} % of the best choice (median {r[games / 2]} %, behind in {r.Count(x => x < 100) * 100 / games} %), levels {levels[k] / games,2}, systems {lands[k] / games,2}; year {years}: leads {led[k] * 100 / games,2} %, won {won[k] * 100 / games,2} %"); }
            return Ratio((int)Studies.Random)[games / 2] <= 90 ? 0 : 1;
        }

        // Which schools the bots choose, and how one empire does when it may not take a certain one: both sides of every choice must be worth something.
        int Schools()
        {
            var schools = Enumerable.Range(0, content.Techs.Length).Where(t => content.Techs[t].IsSchool).ToArray(); int runs = schools.Length + 1, mid = Math.Min(100, years) * Year;
            var taken = new int[content.Techs.Length]; var year = new long[content.Techs.Length]; var had = Enumerable.Range(0, games * empires).Select(_ => new HashSet<int>()).ToArray(); var led = new int[runs]; var output = new long[runs]; var all = new long[runs];
            Parallel.For(0, games * runs, many, i =>
            {
                int g = i / runs, k = i % runs, me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); var bots = Game.Bots(empires);
                if (k < schools.Length) bots[me] = new Bot(me, new Style(Avoid: content.Rival[schools[k]])); // so it can only take this one
                Game.Play(w, bots, years * Year, x =>
                {
                    if (x.Day == mid) for (int e = 0; e < empires; e++) { if (e == me) Interlocked.Add(ref output[k], Output(x, e)); Interlocked.Add(ref all[k], Output(x, e)); }
                    if (k == schools.Length && x.Day % Year == 0) foreach (int s in schools) for (int e = 0; e < empires; e++) if (x.Empires[e].Techs[s] > 0 && !had[g * empires + e].Contains(s)) { had[g * empires + e].Add(s); Interlocked.Increment(ref taken[s]); Interlocked.Add(ref year[s], x.Day / Year); }
                });
                int mine = w.Holds(me); if (mine > 0 && Enumerable.Range(0, w.Empires.Count).All(e => w.Holds(e) <= mine)) Interlocked.Increment(ref led[k]);
            });
            int bad = 0;
            for (int k = 0; k < schools.Length; k++)
            {
                int s = schools[k], both = taken[s] + taken[content.Rival[s]], share = both == 0 ? 0 : taken[s] * 100 / both; if (share is < 15 or > 85) bad++;
                Console.WriteLine($"{content.Techs[s].Id,-16} chosen {share,3} % ({taken[s] * 100 / (games * empires),3} % of the empires, year {(taken[s] == 0 ? 0 : year[s] / taken[s]),3}); with it: {output[k] * 100 / Math.Max(1, all[k]),3} % of the output, leads {led[k] * 100 / games,3} %");
            }
            Console.WriteLine($"free to choose: {output[^1] * 100 / Math.Max(1, all[^1])} % of the output, leads {led[^1] * 100 / games} %"); return bad == 0 ? 0 : 1;
        }

        // Does every long game have an inner crisis, what do the bots answer, and does it matter whether anybody listens?
        int Regions()
        {
            var demands = content.Demands; var chosen = demands.Select(d => new int[d.Answers.Length]).ToArray(); var asked = new int[games]; var warned = new int[games]; var left = new int[games]; var first = new int[games]; var length = new int[games];
            int kept = 0, broken = 0, regions = 0, tension = 0, brought = 0, alive = 0, grown = 0, home = 0, own = 0; var ears = Enum.GetValues<Ears>(); var output = new long[ears.Length]; var gone = new int[ears.Length]; var lands = new long[ears.Length]; var led = new int[ears.Length]; var seen = new long[ears.Length]; var months = new int[ears.Length]; var alone = new long[ears.Length][]; for (int k = 0; k < ears.Length; k++) alone[k] = new long[games];
            Parallel.For(0, games * ears.Length, many, i =>
            {
                int g = i / ears.Length, k = i % ears.Length, me = g % empires; var w = new World(content, new Setup((ulong)(seed + g), systems, empires)); var bots = Game.Bots(empires).ToList(); bots[me] = new Bot(me, new Style(Regions: ears[k]));
                var born = new Dictionary<int, int>(); bool counted = true;
                while (w.Day < years * Year)
                {
                    Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                    if (w.Winner >= 0) counted = false; // a long game ends when somebody wins it
                    foreach (var x in w.Events)
                    {
                        if (x.Kind == EventKind.Seceded && x.B == me) Interlocked.Increment(ref gone[k]);
                        if (k != 0 || !counted) continue;
                        switch (x.Kind)
                        {
                            case EventKind.RegionAsked: asked[g]++; break;
                            case EventKind.RegionWarned: warned[g]++; if (first[g] == 0) first[g] = x.Day / Year; if (x.Empire == me) Interlocked.Increment(ref own); break;
                            case EventKind.RegionAnswered: Interlocked.Increment(ref chosen[x.B / 100][x.B % 100]); break;
                            case EventKind.PromiseKept: Interlocked.Increment(ref kept); break;
                            case EventKind.PromiseBroken: Interlocked.Increment(ref broken); break;
                            case EventKind.Seceded: left[g]++; born[x.Empire] = x.Day; break;
                        }
                    }
                    w.Events.Clear(); w.Log.Clear(); if (counted) length[g] = w.Day / Year;
                    if (w.Day % Year == 0 && w.Day <= 120 * Year) alone[k][g] += Arrived(w, me);
                    if (w.Day % 360 == 0 && w.Empires[me].Regions.Count > 0) { Interlocked.Add(ref seen[k], w.Empires[me].Precedent / 10); Interlocked.Increment(ref months[k]); }
                    if (k == 0 && w.Day == Math.Min(100, years) * Year) foreach (var e in w.Empires) { Interlocked.Add(ref regions, e.Regions.Count); Interlocked.Add(ref tension, e.Regions.Sum(r => r.Tension / 10)); if (e.Alive) Interlocked.Increment(ref home); }
                    if (k == 0) foreach (var (id, day) in born) if (w.Day == day + 20 * Year) { Interlocked.Increment(ref grown); if (w.Empires[id].Alive) Interlocked.Increment(ref alive); else Interlocked.Increment(ref brought); }
                }
                Interlocked.Add(ref output[k], Arrived(w, me)); Interlocked.Add(ref lands[k], w.Holds(me)); int mine = w.Holds(me); if (mine > 0 && Enumerable.Range(0, w.Empires.Count).All(e => w.Holds(e) <= mine)) Interlocked.Increment(ref led[k]);
            });
            int share = warned.Count(n => n > 0) * 100 / games; var when = first.Where(y => y > 0).Order().ToArray();
            Console.WriteLine($"games with an inner crisis before they end: {share} % (the first in year {(when.Length > 0 ? when[when.Length / 2] : 0)}, median); with a secession {left.Count(n => n > 0) * 100 / games} %; the empire under study has {own / (double)games:F1} crises");
            Console.WriteLine($"each game: {asked.Sum() / (double)games:F1} petitions, {warned.Sum() / (double)games:F1} last warnings, {left.Sum() / (double)games:F1} secessions in {length.Sum() / games} years; year 100: {regions / (double)Math.Max(1, home):F1} regions for each empire, tension {tension / Math.Max(1, regions)}");
            for (int d = 0; d < demands.Length; d++) { int n = Math.Max(1, chosen[d].Sum()); Console.WriteLine($"  {demands[d].Id,-7}{chosen[d].Sum(),6}  {string.Join("   ", demands[d].Answers.Select((a, j) => $"{a.Id} {chosen[d][j] * 100 / n} %"))}"); }
            Console.WriteLine($"promises kept {kept}, broken {broken}; new states after twenty years: {alive} of {grown} still there");
            foreach (var e in ears) Console.WriteLine($"{e,-5} loses {gone[(int)e] / (double)games:F1} regions, ends with {lands[(int)e] / games} systems and {output[(int)e] * 100 / Math.Max(1, output[0])} % of the output (the first 120 years together: {alone[(int)e].Sum() * 100 / Math.Max(1, alone[0].Sum())} %, more than the best ears in {Enumerable.Range(0, games).Count(g => alone[(int)e][g] > alone[0][g]) * 100 / games} % of the games), leads in {led[(int)e] * 100 / games} %; precedent {seen[(int)e] / Math.Max(1, months[(int)e])}");
            bool pays = ears.Where(e => e != Ears.Best).All(e => alone[(int)e].Sum() < alone[0].Sum()); if (!pays) Console.WriteLine("FAILED: listening and choosing should be worth more than always saying yes or never");
            return share >= 90 && pays ? 0 : 1;
        }

        // Is every species worth playing, and does its rule show in how its empires look?
        int Species()
        {
            int n = content.Species.Length; var won = new int[n]; var leads = new int[n]; var output = new long[n]; var early = new long[n]; var alive = new int[n]; var land = new long[n]; var colonies = new long[n]; var harsh = new long[n]; var farms = new long[n]; var sites = new long[n]; var crews = new long[n]; var ore = new long[n]; var asked = new long[n]; var gone = new int[n]; int ended = 0;
            Parallel.For(0, games, many, g =>
            {
                // Every four games have the same galaxy, and each species plays once from each place in it.
                var w = new World(content, new Setup((ulong)(seed + g / n), systems, n, g % n)); var bots = Game.Bots(n).ToList(); bool open = true;
                while (w.Day < years * Year)
                {
                    Game.Join(w, bots); foreach (var b in bots) b.Act(w); w.Step();
                    foreach (var x in w.Events) if (x.Empire >= 0 && x.Empire < n) { if (x.Kind == EventKind.RegionAsked) Interlocked.Increment(ref asked[w.Empires[x.Empire].Species]); } else if (x.Kind == EventKind.Seceded && x.B < n) Interlocked.Increment(ref gone[w.Empires[x.B].Species]);
                    if (open && w.Winner >= 0) { open = false; Interlocked.Increment(ref ended); Interlocked.Increment(ref won[w.Empires[w.Winner].Species]); }
                    if (w.Day == 50 * Year) for (int e = 0; e < n; e++) Interlocked.Add(ref early[w.Empires[e].Species], Output(w, e));
                    if (w.Day == 100 * Year) for (int e = 0; e < n; e++)
                    {
                        int s = w.Empires[e].Species; if (w.Empires[e].Alive) Interlocked.Increment(ref alive[s]); Interlocked.Add(ref output[s], Output(w, e)); Interlocked.Add(ref land[s], w.Holds(e)); if (Enumerable.Range(0, w.Empires.Count).All(o => w.Holds(o) <= w.Holds(e))) Interlocked.Increment(ref leads[s]);
                        foreach (var c in w.Colonies) if (c.Owner == e) { Interlocked.Increment(ref colonies[s]); if (w.Planets[c.Planet].Habitability < content.Rules.MinHabitability) Interlocked.Increment(ref harsh[s]); Interlocked.Add(ref farms[s], c.Facilities[content.FacilityFor[(int)Res.Food]]); Interlocked.Add(ref sites[s], c.Built); Interlocked.Add(ref ore[s], c.LastOutput[(int)Res.Ore]); }
                        Interlocked.Add(ref crews[s], w.CrewOre(e));
                    }
                    w.Events.Clear(); w.Log.Clear();
                }
            });
            int bad = 0; long all = Math.Max(1, output.Sum()), young = Math.Max(1, early.Sum());
            for (int s = 0; s < n; s++)
            {
                int share = won[s] * 100 / Math.Max(1, ended); if (share is < 15 or > 35) bad++;
                Console.WriteLine($"{content.Species[s].Id,-7} wins {share,2} %; output {early[s] * 100 / young,2} % in year 50, {output[s] * 100 / all,2} % in year 100; alive {alive[s] * 100 / games,3} %, leads {leads[s] * 100 / games,2} %, systems {land[s] / (double)games:F1}, colonies {colonies[s] / (double)games:F1} ({harsh[s] * 100 / Math.Max(1, colonies[s])} % harsh), farms {farms[s] * 100 / Math.Max(1, sites[s])} % of the sites, crews {crews[s] * 100 / Math.Max(1, ore[s] + crews[s])} % of its ore, petitions {asked[s] / (double)games:F1}, secessions {gone[s] / (double)games:F1}");
            }
            Console.WriteLine($"{ended * 100 / games} % of the games have a winner"); return bad == 0 ? 0 : 1;
        }

        // What reaches the capital: the regions keep a part, and that is the price of being generous with them.
        static long Arrived(World w, int empire) { long n = 0; foreach (var c in w.Colonies) if (c.Owner == empire) n += c.LastOutput.Sum() * (100 - w.KeptAt(w.Planets[c.Planet].System)) / 100; return n; }
        static long Output(World w, int empire) { long n = 0; foreach (var c in w.Colonies) if (c.Owner == empire) n += c.LastOutput.Sum(); return n; }

        int Bench()
        {
            var w = new World(content, new Setup((ulong)seed, systems, empires)); var bots = Game.Bots(empires);
            Game.Play(new World(content, new Setup(99, systems, empires)), bots, 10 * Year); // warm up
            var all = bots.ToList(); var step = new List<double>(); double early = 0, late = 0; long begin = Stopwatch.GetTimestamp();
            while (w.Day < years * Year)
            {
                long t0 = Stopwatch.GetTimestamp(); Game.Join(w, all); foreach (var b in all) b.Act(w); w.Step(); w.Events.Clear();
                double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; step.Add(ms);
                if (w.Day <= years * Year / 4) early += ms; else if (w.Day > years * Year * 3 / 4) late += ms;
            }
            double total = Stopwatch.GetElapsedTime(begin).TotalSeconds; step.Sort();
            double avg = step.Average(), p99 = step[(int)(step.Count * .99)];
            using var m = new MemoryStream(); SaveGame.Write(m, w); m.Position = 0; long t1 = Stopwatch.GetTimestamp(); SaveGame.Read(m, content);
            Console.WriteLine(FormattableString.Invariant($"{systems} systems, {empires} empires, {years} years, bots included: day avg {avg:F4} ms, p99 {p99:F3} ms, max {step[^1]:F2} ms, total {total:F1} s"));
            Console.WriteLine(FormattableString.Invariant($"last quarter / first quarter: {late / early:F2}; colonies {w.Colonies.Count}, fleets {w.Fleets.Count}; save {m.Length / 1024} KB, load {Stopwatch.GetElapsedTime(t1).TotalMilliseconds:F1} ms; checksum {w.Checksum():X16}"));
            return avg <= 2 && p99 <= 10 && total <= 180 ? 0 : 1;
        }
    }
}
