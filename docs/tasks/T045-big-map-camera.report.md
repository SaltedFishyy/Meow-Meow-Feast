## 完成情况
- ✅ 编译通过。使用 Unity 自带编译器检查 Runtime、Editor、EditMode 三个程序集，零报错、零警告。
- ✅ 新增“大地图”数值组，默认地图 120 × 50，车外镜头大小 11。
- ✅ Prototype 接入新数值，车外始终跟随玩家，保留原有过渡、延迟和边界限制。
- ✅ 未接入新数值时保留原逻辑，未修改 Combat Prototype、Camp 或已有数值资产。
- ✅ 新增两条 EditMode 测试，覆盖有、无 `WorldTuning` 的地图尺寸。
- ❌ 尚未在 Unity 中执行生成器三次、完整 EditMode 测试及 Play 验收。

## 改动文件
- `Scripts/Data/WorldTuning.cs` — 新增大地图数值配置。
- `Scripts/Core/MapBounds.cs` — 增加可选地图数值引用。
- `Scripts/Core/FollowCamera.cs` — 增加可选镜头数值引用。
- `Editor/PrototypeSceneBuilder.cs` — 加载或创建并绑定 `WorldTuning`。
- `Tests/EditMode/WorldMapTests.cs` — 新增地图尺寸测试。

## 疑问
无。

## 决定 / 假设
- 复用现有跟随镜头逻辑，通过可选引用区分新旧场景。
- 三个新数值均在运行时读取，支持 Play 中调整。
- 保留原有文件换行符及编码。

## 用户需要在 Unity 里做的事
由 Claude 按任务安排执行：
1. 连续运行三次 `MMF/Build Prototype Scene`，检查保存及序列化引用。
2. 运行完整 EditMode 测试。
3. Play 检查地图四边、四角、进出车过渡和实时调参。

## 已知问题 / 未完成
- Unity 实际运行验收尚未完成。
- 按要求未生成或手改场景及 `.asset` 文件。