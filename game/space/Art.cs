using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

public enum WorldKind { Ocean, Jungle, Desert, Ice, Barren, Lava, Toxic, Gas, ColdGas }

/// <summary>How things look. It follows from the number of the galaxy and from what the snapshot says, so nothing has to be saved and the rules never see it.</summary>
public static class Looks
{
    // Colours that stay apart for colour-blind players; each empire also has its own mark, so colour is never the only clue.
    public static readonly Color[] Empires = [new("4fb8ec"), new("eb9200"), new("2cc792"), new("f07cc0"), new("eee83c"), new("7f86ff"), new("ff6250"), new("c37bff")];
    /// <summary>The same colours, fuller: light and distance wash them out on hulls, shots and shelters.</summary>
    private static readonly Color[] Full = [.. Empires.Select(c => Color.FromHsv(c.H, Mathf.Min(1, c.S * 1.3f + .16f), c.V))];
    public static Color Deep(int empire) => empire < 0 ? Of(empire) : Full[empire % Full.Length];
    public static Color Of(int empire) => empire < 0 ? new Color("77809a") : Empires[empire % Empires.Length];
    public static string Mark(int empire) => ((char)('A' + empire)).ToString();

    private static readonly (Color Tint, float Size)[] Stars = [(new("ff8a5c"), .75f), (new("ffb56b"), .9f), (new("ffe0a3"), 1f), (new("fff4e0"), 1.1f), (new("cfe0ff"), 1.25f), (new("9dbbff"), 1.4f)];
    private static readonly int[] Chance = [28, 52, 74, 88, 96, 100];

    public static uint Hash(ulong seed, int a, int b = 0) { ulong h = seed * 0x9E3779B97F4A7C15 + (ulong)(a + 1) * 0xC2B2AE3D27D4EB4F + (ulong)(b + 1) * 0x165667B19E3779F9; h ^= h >> 29; h *= 0xBF58476D1CE4E5B9; h ^= h >> 32; return (uint)h; }
    /// <summary>A number from 0 to 1.</summary>
    public static float Roll(ulong seed, int a, int b = 0) => Hash(seed, a, b) % 100_000 / 100_000f;

    public static int StarClass(ulong seed, int system) { uint r = Hash(seed, system, 77) % 100; return Array.FindIndex(Chance, c => r < c); }
    public static Color StarTint(ulong seed, int system) => Stars[StarClass(seed, system)].Tint;
    public static float StarSize(ulong seed, int system) => Stars[StarClass(seed, system)].Size;

    /// <summary>A world looks like what it is made of. The home of a species is a sea or a forest, and a storm is warm or cold.</summary>
    public static WorldKind Kind(ulong seed, int planet, PlanetView p)
    {
        float r = Roll(seed, planet, 5);
        return p.Ground switch
        {
            Ground.Cradle => r < .7f ? WorldKind.Ocean : WorldKind.Jungle, Ground.Ocean => WorldKind.Ocean, Ground.Jungle => WorldKind.Jungle, Ground.Desert => WorldKind.Desert, Ground.Ice => WorldKind.Ice,
            Ground.Rock => WorldKind.Barren, Ground.Lava => WorldKind.Lava, Ground.Toxic => WorldKind.Toxic, _ => r < .5f ? WorldKind.Gas : WorldKind.ColdGas,
        };
    }

    /// <summary>What the painter of worlds needs: a place in the noise and the height of the sea.</summary>
    public static (Vector3 Seed, float Sea) Terrain(ulong seed, int planet, WorldKind kind) => (new Vector3(Roll(seed, planet, 1), Roll(seed, planet, 2), Roll(seed, planet, 3)) * 40, kind == WorldKind.Ocean ? .50f + .05f * Roll(seed, planet, 4) : .46f + .04f * Roll(seed, planet, 4));
    /// <summary>How much of the night is lit, from the people of a colony.</summary>
    public static float Lights(long population) => Mathf.Clamp(.12f + .75f * population / 26_000f, 0, .9f);

