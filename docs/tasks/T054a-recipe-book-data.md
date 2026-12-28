# T054a — 菜谱本 ①：记住发现过的菜

> 给 Codex：先读 `AGENTS.md`，再读本说明书，再读 `docs/GDD.md` §5.0"菜谱本"。

## 目标
记住玩家做过哪些菜、哪个种族喜欢哪道菜，关掉游戏再开还在。这一步没有画面，T054b、T054c 才做。

## 要做的事
1. **菜谱列表**：新数值文件 `RecipeBookTuning`（数值窗口"菜谱本"组）：能煎的食材（开始是蘑菇、肉）、"新菜谱"提示显示几秒 2 🟡（T054c 用）。汤直接读 `SoupTuning` 的汤和乱炖。
   - 列表顺序：煎的、汤、乱炖。每条要能给出：成品、用哪个锅、食材、是不是乱炖。煎的食材就是能煎的那个东西，成品是它的 `FryingResult`；不要再另写一份。
   - 以后加新菜 = 加数据，不改代码。
2. **`RecipeBook`**（场景里一份）：
   - **发现**：玩家把做好的菜从锅里拿进背包那一刻。焦的、拿回生食材都不算。同一道菜只发现一次。
   - **谁喜欢**：某族吃某道菜冒爱心时，记下"这族喜欢这道菜"。
   - 两种记录都有事件，给后面的画面用。
   - 现有"第一次冒爱心后头上一直显示图标、只在这一局有效"不变。
3. **存档**：存在 `Application.persistentDataPath` 的 `recipes.json`，有变化就存。写法照 `CampSaveStore`（先写临时文件、文件坏了当成空的并给一条警告）。用菜和种族的固定 ID，不用显示的名字。存档里有不认识的 ID 时跳过，不报错、不删。
4. **清空**：菜单 `MMF → 清空菜谱本`，先弹窗确认。Play 时清空也马上生效。

## 验收标准
- [ ] 编译无报错无警告；生成器跑 3 次都能存下场景，序列化引用一个都不能空；已有的数值不会被改掉
- [ ] EditMode 测试全过（除了已知 3 个队友叉子测试）；新增测试：列表顺序和内容、只发现一次、存了再读、坏文件、不认识的 ID、清空。**测试用临时路径，不能碰玩家真的存档**
- [ ] Play：做菜拿出来就记下；焦的、生的不记；重开一局、停止再 Play 还在
- [ ] 没有用不到的旧代码；`Combat Prototype` 场景没有任何变化

## 要改的文件（只能动这些，都在 `Assets/_MMF/` 下）
| 文件 | 新增 / 修改 | 改哪部分 |
|---|---|---|
| `Scripts/Data/RecipeBookTuning.cs`、`Scripts/Run/RecipeBook.cs`、`Scripts/Run/RecipeSave.cs`、`Editor/RecipeBookMenu.cs`、`Editor/SceneBuild/Prototype/PrototypeRecipes.cs`、`Tests/EditMode/RecipeBookTests.cs` | 新增 | |
| `Scripts/UI/StationDragInput.cs` | 修改 | 只加"拿进背包"的事件 |
| `Scripts/Combat/Customer.cs`、`Scripts/UI/CustomerClueView.cs` | 修改 | 只让"吃到喜欢的菜"带上是哪道菜 |
| `Editor/PrototypeSceneBuilder.cs` | 修改 | 只接上 |

场景和 `.asset` 由 Claude 跑生成器更新，不要手改。

## 范围限制
- 只动上面清单里的文件；不重写无关部分、不改格式、**不改换行符**、不加 / 删 BOM；不动 `LocalPackages/`、`ProjectSettings/`；序列化字段名不许改
- 有不清楚的地方写进回报的"疑问"，不要自己决定玩法或界面
