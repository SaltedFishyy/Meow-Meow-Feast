## 完成情况
- ✅ Runtime、Editor、EditMode 三个程序集编译通过，0 报错、0 警告。
- ✅ 完成顾客分布、种族偏好地区、出生点筛选、补员和遇到后恶化逻辑。
- ✅ 新增测试中，6 个可独立运行的用例通过。
- ❌ 尚未在 Unity 内执行完整 EditMode 测试、镜头边界测试、生成器连续运行 3 次及 Play 验收。
- ✅ 保留未接新数值文件时的原有逻辑，未修改 `Combat Prototype` 场景及原有数值。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/CustomerWorldTuning.cs` — 新增顾客分布数值组。
- `Scripts/Data/SpeciesDefinition.cs` — 增加主要地区和初始化标记。
- `Scripts/Data/CustomerTuning.cs` — 仅修改两个标签。
- `Scripts/Core/CameraView.cs` — 新增镜头范围判断。
- `Scripts/Combat/CustomerSpawner.cs` — 分布、出生筛选、间距和补员。
- `Scripts/Combat/CustomerWander.cs` — 支持传入出生距离及候选点筛选。
- `Scripts/Combat/Customer.cs` — 接入遇到判定。
- `Scripts/Combat/CustomerEncounter.cs` — 新增恶化计时控制。
- `Editor/SceneBuild/Prototype/PrototypeSpecies.cs` — 补齐已有种族的地区设置。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入新数值和地图区域。
- `Editor/PrototypeSceneBuilder.cs` — 传递地图区域引用。
- `Tests/EditMode/CustomerDistributionTests.cs` — 新增分布、距离、恶化和镜头边界测试。

## 疑问
- 无。

## 决定 / 假设
- 在首次 `Update` 放置开局顾客，确保树和镜头已完成初始化。
- 使用隐藏的初始化标记，保留设计师后续手动选择的“到处”。
- 32 次选点仅允许放宽开局间距，其他出生限制始终保留。

## 用户需要在 Unity 里做的事
- 由 Claude 运行 `MMF → Build Prototype Scene`，更新场景和数值资产。
- 执行完整 EditMode 测试及说明书中的 Play 验收。

## 已知问题 / 未完成
- 尚未验证生成器重复运行、序列化引用完整性、实际出生分布及三分钟恶化表现。
- 未手改场景、`.asset` 或 `.meta`，未提交 Git。