# 33. The game updates itself when the player says so

Accepted, 2026-12-28.

**Context.** 0.1.0 never went online, so nobody who had it could know about a newer version. Updating meant finding the page, downloading the installer and running it. The files are not signed.

**Decision.**
- **One small file tells everything.** Each release carries `Space4X-update.json`: version, size and SHA-256 of the installer, which saves it opens, and what is new in both languages. The game asks for it on start at the fixed address of the latest release. A plain file has no request limit, unlike the API of GitHub.
- **Nothing about the player is sent**, and looking on start can be turned off in the menu. GitHub sees the address of the computer, as any web page does.
- **Nothing happens by itself.** The menu shows a line. A card tells what is new and whether saves will open. Only its button downloads.
- **The file cannot send the game elsewhere.** Addresses are made in `Updates.cs` from the version, which must be three plain numbers.
- **What arrives is checked** for size and SHA-256, and again when it is started. Anything else is deleted.
- **The game is saved first.** If that fails, nothing is installed.
- **Our installer does the work**: silent, in the folder of the game. It waits until the game has closed, using a mutex, and opens it again. The next start tells whether it worked.
- **A copy from the zip is not touched**: its card opens the page of the release.
- **Saves open or not, exactly**: `SimHost.SaveKey` joins both save formats and the hash of the rules.

**Alternatives.** A library for updates such as Velopack brings smaller downloads, and also another installer and format to depend on. Replacing files from the game itself would need a second program. Downloading alone, without asking, takes a decision that belongs to the player.

**Checked.** 0.1.9 was installed in a folder with spaces and accents and updated itself to 0.2.0 from a server on the same computer: 22 seconds from its start to the new one being open, with files equal to the package. Self-check part `update` covers the rest: nobody answers, damaged file, stopped download, a game that cannot be saved, both languages and three sizes.

**Consequences.**
- Whoever has 0.1.0 has to update by hand once.
- The checksum comes from the same place as the installer. It finds damage, but does not protect from somebody who takes over the GitHub account. Only signing would.
- The whole installer is downloaded each time, about 92 MB.
- The names of the files of a release, the mutex and `AppId` can no longer change.
