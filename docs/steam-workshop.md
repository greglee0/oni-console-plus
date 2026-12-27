# Steam Workshop

## Page text

**Title**: ONI Console+ | 缺氧控制台 Pro

```
[h1]ONI Console+[/h1]
Press [b]O[/b] in a colony, or click the Oxygen icon at the right edge of the screen.

[list]
[*][b]Generator[/b]: search and place materials, items, critters, plants and buildings, and set growth, age, temperature, building material and more in the window at the right. Right-click for batches, delivery and favorites.
[*][b]Map tools[/b]: fill, sample, change temperature, clear debris, destroy and reveal. One click starts a tool, a right click puts it away. Affected cells are outlined, strokes can be painted, and the last one can be undone.
[*][b]Duplicant editor[/b]: vitals, skills, traits, name and teleport.
[*][b]Choose duplicants and prints[/b] (off by default, turn on under Options): pick looks, interests and traits at the start and in the printing pod; reroll cards; choose care packages.
[*][b]Colony switches[/b]: free or quick construction, instant research, unlimited items, invincible duplicants, free power. All are off again after every load.
[/list]

Languages: English, 简体中文, 繁體中文, Deutsch, Русский, 한국어.

[b]Back up your save before large edits.[/b] Undo restores terrain and temperature, not destroyed objects. Do not enable BCONI at the same time.

Source code (MIT): https://github.com/greglee0/oni-console-plus
The features are modeled on BCONI by Menma, written anew around a different way of working. Written with Claude and GPT.

[h1]缺氧控制台 Pro[/h1]
在殖民地按 [b]O[/b]，或点击屏幕右侧的氧气图标打开。

[list]
[*][b]生成器[/b]：搜索并放置材料、物品、生物、植物和建筑，右侧小窗可改生长阶段、年龄、温度、建筑材料等参数。右键可批量生成、分发或收藏。
[*][b]地图工具[/b]：填充、取样、调温、清理、摧毁和揭示。点一下启用，右键退出。标出受影响的格子，可拖动涂抹，能撤销上一笔。
[*][b]复制人编辑器[/b]：状态值、技能、特质、改名和传送。
[*][b]自选复制人和打印舱[/b]（默认关闭，在「选项」里开启）：开局和打印舱都能指定外观、特长和特质，可刷新卡片，可自选补给包。
[*][b]殖民地开关[/b]：免费或快速建造、即时研究、无限物品、复制人无敌、免耗电。每次读档后都会关闭。
[/list]

[b]大范围修改前请备份存档。[/b]撤销能恢复地形和温度，不能恢复被摧毁的对象。不要和 BCONI 同时启用。

功能参考了 Menma 的 BCONI，按自己的操作习惯重新编写。使用 Claude 和 GPT 编写。
```

Images, from `screenshots/`: `console-generator.jpg` is the preview (it must stay under 1 MB). Then `placing-plants`, `building-materials`, `map-tool`, `duplicant-editor`, `choose-starting-duplicants`, `duplicant-designer`, `printing-pod`, `care-packages`, `settings`.

## Update

1. Build, and copy `ONIConsolePlus.dll`, `mod.yaml` and `mod_info.yaml` to an empty folder outside the repository.
2. With Steam running and signed in as the item's owner, look at the live item first: `pwsh tools/publish-workshop.ps1 -GamePath <game folder>`. It changes nothing.
3. Add `-Submit -Content <folder> -ChangeNote "3.6.0: ..."`, and `-Description <file>` when the page text changed. Add `-RefreshImages` only to replace the page's images. Who can see the item stays as it is, unless `-Public` is given.

SteamCMD can create an item or update its files as well (`steam-workshop.vdf.example`), but it supports a single image, and signing in with it takes a running Steam client offline.
