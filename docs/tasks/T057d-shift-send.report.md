## 完成情况
- ❌ 编译与场景生成：Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。尚未在 Unity 中连续生成场景三次并检查引用。
- ❌ EditMode：新增 7 个快送规则测试，连同原有 11 个测试全部通过。完整 EditMode 测试尚未运行。
- ✅ 实现左右 Shift + 左键按下立即快送 1 个，不选中、不拖动，优先上菜，否则尝试放入可见的锅。
- ✅ 保留普通点击和拖放逻辑，未修改 `Combat Prototype` 场景。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/UI/BackpackDragInput.cs` — 判断 Shift、立即快送、按 E 键顺序选锅。
- `Scripts/UI/BackpackDragRules.cs` — 快送目标优先级。
- `Tests/EditMode/BackpackDragRulesTests.cs` — 新增 7 个快送规则测试。

## 疑问
无。

## 决定 / 假设
- 复用现有 `TryServe` 和 `PlaceOne`，沿用原有物品扣除和失败提示规则。
- 使用 Input System 的 `shiftKey` 同时支持左右 Shift。
- 保留原有换行符和序列化字段。

## 用户需要在 Unity 里做的事
1. 连续运行三次 `MMF → Build Prototype Scene`，检查保存和序列化引用。
2. 运行完整 EditMode 测试。
3. 按 Play 验证快送及普通点击、拖放操作。

## 已知问题 / 未完成
- Unity 编辑器内的场景生成、完整测试和实际游玩验收尚未完成。
- 新增测试使用模拟目标验证快送规则，真实锅和餐桌的交互仍需 Unity 验证。