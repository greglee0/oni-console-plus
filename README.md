# ONI Console+

**English** · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [한국어](README.ko.md)

A colony console for *Oxygen Not Included*. Press **O** in a colony, or click the Oxygen icon at the right edge of the screen.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) · [Download](https://github.com/greglee0/oni-console-plus/releases/latest) · [Changelog](CHANGELOG.md) · [Build from source](docs/build.md) · [Origin](NOTICE.md)

![The console: map tools and colony switches on the left, the generator on the right](docs/screenshots/console-generator.jpg)

## Place anything

Search materials, items, critters, plants and buildings, then click the map to place them. The window at the right sets what applies to the chosen thing: mass and temperature, a plant's growth and mutation, a critter's age and taming, an egg's progress, food freshness, or the material of each building part. Right-click an entry for batches, delivery to a duplicant, or favorites.

| Plants by growth stage and mutation | Buildings in the material you pick |
| --- | --- |
| ![Plants by growth stage and mutation](docs/screenshots/placing-plants.jpg) | ![Buildings in the material you pick](docs/screenshots/building-materials.jpg) |

## Map tools

**O → Debug panel** provides pause, normal speeds and 10×, free and instant construction controls, duplicant spawning, teleportation and map actions. No native Debug or Sandbox mode required.

**Neutronium is protected by default.** Settings → General → Allow neutronium removal opts in across saves. Protection also blocks overwriting neutronium with a blueprint or undoing a new neutronium placement. Back up before removing any.

**Coordinates & grid** measures a rectangle in local cells, fits the world without revealing it and can keep grid lines visible during construction. Straight terrain edges only affect rendering. **Level borders** previews the bottom, left or right edge at 1–6 cells thick before applying. Green fills, red cuts to vacuum. Corners and the outermost layer are retained. By default only filling is permitted.

Fill, sample, change temperature, clear debris, destroy by object type, and reveal the map. One click starts a tool, and the small window switches between them. The affected cells are outlined, strokes can be painted, and the last one can be undone.

![The Destroy tool outlines what it will affect](docs/screenshots/map-tool.jpg)

**Map brush** paints terrain (initially neutronium), adds or removes natural backwalls and fog, and places geysers. Fog edits saved visibility, not the simulation clock. Use Destroy → Backwall for constructed walls. Neither Debug nor Sandbox is required.

**Blueprints**: choose a slot, drag a visible rectangle and save. In another colony, select that slot and a mode, preview the rectangle, click its lower-left corner and confirm. Three slots are shared across saves (16,384 cells and 32 MiB each). **Back up first**: Instant replaces terrain, backwalls and loose items and cannot be undone. Choose an area without buildings or living occupants and unpause to finish. Templates include whole regular buildings, some contents and settings, loose items, plants, critters and geysers, not duplicants, special structures or jobs. Build orders are not recommended: they only queue valid buildings, and results depend on materials, support and build order.

## Duplicant editor

Change or lock vitals, unlock skills, add or remove traits, rename, and teleport.

![Duplicant list, values and traits](docs/screenshots/duplicant-editor.jpg)

## Choose your starting duplicants

Off by default. Turn it on under **Options → Start & printing pod**. Each card then gets a **Choose…** button for the person, name, up to three interests, traits, and reactions to stress and joy.

| A button on each card | Looks, interests and traits |
| --- | --- |
| ![A button on each card](docs/screenshots/choose-starting-duplicants.jpg) | ![Looks, interests and traits](docs/screenshots/duplicant-designer.jpg) |

## Printing pod: reroll and choose

Off by default, on the same page. **Reroll** draws one card again, **Reroll all** the whole pod, and **Choose…** picks the duplicant or the contents and amount of a care package.

| Reroll and choose on every card | Every care package, with its amount |
| --- | --- |
| ![Reroll and choose on every card](docs/screenshots/printing-pod.jpg) | ![Every care package, with its amount](docs/screenshots/care-packages.jpg) |

## Colony switches

For the current colony only. All of them are off again after a load.

| Switch | Effect |
| --- | --- |
| Free construction | Build from the game's menu without research or materials |
| Quick construction | Construction takes one game second; the time can be changed |
| Instant research | The selected research finishes at once |
| Unlimited items | Using stock does not reduce it |
| Duplicant god mode | No damage, suffocation, hunger or stress |
| Free power | Machines run without power or wires |
| All research complete | Everything counts as researched while it is on |

## Settings

Hotkey, language, batch size, construction time, blueprint printing speed, difficulty and defaults for new colonies, sorted into pages. **Options** in the Mods menu opens the same settings.

Languages in the game: 简体中文, 繁體中文, English, Deutsch, Русский, 한국어.

![Settings, sorted into pages](docs/screenshots/settings.jpg)

## Controls

| Input | Effect |
| --- | --- |
| **O** (can be changed) | Open or close the console |
| Left click, or hold and drag | Use the tool. Temperature and Destroy can be painted |
| Right click | Put the tool away and return to the map. Holding the button pans the view |
| Esc | Return to the console, then close it |

## Before you use it

- Back up your save before large edits. Undo restores terrain and temperature, but not destroyed buildings, plants, critters or items.
- Do not enable BCONI at the same time. Both mods change the same game methods.
- Turning on sandbox mode for a save permanently disables achievements for it. The console asks first.

## Install

- **Steam Workshop** (recommended): [subscribe](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580), then enable **ONI Console+** in the Mods menu. Updates arrive by themselves.
- **Manually**: put the `ONI-Console-Plus` folder from the [latest release](https://github.com/greglee0/oni-console-plus/releases/latest) into `Documents/Klei/OxygenNotIncluded/mods/Local/`. Use one of the two, not both.

## License

[MIT](LICENSE). The features are modeled on BCONI by Menma, and the code was written with Claude and GPT; see [Origin](NOTICE.md). Not affiliated with Klei Entertainment.
