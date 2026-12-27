## 完成情况
- ✅ 运行时、编辑器、EditMode 测试程序集均使用 Unity 自带编译器编译通过，0 错误、0 警告。
- ❌ 两个生成器各运行 3 次及序列化引用检查，尚未在 Unity 中执行。
- ✅ 已删除旧流程代码，C# 中没有残留引用。新增救援计数测试。
- ❌ EditMode 全量测试尚未运行。
- ✅ 已实现救够 5 人完成、餐车血量归零失败、暂停及按 R 重开，移除路线图、站数和猫币。
- ✅ 已添加「任务」数值组，移除「路线」组，断开战斗场景中的营地升级。
- ❌ Play 实机验收尚未执行。

## 改动文件

以下路径默认位于 `Assets/_MMF/`。

**新增**
- `Scripts/Data/MissionTuning.cs` — 救援目标，默认 5 人。
- `Scripts/Run/RescueGoal.cs` — 救援计数及一次性完成事件。
- `Scripts/UI/MissionLabel.cs` — 显示「已救 x/y」。
- `Tests/EditMode/RescueGoalTests.cs` — 验证达标前、达标时及达标后的事件行为。

**修改**
- `Scripts/UI/GameOverScreen.cs` — 统一完成、失败及重开流程。
- `Scripts/Combat/CustomerSpawner.cs` — 删除 `ClearAll`。
- `Scripts/Combat/MonsterSpawner.cs` — 删除 `ResetAll` 和 `RespawnMultiplier`。
- `Scripts/Data/CampTuning.cs` — 删除三个猫币奖励字段及属性。
- `Editor/PrototypeSceneBuilder.cs` — 移除旧流程及营地升级接入。
- `Editor/SceneBuild/Prototype/PrototypeHud.cs` — 替换进度显示，移除路线图和猫币。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入救援目标和任务数值。
- `Editor/CampSceneBuilder.cs` — 调整场景顺序。
- `ProjectSettings/EditorBuildSettings.asset` — Prototype 第 0，Camp 第 1。

**删除（均含 `.meta`）**
- `Scripts/Run/RouteMap.cs`、`RunController.cs`、`StationCleanup.cs`
- `Scripts/UI/RouteMapView.cs`、`CoinLabel.cs`、`PurifyProgressLabel.cs`
- `Scripts/Combat/PurifyGoal.cs`
- `Scripts/Camp/RunCoins.cs`
- `Scripts/Data/RunTuning.cs`
- `Data/Tuning/RunTuning.asset`
- `Tests/EditMode/RouteMapTests.cs`、`PurifyGoalTests.cs`

## 疑问
- 无。

## 决定 / 假设
- 救援目标在 `Awake` 读取，达到目标后停止计数。
- 使用 Unity 自带 Roslyn 和现有项目编译参数进行独立编译检查。
- 保留原文件的换行符及 BOM，未修改场景文件。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行 `MMF → Build Prototype Scene` 更新场景。
2. 打开 `Prototype.unity` 按 Play，确认顶部显示「已救 0/5」。
3. 救够 5 个顾客，确认显示「完成」，按 R 重开。
4. 餐车血量归零，确认显示「失败」，按 R 重开。

## 已知问题 / 未完成
- 尚需在 Unity 中完成生成器重复运行、EditMode 全量测试及 Play 验收。
- `Combat Prototype.unity` 仍引用已删除的 `PurifyGoal` 和 `PurifyProgressLabel`，会出现缺失脚本。该场景不在允许修改的清单内，已保留原样。
- 未涉及 T031b～h 的内容。