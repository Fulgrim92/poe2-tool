# Ember Guide 6.3.0

A Windows overlay for the ten stages of [Caliath’s Ember Fusillade and Firestorm build](https://mobalytics.gg/poe-2/profile/stone-shield-jtunq9/builds/87510d85-bad1-4c12-8e3f-fcf644249130).

**[Download the Windows ZIP](https://raw.githubusercontent.com/Fulgrim92/poe2-tool/main/dist/EmberGuide-6.3.0.zip)** · [EXE only](dist/EmberGuide-6.3.0.exe) · [Instructions](START-HERE.txt) · [Update manifest](update.json)

Extract the ZIP before launching. The ZIP includes the standalone Windows app, a guide and eight optional Tight filters. No admin access is needed. A Windows security alert was reported for the old 6.2.1 executable. Leave that file blocked. This version removes keyboard simulation and the clipboard listener. If Windows blocks the new file, stop and check Protection History. No antivirus exclusions are required.

Windows 10 or 11 x64, .NET Framework 4.8, English game and Windows English OCR. The EXE is unsigned. Exit any older copy from the left bar before opening this one. Your saved settings stay in the same profile directory.

## Start playing

1. Run the EXE. On first launch choose **Follow level and act from Client.txt**, or enter the level and click **Apply**. Check your act and bonus points, then choose **Play**.
2. Press **P** in PoE 2 and hold the view still. The double gold ring marks your next passive. Click through it to allocate the point yourself. Smaller rings mark up to two more connected steps when visible. A teal line leads from a recognised allocated neighbour.
3. After spending a point, zooming or panning, **click the tree icon on the left bar** or press **Ctrl + Alt + T** with PoE 2 in front. Markers use a single snapshot and expire after ten seconds. They stay at the original screen coordinates until refreshed or dismissed. **Ctrl + Alt + X** clears them. **Shift-click** the tree icon to open the full planner and its separate checklist.
4. Right-click the bar and choose **Check for updates**. A new version can be saved beside your current EXE. Exit and open the downloaded version yourself.

![Simulated level 8 passive guidance](docs/passive-guide.png)

## Ember Fusillade

The bottom-centre dial follows right mouse by default. Each segment represents one ember. Hold to build stacks, release at **LET GO**, then watch **WAIT** count down to the first shot and **FIRING** count down the volley. Mint digits show a count read from the buff row. **~** marks a prediction.

![Simulated Ember Fusillade cast](docs/ember-cues.png)

Open **Ctrl + Alt + A** to enable the meter and stack reading. While two or more stacks are visible, press **Ctrl + Alt + G**. Reopen **Ctrl + Alt + A** within 60 seconds and drag over the whole Ember buff, including its number. Check for a successful read. To keep custom cap and hover values, tick **Learn cast speed even with manual timing** and save. Take one **Ctrl + Alt + G** sample partway through each of three separate holds starting from empty, after two casts but before full. Holding the button alone does not capture repeated samples.

## Price check and loot filters

1. Press **Ctrl + Alt + U**, enter the exact league name and click **Apply**. The default is Standard.
2. Hover an identified English item in PoE 2, press **Ctrl + C**, then **Ctrl + Alt + D**. A price card appears over the game for 15 seconds. **Esc** dismisses it. **Trade listings** opens a browser search for a closer look. Copy again before each check.
3. Supported currency stacks show the total and unit price. Named uniques show a reference value or variant range, with corrupted versions separated. [poe.ninja](https://poe.ninja/docs/api) updates PoE 2 roughly hourly. The timestamp shows when the app fetched the data.
4. For rares, use **Trade → Add copied offers** to import priced items in your league. The card compares the same slot and corruption status using up to two supported stats with similar rolls. It shows a median for three or more matches in one currency. One or two matches show low-confidence asking prices. Without matches, check the listing directly. The app does not fetch live rare listings.

![Example price check with simulated rates](docs/price-example.png)

- Press **Ctrl + Alt + F** and choose **Tight → Install this preset**. Refresh **Options → Game → Item Filter** in PoE 2 and select the new filename. Existing files are kept. [Standalone Tight filters](dist/EmberGuide-Tight-6.2.1.zip) are also available.
- Tight uses NeverSink Strict for campaign areas and Very Strict for maps. Exact build bases have priority over custom hides. Fewer ordinary weapons, armour and single low-tier supplies are shown. Some potentially valuable off-build rares can be hidden. Select Focus or Standard for more drops.

## How progression works

The guide budgets one point for each level above 1, plus checked two-point campaign rewards or your manual bonus total. A readable character level on the tree takes priority for that snapshot. Area levels are excluded. The route preserves earlier campaign paths and advances through campaign stages as needed. It skips disconnected sockets, weapon sets, keystones and ascendancy. A few connections through a single attribute are inferred from the [GGG tree export](https://github.com/grindinggear/poe2-skilltree-export). Check those in the game. Your real unspent points and requirements always take priority.

## Included in one EXE

- Passive route, skill and gem recommendations, gear comparisons, vendor patterns and the right-mouse Ember meter.
- Ten build plans and 24 build-specific NeverSink filter variants, installable from the app. See [NeverSink’s licence](source/NeverSink/LICENSE.txt).
- **Ctrl + Alt + B** for the guide, **Ctrl + Alt + U** for trade, **Ctrl + Alt + V** to compare a copied item and **Ctrl + Alt + F** for filters.
- Optional online icon references, external app launchers and browser searches. Third-party applications are separate. See [design notes](Shadow-Design.md).

## Privacy and updates

P snapshots are on by default. Other menu shortcuts and log tracking are optional. The meter can sample the top-left buff row once per cast press. Captures are processed locally. Read the [full controls and data handling notes](START-HERE.txt) before use. A vendor search click copies a pattern. Paste it yourself with Ctrl + V. No automatic purchases, sales or passive allocation.

Price checks request public league and category data from poe.ninja on demand for supported currency and unique items. The copied item stays local until you choose to open a trade search, which includes the league and search terms.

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
