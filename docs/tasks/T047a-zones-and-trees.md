# T047a — 森林、草原的地面，和挡路的树

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 环境"。

## 目标
主场景左半边是森林、右半边是草原，一眼分得清；森林里有 22 棵树，挡人、挡车，车一定开得过去。

## 要做的事
1. **`Scripts/Core/WorldZones.cs`**：按 `MapBounds.WorldRect` 给出 `ForestRect`（左半）、`GrassRect`（右半），并让两块地面的显示跟着地图大小变（Play 时改"地图宽 / 高"立刻生效，和 `MapBounds` 一样）。两块颜色明显不同、都和人物、顾客、丧尸、地上的东西分得清；排序在原来的地面上面、其他东西下面。没有碰撞。
2. **`Scripts/Core/ForestTrees.cs`**：Play 开始时在森林里摆树。
   - 每棵树：静态 `BoxCollider2D`（树干大小），放在第 **8** 层（不改 `ProjectSettings`，直接用层号）；竖起来的占位图（比人高，用现有的 upright / 前后遮挡做法，和人物按脚底位置互相遮挡），占位图由生成器画一张 `Tree.png`，做法照现有占位图。
   - 树 2～3 棵成一丛 🟡。**同一丛**里树和树之间留的空要让人和怪走得过去（≥ 1.6 格）。**任意两丛之间**：横向空隙 ≥ 车身宽 + 1，**或者**纵向空隙 ≥ 车身高 + 1（用 `TruckArea.ExteriorRect` 的真实大小，不写死）。离地图边要么贴近（车不需要从那里过），要么留够车身加 1。
   - 车的开局位置四周留出车身加 3 格的空；树整个在森林里。
   - 位置由固定的编号（seed）决定：同一个编号每次 Play 完全一样；用自己的 `System.Random`，不碰 `UnityEngine.Random` 的状态。
   - 摆不下时少摆几棵，Console 一条中文警告，不能死循环。
   - 摆位置的算法写成纯静态方法，方便测试。
3. **`Scripts/Data/ForestTuning.cs`**（`TuningGroup("森林", 25)`）：树有几棵 22、一丛最多几棵 3、树干大小 0.8、树的样子多高 3、树的排法编号 1（都是下次 Play 生效，标签里写明）🟡。
4. 生成器：建 `WorldZones`、`ForestTrees`；`TruckDrive._obstacles` 设成第 8 层。车被树挡住、沿树边滑过去；车推东西时不会推进树里（`TruckPush` 已经支持）。

**不做**（后面的小任务）：顾客 / 丧尸 / 动物绕开树（T047b）；蘑菇和动物的位置（T047c）；顾客分布（T048a）。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：编号 1～50 默认数值都摆满 22 棵，并满足上面每一条间距；同编号结果相同；地图很小时不死循环
- [ ] Play：人和车走不进树；武器、扔的东西不被树挡；全速撞树车不穿过去、不卡住，能往反方向和旁边开走
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Core/WorldZones.cs`、`Scripts/Core/ForestTrees.cs`、`Scripts/Data/ForestTuning.cs` | 新增 | |
| `Editor/SceneBuild/Prototype/PrototypeWorld.cs`、`Tests/EditMode/ForestTreesTests.cs` | 新增 | 生成器部分、测试 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
