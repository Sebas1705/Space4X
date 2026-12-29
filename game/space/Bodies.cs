using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Space4X.Game;

/// <summary>What a living being feels and shows.</summary>
public enum Feeling { Calm, Glad, Angry, Sad }

/// <summary>A body on bones: it breathes, looks, blinks and shows its mood. Turns are given in the space of the model (right, up, towards who looks at it), so they do not depend on how a bone lies.</summary>
public sealed class Body
{
    private readonly record struct Turn(string Bone, float X, float Y, float Z, float Right = 0, float Up = 0, float Out = 0);
    private sealed class Bone { public int Id; public string Name = "", Kind = ""; public float Side, Order; public Quaternion Still; public Vector3 Place; public Basis Parent; public Vector3 Size = Vector3.One; public readonly Vector3[] Pose = new Vector3[4], Shift = new Vector3[4]; }

    private readonly Skeleton3D _bones; private readonly string _kind; private readonly Bone[] _all; private readonly GeometryInstance3D[] _skins; private readonly float[] _much = [1, 0, 0, 0];
    private float _blink = 1 + GD.Randf() * 3, _dart, _beat = GD.Randf() * 50, _jolt; private Vector2 _eyes, _aim; private readonly float _phase = GD.Randf() * 20; private bool _first = true;

    public Feeling Feeling { get; private set; }
    /// <summary>Where whoever looks at it stands, as turns to the side and up, in radians.</summary>
    public Vector2 Look;
    /// <summary>How fast it lives. The old are slower.</summary>
    public float Pace = 1;

    // The same words for the four faces: lids that lean inward are anger, outward sorrow, and lids raised from below joy.
    private static readonly Turn[][] Lids =
    [
        [new("lid", 8, 0, 0), new("low", 0, 0, 0)],
        [new("lid", 5, 0, -5), new("low", -19, 0, 0)],
        [new("lid", 26, 0, 24), new("low", -20, 0, 6)],
        [new("lid", 21, 0, -25), new("low", 4, 0, 0)],
    ];

    private static readonly Dictionary<string, Turn[][]> Poses = new()
    {
        ["sedari"] =
        [
            [],
            [new("bell", -7, 0, 0, 0, .05f), new("brow", 0, 0, -4, 0, .06f), new("kin", 0, 0, 0, 0, .12f)],
            [new("bell", 15, 0, 0, 0, -.03f, .10f), new("brow", 0, 0, 24, -.03f, -.05f, .03f), new("kin", 0, 0, 0, -.10f, .05f, .35f)],
            [new("bell", 9, 0, 0, 0, -.16f), new("brow", 0, 0, -24, .02f, .03f), new("kin", 0, 0, 0, 0, -.22f)],
        ],
        ["okhul"] =
        [
            [new("arm", 0, 0, -24), new("fore", -8, 0, 8), new("hand", 0, 0, 10)],
            [new("arm", -34, 0, -12), new("fore", -66, 0, 44), new("hand", -14, 0, 10), new("chest", -6, 0, 0), new("head", -9, 0, 0), new("jaw", 19, 0, 0), new("brow", 0, 0, -8, 0, .07f)],
            [new("arm", -30, 26, -6), new("fore", -70, 0, -30), new("hand", -20, 0, -20), new("spine", 7, 0, 0), new("chest", 11, 0, 0), new("head", 5, 0, 0, 0, -.03f, .08f), new("jaw", 11, 0, 0), new("brow", 0, 0, 23, -.02f, -.045f, .04f)],
            [new("arm", 14, 0, -36), new("fore", 2, 0, -4), new("spine", 7, 0, 0), new("chest", 8, 0, 0), new("head", 6, 0, 0, 0, -.05f), new("jaw", -9, 0, 0), new("brow", 0, 0, -24, 0, .02f)],
        ],
        ["velim"] =
        [
            [new("arm", 0, 0, -20), new("fore", -20, 0, 42), new("petal", 0, 0, 0)],
            [new("arm", 0, 0, 26), new("fore", -10, 0, 46), new("hand", 0, 0, 20), new("head", -7, 0, 0), new("mouth", 0, 0, 0, .05f, .075f), new("jaw", 7, 0, 0), new("petal", 14, 0, 0), new("stalk", -10, 0, 0)],
            [new("arm", -26, 34, 4), new("fore", -20, 44, 10), new("hand", -10, 30, 0), new("spine", 6, 0, 0), new("chest", 8, 0, 0), new("neck", 8, 0, 0), new("head", -4, 0, 0), new("mouth", 0, 0, 0, .02f, -.065f), new("jaw", 9, 0, 0), new("petal", -40, 0, 0), new("tip", -30, 0, 0), new("stalk", 34, 0, 0)],
            [new("arm", 6, 0, -44), new("fore", 0, 0, -20), new("spine", 5, 0, 0), new("chest", 8, 0, 0), new("neck", 7, 0, 0), new("head", 3, 0, 0), new("mouth", 0, 0, 0, -.03f, -.055f), new("petal", -24, 0, 0), new("tip", 74, 0, 0), new("stalk", -70, 0, 0)],
        ],
        ["tarrow"] =
        [
            [new("arm", 0, 0, -26), new("fore", -8, 0, 6), new("low_arm", 0, 0, -18), new("low_fore", -10, 18, 6)],
            [new("arm", 0, 0, 24), new("fore", -48, 0, 22), new("hand", -30, 0, 10), new("low_arm", 0, 0, 10), new("low_fore", 6, 0, 20), new("head", -7, 0, 0), new("brow", 0, 0, -8, 0, .04f), new("mouth", 0, 0, 0, .035f, .045f), new("jaw", 7, 0, 0), new("ear", 0, 0, 14), new("eartip", 0, 0, 10)],
            [new("arm", -6, 28, -14), new("fore", -34, 44, 0), new("hand", 0, 20, 0), new("low_arm", 0, 0, 2), new("low_fore", 30, 60, -30), new("chest", 9, 0, 0), new("neck", 8, 0, 0), new("head", -3, 0, 0), new("brow", 0, 0, 24, -.02f, -.035f, .02f), new("mouth", 0, 0, 0, .01f, -.040f), new("jaw", 6, 0, 0), new("ear", -46, 0, -26), new("eartip", -20, 0, 0)],
            [new("arm", 8, 0, -44), new("fore", 26, 0, -10), new("low_arm", 0, 0, -30), new("low_fore", 10, 40, 0), new("spine", 4, 0, 0), new("chest", 10, 0, 0), new("neck", 5, 0, 0), new("head", 3, 0, 0), new("brow", 0, 0, -26, 0, .015f), new("mouth", 0, 0, 0, -.015f, -.040f), new("ear", 8, 0, -58), new("eartip", 14, 0, -30)],
        ],
    };

