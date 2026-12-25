# T031c1 — 新方向 ③a：顾客在地图上游荡

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"顾客"。
> 原来的 T031c 拆成两半：**这次只做 c1（游荡和出现方式）**，还手和打晕是 c2。

## 目标
1. 顾客不再追玩家、不再打餐车，在整张地图上随便走来走去，不会走进餐车里。
2. 开局就有 2 个顾客，之后隔一段时间来 1 个；场上最多几个仍按现有数值。
3. 出现在地图上随机的地方，离餐车有一段距离，不再是固定的 2 个点。

## 要做的事
1. 新脚本 `Scripts/Combat/CustomerWander.cs`：只管"下一步走去哪"。
   - 在地图范围内、餐车外随机选一个目标点；走到、或者 2 秒几乎没靠近（被挡住）就换一个；走到后停一小会儿再走。
   - 选点写成能单独测试的静态方法：传入地图矩形、餐车外框、离餐车最近距离、随机数来源；结果一定在地图里，并且离餐车外框不小于给定距离。试了若干次选不到就返回 false，不能死循环。
2. `MonsterTargeting`：同一物体上有 `CustomerWander` 时，目标用它给的点，`IsChasingPlayer` 一直是 false；仍然用现有的 `NextWaypoint` 绕开餐车。没有这个组件的怪物行为完全不变。引用在 `Awake` 里取一次。
3. 顾客模板去掉 `MonsterAttack` 和 `MonsterTruckRoutine`（顾客不再攻击；c2 需要还手时再加回合适的部分）。`Customer` 里相应的引用和代码也删掉。`Monster` 本来就允许没有 `MonsterAttack`。
4. `CustomerTuning`：
   - 删掉"开局几秒来第一个"（`_firstDelay`），换成 `_initialCount` = 2，`Min(0)`，标签"开局有几个"。
   - `_interval` 的默认值改成 25（已有的数值文件不动）。
   - 加 `_truckDistance` = 3，`Min(0)`，标签"出现和走动时离餐车最近几格"。
   - 加 `_wanderPause` = 1，`Min(0)`，标签"走到后停几秒"。
5. `CustomerSpawner`：开局一次生成 `min(开局有几个, 最多几个)` 个；之后按间隔来；位置用第 1 条的选点方法。删掉 `_spawnPoints`、轮流出生点和第一次延迟的旧逻辑。
6. 生成器 `PrototypeMonsters`：顾客模板加 `CustomerWander`、去掉第 3 条的两个组件和 2 个固定出生点，接好引用。团子和丧尸模板不变。
   - 顺手补一处：顾客头顶进度条后面加一个深色底框（和 `CustomerConditionBar` 的 `_size` 一样大，不随进度变），看得出满格有多长。只在生成器里加，不改 `CustomerConditionBar`。
7. 新测试 `Tests/EditMode/CustomerWanderTests.cs`：选点总在地图里、离餐车够远；空间不够时返回 false。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次，序列化引用都不为空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：开局就有 2 个顾客，四处走动，靠近也不追人、不打人、不打车；不会穿过或走进餐车；进度条、喂饭、变丧尸都和之前一样
- [ ] 变成的丧尸和场上的团子仍然追人、打车
- [ ] 顾客头顶进度条后面有深色底框，长度不变

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/CustomerWander.cs`、`Tests/EditMode/CustomerWanderTests.cs` | 新增 | |
| `Scripts/Combat/MonsterTargeting.cs` | 修改 | 只加第 2 条的分支 |
| `Scripts/Combat/Customer.cs` | 修改 | 只删攻击和餐车节奏的引用 |
| `Scripts/Combat/CustomerSpawner.cs` | 修改 | 只改第 5 条 |
| `Scripts/Data/CustomerTuning.cs` | 修改 | 只改第 4 条 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只改第 6 条 |

场景由 Claude 用生成器更新，不要手改。数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM
- 这次**不做**：被打还手、打晕、打不死（c2，现在打 3 滴血还是会死，保持原样）、搬人和椅子（d）、小食 / 主餐（e）、波次（g）、动物（h）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：开局就能看到 2 个粉色顾客在地图上走动，靠近他们不会被打。
