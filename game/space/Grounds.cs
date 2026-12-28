using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The works of a colony that has understood its world: more of them stand, and larger, the better what is built fits the ground.</summary>
public partial class SystemStage
{
    private const int MostWorks = 9, MostSparks = 220;
    private sealed class Toil { public Craft Craft = null!; public Vector3 Up; public float Size, Shown; public bool Kept = true; }
    private sealed class Tilled { public Node3D Crust = null!; public Ground Kind; public readonly List<Toil> Works = []; }
    private readonly Dictionary<Globe, Tilled> _tilled = []; private MultiMeshInstance3D? _sparkles;
    // What rises from the works, and what travels between them: foam, fireflies, light, steam, dust, embers, spores and lightning.
    private static readonly Color[] Rising = [Colors.White, new(.8f, 1.5f, 1.8f), new(1.5f, 2.1f, .5f), new(3.2f, 2.4f, 1.0f), new(1.3f, 1.6f, 2.0f), new(1.2f, .95f, .7f), new(3.6f, 1.1f, .2f), new(1.0f, 2.2f, .9f), new(1.6f, 1.9f, 3.2f)];

    /// <summary>How many works stand on a world.</summary>
    public int WorksOn(int planet) => _tilled.FirstOrDefault(x => x.Key.Planet == planet).Value?.Works.Count(w => w.Kept) ?? 0;
    public static int WorksFor(GroundView g, int facilities) => g.Kind == Ground.Cradle || facilities < World.Shaped ? 0 : g.Accord == 0 ? 0 : 1 + g.Accord * (MostWorks - 1) / 100;

    /// <summary>Good ground for the works, spread around the belt of a world: harbours float, and everything else stands on land. The map of the world knows where the water is.</summary>
    private Vector3[] SitesOn(Globe g, Texture2D detail)
    {
        bool sea = g.Kind == WorldKind.Ocean, land = g.Kind is WorldKind.Jungle or WorldKind.Desert or WorldKind.Ice; var image = sea || land ? detail.GetImage() : null; var chosen = new List<Vector3>();
        float a = Looks.Roll(_seed, g.Planet, 71), b = Looks.Roll(_seed, g.Planet, 72) * Mathf.Tau;
        foreach (float apart in new[] { .74f, .62f, .5f }) for (int i = 0; i < 260 && chosen.Count < MostWorks; i++)
        {
            float y = Mathf.Lerp(-.62f, .78f, Mathf.PosMod(a + i * .7548777f, 1)), lon = b + i * 2.39996f, wide = Mathf.Sqrt(1 - y * y); var up = new Vector3(Mathf.Cos(lon) * wide, y, Mathf.Sin(lon) * wide);
            if (chosen.Any(o => o.AngleTo(up) < apart)) continue; if (image is not null && apart > .55f && image.GetPixel((int)(Mathf.PosMod(lon / Mathf.Tau, 1) * (image.GetWidth() - 1)), (int)(Mathf.Acos(y) / Mathf.Pi * (image.GetHeight() - 1))).B > .5f != sea) continue; chosen.Add(up);
        }
        return [.. chosen];
    }

    private void Till(Globe g, Snapshot v, bool fresh)
    {
        if (g.Sites is not { } sites) return; int colony = v.Planets[g.Planet].Colony; var c = colony < 0 ? null : v.Colonies[colony];
        int want = c is null ? 0 : Math.Min(sites.Length, WorksFor(c.Ground, c.Facilities.Sum()));
        if (!_tilled.TryGetValue(g, out var t)) { if (want == 0) return; _tilled[g] = t = new Tilled { Crust = new Node3D { Name = "crust" }, Kind = c!.Ground.Kind }; g.Tilt.AddChild(t.Crust); }
        int stand = 0; foreach (var w in t.Works) { w.Kept = stand < want && c is not null && (int)w.Craft.GetMeta("owner") == c.Owner; if (w.Kept) stand++; }
        bool gas = t.Kind == Ground.Gas; float grow = c is null ? 0 : .7f + .3f * c.Ground.Accord / 100f;
        foreach (var w in t.Works) if (w.Kept) w.Size = Large(w.Up, grow);
        for (; stand < want; stand++)
        {
            int i = Enumerable.Range(0, sites.Length).First(k => !t.Works.Any(w => w.Kept && w.Up == sites[k])); var up = sites[i]; var craft = Art.Model("ground_" + t.Kind.ToString().ToLowerInvariant(), c!.Owner); craft.SetMeta("owner", c.Owner);
            t.Works.Add(new Toil { Craft = craft, Up = up, Size = Large(up, grow), Shown = fresh ? 1 : 0 }); t.Crust.AddChild(craft);
            var side = up.Cross(Vector3.Forward).Normalized(); craft.Transform = new Transform3D(new Basis(side, up, side.Cross(up)).Rotated(up, i * 1.9f).Scaled(Vector3.One * .001f), up * g.Radius * (gas ? 1.035f : .998f));
        }
        float Large(Vector3 up, float k) => (gas ? .19f : .25f) * Mathf.Sqrt(g.Radius) * k * (.85f + .3f * Mathf.PosMod(up.X * 37, 1));
    }

