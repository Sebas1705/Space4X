using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>Whether a face can be read: an eye that has seen some persons of a people in each mood, in grey and as small as on the page of the advisors, tells the mood of others it has never met.</summary>
public partial class Main
{
    private async Task Moods()
    {
        string[] beings = [.. C.Species.Select(x => x.Id)]; var moods = Enum.GetValues<Feeling>(); var size = GetWindow().Size; GetWindow().Size = new Vector2I(1800, 1880); await Frames(4);
        var back = new ColorRect { Color = new Color("0b0f1a") }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back); var cell = GetViewportRect().Size / new Vector2(moods.Length, beings.Length);
        for (int k = 0; k < beings.Length; k++) foreach (var mood in moods)
        {
            var s = new Showcase { Position = new Vector2((int)mood, k) * cell, CustomMinimumSize = cell - new Vector2(6, 6), Size = cell - new Vector2(6, 6) }; back.AddChild(s); s.Meet(beings[k], k); s.Feel(mood);
        }
        await Settle(2.5); await Picture("moods"); foreach (var n in back.GetChildren()) n.QueueFree(); await Frames(2);

        foreach (string b in beings) Whole(b);
        foreach (string b in beings) { var c = Art.Model(b, 0); back.AddChild(c); c.Body!.Feel(Feeling.Angry); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 400; i++) c.Body.Live(.016f); double each = watch.Elapsed.TotalMilliseconds / 400; GD.Print($"LIFE {b}: {each:0.000} ms a frame"); Expect(each < .5, $"moving the {b} is cheap"); c.QueueFree(); }

        // Portraits of persons, in the size of the page: 104 x 116
        const int Learnt = 14, Seen = 14, Shots = 2, Half = 22; int group = int.Parse(Arg("--group", "1"), System.Globalization.CultureInfo.InvariantCulture); var rng = new Random(group * 4243); var small = new Showcase[beings.Length, moods.Length];
        for (int k = 0; k < beings.Length; k++) foreach (var mood in moods) back.AddChild(small[k, (int)mood] = new Showcase { Position = new Vector2((int)mood * 110, k * 122), CustomMinimumSize = new Vector2(104, 116), Size = new Vector2(104, 116) });
        var seen = new List<(int People, int Mood, bool Known, float[] Look)>(); var quiz = new Dictionary<(int, int), Image>();
        for (int round = 0; round < Learnt + Seen; round++)
        {
            for (int k = 0; k < beings.Length; k++) foreach (var mood in moods) { var s = small[k, (int)mood]; s.Meet(new PersonView(k, rng.Next(1, 1_000_000), rng.Next(5), default, 5, null, 0, (Creed)rng.Next(4), 2, 50, rng.Next(28, 90), 3, 0, false), k); s.Feel(mood); }
            for (int shot = 0; shot < Shots; shot++)
            {
                await Settle(.35 + rng.NextDouble() * .3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                for (int k = 0; k < beings.Length; k++) foreach (var mood in moods)
                {
                    var (picture, face) = small[k, (int)mood].Shot(); if (round == Learnt && shot == 0) quiz[(k, (int)mood)] = picture; var look = new float[Half * Half * 4]; float sum = 0, square = 0;
                    for (int y = 0; y < Half * 2; y++) for (int x = 0; x < Half * 2; x++) { int px = (int)face.X + x - Half, py = (int)face.Y + y - Half; float g = 0; if (px >= 0 && py >= 0 && px < picture.GetWidth() && py < picture.GetHeight()) { var c = picture.GetPixel(px, py); g = c.Luminance * c.A; } look[y * Half * 2 + x] = g; sum += g; square += g * g; }
                    float mean = sum / look.Length, wide = Mathf.Sqrt(Mathf.Max(1e-6f, square / look.Length - mean * mean)); for (int i = 0; i < look.Length; i++) look[i] = (look[i] - mean) / wide; // neither brighter nor darker: only what is drawn
                    seen.Add((k, (int)mood, round < Learnt, look));
                }
            }
        }
        await Picture("portraits");

        // Three nearest of those it knows, of the same people
        int Read((int People, int Mood, bool Known, float[] Look) x, Func<int, bool> among) => seen.Where(o => o.Known && o.People == x.People && among(o.Mood)).Select(o => { float d = 0; for (int i = 0; i < o.Look.Length; i++) { float e = o.Look[i] - x.Look[i]; d += e * e; } return (o.Mood, d); }).OrderBy(o => o.d).Take(5).GroupBy(o => o.Mood).OrderByDescending(g => g.Count()).ThenBy(g => g.Min(o => o.d)).First().Key;
        for (int k = 0; k < beings.Length; k++)
        {
            var two = seen.Where(x => !x.Known && x.People == k && x.Mood is 0 or 2 && !x.Known && x.People == k).ToArray(); int right = two.Count(x => Read(x, m => m is 0 or 2) == x.Mood); var four = seen.Where(x => !x.Known && x.People == k).ToArray(); int all = four.Count(x => Read(x, _ => true) == x.Mood);
            GD.Print($"MOODS {beings[k]}: calm or angry {right} of {two.Length}, any of the four {all} of {four.Length}"); Expect(right >= two.Length * .9, $"the face of the {beings[k]} tells calm from anger"); Expect(all >= four.Length * .7, "and mostly which of the four moods it is");
        }

        // The same for a person: portraits without names, in an order of their own, and the answers apart
        if (_out is not null)
        {
            var order = quiz.Keys.OrderBy(_ => rng.Next()).ToArray(); var sheet = Image.CreateEmpty(4 * 112, 4 * 124, false, Image.Format.Rgba8); sheet.Fill(new Color("10172a"));
            for (int i = 0; i < order.Length; i++) { var p = quiz[order[i]]; p.Convert(Image.Format.Rgba8); sheet.BlendRect(p, new Rect2I(0, 0, p.GetWidth(), p.GetHeight()), new Vector2I(i % 4 * 112 + 4, i / 4 * 124 + 4)); }
            sheet.Resize(sheet.GetWidth() * 2, sheet.GetHeight() * 2, Image.Interpolation.Cubic); sheet.SavePng(System.IO.Path.Combine(_out, "quiz.png")); await System.IO.File.WriteAllLinesAsync(System.IO.Path.Combine(_out, "quiz.txt"), order.Select((o, i) => $"{i + 1}: {beings[o.Item1]} {moods[o.Item2]}"));
        }
        back.QueueFree(); GetWindow().Size = size; await Frames(4);
    }

    /// <summary>The skin of a body is one piece, and where the file splits a corner in two both halves follow the same bones: so it cannot open when it bends.</summary>
    private void Whole(string being)
    {
        var body = Art.Scene(being).Instantiate<Node3D>(); int most = 0, torn = 0; string[] holds = [];
        foreach (var m in Art.Find<MeshInstance3D>(body)) for (int k = 0; k < m.Mesh.GetSurfaceCount(); k++)
        {
            string part = m.Mesh.SurfaceGetMaterial(k).ResourceName.Split('.')[0]; if (part is not ("rind" or "bark" or "pelt" or "weave")) continue;
            var a = m.Mesh.SurfaceGetArrays(k); var at = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var bones = a[(int)Mesh.ArrayType.Bones].AsInt32Array(); var weights = a[(int)Mesh.ArrayType.Weights].AsFloat32Array(); var index = a[(int)Mesh.ArrayType.Index].AsInt32Array(); int n = bones.Length / Math.Max(1, at.Length); Expect(n >= 4, $"the {part} of the {being} hangs on bones"); if (n < 4) continue;
            var first = new Dictionary<Vector3I, int>(); var up = new int[at.Length]; var split = new List<int>(); int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            for (int i = 0; i < at.Length; i++)
            {
                up[i] = i; var key = (Vector3I)(at[i] * 20000).Round(); if (!first.TryGetValue(key, out int twin)) { first[key] = i; continue; } up[i] = Top(twin); float Of(int v, int bone) { float w = 0; for (int j = 0; j < n; j++) if (bones[v * n + j] == bone) w += weights[v * n + j]; return w; }
                for (int j = 0; j < n; j++) if (Mathf.Abs(Of(i, bones[i * n + j]) - Of(twin, bones[i * n + j])) > .02f) { split.Add(i); break; }
            }
            for (int t = 0; t + 2 < index.Length; t += 3) { up[Top(index[t])] = Top(index[t + 1]); up[Top(index[t + 1])] = Top(index[t + 2]); }
            var piece = Enumerable.Range(0, at.Length).GroupBy(Top).MaxBy(g => g.Count())!; if (piece.Count() <= most) continue; most = piece.Count(); torn = split.Count(i => Top(i) == piece.Key); // the lids touch each other and are two on purpose
            var skeleton = Art.Find<Skeleton3D>(body).First(); var binds = m.Skin; holds = [.. piece.SelectMany(i => Enumerable.Range(0, n).Where(j => weights[i * n + j] > .3f).Select(j => bones[i * n + j])).Distinct().Select(j => binds.GetBindName(j).ToString() is { Length: > 0 } name ? name : skeleton.GetBoneName(binds.GetBindBone(j)))];
        }
        string[] limbs = being switch { "sedari" => ["bell"], "okhul" => ["spine", "chest", "head", "jaw", "arm_l", "fore_l", "hand_l", "arm_r", "fore_r", "hand_r", "leg_l", "leg_r"], "velim" => ["spine", "chest", "neck", "head", "arm_l", "fore_l", "arm_r", "fore_r", "leg0", "leg1", "leg2", "leg3", "leg4", "leg5", "leg6"], _ => ["spine", "chest", "arm_l", "fore_l", "arm_r", "fore_r", "low_arm_l", "low_fore_l", "low_arm_r", "low_fore_r", "leg_l", "shin_l", "leg_r", "shin_r"] };
        GD.Print($"SKIN {being}: {most} corners in one piece over {holds.Length} bones, {torn} torn"); Expect(torn == 0 && limbs.All(holds.Contains), $"the skin of the {being} is one piece from limb to limb and cannot open: {string.Join(" ", limbs.Except(holds))}"); body.Free();
    }
}
