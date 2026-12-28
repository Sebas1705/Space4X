# Release

A version is a tag `vX.Y.Z` on `main`, with a GitHub Release that has the Windows installer, the zip and their SHA-256. The packages are built on a PC: no workflow does it yet.

1. Put the same version in `Directory.Build.props` and `game/project.godot`, and write its section in `CHANGELOG.md`. Say there whether saves of the version before still open.
2. Run `dotnet test -c Release` and every part of the self-check of the interface.
3. Build with `python tools/package.py --godot <godot>`. It needs the .NET edition of Godot 4.8 with its export templates, and Inno Setup 6.
4. Install the result in a folder with spaces, play, install it again on top and remove it. `Space4X-X.Y.Z-windows-setup.exe /VERYSILENT /DIR=<folder>` does it without questions.
5. Merge to `main` and wait until its CI is green.
6. `git tag vX.Y.Z`, push the tag and create the release with the three files.
7. Download the files from the release and compare them with `SHA256SUMS`.

- The installer (`tools/installer/space4x.iss`) works for the current user, without an administrator. Never change its `AppId`: Windows would take the next version for another program.
- Saves are in `%APPDATA%\Space4X`. The installer never touches them.
- Nothing is signed, so Windows warns whoever opens it for the first time.
- Versions up to 0.27.0 in older documents are those of the prototype. Prototype 0.27.0 became 0.1.0.
