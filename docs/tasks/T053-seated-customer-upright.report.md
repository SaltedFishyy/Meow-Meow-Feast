## 完成情况
- ❌ 三个程序集独立编译通过，0 报错、0 警告。生成器连续运行 3 次及序列化引用检查待 Claude 验证。
- ❌ 已新增晕倒 → 坐下的恢复测试，编译通过，尚未运行 EditMode 测试。
- ❌ 已实现坐下恢复大小、种族颜色和进度条高度，身体默认下移 0.15 格。四座位、遮挡及治愈、变丧尸表现待 Play 验证。
- ✅ 未引入无用旧代码，`Combat Prototype` 场景没有变化，已有数值资产未修改。

## 改动文件
- `Scripts/Combat/CustomerStunView.cs` — 记录晕倒前的状态，坐下时恢复，并实时更新身体下移量。
- `Scripts/Data/VisualTuning.cs` — 新增「坐着时往下几格」，默认 0.15。
- `Editor/SceneBuild/Prototype/PrototypeMonsters.cs` — 接入画面数值文件。
- `Tests/EditMode/CustomerStunViewTests.cs` — 新增恢复、实时调节及治愈颜色保护测试。

## 疑问
- 无。

## 决定 / 假设
- 只移动身体图，不移动影子、遮挡排序轴和顾客碰撞体。
- 优先记录种族原色，避免受击闪白影响坐下后的颜色。
- 坐下时仅恢复一次颜色，避免覆盖后续治愈变白效果。

## 用户需要在 Unity 里做的事
- 由 Claude 连续运行生成器 3 次，检查场景保存和引用。
- 运行 EditMode 测试，并按验收标准进行 Play 检查。
- 可在 `MMF → 数值 → 画面` 实时调整坐姿下移量。

## 已知问题 / 未完成
- 尚未完成 Unity 内的生成器、测试和实际画面验收。
- Unity 自动生成了新增测试脚本的 `.meta` 文件。