    private static readonly Color[] Blood = [new(1, 1, 1, 0), new("ffd98a"), new("ff3a1c"), new("3f63b8")];

    public static Body? Of(string kind, Node root) => Art.Find<Skeleton3D>(root).FirstOrDefault() is { } s && Poses.ContainsKey(kind) ? new Body(kind, s) : null;

    private Body(string kind, Skeleton3D bones)
    {
        _kind = kind; _bones = bones; _skins = [.. Art.Find<GeometryInstance3D>(bones)]; foreach (var s in _skins) s.ExtraCullMargin = 2; var list = new List<Bone>();
        for (int i = 0; i < bones.GetBoneCount(); i++)
        {
            string name = bones.GetBoneName(i); int up = bones.GetBoneParent(i); var rest = bones.GetBoneRest(i); var b = new Bone { Id = i, Name = name, Side = name.EndsWith("_l") ? -1 : name.EndsWith("_r") ? 1 : 0, Still = rest.Basis.GetRotationQuaternion(), Place = rest.Origin, Parent = up < 0 ? Basis.Identity : bones.GetBoneGlobalRest(up).Basis.Orthonormalized() };
            b.Kind = b.Side == 0 ? name.TrimEnd("0123456789".ToCharArray()) : name[..^2]; if (name.Length > b.Kind.Length && b.Side == 0) b.Order = int.Parse(name[b.Kind.Length..], System.Globalization.CultureInfo.InvariantCulture);
            for (int m = 0; m < 4; m++) foreach (var t in Lids[m].Concat(Poses[kind][m])) if (t.Bone == b.Kind)
            {
                var turn = new Vector3(t.X, t.Y, t.Z) * Mathf.Pi / 180; var shift = new Vector3(t.Right, t.Up, t.Out); if (b.Side < 0) { turn.Y = -turn.Y; turn.Z = -turn.Z; shift.X = -shift.X; }
                if (b.Kind is "petal" or "tip") { var g = bones.GetBoneGlobalRest(i).Basis.Orthonormalized(); var along = g.Y; turn = along.Cross(Vector3.Back).Normalized() * turn.X; } // petals close towards who looks at them, or fold back
                if (b.Kind == "kin") shift = new Vector3(shift.X * Mathf.Sign(bones.GetBoneGlobalRest(i).Origin.X), shift.Y, shift.Z);
                b.Pose[m] = turn; b.Shift[m] = shift;
            }
            list.Add(b);
        }
        _all = [.. list];
    }

    /// <summary>Where the middle of its face is now, in the space of the model.</summary>
    public Vector3 Face { get { var a = Eye("eye_l"); var b = Eye("eye_r"); return (a + b) / 2; } }
    /// <summary>The same at rest, whoever it is.</summary>
    public Vector3 FaceAtRest => (_bones.GetBoneGlobalRest(_bones.FindBone("eye_l")).Origin + _bones.GetBoneGlobalRest(_bones.FindBone("eye_r")).Origin) / 2;
    private Vector3 Eye(string name) => _bones.GetBoneGlobalPose(_bones.FindBone(name)).Origin;

