using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Whether a battle can be read: an eye that knows only colours watches it for five seconds, without names or numbers, and says who is winning.</summary>
public partial class Main
{
    /// <summary>What an eye sees of two sides in a picture: the pixels that belong to the battle and have the colour of one of them more than of the other.</summary>
    private static (double A, double B, double Grey) Eye(Image with, Image without, Color a, Color b)
    {
        double na = 0, nb = 0, grey = 0; byte[] x = with.GetData(), y = without.GetData(); float ha = a.H, hb = b.H; static float Apart(float p, float q) { float d = Mathf.Abs(p - q); return Mathf.Min(d, 1 - d); }
        for (int i = 0; i + 2 < x.Length; i += 3)
        {
            if (Math.Abs(x[i] - y[i]) + Math.Abs(x[i + 1] - y[i + 1]) + Math.Abs(x[i + 2] - y[i + 2]) < 60) continue; var c = Color.Color8(x[i], x[i + 1], x[i + 2]);
            if (c.S < .25f || c.V < .2f) { grey++; continue; } float da = Apart(c.H, ha), db = Apart(c.H, hb); if (Mathf.Min(da, db) > .09f) grey++; else if (da < db) na++; else nb++;
        }
        return (na, nb, grey);
    }

    /// <summary>Who is left when the battle is fought to its end with nobody else around, or -1.</summary>
    private int Outcome(World w, int system)
    {
        using var m = new System.IO.MemoryStream(); SaveGame.Write(m, w); m.Position = 0; var c = SaveGame.Read(m, C);
        for (int d = 0; d < 3000; d++) { var left = c.Fleets.Where(f => f.System == system).Select(f => f.Owner).Distinct().ToArray(); if (left.Length == 1) return left[0]; if (left.Length == 0) return -1; foreach (var f in c.Fleets) f.Supply = C.Rules.SupplyDays; c.Step(); }
        return -1;
    }

    /// <summary>The battles of the player and of others, on three screens and in both languages.</summary>
    private async Task Fought()
    {
        await Quiet(); int home = Now.Me!.Capital; SystemStage Stand() => _map.Near; BattleView? Here() => Now.Battles.FirstOrDefault(b => b.System == home);
        async Task Set(params (int Who, int[] Ships)[] navies)
        {
            await Stage(w => { w.Fleets.Clear(); w.Day = 9 * 360; w.Systems[home].SiegeBy = -1; w.Systems[home].Siege = 0; foreach (var e in w.Empires) { Array.Clear(e.AtWar); Array.Clear(e.Pact); e.Goals.Clear(); } foreach (var (who, _) in navies[1..]) foreach (var (a, b) in new[] { (navies[0].Who, who), (who, navies[0].Who) }) { w.Empires[a].AtWar[b] = true; w.Empires[a].Since[b] = w.Day; w.Empires[a].Stake[b] = 50; } foreach (var (who, ships) in navies) Put(w, who, home, [.. ships]); });
            await Visit(home); Say(""); await Until(() => Here() is not null && _board.Visible, "the battle is on the screen");
        }
        async Task Told(string name, Func<string> verdict)
        {
            _host.Speed = 0; await Frames(4); var size = GetWindow().Size; foreach (var s in Screens) foreach (string language in Texts.Languages)
            {
                GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(24); Expect(_board.Verdict == verdict(), $"{name} is told at {s.X} in {language}: {_board.Verdict}"); var r = _board.GetGlobalRect(); var m = _map.GetGlobalRect(); Expect(m.Grow(1).Encloses(r) && !(_back.Visible && _back.GetChildren().OfType<Control>().Any(c => c.GetGlobalRect().Intersects(r))), $"{name} fits at {s.X} in {language}"); await Picture($"{name}-{s.X}-{language}");
            }
            GetWindow().Size = size; Texts.Language = "es"; WriteTexts(); await Frames(6);
        }

        await Set((0, [18, 12, 10]), (1, [9, 7, 4])); Expect(_board.Share > .6f && Here()!.Edge > 0, "the larger share of the bar is ours"); Expect(Stand().ShipsOf(0) > Stand().ShipsOf(1) * 1.5, $"and more ships are drawn for us: {Stand().ShipsOf(0)} and {Stand().ShipsOf(1)}");
        var navies = Stand().Navies.ToDictionary(n => n.Owner, n => _map.PositionOf(n.At)); Expect(navies[0].X < navies[1].X && new Rect2(Vector2.Zero, _map.Size).Grow(-20).HasPoint(navies[0]) && new Rect2(Vector2.Zero, _map.Size).Grow(-20).HasPoint(navies[1]), "the camera sees both, ours on the left like in the bar");
        _host.Speed = 1; await Until(() => Stand().Shots > 3, "both sides shoot", 20); await Settle(1.2); await Told("winning", () => Texts.Get("battle.win")); _host.Speed = 1; await Until(() => Stand().Dying > 0, "ships fall and burn", 40); await Picture("falling"); Expect(Here() is { } h && h.Sides.Sum(x => x.Lost.Sum()) > 0, "and they are counted");
        _host.Speed = 3; await Until(() => Here() is null, "the battle ends", 30); await Until(() => !_board.Visible || Now.Systems[home].SiegeBy >= 0, "and the board goes away"); Expect(Now.Fleets.Where(f => f.From == home && f.From == f.To).All(f => f.Owner == 0), "we have won, as it said"); _host.Speed = 0;

        await Set((0, [6, 3, 2]), (1, [16, 9, 6])); _host.Speed = 1; await Settle(2); _host.Speed = 0; Expect(Here()!.Edge < 0, "the bar leans to them"); await Told("losing", () => Texts.Get("battle.lose"));
        await Set((0, [10, 6, 4]), (1, [10, 6, 4])); Expect(Here()!.Left < BattleTexts.Even || Here()!.Ahead == 0, "equal navies"); await Picture("even");
        await Set((0, [6, 6, 3]), (1, [6, 6, 4]), (2, [7, 3, 3])); Expect(Here()!.Sides.Count(x => x.Camp == 1) == 2 && _board.Verdict == Texts.Get("battle.lose"), "two enemies stand on the same side"); _host.Speed = 1; await Settle(2); _host.Speed = 0; await Picture("three");
        await Set((1, [8, 6, 3]), (2, [5, 3, 2])); _host.Speed = 1; await Settle(2); _host.Speed = 0; await Told("others", () => Texts.Get("battle.other", Texts.Empire(Now, 1)));
        _map.Leave(); _map.Centre(home); await Frames(20); await Picture("map"); _host.Speed = 0;

        await Stage(w => { w.Fleets.Clear(); Enemies(w, 1); Put(w, 1, home, 10, 9, 8); w.Systems[home].SiegeBy = 1; }); await Visit(home); _host.Speed = 1; await Until(() => _board.Visible && _board.Verdict == Texts.Get("battle.siege", Texts.Empire(Now, 1)), "a siege has its own board", 15); _map.Approach(); await Until(() => Stand().Falling > 0 && Stand().Shots > 0, "with shots in the colour of the besieger", 20); await Settle(1); await Picture("siege"); _host.Speed = 0;
        await Stage(w => { w.Fleets.Clear(); w.Systems[home].SiegeBy = -1; w.Systems[home].Siege = 0; }); await Visit(home); Expect(!_board.Visible && Stand().Shots == 0 && Stand().Dying == 0, "in peace nothing is left"); _map.Leave();
    }

