# T033b1 — 餐桌 ②a：桌边按 E 上菜，整桌一起吃

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"喂饭"。
> T033a（桌子和座位）已完成。b 拆成两半：**b1（这次）规则和按键** → b2 桌上的显示、提示文字、去掉扔着喂。

## 目标
1. 选中煎好的菜（`ItemDefinition.Food` 不是 `None`），站在桌边按 **E**：背包里少一份，菜放上桌。
2. 菜放上桌的那一刻，**已经坐着的每个顾客各自**得到效果（用现有的 `Customer.TryFeed`，每人的停顿、减半、进度各算各的）。之后才坐下的吃不到。
3. 桌子被占用 **4 秒**，过了才能放下一份。吃的人中途走光了也照样等到 4 秒。
4. 放不上去的情况，头顶显示"x"（`PlayerBackpack.ShowFailure`），菜不会少：没人能吃、桌上还有菜、手里是生的或焦的。

## E 键的先后
1. 正扛着顾客 → 和现在一样（坐下 / 放在脚下）。
2. 没扛人、没举锅台、在桌边、选中的是煎好的菜 → 上菜；放不了就显示"x"。**哪怕旁边有晕倒的顾客或锅台，也算上菜。**
3. 其他 → 和现在一样（扛人、采集、放进锅里）。
4. 选中生的或焦的，在桌边，并且第 3 步里没有任何事能做（旁边没有能扛的人，也不在锅台范围内）→ 显示"x"。
5. 选中武器或空格子时，在桌边按 E 不显示"x"。

## 要做的事
1. 新数值文件类 `Scripts/Data/DiningTuning.cs`：`[TuningGroup("餐桌", 18)]`（先确认 18 没有别的组用）
   - `_eatSeconds` = 4，`Min(0)`，"整桌吃一份菜要几秒"
   - `_serveRange` = 1，`Min(0)`，"多近能上菜（格，从餐桌边算）"
   - 生成器用 `LoadOrCreateTuning<DiningTuning>("DiningTuning")`。
2. 新脚本 `Scripts/Truck/DiningTable.cs`：放在桌子上。管"现在桌上是什么菜、吃了多久、能不能放、放上去给每个人喂"。公开当前的菜和 0～1 的吃饭进度（b2 要显示），Play 里改秒数马上生效。只写这次和 b2 要用的东西。
3. `TruckSeat`：公开坐着的顾客。`TruckSeats`：把"离整套边缘多远"抽成一个方法，坐下和上菜共用；提供遍历坐着的人的办法，不要每次分配列表。
4. 新脚本 `Scripts/Player/PlayerServe.cs`：上面"E 键的先后"第 2、4、5 条。
5. `PlayerInputReader`：只在 E 的回调里接上。
6. 生成器：`PrototypeSeats` 里加组件和引用。**生成器会检查所有序列化引用，有空的就报错、不存场景**。没有 `PlayerServe` 的场景（队友的战斗副本）E 键照旧。
7. 测试 `Tests/EditMode/DiningTableTests.cs`：吃饭计时和占用（没放时是空的、放上后占用、到时间空出来、中途改秒数按新的算）；两个顾客一起吃，各自的进度和小食减半互不影响；没人坐放不上；坐着但已经治愈的不算能吃的人。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：坐 2 人，上一份煎肉 → 两人都 +40，背包只少 1 份；4 秒内再上 → "x"，不少；4 秒后能上
- [ ] 上菜后才坐下的人，进度不变
- [ ] 煎蘑菇：两人都停住 30 秒；其中一人之前吃过蘑菇，只有他减半
- [ ] 没人坐、生肉、焦土 → "x"；叉子 → 没反应
- [ ] 扛人、坐下、放进锅里照旧能用；右键扔着喂这次还能用（b2 才去掉）

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/DiningTuning.cs`、`Scripts/Truck/DiningTable.cs`、`Scripts/Player/PlayerServe.cs`、`Tests/EditMode/DiningTableTests.cs` | 新增 | |
| `Scripts/Truck/TruckSeat.cs`、`Scripts/Truck/TruckSeats.cs` | 修改 | 只改第 3 条 |
| `Scripts/Player/PlayerInputReader.cs` | 修改 | 只改 E 的回调和取组件 |
| `Editor/SceneBuild/Prototype/PrototypeSeats.cs` | 修改 | 只加第 6 条 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只在 `PrototypeSeats.Create` 需要多传参数时改那一行 |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：桌上显示菜、吃饭进度条、"按 E 上菜"提示、去掉扔着喂（b2）；挣脱绳子（c）；改其他数值
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：绑好 2 个顾客，煎一块肉，选中它站在桌边按 E，两个人的进度一起涨。
