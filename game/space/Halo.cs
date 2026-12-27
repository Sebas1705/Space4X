using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>The Threshold as it stands: the finished pieces, the one the yard is closing, the plan of the rest and the light inside. Its radius is 11.</summary>
public partial class Halo : Node3D
{
    public const int Pieces = 40; public const float Radius = 11;
    private readonly List<MultiMesh> _solid = []; private MultiMesh _plan = null!; private ShaderMaterial _light = null!, _work = null!; private Node3D _next = null!; private Craft _yard = null!;
    private readonly int _owner; private readonly float _inner; private float _built = -1, _open, _power = 1; private bool _busy, _whole, _fire; private float _wide; private ShaderMaterial? _rise;
    /// <summary>How high the light of the open way rises; 0 for none.</summary>
    public float Tall = 52;
    public Halo(int owner, float inner) { _owner = owner; _inner = inner; }

    /// <summary>How many pieces an empire has, with the part of the one under way.</summary>
    public static float Built(WorkView w, int stages) => (w.Stage + w.Percent / 100f) * Pieces / stages;
    private static float Angle(int piece) => (piece + .5f) * Mathf.Tau / Pieces;

    public override void _Ready()
    {
        var body = Art.Scene("threshold").Instantiate<Node3D>();
        Mesh? hull = null; foreach (var part in Art.Find<MeshInstance3D>(body)) { if (part.Mesh.SurfaceGetMaterial(0).ResourceName.StartsWith("hull")) hull = part.Mesh; _solid.Add(Row(part.Mesh, Art.Metal(part.Mesh.SurfaceGetMaterial(0).ResourceName.Split('.')[0], _owner), false)); }
        body.Free(); _plan = Row(hull!, Art.Shade("plan"), true);
        AddChild(_next = Art.Scene("threshold").Instantiate<Node3D>()); _work = Art.Shade("build", ("from", -.95f), ("to", .95f), ("base", new Color(.40f, .42f, .46f))); foreach (var m in Art.Find<MeshInstance3D>(_next)) m.MaterialOverride = _work;
        AddChild(_yard = Art.Model("yard", _owner)); _yard.Scale = Vector3.One * .44f;
        this.Put(new PlaneMesh { Size = Vector2.One * 21.2f }, _light = Art.Shade("threshold", ("inner", _inner), ("tint", Looks.Of(_owner))));
        if (Tall > 0) this.Put(Ends.Pillar(8.4f, 8.4f + Tall / 6, Tall), _rise = Art.Shade("way", ("tint", Looks.Of(_owner))), new Vector3(0, Tall / 2, 0));
        float built = _built; _built = -1; Set(Mathf.Max(0, built), _busy, _fire, _wide); _open = _whole ? 1 : _wide;
    }

    private MultiMesh Row(Mesh mesh, Material paint, bool backwards)
    {
        var row = this.Many(mesh, paint, Pieces, custom: false).Multimesh;
        for (int i = 0; i < Pieces; i++) row.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, Angle(backwards ? Pieces - 1 - i : i)), Vector3.Zero)); return row;
    }

    /// <param name="open">How far the way is open, from 0 to 1.</param>
    public void Set(float built, bool busy, bool fire, float open = 0)
    {
        _wide = open; _busy = busy; _fire = fire; if (!IsNodeReady() && _light is null) { _built = built; _whole = built >= Pieces; return; }
        built = Mathf.Min(built, Pieces); _whole = built >= Pieces; int done = (int)(built + .001f); bool more = done < Pieces && busy; _built = built;
        foreach (var m in _solid) m.VisibleInstanceCount = done; _plan.VisibleInstanceCount = Pieces - done - (more ? 1 : 0); _next.Visible = _yard.Visible = more; _light.SetShaderParameter("built", done / (float)Pieces);
        if (!more) return; float a = Angle(done); _next.Rotation = new Vector3(0, a, 0); _work.SetShaderParameter("done", built - done); _yard.Position = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)) * (Radius + .1f); _yard.Rotation = new Vector3(0, a, 0);
    }

    /// <summary>Where the work is now, in the space of the world, or null while nobody works.</summary>
    public Vector3? Front => _light is not null && _busy && !_whole ? ToGlobal(_yard.Position) : null;

    public override void _Process(double delta)
    {
        _open = Mathf.Lerp(_open, _whole ? 1 : _wide, 1 - Mathf.Exp(-.7f * (float)delta)); _power = Mathf.Lerp(_power, _fire ? .35f + .3f * GD.Randf() : 1, .2f); _light.SetShaderParameter("open", _open); _light.SetShaderParameter("power", _power); _rise?.SetShaderParameter("open", _open * 1.05f); _rise?.SetShaderParameter("power", _power); _yard.Work = _fire ? 0 : 1;
        if (!_next.Visible) return; var g = _next.GlobalTransform; float k = g.Basis.X.Length(); _work.SetShaderParameter("origin", ToGlobal(_yard.Position)); _work.SetShaderParameter("nose", (-g.Basis.Z).Normalized()); _work.SetShaderParameter("from", -.95f * k); _work.SetShaderParameter("to", .95f * k);
    }
}