    public static bool IsGas(WorldKind k) => k >= WorldKind.Gas;
    public static readonly Color[] Plain = [new("2c4f63"), new("36502f"), new("9a6d47"), new("a4b2ba"), new("6d665f"), new("33251f"), new("8f7a3b"), new("a98a62"), new("5f8ba3")];
    public static readonly Color[] Air = [new(.10f, .25f, .62f), new(.10f, .32f, .50f), new(.42f, .24f, .13f), new(.20f, .32f, .50f), new(0, 0, 0), new(.45f, .12f, .04f), new(.42f, .38f, .10f), new(.40f, .30f, .17f), new(.12f, .32f, .50f)];
}

/// <summary>Models, materials and textures that the views share.</summary>
public static class Art
{
    private static readonly Dictionary<string, Shader> Shaders = [];
    private static readonly Dictionary<(string, int), Material> Metals = [];
    private static readonly Dictionary<string, PackedScene> Scenes = [];
    private static readonly Dictionary<(string, int), ArrayMesh> Far = [];
    public static readonly string[] Ships = ["needle", "arc", "aegis"];

    /// <summary>The people of every empire of the game on screen: each one flies ships of its own.</summary>
    public static string[] Peoples = [];
    private static readonly string[] Fleet = ["needle", "arc", "aegis", "explorer", "freighter", "yard"], Builders = ["sedari", "okhul", "velim"]; // the Tarrow fly the plain ones

    /// <summary>So that no people looks stronger than another: ships of a class cover about the same part of the picture. The self-check part `outlines` measures it.</summary>
    private static readonly Dictionary<string, float> Girth = new() { ["needle_sedari"] = 1.05f, ["arc_sedari"] = .95f, ["aegis_sedari"] = 1.16f, ["needle_okhul"] = .95f, ["arc_okhul"] = .96f, ["needle_velim"] = .90f, ["aegis_velim"] = 1.08f };

    /// <summary>The model of a ship as the people of an empire build it.</summary>
    public static string Own(string name, int empire) => empire >= 0 && empire < Peoples.Length && Array.IndexOf(Fleet, name) >= 0 && Array.IndexOf(Builders, Peoples[empire]) >= 0 ? name + "_" + Peoples[empire] : name;

    public static ShaderMaterial Shade(string name, params (string Key, Variant Value)[] values)
    {
        if (!Shaders.TryGetValue(name, out var s)) Shaders[name] = s = GD.Load<Shader>($"res://shaders/{name}.gdshader");
        var m = new ShaderMaterial { Shader = s }; foreach (var (k, v) in values) m.SetShaderParameter(k, v); return m;
    }

    private static ShaderMaterial Rock(Color low, Color mid, Color dust, float scale, float layers, float shine) => Shade("rock", ("grain", Grain(false)), ("bumps", Grain(true)), ("low", low), ("mid", mid), ("dust", dust), ("scale", scale), ("layers", layers), ("shine", shine));

    private static ShaderMaterial Plate(Color tint, float scale, params (string, Variant)[] more) => Shade("hull", [("plates", GD.Load<Texture2D>("res://models/panels_data.png")), ("bumps", GD.Load<Texture2D>("res://models/panels_normal.png")), ("tint", tint), ("scale", scale), .. more]);

    /// <summary>The colour of an empire glows a little, so that its ships are known in the dark too.</summary>
    private static ShaderMaterial Livery(int empire) => Plate(Looks.Of(empire), .7f, ("glow", Looks.Deep(empire)), ("glowing", .35f), ("bare", 0f), ("variety", .6f));

    /// <summary>The plates of the hulls take the colour of their empire too, and catch it at the edges: grey ships all look the same.</summary>
    private static ShaderMaterial Coat(int empire) => Plate(new Color(.74f, .76f, .80f).Lerp(Looks.Deep(empire), .85f), .55f, ("glow", Looks.Deep(empire)), ("glowing", .28f), ("bare", 0f), ("rim", 1f), ("metal", .05f), ("age", .35f));

    /// <summary>The same colour on a ship that was not built of plates but grew.</summary>
    private static ShaderMaterial Skin(int empire) { var m = (ShaderMaterial)Coat(empire).Duplicate(); m.SetShaderParameter("plated", 0f); m.SetShaderParameter("rough", .34f); return m; }
    private static bool Grown(string model) => model.EndsWith("_sedari") || model.EndsWith("_velim");

