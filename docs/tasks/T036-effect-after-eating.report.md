## 完成情况
- ❌ 运行时代码和 EditMode 测试程序集均已编译通过，零报错、零警告。尚未验证生成器连续运行 3 次及序列化引用。
- ❌ 已更新 DiningTableTests，覆盖要求的 8 种情况及按 E 恰好到点的情况，尚未运行 Unity EditMode 测试。
- ✅ 已改为吃完先移除菜品，再给当时在座且能吃的顾客效果。保留原有变亮、消失逻辑，待 Play 实测。
- ✅ 下一份继续按上菜顺序供剩余顾客食用，已救好的顾客不参与。

## 改动文件
- `Assets/_MMF/Scripts/Truck/DiningTable.cs` — 将效果移至吃完时结算，保留零秒每帧最多一份的限制。
- `Assets/_MMF/Scripts/Combat/Customer.cs` — 新增 `CanEat`，统一进食资格判断，删除 `TryFeed` 未使用的返回值。
- `Assets/_MMF/Tests/EditMode/DiningTableTests.cs` — 更新断言，补充中途离席、到点上菜、连续结算等测试。

## 疑问
- 无。

## 决定 / 假设
- 按 E 和 Update 共用结算方法，先清空当前菜位再触发效果，避免重复结算。
- 使用 Unity 已生成的编译参数进行独立 Roslyn 编译验证。
- 保留原文件换行符和 BOM，未修改场景、数值资产或 LocalPackages。

## 用户需要在 Unity 里做的事
1. 由 Claude 运行生成器并检查场景引用。
2. 运行 EditMode 测试。
3. 打开 `Prototype.unity` 按 Play，绑一个进度 90 的顾客上菜，确认吃完才涨到 100，随后变亮并在 1 秒后消失。
4. 连续上两份菜，确认剩余顾客继续吃下一份。

## 已知问题 / 未完成
- 未运行 Unity 生成器、EditMode 测试及 Play 实测，无法确认这些验收项。
- 工作区原有的 5 个 `.asset` 文件修改均已保留，未触碰。