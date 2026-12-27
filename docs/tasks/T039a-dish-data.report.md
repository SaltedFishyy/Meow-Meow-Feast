## 完成情况
- ❌ **编译与场景生成**：运行时、编辑器、EditMode 测试程序集均编译通过，零报错、零警告。尚未在 Unity 中连续生成三次并检查序列化引用。
- ❌ **EditMode 测试**：独立执行的 12 个逻辑测试全部通过，完整 EditMode 测试待 Unity 验证。
- ✅ **原有玩法**：煎蘑菇停 30 秒、连续减半，煎肉及煎怪物四肢 +40，生食和焦土不能上桌。
- ✅ **菜谱数值**：已实现五道菜的独立数值、中文标签、汤锅食材和生成器防覆盖逻辑，删除顾客组旧数值。窗口实际显示待 Unity 验证。
- ✅ **旧接口清理**：项目 C# 脚本中已无 `FoodKind`、`_foodKind` 残留。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/DishDefinition.cs` | 新增菜谱数值定义及中文多选标签 |
| `Scripts/Data/ItemDefinition.cs` | 删除旧食物类型，改用 `Dish` 引用 |
| `Scripts/Data/CustomerTuning.cs` | 删除小食暂停和主餐进度两项 |
| `Scripts/Combat/CustomerCondition.cs` | 支持双效果、连续减半、治愈和主餐恢复 |
| `Scripts/Combat/Customer.cs` | 按菜谱读取喂饭效果 |
| `Scripts/Truck/DiningTable.cs` | 改用菜谱判断及传递 |
| `Scripts/Player/PlayerServe.cs` | 改用菜谱判断上桌资格 |
| `Editor/SceneBuild/Prototype/PrototypeDishes.cs` | 新增五道菜及三种汤物品生成逻辑 |
| `Editor/SceneBuild/Prototype/PrototypeItems.cs` | 仅补充缺失的菜谱引用 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 接入煎菜和汤的生成 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 煎怪物四肢共用煎肉菜谱 |
| `Tests/EditMode/DishDefinitionTests.cs` | 新增默认数值、标签、食材及喂饭测试 |
| `Tests/EditMode/CustomerConditionTests.cs` | 适配新接口，保留原断言 |
| `Tests/EditMode/DiningTableTests.cs` | 使用菜谱对象替代旧枚举 |

## 疑问
- 无。

## 决定 / 假设
- 使用 `[Flags]` 枚举和 `InspectorName` 实现中文多选标签。
- 默认值测试通过反射调用生成器的临时菜谱创建方法，避免设计师修改已有资产后影响测试。
- 三种汤使用不同的占位颜色。

## 用户需要在 Unity 里做的事
由 Claude 按约定执行：

1. 运行 `MMF → Build Prototype Scene` 三次，检查场景保存及引用。
2. 检查 `MMF → 数值 → 菜谱`，修改一道菜的数值后重新生成，确认修改保留。
3. 运行完整 EditMode 测试，核对已知三个队友叉子测试以外的结果。

## 已知问题 / 未完成
- 尚未完成 Unity 编辑器内的场景、数值窗口和完整测试验收。
- 未手改场景、`.asset`、`.meta`，未触碰 `LocalPackages/`，未提交 Git。
- 汤锅烹饪、画面及种族偏好按任务范围留待后续实现。