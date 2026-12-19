# ONI Console+ · 缺氧控制台 Pro

[English](README.md) · [简体中文](README.zh-CN.md) · **繁體中文** · [Deutsch](README.de.md) · [Русский](README.ru.md) · [한국어](README.ko.md)

《缺氧》的殖民地控制台。進入殖民地後按 **O**，或點擊螢幕右側的氧氣圖示開啟。

[Steam 工作坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) · [下載](https://github.com/greglee0/oni-console-plus/releases/latest) · [更新記錄（英文）](CHANGELOG.md) · [從原始碼建置（英文）](docs/build.md) · [來源說明](NOTICE.md)

![控制台：左邊是地圖工具和殖民地開關，右邊是生成器（截圖為簡體中文介面）](docs/screenshots/zh/console-generator.jpg)

## 生成任何東西

搜尋材料、物品、小動物、植物和建築，點擊地圖放置。右側小窗只顯示目前物品能改的參數：質量和溫度、植物的生長階段和變異、小動物的年齡和馴化、蛋的孵化進度、食物新鮮度，以及建築每個部分用什麼材料。右鍵條目可批次生成、分發給複製人或加入收藏。

| 植物：選擇生長階段和變異 | 建築：自己選材料 |
| --- | --- |
| ![植物：選擇生長階段和變異](docs/screenshots/zh/placing-plants.jpg) | ![建築：自己選材料](docs/screenshots/zh/building-materials.jpg) |

## 地圖工具

填充、取樣、調溫、清理雜物、按物件類型摧毀、揭示地圖。點一下就啟用，小窗裡可直接切換工具。會標出受影響的格子，可按住拖曳塗抹，並能復原上一筆。

![摧毀工具會標出受影響的格子](docs/screenshots/zh/map-tool.jpg)

## 複製人編輯器

修改或鎖定狀態值、解鎖技能、增刪特質、改名、傳送。

![複製人名單、數值和特質](docs/screenshots/zh/duplicant-editor.jpg)

## 開局自選複製人

預設關閉，在「**選項 → 開局與列印艙**」裡開啟。開啟後每張卡片多出「**自選…**」，可以選人物外觀、名字、最多三項特長、特質，以及壓力和喜悅反應。

| 每張卡片上的按鈕 | 選擇外觀、特長和特質 |
| --- | --- |
| ![每張卡片上的按鈕](docs/screenshots/zh/choose-starting-duplicants.jpg) | ![選擇外觀、特長和特質](docs/screenshots/zh/duplicant-designer.jpg) |

## 列印艙：重新整理和自選

預設關閉，在同一頁開啟。「**重新整理**」重抽一張卡片，「**全部重新整理**」重抽整個列印艙，「**自選…**」可指定複製人，或補給包的內容和數量。

| 每張卡片都能重新整理和自選 | 所有補給包，數量可改 |
| --- | --- |
| ![每張卡片都能重新整理和自選](docs/screenshots/zh/printing-pod.jpg) | ![所有補給包，數量可改](docs/screenshots/zh/care-packages.jpg) |

## 殖民地開關

只對目前殖民地生效，每次讀檔後都會關閉。

| 開關 | 效果 |
| --- | --- |
| 免費建造 | 用遊戲的建造選單建造，不需要研究和材料 |
| 快速建造 | 施工只要 1 遊戲秒，時長可改 |
| 立即研究 | 選取的研究立即完成 |
| 無限物品 | 使用庫存時不會減少 |
| 複製人無敵 | 不受傷、不窒息、不挨餓、沒有壓力 |
| 免耗電 | 機器不接線、不耗電也能運作 |
| 完成所有研究 | 開啟期間視為已完成全部研究 |

## 設定

快速鍵、語言、批次數量、施工時長、藍圖列印快轉、難度和新殖民地預設參數，按用途分頁。「模組」選單的「**選項**」裡是同一套設定。

遊戲內支援的語言：简体中文、繁體中文、English、Deutsch、Русский、한국어。

![按用途分頁的設定](docs/screenshots/zh/settings.jpg)

## 操作方式

| 操作 | 效果 |
| --- | --- |
| **O**（可修改） | 開啟或關閉控制台 |
| 左鍵點擊，或按住拖曳 | 使用工具，調溫和摧毀可以塗抹 |
| 右鍵點擊 | 收起工具，回到地圖；按住右鍵拖曳仍是移動視角 |
| Esc | 返回控制台，再按一次關閉 |

## 使用前請注意

- 大範圍修改前請備份存檔。復原能恢復地形和溫度，不能恢復被摧毀的建築、動植物和物品。
- 不要和 BCONI 同時啟用，兩者會修改相同的遊戲方法。
- 為存檔開啟沙盒模式後，該存檔將永久無法取得成就。控制台會先詢問。

## 安裝

- **Steam 工作坊**（建議）：[訂閱](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580)後，在「模組」選單啟用 **ONI Console+**，以後會自動更新。
- **手動安裝**：把[最新發布包](https://github.com/greglee0/oni-console-plus/releases/latest)裡的 `ONI-Console-Plus` 資料夾放進 `Documents/Klei/OxygenNotIncluded/mods/Local/`。兩種方式選一種，不要同時用。

## 授權條款

[MIT](LICENSE)。功能參考了 Menma 的 BCONI，使用 Claude 和 GPT 編寫，詳見[來源說明](NOTICE.md)。本專案與 Klei Entertainment 無關聯。
