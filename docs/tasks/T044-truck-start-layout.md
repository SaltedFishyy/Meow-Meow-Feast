# T044 — 车里东西的开局位置能自己调

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"车内布局"。

## 目标
制作人要在 `MMF → 数值` 里自己调煎锅台、汤锅台、餐桌的开局位置，下次 Play 生效。默认值 = 现在的位置，默认画面不能有任何变化。

## 要做的事
1. **数值**：新 `Scripts/Data/TruckLayoutTuning.cs`，`[TuningGroup("车内布局", 22)]`，6 个整数（`Min(0)`）：
   - "煎锅：左起第几格（0 = 最左，下次 Play 生效）" = 0；"煎锅：上起第几格（0 = 最上，下次 Play 生效）" = 0
   - 汤锅同样两项 = 0、5
   - "餐桌（左上角那格）：左起第几格……" = 8；"……上起第几格……" = 2
   - 格子：左右从车内左墙算；上下的格线和 `TruckArea.SnapCell` 一致（从车内下墙往上排整格），第 0 行 = 最上面那个完整的格子，和现在的 `TopLeftCell` 是同一行。
2. **算位置**：新 `Scripts/Truck/TruckLayoutSolver.cs`，不依赖场景的纯计算。先放餐桌，再放煎锅，最后放汤锅；填的格子不合法就换成离它最近的合法格子（一样近时先上后下、先左后右）。合法 =
   - 整个占地在车内。餐桌要算上 4 个座位，桌子和每个座位各自的方块分开算（座位之间的 4 个角是空的，可以放锅台，和手动搬锅台一样）；
   - 不挡门（`TruckArea.BlocksDoor`）；
   - 不和已经放好的东西重叠（贴边可以）；
   - 不压住车正中间 1×1 的地方（玩家开局和复活在那里）。
   - 餐桌找不到合法格子：桌子和座位都不出现（现在就是这样）。锅台找不到：放宽"不挡门"再找一次。
3. **摆上去**：新组件 `Scripts/Truck/TruckLayout.cs`，挂在餐车上，`Start` 时读数值、算、摆好煎锅台、汤锅台、餐桌和座位。生成器建场景时也调用它，编辑器里看到的就是开局的样子。
   - 位置被改过的，每样在 Console 打一条 `Debug.LogWarning`，写清楚：哪样东西、填的是第几格、放到了第几格（中文）。没被改就不打。餐桌放不下也打一条。
4. **删掉旧的**：`CookStation` 的 `StartCorner`、`_startCorner`、`Start` 里定位的代码和因此没用的引用；`TruckArea` 的 `TopLeftCell`、`BottomLeftCell`、`LeftCell`；`TruckSeats.TryPosition` 和自己算位置的部分（改成由 `TruckLayout` 告诉它桌子在哪、出不出现）。相应的测试改到新规则上。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：默认数值在 12 × 7 的车里 = 现在的位置（煎锅、汤锅、桌子中心、4 个座位），没有东西被挪；填到车外、门口、桌子上、另一个锅台上、车正中间，都挪到最近的合法格子；锅台能放在 4 个座位之间的角上；车改小、改大、长宽不是整数都不重叠不出界；放不下桌子时两个锅台照样有位置
- [ ] Play：改数值后重新 Play，东西在新位置；不合法时有一条中文警告，没有报错；之后照样能搬锅台、上菜、绑人

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/TruckLayoutTuning.cs`、`Scripts/Truck/TruckLayoutSolver.cs`、`Scripts/Truck/TruckLayout.cs`、`Tests/EditMode/TruckLayoutTests.cs` | 新增 | |
| `Scripts/Cooking/CookStation.cs`、`Scripts/Truck/TruckArea.cs`、`Scripts/Truck/TruckSeats.cs` | 修改 | 第 4 条 |
| `Tests/EditMode/TruckSeatsTests.cs`、`Tests/EditMode/TruckDoorTests.cs` | 修改 | 只改用到旧方法的地方 |
| `Editor/PrototypeSceneBuilder.cs`、`Editor/SceneBuild/Prototype/PrototypeCooking.cs`、`PrototypeSoup.cs`、`PrototypeSeats.cs` | 修改 | 接上新组件 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`；`TruckTuning` 一个字都不要改；没让删的序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