    private static NoiseTexture2D Grain(bool bumps) => new()
    {
        Width = 512, Height = 512, Seamless = true, AsNormalMap = bumps, BumpStrength = 9, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 4, Frequency = .012f, FractalOctaves = 6, FractalGain = .62f },
        ColorRamp = bumps ? null : new Gradient { Offsets = [0, .45f, 1], Colors = [new(.30f, .27f, .25f), new(.72f, .68f, .62f), new(1.0f, .97f, .90f)] },
    };

    private static StandardMaterial3D Light(Color c) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c };

    /// <summary>One of the materials of the models. Each empire paints its ships in its own colour.</summary>
    public static Material Metal(string part, int empire)
    {
        var key = (part, part is "paint" or "coat" or "skin" ? empire : 0); if (Metals.TryGetValue(key, out var m)) return m;
        return Metals[key] = part switch
        {
            "hull" => Plate(new Color(.56f, .60f, .66f), .55f), "dark" => Plate(new Color(.17f, .18f, .21f), .8f, ("metal", .75f), ("bare", .35f), ("rough", .38f)), "paint" => Livery(empire), "coat" => Coat(empire), "skin" => Skin(empire), "pearl" => Plate(new Color(.62f, .62f, .84f), .55f, ("plated", 0f), ("bare", 0f), ("rough", .24f), ("metal", .25f), ("rim", 1f)), "pod" => Plate(new Color(.60f, .62f, .30f), .55f, ("plated", 0f), ("bare", 0f), ("rough", .5f), ("metal", 0f), ("rim", .6f)),
            "stone" => Rock(new(.22f, .165f, .125f), new(.47f, .385f, .30f), new(.66f, .60f, .52f), .9f, 1, .05f),
            "crystal" => new StandardMaterial3D { AlbedoColor = new Color(.30f, .85f, .95f, .82f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Always, Metallic = .15f, Roughness = .06f, RimEnabled = true, Rim = 1, RimTint = .2f, EmissionEnabled = true, Emission = new Color(.10f, .55f, .80f), EmissionEnergyMultiplier = .9f },
            "basalt" => Rock(new(.085f, .08f, .095f), new(.24f, .23f, .26f), new(.42f, .40f, .41f), 1.3f, .25f, .14f),
            "ember" => Shade("lamp", ("tint", new Vector3(1.7f, .20f, .015f)), ("blaze", new Vector3(3.2f, .16f, .01f)), ("core", .15f)), "silk" => Shade("silk"), "wing" or "hind" => Shade("wing", ("hind", part == "hind")), "moth" => Shade("moth"), "fur" => Shade("moth", ("fur", 1f)), "feast" => Shade("moth", ("feast", 1f)), "husk" => Shade("husk"), "web" => Shade("husk", ("web", 1f)), "lamp" => Shade("husk", ("lamp", 1f)), "helmet" => new StandardMaterial3D { AlbedoColor = new Color(.6f, .85f, 1, .035f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = .05f, MetallicSpecular = .45f, RimEnabled = true, Rim = .5f, RimTint = .1f }, "visor" => new StandardMaterial3D { AlbedoColor = new Color(.62f, .85f, 1, .16f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = .04f, Metallic = .1f, MetallicSpecular = 1, RimEnabled = true, Rim = 1, RimTint = .1f }, "leaf" => Living(new Color(.42f, .62f, .24f), .62f, new Color(.10f, .20f, .03f), .35f), "hide" => Living(new Color(.62f, .36f, .28f), .55f, new Color(.20f, .06f, .03f), .25f),
            "rind" => Flesh(new(.23f, .215f, .235f), new(.9f, .3f, .1f), new(.50f, .46f, .43f), new(.30f, .06f, .01f), ("scale", 1.1f), ("rough", .86f), ("bump", 1.9f), ("wet", 0f), ("burning", 1f)), "bark" => Flesh(new(.36f, .53f, .19f), new(.12f, .25f, .10f), new(.80f, .82f, .46f), new(.12f, .22f, .03f), ("scale", 1.5f), ("rough", .58f), ("bump", .7f), ("wet", .15f)),
            "pelt" => Flesh(new(.60f, .31f, .22f), new(.20f, .09f, .11f), new(.90f, .66f, .50f), new(.26f, .07f, .03f), ("scale", 2.1f), ("rough", .52f), ("bump", .45f), ("wet", .20f)), "veil" => Flesh(new(.36f, .30f, .66f), new(.14f, .10f, .36f), new(.66f, .60f, .95f), new(.22f, .16f, .70f), ("scale", 2.1f), ("rough", .35f), ("bump", .3f), ("wet", .6f)),
            "weave" => Flesh(new(.60f, .55f, .47f), new(.17f, .15f, .17f), new(.15f, .14f, .16f), new(.03f, .025f, .02f), ("blood", 0f), ("scale", 5f), ("rough", .82f), ("bump", .5f), ("wet", 0f)), "gum" => Flesh(new(.10f, .03f, .04f), new(.05f, .015f, .02f), new(.3f, .1f, .1f), new(.05f, .0f, .0f), ("rough", .4f), ("bump", .2f)),
            "eye_sedari" => Shade("eye", ("white", new Color(.62f, .82f, 1)), ("iris", new Color(.20f, .34f, .95f)), ("shine", .8f)), "eye_okhul" => Shade("eye", ("white", new Color(1, .62f, .16f)), ("iris", new Color(1, .28f, .03f)), ("shine", 1.1f)), "eye_velim" => Shade("eye", ("white", new Color(.95f, .94f, .74f)), ("iris", new Color(.93f, .52f, .08f))), "eye_tarrow" => Shade("eye", ("white", new Color(.90f, .94f, .95f)), ("iris", new Color(.10f, .62f, .66f))), "silk_sedari" => Shade("silk", ("alive", 1f)),
            "glow" => Shade("lamp"), _ => Shade("lamp", ("tint", new Vector3(1.5f, .95f, .42f)), ("blaze", new Vector3(4.6f, 2.26f, .70f)), ("core", .5f)),
        };
    }

    private static readonly string[] Bodies = ["sedari", "okhul", "velim", "tarrow"];
    private static ShaderMaterial Flesh(Color ground, Color mark, Color pale, Color inner, params (string, Variant)[] more) => Shade("flesh", [("grain", Grain(false)), ("bumps", Grain(true)), ("base", ground), ("mark", mark), ("pale", pale), ("inner", inner), .. more]);

    /// <summary>Skin: light goes into it and comes out again at the edges.</summary>
    private static StandardMaterial3D Living(Color c, float rough, Color inner, float glow)
    {
        var m = new StandardMaterial3D { AlbedoColor = c, VertexColorUseAsAlbedo = true, Roughness = rough, RimEnabled = true, Rim = .9f, RimTint = .6f, EmissionEnabled = true, Emission = inner, EmissionEnergyMultiplier = glow, BacklightEnabled = true, Backlight = inner, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        m.AlbedoTexture = Grain(false); m.NormalEnabled = true; m.NormalTexture = Grain(true); m.NormalScale = .7f; m.Uv1Triplanar = true; m.Uv1Scale = Vector3.One * 1.6f; return m;
    }

    private static void Paint(MeshInstance3D m, int empire, bool war = false, string model = "")
    {
        string hull = !Grown(model) || model.StartsWith("port_") ? war ? "coat" : "hull" : war ? "skin" : model.EndsWith("_sedari") ? "pearl" : "pod";
        for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) m.SetSurfaceOverrideMaterial(i, Metal(m.Mesh.SurfaceGetMaterial(i).ResourceName.Split('.')[0] is var part && part == "hull" ? hull : part is "eye" or "silk" && Array.IndexOf(Bodies, model) >= 0 ? part + "_" + model : part == "pelt" && model == "sedari" ? "veil" : part == "visor" ? "helmet" : part, empire));
    }

    /// <summary>A whole model with its turning parts and flames.</summary>
    public static Craft Model(string name, int empire)
    {
        name = Own(name, empire);
        if (name.StartsWith("threshold")) { var ring = new Halo(empire, 4.6f) { Tall = name.EndsWith("/open") ? 9 : 0 }; ring.Set(float.Parse(name.Split('/')[1], System.Globalization.CultureInfo.InvariantCulture), false, false, name.EndsWith("/open") ? .6f : 0); ring.Put(Ball(1), Shade("star", ("tint", new Color(1, .82f, .55f)))).Scale = Vector3.One * 4.4f; return new Craft("threshold", ring); }
        if (name == "ware_system")
        {
            var sun = new Node3D(); sun.Put(Ball(.42f), Shade("star", ("tint", new Color(1, .82f, .55f)))); for (int i = 0; i < 3; i++) { var way = new Node3D { Name = "turn_wheel" + i, Rotation = new Vector3(.2f * i - .2f, 0, .15f) }; sun.AddChild(way); float r = .72f + .26f * i; way.Put(new TorusMesh { InnerRadius = r - .008f, OuterRadius = r + .008f, Rings = 64, RingSegments = 6 }, Light(new Color(.5f, .8f, 1.3f))); way.Put(Ball(.09f + .02f * i, 24), new StandardMaterial3D { AlbedoColor = Looks.Plain[i * 2] * 1.6f, Roughness = .8f }, new Vector3(r, 0, 0)); }
            return new Craft(name, sun);
        }
        if (name is "rift" or "signal") { var here = new Node3D(); here.Put(new QuadMesh { Size = Vector2.One * 2 }, Shade(name)); return new Craft(name, here); }
        if (name == "cradles")
        {
            // One behind another in a long curve, until they are only lights.
            const int All = 46; var line = new Node3D(); var many = line.Many(Herd("cradle"), null, All, false); var rng = new RandomNumberGenerator { Seed = 7 };
            Vector3 Way(float t) => new(Mathf.Cos(t * 4.4f) * (2.0f - 1.1f * t), .75f - 1.5f * t, Mathf.Sin(t * 4.4f) * (2.0f - 1.1f * t));
            for (int i = 0; i < All; i++)
            {
                float t = Mathf.Pow(i / (float)All, .8f); var at = Way(t); var turn = Basis.LookingAt(Way(t - .01f) - Way(t + .01f)) * Basis.FromEuler(new Vector3(0, 0, rng.RandfRange(-.4f, .4f)));
                many.Multimesh.SetInstanceTransform(i, new Transform3D(turn.Scaled(Vector3.One * Mathf.Lerp(.24f, .035f, t)), at));
            }
            many.Multimesh.VisibleInstanceCount = All; line.Put(new SphereMesh { Radius = 1.35f, Height = 2.7f }).Visible = false; // the size for the camera
            return new Craft(name, line);
        }
        var scene = Scene(name);
        var body = scene.Instantiate<Node3D>(); bool war = empire >= 0 && Array.IndexOf(Ships, name.Split('_')[0]) >= 0; foreach (var m in Find<MeshInstance3D>(body)) Paint(m, empire, war, name);
        if (Girth.TryGetValue(name, out float girth)) body.Scale = Vector3.One * girth;
        var craft = new Craft(name, body); if (war) craft.Burning = Looks.Deep(empire); return craft;
    }

    /// <summary>Makes one body out of many alike: its own shade of skin and build, and with the years less colour.</summary>
    public static void Personal(Craft who, int face, int age)
    {
        float Of(int k) => ((face * 7919 + k * 104729) % 1000 + 1000) % 1000 / 1000f; float grey = Mathf.Clamp((age - 45) / 60f, 0, .55f), hue = Of(1) - .5f, deep = .82f + .36f * Of(2); var made = new Dictionary<Material, Material>();
        Color Own(Color c, float wide = .22f) { c.ToHsv(out float h, out float s, out float v); return Color.FromHsv(Mathf.PosMod(h + hue * wide, 1), s * (1 - grey), Mathf.Clamp(v * deep + .18f * grey, 0, 1), c.A); }
        foreach (var m in Find<MeshInstance3D>(who)) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
        {
            var old = m.GetSurfaceOverrideMaterial(i); string part = m.Mesh.SurfaceGetMaterial(i).ResourceName.Split('.')[0]; if (part is not ("leaf" or "hide" or "basalt" or "silk" or "rind" or "bark" or "pelt") || old is null) continue;
            if (!made.TryGetValue(old, out var own))
            {
                made[old] = own = (Material)old.Duplicate(); if (own is StandardMaterial3D skin) { skin.AlbedoColor = Own(skin.AlbedoColor); skin.Emission = Own(skin.Emission); skin.Backlight = Own(skin.Backlight); }
                else if (part == "basalt" && own is ShaderMaterial rock) foreach (string k in new[] { "low", "mid", "dust" }) rock.SetShaderParameter(k, Own((Color)rock.GetShaderParameter(k)));
                else if (part is "rind" or "bark" or "pelt" && own is ShaderMaterial hide) foreach (string k in new[] { "base", "mark", "pale", "inner" }) hide.SetShaderParameter(k, Own((Color)hide.GetShaderParameter(k), .30f));
                else if (own is ShaderMaterial silk) { silk.SetShaderParameter("tint", Own(new Color(.62f, .58f, .95f), .75f)); silk.SetShaderParameter("inner", Own(new Color(.34f, .26f, .95f), .75f)); }
            }
            m.SetSurfaceOverrideMaterial(i, own);
        }
        float tall = .90f + .18f * Of(3), wide = .86f + .26f * Of(4); who.Scale = new Vector3(wide, tall, wide); who.Body?.Shape(face);
    }

    /// <summary>A model from its file. It is kept: the engine fails when it loads something again just as the garbage collector takes the last one.</summary>
    public static PackedScene Scene(string name) { if (!Scenes.TryGetValue(name, out var scene)) Scenes[name] = scene = GD.Load<PackedScene>($"res://models/{name}.glb"); return scene; }

    /// <summary>One mesh with its own materials, for many of the same that move by themselves: the shader of the duskwings beats their wings.</summary>
    public static ArrayMesh Herd(string name)
    {
        if (Far.TryGetValue((name, -9), out var mesh)) return mesh;
        mesh = new ArrayMesh(); var body = Scene(name).Instantiate<Node3D>();
        foreach (var part in Find<MeshInstance3D>(body)) for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++) { mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, part.Mesh.SurfaceGetArrays(i)); mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, Metal(part.Mesh.SurfaceGetMaterial(i).ResourceName.Split('.')[0], -1)); }
        body.Free(); return Far[(name, -9)] = mesh;
    }

    /// <summary>From far away only the colour and the outline of a ship can be read.</summary>
    private static StandardMaterial3D Sign(int empire, float much) { var c = new Color(.80f, .83f, .88f).Lerp(Looks.Of(empire), much); return new StandardMaterial3D { AlbedoColor = much < .3f ? c * .5f : c, VertexColorUseAsAlbedo = true, Metallic = .2f, Roughness = .5f, EmissionEnabled = true, Emission = Looks.Of(empire), EmissionEnergyMultiplier = much * .45f }; }

    /// <summary>One light mesh with its materials, for maps with hundreds of them.</summary>
    public static ArrayMesh FarMesh(string name, int empire)
    {
        name = Own(name, empire); if (Far.TryGetValue((name, empire), out var mesh)) return mesh;
        var body = Scene(name + "_far").Instantiate<Node3D>(); mesh = (ArrayMesh)Find<MeshInstance3D>(body).First().Mesh.Duplicate(); body.Free();
        for (int i = 0; i < mesh.GetSurfaceCount(); i++) { string part = mesh.SurfaceGetMaterial(i).ResourceName.Split('.')[0]; mesh.SurfaceSetMaterial(i, part == "glow" ? Metal(part, empire) : Sign(empire, part == "paint" ? 1 : part == "hull" ? .45f : .2f)); }
        return Far[(name, empire)] = mesh;
    }

    public static IEnumerable<T> Find<T>(Node at) where T : Node => (at is T t ? [t] : Enumerable.Empty<T>()).Concat(at.GetChildren().SelectMany(Find<T>));

    public static MeshInstance3D Put(this Node3D parent, Mesh mesh, Material? material = null, Vector3 at = default)
    {
        var m = new MeshInstance3D { Mesh = mesh, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; if (material is not null) m.MaterialOverride = material; parent.AddChild(m); return m;
    }

    public static MultiMeshInstance3D Many(this Node3D parent, Mesh mesh, Material? material, int count, bool custom = true)
    {
        var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = custom, UseCustomData = custom, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16000 };
        if (material is not null) m.MaterialOverride = material; parent.AddChild(m); return m;
    }

    public static SphereMesh Ball(float r, int detail = 96) => new() { Radius = r, Height = 2 * r, RadialSegments = detail, Rings = detail / 2 };
}

