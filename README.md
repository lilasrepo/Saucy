# Saucy（繁中服移植版）

自動進行金碟遊樂園的遊戲，幫你累積金碟幣。

這是 [PunishXIV/Saucy](https://github.com/PunishXIV/Saucy) 的非官方移植版，供繁體中文版 FFXIV 使用。所有插件的安裝方式和說明請看[插件總覽](https://github.com/lilasrepo/DalamudPlugins#readme)。

## 功能

- 九宮幻卡：打 NPC、收集卡片、對局室
- 仙人微彩、仙人仙彩
- 遊戲機台：孤樹無援、重擊伽美什、強襲水晶塔、怪物投籃、莫古抓球機等
- 空軍裝甲駕駛員、必中一閃快刀斬魔、暴風倖存者，可以自動前往並參加
- 陸行鳥競賽與繁殖、多瑪方城戰、萌寵之王

## 搭配的插件

| 插件 | 用途 | 必要 |
|---|---|---|
| [MappingTheRealm](https://github.com/lilasrepo/MappingTheRealm) | 自動移動，取代以前的 vnavmesh | 否 |
| [Boss Mod](https://github.com/lilasrepo/ffxiv_bossmod) | 「必中一閃快刀斬魔」自動閃避 | 否 |
| [Questionable](https://github.com/lilasrepo/Questionable) | 解九宮幻卡 NPC 的前置任務 | 否 |
| [AutoRetainer](https://github.com/lilasrepo/AutoRetainer) | 空檔時處理雇員 | 否 |

## 安裝

1. 在遊戲內輸入 `/xlsettings`，切到「實驗性功能」分頁。
2. 在「自訂插件存放庫」貼上下面的網址，按 **+**，再儲存。

   ```
   https://raw.githubusercontent.com/lilasrepo/DalamudPlugins/main/pluginmaster.json
   ```

3. 輸入 `/xlplugins`，搜尋 **Saucy** 並安裝。

## 使用方式

輸入 `/saucy` 開啟視窗，選擇遊戲並啟用。

| 指令 | 說明 |
|---|---|
| `/saucy` | 開啟視窗 |
| `/saucy stop` | 停止所有自動操作 |
| `/saucy tt go` | 開始自動打九宮幻卡 |
| `/saucy tt stop` | 停止九宮幻卡 |
| `/saucy tt play <次數>` | 打完指定場數後停止 |
| `/saucy jumbo go` | 前往仙人仙彩兌獎處 |

## 問題回報

請到 [DalamudPlugins 的 Issues](https://github.com/lilasrepo/DalamudPlugins/issues) 回報，**不要回報給原作者**。

## 原作者與授權

- 原作者：Taurenkey、Kagekazu
- 原始 repo：[PunishXIV/Saucy](https://github.com/PunishXIV/Saucy)
- 授權依原始 repo 為準，著作權屬於原作者。
- 使用第三方插件可能違反遊戲規範，請自行評估並承擔風險。

---

**English**: Unofficial port of [PunishXIV/Saucy](https://github.com/PunishXIV/Saucy) for the Traditional Chinese FFXIV client. All original work belongs to its authors. Please report problems with this port [here](https://github.com/lilasrepo/DalamudPlugins/issues), not to the original authors.
