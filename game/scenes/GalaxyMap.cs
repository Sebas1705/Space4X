using System;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>Draws the galaxy from snapshots. It knows nothing about the rules.</summary>
public partial class GalaxyMap : Control
{
    // Colours that stay apart for colour-blind players; each empire also has its own mark, so colour is never the only clue.
    public static readonly Color[] Colors = [new("56b4e9"), new("e69f00"), new("2fc49a"), new("e889c0"), new("f0e442"), new("7a9cff"), new("ff7f50"), new("b9b9c8")];
    public static Color ColorOf(int empire) => empire < 0 ? new Color("77809a") : Colors[empire % Colors.Length];

    public Snapshot? View;
    public int Selected = -1;
    public readonly System.Collections.Generic.HashSet<int> Chosen = []; // fleets of the player
    public event Action<int>? Picked;
    /// <summary>A click on a fleet of the player; true adds it to the ones already chosen.</summary>
    public event Action<int[], bool>? FleetPicked;
    /// <summary>A right click on a system.</summary>
    public event Action<int>? Ordered;

    private float _zoom = 1; private Vector2 _pan; private bool _dragging; private float _dragged; private int _hover = -1;
    private Font _font = null!;
    private Control _ground = null!; private int _groundKey;

    public override void _Ready() { _font = GetThemeDefaultFont(); ClipContents = true; FocusMode = FocusModeEnum.All;
        // Territory, lanes and systems change rarely and cost the most, so they are a layer of their own that is only drawn again when it changes.
        AddChild(_ground = new Control { MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true }); _ground.Draw += DrawGround;
    }

    private float Radius(SystemView s) => (s.Colonies > 0 ? 5 + Mathf.Min(6, s.Population / 12000) : 3) * Unit;

    private Snapshot? _drawn; private int _drawnKey;

    /// <summary>Draws again only when there is something new to see.</summary>
    public void Refresh()
    {
        int chosen = 0; foreach (int f in Chosen) chosen += f * 31 + 1;
        int key = HashCode.Combine(Selected, _hover, _pan, _zoom, Size, chosen);
        if (ReferenceEquals(View, _drawn) && key == _drawnKey) return;
        _drawn = View; _drawnKey = key; QueueRedraw();
    }

    private int GroundKey(Snapshot v)
    {
        var h = new HashCode(); h.Add(v.Game); h.Add(Size); h.Add(_pan); h.Add(_zoom);
        for (int i = 0; i < v.Systems.Length; i++) { h.Add(v.Systems[i].Owner); h.Add(Radius(v.Systems[i])); }
        foreach (var e in v.Empires) h.Add(e.Alive ? e.Capital : -1);
        return h.ToHashCode();
    }

    private void DrawGround()
    {
        if (View is not { } v) return;
        float u = Unit; var g = _ground; var at = new Vector2[v.Systems.Length]; for (int i = 0; i < at.Length; i++) at[i] = At(i);
        for (int i = 0; i < at.Length; i++) if (v.Systems[i].Owner >= 0) g.DrawCircle(at[i], 34 * u, new Color(ColorOf(v.Systems[i].Owner), 0.13f), antialiased: true);
        foreach (var (a, b) in v.Lanes)
        {
            bool same = v.Systems[a].Owner >= 0 && v.Systems[a].Owner == v.Systems[b].Owner;
            g.DrawLine(at[a], at[b], same ? new Color(ColorOf(v.Systems[a].Owner), 0.55f) : new Color("3a4358"), (same ? 2f : 1.2f) * u, true);
        }
        for (int i = 0; i < at.Length; i++)
        {
            var s = v.Systems[i]; var color = ColorOf(s.Owner); float r = Radius(s);
            g.DrawCircle(at[i], r, color, antialiased: true);
            if (s.Owner >= 0 && v.Empires[s.Owner].Capital == i) g.DrawArc(at[i], r + 4 * u, 0, Mathf.Tau, 32, color.Lightened(0.5f), 2 * u, true);
        }
    }

    public void ResetView() { _zoom = 1; _pan = Vector2.Zero; }

    private float Fit() { float r = View!.Systems.Max(s => Mathf.Sqrt((float)s.X * s.X + (float)s.Y * s.Y)) + 40; return Mathf.Min(Size.X, Size.Y) / 2 / r; }
    private float Unit => Mathf.Clamp(Mathf.Min(Size.X, Size.Y) / 850f * Mathf.Sqrt(_zoom), 0.7f, 3f);
    private Vector2 At(int system) { var s = View!.Systems[system]; return Size / 2 + _pan + new Vector2(s.X, s.Y) * Fit() * _zoom; }
    /// <summary>Where a system is on the map, in local pixels.</summary>
    public Vector2 PositionOf(int system) => At(system);

    public void Centre(int system) { var s = View!.Systems[system]; _pan = -new Vector2(s.X, s.Y) * Fit() * _zoom; }

    public Vector2 PositionOf(FleetView f)
    {
        float t = f.Days > 0 ? 1 - (float)f.DaysLeft / f.Days : 0;
        return At(f.From).Lerp(At(f.To), t) + (f.From == f.To ? new Vector2(13 + 11 * (f.Owner % 3), -13) * Unit : Vector2.Zero);
    }