/// <summary>A ship or a station on the screen: flames that follow its thrust and parts that turn.</summary>
public partial class Craft : Node3D
{
    private readonly List<(Node3D Node, string Kind, Transform3D Still, float Phase)> _turning = []; private readonly List<MeshInstance3D> _flames = [];
    private static readonly CylinderMesh Cone = new() { TopRadius = .12f, BottomRadius = .82f, Height = 4, CapTop = false, CapBottom = false, RadialSegments = 20, Rings = 1 };
    /// <summary>Its bones, if it is alive.</summary>
    public readonly Body? Body;
    public readonly string Kind; // the model it was made from
    public float Thrust = 1, Work = 1; /// <summary>How far the beam of the scales leans to the left, in radians.</summary>
    public float Tilt; private float _time = GD.Randf() * 100;
    public Vector3? Aim; // where its guns point, in the space of the world

    public Craft(string name, Node3D body)
    {
        Name = Kind = name; AddChild(body); Body = Space4X.Game.Body.Of(name, body);
        foreach (var n in Art.Find<Node3D>(body).ToArray())
        {
            string s = n.Name;
            if (s.StartsWith("turn_")) _turning.Add((n, s.Split('_')[1].TrimEnd("0123456789".ToCharArray()), n.Transform, GD.Randf() * 6));
            if (!s.StartsWith("flame")) continue;
            var f = n.Put(Cone, Art.Shade("flame")); f.RotationDegrees = new Vector3(90, 0, 0); f.Position = new Vector3(0, 0, 2); _flames.Add(f);
        }
    }

