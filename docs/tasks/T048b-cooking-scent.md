# T048b — 做饭的香味把顾客引过来

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 香味"。

## 目标
锅里正在煮时，车周围有一圈看得见的香味；圈里走动的顾客慢慢往车走，到车边停下来等。

## 要做的事
1. **`Scripts/Data/ScentTuning.cs`**（`TuningGroup("香味", 27)`）：香味半径 18、闻到后走路速度 1、圈的透明度 0.12 🟡，都是 Play 时改立刻生效。
2. **`Scripts/Truck/TruckScent.cs`**（挂在餐车上）：
   - 开着的条件：煎锅在 `CookingFirst` / `CookingSecond` / `ReadyFirst` / `ReadySecond`，或汤锅在 `Cooking` / `Ready`。空锅、放着拿出来的、焦了的都不算 🟡。
   - 中心是车身中间，跟着车走。提供"这个点闻得到吗"。
   - 画面：地面上一个淡淡的圆（贴地，按镜头 45° 显示成和地面一致的椭圆，暖色），排序在地面上面、其他东西下面；开关时 0.3 秒左右淡入淡出，不挡任何东西、没有碰撞。
3. **顾客**（`Scripts/Combat/CustomerScent.cs`）：闻得到、并且在普通走动（没被激怒、没晕、没被扛、没坐下）时：
   - 目标换成车身外面离自己最近的一点（留出身体大小），速度用"闻到后走路速度"；照样绕开树和车。
   - 到了就停下等。几个顾客一起来时不要叠在一起，沿车边散开就行。车开走了又闻得到就继续跟。
   - 锅停了或离开半径 → 恢复原来的游荡（回到自己的范围里走）。被打 → 照原来的还手。
   - 香味只在接了这个组件的场景里有；`Combat Prototype` 没有，行为不变。
   - 不影响"遇到后才恶化"的规则：没见过的被引过来，出现在画面里才开始恶化。
4. 丧尸、动物不受香味影响。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：每种锅的状态是否有香味；半径边界；目标点在车外
- [ ] Play：煮汤时圈出现，圈里的顾客走到车边停下，速度约 1，隔着树也到得了；圈外的不变；锅停了，圈消失，顾客走开；被打的顾客还手；3 个顾客到车边不叠在一起、不来回抖；开车时圈跟着车
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/ScentTuning.cs`、`Scripts/Truck/TruckScent.cs`、`Scripts/Combat/CustomerScent.cs` | 新增 | |
| `Editor/SceneBuild/Prototype/PrototypeScent.cs`、`Tests/EditMode/ScentTests.cs` | 新增 | 生成器部分、测试 |
| `Scripts/Combat/Monster.cs`、`Scripts/Combat/MonsterTargeting.cs`、`Scripts/Combat/CustomerWander.cs` | 修改 | 只在选目标 / 速度处接上，能少改一个就少改一个 |
| `Editor/PrototypeSceneBuilder.cs`、`Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
