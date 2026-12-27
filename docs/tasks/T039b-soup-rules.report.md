## 完成情况
- ✅ 汤锅规则、菜谱匹配、实时数值读取及生成器补引用逻辑已完成。
- ✅ 使用 Unity 自带 Roslyn 独立编译 Runtime、Editor、EditMode 三个程序集，零报错、零警告。
- ✅ 新增 14 个测试用例，在独立模拟环境中全部通过。
- ❌ 尚未在 Unity 中连续运行生成器 3 次、检查场景保存及序列化引用。
- ❌ 尚未运行 Unity 完整 EditMode 测试。
- ✅ 已注册“汤锅”数值组，生成器保留已有数值和非空引用。实际窗口显示待 Unity 验证。

## 改动文件
均位于 `Assets/_MMF/` 下。

- `Scripts/Data/SoupTuning.cs` — 新增汤锅数值和菜谱引用。
- `Scripts/Cooking/SoupPotModel.cs` — 新增烹煮、取放、认菜和煮干规则。
- `Tests/EditMode/SoupPotModelTests.cs` — 新增 14 个测试用例。
- `Editor/SceneBuild/Prototype/PrototypeDishes.cs` — 创建缺失的数值资产并补充空引用。

## 疑问
无。

## 决定 / 假设
- 沿用煎锅的构造方式，由外部传入焦土物品。
- 使用双精度累计进度，按烹煮速度线性插值，半力度默认 6 秒煮好。
- 菜谱按食材种类及各自数量匹配，忽略放入顺序。
- 状态和内容变化共用 `StateChanged` 事件。

## 用户需要在 Unity 里做的事
按说明由 Claude 执行：

1. 连续运行原型场景生成器 3 次，检查保存及引用。
2. 打开 `MMF → 数值`，检查“汤锅”组及已有数值。
3. 运行完整 EditMode 测试，核对已知 3 个队友叉子测试。

## 已知问题 / 未完成
- 独立测试使用了临时 Unity API 模拟环境，仍需 Unity Test Runner 验证。
- 未修改场景、`.asset`、`LocalPackages/`，未涉及 T039c。