using Godot;

namespace Space4X.Game;

/// <summary>The light of the guide: it flows from whoever speaks to what is meant, and circles it.</summary>
public partial class Beacon : Control
{
    private static readonly Color Gold = new("ffd27a"); private Rect2 _at; private Vector2 _from; private bool _round, _on; private float _show, _time, _age;
    public bool Lit => _on;
    public Rect2 Target => _at;

    public Beacon() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); }

    /// <param name="round">A star, and not a button.</param>
    public void Point(Rect2 at, Vector2 from, bool round) { if (!_on || at.GetCenter().DistanceTo(_at.GetCenter()) > 60) { _age = 0; if (!_on) _at = at; } _at = at; _from = from; _round = round; _on = true; }
    public void Rest() => _on = false;

    public override void _Process(double delta) { float d = (float)delta; if (!_on && _show <= 0) return; _time += d; _age += d; _show = Mathf.MoveToward(_show, _on ? 1 : 0, d * (_on ? 3 : 6)); QueueRedraw(); }

    private void Glow(Vector2 at, float r, float a) { for (int i = 3; i > 0; i--) DrawCircle(at, r * i / 3, new Color(Gold, a * .3f), true, -1, true); }

    public override void _Draw()
    {
        if (_show <= 0) return; float beat = .5f + .5f * Mathf.Sin(_time * 3.2f), a = _show; var mid = _at.GetCenter(); float r = Mathf.Max(_at.Size.X, _at.Size.Y) / 2;
        // Motes on a curve; they are many while the step is new, and few afterwards
        float bright = Mathf.Lerp(.95f, .30f, Mathf.Clamp((_age - 2.5f) / 3, 0, 1)) * a; var way = mid - _from; var bend = _from + way / 2 + new Vector2(-way.Y, way.X).Normalized() * Mathf.Min(120, way.Length() * .22f) * (way.X < 0 ? 1 : -1);
        for (int i = 0; i < 16; i++) { float q = (_time * .42f + i / 16f) % 1, k = 1 - q; var p = _from * k * k + bend * 2 * k * q + mid * q * q; if (!_round && _at.Grow(2).HasPoint(p)) continue; Glow(p, 2.2f + 4.2f * Mathf.Sin(q * Mathf.Pi), bright * Mathf.Sin(q * Mathf.Pi)); }
        if (_round) { Glow(mid, r + 10 + 8 * beat, .5f * a); for (int i = 0; i < 3; i++) { float t = _time * 1.1f + i * Mathf.Tau / 3; DrawArc(mid, r + 5 + 3 * beat, t, t + 1.3f, 20, new Color(Gold, .95f * a), 2.6f, true); } return; }
        var box = _at.Grow(4 + 2.5f * beat); for (int i = 1; i <= 4; i++) DrawRect(box.Grow(i * 1.6f), new Color(Gold, (.20f - .04f * i) * a * (.6f + .4f * beat)), false, 1.6f);
        float c = Mathf.Min(14, Mathf.Min(box.Size.X, box.Size.Y) * .42f); foreach (var (x, y) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) }) { var p = box.Position + box.Size * new Vector2(x, y); DrawLine(p, p + new Vector2(x == 0 ? c : -c, 0), new Color(Gold, a), 2.4f, true); DrawLine(p, p + new Vector2(0, y == 0 ? c : -c), new Color(Gold, a), 2.4f, true); }
        float along = _time * .30f % 1 * 2 * (box.Size.X + box.Size.Y); var spark = along < box.Size.X ? new Vector2(along, 0) : (along -= box.Size.X) < box.Size.Y ? new Vector2(box.Size.X, along) : (along -= box.Size.Y) < box.Size.X ? new Vector2(box.Size.X - along, box.Size.Y) : new Vector2(0, box.Size.Y - (along - box.Size.X)); Glow(box.Position + spark, 8, 1.2f * a);
    }
}
