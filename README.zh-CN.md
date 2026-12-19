# ONI Console+ · 缺氧控制台 Pro

[English](README.md) · **简体中文** · [繁體中文](README.zh-TW.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · [한국어](README.ko.md)

《缺氧》的殖民地控制台。进入殖民地后按 **O**，或点击屏幕右侧的氧气图标打开。

[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) · [下载](https://github.com/greglee0/oni-console-plus/releases/latest) · [更新记录](CHANGELOG.md) · [从源码构建](docs/build.md) · [来源说明](NOTICE.md)

![控制台：左边是地图工具和殖民地开关，右边是生成器](docs/screenshots/zh/console-generator.jpg)

## 生成任何东西

搜索材料、物品、小动物、植物和建筑，点击地图放置。右侧小窗只显示当前物品能改的参数：质量和温度、植物的生长阶段和变异、小动物的年龄和驯化、蛋的孵化进度、食物新鲜度，以及建筑每个部分用什么材料。右键条目可批量生成、分发给复制人或加入收藏。

| 植物：选择生长阶段和变异 | 建筑：自己选材料 |
| --- | --- |
| ![植物：选择生长阶段和变异](docs/screenshots/zh/placing-plants.jpg) | ![建筑：自己选材料](docs/screenshots/zh/building-materials.jpg) |

## 地图工具

填充、取样、调温、清理杂物、按对象类型摧毁、揭示地图。点一下就启用，小窗里可直接切换工具。会标出受影响的格子，可按住拖动涂抹，并能撤销上一笔。

![摧毁工具会标出受影响的格子](docs/screenshots/zh/map-tool.jpg)

## 复制人编辑器

修改或锁定状态值、解锁技能、增删特质、改名、传送。

![复制人名单、数值和特质](docs/screenshots/zh/duplicant-editor.jpg)

## 开局自选复制人

默认关闭，在「**选项 → 开局与打印舱**」里开启。开启后每张卡片多出「**自选…**」，可以选人物外观、名字、最多三项特长、特质，以及压力和喜悦反应。

| 每张卡片上的按钮 | 选择外观、特长和特质 |
| --- | --- |
| ![每张卡片上的按钮](docs/screenshots/zh/choose-starting-duplicants.jpg) | ![选择外观、特长和特质](docs/screenshots/zh/duplicant-designer.jpg) |

## 打印舱：刷新和自选

默认关闭，在同一页开启。「**刷新**」重抽一张卡片，「**全部刷新**」重抽整个打印舱，「**自选…**」可指定复制人，或补给包的内容和数量。

| 每张卡片都能刷新和自选 | 所有补给包，数量可改 |
| --- | --- |
| ![每张卡片都能刷新和自选](docs/screenshots/zh/printing-pod.jpg) | ![所有补给包，数量可改](docs/screenshots/zh/care-packages.jpg) |

## 殖民地开关

只对当前殖民地生效，每次读档后都会关闭。

| 开关 | 效果 |
| --- | --- |
| 免费建造 | 用游戏的建造菜单建造，不需要研究和材料 |
| 快速建造 | 施工只要 1 游戏秒，时长可改 |
| 即时研究 | 选中的研究立即完成 |
| 无限物品 | 使用库存时不会减少 |
| 复制人无敌 | 不受伤、不窒息、不挨饿、没有压力 |
| 免耗电 | 机器不接线、不耗电也能运行 |
| 完成全部研究 | 开启期间视为已完成全部研究 |

## 设置

快捷键、语言、批量数量、施工时长、蓝图打印快进、难度和新殖民地默认参数，按用途分页。「模组」菜单的「**选项**」里是同一套设置。

游戏内支持的语言：简体中文、繁體中文、English、Deutsch、Русский、한국어。

![按用途分页的设置](docs/screenshots/zh/settings.jpg)

## 操作方式

| 操作 | 效果 |
| --- | --- |
| **O**（可修改） | 打开或关闭控制台 |
| 左键单击，或按住拖动 | 使用工具，调温和摧毁可以涂抹 |
| 右键单击 | 收起工具，回到地图；按住右键拖动仍是移动视角 |
| Esc | 返回控制台，再按一次关闭 |

## 使用前请注意

- 大范围修改前请备份存档。撤销能恢复地形和温度，不能恢复被摧毁的建筑、动植物和物品。
- 不要和 BCONI 同时启用，两者会修改相同的游戏方法。
- 为存档开启沙盒模式后，该存档将永久无法获得成就。控制台会先询问。

## 安装

- **Steam 创意工坊**（推荐）：[订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580)后，在「模组」菜单启用 **ONI Console+**，以后会自动更新。
- **手动安装**：把[最新发布包](https://github.com/greglee0/oni-console-plus/releases/latest)里的 `ONI-Console-Plus` 文件夹放进 `Documents/Klei/OxygenNotIncluded/mods/Local/`。两种方式选一种，不要同时用。

## 许可证

[MIT](LICENSE)。功能参考了 Menma 的 BCONI，使用 Claude 和 GPT 编写，详见[来源说明](NOTICE.md)。本项目与 Klei Entertainment 无关联。