    /// <summary>The colour of its engines.</summary>
    public Color Burning { set { foreach (var f in _flames) ((ShaderMaterial)f.MaterialOverride).SetShaderParameter("tint", value); } }

    public override void _Process(double delta)
    {
        _time += (float)delta; if (Body is not null && IsVisibleInTree()) Body.Live((float)Math.Min(delta, .1));
        foreach (var f in _flames) { f.Visible = Thrust > .02f; ((ShaderMaterial)f.MaterialOverride).SetShaderParameter("power", Mathf.Min(1.3f, .4f + Thrust)); float l = Mathf.Max(.05f, Thrust); f.Scale = new Vector3(1, l, 1); f.Position = new Vector3(0, 0, 2 * l); }
        foreach (var (n, kind, still, phase) in _turning)
        {
            var rest = still.Basis;
            if (Breathe(n, kind, still, phase)) continue; if (kind == "beam") { n.Basis = new Basis(Vector3.Back, Tilt) * rest; continue; } if (kind == "pan") { n.Basis = new Basis(Vector3.Back, -Tilt) * rest; continue; }
            if (kind == "wheel") n.Basis = new Basis(Vector3.Up, (_time * .3f + phase) * Work * ((n.Name.ToString()[^1] & 1) == 0 ? 1 : -1)) * rest;
            else if (kind == "ring") n.Basis = rest * new Basis(Kind == "station" ? Vector3.Up : Vector3.Back, _time * .22f * Work);
            else if (kind == "crane") n.Position = new Vector3(0, n.Position.Y, 2.6f * Mathf.Sin(_time * .5f * Work + phase));
            else if (kind == "dish") n.Basis = rest * new Basis(Vector3.Up, Mathf.Sin(_time * .4f + phase) * 1.1f);
            else if (Aim is { } a)
            {
                var to = n.GetParentNode3D().GlobalTransform.AffineInverse() * a - n.Position; to = rest.Inverse() * to; // guns turn on their own deck
                float want = Mathf.Atan2(-to.X, -to.Z), now = (rest.Inverse() * n.Basis).GetEuler().Y; n.Basis = rest * new Basis(Vector3.Up, Mathf.LerpAngle(now, want, 1 - Mathf.Exp(-3 * (float)delta)));
            }
            else n.Basis = rest * new Basis(Vector3.Up, Mathf.Sin(_time * .35f + phase) * .6f);
        }
    }
}

