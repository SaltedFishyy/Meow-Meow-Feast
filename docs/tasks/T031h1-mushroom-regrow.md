# T031h1 — 新方向 ⑧a：蘑菇摘掉后会再长

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"食材"第 1 条。
> 原来的 T031h 拆成两半：**这次只做 h1（蘑菇）**，动物是 h2。

## 目标
1. 现有的 4 个蘑菇点位置不变。走过去就捡，和现在一样。
2. 摘掉后 **30 秒**，同一个点再长出来一个。
3. 没摘的蘑菇**一直在**，不会消失（现在 60 秒后会自己消失，之后再也没有）。
4. 背包满了捡不起来时，蘑菇留在原地，不开始计时。

## 要做的事
1. 新数值文件类 `Scripts/Data/ForageTuning.cs`：`[TuningGroup("野外食材", 17)]`（先确认 17 没有别的组用）
   - `_mushroomRegrow` = 30，`Min(0)`，标签"蘑菇摘掉后几秒再长出来"
   - 生成器用 `LoadOrCreateTuning<ForageTuning>("ForageTuning")`，已存在的不能覆盖。
2. 新脚本 `Scripts/Cooking/MushroomSpot.cs`：放在每个点上。开局生成一个 `WorldItem`（用 `WorldItem.Initialize`，寿命传 `float.PositiveInfinity`，捡起延迟 0，大小和现在一样 0.4）。被捡走后计时，到时间再生成。计时期间在 Play 里改数值要马上生效。
3. 生成器 `PrototypeHud.CreateBackpackContent` 里摆蘑菇的那段：改成摆 `MushroomSpot`。挪到新文件 `Editor/SceneBuild/Prototype/PrototypeForage.cs`，在 `PrototypeSceneBuilder` 里调用（h2 的动物也会放这里）。蘑菇的 `ItemDefinition` 仍要在 `PrototypeCooking.CreateFrying` 之前建好。**生成器会检查所有序列化引用，有空的就报错、不存场景**。
4. `WorldItem` 里如果有因此不再用到的序列化字段或代码，删掉；还有别处在用就保留。先查队友的场景和生成器有没有用。
5. 测试 `Tests/EditMode/MushroomSpotTests.cs`：计时逻辑写成能单独测的（没摘不计时；摘掉后到时间长一个，只长一个；计时中改数值按新数值算）。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：开局 4 个蘑菇，位置和以前一样；放着 70 秒还在；捡走一个，30 秒后同一个点又有一个，能再捡
- [ ] 背包满时走过去，蘑菇还在，不会多长
- [ ] 扔在地上的东西照旧会过期、能捡

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/ForageTuning.cs`、`Scripts/Cooking/MushroomSpot.cs`、`Editor/SceneBuild/Prototype/PrototypeForage.cs`、`Tests/EditMode/MushroomSpotTests.cs` | 新增 | |
| `Editor/SceneBuild/Prototype/PrototypeHud.cs` | 修改 | 只删掉摆蘑菇那段 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只加一处调用 |
| `Scripts/Player/WorldItem.cs` | 修改 | 只在第 4 条需要时改 |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：动物、去掉丧尸掉落（h2）、队友 `HarvestField` 那套种植
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：捡一个蘑菇，等 30 秒回来看，又长出来了。