    private int Nearest(Vector2 p)
    {
        int best = -1; float d = 22 * Unit;
        for (int i = 0; i < View!.Systems.Length; i++) if (At(i).DistanceTo(p) is var x && x < d) { d = x; best = i; }
        return best;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (View is null) return;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } w:
                float next = Mathf.Clamp(_zoom * (w.ButtonIndex == MouseButton.WheelUp ? 1.15f : 1 / 1.15f), 0.6f, 8f);
                var from = w.Position - Size / 2; _pan = from - (from - _pan) * (next / _zoom); _zoom = next; AcceptEvent(); break; // the point under the mouse stays put
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                if (b.Pressed) { _dragging = true; _dragged = 0; } else { _dragging = false; if (_dragged < 6) Click(b.Position, b.ShiftPressed); }
                AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } b:
                if (Nearest(b.Position) is var to && to >= 0) Ordered?.Invoke(to);
                AcceptEvent(); break;
            case InputEventMouseMotion m:
                if (_dragging) { _pan += m.Relative; _dragged += m.Relative.Length(); } else _hover = Nearest(m.Position);
                break;
        }
    }

    private void Click(Vector2 p, bool add)
    {
        var mine = View!.Fleets.Where(f => f.Owner == View.Human && PositionOf(f).DistanceTo(p) < 10 * Unit).ToArray();
        if (mine.Length > 0) FleetPicked?.Invoke(mine.Select(f => f.Id).ToArray(), add); else Picked?.Invoke(Nearest(p));
    }

    public override void _Draw()
    {
        if (View is not { } v) return;
        float u = Unit;
        var at = new Vector2[v.Systems.Length]; for (int i = 0; i < at.Length; i++) at[i] = At(i);
        if (GroundKey(v) is var key && key != _groundKey) { _groundKey = key; _ground.QueueRedraw(); }
        for (int i = 0; i < at.Length; i++)
        {
            var s = v.Systems[i]; float r = Radius(s);
            if (v.Me is { Alive: true } me)
            {
                // What the player has not surveyed looks empty; what is under way has a ring that closes.
                if (!me.Surveyed[i] && s.Owner < 0) DrawCircle(at[i], r * 0.55f, new Color("090b11"));
                foreach (var p in me.Projects) if ((p.Kind == Space4X.Sim.ProjectKind.Colonize ? v.Planets[p.Target].System : p.Target) == i)
                    DrawArc(at[i], r + 7 * u, 0, Mathf.Tau * Mathf.Clamp(1 - p.DaysLeft / (p.Kind == Space4X.Sim.ProjectKind.Survey ? 60f : p.Kind == Space4X.Sim.ProjectKind.Claim ? 150f : 300f), 0.05f, 1), 32, new Color("ffffff", 0.8f), 1.6f * u, true);
            }
            if (s.SiegePercent > 0 && s.SiegeBy >= 0) DrawArc(at[i], r + 8 * u, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Mathf.Min(1, s.SiegePercent / 100f), 32, ColorOf(s.SiegeBy), 3 * u, true);
            if (i == Selected || i == _hover) DrawArc(at[i], r + 12 * u, 0, Mathf.Tau, 40, i == Selected ? Godot.Colors.White : new Color(1, 1, 1, 0.45f), 1.6f * u, true);
        }
        foreach (var f in v.Fleets) if (Chosen.Contains(f.Id))
        {
            var from = PositionOf(f); DrawArc(from, 11 * u, 0, Mathf.Tau, 28, Godot.Colors.White, 1.8f * u, true);
            foreach (int next in f.Path) { DrawDashedLine(from, at[next], new Color(1, 1, 1, 0.75f), 1.8f * u, 7 * u); from = at[next]; }
        }
        // Fleets of one empire in one place are one mark: a triangle with the size of the fleet.
        foreach (var g in v.Fleets.GroupBy(f => (f.Owner, f.From, f.To, f.DaysLeft)))
        {
            var f = g.First(); var p = PositionOf(f);
            float r = 6.5f * u; var c = ColorOf(f.Owner);
            Vector2[] shape = [p + new Vector2(0, -r), p + new Vector2(r * .85f, r * .7f), p + new Vector2(-r * .85f, r * .7f)];
            DrawColoredPolygon(shape, c); DrawPolyline([.. shape, shape[0]], new Color("090b11"), 1.4f * u, true);
            int size = g.Sum(x => x.Size); if (size >= 12) Label(p + new Vector2(r + 2 * u, r * .6f), size.ToString(System.Globalization.CultureInfo.InvariantCulture), 11, c.Lightened(0.35f));
        }
        for (int i = 0; i < at.Length; i++)
        {
            bool capital = v.Systems[i].Owner >= 0 && v.Empires[v.Systems[i].Owner].Capital == i;
            if (!capital && i != Selected && i != _hover && _zoom < 1.8f) continue;
            string name = Texts.SystemName(v.Seed, i); if (capital) name = $"{Mark(v.Systems[i].Owner)} {name}";
            Label(at[i] + new Vector2(0, 28 * u), name, capital ? 14 : 12, capital ? Godot.Colors.White : new Color("c3cbdd"), centred: true);
        }
    }

    public static string Mark(int empire) => ((char)('A' + empire)).ToString();

    private void Label(Vector2 p, string text, int size, Color color, bool centred = false)
    {
        int px = Mathf.Max(11, Mathf.RoundToInt(size * Mathf.Clamp(Unit, 1f, 1.8f)));
        if (centred) p.X -= _font.GetStringSize(text, fontSize: px).X / 2;
        DrawStringOutline(_font, p, text, fontSize: px, size: 5, modulate: new Color("090b11")); DrawString(_font, p, text, fontSize: px, modulate: color);
    }
}
