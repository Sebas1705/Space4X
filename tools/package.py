"""Makes the Windows packages of the game: a folder that needs nothing installed, a zip of it, an installer, what the game reads to update itself, and their checksums.

Usage: python tools/package.py [--godot PATH] [--iscc PATH] [--out FOLDER]
Godot is the .NET console executable of the version in game/Space4X.Game.csproj, from --godot or the variable GODOT.
Its export templates must be installed. The installer needs Inno Setup 6 (ISCC.exe), from --iscc, the variable ISCC or its usual folders;
without it the installer and the update file are left out. What is new comes from tools/installer/news.json. Nothing is uploaded anywhere.
"""
import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
README = """Space4X {version}

ES  Haz doble clic en Space4X.exe. No necesita nada más. Deja todos los archivos juntos en esta carpeta.
    Si Windows avisa de que no conoce el programa, es porque no lleva firma: "Más información" y "Ejecutar de todas formas".
    Si va lento, abre el menu (Esc) y baja la calidad de imagen.
    Las partidas y los ajustes se guardan en %APPDATA%\\Space4X, y siguen ahí si desinstalas el juego. Al abrirse, el juego solo pregunta a GitHub si hay una versión nueva; se apaga en el menú.

EN  Double-click Space4X.exe. It needs nothing else. Keep all files together in this folder.
    If Windows says that it does not know the program, that is because it is not signed: "More info" and "Run anyway".
    If it is slow, open the menu (Esc) and lower the picture quality.
    Games and settings are kept in %APPDATA%\\Space4X, and stay there if you uninstall the game. On start the game only asks GitHub for a newer version; you can turn that off in the menu.

----
Space4X is copyright (c) 2026 Sebas1705, under the MIT License. The folder "licenses" has it, and those of everything else inside.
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


def find_iscc(given: str | None) -> str | None:
    folders = [os.environ.get(x) for x in ("ProgramFiles(x86)", "ProgramFiles")] + [os.path.join(os.environ.get("LOCALAPPDATA", ""), "Programs")]
    known = [given, os.environ.get("ISCC"), shutil.which("iscc"), *(os.path.join(f, "Inno Setup 6", "ISCC.exe") for f in folders if f)]
    return next((x for x in known if x and Path(x).is_file()), None)


def licences(folder: Path, godot: str, icon: Path) -> bool:
    """Puts the licences of everything that is inside in the package, and draws the icon of the installer."""
    to = folder / "licenses"
    to.mkdir()
    shutil.copy(ROOT / "LICENSE", to / "Space4X.txt")
    for f in (ROOT / "game/fonts").glob("*-OFL.txt"):
        shutil.copy(f, to / f.name)
    dotnet = Path(os.environ.get("DOTNET_ROOT") or Path(shutil.which("dotnet") or "").resolve().parent)
    for f in ("LICENSE.txt", "ThirdPartyNotices.txt"):
        if not (dotnet / f).is_file():
            print(f"{f} of .NET was not found in {dotnet}.")
            return False
        shutil.copy(dotnet / f, to / f"dotnet-{f}")
    subprocess.run([godot, "--headless", "--script", str(ROOT / "tools/installer/prepare.gd"), "--", str(ROOT / "game/icon.svg"), str(icon), str(to / "Godot.txt")], capture_output=True, cwd=icon.parent)
    return icon.is_file() and (to / "Godot.txt").is_file()


def main() -> int:
    p = argparse.ArgumentParser()
    p.add_argument("--godot", default=os.environ.get("GODOT"))
    p.add_argument("--iscc")
    p.add_argument("--out", type=Path, default=ROOT / "artifacts")
    a = p.parse_args()
    if not a.godot or not Path(a.godot).is_file():
        print("Godot was not found: pass --godot or set GODOT.")
        return 2
    version = re.search(r"<Version>(.+?)</Version>", (ROOT / "Directory.Build.props").read_text(encoding="utf-8")).group(1)
    if f'config/version="{version}"' not in (ROOT / "game/project.godot").read_text(encoding="utf-8"):
        print("Directory.Build.props and game/project.godot have different versions.")
        return 1
    news = json.loads((ROOT / "tools/installer/news.json").read_text(encoding="utf-8"))
    if news["version"] != version or not all(0 < len(news[x]) <= 5 and all(0 < len(line) <= 140 for line in news[x]) for x in ("en", "es")):
        print(f"tools/installer/news.json must tell what is new in {version}: up to five lines of 140 letters in each language.")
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
    env = os.environ | {"MSBUILDDISABLENODEREUSE": "1", "UseSharedCompilation": "false", "DOTNET_CLI_USE_MSBUILD_SERVER": "0"}  # helpers that stay alive keep Godot waiting for ever
    for step in (["--import"], ["--export-release", "Windows", str(exe)]):
        r = subprocess.run([a.godot, "--headless", "--path", str(ROOT / "game"), *step], capture_output=True, text=True, encoding="utf-8", errors="replace", env=env)
        bad = [x for x in (r.stdout + r.stderr).splitlines() if "ERROR" in x or "error CS" in x]
        if r.returncode or bad:
            print("\n".join(bad[:20]) or r.stdout[-2000:])
            return 1
    if not exe.exists() or not any(folder.glob("data_*/Space4X.Game.dll")):
        print("The package is not complete. Are the export templates installed?")
        return 1
    (folder / "README.txt").write_text(README.format(version=version), encoding="utf-8-sig", newline="\r\n")
    icon = Path(tempfile.mkdtemp()) / "space4x.ico"
    if not licences(folder, a.godot, icon):
        print("The licences or the icon could not be written.")
        return 1
    archive = folder.parent / f"{name}.zip"
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        for f in sorted(folder.rglob("*")):
            if f.is_file():
                z.write(f, Path(name) / f.relative_to(folder))
    size = sum(f.stat().st_size for f in folder.rglob("*") if f.is_file())
    print(f"{folder}  {size / 1e6:.0f} MB\n{archive}  {archive.stat().st_size / 1e6:.0f} MB")
    made = [archive]
    iscc = find_iscc(a.iscc)
    if iscc:
        setup = folder.parent / f"{name}-setup.exe"
        setup.unlink(missing_ok=True)
        r = subprocess.run([iscc, "/Qp", f"/DVersion={version}", f"/DSource={folder}", f"/DOut={folder.parent}", f"/DIcon={icon}", str(ROOT / "tools/installer/space4x.iss")], capture_output=True, text=True, errors="replace")
        if r.returncode or not setup.is_file():
            print((r.stdout + r.stderr)[-2000:])
            return 1
        made.append(setup)
        print(f"{setup}  {setup.stat().st_size / 1e6:.0f} MB")
        key = subprocess.run(["dotnet", "run", "-c", "Release", "--project", str(ROOT / "tools/Space4X.Runner"), "--", "save-key"], capture_output=True, text=True, env=env).stdout.strip()
        if not re.fullmatch(r"\d+\.\d+\.[0-9a-f]{16}", key):
            print("The runner did not tell which saves this version opens.")
            return 1
        update = folder.parent / "Space4X-update.json"  # the game asks for it by this name
        about = {"version": version, "size": setup.stat().st_size, "sha256": hashlib.sha256(setup.read_bytes()).hexdigest(), "saves": key, "en": news["en"], "es": news["es"]}
        update.write_text(json.dumps(about, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
        made.append(update)
        print(update)
    else:
        print("Inno Setup 6 was not found, so there is no installer.")
    sums = folder.parent / f"Space4X-{version}-SHA256SUMS.txt"
    sums.write_text("".join(f"{hashlib.sha256(f.read_bytes()).hexdigest()}  {f.name}\n" for f in made), encoding="utf-8", newline="\n")
    print(sums)
    return 0


if __name__ == "__main__":
    sys.exit(main())
