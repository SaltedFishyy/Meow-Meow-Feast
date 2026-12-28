## 完成情况

- ✅ 运行时、编辑器、测试程序集独立编译通过，无报错、无警告。
- ❌ 生成器连续运行 3 次、场景保存及序列化引用检查，尚未在 Unity 中验证。
- ✅ 新增 8 个遮挡判断测试，独立执行全部通过。
- ❌ 完整 EditMode 测试尚未运行。
- ✅ 已实现树木遮挡变淡、0.15 秒平滑过渡、倒地支持、车内及驾驶排除，影子保持不变。
- ✅ 新增透明度数值，默认 0.35，支持 Play 时实时调整。
- ❌ 三块森林的实际游玩效果、帧率及 GC 尚未在 Unity 中验证。
- ✅ `Combat Prototype` 场景未改动。

## 改动文件

均位于 `Assets/_MMF/` 下。

- `Scripts/Core/TreeFade.cs` — 新增，负责遮挡判断、附近树木筛选和透明度过渡。
- `Tests/EditMode/TreeFadeTests.cs` — 新增，覆盖前后排序、身体重叠及透明区域判断。
- `Scripts/Core/ForestTrees.cs` — 提供树木身体图片引用。
- `Scripts/Data/ForestTuning.cs` — 新增「挡住玩家时树的透明度」。
- `Editor/SceneBuild/Prototype/PrototypeWorld.cs` — 接入组件及树图不透明范围数据。
- `Editor/PrototypeSceneBuilder.cs` — 接入玩家身体引用。

## 疑问（需要确认，没有就写"无"）

无。

## 决定 / 假设（仅限技术层面）

- 根据现有 Renderer2D 的脚底 Y 坐标排序判断前后关系。
- 根据当前树图逐行记录不透明范围，避免透明边角误触发。
- 使用空间网格筛选附近树木，预分配渐变列表，避免每帧查找组件和创建集合。
- 0.15 秒作为视觉过渡常量，遵守只新增一个数值的要求。

## 用户需要在 Unity 里做的事

由 Claude 按原计划执行：

1. 连续运行三次 `MMF → Build Prototype Scene`，检查保存及引用。
2. 运行完整 EditMode 测试。
3. Play 检查三块森林、倒地、上下车、实时调值及 Profiler。

## 已知问题 / 未完成

- 尚未完成 Unity 编辑器内验收。
- 当前遮挡轮廓适配现有树图。若以后替换成内部有透明镂空的树图，需要扩展逐行轮廓判断。
- 未手改任何场景或 `.asset`，保留了工作区原有数值修改。