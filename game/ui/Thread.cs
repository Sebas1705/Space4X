using System;
using Godot;

namespace Space4X.Game;

/// <summary>The thread of a story: a brass stud for each chapter with its year, a living one for today, and the way on when it is not over.</summary>
public partial class Thread : Control
{
    private (string Year, string Tip, bool Good)[] _past = []; private bool _now, _over; private float _time = GD.Randf() * 9, _grown;

    public Thread() { CustomMinimumSize = new Vector2(0, 44); SizeFlagsHorizontal = SizeFlags.ExpandFill; MouseFilter = MouseFilterEnum.Pass; }

    /// <param name="now">A chapter is open today.</param>
    public void Set((string Year, string Tip, bool Good)[] past, bool now, bool over) { if (past.Length != _past.Length || now != _now) _grown = 0; (_past, _now, _over) = (past, now, over); }

    private int Studs => _past.Length + (_now ? 1 : 0);
    private float Step => Mathf.Min(92, (Size.X - 60) / Math.Max(1, Studs + (_over ? -1 : 0)));
    private Vector2 At(int i) => new(26 + Step * i, 14);

    public override string _GetTooltip(Vector2 at) { for (int i = 0; i < _past.Length; i++) if (Mathf.Abs(at.X - At(i).X) < Step / 2) return _past[i].Tip; return ""; }

    public override void _Process(double delta) { if (!IsVisibleInTree()) return; _time += (float)delta; _grown = Mathf.Min(1, _grown + (float)delta * 1.4f); QueueRedraw(); }

    private void Stud(Vector2 at, float r, Color c, bool full)
    {
        Vector2[] p = [at + Vector2.Up * r, at + Vector2.Right * r, at + Vector2.Down * r, at + Vector2.Left * r, at + Vector2.Up * r]; if (full) DrawColoredPolygon(p[..4], c); DrawPolyline(p, c, 1.4f, true);
    }

    public override void _Draw()
    {
        int n = Studs; float end = At(Math.Max(0, n - 1)).X, tip = _over ? end : Mathf.Min(Size.X - 8, end + Step), shown = Mathf.Lerp(26, tip, 1 - Mathf.Pow(1 - _grown, 3));
        DrawLine(new Vector2(26, 14), new Vector2(Mathf.Min(shown, end), 14), Skin.Brass, 1.5f, true); for (float x = end + 8; x < shown; x += 9) DrawLine(new Vector2(x, 14), new Vector2(x + 4, 14), Skin.Brass with { A = .75f * (1 - (x - end) / Math.Max(1, Step)) }, 1.5f, true);
        for (int i = 0; i < _past.Length; i++) { if (At(i).X > shown + 1) return; Stud(At(i), 6, _past[i].Good ? Skin.Gold : new Color("ff8a70"), true); DrawString(Skin.Head, new Vector2(At(i).X - 40, 38), _past[i].Year, HorizontalAlignment.Center, 80, 15, Skin.Mute); }
        if (_now) { float beat = .5f + .5f * Mathf.Sin(_time * 2.6f); var at = At(_past.Length); DrawCircle(at, 9 + 5 * beat, Skin.Accent with { A = .28f * (1 - beat) + .05f }); Stud(at, 7, Skin.Accent.Lightened(.25f + .3f * beat), true); }
        float run = Mathf.PosMod(_time * .16f, 1); if (n > 1 || !_over) DrawCircle(new Vector2(Mathf.Lerp(26, shown, run), 14), 2.2f, Skin.Gold with { A = Mathf.Sin(run * Mathf.Pi) }); // time goes along it
    }
}
