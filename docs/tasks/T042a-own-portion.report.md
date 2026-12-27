## 完成情况
- ✅ 已实现独立挑菜、多人同时进食、份数预留、吃完扣份及中断归还。
- ✅ 已实现偏好优先、同条件按上菜顺序选择、进食期间不换菜。
- ✅ 已实现每个菜位独立明暗显示，删除整桌进度条。
- ✅ Runtime、Editor、EditMode 三个程序集编译通过，零报错、零警告。
- ❌ 已补齐要求的 EditMode 测试，但尚未在 Unity 中执行。
- ❌ 生成器连续运行三次、场景保存及序列化引用检查尚未执行。
- ❌ 保留原有上菜、满桌提示和小食减半逻辑，尚未进行 Play 模式验证。

## 改动文件
以下路径均相对于 `Assets/_MMF/`。

- `Scripts/Data/DishDefinition.cs` — 新增份数，默认 1，最小值 1。
- `Scripts/Data/DiningTuning.cs` — 修改吃饭时长的数值标签。
- `Scripts/Truck/DishQueue.cs` — 实现份数管理、偏好挑菜、预留和归还。
- `Scripts/Truck/DiningTable.cs` — 实现独立进食，删除整桌计时和集体喂饭逻辑。
- `Scripts/UI/DiningTableView.cs` — 独立控制菜品亮暗，删除共用进度条。
- `Editor/SceneBuild/Prototype/PrototypeSeats.cs` — 删除共用进度条生成代码。
- `Editor/SceneBuild/Prototype/PrototypeDishes.cs` — 新建三道汤锅菜时设置为 4 份。
- `Tests/EditMode/DishQueueTests.cs` — 更新菜位顺序和预留测试。
- `Tests/EditMode/DiningTableTests.cs` — 删除旧规则测试，补充新规则及边界测试。

## 疑问
无。

## 决定 / 假设
- 保留 `DishQueue` 类名，将其改为不依赖场景的份数管理类。
- 份数在上菜时确定，进食时长实时读取。
- 零秒进食限制按顾客身份判断，同帧换人不会阻止新顾客进食。
- 使用 Unity 已有编译参数进行独立编译检查，未启动 Unity batchmode。

## 用户需要在 Unity 里做的事
1. 由 Claude 将已有三道汤锅菜的份数设为 4。
2. 连续运行三次 `MMF/Build Prototype Scene`，检查场景保存和序列化引用。
3. 运行 EditMode 测试及 Play 模式验收。

## 已知问题 / 未完成
- Unity 实际测试和场景验收仍待完成。
- 未修改场景、已有 `.asset`、图片或清单外文件。
- 份数数字和个人进度条按要求留给 T042b。