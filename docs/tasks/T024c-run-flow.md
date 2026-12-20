# T024c — 打赢一站 → 选路 → 下一站（一局 3 站的流程）

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.1、§5.9、§5.12。
> "一局 3 站 + 路线图"第 3 步（共 4 步）。已完成：T024a `MMF.Run.RouteMap` + `MMF.Data.RunTuning`；T024b `MMF.UI.RouteMapView`（`Show(map)` / `Hide()` / `IsOpen` / `event Action<int> StationChosen`，场景里已经有，默认隐藏）。**这次只做 c：把路线图接进游戏流程。**

## 目标
一局走 3 站：打赢一站 → 游戏停住、显示路线图 → 点下一站 → 不重新加载场景，直接开始下一站（东西全部带走）。第 3 站打赢 → "通关"，按 R 整局重开。普通 / 难的净化数、团子复活倍率真正生效。

## 相关设计（GDD §5.12）
- 开局：生成一张新路线图，直接开始第 1 站。
- 打赢一站（净化够这一站的数量）→ 游戏停住，显示路线图 → 点一个能去的点 → 开始下一站。
- 第 3 站（最后一列）打赢 → "通关"，按 R 整局重开。任何一站餐车血量 0 → "失败"，按 R 整局重开（重新加载场景 = 新的图，和现在一样）。
- **原样带到下一站**：餐车血量、玩家血量、背包、锅里的东西、手上 / 选中的东西、武器。**不要动这些。**
- **下一站重新开始**：净化进度从 0 算；场上的顾客全部清走，顾客重新按"开局几秒来第一个 / 每隔几秒来一个"来；团子全部回到出生点、满血（正在倒下等复活的也直接回来）；玩家回到开局出生的位置。
- 普通站：净化目标 = `RunTuning.NormalPurifyGoal`，团子复活时间 ×1。难站：净化目标 = `RunTuning.HardPurifyGoal`，团子复活时间 × `RunTuning.HardRespawnMultiplier`。

## 要做的事
1. 新脚本 `Assets/_MMF/Scripts/Run/RunController.cs`（命名空间 `MMF.Run`）只管"一局的流程"：
   - `Start` 时用 `RunTuning.MapSettings` + `new System.Random()` 生成 `RouteMap`，按第 1 站的类型开始第 1 站。
   - 对外：`RouteMap Map`、`event Action StationStarted`（每站开始时发，包括第 1 站，给 T024d 的 HUD 用）、`event Action RunCompleted`（第 3 站打赢时发）。
   - 收到 `PurifyGoal.Completed`：如果当前是最后一列 → 发 `RunCompleted`；否则 → `Time.timeScale = 0`、关掉玩家输入（和 `GameOverScreen` 现在的做法一样：`PlayerInputReader.enabled = false`）、`RouteMapView.Show(Map)`。
   - 收到 `RouteMapView.StationChosen(index)`：`Map.MoveTo(index)`（失败就忽略）→ `Hide()` → 开始下一站 → 恢复 `Time.timeScale = 1`、打开玩家输入。
   - 开始一站 = 调下面几个组件新加的方法：净化目标和进度、清顾客、重置团子 + 复活倍率、玩家回出生点。
   - 失败时（`TruckHealth.Destroyed`）如果路线图正开着，把它关掉（`GameOverScreen` 照常显示失败）。
