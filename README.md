# ONI Console+

[简体中文](README.zh-CN.md) · [Changelog](CHANGELOG.md) · [Build from source](docs/build.md) · [Origin](NOTICE.md)

A colony console for *Oxygen Not Included*. Press **O** in a colony, or click the Oxygen icon at the right edge of the screen.

![The console with the colony switches and the generator](docs/screenshots/console-generator.png)

## Features

- **Generator**: search materials, items, critters, plants and buildings, then click the map to place them. Set quantity, mass and temperature where they apply. Right-click an entry for batches, delivery to a duplicant, or favorites.
- **Map tools**: fill, sample, change temperature, clear debris, destroy by object type, and reveal the map. One click starts a tool, and a small window next to the map switches between them. The affected cells are outlined, strokes can be painted, and the last one can be undone.
- **Duplicant editor**: change or lock vitals, unlock skills, add or remove traits, rename, and teleport.
- **Colony switches**: free construction, quick construction, instant research, unlimited items, invincible duplicants, free power and all research. They are off again after every load.
- **Settings**: hotkey, default batch size, construction time, blueprint printing speed, difficulty, defaults for new colonies, and language. Also under **Options** in the Mods menu. Languages: 简体中文, 繁體中文, English, Deutsch, Русский, 한국어.

| Destroy tool | Duplicant editor |
| --- | --- |
| ![Destroy tool with the affected cells outlined](docs/screenshots/map-tool.png) | ![Duplicant list, values and traits](docs/screenshots/duplicant-editor.png) |

## Controls

| Input | Effect |
| --- | --- |
| **O** (can be changed) | Open or close the console |
| Left click, or hold and drag | Use the tool. Temperature and Destroy can be painted |
| Right click | Put the tool away and return to the map. Holding the button pans the view |
| Esc | Return to the console, then close it |

## Before you use it

- Back up your save before large edits. Undo restores terrain and temperature, but not destroyed buildings, plants, critters or items.
- Do not enable the original BCONI at the same time. Both mods change the same game methods.
- Turning on sandbox mode for a save permanently disables achievements for it. The console asks first.

## Install manually

Put the `ONI-Console-Plus` folder from a release into `Documents/Klei/OxygenNotIncluded/mods/Local/`, then enable **ONI Console+** in the Mods menu. Settings are stored in `mods/config/greglee0.ONIConsolePlus.json`.

## License

[MIT](LICENSE). Not affiliated with Klei Entertainment.
