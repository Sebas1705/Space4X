using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Space4X.Game;

/// <summary>Whether a ship tells its people without colour: an eye that learnt every outline from twelve sides sees them again from others, as small as in a battle.</summary>
public partial class Main
{
    private async Task Outlines()
    {
        const int Cell = 160, Learnt = 12, Seen = 96; const float Pixels = 72; string[] peoples = [.. C.Species.Select(x => x.Id)]; int all = peoples.Length * Art.Ships.Length; string old = Arg("--same", "");
        var view = new SubViewport { Size = new Vector2I(Cell * Art.Ships.Length, Cell * peoples.Length), OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa4X }; AddChild(view);
        view.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black } }); float tall = view.Size.Y / Pixels;
        view.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = tall, Position = new Vector3(0, 0, 50), Far = 100, Current = true }); var white = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Colors.White, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var crafts = new Craft[all];
        for (int i = 0; i < all; i++)
        {
            string people = peoples[i / Art.Ships.Length]; var c = crafts[i] = Art.Model(Art.Ships[i % Art.Ships.Length] + (people == "tarrow" || old.Length > 0 ? "" : "_" + people), -1); c.Thrust = 0; c.Scale = Vector3.One * (.13f + .035f * (i % Art.Ships.Length)); view.AddChild(c);
            c.Position = new Vector3((i % Art.Ships.Length + .5f) * Cell / Pixels - view.Size.X / Pixels / 2, tall / 2 - (i / Art.Ships.Length + .5f) * Cell / Pixels, 0); foreach (var m in Art.Find<MeshInstance3D>(c)) if (m.MaterialOverride is null) m.MaterialOverride = white; // its flames are out
        }
        var rng = new Random(int.Parse(Arg("--group", "1"), CultureInfo.InvariantCulture) * 7919); double[] area = new double[all];
        async Task<bool[][]> Look(float yaw, float pitch)
        {
            foreach (var c in crafts) c.Basis = (new Basis(Vector3.Right, pitch) * new Basis(Vector3.Up, yaw)).Scaled(Vector3.One * c.Scale.X); await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = view.GetTexture().GetImage(); image.Convert(Image.Format.L8); byte[] d = image.GetData(); var o = new bool[all][];
            for (int i = 0; i < all; i++)
            {
                int x0 = i % Art.Ships.Length * Cell, y0 = i / Art.Ships.Length * Cell; long sx = 0, sy = 0, n = 0; for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) if (d[(y0 + y) * view.Size.X + x0 + x] > 100) { sx += x; sy += y; n++; }
                var shape = new bool[Cell * Cell]; if (n > 0) { int mx = (int)(sx / n) - Cell / 2, my = (int)(sy / n) - Cell / 2; for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) { int fx = x + mx, fy = y + my; shape[y * Cell + x] = fx >= 0 && fy >= 0 && fx < Cell && fy < Cell && d[(y0 + fy) * view.Size.X + x0 + fx] > 100; } }
                area[i] += n; o[i] = shape;
            }
            return o;
        }
        float Side(int k) => (k % 2 == 0 ? 1 : -1) * Mathf.Pi / 2; float Wide(double t) => (float)(t - .5) * 1.7f; float High(double t) => .08f + .62f * (float)t;
        var known = new List<bool[][]>(); for (int k = 0; k < Learnt; k++) known.Add(await Look(Side(k) + Wide((k / 2 + .5) / (Learnt / 2)), High(k / 2 % 3 / 2.0)));
        if (_out is not null) view.GetTexture().GetImage().SavePng(System.IO.Path.Combine(_out, "outlines.png"));
        int people_ = 0, kind = 0, total = 0; var wrong = new Dictionary<string, int>(); string Name(int i) => Art.Ships[i % Art.Ships.Length] + " " + peoples[i / Art.Ships.Length];
        for (int k = 0; k < Seen; k++)
        {
            var now = await Look(Side(k) + Wide(rng.NextDouble()), High(rng.NextDouble()));
            for (int i = 0; i < all; i++)
            {
                double best = -1; int who = 0; for (int j = 0; j < all; j++) foreach (var t in known) { int both = 0, any = 0; bool[] a = now[i], b = t[j]; for (int p = 0; p < a.Length; p++) { if (a[p] && b[p]) both++; if (a[p] || b[p]) any++; } double like = both / (double)Math.Max(1, any); if (like > best) { best = like; who = j; } }
                total++; if (who / Art.Ships.Length == i / Art.Ships.Length) people_++; if (who % Art.Ships.Length == i % Art.Ships.Length) kind++; if (who != i) { string w = Name(i) + " as " + Name(who); wrong[w] = wrong.GetValueOrDefault(w) + 1; }
            }
        }
        view.QueueFree(); GD.Print(FormattableString.Invariant($"OUTLINES people {people_} of {total}, class {kind} of {total}"));
        foreach (var (w, n) in wrong.OrderByDescending(x => x.Value).Take(8)) GD.Print($"OUTLINES {n} times {w}"); for (int t = 0; t < Art.Ships.Length; t++) GD.Print($"OUTLINES size of {Art.Ships[t]}: " + string.Join(", ", peoples.Select((p, i) => FormattableString.Invariant($"{p} {area[i * Art.Ships.Length + t] / (Learnt + Seen):F0}"))));
        if (old.Length == 0) Expect(people_ >= total * .9 && kind >= total * .9, $"outlines tell the people in {people_} and the class in {kind} of {total}");
    }
}
