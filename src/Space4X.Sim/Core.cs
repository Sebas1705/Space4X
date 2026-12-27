using System.IO.Compression;

namespace Space4X.Sim;

/// <summary>Stateless random numbers: every roll depends only on seed, purpose, entity and day, so adding a roll never changes the others.</summary>
public static class Rng
{
    public enum Flow { Position = 1, Lane, Planet, Home, Survey, Battle, Species, Ai, Find, Swarm, Person, Dweller }

    public static ulong Roll(ulong seed, Flow flow, long entity, long day = 0)
    {
        unchecked { return Mix(Mix(Mix(seed ^ 0x6A09E667F3BCC909UL * (ulong)flow) + (ulong)entity) + (ulong)day * 0x9E3779B97F4A7C15UL); }
    }

    /// <summary>A number from <paramref name="min"/> to <paramref name="max"/>, both included.</summary>
    public static int Range(ulong seed, Flow flow, long entity, long day, int min, int max) =>
        min + (int)(Roll(seed, flow, entity, day) % (ulong)(max - min + 1));

    private static ulong Mix(ulong z)
    {
        unchecked
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}

public static class IntMath
{
    public static int Sqrt(long v)
    {
        if (v <= 0) return 0;
        long x = v, y = (x + 1) / 2;
        while (y < x) { x = y; y = (x + v / x) / 2; }
        return (int)x;
    }

    public static ulong Hash(ReadOnlySpan<byte> data)
    {
        unchecked
        {
            ulong h = 14695981039346656037UL;
            foreach (byte b in data) h = (h ^ b) * 1099511628211UL;
            return h;
        }
    }
}

/// <summary>
/// One description of the state serves writing, reading and hashing: a field that is synced is saved and is part of the checksum.
/// Everything is little endian.
/// </summary>
public sealed class Archive
{
    private readonly BinaryWriter? _w;
    private readonly BinaryReader? _r;
    public Archive(BinaryWriter w) => _w = w;
    public Archive(BinaryReader r) => _r = r;
    public bool Reading => _r is not null;

    public void Sync(ref int v) { if (_w is not null) _w.Write(v); else v = _r!.ReadInt32(); }
    public void Sync(ref long v) { if (_w is not null) _w.Write(v); else v = _r!.ReadInt64(); }
    public void Sync(ref ulong v) { if (_w is not null) _w.Write(v); else v = _r!.ReadUInt64(); }
    public void Sync(ref bool v) { if (_w is not null) _w.Write(v); else v = _r!.ReadBoolean(); }

    public void Sync(ref int[] v) { int n = v.Length; Size(ref n); if (Reading) v = new int[n]; for (int i = 0; i < n; i++) Sync(ref v[i]); }
    public void Sync(ref long[] v) { int n = v.Length; Size(ref n); if (Reading) v = new long[n]; for (int i = 0; i < n; i++) Sync(ref v[i]); }
    public void Sync(ref bool[] v) { int n = v.Length; Size(ref n); if (Reading) v = new bool[n]; for (int i = 0; i < n; i++) Sync(ref v[i]); }

    public void Sync(List<int> list)
    {
        int n = list.Count; Size(ref n);
        if (Reading) { list.Clear(); for (int i = 0; i < n; i++) list.Add(_r!.ReadInt32()); }
        else foreach (int v in list) _w!.Write(v);
    }

    public void Sync<T>(List<T> list) where T : ISynced, new()
    {
        int n = list.Count; Size(ref n);
        if (Reading) { list.Clear(); for (int i = 0; i < n; i++) { var t = new T(); t.Sync(this); list.Add(t); } }
        else foreach (var t in list) t.Sync(this);
    }

    private void Size(ref int n)
    {
        Sync(ref n);
        if (n is < 0 or > 1_000_000) throw new InvalidDataException("Damaged save: impossible list size.");
    }
}

public interface ISynced { void Sync(Archive a); }

/// <summary>A save is a compressed snapshot of the whole state, tied to the content it was played with.</summary>
public static class SaveGame
{
    private const uint Magic = 0x31583453; // "S4X1"
    public const int FormatVersion = 10;

    public static void Write(string path, World world)
    {
        string temp = path + ".tmp";
        using (var file = File.Create(temp)) Write(file, world);
        File.Move(temp, path, overwrite: true); // a crash while writing never damages the previous save
    }

    public static World Read(string path, Content content) { using var file = File.OpenRead(path); return Read(file, content); }

    public static void Write(Stream stream, World world)
    {
        byte[] state = world.StateBytes();
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(Magic); w.Write(FormatVersion); w.Write(world.Content.Hash); w.Write(state.Length); w.Write(IntMath.Hash(state));
        w.Flush();
        using var z = new DeflateStream(stream, CompressionLevel.Fastest, leaveOpen: true);
        z.Write(state);
    }

    public static World Read(Stream stream, Content content)
    {
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (r.ReadUInt32() != Magic) throw new InvalidDataException("Not a save file.");
        int version = r.ReadInt32();
        if (version != FormatVersion) throw new InvalidDataException($"Save format {version} is not supported (this build reads {FormatVersion}).");
        if (r.ReadUInt64() != content.Hash) throw new InvalidDataException("The save was made with other content.");
        int length = r.ReadInt32(); ulong hash = r.ReadUInt64();
        if (length is < 0 or > 512 * 1024 * 1024) throw new InvalidDataException("Damaged save: impossible size.");
        byte[] state = new byte[length];
        using (var z = new DeflateStream(stream, CompressionMode.Decompress, leaveOpen: true)) z.ReadExactly(state);
        if (IntMath.Hash(state) != hash) throw new InvalidDataException("Damaged save: checksum mismatch.");
        return World.FromState(content, state);
    }
}
