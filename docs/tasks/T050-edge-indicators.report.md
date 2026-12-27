## 完成情况
- ❌ 编译及生成器验收部分完成。Runtime、Editor、EditMode 三个程序集独立编译零报错、零警告，尚未在 Unity 中连续运行生成器 3 次并检查序列化引用。
- ❌ 新增的 4 个测试用例全部独立运行通过，尚未运行完整 Unity EditMode 测试。
- ❌ 已实现顾客筛选、30 格范围、方向箭头、HUD 避让、图标错开及对象池，尚未进行 Play 实机验收。
- ✅ `Combat Prototype` 场景未修改。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/IndicatorTuning.cs` — 新增提示半径和图标大小，默认 30 格、44 像素。
- `Scripts/UI/CustomerIndicators.cs` — 新增屏幕边提示及纯静态位置算法。
- `Scripts/Combat/CustomerSpawner.cs` — 提供现有顾客及其身体图片的只读列表。
- `Editor/SceneBuild/Prototype/PrototypeIndicators.cs` — 新增生成器配置和引用绑定。
- `Editor/PrototypeSceneBuilder.cs` — 接入提示生成器。
- `Tests/EditMode/CustomerIndicatorsTests.cs` — 新增八方向、两种宽高比、HUD 避让、半径边界及图标错开测试。

## 疑问
无。

## 决定 / 假设
- 使用顾客实际身体图片及缩放判断可见性，兼顾晕倒状态。
- 使用屏幕边缘周长坐标进行平滑移动和图标错开。
- 对象池按顾客数量上限预创建，运行时提高上限会扩容。

## 用户需要在 Unity 里做的事
- 由 Claude 连续运行 3 次 `MMF → Build Prototype Scene`，检查场景保存和序列化引用。
- 运行完整 EditMode 测试，并在 16:9、4:3 下进行 Play 验收。

## 已知问题 / 未完成
- 尚未验证 Unity 实机视觉效果及 Profiler 的 GC 分配。
- 未手改场景、`.asset` 或已有文件的换行符和 BOM。工作区原有的数值资产改动均已保留。