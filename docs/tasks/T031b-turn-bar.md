# T031b — 新方向 ②：每个顾客一条异化 / 治愈条，走到头变丧尸

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0。
> 这次**只做 b**。上一步 T031a 已完成（`RescueGoal`、`MissionLabel`、`MissionTuning`）。

## 目标
1. 每个顾客头顶一条进度条（0 = 完全异化，100 = 治愈），出现时 50，不管他就每秒 -0.4。
2. 到 0：这个顾客消失，原地出现一只丧尸（用现在的咒化团子），"变丧尸"+1。他是普通敌人，能打死，打死后不重生。
3. 变丧尸达到 3 个：游戏失败（和餐车血量 0 一样的失败画面）。
4. 顶部文字变成"已救 x/5　变丧尸 y/3"（中间一个全角空格）。

## 要做的事
1. `CustomerTuning` 加两个数值（"顾客"组）：
   - `_startProgress` = 50，`Range(0,100)`，标签"出现时的进度（0 变丧尸，100 治愈）"
   - `_turnPerSecond` = 0.4，`Min(0)`，标签"每秒往丧尸走多少"
2. `MissionTuning` 加 `_turnedLimit` = 3，`Min(1)`，标签"变丧尸几个算失败（下次 Play 生效）"。
3. 新脚本 `Scripts/Combat/CustomerCondition.cs`：只管一个顾客的进度。
   - `Progress`（0～100）、`event Turned`（到 0 触发一次）。每帧按 `deltaTime` 减；开始消失（已喂饱）以后停住不动。
   - 数值计算写成不依赖场景、能单独测试的方法。
4. 新脚本 `Scripts/UI/CustomerConditionBar.cs`：头顶进度条的显示，长度 = 进度 / 100，颜色从紫（异化）渐变到绿（治愈）。颜色和尺寸是序列化字段。
5. 新脚本 `Scripts/Combat/TurnedZombies.cs`：持有一个未激活的丧尸模板；`SpawnAt(位置)` 生成一只并激活，死后销毁那个物体（不重生）。
6. `CustomerSpawner`：顾客 `Turned` 时移除顾客（空出名额，和现在移除的走法一样）、在原位置调用 `TurnedZombies.SpawnAt`，然后触发新事件 `CustomerTurned`。
7. `RescueGoal`：加 `Turned`、`TurnedLimit`、`event Failed`（只触发一次）。完成和失败只认先发生的那个，之后两边都不再计数。
8. `MissionLabel` 显示两个计数；`GameOverScreen` 也订阅 `RescueGoal.Failed` → 失败。
9. 生成器 `PrototypeMonsters`：顾客头上的"饿"图标换成进度条；丧尸模板用 `CursedDumpling` 的定义和掉落（和场上的团子一样），未激活；接好所有引用。`饿`相关的旧代码删掉。
10. 测试：新 `Tests/EditMode/CustomerConditionTests.cs`（下降速度、不低于 0、只触发一次、喂饱后停住）；`RescueGoalTests` 加变丧尸计数、失败只触发一次、完成和失败互斥。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次，序列化引用都不为空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：顾客头顶有进度条，慢慢变短；到 0 变成团子，顶部计数 +1；能打死，不重生；第 3 个变丧尸时显示"失败"，按 R 重开
- [ ] 新数值都在 `MMF → 数值` 里

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/CustomerCondition.cs`、`Scripts/Combat/TurnedZombies.cs`、`Scripts/UI/CustomerConditionBar.cs`、`Tests/EditMode/CustomerConditionTests.cs` | 新增 | |
| `Scripts/Combat/Customer.cs`、`Scripts/Combat/CustomerSpawner.cs` | 修改 | 只接上进度和变丧尸 |
| `Scripts/Data/CustomerTuning.cs`、`Scripts/Data/MissionTuning.cs` | 修改 | 只加第 1、2 条的数值 |
| `Scripts/Run/RescueGoal.cs`、`Scripts/UI/MissionLabel.cs`、`Scripts/UI/GameOverScreen.cs` | 修改 | 只加第 7、8 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只改第 9 条 |
| `Tests/EditMode/RescueGoalTests.cs` | 修改 | 加第 10 条的测试 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM
- 这次**不做**：顾客游荡 / 打晕（c）、搬人和椅子（d）、小食 / 主餐（e，现在喂饭仍然是一次就好）、车上丧尸的特殊行为（f）、波次（g）、动物（h）。顾客现在还会追人、能被打死，都保持原样；被打死不算变丧尸
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play，等顾客出现，看头顶的进度条；想快点看到变丧尸，就在 `MMF → 数值` 的"顾客"组把"每秒往丧尸走多少"调大。