    public void Feel(Feeling mood, bool now = false) { if (mood != Feeling && !now && !_first) _jolt = 1; Feeling = mood; if (now || _first) for (int i = 0; i < 4; i++) _much[i] = i == (int)mood ? 1 : 0; }

    /// <summary>Proportions of its own: everybody of a people has the same bones and nobody the same ones.</summary>
    public void Shape(int face)
    {
        float Of(int k) => ((face * 6271 + k * 92821) % 1000 + 1000) % 1000 / 1000f; float Wide(int k, float by) => 1 + by * (2 * Of(k) - 1);
        foreach (var b in _all)
            b.Size = b.Kind switch
            {
                "head" => Vector3.One * Wide(1, .08f), "eye" or "lid" or "low" => Vector3.One * Wide(2, .09f), "jaw" => new Vector3(Wide(3, .10f), 1, Wide(3, .10f)), "ear" => Vector3.One * Wide(4, .28f), "brow" => Vector3.One * Wide(5, .22f),
                "petal" => Vector3.One * Wide(6, .20f) * (1 + .10f * Mathf.Sin(b.Order * (1 + Of(7) * 3))), "chest" => new Vector3(Wide(8, .06f), 1, Wide(8, .06f)), "hand" or "low_hand" => Vector3.One * Wide(9, .12f), "stalk" => Vector3.One * Wide(10, .25f), "kin" => Vector3.One * Wide(11 + (int)b.Order, .22f), _ => Vector3.One,
            };
    }