    private void TurnWorks(float delta, bool snap)
    {
        if (_tilled.Count == 0) { if (_sparkles is not null) _sparkles.Multimesh.VisibleInstanceCount = 0; return; }
        _sparkles ??= this.Many(Art.Ball(1, 8), new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true }, MostSparks); var m = _sparkles.Multimesh; int n = 0; float now = (float)_time;
        foreach (var (g, t) in _tilled)
        {
            t.Crust.Rotation = g.Ball.Rotation; var ink = Rising[(int)t.Kind];
            for (int i = t.Works.Count - 1; i >= 0; i--)
            {
                var w = t.Works[i]; w.Shown = snap ? w.Kept ? 1 : 0 : Mathf.MoveToward(w.Shown, w.Kept ? 1 : 0, delta * .55f); if (!w.Kept && w.Shown <= 0) { w.Craft.QueueFree(); t.Works.RemoveAt(i); continue; }
                float s = Mathf.Max(.001f, w.Size * Mathf.SmoothStep(0, 1, w.Shown)); w.Craft.Basis = w.Craft.Basis.Orthonormalized().Scaled(Vector3.One * s); if (t.Kind is Ground.Gas or Ground.Ocean) w.Craft.Position = w.Up * g.Radius * ((t.Kind == Ground.Gas ? 1.035f : .998f) + .004f * Mathf.Sin(now * .7f + i * 2));
            }
            var world = t.Crust.GlobalTransform; int stand = t.Works.Count;
            for (int i = 0; i < stand; i++)
            {
                var w = t.Works[i]; var foot = w.Up * g.Radius; float high = w.Size * w.Shown;
                for (int k = 0; k < 9 && n < MostSparks; k++) // what rises
                {
                    float life = Mathf.PosMod(now * (.10f + .02f * (k % 3)) + k / 9f + i * .37f, 1), turn = k * 2.4f + now * .3f; var out_ = w.Up.Cross(Mathf.Abs(w.Up.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); out_ = out_.Rotated(w.Up, turn);
                    float wide = t.Kind == Ground.Jungle ? .9f + .3f * Mathf.Sin(now + k) : .15f + .5f * life; Spark(world * (foot + (w.Up * (t.Kind == Ground.Jungle ? .4f + life : .9f + 1.1f * life) + out_ * wide * .6f) * high), .022f * high * (1 + life), ink * (1 - life) * Mathf.Min(1, life * 6));
                }
                if (stand > 1 && n < MostSparks) // what travels to the next work, close to the ground
                {
                    var to = t.Works[(i + 1) % stand].Up; for (int k = 0; k < 3 && n < MostSparks; k++) { float way = Mathf.PosMod(now * .05f + k / 3f + i * .21f, 1); if (w.Up.Dot(to) < -.98f) break; var at = w.Up.Slerp(to, way); Spark(world * (at * g.Radius * (1.02f + .05f * Mathf.Sin(way * Mathf.Pi))), .016f * g.Radius * .5f, Colors.White.Lerp(ink, .6f) * 1.4f); }
                }
            }
        }
        m.VisibleInstanceCount = n;
        void Spark(Vector3 at, float size, Color c) { if (n >= MostSparks) return; m.SetInstanceTransform(n, new Transform3D(Basis.FromScale(Vector3.One * size), ToLocal(at))); m.SetInstanceColor(n++, c); }
    }
}
