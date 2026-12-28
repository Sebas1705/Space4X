using System;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>Who is winning the battle on the screen: both sides, the strength each has left as a tug of war, the ships it has and has lost, and how it will end.</summary>
public partial class ClashBoard : Control
{
    private sealed record Half(string Name, Color Tint, int[] Ships, int Lost, Sight Sign);
    private readonly ColorRect[] _signs = [new() { MouseFilter = MouseFilterEnum.Ignore }, new() { MouseFilter = MouseFilterEnum.Ignore }]; private readonly string[] _keys = ["", ""];
    private Half? _left, _right; private string _verdict = "", _end = ""; private Color _tone; private float _goal = .5f, _now = -1, _edge; private bool _siege;
    public const float Tall = 118; private const float Bar = 36;

    public event Action? Pressed;
    public string Verdict => _verdict;
    /// <summary>The part of the bar that belongs to the left side.</summary>
    public float Share => _goal;

    public ClashBoard() { Visible = false; MouseFilter = MouseFilterEnum.Stop; MouseDefaultCursorShape = CursorShape.PointingHand; foreach (var s in _signs) AddChild(s); }

    public void Set(Snapshot v, BattleView b, Func<int, Sight> sign, Func<int, string> name)
    {
        Half Of(int camp)
        {
            var all = b.Sides.Where(s => s.Camp == camp).ToArray(); var first = all[0]; string n = name(first.Empire); if (all.Length > 1) n = Texts.Get("battle.more", n, all.Length - 1);
            return new(n, Looks.Of(first.Empire), [.. Enumerable.Range(0, first.Ships.Length).Select(t => all.Sum(s => s.Ships[t]))], all.Sum(s => s.Lost.Sum()), sign(first.Empire));
        }
        _siege = false; _left = Of(0); _right = Of(1); _verdict = BattleTexts.Verdict(b, v.Human, name); _end = BattleTexts.End(b); bool mine = b.Sides[0].Empire == v.Human; _edge = Math.Abs(b.Edge) < BattleTexts.Even ? 0 : b.Edge / 100f;
        _tone = _edge == 0 ? Skin.Gold : mine ? _edge > 0 ? new Color("86e39a") : new Color("ff8f78") : Skin.Ivory; Go(b.Might(0) / 100f);
    }

    public void Siege(Snapshot v, SystemView s, Func<int, Sight> sign, Func<int, string> name)
    {
        _siege = true; _left = new(name(s.SiegeBy), Looks.Of(s.SiegeBy), [], 0, sign(s.SiegeBy)); _right = s.Owner < 0 ? null : new(name(s.Owner), Looks.Of(s.Owner), [], 0, sign(s.Owner)); _verdict = Texts.Get("battle.siege", _left.Name); _end = Texts.Get("battle.siege.text"); _edge = 1;
        _tone = s.Owner == v.Human ? new Color("ff8f78") : Skin.Ivory; Go(Math.Min(100, s.SiegePercent) / 100f);
    }

    private void Go(float share)
    {
        _goal = Mathf.Clamp(share, .02f, .98f); if (_now < 0) _now = _goal; TooltipText = Texts.Get("battle.tip"); Visible = true;
        for (int i = 0; i < 2; i++) { var h = i == 0 ? _left : _right; _signs[i].Visible = h is not null; if (h is null) continue; if (_keys[i] != h.Sign.Key) { _keys[i] = h.Sign.Key; _signs[i].Material = Art.Shade(h.Sign.Shader, h.Sign.Fixed); } foreach (var (k, x) in h.Sign.Now) ((ShaderMaterial)_signs[i].Material).SetShaderParameter(k, x); }
    }