2. `PurifyGoal`：净化目标改成由外面设置——加 `public void StartStation(int target)`（进度归 0、目标 = target、能再次发 `Completed`、发 `Changed`）。**删掉**对 `CustomerTuning` 的依赖（`_tuning` 字段、读 `PurifyGoal` 的地方、`Update` 里"目标变了就刷新"的逻辑），开局前没人调 `StartStation` 时目标用一个安全的默认（例如 1）也行，写进回报。
3. `CustomerTuning`：**删掉** `_purifyGoal` 字段和 `PurifyGoal` 属性（已经被路线组的净化数取代）。数值窗口里"顾客"组少了"净化几个顾客算赢"这一行。
4. `CustomerSpawner`：加 `public void ClearAll()`：销毁场上所有顾客（正常解除订阅、计数归 0）、计时器重置成"还没来过第一个"的状态（下一个顾客等"开局几秒来第一个"）。
5. `MonsterSpawner`：加 `public float RespawnMultiplier { get; set; } = 1f`，`OnDied` 算复活时间时乘上它；加 `public void ResetAll()`：所有团子回出生点、满血、在场（已经在场的也重新生成状态，最简单的做法：先 `SetActive(false)` 再放到出生点 `SetActive(true)`，确认 `Monster.OnEnable` 会把血加满；倒下时的事件不要因此多发一次"死亡"），复活倒计时清零。
6. 玩家回出生点：`RunController` 在 `Awake` 时记下玩家的位置，开始第 2、3 站时把玩家放回去（用玩家的 `Rigidbody2D.position` + `transform.position`，参考现有代码怎么瞬移）。不要动玩家的血、背包、选中格。
7. `GameOverScreen`：胜利不再听 `PurifyGoal.Completed`，改成听 `RunController.RunCompleted`，标题从"胜利"改成"**通关**"。失败不变。按 R 重开不变（重新加载场景）。
8. 生成器 `PrototypeSceneBuilder`：建 `RunController`（放在合适的物体上，例如 HUD 画布或单独的 "Run" 物体），填好所有引用（`RunTuning`、`PurifyGoal`、`CustomerSpawner`、`MonsterSpawner`、`RouteMapView`、`TruckHealth`、玩家）；`GameOverScreen` 改填 `RunController`；`PurifyGoal` 不再填 `_tuning`。
9. 测试 `PurifyGoalTests`：按新的 `StartStation` 改（目标 5 和 6 各测一次 `Completed` 只发一次；再 `StartStation` 后进度归 0、能再发一次）。

## 验收标准
- [ ] 编译无报错无警告；场景生成 3 次，序列化引用都不为空；全部 EditMode 测试通过（除了已知的 3 个队友叉子测试，见 DEVLOG T024a）
- [ ] 数值窗口：顾客组没有"净化几个顾客算赢"了；路线组的净化数生效
- [ ] Play（Claude 用脚本验证）：第 1 站净化够 5 个 → 游戏停住、路线图出现；点第 2 列一个点 → 路线图关掉、游戏继续；进度 0/目标（普通 5 / 难 6）；场上顾客清空，团子回出生点满血；玩家回出生点；**餐车血、玩家血、背包、锅里的东西和打赢时一样**
- [ ] 选了难站：团子倒下后的复活时间是原来的一半
- [ ] 第 3 站打赢 → "通关"，按 R 重开，回到第 1 站、新的一张图
- [ ] 任何一站餐车血 0 → "失败"，路线图不会盖在上面

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Assets/_MMF/Scripts/Run/RunController.cs` | 新增 | 一局流程 |
| `Assets/_MMF/Scripts/Combat/PurifyGoal.cs` | 修改 | 加 `StartStation`，删 `CustomerTuning` 依赖 |
| `Assets/_MMF/Scripts/Data/CustomerTuning.cs` | 修改 | 只删 `_purifyGoal` 和 `PurifyGoal` |
| `Assets/_MMF/Scripts/Combat/CustomerSpawner.cs` | 修改 | 只加 `ClearAll()` |
| `Assets/_MMF/Scripts/Combat/MonsterSpawner.cs` | 修改 | 只加 `RespawnMultiplier`、`ResetAll()` |
| `Assets/_MMF/Scripts/UI/GameOverScreen.cs` | 修改 | 胜利改听 `RunCompleted`、标题"通关" |
| `Assets/_MMF/Editor/PrototypeSceneBuilder.cs` | 修改 | 只改上面第 8 条相关的地方 |
| `Assets/_MMF/Tests/EditMode/PurifyGoalTests.cs` | 修改 | 按新接口改 |
| `Assets/_MMF/Scenes/Prototype.unity` | 由生成器更新 | — |

## 范围限制
- 只动上面清单里的文件；文件里只改需要改的部分（不重写、不改格式、**不改换行符**、不加 / 删 BOM）
- 不动 `LocalPackages/`、`ProjectSettings/`、`Packages/`、`Assets/_MMF/Data/Tuning/*.asset`（`CustomerTuning.asset` 里旧的 `_purifyGoal` 值留着没关系，Unity 会忽略）、`Assets/_MMF/Data/Resources/`
- **这次不做**（T024d）：HUD 上的"第 2/3 站"、清掉地上的掉落物
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法

## 给用户的试玩步骤
1. 运行菜单 `MMF/Build Prototype Scene`，按 Play。
2. 喂饱 5 个顾客 → 游戏停住，出现路线图 → 点一个亮着的点。
3. 下一站开始：净化进度归 0，顾客清空，团子回到原位；餐车血、你的血、背包、锅里的东西都还在。
4. 打完第 3 站 → "通关"，按 R 重来。
