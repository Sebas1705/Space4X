using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Host;

namespace Space4X.Game;

/// <summary>Pictures of every model as the cards of the game show them, to judge them side by side, whether a lamp burns to a white hole, and which are the plainest: how many kilobytes a small picture of each needs once it is packed. Not part of the usual check.</summary>
public partial class Main
{
    private async Task Gallery()
    {
        GetWindow().Size = new Vector2I(1800, 1200); string[] all = [.. DirAccess.GetFilesAt("res://models").Select(f => f.Replace(".import", "").Replace(".remap", "")).Where(f => f.EndsWith(".glb", StringComparison.Ordinal) && !f.Contains("_far") && f != "threshold.glb").Select(f => f[..^4]).Distinct().Order(StringComparer.Ordinal)]; string[] beings = [.. C.Species.Select(x => x.Id)]; string[] want = Arg("--models", "").Split(',', StringSplitOptions.RemoveEmptyEntries); if (want.Length > 0) { all = [.. want.SelectMany(w => all.Where(f => f.Contains(w, StringComparison.Ordinal)))]; beings = []; }
        var back = new ColorRect { Color = new Color("0b0f1a") }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back); const int Wide = 5, Tall = 4; int sheet = 0;
        foreach (string[] some in all.Except(beings).Chunk(Wide * Tall).Concat(beings.Length > 0 ? [beings] : []))
        {
            var here = new Control(); back.AddChild(here); int wide = some.SequenceEqual(beings) ? 2 : Wide, tall = wide == 2 ? 2 : Tall; var size = GetViewportRect().Size; var cell = new Vector2(size.X / wide, size.Y / tall);
            for (int i = 0; i < some.Length; i++)
            {
                var s = new Showcase { Position = new Vector2(i % wide * cell.X, i / wide * cell.Y), CustomMinimumSize = cell - new Vector2(6, 26), Size = cell - new Vector2(6, 26) }; here.AddChild(s); if (beings.Contains(some[i])) s.Meet(some[i], i); else s.Set(some[i], i % 4, wide: true);
                here.AddChild(new Label { Text = some[i], Position = new Vector2(i % wide * cell.X + 8, (i / wide + 1) * cell.Y - 26) });
            }
            await Frames(50); var seen = GetViewport().GetTexture().GetImage(); seen.Convert(Image.Format.Rgb8); byte[] rgb = seen.GetData(); int across = seen.GetWidth(); var dot = new Vector2(across / size.X, seen.GetHeight() / size.Y); /* the interface is laid out in its own units, not in pixels */ Rect2I Card(int i) => new((Vector2I)(new Vector2(i % wide * cell.X, i / wide * cell.Y) * dot), (Vector2I)((cell - new Vector2(6, 30)) * dot));
            for (int i = 0; i < some.Length; i++)
            {
                int white = 0; var card = Card(i); for (int y = card.Position.Y; y < card.End.Y; y++) for (int x = card.Position.X; x < card.End.X; x++) { int at = (y * across + x) * 3; if (rgb[at] >= 245 && rgb[at + 1] >= 245 && rgb[at + 2] >= 245) white++; }
                Expect(white < 150, $"{some[i]} has a white hole of {white} pixels");
            }
            await Picture($"gallery-{sheet:00}"); var rich = new double[some.Length]; const int Turns = 6; /* always the same six sides, however fast the computer is */
            for (int turn = 0; turn < Turns; turn++)
            {
                foreach (var s in here.GetChildren().OfType<Showcase>()) s.Side(turn * Mathf.Tau / Turns); await Frames(4); seen = GetViewport().GetTexture().GetImage();
                for (int i = 0; i < some.Length; i++) { var card = seen.GetRegion(Card(i)); card.Resize(card.GetWidth() / 2, card.GetHeight() / 2, Image.Interpolation.Lanczos); rich[i] += card.SavePngToBuffer().Length / 1024.0 / Turns; }
            }
            GD.Print($"DETAIL {sheet++}: " + string.Join(", ", some.Select((name, i) => (name, i)).OrderBy(x => rich[x.i]).Select(x => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{x.name} {rich[x.i]:0.0}"))));
            string[] symbols = ["scrap", "ware_truce", "ware_vote", "ware_pact", "ware_peace", "sealed_vaults", "bastions", "far_scouts"]; if (want.Length == 0) foreach (string name in some.Intersect(symbols)) { double own = rich[Array.IndexOf(some, name)]; int plainer = rich.Count(r => r < own); Expect(plainer * 3 >= some.Length, $"{name} is no symbol any more: {plainer} of its page are plainer"); }
             here.QueueFree(); await Frames(3);
        }
        back.QueueFree();
    }
}
