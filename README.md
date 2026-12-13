# Ember Guide 6.1.0

A Windows overlay for the ten stages of [Caliath’s Ember Fusillade and Firestorm build](https://mobalytics.gg/poe-2/profile/stone-shield-jtunq9/builds/87510d85-bad1-4c12-8e3f-fcf644249130).

**[Download the Windows EXE](https://raw.githubusercontent.com/Fulgrim92/poe2-tool/main/dist/EmberGuide-6.1.0.exe)** · [Instructions](START-HERE.txt) · [Update manifest](update.json)

Windows 10 or 11 x64, .NET Framework 4.8, English game and Windows English OCR. The EXE is unsigned. Exit any older copy from the left bar before opening this one. Your saved settings stay in the same profile directory.

## Start playing

1. Run the EXE. On first launch choose **Follow level and act from Client.txt**, or enter the level and click **Apply**. Check your act and bonus points, then choose **Play**.
2. Open the passive tree with **P**. The guide takes one snapshot. Gold numbers mark up to three connected steps. Teal shows the level target. Press **Ctrl + Alt + I** to refresh after panning. **Esc** dismisses the snapshot. Turn P detection off under Settings if desired.
3. Choose the tree on the left bar to see the full route. The star marks your level target. The in-app checklist is separate from the screenshot. All allocations stay manual.
4. Right-click the bar and choose **Check for updates**. A new version can be saved beside your current EXE. Exit and open the downloaded version yourself.

![Simulated level 8 passive guidance](docs/passive-guide.png)

## How progression works

The guide budgets one point for each level above 1, plus checked two-point campaign rewards or your manual bonus total. A readable character level on the tree takes priority for that snapshot. Area levels are excluded. The route preserves earlier campaign paths and advances through campaign stages as needed. It skips disconnected sockets, weapon sets, keystones and ascendancy. A few connections through a single attribute are inferred from the [GGG tree export](https://github.com/grindinggear/poe2-skilltree-export). Check those in the game. Your real unspent points and requirements always take priority.

## Included in one EXE

- Passive route, skill and gem recommendations, gear comparisons, vendor patterns and the right-mouse Ember meter.
- Ten build plans and 16 build-specific NeverSink filter variants, installable from the app. See [NeverSink’s licence](source/NeverSink/LICENSE.txt).
- **Ctrl + Alt + B** for the guide, **Ctrl + Alt + U** for trade, **Ctrl + Alt + V** to compare a copied item and **Ctrl + Alt + F** for filters.
- Optional online icon references, external app launchers and browser searches. Third-party applications are separate. See [design notes](Shadow-Design.md).

## Privacy and updates

P snapshots are on by default. Other menu shortcuts and log tracking are optional. The meter can sample the top-left buff row once per cast press. Captures are processed locally. Read the [full controls and data handling notes](START-HERE.txt) before use. The vendor paste requires an explicit click. No automatic purchases, sales or passive allocation.

The update button contacts this repository on demand. A download must match the published length, SHA-256 and assembly version. These checks detect mismatches. They do not establish publisher identity. The app does not replace existing files or start the downloaded EXE.

## Building and testing

From Windows PowerShell with a Windows SDK and .NET Framework 4.8 installed, run these from the repository root.

```powershell
& .\source\build.ps1
Set-Location ..
.\EmberGuide.exe --quiet-test | Out-String
.\EmberGuide.exe --benchmark | Out-String
```

The build script changes the working directory to source. Quiet tests generate isolated Run-* folders using simulated inputs and off-screen rendering. They do not use the running game. For a new release, bump version attributes in source/Updates.cs, build and run the checks. Run Publish-Local.ps1 at the repository root to stage a new versioned file and manifest. Review and commit them together. Keep prior versions available for users with cached manifests.

This product isn't affiliated with or endorsed by Grinding Gear Games in any way. Game data and artwork belong to their respective owners. Read the [GGG developer guidelines](https://www.pathofexile.com/developer/docs) before use.
