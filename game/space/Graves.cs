using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>What wars leave behind, from close by: the wrecks of all the ships that fell here drift together for ever, and those of the last battle still burn.</summary>
public partial class SystemStage
{
    private const int Hulks = 12, Scraps = 240, Burning = 3 * SimHost.Year;
    private readonly record struct Drift(float Along, float Out, float Up, float Size, Vector3 Axis, float Spin, float Turn);
    private readonly MultiMeshInstance3D?[] _dead = new MultiMeshInstance3D?[3]; private Drift[][] _drift = [[], [], []]; private int _lost; private bool _burn; private OmniLight3D? _ember;

    /// <summary>The middle of the field of wrecks, if ships have been lost here.</summary>
    public Vector3? GravesAt => _lost == 0 ? null : Field(.5f, 0, 0);
    /// <summary>How many hulls and pieces can be seen, and whether some still burn.</summary>
    public (int Hulls, int Pieces, bool Burning) Graves => (_drift[0].Length + _drift[1].Length, _drift[2].Length, _burn);

    private void Bury() { Array.Clear(_dead); _drift = [[], [], []]; _lost = 0; _burn = false; _ember = null; }

    private float FieldWidth => .16f + .34f * Mathf.Min(1, _lost / 60f);
    /// <summary>A place in the field, which lies along a wide orbit of its own above the lanes.</summary>
    private Vector3 Field(float along, float outward, float up)
    {
        float a = (float)_clock * .004f + 3.7f + (along - .5f) * FieldWidth * 2, r = Edge * .52f + outward; return new(Mathf.Cos(a) * r, 3.1f + up, Mathf.Sin(a) * r);
    }

    private void Mourn(Snapshot v, SystemView s)
    {
        int lost = _known || s.Owner == v.Human ? s.Wrecks : 0; _burn = lost > 0 && v.Day - s.WreckDay < Burning; if (lost == _lost) return; _lost = lost;
        int hulls = lost == 0 ? 0 : Math.Clamp((lost + 2) / 3, 1, Hulks * 2); int[] many = [(hulls + 1) / 2, hulls / 2, lost == 0 ? 0 : Math.Min(Scraps, 14 + lost * 5)]; string[] what = ["hulk_stern", "hulk_bow", "scrap"];
        for (int k = 0; k < 3; k++)
        {
            if (_dead[k] is null && many[k] > 0) { _dead[k] = _all.Many(Art.Herd(what[k]), null, k == 2 ? Scraps : Hulks, custom: false); _dead[k]!.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; }
            float Of(int i, int n) => Looks.Roll(v.Seed, _system * 7 + k, 5000 + i * 11 + n); // the old ones keep their place when more fall
            _drift[k] = [.. Enumerable.Range(0, many[k]).Select(i =>
            {
                float near = k == 2 ? 1 : .8f, away = (Of(i, 1) - .5f) * 5.2f * near; float size = k == 2 ? .10f + .42f * Mathf.Pow(Of(i, 3), 3) : .62f + .5f * Of(i, 3);
                return new Drift(Of(i, 0), away, (Of(i, 2) - .5f) * 2.6f * near, size, new Vector3(Of(i, 4) - .5f, Of(i, 5) - .5f, Of(i, 6) - .5f).Normalized(), (k == 2 ? .5f : .07f) * (.3f + Of(i, 7)), Of(i, 8) * Mathf.Tau);
            })];
        }
    }

    private void TurnGraves(float delta)
    {
        if (_lost == 0) { foreach (var m in _dead) if (m is not null) m.Multimesh.VisibleInstanceCount = 0; return; }
        for (int k = 0; k < 3; k++)
        {
            if (_dead[k] is not { } many) continue; var m = many.Multimesh; m.VisibleInstanceCount = _drift[k].Length;
            for (int i = 0; i < _drift[k].Length; i++) { var d = _drift[k][i]; m.SetInstanceTransform(i, new Transform3D(new Basis(d.Axis, d.Turn + (float)_time * d.Spin).Scaled(Vector3.One * d.Size), Field(d.Along, d.Out, d.Up + .12f * Mathf.Sin((float)_time * .23f + d.Turn)))); }
        }
        if (_burn && _ember is null) _all.AddChild(_ember = new OmniLight3D { LightColor = new Color(1, .45f, .16f), OmniRange = 7, OmniAttenuation = 1.1f }); if (_ember is not null && !_burn) { _ember.QueueFree(); _ember = null; }
        if (_ember is null) return; var fire = _drift[0][0]; _ember.Position = Field(fire.Along, fire.Out, fire.Up + .5f); _ember.LightEnergy = 1.6f + .9f * Mathf.Sin((float)_time * 9) * Mathf.Sin((float)_time * 5.3f);
        if (GD.Randf() < delta * 7) { var all = _drift[GD.Randf() < .5f || _drift[1].Length == 0 ? 0 : 1]; var d = all[GD.Randi() % all.Length]; Burst(Field(d.Along, d.Out, d.Up) + new Vector3(GD.Randf() - .5f, GD.Randf() - .3f, GD.Randf() - .5f) * d.Size * 1.3f, .14f + .3f * GD.Randf(), 1.1f, 0, new Color(1, .5f, .2f)); }
    }
}
