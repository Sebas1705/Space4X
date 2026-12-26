using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>
/// All technologies as a small sky around the light of the empire: what others need stands further in, insight flows to whatever is being researched,
/// and the two schools of a technology circle it until one of them is chosen.
/// </summary>
public partial class TechSky : Control
{
    private sealed class Star { public int Tech, Parent = -1; public Vector2 Way; public float R, Hover, Level, Flash; public int[] Schools = []; }

    private readonly List<Star> _stars = []; private Content? _c; private EmpireView? _e; private TermsView? _t; private int _chosen; private Action<int>? _choose; private float _time, _part;
    private static readonly Color Dim = new("55617d"), Calm = new("8fc7ff"), Gold = new("ffd27a"), Live = new("7fe0a0");

    public TechSky() { CustomMinimumSize = new Vector2(0, 384); SizeFlagsHorizontal = SizeFlags.ExpandFill; MouseFilter = MouseFilterEnum.Pass; }

    public void Set(Content c, EmpireView e, TermsView t, int chosen, Action<int> choose)
    {
        if (_c != c) { _c = c; Arrange(); } bool same = _e?.Id == e.Id;
        foreach (var s in _stars) { if (same && s.Level >= 0 && e.TechLevels[s.Tech] > _e!.TechLevels[s.Tech]) s.Flash = 1; foreach (int x in s.Schools) if (same && e.TechLevels[x] > _e!.TechLevels[x]) s.Flash = 1; }
        _e = e; _t = t; _chosen = chosen; _choose = choose; _part = e.Research < 0 ? 0 : Mathf.Clamp(e.Progress / (float)Math.Max(1, e.ResearchCost), 0, 1);
    }

    private void Arrange()
    {
        _stars.Clear(); var c = _c!; var plain = Enumerable.Range(0, c.Techs.Length).Where(i => !c.Techs[i].IsSchool).ToArray(); var roots = plain.Where(i => c.TechRequires[i].Length == 0).ToArray();
        for (int k = 0; k < roots.Length; k++)
        {
            float slice = Mathf.Tau / roots.Length, middle = slice * (k + .5f) - Mathf.Pi; var kids = plain.Where(i => c.TechRequires[i].Contains(roots[k])).ToArray(); Add(roots[k], -1, middle, .52f, 18);
            for (int j = 0; j < kids.Length; j++) Add(kids[j], roots[k], middle + slice * ((j + .5f) / kids.Length - .5f), 1, 16);
        }
        void Add(int tech, int parent, float a, float far, float r) => _stars.Add(new Star { Tech = tech, Parent = parent, Way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, R = r, Schools = [.. Enumerable.Range(0, c.Techs.Length).Where(s => c.SchoolOf[s] == tech)] });
    }