    public void Close() { Visible = false; _now = -1; }

    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { Pressed?.Invoke(); AcceptEvent(); } }
    public override void _Process(double delta) { if (!Visible) return; _now = Mathf.Lerp(_now, _goal, 1 - Mathf.Exp(-3 * (float)delta)); QueueRedraw(); }

    private static string Fit(string text, float room, int size) { if (Skin.Head.GetStringSize(text, fontSize: size).X <= room) return text; while (text.Length > 2 && Skin.Head.GetStringSize(text + "…", fontSize: size).X > room) text = text[..^1]; return text.TrimEnd() + "…"; }

    public override void _Draw()
    {
        if (_left is null) return; float w = Size.X, x0 = 14, x1 = w - 14; DrawStyleBox(Skin.Plate(new Color("0b0f1b", .88f), new Color(Skin.Brass, .8f), 12, 0, 0), new Rect2(Vector2.Zero, Size));
        void Write(Font f, string text, float x, float y, int size, Color c, int side) { float l = f.GetStringSize(text, fontSize: size).X; DrawString(f, new Vector2(side < 0 ? x : side > 0 ? x - l : x - l / 2, y).Round(), text, fontSize: size, modulate: c); }
        _signs[0].Size = _signs[1].Size = new Vector2(26, 26); _signs[0].Position = new Vector2(x0 - 2, 5); _signs[1].Position = new Vector2(x1 - 24, 5); float room = w / 2 - 56;
        Write(Skin.Head, Fit(_left.Name, _siege && _right is null ? w - 80 : room, 19), x0 + 32, 25, 19, _left.Tint.Lightened(.3f), -1); if (_right is not null) Write(Skin.Head, Fit(_right.Name, room, 19), x1 - 32, 25, 19, _right.Tint.Lightened(.3f), 1);

        // The bar: two colours that push against each other, and arrows that run towards whoever is losing
        float wide = x1 - x0, cut = x0 + wide * _now, slant = 6, high = 15, time = Time.GetTicksMsec() / 1000f; var other = _right?.Tint ?? new Color("3a4154");
        DrawColoredPolygon([new(x0, Bar), new(cut + slant, Bar), new(cut - slant, Bar + high), new(x0, Bar + high)], new Color(_left.Tint.Darkened(.22f), 1)); DrawColoredPolygon([new(cut + slant, Bar), new(x1, Bar), new(x1, Bar + high), new(cut - slant, Bar + high)], new Color(other.Darkened(_siege ? .62f : .22f), 1));
        if (_edge != 0) { float from = _edge > 0 ? x0 : cut, to = _edge > 0 ? cut : x1, way = _edge > 0 ? 1 : -1; for (float x = from + Mathf.PosMod(time * 26 * way, 22); x < to - 12; x += 22) if (x > from + 8) { float near = 1 - Mathf.Abs(x - cut) / wide; DrawPolyline([new(x - 3 * way, Bar + 3), new(x + 3 * way, Bar + high / 2), new(x - 3 * way, Bar + high - 3)], new Color(1, 1, 1, .15f + .5f * near * near), 2, true); } }
        float beat = .6f + .4f * Mathf.Sin(time * 5); DrawLine(new Vector2(cut + slant, Bar - 3), new Vector2(cut - slant, Bar + high + 3), new Color(1, 1, 1, beat), 2.5f, true); DrawRect(new Rect2(x0, Bar, wide, high), new Color(0, 0, 0, .55f), false, 1);

        float y = Bar + high + 22;
        if (!_siege) foreach (var (h, side) in new[] { (_left, -1), (_right!, 1) })
        {
            float x = side < 0 ? x0 : x1; for (int t = 0; t < h.Ships.Length; t++)
            {
                int k = side < 0 ? t : h.Ships.Length - 1 - t; string n = h.Ships[k].ToString(System.Globalization.CultureInfo.InvariantCulture); float l = Skin.Head.GetStringSize(n, fontSize: 17).X, all = 21 + l + 9; float at = side < 0 ? x : x - all + 9; DrawTextureRect(Icons.Of(Art.Ships[k]), new Rect2(at, y - 15, 18, 18), false, h.Tint.Lightened(.35f)); Write(Skin.Head, n, at + 21, y, 17, Skin.Ivory, -1); x -= side * all;
            }
            if (h.Lost > 0) { string text = w < 480 ? "−" + h.Lost : Texts.Get("battle.lost", h.Lost); Write(Skin.Head, text, side < 0 ? x + 4 : x - 4, y, 16, new Color("ff9a84"), side); }
        }
        else Write(Skin.Head, $"{Mathf.RoundToInt(_goal * 100)} %", w / 2, y, 17, Skin.Ivory, 0);
        Write(Skin.Head, _verdict, w / 2, y + 21, 20, _tone, 0); Write(Skin.Body, _end, w / 2, y + 38, 13, Skin.Mute, 0);
    }
}
