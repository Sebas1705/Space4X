using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>A short film of the whole game. Record it with tools/demo.py, which keeps only the clips that this prints.</summary>
public partial class Main
{
    private Label _caption = null!; private int _clips;
    private bool Filming => _clips >= int.Parse(Arg("--from", "0")) && _clips < int.Parse(Arg("--to", "999"));

    /// <summary>Films for some seconds of the film, at the pace of the clock, with the camera turning.</summary>
    /// <param name="year">The clip ends in this year, whatever the speed of the computer.</param>
    /// <param name="bare">Only space, without the interface.</param>
    private async Task Clip(string text, double seconds, bool bare = true, float turn = .05f, float closer = 1, int year = 0)
    {
        bool film = Filming; _clips++; if (!film) { if (year > 0) { _host.Speed = 4; await Until(() => Now.Day >= year * 360, "the years go by", 60); } return; }
        _bar.Visible = _side.Visible = !bare; _warnings.Visible = !bare; _caption.Text = text; _caption.Visible = text.Length > 0; WriteTexts(); await Frames(8); int fps = Math.Max(1, (int)Math.Round(1 / GetProcessDeltaTime())), n = (int)(seconds * fps); ulong from = Time.GetTicksUsec(); int first = Engine.GetFramesDrawn(), day = Now.Day; /* cards animate their own color, so another layer hides them */ uint layer = bare ? 2u : 1u; _back.VisibilityLayer = _find.VisibilityLayer = _alert.VisibilityLayer = _status.VisibilityLayer = layer; GetViewport().CanvasCullMask = 1;
        for (int i = 0; i < n; i++)
        {
            _status.Visible = false; if (year > 0) _host.Speed = Now.Day < day + (year * 360 - day) * (i + 1) / n ? 4 : 1; if (bare) { _alert.Visible = false; _find.Visible = false; } _map.Turn(turn / fps); _map.Closer(Mathf.Pow(closer, 1f / n)); await Frames(1);
            long early = (long)(from + (ulong)((i + 1) * 1e6 / fps)) - (long)Time.GetTicksUsec(); if (early > 1000) OS.DelayUsec((int)early); // the simulation runs on the clock
        }
        GD.Print($"CLIP {first} {Engine.GetFramesDrawn()} {text}"); _caption.Visible = false;
    }