    private Vector2 Middle => new(Size.X / 2, Size.Y / 2 - 10);
    private Vector2 At(Star s) => Middle + s.Way * new Vector2(Size.X / 2 - 38, Size.Y / 2 - 40) + new Vector2(Mathf.Sin(_time * .5f + s.Tech), Mathf.Cos(_time * .43f + s.Tech * 2)) * 1.6f;
    private Star? Under(Vector2 at) => _stars.Where(s => At(s).DistanceTo(at) < s.R + 14).MinBy(s => At(s).DistanceTo(at));
    /// <summary>Where a technology stands, for whoever wants to press it.</summary>
    public Vector2 Spot(int tech) => At(_stars.First(s => s.Tech == tech));

    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b && Under(b.Position) is { } s) { _choose?.Invoke(s.Tech); AcceptEvent(); } }
    public override string _GetTooltip(Vector2 at) => Under(at) is not { } s ? "" : Texts.Get("tech." + _c!.Techs[s.Tech].Id) + string.Concat(s.Schools.Select(x => "\n· " + Texts.Get("tech." + _c.Techs[x].Id) + ": " + Texts.About(_c, x)));

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || _e is null) return; float d = (float)delta; _time += d; var over = GetGlobalRect().HasPoint(GetGlobalMousePosition()) ? Under(GetLocalMousePosition()) : null; MouseDefaultCursorShape = over is null ? CursorShape.Arrow : CursorShape.PointingHand;
        foreach (var s in _stars) { s.Hover = Mathf.Lerp(s.Hover, s == over ? 1 : 0, 1 - Mathf.Exp(-12 * d)); s.Flash = Mathf.Max(0, s.Flash - d * .6f); s.Level = Mathf.Lerp(s.Level, _e.TechLevels[s.Tech], 1 - Mathf.Exp(-4 * d)); }
        QueueRedraw();
    }

    private void Glow(Vector2 at, float r, Color c) { for (int i = 4; i > 0; i--) DrawCircle(at, r * i / 4, new Color(c, c.A * .22f), true, -1, true); }

    public override void _Draw()
    {
        if (_e is not { } e || _c is not { } c || _t is not { } t) return; var mid = Middle; var mine = Looks.Of(e.Id); var font = GetThemeDefaultFont();
        for (int i = 0; i < 70; i++) { float a = Looks.Roll(7, i) * Mathf.Tau + _time * .008f * (1 + i % 3), f = .15f + .85f * Looks.Roll(9, i); DrawCircle(mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * f * new Vector2(Size.X / 2, Size.Y / 2), .5f + Looks.Roll(11, i), new Color(.75f, .85f, 1, .10f + .22f * (.5f + .5f * Mathf.Sin(_time * (.6f + i % 5 * .2f) + i)))); }
        Glow(mid, 36 + 4 * Mathf.Sin(_time * 1.3f), new Color(mine, .5f)); DrawCircle(mid, 7, mine.Lightened(.5f), true, -1, true);
        for (int i = 0; i < 2; i++) DrawArc(mid, 13 + i * 5, _time * (i == 0 ? .5f : -.35f), _time * (i == 0 ? .5f : -.35f) + 4.2f, 40, new Color(mine.Lightened(.3f), .45f), 1.3f, true);

        int busy = e.Research < 0 || e.Research >= c.Techs.Length ? -1 : c.SchoolOf[e.Research] is >= 0 and var of ? of : e.Research; bool flows = e.Income[3] > 0;
        foreach (var s in _stars)
        {
            var from = s.Parent < 0 ? mid : At(_stars.First(x => x.Tech == s.Parent)); var to = At(s); bool open = s.Parent < 0 || e.TechLevels[s.Parent] > 0, path = busy == s.Tech || _stars.Any(x => x.Tech == busy && x.Parent == s.Tech);
            DrawLine(from, to, new Color(path ? Calm : open ? mine : Dim, path ? .75f : open ? .38f : .2f), path ? 2.2f : 1.3f, true);
            if (path && flows) for (int i = 0; i < 5; i++) { float q = (_time * .45f + i / 5f) % 1; Glow(from.Lerp(to, q), 5 * Mathf.Sin(q * Mathf.Pi) + .5f, new Color(.8f, .93f, 1, 1)); }
        }
        foreach (var s in _stars)
        {
            var def = c.Techs[s.Tech]; var at = At(s); int level = e.TechLevels[s.Tech]; bool open = c.TechRequires[s.Tech].All(r => e.TechLevels[r] > 0), now = busy == s.Tech, whole = level == def.Levels; float r = s.R * (1 + .12f * s.Hover + .4f * s.Flash);
            var tint = !open ? Dim : whole ? Live : level > 0 ? mine.Lightened(.2f) : Calm; if (open) Glow(at, r * (1.5f + .5f * s.Hover + 2 * s.Flash), new Color(tint, .16f + .10f * level + .5f * s.Flash)); DrawCircle(at, r, new Color(.05f, .08f, .15f, .94f), true, -1, true); DrawCircle(at, r, new Color(tint, open ? .16f + .06f * level : .07f), true, -1, true);
            for (int l = 0; l < def.Levels; l++)
            {
                float a = -Mathf.Pi / 2 + Mathf.Tau * l / def.Levels + .10f, w = Mathf.Tau / def.Levels - .20f; DrawArc(at, r + 3.5f, a, a + w, 20, new Color(tint, .22f), 3, true); float full = Mathf.Clamp(s.Level - l, 0, 1); if (l == level && e.Research == s.Tech) full = Mathf.Max(.03f, _part);
                if (full > .01f) DrawArc(at, r + 3.5f, a, a + w * full, 20, l == level && now ? Calm.Lightened(.2f + .2f * Mathf.Sin(_time * 4)) : tint, 3, true);
            }
            if (Icons.Of(Picture(def.Effect)) is { } icon) { float k = r * 1.05f; DrawTextureRect(icon, new Rect2(at - Vector2.One * k / 2, Vector2.One * k), false, new Color(1, 1, 1, open ? 1 : .38f)); }
            if (open && !whole && t.Practised[s.Tech]) { float q = _time * .7f % 1; DrawArc(at, r + 6 + 10 * q, 0, Mathf.Tau, 40, new Color(Live, .8f * (1 - q)), 1.8f, true); DrawCircle(at + new Vector2(r * .8f, -r * .8f), 3.6f, Live, true, -1, true); }
            if (s.Tech == _chosen) for (int i = 0; i < 4; i++) { float a = _time * .8f + i * Mathf.Pi / 2; DrawArc(at, r + 9, a, a + .8f, 10, new Color(1, 1, 1, .9f), 2, true); }
            Moons(s, e, c, at, r, level, mine);
        }
        foreach (var s in _stars)
        {
            var def = c.Techs[s.Tech]; var at = At(s); float r = s.R * (1 + .12f * s.Hover + .4f * s.Flash); bool open = c.TechRequires[s.Tech].All(x => e.TechLevels[x] > 0); string name = Texts.Get("tech." + def.Id); float wide = s.Parent < 0 ? 86 : 100; var spot = new Vector2(Mathf.Clamp(at.X - wide / 2, 0, Mathf.Max(0, Size.X - wide)), at.Y + r + 21); var ink = s.Tech == _chosen ? Colors.White : new Color(.80f, .86f, .96f, open ? .95f : .5f);
            DrawMultilineStringOutline(font, spot, name, HorizontalAlignment.Center, wide, 12, 2, 5, new Color(.02f, .04f, .09f, .85f)); DrawMultilineString(font, spot, name, HorizontalAlignment.Center, wide, 12, 2, ink);
        }
    }

    /// <summary>Two hollow moons while the choice is far away, two golden ones when it is time to choose, and one that shines afterwards.</summary>
    private void Moons(Star s, EmpireView e, Content c, Vector2 at, float r, int level, Color mine)
    {
        int taken = Array.Find([.. s.Schools, -1], x => x < 0 || e.TechLevels[x] > 0); bool time = level >= c.Rules.SchoolLevel && taken < 0;
        for (int i = 0; i < s.Schools.Length; i++)
        {
            int school = s.Schools[i]; if (taken >= 0 && school != taken) continue; float a = _time * (taken >= 0 ? .6f : .28f) + i * Mathf.Pi + s.Tech; var p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r + 13);
            if (taken >= 0) { Glow(p, 12, new Color(mine.Lightened(.3f), .9f)); DrawCircle(p, 5, mine.Lightened(.55f), true, -1, true); continue; }
            if (e.Research == school) { DrawArc(p, 7.5f, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Mathf.Max(.03f, _part), 24, Calm, 2.5f, true); }
            float beat = time ? .5f + .5f * Mathf.Sin(_time * 3 + i * Mathf.Pi) : 0; if (time) Glow(p, 8 + 5 * beat, new Color(Gold, .9f)); DrawCircle(p, 4.2f + beat, time ? Gold : new Color(.05f, .08f, .15f), true, -1, true); if (!time) DrawArc(p, 4.2f, 0, Mathf.Tau, 16, new Color(Dim, .95f), 1.3f, true);
        }
    }

    private static string Picture(Effect e) => e switch
    {
        Effect.Power => "power", Effect.Ore => "ore", Effect.Food => "food", Effect.Insight => "insight", Effect.Growth => "people", Effect.Housing => "Colonies", Effect.Build => "claim",
        Effect.Attack => "war", Effect.Hull => "aegis", Effect.Supply => "Fleets", Effect.Stability => "peace", _ => "speed2",
    };
}