    public void Live(float delta)
    {
        _first = false; float s = 1 - Mathf.Exp(-3.5f * delta); for (int i = 0; i < 4; i++) _much[i] = Mathf.Lerp(_much[i], i == (int)Feeling ? 1 : 0, s);
        float glad = _much[1], angry = _much[2], sad = _much[3], pace = Pace * (1 + .5f * glad + .9f * angry - .45f * sad); _beat += delta * pace; float t = _beat, k = _phase; _jolt = Mathf.Max(0, _jolt - delta * 1.6f);
        _blink -= delta * (1 + .6f * sad); if (_blink < -.16f) _blink = 2 + GD.Randf() * 4.5f; float shut = _blink < 0 ? Mathf.Sin(Mathf.Pi * Mathf.Clamp(-_blink / .16f, 0, 1)) : 0;
        _dart -= delta; if (_dart < 0) { _dart = .5f + GD.Randf() * (2.4f - 1.4f * angry); bool away = GD.Randf() < .30f + .35f * sad - .28f * angry; _aim = away ? new Vector2(GD.Randf() * .9f - .45f, GD.Randf() * .4f - .22f - .25f * sad) : Vector2.Zero; }
        _eyes = _eyes.Lerp(_aim, 1 - Mathf.Exp(-22 * delta)); var look = new Vector2(Mathf.Clamp(Look.X, -.9f, .9f), Mathf.Clamp(Look.Y, -.4f, .4f)); float breath = Mathf.Sin(t * 1.25f + k), tremble = angry * .012f * Mathf.Sin(t * 23) + _jolt * .10f * Mathf.Sin(_jolt * 16);
        foreach (var b in _all)
        {
            Vector3 turn = Vector3.Zero, shift = Vector3.Zero; for (int m = 0; m < 4; m++) if (_much[m] > .002f) { turn += b.Pose[m] * _much[m]; shift += b.Shift[m] * _much[m]; } float o = b.Order, side = b.Side == 0 ? 1 : b.Side, p = b.Side * 1.3f + k; var size = b.Size;
            switch (b.Kind)
            {
                case "root": turn += new Vector3(0, .05f * Mathf.Sin(t * .31f + k), .025f * Mathf.Sin(t * .43f + k)); if (_kind == "sedari") shift += new Vector3(.03f * Mathf.Sin(t * .5f), .07f * Mathf.Sin(t * .8f), .03f * Mathf.Cos(t * .6f)); break;
                case "spine": turn += new Vector3(.025f * breath, .05f * Mathf.Sin(t * .37f + k), -.03f * Mathf.Sin(t * .43f + k)); break;
                case "chest": turn += new Vector3(-.022f * breath + tremble, .05f * Mathf.Sin(t * .37f + k + .6f), .02f * Mathf.Sin(t * .51f + k)); size *= new Vector3(1 + .014f * breath, 1, 1 + .022f * breath); break;
                case "neck": turn += new Vector3(.03f * Mathf.Sin(t * .7f + k), .18f * look.X, .03f * Mathf.Sin(t * .44f)); break;
                case "head": turn += new Vector3(.045f * Mathf.Sin(t * .62f + k) - .3f * look.Y - .25f * _eyes.Y + tremble, .45f * look.X + .35f * _eyes.X, .055f * Mathf.Sin(t * .39f + k * 2)); break;
                case "bell": { float beat = Mathf.Pow(.5f + .5f * Mathf.Sin(t * 1.5f), 3); size *= new Vector3(1 - .06f * beat, 1 + .06f * beat, 1 - .06f * beat); turn += new Vector3(tremble, .5f * look.X, .04f * Mathf.Sin(t * .4f + k)); break; }
                case "kin": { float beat = Mathf.Pow(.5f + .5f * Mathf.Sin(t * 1.5f), 3); size *= new Vector3(1 - .11f * beat, 1 + .10f * beat, 1 - .11f * beat); shift += new Vector3(.05f * Mathf.Sin(t * .5f + o * 2), .08f * Mathf.Sin(t * .8f + o * 1.3f), .04f * Mathf.Cos(t * .6f + o)); break; }
                case "eye": turn += new Vector3(-_eyes.Y - .5f * look.Y, _eyes.X + .35f * look.X, 0); break;
                case "lid": turn.X += (1.12f - Mathf.Min(1, turn.X)) * shut - .35f * _eyes.Y; break;
                case "low": turn.X -= .16f * shut; break;
                case "jaw": turn.X += _kind == "okhul" ? .16f * Mathf.Max(0, Mathf.Sin(t * 2.4f)) * Mathf.SmoothStep(-.1f, .6f, Mathf.Sin(t * .5f)) * (1 - angry) : .03f * Mathf.Max(0, breath); break;
                case "arm" or "low_arm": turn += new Vector3(.05f * Mathf.Sin(t * .8f + p), 0, side * (.045f * breath + glad * .16f * Mathf.Sin(t * 2.1f + p))); break;
                case "fore" or "low_fore": turn += new Vector3(.07f * Mathf.Sin(t * .8f + p - .8f), .06f * Mathf.Sin(t * .6f + p), side * (.05f * Mathf.Sin(t * .9f + p - .7f) + glad * .22f * Mathf.Sin(t * 2.1f + p - .9f))); break;
                case "hand" or "low_hand": turn += new Vector3(.10f * Mathf.Sin(t * .8f + p - 1.6f), 0, side * (.08f * Mathf.Sin(t * .9f + p - 1.5f) + glad * .20f * Mathf.Sin(t * 2.1f + p - 1.8f))); break;
                case "ear": turn += new Vector3(0, 0, side * .06f * Mathf.Sin(t * .7f + p)) + new Vector3(0, 0, side * .5f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .23f + p * 2)), 30)); break;
                case "eartip": turn.X += .10f * Mathf.Sin(t * .7f + p - .8f); break;
                case "stalk": turn += new Vector3(.10f * Mathf.Sin(t * .9f + k), 0, .16f * Mathf.Sin(t * .6f + k)); break;
                case "petal" or "tip": { var axis = b.Pose[2].LengthSquared() > 0 ? b.Pose[2].Normalized() : Vector3.Right; turn += axis * ((b.Kind == "tip" ? .09f : .05f) * (1 + angry) * Mathf.Sin(t * (.9f + angry * 1.5f) + o * .9f - (b.Kind == "tip" ? .9f : 0))); break; }
            }
            var basis = b.Parent.Inverse() * Basis.FromEuler(turn, EulerOrder.Zyx) * b.Parent; if (b.Kind is "petal" or "tip" && turn.LengthSquared() > 1e-9f) basis = b.Parent.Inverse() * new Basis(turn.Normalized(), turn.Length()) * b.Parent;
            _bones.SetBonePoseRotation(b.Id, basis.GetRotationQuaternion() * b.Still); if (shift != Vector3.Zero || b.Kind is "mouth" or "brow" or "kin" or "bell") _bones.SetBonePosePosition(b.Id, b.Place + b.Parent.Inverse() * shift); if (size != Vector3.One) _bones.SetBonePoseScale(b.Id, size);
        }
        var blood = Colors.White with { A = 0 }; float full = .55f * glad + .8f * angry + .6f * sad; if (full > .01f) { var c = Blood[1] * glad + Blood[2] * angry + Blood[3] * sad; float sum = glad + angry + sad; blood = new Color(c.R / sum, c.G / sum, c.B / sum, full * (_kind == "sedari" ? .9f : .34f)); }
        foreach (var m in _skins) { m.SetInstanceShaderParameter("flush", blood); if (_kind == "sedari") m.SetInstanceShaderParameter("weed", new Vector4(t, 1 + .5f * glad + .4f * angry - .5f * sad, .25f * glad + .75f * angry - .22f * sad, sad)); }
    }
}
