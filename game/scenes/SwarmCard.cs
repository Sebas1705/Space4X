using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>What is known of the duskwings, and the light that the player shows them.</summary>
public partial class Main
{
    private bool _swarm; private WorldEvent? _swarmDone; private static readonly Color Dusk = new("c9b6ff"); private static readonly Color[] GlowInk = [Colors.White, new("8fa3d8"), new("ffd27a")]; private static readonly string[] GlowIcons = ["star", "veil", "beacon"];

    private void OpenSwarm(WorldEvent? done = null)
    {
        if (done is null && _shown?.Swarm is not { Stage: not SwarmStage.Over }) { _host.Resume(); return; }
        _findAt = _regionAt = -1; _findDone = _regionDone = null; _swarm = true; _swarmDone = done; _findPage.Arrive(); _find.Visible = true; WriteFind(); if (done is not null) _findPage.React(done.Value.Empire < 0 ? Calm : Good);
    }

    private void SeeSwarm(int system) { _map.Selected = system; _host.Focus(system); SetTab(Tab.System); _map.VisitSwarm(system); WriteTexts(); }

    private void WriteSwarm()
    {
        var v = _shown!; var p = _findPage; var rules = C.Rules;
        if (_swarmDone is { } end)
        {
            bool left = end.Empire < 0, shared = !left && v.Me?.Boons.Any(b => b.Effect == Effect.Insight && b.Percent == rules.SwarmGlass && b.DaysLeft > rules.SwarmGlassDays - 60) == true; p.Begin(); p.Model(left ? "duskwing" : "chrysalis", 190); p.Title(T(left ? "swarm.left" : "swarm.won"), Dusk); p.Note(SystemNameOf(end.A));
            p.Text(left ? T("swarm.left.text") : end.Empire == v.Human ? T("swarm.won.me") : T("swarm.won.text", Empire(v, end.Empire)), size: 17); if (shared) p.Text(T("swarm.shared", rules.SwarmGlass, rules.SwarmGlassDays / SimHost.Year), Good); p.Buttons(new Act(T("ok"), () => CloseFind(true), On: true)); p.End(); return;
        }
        if (v.Swarm is not { Stage: not SwarmStage.Over } w || v.Me is not { Alive: true } me) { CloseFind(false); return; }
        string stage = "swarm." + (int)w.Stage, nest = SystemNameOf(w.Nest); bool awake = w.Stage == SwarmStage.Awake; p.Begin(); if (Size.Y >= 760) p.Model(awake ? "duskwing" : "chrysalis", 170); p.Title(T(stage, nest), Dusk);
        p.Note(awake ? T("swarm.2.note", nest, w.Flocks.Length, (w.DaysLeft + SimHost.Year - 1) / SimHost.Year) : T("swarm.1.note", w.DaysLeft)); p.Text(T(stage + ".text"), size: 16);
        if (awake)
        {
            p.Bar(T("swarm.life"), w.Life + " %", w.Life / 100.0, Dusk); int have = (int)Math.Min(999, w.Have * 100 / Math.Max(1, w.Need)); var who = v.Empires.Where(e => e.Alive && e.Light.Glow == Glow.Beacon).Select(e => Empire(v, e.Id)).ToArray();
            p.Bar(T("swarm.allies"), have + " %", have / 100.0, have >= 100 ? Good : Warm); p.Note(who.Length == 0 ? T("swarm.allies.none") : T("swarm.allies.who", string.Join(", ", who)));
        }
        var first = v.Empires.Where(e => e.Alive).MaxBy(e => e.Light.Seen)!; double seen = me.Light.Seen / (double)Math.Max(1, first.Light.Seen); p.Bar(T("swarm.seen"), $"{(int)(seen * 100)} %", seen, seen > .8 ? Bad : seen > .5 ? Warm : Good); p.Note(first.Id == v.Human ? T("swarm.first.me") : T("swarm.first", Empire(v, first.Id)));
        p.Line(); p.Text(T("glow"), Colors.White, 17); bool away = Has(Duties.Diplomacy);
        (Act, string) Choice(int g)
        {
            var act = Try(T("glow." + g), CommandKind.SetGlow, g, icon: GlowIcons[g]); act = (int)me.Light.Glow == g ? act with { Enabled = true, On = true, Tip = null, Do = () => { } } : act with { Enabled = act.Enabled && !away, Tip = away ? T("locked") : act.Tip };
            return (act, g switch { 0 => T("glow.0.note"), 1 => T("glow.1.note", rules.VeilCost, rules.VeilLight), _ => T("glow.2.note", rules.BeaconLight - 100, rules.BeaconAttack) });
        }
        p.Choices(Choice(2), Choice(1), Choice(0));
        if (me.Light.DaysLeft > 0) p.Note(T("glow.wait", me.Light.DaysLeft)); p.Note(T("swarm.prize", rules.SwarmGlass, rules.SwarmGlassDays / SimHost.Year)); p.Line();
        p.Buttons(new Act(T("swarm.later"), () => CloseFind(true)), new Act(T("swarm.see"), () => { CloseFind(false); SeeSwarm(w.Nest); }, Icon: "enter")); p.End();
    }

    /// <summary>What the duskwings do to a system.</summary>
    private void SwarmHere(Page p, Snapshot v, int id, SystemView s)
    {
        var w = v.Swarm; bool nest = w is { Stage: not SwarmStage.Over } && w.Nest == id; long worth = w is null ? 0 : w.Flocks.Where(f => f.From == id && f.To == id).Sum(f => f.Worth); if (nest) { p.Text(T("swarm.nest.here"), Dusk); if (w!.Stage == SwarmStage.Awake) p.Bar(T("swarm.life"), w.Life + " %", w.Life / 100.0, Dusk); p.Buttons(new Act(T("glow"), () => OpenSwarm(), Icon: "swarm")); }
        if (worth > 0 && v.Me is { } me) p.Text(worth >= me.Navy * 10 ? T("swarm.here.much") : T("swarm.here", worth * 100 / me.Navy), Bad); if (worth > 0 && s.Owner == v.Human && w!.Flocks.Any(f => f.From == id && f.Target == id)) p.Note(T("dim.fed"));
        if (s.Dim > 0 && !nest) { p.Bar(T("dim"), 100 - s.Dim + " %", 1 - s.Dim / 100.0, s.Dim > 50 ? Bad : Warm); if (s.Colonies > 0) p.Note(T("dim.note", C.Rules.SwarmDark * s.Dim / 100)); }
    }
}