    /// <summary>The largest battle that is likely, on the largest screen: it has to stay smooth.</summary>
    private async Task Crowded()
    {
        await Quiet(); int home = Now.Me!.Capital; var size = GetWindow().Size; GetWindow().Size = new Vector2I(2560, 1440);
        await Stage(w => { w.Fleets.Clear(); w.Day = 9 * 360; foreach (int e in new[] { 1, 2, 3 }) Enemies(w, e); foreach (int e in new[] { 0, 0, 0, 1, 1, 2, 3 }) Put(w, e, home, 40, 30, 25); });
        await Visit(home); Say(""); _host.Speed = 1; await Until(() => _board.Visible && _map.Near.Shots > 20, "a huge battle", 20); await Settle(1);
        var ms = new List<double>(); int shots = 0, dying = 0; ulong began = Time.GetTicksUsec(), last = began; while (last - began < 8_000_000) { if (_find.Visible) CloseFind(false); await Frames(1); ulong now = Time.GetTicksUsec(); ms.Add((now - last) / 1000.0); last = now; shots = Math.Max(shots, _map.Near.Shots); dying = Math.Max(dying, _map.Near.Dying); }
        ms.Sort(); Expect(ms.Average() < 16.6, FormattableString.Invariant($"a huge battle takes {ms.Average():F1} ms a frame at 2560x1440, p99 {ms[ms.Count * 99 / 100]:F1} ms, worst {ms[^1]:F1} ms, with {shots} shots and {dying} wrecks at once")); GD.Print(FormattableString.Invariant($"CROWD mean {ms.Average():F1} p99 {ms[ms.Count * 99 / 100]:F1} worst {ms[^1]:F1} shots {shots} wrecks {dying}"));
        CloseFind(false); await Frames(2); await Picture("crowd"); _host.Speed = 0; GetWindow().Size = size; _map.Leave();
    }