/// <summary>What a living thing never stops doing.</summary>
public partial class Craft
{
    private bool Breathe(Node3D n, string kind, Transform3D still, float phase)
    {
        float t = _time, s = phase; var rest = still.Basis;
        switch (kind)
        {
            case "sway": n.Basis = rest * new Basis(Vector3.Right, .10f * Mathf.Sin(t * .9f + s) + .04f * Mathf.Sin(t * 2.1f + s * 2)) * new Basis(Vector3.Back, .08f * Mathf.Sin(t * .7f + s * 1.7f)); return true;
            case "nod": n.Basis = rest * new Basis(Vector3.Up, .42f * Mathf.Sin(t * .45f + s) * Mathf.Sin(t * .17f)) * new Basis(Vector3.Right, .07f * Mathf.Sin(t * .8f + s)); return true;
            case "chew": n.Basis = rest * new Basis(Vector3.Right, .20f * Mathf.Max(0, Mathf.Sin(t * 2.4f)) * Mathf.SmoothStep(-.2f, .5f, Mathf.Sin(t * .5f))); return true;
            case "float": n.Position = still.Origin + new Vector3(.03f * Mathf.Sin(t * .5f + s), .07f * Mathf.Sin(t * .8f + s), .03f * Mathf.Cos(t * .6f + s)); return true;
            case "pulse": { float p = Mathf.Pow(.5f + .5f * Mathf.Sin(t * 1.5f), 3); n.Basis = rest.Scaled(new Vector3(1 - .11f * p, 1 + .10f * p, 1 - .11f * p)); return true; } // all of them at the same time: one mind
            default: return false;
        }
    }
}

