# T031a — 新方向 ①：拿掉选路和猫币，断开营地，救够人就完成

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0。
> 游戏换了新方向（GDD §5.0），分 T031a～h 依次做。**这次只做 a**：清掉旧的一局流程，换成新的输赢骨架。删除旧代码已经得到制作人同意。

## 目标
1. 直接打开战斗场景 `Prototype` 就是一局：没有路线图、没有"第几站"、没有猫币、营地升级不生效。
2. **救好 5 个顾客 = 完成**（这一步"救好"还是用现在的喂饭：把煎好的食物扔到顾客身上）。餐车血量 0 = 失败。
3. 完成 / 失败：游戏停住，标题"完成"或"失败"，提示都是"按 R 重新开始"，按 R 重新加载当前场景。没有猫币那一行。
4. 顶部餐车血条下面显示"已救 x/5"。

## 要做的事
1. 新数值文件类 `MissionTuning`（`[TuningGroup("任务", 13)]`）：`_rescueGoal` = 5，`Min(1)`，标签"救好几个顾客算完成（下次 Play 生效）"。生成器用 `LoadOrCreateTuning<MissionTuning>("MissionTuning")`。
2. `PurifyGoal` → 换成 `RescueGoal`（`Scripts/Run/RescueGoal.cs`，命名空间 `MMF.Run`）：订阅 `CustomerSpawner.CustomerPurified` 计数；目标在 `Awake` 从 `MissionTuning` 读一次；`Rescued`、`Target`、`event Changed`、`event Completed`（只触发一次）。没有"换站"相关的方法。
3. `PurifyProgressLabel` → 换成 `MissionLabel`（`Scripts/UI/MissionLabel.cs`），显示"已救 x/y"。字号、颜色、位置和原来一样。
4. `GameOverScreen`：订阅 `TruckHealth.Destroyed`（失败）和 `RescueGoal.Completed`（完成）；去掉 `RunController`、`RunCoins`、猫币文字和回营地。只认第一个结果。
5. 删除（连同 `.meta`）：`Scripts/Run/RouteMap.cs`、`RunController.cs`、`StationCleanup.cs`、`Scripts/UI/RouteMapView.cs`、`CoinLabel.cs`、`PurifyProgressLabel.cs`、`Scripts/Combat/PurifyGoal.cs`、`Scripts/Camp/RunCoins.cs`、`Scripts/Data/RunTuning.cs`、`Data/Tuning/RunTuning.asset`、`Tests/EditMode/RouteMapTests.cs`、`PurifyGoalTests.cs`。
6. 删掉因此没人用的成员：`CustomerSpawner.ClearAll`、`MonsterSpawner.ResetAll` 和 `RespawnMultiplier`、`CampTuning` 里三个猫币奖励字段和属性。
7. 生成器：
   - `PrototypeSceneBuilder`：去掉路线图、`RunController`、`RunCoins`、`StationCleanup`、`CampUpgradeApplier`；`RescueGoal` 放在原来 `PurifyGoal` 所在的物体上。
   - `PrototypeHud`：删 `CreateRouteMap`；血条下面只留 `MissionLabel`；结算画面去掉猫币文字，标题和提示位置保持现在的样子。
   - `PrototypeMonsters`：`PurifyGoal` 换成 `RescueGoal`；不再需要传出 `MonsterSpawner` 就去掉那个 `out` 参数。
   - `CampSceneBuilder`：Build Settings 顺序改成 `Prototype` 第 0 个、`Camp` 第 1 个。
   - `ProjectSettings/EditorBuildSettings.asset`：只交换这两个场景的顺序。
8. 营地场景、`CampSave`、`CampUpgrades`、`CampBonuses`、`CampUpgradeApplier`、`CampMenu`、`CampStation`、`CampDepart`、`CampPlayerInput` **都保留不动**（制作人决定先断开，以后可能接回来）。`PlayerHealth` 等组件上的升级入口也不动。
9. 新测试 `Tests/EditMode/RescueGoalTests.cs`：数到目标前不触发、到目标触发一次、之后再救不重复触发。

## 验收标准
- [ ] 编译无报错无警告；两个生成器各跑 3 次，序列化引用都不为空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；删掉的类在代码里没有残留引用
- [ ] Play `Prototype`：顶部"已救 0/5"，没有猫币和站数；救够 → "完成"；餐车血 0 → "失败"；两种都按 R 重新开始，时间恢复正常
- [ ] `MMF → 数值` 里有"任务"组，没有"路线"组；营地存档里有升级时，进战斗场景也不生效

## 要改的文件（只能动这些）
| 文件 | 新增 / 修改 / 删除 |
|---|---|
| `Scripts/Data/MissionTuning.cs`、`Scripts/Run/RescueGoal.cs`、`Scripts/UI/MissionLabel.cs`、`Tests/EditMode/RescueGoalTests.cs` | 新增 |
| 第 5 条列出的文件 | 删除 |
| `Scripts/UI/GameOverScreen.cs`、`Scripts/Combat/CustomerSpawner.cs`、`Scripts/Combat/MonsterSpawner.cs`、`Scripts/Data/CampTuning.cs` | 修改（只改第 4、6 条说的部分） |
| `Editor/PrototypeSceneBuilder.cs`、`Editor/CampSceneBuilder.cs`、`Editor/SceneBuild/Prototype/PrototypeHud.cs`、`PrototypeMonsters.cs` | 修改（只改第 7 条说的部分） |
| `ProjectSettings/EditorBuildSettings.asset` | 修改（只换两个场景的顺序） |

（没写前缀的路径都在 `Assets/_MMF/` 下。场景文件由 Claude 用生成器更新，不要手改。）

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM
- 不动 `LocalPackages/`、`Packages/`、其他 `ProjectSettings/`、其他 `Data/`、`Editor/WeaponWorkshop/`、`Tests/Workshop*`
- 这次**不做**：变丧尸计数和进度条（b）、游荡和打晕（c）、搬人和椅子（d）、小食 / 主餐（e）、车上的丧尸（f）、波次（g）、蘑菇再长和动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：没有路线图和猫币，救够 5 个显示"完成"，按 R 重来。
