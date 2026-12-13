# Ember Companion 1.0

[Download EmberCompanion.exe](https://raw.githubusercontent.com/Fulgrim92/poe2-tool/main/companion/EmberCompanion.exe) · [Full view](full.png) · [Compact view](compact.png)

Offline Windows x64 viewer for the ten Caliath Stormweaver plans. Requires .NET Framework 4.8. The executable is unsigned. Leave Windows protections enabled. If Windows blocks it, stop and check Protection History. Keep the older 6.3.0 desktop release blocked.

1. Open EmberCompanion.exe. No installer or admin rights are required.
2. Click **Add plans to PoE 2** and confirm. The app creates missing plan files in Documents under My Games, Path of Exile 2, BuildPlanner. It leaves existing files intact.
3. In PoE 2 press P and select the matching Ember plan in Build Planner. Switch it manually when your build stage changes.
4. Choose the same stage in the companion. Enter your level, bonus passive points and the number of steps already completed on this route. Click **Apply**. The first point is available at level 2. Confirm allocations with **Taken**. Check any inferred links, weapon sets, sockets, ascendancies and respecs in the game.
5. Toggle **Pinned** to keep the panel on top. **Compact** keeps the next three steps visible on shorter screens. Expand the window to see the map and change stages. The Gems tab keeps a checklist per parent gem. Gear shows target rolls. Price calculates a median from three or more asking prices entered manually, using one currency.

Only manual progress and settings are stored under `%LOCALAPPDATA%\EmberCompanion\progress.json`. Prices stay in memory. This independent app uses no network, clipboard, game input, global hotkeys or screen capture. It does not read live Ember stacks. It does not install or launch the desktop overlay.

The included EXE has SHA-256 `0F9FF38EDF46FB0A9C3A025DACDD40B685E7044373781FD03B9C44558EC616DF`. This identifies the download and is not a digital signature.

## Developer checks

Run `build.ps1` from Windows PowerShell with Node.js and the .NET Framework compiler installed. The build reads only the JSON data block in the web guide and embeds ten original .build files from source/plans. Run `.\EmberCompanion.exe --check | Out-String` in a writable directory to check the data, off-screen panels and sample exports. This writes a new test directory and never opens a game window or writes into the actual BuildPlanner folder.

This product is independent of Grinding Gear Games. See the [project notes](../README.md) for build data and credits.
