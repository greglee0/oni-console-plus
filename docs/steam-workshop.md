# Steam Workshop

## Page text

**Title**: ONI Console+ | 缺氧控制台 Pro

```
[h1]ONI Console+[/h1]
Press [b]O[/b] in a colony, or click the Oxygen icon at the right edge of the screen.

[list]
[*][b]Generator[/b]: search and place materials, items, critters, plants and buildings. Right-click for batches, delivery and favorites.
[*][b]Map tools[/b]: fill, sample, change temperature, clear debris, destroy and reveal. One click starts a tool, a right click puts it away. Affected cells are outlined, strokes can be painted, and the last one can be undone.
[*][b]Duplicant editor[/b]: vitals, skills, traits, name and teleport.
[*][b]Colony switches[/b]: free or quick construction, instant research, unlimited items, invincible duplicants, free power. All are off again after every load.
[/list]

Languages: English, 简体中文, 繁體中文, Deutsch, Русский, 한국어.

[b]Back up your save before large edits.[/b] Undo restores terrain and temperature, not destroyed objects. Do not enable the original BCONI at the same time.

Source code (MIT): https://github.com/greglee0/oni-console-plus
This project began as a version of BCONI by Menma; its core has since been rewritten.

[h1]缺氧控制台 Pro[/h1]
在殖民地按 [b]O[/b]，或点击屏幕右侧的氧气图标打开。

[list]
[*][b]生成器[/b]：搜索并放置材料、物品、生物、植物和建筑。右键可批量生成、分发或收藏。
[*][b]地图工具[/b]：填充、取样、调温、清理、摧毁和揭示。点一下启用，右键退出。标出受影响的格子，可拖动涂抹，能撤销上一笔。
[*][b]复制人编辑器[/b]：状态值、技能、特质、改名和传送。
[*][b]殖民地开关[/b]：免费或快速建造、即时研究、无限物品、复制人无敌、免耗电。每次读档后都会关闭。
[/list]

[b]大范围修改前请备份存档。[/b]撤销能恢复地形和温度，不能恢复被摧毁的对象。不要和原版 BCONI 同时启用。
```

Images, in order: `workshop-assets/console-generator.jpg` (preview, under 1 MB), `map-tool.jpg`, `duplicant-editor.jpg`.

## Upload

1. Build, then copy `steam-workshop.vdf.example` to a file outside the repository and fill in the two absolute paths. The content folder must hold only `ONIConsolePlus.dll`, `mod.yaml` and `mod_info.yaml`.
2. In a logged-in SteamCMD session, run `workshop_build_item "C:/path/to/oni-console-plus.vdf"`. This creates the item as **hidden** (`visibility` 2). Accept the Workshop agreement if Steam asks.
3. SteamCMD writes the new `publishedfileid` back to the file. Keep it: later uploads must use the same ID.
4. Add the text and images on the item page, subscribe to the hidden item, and check that it loads in the game.
5. Set the item to public, and link it from the README.
