# GatherBuddy Reborn（繁中服移植版）

依物品名稱尋找採集點與魚類，追蹤出現時間與天氣，也能依清單自動採集。

這是 [FFXIV-CombatReborn/GatherBuddyReborn](https://github.com/FFXIV-CombatReborn/GatherBuddyReborn) 的非官方移植版，供繁體中文版 FFXIV 使用。所有插件的安裝方式和說明請看[插件總覽](https://github.com/lilasrepo/DalamudPlugins#readme)。

## 功能

- 查詢採集點、魚類的位置與出現條件
- 限時採集點與天氣提醒
- 依清單自動採集
- 釣魚計時與紀錄

## 搭配的插件

| 插件 | 用途 | 必要 |
|---|---|---|
| [MappingTheRealm](https://github.com/lilasrepo/MappingTheRealm) | 自動採集時的移動，和 vnavmesh 擇一；兩個都安裝時預設用這個 | 否 |
| [vnavmesh](https://github.com/lilasrepo/ffxiv_navmesh) | 自動採集時的移動，和 MappingTheRealm 擇一 | 否 |

## 安裝

1. 在遊戲內輸入 `/xlsettings`，切到「實驗性功能」分頁。
2. 在「自訂插件存放庫」貼上下面的網址，按 **+**，再儲存。

   ```
   https://raw.githubusercontent.com/lilasrepo/DalamudPlugins/main/pluginmaster.json
   ```

3. 輸入 `/xlplugins`，搜尋 **GatherBuddy Reborn** 並安裝。

## 使用方式

輸入 `/gbr` 開啟視窗。要自動採集時，先建立自動採集清單，再啟用自動採集。

| 指令 | 說明 |
|---|---|
| `/gbr` | 開啟主視窗 |
| `/gather <物品>` | 傳送到最近的採集點並換上對應裝備 |
| `/gathermin <物品>` | 只找採掘師的採集點 |
| `/gatherbtn <物品>` | 只找園藝師的採集點 |
| `/gatherfish <魚>` | 傳送到最近的釣場 |
| `/gather alarm` | 前往上一個提醒的採集點 |

**注意**：不能和原版 GatherBuddy 一起使用，安裝前請先移除原版。

## 問題回報

請到 [DalamudPlugins 的 Issues](https://github.com/lilasrepo/DalamudPlugins/issues) 回報，**不要回報給原作者**。

## 原作者與授權

- 原作者：The Combat Reborn Team（原始 GatherBuddy 作者為 Ottermandias）
- 原始 repo：[FFXIV-CombatReborn/GatherBuddyReborn](https://github.com/FFXIV-CombatReborn/GatherBuddyReborn)
- 授權依原始 repo 為準，著作權屬於原作者。
- 使用第三方插件可能違反遊戲規範，請自行評估並承擔風險。

---

**English**: Unofficial port of [FFXIV-CombatReborn/GatherBuddyReborn](https://github.com/FFXIV-CombatReborn/GatherBuddyReborn) for the Traditional Chinese FFXIV client. All original work belongs to its authors. Please report problems with this port [here](https://github.com/lilasrepo/DalamudPlugins/issues), not to the original authors.
