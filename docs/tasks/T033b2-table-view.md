# T033b2 — 餐桌 ②b：桌上看得见菜和吃饭进度；去掉扔着喂

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"喂饭"。
> T033b1 已完成（`DiningTable`、`PlayerServe`）。

## 目标
1. 吃饭时，桌子中间立着这道菜（小方块，颜色用 `ItemDefinition.Color`，大小 0.4，和地上的东西一样带影子）。
2. 菜的上方一条小进度条，从空到满，满了菜和进度条一起消失。
3. 能上菜时，桌子上方显示"**按 E 上菜**"，样子和现在的"按 E 扛起"一样。这时不显示"按 E 扛起"（因为按 E 会先上菜）。
4. **去掉扔着喂**：右键扔出去的菜打到坐着的顾客，和打到别人一样弹开，不会被吃掉。右键扔东西本身照旧。

## 要做的事
1. 新脚本 `Scripts/UI/DiningTableView.cs`：读 `DiningTable.CurrentDish` 和 `Progress`，管显示和隐藏。进度条的做法参考 `CustomerConditionBar`（尺寸 1 × 0.12，深色底，暖黄色 (1, 0.8, 0.3) 的条）。桌子有 1 × 2.5 的缩放，菜和进度条**不能被拉长**，不要直接挂在缩放过的桌子下面。朝向镜头的做法和顾客进度条一样，不能被顾客、桌子、墙挡住。
2. `PlayerServe`：公开"现在按 E 能不能上菜"和桌子的位置，判断规则和真的上菜共用，不要写两份。`DiningTable` 需要一个"现在放这道菜放不放得上"的只读判断。桌子占着、没人能吃时不显示提示。
3. `CarryPrompt`：加上"按 E 上菜"，优先于"按 E 扛起"；正扛着人时仍是"按 E 绑上"。
4. `ThrownItem`：删掉喂顾客的代码和 `_customers`；`Customer.TryFeed` 保留（餐桌在用）。`ItemDefinition.FoodKind` 的注释改成现在的意思。
5. 生成器 `PrototypeSeats`：建显示用的物体、连引用。**生成器会检查所有序列化引用，有空的就报错、不存场景**。
6. 测试 `Tests/EditMode/DiningTableTests.cs`：加"放不放得上"的判断（没人坐、占着、能放、生的），并且判断本身不喂饭、不占桌子。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] Play：上菜后桌上看得见菜和进度条，4 秒走满后都消失；坐满 4 人时也看得清
- [ ] 提示：有人坐 + 选中煎好的菜 + 在桌边才出现"按 E 上菜"；吃的时候不出现
- [ ] 右键把煎肉扔给坐着的顾客：弹开、掉在地上、能捡回来，进度不变
- [ ] 扔东西打到丧尸、墙，和以前一样

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/UI/DiningTableView.cs` | 新增 | |
| `Scripts/Truck/DiningTable.cs`、`Scripts/Player/PlayerServe.cs` | 修改 | 只加第 2 条的判断 |
| `Scripts/UI/CarryPrompt.cs` | 修改 | 只加上菜提示 |
| `Scripts/Player/ThrownItem.cs`、`Scripts/Data/ItemDefinition.cs` | 修改 | 只改第 4 条 |
| `Editor/SceneBuild/Prototype/PrototypeSeats.cs` | 修改 | 只加第 5 条 |
| `Tests/EditMode/DiningTableTests.cs` | 修改 | 只加第 6 条 |

场景由 Claude 用生成器更新，不要手改。已有的数值 `.asset` 文件不要动。

## 范围限制
- 只动上面清单里的文件；不重写、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 被取代的代码、没用的 `using` 要删掉
- 这次**不做**：挣脱绳子（T033c）；改数值；改 E 的先后
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面

## 给用户的试玩步骤
1. 打开 `Prototype.unity` 按 Play：绑好顾客，选中煎肉走到桌边，看到"按 E 上菜"，按下去，桌上出现菜和进度条。
