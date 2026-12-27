# T047c — 蘑菇只在森林，动物只在草原

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"大地图和开车 / 环境"。

## 目标
森林里有 8 个蘑菇点，草原上有 6 只动物；蘑菇不长在草原，动物不去森林。

## 要做的事
1. **蘑菇点**：不再由生成器摆固定位置，改成 Play 开始时在 `WorldZones.ForestRect` 里摆（新脚本 `Scripts/Cooking/MushroomPatches.cs`，摆位置写成纯静态方法）。
   - 整个在森林里，离地图边 ≥ 1；离树干 ≥ 1；离车的开局位置 ≥ 3；蘑菇点之间 ≥ 8 🟡；森林的上下左右都有，不挤在一边。
   - 在 `ForestTrees` 摆好之后再摆（不依赖碰巧的先后顺序）。同一个编号每次一样；不碰 `UnityEngine.Random` 的状态；摆不下就少摆，一条中文警告，不死循环。
   - `MushroomSpot` 的规则（摘了再长、被车盖住藏起来）不变。
   - `ForageTuning` 加：蘑菇点有几个 8、蘑菇点之间最近几格 8、蘑菇的排法编号 1（下次 Play 生效）🟡。生成器里旧的固定位置代码删掉。
2. **动物**：只在 `WorldZones.GrassRect` 里出现、游荡、逃跑。逃跑到草原边上时沿边或往别处逃，不进森林、不站着发呆。被车推进森林时，自己走回草原。
   - 做法：`CustomerWander` 加一个可选的活动范围（到处 / 森林 / 草原，默认"到处"，没设置时行为和现在一样），`AnimalRoaming` 用同一个范围。后面 T048a 会让每个顾客有自己的范围，所以要能在 Play 时按个体设置。
   - 默认只数 3 → 6：改 `ForageTuning` 的默认值；现有 `.asset` 由 Claude 改。

**不做**：顾客的范围和分布（T048a）。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：编号 1～50 默认数值都摆满 8 个并满足每条间距；同编号相同；森林很小时不死循环；逃跑点永远在给定范围里
- [ ] Play：8 个蘑菇都在森林、能捡、会再长；6 只动物都在草原；在草原左边缘打动物，它不逃进森林；把动物放进森林，它走回草原；玩 3 分钟没有动物停在森林里
- [ ] `Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Cooking/MushroomPatches.cs`、`Tests/EditMode/MushroomPatchesTests.cs` | 新增 | |
| `Scripts/Core/ForestTrees.cs`、`Scripts/Core/WorldZones.cs` | 修改 | 只在先后顺序 / 范围需要时 |
| `Scripts/Data/ForageTuning.cs` | 修改 | 新数值、动物默认只数 |
| `Scripts/Combat/CustomerWander.cs`、`Scripts/Combat/AnimalRoaming.cs`、`Scripts/Combat/AnimalSpawner.cs` | 修改 | 只加范围 |
| `Editor/SceneBuild/Prototype/PrototypeForage.cs`、`Editor/SceneBuild/Prototype/PrototypeWorld.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上，删旧的固定位置 |
| `Scripts/Cooking/MushroomSpot.cs`、`Tests/EditMode/` 里因此编译不过的测试 | 修改 | 只在需要时，回报里写明 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
