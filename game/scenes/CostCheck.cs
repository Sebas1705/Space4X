using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>What each part of the picture costs on this graphics card. A measure for people, not a test. Small cards change their speed all the time, so each part is switched off and on again many times.</summary>
public partial class Main
{
    private async Task Cost()
    {
        Engine.MaxFps = 0; GetWindow().Size = new Vector2I(1920, 1080); StartGame(new Setup(15), true); _host.AutoPause = false; _host.NewGame(new Setup(15, 100, 4), 0, Duties.All); await Until(() => Now.Systems.Length == 100, "a galaxy"); _host.Speed = 4; await Until(() => Now.Day > 40 * 360, "forty years later", 60); _host.Speed = 0; await Frames(5); _host.Alerts.Clear(); _alert.Visible = false;
        var view = GetViewport(); var rid = view.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(rid, true); var env = All<WorldEnvironment>(_map).First().Environment; string only = Arg("--part", "all");
        if (Arg("--where", "galaxy") == "system") { _map.Enter(Now.Me!.Capital); await Until(() => _map.Painter.Idle, "painted"); await Frames(20); } else { _map.Leave(); await Frames(30); } Choose(Now.Me!.Capital); WriteTexts(); await Frames(40);
        async Task<double> Some() { await Frames(4); double t = 0; for (int i = 0; i < 4; i++) { await Frames(1); t += RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid); } return t / 4; }
        async Task Without(string what, Action off, Action on) { if (only != "all" && !what.Contains(only)) return; double with = 0, without = 0; for (int i = 0; i < 6; i++) { with += await Some(); off(); without += await Some(); on(); } GD.Print(FormattableString.Invariant($"COST {what,-30} {with / 6,6:F1} ms with, {without / 6,6:F1} without: {(1 - without / with) * 100,4:F0} %")); }
        Node3D stage = _map.Inside >= 0 ? All<SystemStage>(_map).First() : All<GalaxyStage>(_map).First();
        await Without("full resolution in 3D", () => view.Scaling3DScale *= .7f, () => Graphics.Fit(view)); await Without("3D smoothing", () => view.Msaa3D = Viewport.Msaa.Disabled, () => view.Msaa3D = Graphics.Edges); await Without("2D smoothing", () => view.Msaa2D = Viewport.Msaa.Disabled, () => Graphics.Set(view, Graphics.Now));
        await Without("glow", () => env.GlowEnabled = false, () => env.GlowEnabled = true); await Without("sky", () => env.BackgroundMode = Godot.Environment.BGMode.Color, () => env.BackgroundMode = Godot.Environment.BGMode.Sky); await Without("all 3D", () => view.Disable3D = true, () => view.Disable3D = false);
        await Without("panels", () => _side.Visible = _bar.Visible = false, () => _side.Visible = _bar.Visible = true); await Without("the whole stage", () => stage.Visible = false, () => stage.Visible = true);
        static string Of(GeometryInstance3D g) => (g.MaterialOverride ?? (((g as MeshInstance3D)?.Mesh ?? (g as MultiMeshInstance3D)?.Multimesh.Mesh) is { } m && m.GetSurfaceCount() > 0 ? (g as MeshInstance3D)?.GetSurfaceOverrideMaterial(0) ?? m.SurfaceGetMaterial(0) : null)) is ShaderMaterial x ? x.Shader.ResourcePath.GetFile() : "standard";
        foreach (var kind in All<GeometryInstance3D>(_map).Where(g => g.IsVisibleInTree()).GroupBy(Of).ToArray()) { var some = kind.ToArray(); await Without($"{kind.Key} x{some.Length}", () => { foreach (var g in some) if (IsInstanceValid(g)) g.Layers = 0; }, () => { foreach (var g in some) if (IsInstanceValid(g)) g.Layers = 1; }); }
        Expect(true, "measured");
    }
}
