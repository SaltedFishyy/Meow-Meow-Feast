## 完成情况
- ❌ 编译与场景生成：Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。尚未在 Unity 中连续生成场景三次并检查引用。
- ❌ EditMode：新增的 11 个纯规则测试全部通过，完整 EditMode 测试尚未运行。
- ✅ 规则复用：拖放上菜、丢弃、入锅分别与 E、Q、原有入锅操作共用代码。
- ✅ 已实现点击选中、单个拖放、半透明图标、操作限制及中途取消。
- ✅ 保留原有锅内手势和旧物品栏拖放逻辑，未修改 `Combat Prototype` 场景。实际操作仍待 Unity 验证。

## 改动文件

以下路径均相对于 `Assets/_MMF/`。

- `Scripts/UI/BackpackDragInput.cs`（新增）— 背包点选、拖放及取消。
- `Scripts/UI/BackpackDragRules.cs`（新增）— 点击阈值和松手目标优先级。
- `Scripts/UI/StationDragInput.cs` — 分离新旧背包入口，共用入锅方法。
- `Scripts/Player/PlayerServe.cs` — 指定格子上菜及餐桌命中检测。
- `Scripts/Player/PlayerBackpack.cs` — 指定格子丢弃一个物品。
- `Scripts/Player/PlayerInputReader.cs` — 背包优先处理左键，取消投掷蓄力。
- `Editor/SceneBuild/Prototype/PrototypeHud.cs` — 创建拖放组件并连接引用。
- `Tests/EditMode/BackpackDragRulesTests.cs`（新增）— 11 个规则测试。

## 疑问
无。

## 决定 / 假设
- 使用画布坐标计算 8 像素阈值，超过后即使移回原处也算拖动。
- 餐桌命中范围采用现有餐桌图片的矩形边界。
- 举锅时按照本任务第 5 条允许点选和入锅，禁止上菜和丢地。
- 生成器引用集中接在 `PrototypeHud.cs`，无需修改 `PrototypeSceneBuilder.cs`。

## 用户需要在 Unity 里做的事
1. 连续运行三次 `MMF → Build Prototype Scene`，检查场景保存和序列化引用。
2. 运行完整 EditMode 测试。
3. 按 Play 验证背包操作、锅内手势及旧版 Combat Prototype 拖放。

## 已知问题 / 未完成
- 尚未完成 Unity 编辑器内的场景生成、完整测试及实际游玩验收。
- 未修改场景、`.asset`、项目设置或 `LocalPackages/`，未执行 Git 提交。