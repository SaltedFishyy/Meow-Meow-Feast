## 完成情况
- ✅ 运行时代码及 EditMode 测试程序集编译通过，零报错、零警告。
- ❌ 尚未实际运行 EditMode 全量测试。
- ✅ 新增 6 个测试用例，覆盖上下门口、边缘接触、中间各行、门宽变化和两个起始位置。
- ✅ 手动放置和倒地自动放下共用门口判断，沿用原有红叉、继续举着及回原位逻辑。

## 改动文件
- `Assets/_MMF/Scripts/Truck/TruckArea.cs` — 缓存实际门宽，新增 `BlocksDoor` 判断。
- `Assets/_MMF/Scripts/Player/PlayerInteractor.cs` — 在 `TryGetPlacement` 增加门口检查。
- `Assets/_MMF/Tests/EditMode/TruckDoorTests.cs` — 新增回归测试。

## 疑问
- 无。

## 决定 / 假设
- 使用 `Rect.Overlaps` 判断占地重叠，刚好贴边允许放置。
- 复用 `RefreshLayout` 限制后的实际门宽。
- 保留原文件换行符和 BOM，未修改其他任务的文件。

## 用户需要在 Unity 里做的事
- 在 Test Runner 中运行 EditMode 全量测试。
- 按 Play 验证门口红叉及倒地回原位。无需重建场景。

## 已知问题 / 未完成
- 尚未验证全量测试结果及 Play 模式实际表现，不能确认是否仅剩已知的 3 个队友叉子测试失败。