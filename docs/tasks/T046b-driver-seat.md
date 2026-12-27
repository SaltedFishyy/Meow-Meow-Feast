# T046b — 驾驶座：按 E 坐上去，WASD 开车

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 开车"。

## 目标
车里有一个驾驶座。走近按 E 坐上去，WASD 开车，镜头拉远；再按 E 下来。这个小任务**不推开车外的东西**（T046c）。

## 要做的事
1. **驾驶座**：1×1 的家具，挂在餐车下面，挡路（和锅台一样有碰撞），不能搬。粗版样子用 `PrototypeFurniture`，颜色和座位、锅台都不同，一眼认得出是方向盘 / 驾驶座（程序画的占位图就行）。
   - 开局位置加进 `TruckLayoutTuning`（"驾驶座：左起第几格…… / 上起第几格……" = 10、0）和 `TruckLayoutSolver` / `TruckLayout`，规则和锅台一样，排在汤锅后面放；锅台不能放到它上面。
2. **`Scripts/Player/PlayerDriving.cs`**：
   - 在驾驶座旁边（离它的边 ≤ `DriveTuning`"离驾驶座多近能坐" = 1）按 E 坐上去；扛着人、举着锅台、倒地时不能坐。E 的先后：上菜 → 搬人 → **驾驶座** → 其他。提示方式和现有的 E 目标一样。
   - 坐着时：玩家固定在驾驶座上（跟车走，不会被推开、击退），WASD 变成 `TruckDrive.SetDirection`；不能走路、冲刺、攻击、扔、丢、搬锅台、上菜、碰锅的画面（锅的画面藏起来，正在拖的东西取消），但锅照样煮。选背包格可以。
   - 再按 E 下来：站回坐之前旁边能站的地方，车刹停。被打倒、组件关闭、完成 / 失败停住时也要离开，车刹停，不能留下还在走的车或锁住的输入。
3. **镜头**：坐着时镜头对准车中间，大小用 `DriveTuning`"开车时镜头大小" = 14；坐下、下来时平滑过渡。仍然不露出地图外。没坐着时和现在一样。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：驾驶座的位置规则（默认位置、被占了会挪、两个锅不会压到它）
- [ ] Play：用虚拟键盘 E 坐、WASD 开、E 下，来回 3 次；坐着时点左键、右键、空格、丢东西的键都没反应，下来后全部恢复；按住 W 时按 E 下来，车会停、人不会乱走；开车时被打倒 → 离开座位，车停，复活后能正常走
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Player/PlayerDriving.cs`、`Editor/SceneBuild/Prototype/PrototypeDriving.cs` | 新增 | |
| `Scripts/Data/DriveTuning.cs`、`Scripts/Data/TruckLayoutTuning.cs` | 修改 | 新数值 |
| `Scripts/Truck/TruckLayout.cs`、`Scripts/Truck/TruckLayoutSolver.cs`、`Tests/EditMode/TruckLayoutTests.cs` | 修改 | 驾驶座的位置 |
| `Scripts/Player/PlayerInputReader.cs`、`Scripts/Core/FollowCamera.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上新组件 |
| 现有的 E 提示脚本、锅的画面脚本、`Tests/EditMode/` 里因构造函数变了编译不过的测试 | 修改 | 只在需要时，每个只改那一处，回报里写明 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`、输入资源；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