    private async Task Readable()
    {
        int group = int.Parse(Arg("--group", "1"), CultureInfo.InvariantCulture), all = int.Parse(Arg("--battles", "10"), CultureInfo.InvariantCulture); var rng = new Random(group * 7919); GetWindow().Size = new Vector2I(1600, 900);
        StartGame(new Setup(15), true); _host.AutoPause = false; _host.NewGame(new Setup(15 + (ulong)group, 100, 8), 0, Duties.None); await Until(() => Now.Systems.Length == 100 && Now.Human == 0, "a galaxy"); _host.Speed = 0; await Until(() => _shown == Now, "shown");
        int right = 0, clear = 0, clearRight = 0; double own = 0, grey = 0;
        for (int k = 0; k < all; k++)
        {
            int a = 0, b = 0, place = 0, winner = -1; double odds = 0; int[] sa = [], sb = [];
            await Stage(w =>
            {
                do
                {
                    a = rng.Next(8); do b = rng.Next(8); while (b == a); do place = rng.Next(100); while (w.Systems[place].Planets.Count == 0 || w.Systems[place].Owner >= 0 || w.DwellerAt(place) >= 0); int[] Ships() { int size = rng.Next(20, 110); var s = new int[3]; while (size > 0) { int t = rng.Next(3); s[t]++; size -= C.Ships[t].Size; } return s; }
                    sa = Ships(); sb = Ships(); w.Fleets.Clear(); w.Day = 9 * 360; foreach (var e in w.Empires) { Array.Clear(e.AtWar); Array.Clear(e.Pact); e.Goals.Clear(); } foreach (var (p, q) in new[] { (a, b), (b, a) }) { w.Empires[p].AtWar[q] = true; w.Empires[p].Since[q] = w.Day; w.Empires[p].Stake[q] = 50; }
                    Put(w, a, place, sa); Put(w, b, place, sb); w.Empires[0].Surveyed[place] = true; winner = Outcome(w, place); double Power(int[] s) => Enumerable.Range(0, 3).Sum(t => s[t] * C.Ships[t].Attack) * (double)Enumerable.Range(0, 3).Sum(t => s[t] * C.Ships[t].Hull); odds = Power(sa) / Power(sb); odds = Math.Sqrt(Math.Max(odds, 1 / odds));
                } while (winner < 0 || odds is < 1.15 or > 3);
            });
            _map.Enter(place); await Until(() => _map.Inside == place && _map.Painter.Idle, "we are there"); await Frames(20); if (Arg("--near", "") != "") _map.Approach(); _map.Written = false; CloseFind(false); Say(""); _warnings.Visible = false; _board.Modulate = Colors.Transparent; double na = 0, nb = 0, n = 0; _host.Speed = 1; var began = Time.GetTicksMsec();
            for (int shot = 0; shot < 8; shot++)
            {
                while (Time.GetTicksMsec() - began < (ulong)(400 + shot * 620)) await Frames(1); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Image Take() { var i = GetViewport().GetTexture().GetImage(); i = i.GetRegion(new Rect2I((Vector2I)_map.GlobalPosition, (Vector2I)_map.Size)); i.Convert(Image.Format.Rgb8); i.Resize(i.GetWidth() / 2, i.GetHeight() / 2, Image.Interpolation.Bilinear); return i; }
                var with = Take(); if (shot == 5 && k < 4 && _out is not null) with.SavePng(System.IO.Path.Combine(_out, $"seen-{group}-{k}.png")); _map.Near.Bare(true); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var (x, y, z) = Eye(with, Take(), Looks.Of(a), Looks.Of(b)); na += x; nb += y; n += z; _map.Near.Bare(false);
            }
            if (_find.Visible) GD.Print("COVERED"); _host.Speed = 0; int says = na == nb ? -1 : na > nb ? a : b; bool ok = says == winner; if (ok) right++; if (odds >= 1.4) { clear++; if (ok) clearRight++; } own += (na + nb) / 8; grey += n / 8;
            GD.Print(FormattableString.Invariant($"BATTLE {group}-{k} {Looks.Mark(a)} {string.Join("/", sa)} {Looks.Mark(b)} {string.Join("/", sb)} odds {odds:0.00} wins {Looks.Mark(winner)} says {(says < 0 ? "-" : Looks.Mark(says))} seen {na / 8:0} {nb / 8:0} grey {n / 8:0} {(ok ? "" : "WRONG")}"));
        }
        GD.Print(FormattableString.Invariant($"EYE {group}: right {right} of {all}, with clear odds {clearRight} of {clear}; coloured {own / all:0}, grey {grey / all:0} pixels")); Expect(true, "measured"); _map.Written = true; _board.Modulate = Colors.White; _map.Leave();
    }
}
