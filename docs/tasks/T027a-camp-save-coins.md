# T027a — 存档 + 局里赚猫币

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.13（营地 + 猫币）和 §5.12（路线图）。
> "营地"第 1 步（共 4 步）：a 存档 + 赚猫币 → b 营地场景菜单 → c 升级在局里生效 → d 输了回营地。**这次只做 a。**

## 目标
1. 有一个**存档**，存在电脑上（`Application.persistentDataPath`），关掉游戏再开还在。这次只存**猫币总数**（升级等级留给 b 加）。
2. 局里按规则**赚猫币**：净化 1 个顾客 +1；过 1 站（包括第 3 站）+3；难站再 +2。
3. 顶部"已净化 x/5　第 X/3 站"那一行**下面**加一行"**猫币 x**"（这一局赚的），变了就更新。
4. 一局结束时（餐车血 0 → 失败，或第 3 站打赢 → 通关）把这局赚的猫币**加进存档并保存一次**。同一局不能存两次。中途停止 Play 不存（可以接受）。

## 要做的事
1. 新 `Assets/_MMF/Scripts/Data/CampTuning.cs`：`[TuningGroup("营地", 14)]`，`CreateAssetMenu`。字段（都带 `TuningLabel`，🟡 默认值）：
   - `_coinsPerPurify` = 1（"净化 1 个顾客得猫币"）
   - `_coinsPerStation` = 3（"过 1 站得猫币"）
   - `_hardStationBonus` = 2（"难站多得猫币"）
   都是 `int`、`Min(0)`，加只读属性。
2. 新 `Assets/_MMF/Scripts/Camp/CampSave.cs`（命名空间 `MMF.Camp`）：
   - `[Serializable] public sealed class CampSave { public int Coins; }`（用 `JsonUtility`，字段名以后会加，保持简单）。
   - 静态的读写放在同文件的 `public static class CampSaveStore`：`Load(string path)`、`Save(CampSave, string path)`、`DefaultPath`（`Path.Combine(Application.persistentDataPath, "camp.json")`）。文件不存在 / 读坏了 → 返回新的空存档（坏文件时 `Debug.LogWarning` 一次，不报错）。写文件先写临时文件再替换，避免写一半坏掉。
3. 新 `Assets/_MMF/Scripts/Camp/RunCoins.cs`（`MonoBehaviour`）：
   - 引用：`CampTuning`、`CustomerSpawner`、`PurifyGoal`、`RunController`、`TruckHealth`。
   - 订阅 `CustomerSpawner.CustomerPurified`（+每个顾客）、`PurifyGoal.Completed`（+每站；当前站 `RunController.Map.Current.Kind == StationKind.Hard` 时再 + 难站奖励）、`TruckHealth.Destroyed` 和 `RunController.RunCompleted`（结算存档）。
   - 公开 `int Earned`、`event Action Changed`。
   - 注意 `PurifyGoal.Completed` 在最后一站也会触发，要先加这一站的猫币再结算（检查 `RunController` 里 `RunCompleted` 和 `Completed` 的先后，保证第 3 站的 +3 不丢）。
4. 新 `Assets/_MMF/Scripts/UI/CoinLabel.cs`：显示"猫币 {Earned}"，订阅 `RunCoins.Changed`。
5. 生成器 `PrototypeSceneBuilder.cs`：
   - `LoadCampTuning()`（没有 `Assets/_MMF/Data/Tuning/CampTuning.asset` 才创建，有就不动）。
   - 把 `RunCoins` 加到 "Run" 物体上并填引用。
   - 在 "Purify Progress" 文字下面加一行 "Coin Label" 文字（同样字号、居中），挂 `CoinLabel`。
6. 新测试 `Assets/_MMF/Tests/EditMode/CampSaveTests.cs`：用临时路径测 存→读 一样；文件不存在 → 0；坏文件 → 0 且不抛异常。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过（除了已知 3 个队友叉子测试）
- [ ] `MMF → 数值` 出现"营地"组 3 个值
- [ ] Play：开局"猫币 0"；净化 1 个顾客 → 1；普通站过站 → +1 +3；难站过站再 +2
- [ ] 失败 / 通关时存档里的猫币 = 原来的 + 这局赚的，只加一次；重新 Play 后再打一局会继续累加

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Data/CampTuning.cs` | 新增 | "营地"数值 |
| `Assets/_MMF/Data/Tuning/CampTuning.asset` | 由生成器创建 | — |
| `Assets/_MMF/Scripts/Camp/CampSave.cs` | 新增 | 存档 + 读写 |
| `Assets/_MMF/Scripts/Camp/RunCoins.cs` | 新增 | 局里赚猫币、结算存档 |
| `Assets/_MMF/Scripts/UI/CoinLabel.cs` | 新增 | 顶部"猫币 x" |
| `Assets/_MMF/Tests/EditMode/CampSaveTests.cs` | 新增 | 存档测试 |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只加第 5 条 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、已有的 `Assets/_MMF/Data/Tuning/*.asset`、`Assets/_MMF/Data/Resources/`
- 这次**不做**：营地场景、升级、结算画面显示猫币、回营地（留给 b / c / d）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
1. 运行 `MMF/Build Prototype Scene`，按 Play：血条下面多一行"猫币 0"。
2. 喂饱顾客、过站，猫币会涨；输了或通关以后，猫币存进存档（下一步做营地时能看到）。
