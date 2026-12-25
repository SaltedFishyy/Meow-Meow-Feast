# T031g — 新方向 ⑦：丧尸一波波来

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"丧尸波次"。

## 目标
1. `Prototype` 场景里不再有开局 5 只、死了重生的团子。改成**一波波**来：开局 40 秒后第 1 波 2 只，之后每 45 秒一波，每波比上一波多 1 只。
2. 从地图边上随机位置出现，离玩家至少 6 格。行为和现在的团子完全一样（追玩家、打餐车、绕路）。
3. 场上最多 8 只（只算波次来的，不算顾客变的）。到了上限，这一波多出来的就不来了，不攒到下一波。
4. 杀掉不重生。计时不管上一波有没有打完。
5. 来新一波时，屏幕上方短暂显示"**第 N 波丧尸来了**"，2 秒后消失。

**注意**：丧尸**这次照旧掉肉**，等 T031h 有了动物再去掉，不然中间会没有肉可煎。

## 要做的事
1. 新数值文件类 `Scripts/Data/WaveTuning.cs`：`[TuningGroup("丧尸波次", 16)]`（先确认 16 没有别的组用）
   - `_firstDelay` = 40，标签"开局几秒后来第一波"
   - `_interval` = 45，标签"之后每几秒来一波"（最小 1）
   - `_firstCount` = 2，标签"第一波几只"
   - `_growth` = 1，标签"每波多几只"
   - `_maxAlive` = 8，标签"场上最多几只"
   - `_playerDistance` = 6，标签"出现时离玩家最近几格"
   - 生成器用 `LoadOrCreateTuning<WaveTuning>("WaveTuning")`，已存在的不能覆盖。
2. 新脚本 `Scripts/Combat/ZombieWaves.cs`：计时、数场上几只、从模板生成、死后销毁。位置取在 `MapBounds.WorldRect` 四条边内侧（留出半个身子），随机试几次满足离玩家距离的点；都不满足就用试过的里面离玩家最远的。提供"来了第几波"的事件给界面用。"这一波来几只"（第几波、场上还有几只 → 数量）和边上取点写成能单独测试的静态方法。
3. 新脚本 `Scripts/UI/WaveNotice.cs`：第 5 条目标的文字。位置在"已救 / 变丧尸"那行下面，不挡住它。文字只在新一波时拼一次。
4. 生成器 `PrototypeMonsters`：
   - `Monster Spawner` 物体和它的 `MonsterSpawner` 组件**保留但停用**（`enabled = false`）：`Awake` 里玩家和门挡板的忽略碰撞还要用，队友的 `CombatPrototypeBuilder` 也从这里拿团子模板和出生点。
   - 场景里那 5 只团子改成一开始就关着（`SetActive(false)`）。先看 `DemoWeaponTests`、`PlayerDashTests` 是怎么找"Cursed Dumpling"的，不能让它们失效；真的冲突就在回报里写清楚。
   - 加 `ZombieWaves`，模板沿用现有的（顾客变丧尸用的那只）。加提示文字，接好引用。**生成器会检查所有序列化引用，有空的就报错、不存场景**。
5. `CombatPrototypeBuilder.Configure`（队友的文件）：副本如果从新的 `Prototype` 重新复制，需要把 `MonsterSpawner` 重新启用、去掉 `ZombieWaves` 和它的提示文字，保证队友的场景和以前一样。只加这几行。
6. 测试 `Tests/EditMode/ZombieWavesTests.cs`：第 1、2、5 波的数量；到上限时截断；场上已满时为 0；边上取点总在地图里、贴着边、离玩家够远；玩家在角落也能取到点。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：开局没有团子；40 秒来 2 只，85 秒来 3 只；从边上出现，不在玩家旁边冒出来
- [ ] 杀掉不重生；场上不超过 8 只；顾客变的丧尸不占名额
- [ ] 提示文字出现 2 秒，不挡住血条和"已救"
- [ ] 改 `MMF → 数值 → 丧尸波次` 的间隔和上限，Play 中生效
- [ ] 完成 / 失败后不再来新的（游戏停住）；按 R 重开从第 1 波重新算

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/WaveTuning.cs`、`Scripts/Combat/ZombieWaves.cs`、`Scripts/UI/WaveNotice.cs`、`Tests/EditMode/ZombieWavesTests.cs` | 新增 | |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 修改 | 只改第 4 条 |
| `Editor/SceneBuild/Prototype/PrototypeHud.cs`、`Editor/PrototypeSceneBuilder.cs` | 修改 | 只加提示文字的生成和引用 |
| `Editor/WeaponWorkshop/CombatPrototypeBuilder.cs` | 修改 | 只加第 5 条那几行 |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：去掉丧尸掉落、蘑菇再长、动物（都是 h）、新的丧尸种类
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：等 40 秒看第一波，边打边做饭，看几波以后还忙不忙得过来。
