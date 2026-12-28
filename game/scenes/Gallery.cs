using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>Pictures of every model as the cards of the game show them, to judge them side by side. Not part of the usual check.</summary>
public partial class Main
{
    private async Task Gallery()
    {
        GetWindow().Size = new Vector2I(1800, 1200); string[] all = [.. DirAccess.GetFilesAt("res://models").Select(f => f.Replace(".import", "").Replace(".remap", "")).Where(f => f.EndsWith(".glb", StringComparison.Ordinal) && !f.Contains("_far") && f != "threshold.glb").Select(f => f[..^4]).Distinct().Order(StringComparer.Ordinal)]; string[] beings = [.. C.Species.Select(x => x.Id)];
        var back = new ColorRect { Color = new Color("0b0f1a") }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back); const int Wide = 5, Tall = 4; int sheet = 0;
        foreach (string[] some in all.Except(beings).Chunk(Wide * Tall).Concat([beings]))
        {
            var here = new Control(); back.AddChild(here); int wide = some == beings || some.SequenceEqual(beings) ? 2 : Wide, tall = wide == 2 ? 2 : Tall; var size = GetViewportRect().Size; var cell = new Vector2(size.X / wide, size.Y / tall);
            for (int i = 0; i < some.Length; i++)
            {
                var s = new Showcase { Position = new Vector2(i % wide * cell.X, i / wide * cell.Y), CustomMinimumSize = cell - new Vector2(6, 26), Size = cell - new Vector2(6, 26) }; here.AddChild(s); if (beings.Contains(some[i])) s.Meet(some[i], i); else s.Set(some[i], i % 4, wide: true);
                here.AddChild(new Label { Text = some[i], Position = new Vector2(i % wide * cell.X + 8, (i / wide + 1) * cell.Y - 26) });
            }
            await Frames(50); await Picture($"gallery-{sheet++:00}"); here.QueueFree(); await Frames(3);
        }
        back.QueueFree();
    }
}
