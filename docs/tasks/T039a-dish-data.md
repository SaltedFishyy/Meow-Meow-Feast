# T039a — 每道菜一个数值文件：效果和标签

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0 "喂饭"第 5、6 条和"菜谱和标签"。

## 目标
现在所有小食都停 30 秒、所有主餐都 +40，写在"顾客"数值里。改成**每道菜有自己的效果和标签**，为汤和偏好做准备。煎蘑菇、煎肉的效果和现在完全一样。

## 要做的事
1. 新 `Scripts/Data/DishDefinition.cs`（ScriptableObject，`[TuningGroup("菜谱", 19)]`，每道菜一个文件）：
   - 菜名（窗口里认得出是哪道菜）、类型（小食 / 主餐）、"让进度停几秒"、"加多少进度"、标签（可多选：肉、菌、煎、汤）、"汤锅食材"（`ItemDefinition` 列表，可空，这次只存数据）。
   - 都有中文 `TuningLabel`，在 `MMF → 数值` 里能改。标签选项在窗口里也要显示中文（`InspectorName`）。
2. `ItemDefinition`：`_foodKind` / `FoodKind` / `Food` 换成一个对 `DishDefinition` 的引用 `Dish`（不是菜就是空）。所有用到的地方跟着改：能上桌 = `Dish != null`。
3. `CustomerCondition` / `Customer`：
   - 小食：停住秒数加上去，**同时可以加进度**；连着吃的减半规则对两样都乘（GDD）。加到 100 就治愈，和主餐一样。
   - 主餐：加进度、恢复小食效果（和现在一样）；如果这道主餐也写了停住秒数，就也停住。
   - `Customer.TryFeed` 改成接收 `DishDefinition`。
4. `CustomerTuning`：删掉"小食让进度停几秒""主餐加多少进度"两项（挪到每道菜了）；"连着吃小食，每次效果剩多少"留着。
5. 生成器：在 `Data/Dishes/` 下缺哪个就用 GDD 的默认值创建哪个（已经存在的**不覆盖数值**）：`FriedMushroom`、`FriedMeat`、`MushroomSoup`、`MeatMushroomSoup`、`Stew`。同时创建三种汤的物品：蘑菇汤、肉菇汤、乱炖（不同的占位颜色）。菜的物品没有 `Dish` 引用时才填。
   - 煎怪物手臂、煎怪物腿：现在也算主餐 +40，`Dish` 也指向 `FriedMeat`，行为和现在一样。
   - 汤锅食材按 GDD 填：蘑菇汤 = 蘑菇×2；肉菇汤 = 怪肉 + 蘑菇；乱炖 = 空。
6. 测试：现有测试跟着改，不放宽检查；新增：蘑菇汤停 40 秒并 +10；连着吃第二份停 20 秒并 +5；小食加到 100 会治愈；主餐后恢复；标签和默认数值跟 GDD 表一致。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）
- [ ] 煎蘑菇仍然停 30 秒、连着吃减半；煎肉仍然 +40；焦土和生的上不了桌
- [ ] 数值窗口有"菜谱"组，5 道菜都在；"顾客"组里旧的两项没了；改了某道菜的数，重新跑生成器不会被改回去
- [ ] 没有残留的 `FoodKind` 旧代码

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/DishDefinition.cs`、`Tests/EditMode/DishDefinitionTests.cs` | 新增 | |
| `Scripts/Data/ItemDefinition.cs`、`Scripts/Data/CustomerTuning.cs` | 修改 | 第 2、4 条 |
| `Scripts/Combat/CustomerCondition.cs`、`Scripts/Combat/Customer.cs` | 修改 | 第 3 条 |
| `Scripts/Truck/DiningTable.cs`、`Scripts/Player/PlayerServe.cs`，以及其他读 `ItemDefinition.Food` 的脚本 | 修改 | 只改 `Food` → `Dish` |
| `Editor/SceneBuild/Prototype/PrototypeItems.cs`、`PrototypeCooking.cs`、`PrototypeMonsters.cs`，以及生成器里其他传 `FoodKind` 的地方 | 修改 | 第 5 条 |
| `Editor/SceneBuild/Prototype/PrototypeDishes.cs` | 新增 | 创建菜的数值文件和汤的物品 |
| 用到旧接口的 EditMode 测试 | 修改 | 跟着改 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`
- 这次**不做**：汤锅怎么煮（T039b）、汤锅台和画面（T039c）、种族和偏好（T040）
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