/// <summary>Paints flat maps of worlds and skies with a shader, one at a time, so that opening a system never stalls.</summary>
public partial class Baker : Node
{
    private readonly Queue<(Material Paint, Vector2I Size, Action<Texture2D> Done)> _queue = new(); private readonly List<Action<Texture2D>> _keep = [];
    private SubViewport? _view; private int _wait; private (Material Paint, Vector2I Size, Action<Texture2D> Done) _now;
    private readonly System.Collections.Concurrent.ConcurrentQueue<(Image Image, Action<Texture2D> Done)> _ready = new();
    private int _busy;
    public bool Idle => _queue.Count == 0 && _view is null && _busy == 0;

    /// <summary><paramref name="keep"/>: it is wanted even if the player moves on.</summary>
    public void Paint(Material paint, Vector2I size, Action<Texture2D> done, bool keep = false) { if (keep) _keep.Add(done); _queue.Enqueue((paint, size, done)); }
    /// <summary>The player has gone elsewhere: what nobody will see is not painted.</summary>
    public void Forget() { var left = _queue.Where(q => _keep.Contains(q.Done)).ToArray(); _queue.Clear(); foreach (var q in left) _queue.Enqueue(q); }

    public override void _Process(double delta)
    {
        if (_ready.TryDequeue(out var r)) { _busy--; r.Done(ImageTexture.CreateFromImage(r.Image)); return; }
        if (_view is not null)
        {
            if (++_wait < 3) return; var image = _view.GetTexture().GetImage(); _view.QueueFree(); _view = null; var done = _now.Done; _busy++;
            System.Threading.Tasks.Task.Run(() => { image.GenerateMipmaps(); _ready.Enqueue((image, done)); }); return;
        }
        if (!_queue.TryDequeue(out _now)) return; _keep.Remove(_now.Done);
        _view = new SubViewport { Size = _now.Size, Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once }; _view.AddChild(new ColorRect { Size = _now.Size, Material = _now.Paint }); AddChild(_view); _wait = 0;
    }
}
