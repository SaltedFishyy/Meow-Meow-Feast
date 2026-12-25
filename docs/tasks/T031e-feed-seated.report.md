## 完成情况
- ❌ 编译无报错、无警告，Runtime、Editor、EditMode 三个程序集均通过编译。生成器连续运行 3 次及序列化引用尚未验证。
- ❌ `CustomerConditionTests` 11 个用例全部通过，尚未运行完整 Unity EditMode 测试。
- ❌ 已实现小食暂停、连续递减、时间叠加、主餐推进、治愈消失及进度条变色，待 Play 验证。
- ❌ 已实现生肉、焦土拒绝喂食并沿用弹开逻辑，待 Play 验证。
- ❌ 已实现未绑顾客拒绝喂食、晕倒顾客允许食物穿过，待 Play 验证。
- ❌ 保留原有救援计数及完成流程，待验证救够 5 人显示「完成」。
- ✅ 全项目 C# 代码搜索确认 `FeedsCustomer` / `_feedsCustomer` 无残留。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

| 文件 | 改动 |
|---|---|
| `Scripts/Data/ItemDefinition.cs` | 新增食物种类枚举，删除旧喂食布尔字段及属性 |
| `Scripts/Data/CustomerTuning.cs` | 新增三项喂食数值，修改治愈消失时间标签 |
| `Scripts/Combat/CustomerCondition.cs` | 实现小食、主餐、暂停计时及互斥终态，删除旧 `Stop()` |
| `Scripts/Combat/Customer.cs` | 限制入座喂食，恢复静态触发器，治愈后启动消失流程 |
| `Scripts/Player/ThrownItem.cs` | 按食物种类尝试喂食 |
| `Scripts/UI/CustomerConditionBar.cs` | 新增可序列化的浅蓝白暂停颜色 |
| `Editor/SceneBuild/Prototype/PrototypeItems.cs` | 生成器创建及更新物品时写入食物种类 |
| `Editor/SceneBuild/Prototype/PrototypeCooking.cs` | 煎蘑菇设为小食，煎怪肉设为主餐 |
| `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` | 煎怪臂、煎怪腿设为主餐 |
| `Tests/EditMode/CustomerConditionTests.cs` | 替换旧喂食测试，补充新规则及边界测试 |

## 疑问（需要确认，没有就写"无"）
- 无。

## 决定 / 假设（仅限技术层面）
- 将 `FoodKind` 嵌套在 `ItemDefinition` 中，避免新增清单外文件。
- `CustomerCondition` 保持纯 C#，通过事件触发治愈表现，复用原有救援计数流程。
- 使用 Unity 自带 Roslyn 编译器及 Mono 独立验证，未启动 Unity batchmode。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器更新场景及物品资产，连续运行 3 次检查保存和引用。
2. 运行完整 EditMode 测试。
3. 打开 `Prototype.unity`，按 Play。打晕顾客，按 E 扛进车里绑到椅子上。
4. 采集蘑菇、打团子拿肉，煎好后右键投喂，检查暂停、进度增加、治愈消失及椅子释放。
5. 检查拒食弹开和累计救援 5 人后的完成提示。

## 已知问题 / 未完成
- Unity 场景、完整 EditMode 和 Play 验收尚未执行。
- **必须先运行生成器更新物品资产**，旧资产尚未写入新的食物种类。
- 未修改场景、数值资产、`LocalPackages/` 或其他清单外文件。工作区原有的资产改动已保留。