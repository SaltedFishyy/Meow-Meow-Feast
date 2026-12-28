## 完成情况
- ❌ 编译检查通过，Runtime、Editor、EditMode 三个程序集均无报错、无警告。尚未在 Unity 中连续运行生成器 3 次并验证场景保存和序列化引用。
- ❌ 已新增 4 个 EditMode 测试，覆盖全部指定情况，尚未实际运行。
- ❌ 已实现按需重建、临时网格及材质清理，尚未通过 Unity Profiler 验证 GC 和资源释放。
- ✅ `Combat Prototype` 场景未改动。
- ✅ 仅修改指定的五个文件，未改动数值资产、`WorldLayout.asset` 或场景文件。

## 改动文件
- `Scripts/Core/GrassTufts.cs` — 新增草丛排布、单网格绘制和资源清理。
- `Scripts/Core/RegionGround.cs` — 重新读取地图时通知草丛刷新。
- `Scripts/Data/ForestTuning.cs` — 新增草丛间距，默认 1.2，设为 0 时关闭。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 生成四叶草丛图片并接入组件引用，已有图片不覆盖。
- `Tests/EditMode/GrassTuftsTests.cs` — 新增边缘距离、排除区域、确定性、资源释放和空地图测试。

## 疑问
无。

## 决定 / 假设
- 使用固定随机种子沿轮廓累计距离排布，保证相同形状生成相同结果。
- 复用 `ForestTuning.ClearingSize`，按整丛草的范围检查禁放区域。
- 绘制顺序为 `-1`，位于区域地面上方，使用单个临时网格，无碰撞组件。
- 复用现有 Unity 编译参数进行独立编译检查。

## 用户需要在 Unity 里做的事
1. 运行 `MMF → Build Prototype Scene`，连续生成并保存 3 次。
2. 运行 EditMode 测试。
3. 检查编辑地图、撤销和 Play 时的草丛显示效果。

## 已知问题 / 未完成
Unity 内的场景保存、测试执行、实际绘制效果及 Profiler 验证尚未完成。未启动 Unity 批处理，未修改已有场景。