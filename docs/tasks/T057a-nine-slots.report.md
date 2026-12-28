## 完成情况
- ✅ 背包代码默认值改为 9 格，每格最多叠 5 个。
- ✅ 数字键 1–9 可选格，允许选择空格，超出格数时无反应。
- ✅ 滚轮双向跳过空格，到两端停止，不循环。
- ✅ 食材和焦土可叠放，菜、汤和武器每格限 1 个。`CanAdd` 与 `TryAdd` 共用判定规则。
- ✅ 保留原有换格取消蓄力、攻击的事件机制。现有按键绑定未改变，`Combat Prototype` 场景未改动。
- ✅ 使用 Unity 自带编译器检查 Runtime、Editor、EditMode 三个程序集，零报错、零警告。背包模型 14 个测试全部通过。
- ❌ 尚未在 Unity 内运行完整 EditMode 测试及连续三次场景生成验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/BackpackTuning.cs` — 修改两个默认值。
- `Scripts/Player/BackpackModel.cs` — 实现滚轮跳空、越界忽略和物品叠放上限。
- `Scripts/Player/PlayerBackpack.cs` — 根据物品类型传入上限，新增 `CanAdd`。
- `Scripts/UI/StationDragInput.cs` — 取回物品时改用背包统一容量判断。
- `Scripts/Player/PlayerInputReader.cs` — 扩展至 9 个数字键。
- `Input/MMFControls.inputactions` — 新增 6–9 的动作及绑定。
- `Editor/PrototypeSceneBuilder.cs` — 仅补充 `requiredActions`。
- `Tests/EditMode/BackpackModelTests.cs` — 新增 8 个测试用例。

## 疑问
无。

## 决定 / 假设
- `PlayerBackpack` 负责识别物品类型，纯 C# 的 `BackpackModel` 负责执行容量和选格规则。
- 保留原有格数、叠放上限在下次 Play 生效的机制。
- 保留文件原有换行符及 BOM，未修改任何 `.asset`、场景或序列化字段名。

## 用户需要在 Unity 里做的事
1. Claude 修改 `BackpackTuning.asset` 后，确认数值为 9 格、每格 5 个。
2. 连续运行三次 `MMF → Build Prototype Scene`，检查保存及序列化引用。
3. 运行完整 EditMode 测试，并进入 Play 验证实际按键操作。

## 已知问题 / 未完成
背包测试通过独立编译后执行，尚未通过 Unity Test Runner 验证完整测试集，包括已知的 3 个队友叉子测试。场景生成及实际操作也尚未验证。