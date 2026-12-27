namespace Space4X.Host;

/// <summary>Watches how long the pictures take, and says when a computer needs an easier level. It never asks for a finer one: a level that comes and goes is worse than a low one.</summary>
public sealed class Pace
{
    public const double Window = 4; private double _time; private int _frames, _slow;

    /// <summary>True when two windows in a row were too slow. A single long picture, as when a game loads, does not count.</summary>
    /// <param name="refresh">Pictures a second that the screen can show; zero or less when it is not known. A slow screen is not a slow computer.</param>
    public bool TooSlow(double seconds, double refresh)
    {
        if (!(seconds > 0) || seconds > .4) return false; _time += seconds; _frames++; if (_time < Window) return false;
        double mean = _time / _frames, limit = Math.Max(.0225, refresh > 0 ? 1.35 / Math.Clamp(refresh, 24, 500) : 0); _time = 0; _frames = 0; _slow = mean > limit ? _slow + 1 : 0; if (_slow < 2) return false; _slow = 0; return true;
    }

    /// <summary>What was seen until now no longer counts.</summary>
    public void Reset() { _time = 0; _frames = _slow = 0; }
}
