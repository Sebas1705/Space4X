"""Makes a Windows package of the game: a folder that needs nothing installed, and a zip of it.

Usage: python tools/package.py [--godot PATH] [--out FOLDER]
Godot is the .NET console executable of the version in game/Space4X.Game.csproj, from --godot or the variable GODOT.
Its export templates must be installed. Nothing is uploaded anywhere.
"""
import argparse
import os
import re
import shutil
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
README = """Space4X {version}

ES  Haz doble clic en Space4X.exe. No hay que instalar nada. Deja todos los archivos juntos en esta carpeta.
    Si Windows avisa de que no conoce el programa, es porque no lleva firma: "Más información" y "Ejecutar de todas formas".
    Si va lento, abre el menu (Esc) y baja la calidad de imagen.
    Las partidas y los ajustes se guardan en %APPDATA%\\Space4X. El juego no se conecta a internet.

EN  Double-click Space4X.exe. There is nothing to install. Keep all files together in this folder.
    If Windows says that it does not know the program, that is because it is not signed: "More info" and "Run anyway".
    If it is slow, open the menu (Esc) and lower the picture quality.
    Games and settings are kept in %APPDATA%\\Space4X. The game never goes online.

----
Made with Godot Engine. Copyright (c) 2014-present Godot Engine contributors. Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.
It includes the .NET runtime. Copyright (c) .NET Foundation and Contributors. Both under the MIT License:

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files
(the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge,
publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR
ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH
THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
"""


def main() -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--godot", default=os.environ.get("GODOT"))
    p.add_argument("--out", type=Path, default=ROOT / "artifacts")
    a = p.parse_args()
    if not a.godot or not Path(a.godot).is_file():
        print("Godot was not found: pass --godot or set GODOT.")
        return 2
    version = re.search(r"<Version>(.+?)</Version>", (ROOT / "Directory.Build.props").read_text(encoding="utf-8")).group(1)
    if f'config/version="{version}"' not in (ROOT / "game/project.godot").read_text(encoding="utf-8"):
        print("Directory.Build.props and game/project.godot have different versions.")
        return 1
    name = f"Space4X-{version}-windows"
    folder = a.out.resolve() / name
    if folder.exists():
        if not (folder / "Space4X.exe").exists() and any(folder.iterdir()):
            print(f"{folder} holds something else.")
            return 1
        shutil.rmtree(folder)
    folder.mkdir(parents=True)
    exe = folder / "Space4X.exe"
    for step in (["--import"], ["--export-release", "Windows", str(exe)]):
        r = subprocess.run([a.godot, "--headless", "--path", str(ROOT / "game"), *step], capture_output=True, text=True, encoding="utf-8", errors="replace")
        bad = [x for x in (r.stdout + r.stderr).splitlines() if "ERROR" in x or "error CS" in x]
        if r.returncode or bad:
            print("\n".join(bad[:20]) or r.stdout[-2000:])
            return 1
    if not exe.exists() or not any(folder.glob("data_*/Space4X.Game.dll")):
        print("The package is not complete. Are the export templates installed?")
        return 1
    (folder / "README.txt").write_text(README.format(version=version), encoding="utf-8-sig", newline="\r\n")
    archive = folder.parent / f"{name}.zip"
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for f in sorted(folder.rglob("*")):
            if f.is_file():
                z.write(f, Path(name) / f.relative_to(folder))
    size = sum(f.stat().st_size for f in folder.rglob("*") if f.is_file())
    print(f"{folder}  {size / 1e6:.0f} MB\n{archive}  {archive.stat().st_size / 1e6:.0f} MB")
    return 0


if __name__ == "__main__":
    sys.exit(main())
