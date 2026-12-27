# T031h2 — 新方向 ⑧b：会逃跑的动物，打死掉肉；丧尸不再掉食材

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"食材"第 2 条、"丧尸波次"第 3 条。
> 上一步 T031h1 已完成（`ForageTuning`、`PrototypeForage`）。

## 目标
1. 地图上（车外）始终有 **3** 只动物，走走停停地游荡。白色方块，比丧尸小一点。
2. 动物**从不攻击**玩家和餐车。
3. 被武器打中就**逃跑**：往离玩家远的地方跑，速度变快；最后一次被打中 4 秒后恢复游荡。
4. 打死掉 **1 块怪肉**（一定掉）。**30 秒**后在随机位置再出现一只，离玩家至少 6 格。
5. **丧尸不再掉食材**：波次来的、顾客变的都不掉。

## 要做的事
1. `ForageTuning`（"野外食材"组）加：
   - `_animalCount` = 3，`Min(0)`，"动物有几只（下次 Play 生效）"
   - `_animalRespawn` = 30，`Min(0)`，"动物死后几秒再出现"
   - `_animalDistance` = 6，`Min(0)`，"动物出现时离玩家最近几格"
   - `_fleeSeconds` = 4，`Min(0)`，"动物被打后逃跑几秒"
   - `_fleeSpeed` = 3.5，`Min(0)`，"动物逃跑速度"
2. 动物用现有的 `Monster` + `MonsterSkillTarget` + `MonsterDrops`，**不加** `MonsterAttack`、`MonsterTargeting`、`MonsterTruckRoutine`。数值放新的 `Data/Monsters/Animal.asset`（`MonsterDefinition`，生成器只在缺失时创建）：大小 0.7、血 36、速度 1.2、颜色接近白色 (0.95, 0.95, 0.9)。掉落表 `Data/Monsters/AnimalDrops.asset`：`MonsterMeat` 几率 1。
3. 新脚本 `Scripts/Combat/AnimalRoaming.cs`：给 `Monster` 提供下一步去哪里和当前速度。
   - 游荡复用 `CustomerWander`（停顿时间和离餐车距离就用顾客那两个数值，先不单独做）。
   - 逃跑：从可走的随机点里选离玩家远、并且不用迎着玩家跑的；跑到了还没到时间就再选一个。路线用 `MonsterTargeting.NextWaypoint` 绕开餐车，不进车、不出地图。被逼到角落也要继续动，不能原地发抖。
   - 被打中的通知：只算武器直接打中，流血不重新触发逃跑。
4. `Monster`：没有 `EnemyBrain` 也没有 `MonsterTargeting` 时，从 `AnimalRoaming` 取目的地和速度。其他怪物的走法一点都不能变。检查 `Monster` / `MonsterSkillTarget` / `ThrownItem` / 武器里有没有默认"一定有 `MonsterTargeting` 或 `MonsterAttack`"的地方，会空引用的要处理。
5. 新脚本 `Scripts/Combat/AnimalSpawner.cs`：开局生成、死后计时补。每只各自计时。
6. 生成器：`PrototypeForage` 加 `CreateAnimals`，在 `PrototypeSceneBuilder` 里调用。**生成器会检查所有序列化引用，有空的就报错、不存场景**。
7. 丧尸模板（"Turned Zombie Template"，波次和顾客变的都用它）去掉 `MonsterDrops`。场景里关着的 5 只团子**保留** `MonsterDrops`：队友的 `CombatPrototypeBuilder` 要从它们复制。
8. 测试 `Tests/EditMode/AnimalRoamingTests.cs`：逃跑点选择写成能单独测的静态方法（离玩家远、不迎着玩家、在地图里车外、没有好的点时也给得出一个）；逃跑计时（再被打重新计时、时间到恢复）。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：开局 3 只动物，都在车外；60 秒内不攻击、不进车、不出地图，玩家和餐车不掉血
- [ ] 打一下 → 往远处跑、变快；4 秒后恢复慢慢走
- [ ] 打死掉 1 块怪肉，能捡、能煎；30 秒后再出现一只，离玩家 6 格以上；总数不超过 3
- [ ] 波次丧尸、顾客变的丧尸打死都不掉东西
- [ ] 顾客、丧尸的走法和以前一样

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Combat/AnimalRoaming.cs`、`Scripts/Combat/AnimalSpawner.cs`、`Tests/EditMode/AnimalRoamingTests.cs` | 新增 | |
| `Scripts/Data/ForageTuning.cs` | 修改 | 只加第 1 条 |
| `Scripts/Combat/Monster.cs`、`Scripts/Combat/MonsterSkillTarget.cs` | 修改 | 只加第 3、4 条需要的 |
| `Editor/SceneBuild/Prototype/PrototypeForage.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只加动物 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只改第 7 条；需要的话把建动物要用的方法改成 `internal` |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：别的动物种类、动物偷食材、新的肉类或料理、改"怪肉"的名字
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：找白色动物，打它会跑，追上打死捡肉，回车里煎。