    private async Task Demo()
    {
        try
        {
            var size = Arg("--size", "1920x1080").Split('x').Select(int.Parse).ToArray(); GetWindow().Size = new Vector2I(size[0], size[1]); Texts.Language = Arg("--language", "es"); bool es = Texts.Language == "es"; string T2(string en, string spanish) => es ? spanish : en;
            var over = new CanvasLayer { Layer = 20 }; AddChild(over); over.AddChild(_caption = new Label { Visible = false, Position = new Vector2(40, 0) }); _caption.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.Minsize, 44); _caption.GrowVertical = GrowDirection.Begin;
            _caption.AddThemeFontOverride("font", Skin.Head); _caption.AddThemeFontSizeOverride("font_size", 30); _caption.AddThemeColorOverride("font_color", Skin.Title); _caption.AddThemeStyleboxOverride("normal", Skin.Plate(new Color("10131f", .86f), Skin.Brass, 10, 22, 12));
            async Task Calm() { _find.Visible = false; CloseFind(false); _host.Alerts.Clear(); _alert.Visible = false; await Frames(4); } async Task Painted() { if (!Filming) return; await Frames(20); await Until(() => _map.Painter.Idle, "painted"); await Frames(20); }
            async Task Rest(double seconds) { if (Filming) await Settle(seconds); }
            void Page(Tab tab) { SetTab(tab); WriteTexts(); _scroll.ScrollVertical = 0; }

            // The menu, and a new game
            await Frames(20); _menu.Pick(0); await Rest(1.5); await Clip("", 2.5, bare: false, turn: 0); foreach (int k in new[] { 1, 2, 3 }) { _menu.Pick(k); await Clip(T2("Four species, each with a rule of its own", "Cuatro especies, cada una con su propia regla"), 1.6, bare: false, turn: 0); }
            _host.AutoPause = false; StartGame(new Setup(337), true); _host.Delegate(Duties.All & ~Duties.Finds, true); await Until(() => Now.Human == 0 && Now.Seed == 337 && Now.Day < 100, "a game"); int home = Now.Me!.Capital; _host.Speed = 1; _map.Enter(home); await Painted(); await Clip(T2("Every system is a living place in 3D", "Cada sistema es un lugar vivo en 3D"), 5, turn: .10f, closer: 1.25f);
            _map.Follow(_map.Near.Main(Now)!.Planet); await Rest(2); await Clip(T2("Your first world", "Tu primer mundo"), 4, turn: .10f);

            // Decades go by
            _map.Leave(); await Frames(10); _map.ResetView(); await Rest(1); await Calm(); await Clip(T2("Four empires grow at the same time", "Cuatro imperios crecen a la vez"), 8, turn: .02f, year: 36); _host.Speed = 0;

            // Something is found
            _map.Leave(); await Calm(); int at = -1; await Stage(w =>
            {
                at = Enumerable.Range(0, w.Systems.Count).Where(s => w.Systems[s].Owner == 0 && s != home && !w.Dwellers.Exists(d => d.System == s)).MinBy(s => w.JumpsFromCapital(0, s)); int def = Array.FindIndex(C.Finds, f => f.Id == "broken_ring");
                w.Empires[0].Finds.Clear(); w.Empires[0].Seen[def] = true; w.Empires[0].Finds.Add(new Find { System = at, Def = def, Open = true, Until = w.Day + 300 });
            }); await Calm(); VisitFind(at); await Painted(); await Rest(1.5); await Clip(T2("Explorers find things that ask for a decision", "Los exploradores encuentran cosas que piden una decisión"), 4, turn: .12f); OpenFind(at); await Frames(20); await Clip(T2("Explorers find things that ask for a decision", "Los exploradores encuentran cosas que piden una decisión"), 4.5, bare: false);
            _host.Delegate(Duties.All, true); await Calm();

            await Calm(); _host.Speed = 0; _host.Delegate(Duties.All, false); await Until(() => Now.Duties == 0, "all is ours");
            await Stage(w => { foreach (var e in w.Empires) { Array.Clear(e.AtWar); foreach (int r in new[] { 0, 1, 2 }) e.Stock[r] = 1_800_000; } for (int e = 1; e < w.Empires.Count; e++) w.Empires[0].Met[e] = w.Empires[e].Met[0] = true; foreach (var s in w.Systems) s.SiegeBy = -1; for (int s = 0; s < w.Systems.Count; s++) w.Empires[0].Surveyed[s] = true; }); home = Now.Me!.Capital; await Calm(); _host.Speed = 0;

            // Ruling
            _map.Enter(home); await Painted(); Page(Tab.Colonies); await Rest(1); await Clip(T2("Build your worlds, or appoint governors", "Construye tus mundos o nombra gobernadores"), 3.5, bare: false);
            Page(Tab.Research); await Rest(1); await Clip(T2("Research: choose a school, the other one closes", "Investigación: elige una escuela y la otra se cierra"), 4, bare: false); Page(Tab.Advisors); await Rest(1); await Clip(T2("A council of people with talents and quarrels", "Un consejo de personas con talentos y rencillas"), 4, bare: false);
            int rival = Now.Empires.First(e => e.Id > 0 && e.Alive).Id; Page(Tab.Empires); OpenMeeting(rival, Now.Empires[rival].Capital); await Frames(40); await Clip(T2("Rivals with a character of their own", "Rivales con carácter propio"), 4.5, bare: false); await Calm();
            OpenDeal(rival, true, new(Ware.Power, 300), new(Ware.Ore, 300)); await Frames(40); await Clip(T2("Everything can be put on the scales", "Todo se puede poner en la balanza"), 4, bare: false); await Calm();

            // Who else is there
            _host.Speed = 1; if (Now.Moot.Seat >= 0) { _map.VisitMoot(Now.Moot.Seat); await Painted(); await Rest(1.5); await Clip(T2("The Moot votes on laws for everybody", "La Asamblea vota leyes para todos"), 4.5, turn: .12f); }
            foreach (var (kind, text) in new[] { (DwellerKind.Folk, T2("Peoples without ships, to befriend or to conquer", "Pueblos sin naves: hazte amigo suyo o conquístalos")), (DwellerKind.Raiders, T2("Raiders who rob whoever is unguarded", "Saqueadores que roban a quien no se protege")), (DwellerKind.Guardian, T2("Guardians of places worth having", "Guardianes de lugares valiosos")) })
                if (Now.Dwellers.FirstOrDefault(d => DwellerTexts.Kind(d) == kind && d.Known) is { } d) { _map.VisitDweller(d.System); await Painted(); await Rest(1.5); await Clip(text, 3.5, turn: .14f); }

            // War
            await Stage(w => { w.Fleets.RemoveAll(f => f.System == home || f.Owner == 0); Enemies(w, rival); Put(w, 0, home, 30, 18, 12); Put(w, rival, home, 28, 18, 8); }); await Calm(); _map.Enter(home); await Painted(); _host.Speed = 1; _map.Approach(); await Rest(1.2); await Clip(T2("Battles with needles, arcs and aegis", "Batallas de agujas, arcos y égidas"), 7, turn: .10f);

            // The duskwings
            _host.Speed = 0; await Stage(w => { foreach (var e in w.Empires) Array.Clear(e.AtWar); w.Fleets.RemoveAll(f => f.System == home); int nest = Enumerable.Range(0, w.Systems.Count).Where(s => !w.Systems[s].Planets.Exists(p => w.Planets[p].Colony >= 0) && !w.Dwellers.Exists(d => d.System == s)).MaxBy(s => w.JumpsFromCapital(0, s)); w.Swarm.Stage = (int)SwarmStage.Stirring; w.Swarm.Nest = nest; w.Swarm.Since = w.Day - C.Rules.SwarmWarn + 3; }); await Calm();
            _host.Speed = 1; await Until(() => Now.Swarm?.Stage == SwarmStage.Awake, "they wake"); await Calm(); _host.Speed = 1; _map.VisitSwarm(Now.Swarm!.Nest); await Painted(); await Rest(2); await Clip(T2("Around year 100 the duskwings wake and drink the stars", "Hacia el año 100 despiertan las alanoches y se beben las estrellas"), 6, turn: .12f);

            // The end
            _host.Speed = 0; await Stage(w =>
            {
                w.Swarm.Stage = (int)SwarmStage.Over; w.Swarm.Flocks.Clear(); foreach (var s in w.Systems) { s.Dim = 0; s.SiegeBy = -1; } var e = w.Empires[0]; var far = w.Systems[home]; e.Work = new Work { At = home, Stage = (int)WorkPart.Opening, Since = w.Day, Paid = true, Held = C.Rules.HoldDays * 7 / 10 };
                e.Work.Anchors.AddRange(Enumerable.Range(0, w.Systems.Count).Where(s => w.JumpsFromCapital(0, s) >= C.Rules.AnchorJumps && !w.Empires.Exists(x => w.SystemOf(x.Capital) == s)).OrderBy(s => w.Systems[s].Owner == 0 ? 0 : 1).ThenBy(s => w.JumpsFromCapital(0, s)).Take(C.Rules.WorkAnchors)); foreach (int s in e.Work.Anchors) w.Systems[s].Owner = 0;
            }); await Calm(); GD.Print($"end: year {Now.Day / 360}, {Now.Me!.Systems} systems, capital {Now.Me.Capital}, home {home} of {Now.Systems[home].Owner}, anchors {Now.Me.Work.Anchors.Length}"); _host.Speed = 1; _map.VisitAnchor(Now.Me!.Work.Anchors[0]); await Painted(); await Rest(1.5); await Clip(T2("The Threshold: its anchors pull at the ring…", "El Umbral: sus anclas tiran del anillo…"), 4.5, turn: .12f);
            _map.Enter(home); await Painted(); await Rest(4); await Clip(T2("…and the way out has to stay open for six years", "…y la salida tiene que seguir abierta seis años"), 6.5, turn: .10f, closer: 1.3f);
            _host.Speed = 0; int asks = Now.Empires.Last(e => e.Id > 0 && e.Alive).Id; await Stage(w => { w.Empires[0].Work = new(); var k = w.Empires[asks].Work = new Work { At = w.SystemOf(w.Empires[asks].Capital), Stage = (int)WorkPart.Leave, Since = w.Day }; }); await Calm(); OpenLeave(asks); await Frames(50); await Clip(T2("If a rival builds it, you say yes or no", "Si lo levanta un rival, tú dices sí o no"), 4.5, bare: false); await Calm();
            await Stage(w => { w.Empires[asks].Work = new(); w.Empires[0].Reign = C.Rules.HoldDays / 2; int have = w.Systems.Count(x => x.Owner == 0); foreach (int s in Enumerable.Range(0, w.Systems.Count).OrderBy(s => w.JumpsFromCapital(0, s))) if (have * 100 < w.Systems.Count * 58 && w.Systems[s].Owner != 0 && !w.Empires.Exists(e => e.Alive && w.SystemOf(e.Capital) == s)) { w.Systems[s].Owner = 0; foreach (int p in w.Systems[s].Planets) if (w.Planets[p].Colony >= 0) w.Colonies[w.Planets[p].Colony].Owner = 0; have++; } });
            await Calm(); _map.Enter(home); await Painted(); await Rest(1); _host.Speed = 1; await Clip(T2("Or rule the galaxy and keep the crown", "O domina la galaxia y conserva la corona"), 4, turn: .12f); _map.Leave(); await Frames(10); _map.ResetView(); await Rest(1); await Clip("Space4X 0.23.0", 5, turn: .03f, closer: 1.15f);
        }
        catch (Exception e) { GD.PrintErr(e); _bad++; }
        _host.Dispose(); System.IO.Directory.Delete(_folder, true); Quit(_bad > 0 ? 1 : 0);
    }
}
