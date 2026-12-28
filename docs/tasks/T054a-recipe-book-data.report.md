## 完成情况
- ❌ 编译通过，Runtime、Editor、EditMode 三个程序集均无报错和警告。生成器连续运行 3 次及序列化引用检查尚未执行。
- ❌ 已新增 6 个 EditMode 测试，覆盖要求的全部场景，使用临时存档路径。尚未在 Unity 中运行测试。
- ❌ 已实现取菜发现、种族喜好记录、永久存档和清空功能，尚未进行 Play 验收。
- ✅ 未引入需要删除的旧代码，`Combat Prototype` 场景没有变化。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/RecipeBookTuning.cs` — 新增菜谱本数值、菜谱列表及默认 2 秒提示时间。
- `Scripts/Run/RecipeBook.cs` — 新增发现记录、喜好记录、查询及事件。
- `Scripts/Run/RecipeSave.cs` — 新增 JSON 存档、临时文件替换、坏文件处理和未知 ID 保留。
- `Editor/RecipeBookMenu.cs` — 新增带确认弹窗的清空菜单。
- `Editor/SceneBuild/Prototype/PrototypeRecipes.cs` — 新增场景接线和首次创建数值资产的逻辑。
- `Tests/EditMode/RecipeBookTests.cs` — 新增 6 个测试。
- `Scripts/UI/StationDragInput.cs` — 增加手动取菜及最后翻面自动收菜成功事件。
- `Scripts/Combat/Customer.cs` — 增加携带种族和菜品信息的爱心事件。
- `Editor/PrototypeSceneBuilder.cs` — 接入菜谱本生成器。

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 菜品使用 `ItemDefinition.Id`，种族使用资产 GUID，由生成器写入场景。
- 保留原有 `FavoriteEaten` 无参事件，新增独立事件供菜谱本使用，因此无需修改 `CustomerClueView.cs`，原有局内图标逻辑不变。
- 未知 ID 保留在存档中，正常查询时只匹配当前菜谱和种族。
- 已有数值资产不覆盖，首次创建时才填入蘑菇和怪肉。

## 用户需要在 Unity 里做的事
1. 由 Claude 连续运行 3 次 `MMF → Build Prototype Scene`，检查场景保存及引用。
2. 运行 EditMode 测试。
3. Play 验证取菜、冒爱心、重开后的记录，以及 `MMF → 清空菜谱本`。

## 已知问题 / 未完成
- 尚未完成 Unity 编辑器内的生成器、测试及 Play 验收。
- 未手改场景、`.asset` 或 `.meta`，保留了工作区原有的数值资产改动。
- `git diff --check` 通过，原有脚本换行符保持不变。