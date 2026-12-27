using System;
using Godot;

namespace Space4X.Game;

/// <summary>How fine the picture is. Everything moves and glows at every level: the lower ones draw space with fewer dots and simpler glass.</summary>
public static class Graphics
{
    public enum Level { Low, Medium, High }
    public static Level Now { get; private set; } = Level.High;
    /// <summary>How smooth the edges of models are.</summary>
    public static Viewport.Msaa Edges => Now switch { Level.Low => Viewport.Msaa.Disabled, Level.Medium => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Msaa4X };

    /// <summary>How many lines space is drawn with at most: the same work on a large screen as on a small one.</summary>
    private static float Lines => Now switch { Level.Low => 540, Level.Medium => 1000, _ => 100_000 };
    /// <summary>The small pictures of ships and beings take turns on the lowest level: each one is drawn in one of so many frames.</summary>
    public static ulong Turns => Now == Level.Low ? 3u : 1u;
    private static string? _glass, _plain;

    public static void Set(Viewport view, Level level)
    {
        Now = level; view.Msaa3D = Edges; view.Msaa2D = level == Level.High ? Viewport.Msaa.Msaa4X : level == Level.Medium ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; view.ScreenSpaceAA = level == Level.Low ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled; view.MeshLodThreshold = level switch { Level.Low => 6, Level.Medium => 1.5f, _ => 1 }; Fit(view);
        var glass = GD.Load<Shader>("res://shaders/glass.gdshader"); _glass ??= glass.Code; _plain ??= GD.Load<Shader>("res://shaders/glass_plain.gdshader").Code; string want = level == Level.Low ? _plain : _glass; if (glass.Code != want) glass.Code = want;
        Engine.MaxFps = level == Level.Low ? 60 : 0;
    }

    /// <summary>To be called again when the window changes.</summary>
    public static void Fit(Viewport view) { float tall = view is Window w ? w.Size.Y : view.GetVisibleRect().Size.Y; view.Scaling3DScale = Mathf.Clamp(Lines / Mathf.Max(1, tall), .33f, 1); }

    /// <summary>What to begin with on a computer that is not known yet.</summary>
    public static Level Guess => RenderingServer.GetVideoAdapterType() is RenderingDevice.DeviceType.DiscreteGpu ? Level.High : Level.Low;
}
