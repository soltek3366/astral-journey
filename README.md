# 星之旅詩（Astral Journey）

Unity 6 製作的 2.5D 單機動作 RPG：3D 場景、3D 人物和怪物、2D 插畫頭像。
地圖、城鎮、怪物和介面都由程式在啟動時建立，`Main.unity` 場景本身是空的。

有兩種玩法，存檔分開：

- **新故事《星界旅程》**：從星落村開始，照著劇情走。有夥伴、專屬武器和專屬技能。目前做到序章結束（打贏魔狼格拉姆）。
- **舊版十關**：六種職業、十個魔王，標題畫面按「舊版十關」進入。

## 直接玩

打開 `Build\星之旅詩.exe`。要給別人玩時，請傳上一層資料夾的 `星之旅詩.zip`（裡面有遊玩說明）。

- `Build` 資料夾裡的檔案都要留著，**不要只拿出 exe**。
- 存檔位置：`%USERPROFILE%\AppData\LocalLow\AstralJourney\星之旅詩`

| 檔案 | 內容 |
|---|---|
| `story_save.json` | 新故事 |
| `stage_save.json` | 舊版十關 |
| `free_save.json` | 自由探索 |

存檔位置由公司名稱（AstralJourney）和產品名稱（星之旅詩）決定，改掉就會讀不到舊存檔。

## 用 Unity 開啟

1. Unity Hub →「新增」→「從磁碟新增專案」→ 選 `Monster Traveler` 資料夾。
2. 使用 **Unity 6000.5.6f1**。
3. 按 ▶ Play 測試；選單「星之旅詩 → 建置 Windows 執行檔 (.exe)」可以產生 exe。

## 操作

| 操作 | 新故事 | 舊版十關 |
|---|---|---|
| 移動 | WASD，或左鍵點地面 | 相同 |
| 攻擊 | 左鍵點怪物，或 G（可按住） | 相同 |
| 翻滾 | 空白鍵 | 相同 |
| 技能 | Q、E、R、T | Q、E |
| 終極技能（奧義） | V | R |
| 專屬能力 | C | — |
| 喝藥水 | H | 相同 |
| 對話、撿東西、進門 | F；門也可以直接走進去或用滑鼠點 | 相同 |
| 換人操作 | Tab、1～3，或點左上角頭像 | — |
| 能力值／物品／技能 | U／I／K | C／I／K |
| 世界地圖／日記／隊伍 | M／N／P | —／N 是關卡地圖／— |
| 轉視角、遠近 | 右鍵拖曳或 Z、X；滾輪；Home 重置 | 相同 |
| 全螢幕／視窗 | F11 | 相同 |
| 系統選單 | Esc | 相同 |

## 資料夾

```
Assets/
├─ Scripts/
│  ├─ Core/       啟動、GameManager、輸入、存檔、換地圖、音效、自動測試
│  ├─ Data/       道具、裝備、怪物、技能、職業、專屬技能、專屬武器（調數值改這裡）
│  ├─ Character/  玩家和夥伴的操作、能力值、背包、戰鬥、技能、臉型
│  ├─ Monsters/   怪物 AI、生成、外觀、破綻、腳貼地
│  ├─ Story/      新故事：星落村、村民、劇情、引導、學招式、隊伍、商店
│  ├─ Stage/      舊版十關：關卡、魔王、劇情
│  ├─ Quest/      城鎮任務
│  ├─ Match/      能量對戰
│  ├─ World/      地圖、室內、碰撞與尋路（Obstacles）、鏡頭、日夜、特效
│  ├─ Art/        2D 素材讀取
│  └─ UI/         介面、對話、頭像
├─ Editor/        建置 exe、素材匯入設定
├─ Shaders/       葉片、地面、畫面調色
└─ Resources/     3D 模型（Meshy）、頭像（Portraits）、音樂音效（Audio）、介面圖示（Hud）、刀光（Ink）、魔法（Magic）、特效著色器
Tools/
└─ MapArt/        城鎮貼圖的顏色變化
```

## 新故事的人物

| 人物 | 模型 | 資料在哪裡 |
|---|---|---|
| 艾倫（主角） | `hero_sword` | `Data/HeroKits.cs`、`Data/HeroWeapons.cs` |
| 莉雅（夥伴） | `hero_priest` | `Story/Party.cs`、`Data/HeroKits.cs`、`Data/HeroWeapons.cs` |
| 星落村的村民 | `chr_` 開頭 | `Story/StoryFolk.cs` |

## 詳細說明

- 程式碼詳細說明（每個系統對應哪一段程式）：`Downloads\Game\Docs\星之旅詩_程式碼詳細說明.docx`
- 每一批改了什麼：`Downloads\Game\Docs\第N批_…_修改設計.md`
- 外部素材格式：`素材規格說明.md`

`Docs` 裡「魔物旅人」開頭的文件是改名以前的舊版，只供參考。

各素材的授權檔放在素材旁邊，發佈遊戲前請先確認授權條款。
