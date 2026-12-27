# T046a — 餐车能动，车里东西全部跟着走

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 开车"。

## 目标
餐车有一个"往这个方向开"的接口，一开，车和车里的所有东西一起平移，做饭、吃饭、恶化照常。这个小任务**没有驾驶座、不接按键**（T046b），**不推开车外的东西**（T046c）。

## 要做的事
1. **数值**：新 `Scripts/Data/DriveTuning.cs`，`[TuningGroup("开车", 24)]`："车速" = 8，"起步到全速几秒" = 0.4，"松手到停下几秒" = 0.3。都 Play 中生效。
2. **`Scripts/Truck/TruckDrive.cs`**（挂在餐车上）：
   - `SetDirection(Vector2)`（长度不超过 1；零 = 刹车）、`Velocity`、`Moving`。车身不转，只平移。
   - 整个车身（`TruckArea.ExteriorRect`）不能出 `MapBounds.WorldRect`，也不能进固定障碍（用一个 LayerMask 或标记组件，T047 的树会用；现在场景里还没有树，用测试验证）。贴着边斜着开时能沿着边滑。被挡住时速度要真的归零。
   - `timeScale = 0` 时不动。
3. **`Scripts/Truck/TruckRiders.cs`**：车每走一步，把车里的东西按同样的位移带走：煎锅台、汤锅台（包括正被玩家举着的）、餐桌、座位、桌上的菜、坐着的顾客、晕倒在车里地上的顾客、扛着的顾客、玩家、车里的丧尸、车里地上的东西、正在飞的东西、武器打出的东西。判断"在车里"用这一步移动之前的 `ExteriorRect`。
   - 车里的玩家和丧尸在车开动时照样能自己走路、攻击；墙和家具照样挡他们。
   - 车里每样东西相对车的位置，不能因为车在动而漂移；画面上也不能抖（显示器刷新率比物理频率高时也一样，`Rigidbody2D` 的插值要考虑到）。
   - 固定的家具能用父子关系解决的就用，不用每步去搬；`PlayerInteractor` 放下锅台时要接回车上。
   - 不在 `FixedUpdate` 里 `FindObjectsByType`，不产生 GC。已有的列表（`WorldItem.ActiveItems`、`CustomerStun.Active` 等）能用就用。
4. 检查**存着世界坐标**的地方，车开过以后不能错：锅台举起前的位置、丧尸在车里走路的目标、怪物绕车走路、扔东西的墙、车内镜头、复活位置、上菜 / 绑人的距离。需要改的才改。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：车速、起步、刹车、贴边滑、被障碍挡住、车里车外的判断
- [ ] Play：锅里在煮、桌上有菜、坐着 2 个顾客、地上 1 个晕倒的顾客、1 件地上的东西、玩家站着不动，车往各方向开 10 秒再停：每样相对车的位置误差 < 0.01，煮、吃、恶化的时间和停着时一样；停下以后能照常搬锅台、上菜、绑人、出入车门
- [ ] `Combat Prototype` 场景（没有 `TruckDrive`）没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/DriveTuning.cs`、`Scripts/Truck/TruckDrive.cs`、`Scripts/Truck/TruckRiders.cs`、`Tests/EditMode/TruckDriveTests.cs` | 新增 | |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 挂组件、接引用 |
| `Scripts/Player/PlayerInteractor.cs` | 修改 | 只改放下锅台时的父物体和记住的位置 |
| 第 4 条里确实会出错的脚本 | 修改 | 每个只改那一处，回报里逐个写明原因 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
