"""Records the demo film of the game with no visible window, keeps its clips and puts them together with ffmpeg.

Usage: python tools/demo.py --godot <console exe> --out demo.mp4 [--music song.wav] [--language es] [--work folder]
Needs ffmpeg. The game must be built first.
"""
import argparse
import re
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

FPS = 30
HALF = 13  # the clip that begins the second half
root = Path(__file__).resolve().parent.parent
p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument("--godot", required=True)
p.add_argument("--out", required=True)
p.add_argument("--music")
p.add_argument("--language", default="es")
p.add_argument("--work", help="where the raw film goes (several GB); a temporary folder if missing")
a = p.parse_args()



def record(folder, part, first, last):
    """One part of the film: its raw file and its clips, as (first frame, last frame, words)."""
    raw = Path(folder) / f"raw{part}.avi"
    run = subprocess.run([sys.executable, str(root / "tools/run-hidden.py"), "--timeout", "400", a.godot, "--path", str(root / "game"), "--resolution", "1920x1080", "--write-movie", str(raw),
                          "--fixed-fps", str(FPS), "--", "--demo", "--size", "1920x1080", "--language", a.language, "--from", str(first), "--to", str(last)], capture_output=True)
    text = run.stdout.decode("utf-8", "replace")
    print("\n".join(l for l in text.splitlines() if re.search("FAILED|ERROR|Exception|stopped|^end:|   at ", l)), flush=True)
    if run.returncode:
        raise SystemExit(f"part {part} failed with {run.returncode}")
    return raw, [(part, int(m[1]), int(m[2]), m[3]) for m in re.finditer(r"^CLIP (\d+) (\d+) ?(.*?)\r?$", text, re.M)]


with tempfile.TemporaryDirectory(dir=a.work, ignore_cleanup_errors=True) as folder:
    # two halves at once: each one skips the clips of the other
    with ThreadPoolExecutor() as pool:
        halves = list(pool.map(lambda x: record(folder, *x), [(0, 0, HALF), (1, HALF, 999)]))
    clips = [c for _, some in halves for c in some]
    parts, joined, at = [], [], 0.0
    for i, (part, first, last, words) in enumerate(clips):
        start, end = (first + 2) / FPS, (last - 1) / FPS
        same = i > 0 and words and clips[i - 1][3] == words
        fade = "" if same else ",fade=t=in:d=0.3"
        if i + 1 == len(clips) or not words or clips[i + 1][3] != words:
            fade += f",fade=t=out:st={end - start - .3:.3f}:d=0.3"
        parts.append(f"[{part}:v]trim={start:.3f}:{end:.3f},setpts=PTS-STARTPTS{fade}[v{i}]")
        joined.append(f"[v{i}]")
        at += end - start
    graph = ";".join(parts) + ";" + "".join(joined) + f"concat=n={len(clips)}:v=1:a=0,format=yuv420p[v]"
    call = ["ffmpeg", "-y", "-v", "error", "-i", str(halves[0][0]), "-i", str(halves[1][0])]
    if a.music:
        call += ["-stream_loop", "-1", "-i", a.music]
        graph += f";[2:a]atrim=0:{at:.3f},afade=t=in:d=1.5,afade=t=out:st={at - 3:.3f}:d=3,loudnorm=I=-18:TP=-2[a]"
    call += ["-filter_complex", graph, "-map", "[v]"] + (["-map", "[a]", "-c:a", "aac", "-b:a", "160k", "-ar", "48000"] if a.music else [])
    subprocess.run(call + ["-c:v", "libx264", "-preset", "medium", "-crf", "22", "-movflags", "+faststart", a.out], check=True)
    print(f"{a.out}: {at:.0f} s, {len(clips)} clips, {Path(a.out).stat().st_size / 1e6:.0f} MB")
