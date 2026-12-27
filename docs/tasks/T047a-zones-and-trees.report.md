## 完成情况
- ✅ 森林、草原左右分区，地面随地图尺寸实时更新。
- ✅ 树木生成、成丛间距、开局避让、固定编号及摆不下时的中文警告已实现。
- ✅ 森林数值组、树木占位图生成器、第 8 层碰撞已接入。
- ✅ Runtime、Editor、EditMode 三个程序集编译通过，零报错、零警告。
- ✅ 独立执行新增测试断言，编号 1～50 均摆满 22 棵，全部间距、重复性及小地图检查通过。
- ❌ 尚未在 Unity 内连续生成三次场景、运行完整 EditMode 测试及进行 Play 实测。
- ✅ `Combat Prototype` 场景未修改。

## 改动文件
均位于 `Assets/_MMF/` 下。

- `Scripts/Core/WorldZones.cs` — 新增地图分区及地面刷新。
- `Scripts/Core/ForestTrees.cs` — 新增树木布局算法、碰撞与立体显示。
- `Scripts/Data/ForestTuning.cs` — 新增森林数值组。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 新增场景接线及 Tree.png 生成逻辑。
- `Editor/PrototypeSceneBuilder.cs` — 增加一行生成器调用。
- `Tests/EditMode/ForestTreesTests.cs` — 新增布局验收测试。

## 疑问（需要确认，没有就写"无"）
无。

## 决定 / 假设（仅限技术层面）
- 使用有限候选区域和独立 `System.Random` 布局，避免无限重试。
- 地图边缘统一预留通车空间。
- 复用现有 `UprightVisual`、`TruckDrive` 和 `TruckPush`。
- 已有数值资产保持原样，未修改场景及项目设置。

## 用户需要在 Unity 里做的事
由 Claude 按计划执行：

1. 连续运行三次 `MMF → Build Prototype Scene`，检查保存及序列化引用。
2. 运行完整 EditMode 测试。
3. Play 验证地面颜色、树木遮挡、人物碰撞、武器与投掷物穿树，以及车辆全速碰撞和滑移。

## 已知问题 / 未完成
Unity 编辑器内的实际验收仍待完成。遵守项目规则，未启动 Unity batchmode，未手改场景或资产。