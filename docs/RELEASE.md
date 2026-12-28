# Release

A version is a tag `vX.Y.Z` on `main`, with a GitHub Release that has the Windows installer, the zip, `Space4X-update.json` and their SHA-256. The packages are built on a PC: no workflow does it yet.

1. Put the same version in `Directory.Build.props` and `game/project.godot`, write its section in `CHANGELOG.md`, and tell players what is new in `tools/installer/news.json`, in both languages. Say there whether saves of the version before still open.
2. Run `dotnet test -c Release` and every part of the self-check of the interface.
3. Build with `python tools/package.py --godot <godot>`. It needs the .NET edition of Godot 4.8 with its export templates, and Inno Setup 6.
4. Install the result in a folder with spaces, play, install it again on top and remove it. `Space4X-X.Y.Z-windows-setup.exe /VERYSILENT /DIR=<folder>` does it without questions.
5. Try the update for real. Package a lower version from a copy of the repository and install it. Serve the new files from `latest/download/` and `download/vX.Y.Z/` with `python -m http.server 8791 --bind 127.0.0.1`, and run the installed game with `-- --check --only update-real --updates http://127.0.0.1:8791/`. It has to open again as the new version.
6. Merge to `main` and wait until its CI is green.
7. `git tag vX.Y.Z` and push the tag. Create the release as a draft with the four files and then publish it, so that no game finds it half done.
8. Download the files from the release and compare them with `SHA256SUMS`. Run the version before with `-- --check --only update-online`: it has to find the new one.

- The installer (`tools/installer/space4x.iss`) works for the current user, without an administrator. Never change its `AppId`: Windows would take the next version for another program.
- Never rename the files of a release: older games ask for them by name. A release marked as a pre-release is not offered to anybody.
- Saves are in `%APPDATA%\Space4X`. The installer never touches them.
- Nothing is signed, so Windows warns whoever opens it for the first time.
- Versions up to 0.27.0 in older documents are those of the prototype. Prototype 0.27.0 became 0.1.0.
