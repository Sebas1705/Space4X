using Godot;

namespace Space4X.Game;

/// <summary>The sign of a banner: a cloth of light on a thin mast that always shows its face. Its stripes tell its number.</summary>
public partial class Standard : Node3D
{
    private static readonly PlaneMesh Cloth = new() { Size = new Vector2(1.5f, .8f), SubdivideWidth = 24, SubdivideDepth = 6, Orientation = PlaneMesh.OrientationEnum.Z, CenterOffset = new Vector3(.75f, 1.25f, 0) };
    private static readonly CylinderMesh Mast = new() { TopRadius = .012f, BottomRadius = .03f, Height = 1.7f, RadialSegments = 8 };
    private readonly ShaderMaterial _light; private float _grown;
    public int Number { get; }
    public bool War { set => _light.SetShaderParameter("war", value ? 1 : 0); }
    private readonly float _size;

    public Standard(int number, int empire, float size)
    {
        Number = number; _size = size; _light = Art.Shade("standard", ("tint", Looks.Of(empire)), ("stripes", (float)number)); this.Put(Cloth, _light); this.Put(Mast, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Looks.Of(empire).Lightened(.5f) }, new Vector3(0, .85f, 0)); Scale = Vector3.One * .001f;
    }

    public override void _Process(double delta)
    {
        _grown = Mathf.Lerp(_grown, 1, 1 - Mathf.Exp(-4 * (float)delta)); if (GetViewport().GetCamera3D() is not { } c) return;
        var to = c.GlobalPosition - GlobalPosition; Basis = Basis.FromEuler(new Vector3(0, Mathf.Atan2(to.X, to.Z), 0)).Scaled(Vector3.One * _size * Mathf.Max(.001f, _grown));
    }
}
