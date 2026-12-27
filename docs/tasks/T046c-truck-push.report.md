## 完成情况
- ❌ 编译与生成器验收。Runtime、Editor、EditMode 三个程序集独立编译通过，零报错、零警告。生成器连续运行三次尚未验证。
- ❌ EditMode 测试。已新增所要求的测试，独立几何检查通过 108 组组合，尚未运行 Unity Test Runner。
- ❌ Play 验收。已实现车身推开、侧滑避障、运动状态同步和蘑菇隐藏，尚未进行实际游戏验证。
- ✅ `Combat Prototype` 场景没有变化。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Truck/TruckPush.cs` — 新增车身推开和边界避障逻辑。
- `Scripts/Truck/TruckDrive.cs` — 接入推开逻辑，在乘客移动后执行。
- `Scripts/Data/DriveTuning.cs` — 新增可实时调整的侧滑比例。
- `Scripts/Cooking/MushroomSpot.cs` — 实现覆盖隐藏、禁止拾取、离开恢复及继续计时。
- `Editor/PrototypeSceneBuilder.cs` — 挂载并绑定 `TruckPush`。
- `Editor/SceneBuild/Prototype/PrototypeForage.cs` — 绑定蘑菇点的餐车引用。
- `Tests/EditMode/TruckPushTests.cs` — 新增方向、边角、障碍、多目标、车内乘客和连续侧滑测试。

## 疑问
- 侧滑比例暂设为 `0.35`，可在 `MMF → 数值 → 开车` 调整，具体手感待确认。

## 决定 / 假设
- 在乘客移动前记录车外目标，移动后统一推开。
- 复用现有活动对象集合和固定障碍遮罩，不进行每帧全场景查找。
- 直接平移目标并同步 `TranslateMotion`，不调用伤害或攻击接口。
- 保留原文件换行格式，未修改场景及现有数值资产。

## 用户需要在 Unity 里做的事
由 Claude 按原计划执行：

1. 连续运行三次 `MMF/Build Prototype Scene`，检查场景保存及序列化引用。
2. 运行 EditMode 全部测试。
3. 按验收标准进行 Play 测试，并检查 Profiler 的 GC Alloc。

## 已知问题 / 未完成
- 未启动 Unity 批处理，实际物理碰撞、特殊战斗状态和 GC Alloc 仍待验证。
- 目标缓冲区预分配了 128 个位置，单步同时接触超过该数量时可能发生扩容分配。
- 未提交 Git，未改动工作区原有的数值资产修改。