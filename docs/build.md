# Build from source

You need PowerShell 7, the .NET 9 runtime or later, and a Windows installation of *Oxygen Not Included*. The .NET SDK is not required.

```powershell
pwsh -NoProfile -File ./build.ps1 -ManagedPath 'C:/Program Files (x86)/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data/Managed'
```

The first build downloads Roslyn 4.14.0 from NuGet into `.tools/` and checks its SHA-256. To use another compiler, pass `-CompilerDll` with the path of its `csc.dll`.

The mod is written to `dist/ONI-Console-Plus/`. Copy that folder into `Documents/Klei/OxygenNotIncluded/mods/Local/` to try it. The game's assemblies are only referenced; do not commit them.

## Where things are

| Path | Contents |
| --- | --- |
| `src/ConsoleMod.cs`, `src/FeaturePatches.cs` | Entry point; applies each Harmony patch separately and turns off switches whose patches fail |
| `src/ConsoleUI*.cs` | The console component, one file per area of the window |
| `src/UiKit.cs`, `src/UiTheme.cs`, `src/UiControls.cs` | Widgets and palette |
| `src/MapActions.cs`, `src/MapUndo.cs`, `src/BrushPreview.cs` | Map tools |
| `src/ConsoleUI.RightClick.cs`, `src/InputGate.cs` | Mouse and keyboard input |
| `src/translations/` | One JSON file per language; `en.json` is the fallback |

A patch that a colony switch depends on is marked `[RequiredFor(Cheat.…)]`.

On Windows with the .NET Desktop runtime 9 or newer, run `pwsh -NoProfile -File ./tools/test-map.ps1 -ManagedPath <Managed folder>` to test blueprint disk round trips, fog, neutronium protection, border rules, grid sizing and mesh generation with the game's managed types outside Unity. In a disposable colony with Debug and Sandbox off, separately check the Debug panel speed controls, placement, teleportation, camera restoration, terrain appearance, preview colors, collision rejection, a save/reload and both paste modes.
